using System.Text.Json;
using System.Text.RegularExpressions;

namespace ReviewKit.Core;

public sealed record WebEvent(long Ms, string Kind, string? Label, int DurationMs, int? Status);
public static partial class WebTrace
{
    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9._-]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Tag();
    public static WebEvent[] Parse(string input, Session session)
    {
        if (session.Source == "import")
            throw new InvalidOperationException("Usa una sessione acquisita sullo stesso PC della pagina.");
        using var doc = JsonDocument.Parse(input, new JsonDocumentOptions { MaxDepth = 8 });
        var root = doc.RootElement;
        if (root.GetProperty("format").GetString() != "reviewkit-web/1")
            throw new InvalidDataException("Formato web non supportato.");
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
            if (kind is not ("click" or "longFrame" or "error" or "rejection" or "http" or "route" or "mark"))
                continue;
            string? label = row.TryGetProperty("label", out var name) ? name.GetString() : null;
            if (label != null && !Tag().IsMatch(label))
                label = null;
            int duration = row.TryGetProperty("durationMs", out var durationProp) ? durationProp.GetInt32() : 0;
            int? status = row.TryGetProperty("status", out var code) ? code.GetInt32() : null;
            result.Add(new(timestamp - start, kind, label, Math.Clamp(duration, 0, 3600000), status is >= 100 and <= 599 ? status : null));
        }
        if (result.Count == 0)
            throw new InvalidDataException("Nessun evento coincide con il video. Controlla sessione e orologio.");
        return result.OrderBy(e => e.Ms).ToArray();
    }
}
