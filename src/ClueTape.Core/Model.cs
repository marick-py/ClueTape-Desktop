using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClueTape.Core;

public enum LogDetail { Markers, Clicks, Sampled, Frames, Full }
public enum AgentProfile { Quick, Review, Technical }
public enum Outcome { Unchecked, Reproduced, Fixed, NotReproduced }
public enum Category
{
    Bug, Interface, Performance, Note
}
public enum Ink
{
    Arrow, Box
}
public readonly record struct UV(double X, double Y)
{
    public bool Valid => X is >= 0 and <= 1 && Y is >= 0 and <= 1;
    public static UV Clamped(double x, double y) => new(Math.Clamp(x, 0, 1), Math.Clamp(y, 0, 1));
}
public readonly record struct Bounds(int Left, int Top, int Width, int Height)
{
    public bool Valid => Width > 1 && Height > 1;
    // Uniform scaling keeps the starting frame size when the window changes aspect ratio.
    public UV InFrame(UV point, Bounds frame)
    {
        if (!Valid || !frame.Valid || !point.Valid) throw new ArgumentOutOfRangeException();
        var ratio = (double)Width * frame.Height / ((double)Height * frame.Width);
        if (ratio == 1) return point;
        return ratio > 1 ? new(point.X, .5 + (point.Y - .5) / ratio)
                         : new(.5 + (point.X - .5) * ratio, point.Y);
    }
    public UV? Point(int x, int y)
    {
        if (!Valid || x < Left || y < Top || x >= Left + Width || y >= Top + Height)
            return null;
        return new((x - Left) / (double)Width, (y - Top) / (double)Height);
    }
}
public sealed record Annotation(Ink Tool, UV From, UV To);
public sealed class Marker
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long AtMs
    {
        get; set;
    }
    public Category Kind
    {
        get; set;
    }
    public string Note { get; set; } = "";
    public string? Expected { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public Outcome Outcome { get; set; }
    public List<Annotation> Shapes { get; set; } = [];
    public bool Include { get; set; } = true;
    [JsonIgnore] public string Time => TimeText.Format(AtMs);
    [JsonIgnore] public string Caption => TimeText.Title(Kind) + (Include ? "" : "  ·  excluded");
    [JsonIgnore] public string Summary => string.IsNullOrWhiteSpace(Note) ? (Shapes.Count > 0 ? "Marked area" : "Video comment") : Note.ReplaceLineEndings(" ");
}

public sealed record PrivateRange(long From, long Until)
{
    public override string ToString() => $"{TimeText.Format(From)} – {TimeText.Format(Until)}";
}

