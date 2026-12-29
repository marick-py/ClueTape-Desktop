using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ReviewKit.Core;

public sealed record WebEvent(long Ms, string Kind, string? Label, int DurationMs, int? Status)
{
    [JsonIgnore] public int Severity => Status >= 500 ? 3 :
        Status >= 400 || Kind is "terminalError" or "consoleError" or "rejection" or "error" ? 2 :
        Kind is "terminalWarning" or "consoleWarn" or "longFrame" ? 1 : 0;
    [JsonIgnore] public bool Problem => Severity > 0;
    [JsonIgnore] public string Description => (Kind switch
    {
        "terminalError" => "Terminale · errore",
        "terminalWarning" => "Terminale · avviso",
        "terminalLine" => "Terminale · output",
        "consoleError" => "Console · errore",
        "consoleWarn" => "Console · avviso",
        "consoleLog" => "Console · messaggio",
        "longFrame" => "Frame lungo",
        "rejection" => "Promise respinta",
        "error" => "Errore JS",
        "xhr" => "XHR",
        "http" => "HTTP",
        _ => Kind
    }) + (Label == null ? "" : $" {Label}") + (Status == null ? "" : $" · HTTP {Status}") + (DurationMs == 0 ? "" : $" · {DurationMs} ms");
    public override string ToString() => $"{TimeText.Format(Ms)}  ·  {Description}";
}
public static partial class WebTrace
{
    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9._-]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Tag();
    public static WebEvent[] ReadFiles(string[] paths, Session session) => ReadFiles(paths, session, out _);
    public static WebEvent[] ReadFiles(string[] paths, Session session, out long dropped)
    {
        dropped = 0;
        if (paths.Length is < 1 or > 6) throw new InvalidDataException("Scegli da 1 a 6 tracce insieme.");
        if (session.Source == "import") throw new InvalidOperationException("Serve una registrazione con orario di inizio.");
        List<WebEvent> result = [];
        foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (stream.Length > 8 * 1024 * 1024) throw new InvalidDataException("Limite di 8 MB per traccia.");
            using var reader = new StreamReader(stream);
            if (Path.GetExtension(path).Equals(".jsonl", StringComparison.OrdinalIgnoreCase))
            {
                if (reader.ReadLine() != "{\"format\":\"reviewkit-terminal/1\"}")
                    throw new InvalidDataException("Seleziona un file generato da Traccia-Terminale.ps1.");
                int before = result.Count;
                long start = session.StartUtc.ToUnixTimeMilliseconds();
                for (int n = 0; reader.ReadLine() is { } line; n++)
                {
                    if (n >= 20000)
                    {
                        using var end = JsonDocument.Parse(line);
                        int missed = end.RootElement.GetProperty("dropped").GetInt32();
                        if (n != 20000 || missed < 0) throw new InvalidDataException("Troppi eventi del terminale.");
                        dropped += missed;
                        continue;
                    }
                    using var row = JsonDocument.Parse(line, new JsonDocumentOptions { MaxDepth = 3 });
                    long timestamp = row.RootElement.GetProperty("utcMs").GetInt64();
                    var kind = row.RootElement.GetProperty("kind").GetString();
                    if (kind is "terminalError" or "terminalWarning" or "terminalLine" &&
                        timestamp >= start && timestamp < start + session.DurationMs)
                        result.Add(new(timestamp - start, kind, null, 0, null));
                }
                if (result.Count == before) throw new InvalidDataException("Nessuna riga del terminale coincide con questa registrazione.");
            }
            else
            {
                result.AddRange(Parse(reader.ReadToEnd(), session, out var missed));
                dropped += missed;
            }
            if (result.Count > 20000) throw new InvalidDataException("Limite complessivo di 20.000 eventi. Scegli meno tracce.");
        }
        return result.OrderBy(e => e.Ms).ToArray();
    }

    public static WebEvent[] Parse(string input, Session session) => Parse(input, session, out _);
    private static WebEvent[] Parse(string input, Session session, out int dropped)
    {
        if (session.Source == "import")
            throw new InvalidOperationException("Usa una sessione acquisita sullo stesso PC della pagina.");
        using var doc = JsonDocument.Parse(input, new JsonDocumentOptions { MaxDepth = 8 });
        var root = doc.RootElement;
        if (root.GetProperty("format").GetString() != "reviewkit-web/1")
            throw new InvalidDataException("Formato web non supportato.");
        dropped = root.TryGetProperty("dropped", out var missed) ? Math.Max(0, missed.GetInt32()) : 0;
        var events = root.GetProperty("events");
        if (events.GetArrayLength() > 20000)
            throw new InvalidDataException("Troppi eventi web.");
        var start = session.StartUtc.ToUnixTimeMilliseconds();
        List<WebEvent> result = [];
        foreach (var row in events.EnumerateArray())
        {
            long timestamp = row.GetProperty("utcMs").GetInt64();
            if (timestamp < start || timestamp >= start + session.DurationMs)
                continue;
            var kind = row.GetProperty("kind").GetString();
            if (kind is not ("click" or "longFrame" or "error" or "rejection" or "http" or "route" or "mark" or "fetch" or "xhr" or "consoleWarn" or "consoleLog" or "consoleError"))
                continue;
            string? label = row.TryGetProperty("label", out var name) ? name.GetString() : null;
            if (kind is not ("click" or "http" or "route" or "mark") || (label != null && !Tag().IsMatch(label)))
                label = null;
            int duration = row.TryGetProperty("durationMs", out var durationProp) ? durationProp.GetInt32() : 0;
            int? status = row.TryGetProperty("status", out var code) ? code.GetInt32() : null;
            if (kind is not ("http" or "fetch" or "xhr")) status = null;
            result.Add(new(timestamp - start, kind, label, Math.Clamp(duration, 0, 3600000), status is >= 100 and <= 599 ? status : null));
        }
        if (result.Count == 0)
            throw new InvalidDataException("Nessun evento coincide con il video. Controlla sessione e orologio.");
        return result.OrderBy(e => e.Ms).ToArray();
    }
}
