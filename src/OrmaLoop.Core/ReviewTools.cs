using System.Text;
using System.Text.Json;

namespace OrmaLoop.Core;

public sealed record Moment(long Ms, long Anchor, string Reason)
{
    public override string ToString() => $"{TimeText.Format(Ms)}  ·  {Reason}  ·  {(Ms - Anchor) / 1000d:+0.00;-0.00;0} s";
}

public static class ReviewTools
{
    public static (Moment[] Choices, string Status) Earlier(string path, Session session, ExportOptions options, long anchor, CancellationToken token)
    {
        if (session.Protected) throw new InvalidOperationException("Analisi disattivata per gli intervalli privati.");
        long from = Math.Max(0, anchor - 15000);
        var signals = (options.Web ?? []).Where(e => e.Ms >= from && e.Ms <= anchor).OrderBy(e => e.Ms).ToArray();
        var error = signals.LastOrDefault(e => e.Severity >= 2);
        var webClick = signals.LastOrDefault(e => e.Kind == "click");
        var clicks = new List<Trace>();
        string status = session.Pointer ? "Registro del mouse assente." : "Registro del mouse disattivato.";
        if (session.Pointer && File.Exists(path))
        {
            foreach (var line in File.ReadLines(path))
            {
                token.ThrowIfCancellationRequested();
                if (!line.Contains("leftDown", StringComparison.Ordinal)) continue;
                var e = JsonSerializer.Deserialize<Trace>(line, Disk.Compact);
                if (e is not { Event: "leftDown", Ms: >= 0 }) continue;
                var ms = checked(e.Ms + session.EventOffsetMs);
                if (ms >= from && ms <= anchor) clicks.Add(e with { Ms = ms });
            }
            status = clicks.Count > 0 ? $"{clicks.Count} clic osservati." : "Nessun clic osservato negli ultimi 15 s.";
        }
        var result = new List<Moment> { new(anchor, anchor, "Istante attuale") };
        var last = clicks.MaxBy(c => c.Ms);
        if (last != null)
        {
            result.Add(new(last.Ms, anchor, "Ultimo clic"));
            if (last.Cursor is { Valid: true } p &&
                clicks.Count(c => last.Ms - c.Ms <= 2000 && c.Cursor is { Valid: true } q &&
                    Math.Abs(p.X - q.X) <= .035 && Math.Abs(p.Y - q.Y) <= .035) >= 3)
                status += " Clic ripetuti nella stessa area in 2 s.";
        }
        if (webClick != null)
        {
            result.Add(new(webClick.Ms, anchor, "Clic web · " + webClick.Label));
            if (webClick.Label != null && signals.Count(e => e.Kind == "click" && e.Label == webClick.Label && webClick.Ms - e.Ms <= 2000) >= 3)
                status += " Clic ripetuti sullo stesso elemento web.";
        }
        if (error != null) result.Add(new(error.Ms, anchor, error.Description));
        if (options.Web == null) status += " Nessuna traccia allegata.";
        else if (error == null) status += " Nessun errore nelle tracce osservate in questa finestra.";
        if (options.DiagnosticsLost > 0 || session.EventsLost > 0) status += " Dati incompleti per perdite di eventi.";
        return (result.OrderByDescending(m => m.Ms).ToArray(), status + " La risposta visiva va verificata sul filmato.");
    }