public sealed class Session
{
    public int Schema { get; set; } = 1;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool PendingVideo { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Fragmented { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Recovered { get; set; }
    [JsonIgnore] public bool CanRecoverVideo => PendingVideo && Fragmented && !Protected && Source != "import";
    [JsonIgnore] public bool NotesOnly => PendingVideo || Protected;
    // Never collapse markers from a truncated recording onto its last readable frame.
    public void VerifyDuration(long previous)
    {
        if (DurationMs <= 0 || previous - DurationMs > 1500 ||
            Markers.Any(m => m.AtMs - DurationMs > 500) || EventOffsetMs > DurationMs ||
            PrivateRanges?.Any(r => r.Until > DurationMs) == true)
            throw new InvalidDataException("This video ends before the saved session. Marker times were preserved.");
        PendingVideo = false;
    }

    public Session PartialCopy(long durationMs)
    {
        Validate();
        if (!CanRecoverVideo || durationMs <= EventOffsetMs)
            throw new InvalidOperationException("This recording is unavailable for partial video recovery.");
        var copy = new Session
        {
            StartUtc = StartUtc, DurationMs = durationMs, Source = Source, TargetFps = TargetFps,
            FirstRead = FirstRead, VideoMbps = VideoMbps, HideCursor = HideCursor, Recovered = true,
            EventOffsetMs = EventOffsetMs, LocalName = "Recovered · " + StartUtc.LocalDateTime.ToString("yyyy-MM-dd HH:mm"),
            Markers = Markers.Where(m=>m.AtMs < durationMs).ToList()
        };
        copy.SetDetail(LogDetail.Markers);
        return copy;
    }
    // Read-only view for failed recordings. No media or external evidence is available.
    public Session SavedNotes()
    {
        Validate();
        var last = Markers.Select(m => m.AtMs).DefaultIfEmpty().Max();
        return new Session
        {
            Id = Id, PendingVideo = true, FirstRead = FirstRead, Source = Source,
            DurationMs = Math.Max(DurationMs, checked(last + 1)), Schema = Schema,
            PrivateRanges = PrivateRanges, Markers = Markers
        };
    }
    public List<PrivateRange>? PrivateRanges { get; set; }
    [JsonIgnore] public bool Protected => PrivateRanges is { Count: > 0 };
    public bool IsPrivate(long ms) => PrivateRanges?.Exists(r => ms >= r.From && ms < r.Until) == true;
    public bool Shared(Marker m) => m.Include && !IsPrivate(Math.Clamp(m.AtMs, 0, Math.Max(0, DurationMs - 1)));

    public void Protect(long from, long until)
    {
        if (from < 0 || from >= until || until > DurationMs)
            throw new InvalidDataException("Choose a valid range within the recording.");
        PrivateRanges ??= [];
        PrivateRanges.Add(new(from, until));
        Schema = 2; // Older readers must reject protected sessions, not silently drop the rules.
        foreach (var m in Markers.Where(m => IsPrivate(m.AtMs))) m.Include = false;
    }
    public void Unprotect(PrivateRange range)
    {
        PrivateRanges?.Remove(range);
        if (!Protected) { PrivateRanges = null; Schema = 1; }
    }
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset StartUtc { get; set; } = DateTimeOffset.UtcNow;
    public long DurationMs
    {
        get; set;
    }
    // User-entered library label, deliberately absent from every export model.
    public string? LocalName { get; set; }
    public string Source { get; set; } = "window";
    public int TargetFps { get; set; } = 60;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int VideoMbps { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool HideCursor { get; set; }
    public bool Microphone
    {
        get; set;
    }
    public bool SystemAudio
    {
        get; set;
    }
    // The pointer flag stays readable by clients predating the detail selector.
    public LogDetail? Detail { get; set; }
    [JsonIgnore] public LogDetail Recording => Source == "import" ? LogDetail.Markers :
        Detail ?? (Pointer ? LogDetail.Full : LogDetail.Frames);
    [JsonIgnore] public bool FrameLog => Recording is LogDetail.Frames or LogDetail.Full;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool MouseUnavailable { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public AgentProfile FirstRead { get; set; }
    public void SetDetail(LogDetail detail)
    {
        Detail = detail;
        Pointer = detail is LogDetail.Clicks or LogDetail.Sampled or LogDetail.Full;
    }
    public bool Pointer
    {
        get; set;
    }
    public bool HardwareRequested
    {
        get; set;
    }
    public int VideoWidth
    {
        get; set;
    }
    public int VideoHeight
    {
        get; set;
    }
    // A callback is one update. The encoder can duplicate frames for a static scene.
    public static bool SparseUpdates(long count, long elapsedMs, int fps) =>
        elapsedMs >= 8000 && count * 4000d < elapsedMs * (double)fps;
    [JsonIgnore] public bool FewUpdates => !NotesOnly && Source != "import" && FramesObserved > 0 &&
        SparseUpdates(FramesObserved, DurationMs - EventOffsetMs, TargetFps);
    internal const string UpdateWarning = "Few video updates. Check playback before inferring a missing response.";
    // Nominal CBR with 128 kb/s AAC and 5% headroom for the container and events.
    public static long MinutesLeft(long freeBytes, int reserveMb, int mbps, bool audio) =>
        (long)(Math.Max(0, freeBytes - reserveMb * 1_000_000L) / ((mbps + (audio ? .128 : 0)) * 7_500_000 * 1.05));
    public long FramesObserved
    {
        get; set;
    }
    public long EventsLost
    {
        get; set;
    }
    // Private events.jsonl stays on the callback clock. Older sessions have zero offset.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public long EventOffsetMs { get; set; }
    public List<Marker> Markers { get; set; } = [];

    public Marker Add(long ms, Category kind, string note = "", Annotation? shape = null)
    {
        var item = new Marker { Include = !IsPrivate(ms), AtMs = Math.Max(0, ms), Kind = kind, Note = note };
        if (shape != null)
            item.Shapes.Add(shape);
        Markers.Add(item);
        return item;
    }

    public void Validate()
    {
        if (!Enum.IsDefined(FirstRead) || Detail is { } level &&
            (!Enum.IsDefined(level) || Pointer != (level is LogDetail.Clicks or LogDetail.Sampled or LogDetail.Full)))
            throw new InvalidDataException("Invalid capture profile.");
        if (Schema != (Protected ? 2 : 1) || PrivateRanges?.Any(r => r == null || r.From < 0 || r.From >= r.Until || r.Until > DurationMs) == true || VideoMbps is not (0 or 4 or 10 or 18 or 30) || DurationMs < 0 || EventOffsetMs < 0 || EventOffsetMs > DurationMs || Markers is null || Source is not ("window" or "monitor" or "import"))
            throw new InvalidDataException("Unsupported session.");
        foreach (var m in Markers)
        {
            if (m is null || m.AtMs is < 0 or long.MaxValue || m.Note is null || m.Shapes is null || !Enum.IsDefined(m.Kind) || !Enum.IsDefined(m.Outcome)
                || m.Shapes.Any(a => a == null || !Enum.IsDefined(a.Tool) || !a.From.Valid || !a.To.Valid))
                throw new InvalidDataException("Damaged marker.");
        }
    }
}

public static class TimeText
{
    public static string Format(long ms)
    {
        ms = Math.Max(ms, 0);
        return FormattableString.Invariant($"{ms / 3600000:00}:{ms / 60000 % 60:00}:{ms / 1000 % 60:00}.{ms % 1000:000}");
    }
    public static string Detail(LogDetail level) => level switch
    {
        LogDetail.Markers => "Markers only",
        LogDetail.Clicks => "Clicks and scroll",
        LogDetail.Sampled => "Pointer path at 10 Hz",
        LogDetail.Frames => "Frame times only",
        _ => "Mouse and frame times"
    };

    public static string Result(Outcome state) => state switch
    {
        Outcome.Reproduced => "Reproduced",
        Outcome.Fixed => "Fixed",
        Outcome.NotReproduced => "Not reproduced",
        _ => "Unchecked"
    };
    public static string Title(Category c) => c switch
    {
        Category.Bug => "Bug",
        Category.Interface => "Interface",
        Category.Performance => "Performance",
        _ => "Note"
    };
}

public sealed record Trace(long Ms, string Event, UV? Cursor = null, long? Frame = null, int? Delta = null, string? Detail = null);
public static class Disk
{
    public static string Archive(string parent)
    {
        // Keep the same library as the previous build. Never move a recording on upgrade.
        foreach (var name in new[] { "ReviewKit", "OrmaLoop" })
        {
            string previous = Path.Combine(parent, name);
            if (Directory.Exists(previous)) return previous;
        }
        return Path.Combine(parent, "ClueTape");
    }
    public const string Manifest = "session.json", Video = "recording.mp4", Log = "events.jsonl";
    public static readonly JsonSerializerOptions Compact = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, false) },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
    public static readonly JsonSerializerOptions Pretty = new(Compact) { WriteIndented = true };

    public static string Create(string root)
    {
        var path = Path.Combine(root, $"RK-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..8]}");
        Directory.CreateDirectory(path);
        return path;
    }
    public static FileStream BeginReview(string dir)
    {
        try
        {
            // Share the lease with the previous editor, including across an upgrade.
            return new FileStream(Path.Combine(dir, ".ormaloop.lock"), FileMode.CreateNew,
                FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
        }
        catch (IOException ex)
        {
            throw new IOException("The session is already open or the folder is read-only. Close other reviews and try again.", ex);
        }
    }
    public static Session Load(string dir)
    {
        var file = Path.Combine(dir, Manifest);
        var s = JsonSerializer.Deserialize<Session>(File.ReadAllText(file), Compact) ?? throw new InvalidDataException("Empty session.");
        s.Validate();
        return s;
    }
    public static void Save(string dir, Session session)
    {
        session.Validate();
        SaveJson(Path.Combine(dir, Manifest), session);
    }
    internal static void SaveJson<T>(string file, T data)
    {
        var temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(data, Pretty));
            File.Move(temp, file, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
