using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ClueTape.Core;

public sealed record WebEvent(long Ms, string Kind, string? Label, int DurationMs, int? Status, string? Track = null)
{
    [JsonIgnore] public int Severity => Status >= 500 ? 3 :
        Status >= 400 || Kind is "terminalError" or "consoleError" or "rejection" or "error" ? 2 :
        Kind is "terminalWarning" or "consoleWarn" or "longFrame" ? 1 : 0;
    [JsonIgnore] public bool Problem => Severity > 0;
    [JsonIgnore] public string Description => (Track == null ? "" : $"[{Track}] ") + Detail;
    [JsonIgnore] public string Detail => (Kind switch
    {
        "terminalError" => "Terminal · error",
        "terminalWarning" => "Terminal · warning",
        "terminalLine" => "Terminal · output",
        "consoleError" => "Console · error",
        "consoleWarn" => "Console · warning",
        "consoleLog" => "Console · log",
        "longFrame" => "Long frame",
        "rejection" => "Rejected promise",
        "error" => "JS error",
        "xhr" => "XHR",
        "http" when Track?.StartsWith('H') == true => Status == null ? "Request · status unavailable" : "Request",
        "http" => "HTTP",
        _ => Kind
    }) + (Label == null ? "" : $" {Label}") + (Status == null ? "" : $" · HTTP {Status}") + (DurationMs == 0 ? "" : $" · {DurationMs} ms");
    public override string ToString() => $"{TimeText.Format(Ms)}  ·  {Description}";
}
public sealed record TraceInfo(string Code, string Level, int Filtered, int Dropped,
    bool? Console = null, bool? Network = null, long ShiftMs = 0, int? UncertaintyMs = null,
    bool? NetworkRequested = null, bool? LongFrames = null, bool RelativeToFirst = false, bool? HasSummary = null)
{
    [JsonIgnore] public bool IsHar => Level == "HAR";
    [JsonIgnore] public string Summary => $"{Code} · {Level} · " +
        (IsHar ? "request timing and status only · coverage unknown" : $"filtered {Filtered} · lost {Dropped}") +
        $" · {(RelativeToFirst ? "first event on video" : "offset")} {ShiftMs:+0;-0;0} ms · " +
        (UncertaintyMs is { } u ? $"reported uncertainty ±{u} ms" : "unknown uncertainty") +
        (Console.HasValue ? $" · console {(Console.Value ? "yes" : "no")}" : "") +
        (Network.HasValue ? $" · network {(Network.Value ? "yes" : NetworkRequested == true ? "unavailable" : "off or unavailable")}" : "") +
        (LongFrames.HasValue ? $" · long frames {(LongFrames.Value ? "yes" : "off or unavailable")}" : "") +
        (HasSummary == false ? " · no final counts (legacy, live or interrupted)" : "");
}

public sealed record TraceTrack(TraceInfo Info, WebEvent[] Events, [property:JsonIgnore] long? FirstUtc = null);
public sealed record TraceBundle(TraceInfo[] Sources, WebEvent[] Events)
{
    public long Dropped => Sources.Sum(x => (long)x.Dropped);
    public long Filtered => Sources.Sum(x => (long)x.Filtered);
}

