using System.Text;
using System.Text.Json;

namespace ClueTape.Core;

public sealed record Moment(long Ms, long Anchor, string Reason, bool IsClick = false, UV? Cursor = null)
{
    public override string ToString() => $"{TimeText.Format(Ms)}  ·  {Reason}  ·  {(Ms - Anchor) / 1000d:+0.00;-0.00;0} s";
}

public static class ReviewTools
{
    // Scan blocks for a click before allocating a string. Full logs can contain millions of moves.
    private static IEnumerable<string> ClickRows(string path, CancellationToken token)
    {
        using var reader = File.OpenText(path);
        char[] block = new char[32768];
        int count;
        while ((count = reader.ReadBlock(block)) != 0)
        {
            token.ThrowIfCancellationRequested();
            int start = 0;
            while (start < count)
            {
                int length = block.AsSpan(start, count - start).IndexOfAny('\r','\n');
                if (length < 0)
                {
                    // Finish the one row that straddles the boundary, including the last row without a newline.
                    string last = new string(block, start, count - start) + reader.ReadLine();
                    if (last.Contains("leftDown", StringComparison.Ordinal)) yield return last;
                    break;
                }
                if (block.AsSpan(start,length).Contains("leftDown",StringComparison.Ordinal))
                    yield return new string(block,start,length);
                start += length + 1;
            }
        }
    }

    internal static IEnumerable<Trace> LeftClicks(string path, Session session, CancellationToken token)
    {
        if (session.NotesOnly || !session.Pointer || session.MouseUnavailable) yield break;
        token.ThrowIfCancellationRequested();
        foreach (var line in ClickRows(path,token))
        {
            var e = JsonSerializer.Deserialize<Trace>(line, Disk.Compact);
            if (e is not { Event: "leftDown", Ms: >= 0 } || e.Ms >= session.DurationMs - session.EventOffsetMs) continue;
            yield return new(e.Ms + session.EventOffsetMs, "leftDown", e.Cursor is { Valid: true } p ? p : null);
        }
    }

    public static (Moment[] Choices, string Status) Earlier(string path, Session session, ExportOptions options, long anchor, CancellationToken token)
    {
        if (session.Protected) throw new InvalidOperationException("Analysis disabled for private ranges.");
        long from = Math.Max(0, anchor - 15000);
        var signals = (options.Web ?? []).Where(e => e.Ms >= from && e.Ms <= anchor).OrderBy(e => e.Ms).ToArray();
        var error = signals.LastOrDefault(e => e.Severity >= 2);
        var webClick = signals.LastOrDefault(e => e.Kind == "click");
        var clicks = new List<Trace>();
        string status = session.Pointer ? "Mouse log missing." : "Mouse logging off.";
        if (session.MouseUnavailable) status = "Mouse capture unavailable.";
        else if (session.Pointer && File.Exists(path))
        {
            foreach (var click in LeftClicks(path, session, token))
                if (click.Ms >= from && click.Ms <= anchor) clicks.Add(click);
            status = clicks.Count > 0 ? $"{clicks.Count} clicks observed." : "No clicks observed in the last 15 s.";
        }
        var result = new List<Moment> { new(anchor, anchor, "Current position") };
        var last = clicks.MaxBy(c => c.Ms);
        if (last != null)
        {
            result.Add(new(last.Ms, anchor, "Last click", true, last.Cursor));
            if (last.Cursor is { Valid: true } p &&
                clicks.Count(c => last.Ms - c.Ms <= 2000 && c.Cursor is { Valid: true } q &&
                    Math.Abs(p.X - q.X) <= .035 && Math.Abs(p.Y - q.Y) <= .035) >= 3)
                status += " Repeated clicks in the same area within 2 s.";
        }
        if (webClick != null)
        {
            result.Add(new(webClick.Ms, anchor, "Web click · " + webClick.Label, true));
            if (webClick.Label != null && signals.Count(e => e.Kind == "click" && e.Track == webClick.Track && e.Label == webClick.Label && webClick.Ms - e.Ms <= 2000) >= 3)
                status += " Repeated clicks on the same web element.";
        }
        if (error != null) result.Add(new(error.Ms, anchor, error.Description));
        if (options.Web == null) status += " No traces attached.";
        else if (error == null) status += " No errors in the available traces in this interval.";
        if (options.Sources?.Any(x => x.Filtered != 0) == true) status += " Trace filters were active.";
        if (options.Sources?.Any(x => x.IsHar) == true) status += " HAR coverage unknown.";
        if (options.Sources?.Any(x => x.HasSummary == false) == true) status += " Terminal counts unconfirmed.";
        if (options.DiagnosticsLost > 0 || session.EventsLost > 0) status += " Incomplete data due to lost events.";
        return (result.OrderByDescending(m => m.Ms).ToArray(), status + " Check the video for a visible response.");
    }

