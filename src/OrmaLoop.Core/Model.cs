using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OrmaLoop.Core;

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
    public List<Annotation> Shapes { get; set; } = [];
    public bool Include { get; set; } = true;
    [JsonIgnore] public string Time => TimeText.Format(AtMs);
    [JsonIgnore] public string Caption => TimeText.Title(Kind) + (Include ? "" : "  ·  esclusa");
    [JsonIgnore] public string Summary => string.IsNullOrWhiteSpace(Note) ? (Shapes.Count > 0 ? "Area indicata" : "Commento nel video") : Note.ReplaceLineEndings(" ");
}

public sealed record PrivateRange(long From, long Until)
{
    public override string ToString() => $"{TimeText.Format(From)} – {TimeText.Format(Until)}";
}

public sealed class Session
{
    public int Schema { get; set; } = 1;
    public List<PrivateRange>? PrivateRanges { get; set; }
    [JsonIgnore] public bool Protected => PrivateRanges is { Count: > 0 };
    public bool IsPrivate(long ms) => PrivateRanges?.Exists(r => ms >= r.From && ms < r.Until) == true;
    public bool Shared(Marker m) => m.Include && !IsPrivate(Math.Clamp(m.AtMs, 0, Math.Max(0, DurationMs - 1)));

    public void Protect(long from, long until)
    {
        if (from < 0 || from >= until || until > DurationMs)
            throw new InvalidDataException("Scegli un intervallo valido nel filmato.");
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
        if (Schema != (Protected ? 2 : 1) || PrivateRanges?.Any(r => r == null || r.From < 0 || r.From >= r.Until || r.Until > DurationMs) == true || VideoMbps is not (0 or 4 or 10 or 18 or 30) || DurationMs < 0 || EventOffsetMs < 0 || EventOffsetMs > DurationMs || Markers is null || Source is not ("window" or "monitor" or "import"))
            throw new InvalidDataException("Sessione non supportata.");
        foreach (var m in Markers)
        {
            if (m is null || m.AtMs < 0 || m.Note is null || m.Shapes is null || !Enum.IsDefined(m.Kind)
                || m.Shapes.Any(a => a == null || !Enum.IsDefined(a.Tool) || !a.From.Valid || !a.To.Valid))
                throw new InvalidDataException("Segnalazione danneggiata.");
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
    public static string Title(Category c) => c switch
    {
        Category.Bug => "Bug",
        Category.Interface => "Interfaccia",
        Category.Performance => "Prestazioni",
        _ => "Nota"
    };
}

public sealed record Trace(long Ms, string Event, UV? Cursor = null, long? Frame = null, int? Delta = null, string? Detail = null);
public static class Disk
{
    public static string Archive(string parent)
    {
        var previous = Path.Combine(parent, "ReviewKit");
        return Directory.Exists(previous) ? previous : Path.Combine(parent, "OrmaLoop");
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
            return new FileStream(Path.Combine(dir, ".ormaloop.lock"), FileMode.CreateNew,
                FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
        }
        catch (IOException ex)
        {
            throw new IOException("Sessione già aperta o cartella non scrivibile. Chiudi le altre revisioni e riprova.", ex);
        }
    }
    public static Session Load(string dir)
    {
        var file = Path.Combine(dir, Manifest);
        var s = JsonSerializer.Deserialize<Session>(File.ReadAllText(file), Compact) ?? throw new InvalidDataException("Sessione vuota.");
        s.Validate();
        return s;
    }
    public static void Save(string dir, Session session)
    {
        session.Validate();
        var file = Path.Combine(dir, Manifest);
        var temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(session, Pretty));
            File.Move(temp, file, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