public static partial class WebTrace
{
    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9._-]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Tag();
    internal static bool ValidLabel(string? label) => label != null && Tag().IsMatch(label);

    public static WebEvent[] ReadFiles(string[] paths, Session session) => ReadFiles(paths, session, out _);
    public static WebEvent[] ReadFiles(string[] paths, Session session, out long dropped)
    {
        var set = Align(Inspect(paths, session), session);
        dropped = set.Dropped;
        return set.Events;
    }

    private static void Check(Session session, bool manual = false)
    {
        if (session.Protected) throw new InvalidOperationException("Traces disabled for private ranges.");
        if (session.Source == "import" && !manual) throw new InvalidOperationException("Imported MP4 files require a reference event for each trace.");
    }

    // Keep out-of-range events local until the user confirms each clock adjustment.
    public static TraceTrack[] Inspect(string[] paths, Session session, bool manual = false)
    {
        Check(session, manual);
        if (paths.Length is < 1 or > 6) throw new InvalidDataException("Select 1–6 traces together.");
        var tracks = new List<TraceTrack>();
        foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (stream.Length > 8 * 1024 * 1024) throw new InvalidDataException("Each trace must be 8 MB or smaller.");
            using var reader = new StreamReader(stream);
            int i = tracks.Count + 1;
            var track = Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".har" => NetworkLog(stream,session,$"H{i}"),
                ".jsonl" => Terminal(reader,session,$"T{i}"),
                _ => Browser(reader.ReadToEnd(),session,$"W{i}")
            };
            if (track.Events.Length == 0)
                throw new InvalidDataException($"{track.Info.Code} is empty. Filtered events {track.Info.Filtered}. Check the profile.");
            if (session.Source == "import")
            {
                var first = track.Events[0].Ms;
                track = track with
                {
                    FirstUtc = checked(first + session.StartUtc.ToUnixTimeMilliseconds()),
                    Events = track.Events.Select(e => e with { Ms=checked(e.Ms-first) }).ToArray()
                };
            }
            tracks.Add(track);
        }
        return tracks.ToArray();
    }

    public static TraceBundle Align(TraceTrack[] tracks, Session session)
    {
        Check(session, tracks.All(t => t.FirstUtc.HasValue && t.Info.RelativeToFirst));
        if (tracks.Length is < 1 or > 6) throw new InvalidDataException("Select 1–6 traces.");
        List<WebEvent> result = [];
        foreach (var track in tracks)
        {
            var info = track.Info;
            if (info.ShiftMs is < -86400000 or > 86400000 || info.UncertaintyMs is < 0 or > 86400000)
                throw new InvalidDataException("Offset or uncertainty exceeds 24 hours.");
            int before = result.Count;
            foreach (var e in track.Events)
            {
                long time = checked(e.Ms + info.ShiftMs);
                if (time < 0 || time >= session.DurationMs) continue;
                if (result.Count == 20000)
                    throw new InvalidDataException("Limit of 20,000 total events. Choose fewer traces.");
                result.Add(e with { Ms = time, Track = info.Code });
            }
            if (result.Count == before)
                throw new InvalidDataException($"No events from {info.Code} overlap the video. Check the recording and clock.");
        }
        return new(tracks.Select(t => t.Info).ToArray(), result.OrderBy(e => e.Ms).ToArray());
    }

    private static long Timestamp(JsonElement row)
    {
        long ms = row.GetProperty("utcMs").GetInt64();
        if (ms is < -62135596800000L or > 253402300799999L)
            throw new InvalidDataException("Invalid trace date.");
        return ms;
    }

    private static int Count(JsonElement row, string property)
    {
        if (!row.TryGetProperty(property,out var value)) return 0;
        return value.TryGetInt32(out int count) && count >= 0 ? count :
            throw new InvalidDataException("Invalid event count.");
    }

    private static TraceTrack Terminal(StreamReader reader, Session session, string code)
    {
        if (reader.ReadLine() != "{\"format\":\"reviewkit-terminal/1\"}")
            throw new InvalidDataException("Choose a file created by Trace-Terminal.ps1.");
        var info = new TraceInfo(code, "Terminal", 0, 0, HasSummary:false);
        List<WebEvent> items = [];
        long start = session.StartUtc.ToUnixTimeMilliseconds();
        for (int n = 0; reader.ReadLine() is { } line; n++)
        {
            using var doc = JsonDocument.Parse(line, new JsonDocumentOptions { MaxDepth = 3 });
            var row = doc.RootElement;
            var kind = row.TryGetProperty("kind",out var type) ? type.GetString() : null;
            if (kind == "summary" || (n == 20000 && row.TryGetProperty("dropped",out _)))
            {
                if (!reader.EndOfStream) throw new InvalidDataException("Terminal summary must be the last line.");
                string? level = row.TryGetProperty("level",out var detail) ? detail.GetString() : null;
                info = new(code, level is "Errors" or "Warnings" or "All" ? "Terminal · " + level : "Terminal",
                    Count(row,"filtered"), Count(row,"dropped"), HasSummary:true);
                break;
            }
            if (n >= 20000) throw new InvalidDataException("Too many terminal events.");
            if (kind is "terminalError" or "terminalWarning" or "terminalLine")
                items.Add(new(checked(Timestamp(row) - start),kind,null,0,null));
        }
        return new(info, items.OrderBy(e => e.Ms).ToArray());
    }

    public static WebEvent[] Parse(string input, Session session)
    {
        Check(session);
        return Align([Browser(input,session,"W1")],session).Events;
    }

    private static TraceTrack NetworkLog(Stream stream, Session session, string code)
    {
        try
        {
            // The archive can contain private payloads. Project only these three numeric or time fields.
            using var doc = JsonDocument.Parse(stream, new JsonDocumentOptions { MaxDepth = 32 });
            var entries = doc.RootElement.GetProperty("log").GetProperty("entries");
            if (entries.GetArrayLength() > 20000)
                throw new InvalidDataException("Too many HAR entries. Export a shorter network log.");
            var start = session.StartUtc.ToUnixTimeMilliseconds();
            List<WebEvent> result = [];
            foreach (var row in entries.EnumerateArray())
            {
                var stamp = row.GetProperty("startedDateTime");
                if (!stamp.TryGetDateTimeOffset(out var when) || stamp.GetString() is not { Length: >= 20 } date ||
                    !(date.EndsWith('Z') || date[^6] is '+' or '-'))
                    throw new InvalidDataException("A HAR request has no valid time zone. Export the log again with request dates.");
                var time = row.GetProperty("time").GetDouble();
                var status = row.GetProperty("response").GetProperty("status").GetInt32();
                if (!double.IsFinite(time) || time < -1)
                    throw new InvalidDataException("Invalid HAR request duration.");
                result.Add(new(when.ToUnixTimeMilliseconds() - start, "http", null,
                    (int)Math.Round(Math.Clamp(time,0,3600000)), status is >= 100 and <= 599 ? status : null, code));
            }
            return new(new TraceInfo(code, "HAR", 0, 0, Console:false, Network:true),
                result.OrderBy(e => e.Ms).ToArray());
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or OverflowException)
        {
            throw new InvalidDataException("Invalid HTTP archive. Choose the sanitized HAR export from the Network panel.");
        }
    }

    private static TraceTrack Browser(string input, Session session, string code)
    {
        using var doc = JsonDocument.Parse(input, new JsonDocumentOptions { MaxDepth = 8 });
        var root = doc.RootElement;
        if (root.GetProperty("format").GetString() != "reviewkit-web/1")
            throw new InvalidDataException("Unsupported web trace format.");
        var level = root.TryGetProperty("detail",out var d) ? d.GetString() switch
        {
            "errors" => "Web · errors", "focus" => "Web · actions and warnings", "all" => "Web · all", _ => "Web"
        } : "Web";
        var info = new TraceInfo(code,level,Count(root,"filtered"),Count(root,"dropped"),
            root.TryGetProperty("consoleLevels",out var console) ? console.GetBoolean() : null,
            root.TryGetProperty("network",out var network) ? network.GetBoolean() : null,
            NetworkRequested:root.TryGetProperty("networkRequested",out var requested) ? requested.GetBoolean() : null,
            LongFrames:root.TryGetProperty("longFrames",out var frames) ? frames.GetBoolean() : null);
        var events = root.GetProperty("events");
        if (events.GetArrayLength() > 20000)
            throw new InvalidDataException("Too many web events.");
        var start = session.StartUtc.ToUnixTimeMilliseconds();
        List<WebEvent> result = [];
        foreach (var row in events.EnumerateArray())
        {
            long timestamp = Timestamp(row);
            var kind = row.GetProperty("kind").GetString();
            if (kind is not ("click" or "longFrame" or "error" or "rejection" or "http" or "route" or "mark" or "fetch" or "xhr" or "consoleWarn" or "consoleLog" or "consoleError"))
                continue;
            string? label = row.TryGetProperty("label", out var name) ? name.GetString() : null;
            if (kind is not ("click" or "http" or "route" or "mark") || !ValidLabel(label))
                label = null;
            int duration = row.TryGetProperty("durationMs", out var durationProp) ? durationProp.GetInt32() : 0;
            int? status = row.TryGetProperty("status", out var statusCode) ? statusCode.GetInt32() : null;
            if (kind is not ("http" or "fetch" or "xhr")) status = null;
            result.Add(new(checked(timestamp - start), kind, label, Math.Clamp(duration, 0, 3600000), status is >= 100 and <= 599 ? status : null));
        }
        return new(info, result.OrderBy(e => e.Ms).ToArray());
    }
}