    // Each run has its own clock. Compare only the ordered, single-track action prefix.
    // Never copy a label found only in the earlier report into this handoff.
    private static string? CompareSteps(WebEvent[] previous, WebEvent[] current)
    {
        static WebEvent[] Steps(WebEvent[] events) => events.Where(e =>
            e.Kind is "click" or "route" or "mark" && WebTrace.ValidLabel(e.Label)).OrderBy(e => e.Ms).ToArray();
        var a = Steps(previous);
        var b = Steps(current);
        if (a.Length == 0 || b.Length == 0) return a.Length == b.Length ? null : "labeled actions on one side only";
        long biggest = 0;
        int pair = 0;
        for (int i = 0; i < Math.Max(a.Length,b.Length); i++)
        {
            if (i == a.Length || i == b.Length || (a[i].Kind,a[i].Label) != (b[i].Kind,b[i].Label))
            {
                string observed = i == b.Length ? "end of recorded actions" : $"{b[i].Kind} {b[i].Label}";
                return $"first differing action #{i+1} · now {observed}";
            }
            if (i == 0) continue;
            var change = (b[i].Ms - b[i-1].Ms) - (a[i].Ms - a[i-1].Ms);
            if (Math.Abs(change) > Math.Abs(biggest)) { biggest = change; pair = i; }
        }
        return biggest == 0 ? null :
            $"largest step time change · {b[pair-1].Label} → {b[pair].Label} {biggest:+0;-0} ms";
    }