    public static string Compare(IndexFile baseline, Session session, ExportOptions options)
    {
        if (session.Protected) throw new InvalidOperationException("Confronto disattivato con intervalli privati.");
        if (baseline.Schema != 1 || baseline.Items is not { Count: > 0 and <= 200 } ||
            baseline.Items.Any(i => i == null || i.Note == null || i.Web == null || i.Web.Any(e => e == null) ||
                i.SourceMs < 0 || i.Shapes == null || i.Captions == null))
            throw new InvalidDataException("Indice non valido.");
        var clips = Timeline.Plan(session, options.Before, options.After);
        if (clips.Length > 200) throw new InvalidOperationException("Seleziona al massimo 200 segni.");
        var current = Exporter.Index(session, clips, options);
        var same = baseline.SessionId == session.Id;
        var text = new StringBuilder(same ? "Revisione della stessa sessione · ID stabili\n" :
            "Prove diverse · confronto sui segni con categoria e nota univoche identiche\n");
        if (baseline.EventsLost > 0 || baseline.DiagnosticsLost > 0 || session.EventsLost > 0 || options.DiagnosticsLost > 0)
            text.AppendLine("Dati incompleti · eventi persi o omessi in almeno una prova.");
        var rows = new List<string>();
        long? anchor = null;
        int pairs = 0;
        foreach (var now in current.Items)
        {
            bool Matches(Evidence then) => same ? then.MarkerId != null && then.MarkerId == now.MarkerId :
                !string.IsNullOrWhiteSpace(now.Note) && then.Kind == now.Kind && then.Note.Trim() == now.Note.Trim();
            var candidates = baseline.Items.Where(Matches).ToArray();
            if (candidates.Length != 1 || current.Items.Count(Matches) != 1)
            {
                rows.Add($"{now.Id} · {(same && candidates.Length == 0 ? "nuovo" : "senza corrispondenza univoca")}");
                continue;
            }
            var prev = candidates[0];
            pairs++;
            long delta = now.SourceMs - prev.SourceMs;
            anchor ??= delta;
            List<string> changes = [];
            if (same && delta != 0) changes.Add($"segno spostato di {delta} ms");
            if (!same && delta != anchor) changes.Add($"tempo dal primo segno comune {delta - anchor} ms rispetto a prima");
            if (prev.Kind != now.Kind || prev.Note != now.Note || !prev.Shapes.SequenceEqual(now.Shapes))
                changes.Add("nota, categoria o disegno modificati");
            if (!prev.Captions.SequenceEqual(now.Captions)) changes.Add("sottotitoli diversi");
            if (prev.ClipMs != now.ClipMs || prev.UntilMs - prev.FromMs != now.UntilMs - now.FromMs)
                changes.Add("intervalli diversi");
            if ((prev.Web.Length == 0) != (now.Web.Length == 0)) changes.Add("tracce presenti su un solo lato");
            if (prev.Web.Length > 0 && now.Web.Length > 0)
            {
                int Count(Evidence item) => item.Web.Count(e => e.Severity >= 2);
                if (Count(prev) != Count(now)) changes.Add($"errori osservati {Count(prev)} → {Count(now)}");
                int Clicks(Evidence item) => item.Web.Count(e => e.Kind == "click");
                if (Clicks(prev) != Clicks(now)) changes.Add($"clic web {Clicks(prev)} → {Clicks(now)}");
                foreach (var group in now.Web.Where(e => e.Kind == "http" && e.Label != null).GroupBy(e => e.Label))
                {
                    var before = prev.Web.Where(e => e.Kind == "http" && e.Label == group.Key).ToList();
                    if (before.Count == 0) continue;
                    int diff = group.Max(e => e.DurationMs) - before.Max(e => e.DurationMs);
                    if (diff != 0) changes.Add($"durata massima {group.Key} {diff:+0;-0} ms");
                }
            }
            if (changes.Count > 0) rows.Add($"{now.Id} · {string.Join(", ", changes.Take(8))}" +
                (changes.Count > 8 ? $" · altre {changes.Count - 8} variazioni" : ""));
        }
        text.AppendLine($"Associazioni {pairs} · segni precedenti non associati {baseline.Items.Count - pairs}");
        if (rows.Count == 0) text.AppendLine("Nessuna variazione rilevata nei campi confrontati.");
        else foreach (string row in rows) text.AppendLine(row);
        text.AppendLine("Le metriche web richiedono dati su entrambi i lati. Assenza di dati o di un segno non prova la risoluzione. Verifica gli esiti nelle clip.");
        return text.ToString();
    }
}