    public static string Compare(IndexFile baseline, Session session, ExportOptions options)
    {
        if (session.NotesOnly) throw new InvalidOperationException("Comparison unavailable in notes-only mode.");
        if (baseline.Schema != 1 || baseline.Items is not { Count: > 0 and <= 200 } ||
            baseline.Items.Any(i => i == null || i.Note == null || i.Web == null || i.Web.Any(e => e == null || e.Ms is < 0 or > 120000 || e.DurationMs is < 0 or > 3600000) ||
                i.SourceMs < 0 || i.Shapes == null || i.Captions == null))
            throw new InvalidDataException("Invalid index.");
        var clips = Timeline.Plan(session, options.Before, options.After);
        if (clips.Length > 200) throw new InvalidOperationException("Select up to 200 markers.");
        var current = Exporter.Index(session, clips, options);
        var same = baseline.SessionId == session.Id;
        var text = new StringBuilder(same ? "Same session · stable marker IDs\n" :
            "Different sessions · matched by unique identical category and note\n");
        if (baseline.EventsLost > 0 || baseline.DiagnosticsLost > 0 || session.EventsLost > 0 || options.DiagnosticsLost > 0)
            text.AppendLine("Incomplete data · events lost or omitted in at least one run.");
        if ((baseline.Sources ?? []).Concat(options.Sources ?? []).Any(t => t?.Filtered > 0 || t?.HasSummary == false))
            text.AppendLine("Some trace entries were filtered or final counts are unknown.");
        if ((baseline.Sources ?? []).Concat(options.Sources ?? []).Any(t => t?.IsHar == true))
            text.AppendLine("HAR coverage unknown. Compare only observed requests.");
        var rows = new List<string>();
        long? anchor = null;
        int pairs = 0;
        bool multipleActions = false;
        foreach (var now in current.Items)
        {
            bool Matches(Evidence then) => same ? then.MarkerId != null && then.MarkerId == now.MarkerId :
                !string.IsNullOrWhiteSpace(now.Note) && then.Kind == now.Kind && then.Note.Trim() == now.Note.Trim();
            var candidates = baseline.Items.Where(Matches).ToArray();
            if (candidates.Length != 1 || current.Items.Count(Matches) != 1)
            {
                rows.Add($"{now.Id} · {(same && candidates.Length == 0 ? "new" : "no unique match")}");
                continue;
            }
            var prev = candidates[0];
            pairs++;
            long delta = now.SourceMs - prev.SourceMs;
            anchor ??= delta;
            List<string> changes = [];
            if (same && delta != 0) changes.Add($"marker moved by {delta} ms");
            if (!same && delta != anchor) changes.Add($"elapsed time from the first shared marker changed by {delta - anchor} ms versus baseline");
            if (prev.Kind != now.Kind || prev.Note != now.Note || !prev.Shapes.SequenceEqual(now.Shapes))
                changes.Add("note, category or drawing changed");
            if (prev.Expected != now.Expected) changes.Add("expected result changed");
            if (prev.Outcome != now.Outcome)
                changes.Add($"reported result {TimeText.Result(prev.Outcome)} → {TimeText.Result(now.Outcome)}");
            if (!prev.Captions.SequenceEqual(now.Captions)) changes.Add("captions changed");
            if (prev.ClipMs != now.ClipMs || prev.UntilMs - prev.FromMs != now.UntilMs - now.FromMs)
                changes.Add("different intervals");
            if ((prev.Web.Length == 0) != (now.Web.Length == 0)) changes.Add("traces on one side only");
            if (prev.Web.Length > 0 && now.Web.Length > 0)
            {
                int Count(Evidence item) => item.Web.Count(e => e.Severity >= 2);
                if (Count(prev) != Count(now)) changes.Add($"observed errors {Count(prev)} → {Count(now)}");
                int Clicks(Evidence item) => item.Web.Count(e => e.Kind == "click");
                if (Clicks(prev) != Clicks(now)) changes.Add($"web clicks {Clicks(prev)} → {Clicks(now)}");
                static bool Several(WebEvent[] source) => source.Where(e => e.Kind is "click" or "route" or "mark" &&
                    WebTrace.ValidLabel(e.Label)).Select(e => e.Track).Distinct().Skip(1).Any();
                if (Several(prev.Web) || Several(now.Web)) multipleActions = true;
                else if (CompareSteps(prev.Web, now.Web) is { } sequence) changes.Add(sequence);
                var http = prev.Web.Where(e => e.Kind == "http" && e.Label != null).ToLookup(e => e.Label);
                // Trace codes are assigned in selection order. A label must identify one source on each side.
                foreach (var group in now.Web.Where(e => e.Kind == "http" && WebTrace.ValidLabel(e.Label)).GroupBy(e => e.Label))
                {
                    var before = http[group.Key];
                    if (!before.Any() || before.Select(e => e.Track).Distinct().Count() != 1 ||
                        group.Select(e => e.Track).Distinct().Count() != 1) continue;
                    if (before.Count() == 1 && group.Count() == 1 &&
                        before.First().Status is >= 100 and <= 599 && group.First().Status is >= 100 and <= 599 &&
                        before.First().Status != group.First().Status)
                        changes.Add($"{group.Key} HTTP {before.First().Status} → {group.First().Status}");
                    int diff = group.Max(e => e.DurationMs) - before.Max(e => e.DurationMs);
                    if (diff != 0) changes.Add($"peak duration {group.Key} {diff:+0;-0} ms");
                }
            }
            if (changes.Count > 0) rows.Add($"{now.Id} · {string.Join(", ", changes.Take(8))}" +
                (changes.Count > 8 ? $" · another {changes.Count - 8} changes" : ""));
        }
        text.AppendLine($"Matched {pairs} · earlier markers without a match {baseline.Items.Count - pairs}");
        if (rows.Count > 0) text.AppendLine($"First difference or unmatched step · {rows[0][..4]}");
        if (rows.Count == 0) text.AppendLine("No changes in the compared fields.");
        if (multipleActions) text.AppendLine("Skipped sequence alignment for steps with multiple action traces.");
        foreach (var row in rows) text.AppendLine(row);
        text.AppendLine(Caveat);
        return text.ToString();
    }

    private const string Caveat = "Web metrics require data on both sides. A missing marker or trace does not prove a fix. Verify the clips.";

    public static string ComparisonPreview(string full, int maxCharacters)
    {
        if (maxCharacters < 1000) throw new ArgumentOutOfRangeException(nameof(maxCharacters));
        if (full.Length <= maxCharacters) return full;
        const string omitted = "More changes omitted. Choose a larger limit for details.";
        int end = full.LastIndexOf('\n', maxCharacters - omitted.Length - Caveat.Length - 6);
        return full[..(end+1)] + omitted + Environment.NewLine + Caveat;
    }
}
