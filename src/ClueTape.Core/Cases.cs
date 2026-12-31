using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ClueTape.Core;

public enum EvidenceKind { Photo, Video, Voice }
public enum DrawTool { Arrow, Box, Pen, Mask }
public sealed record Drawing(DrawTool Tool, UV[] Points, long Start = 0, long? End = null);
public sealed record CaseNote(Guid Id, long Time, string Text, Guid[] References);
public sealed record VoiceLine(long From, long Until, string Text, SpokenWord[]? Words);
public sealed record PrivateSpan(long From, long Until);
public sealed record CaseSignals(Guid Anchor, WebEvent[] Events, long Dropped, long Omitted)
{
    public static CaseSignals Summarize(CaseAsset anchor,TraceBundle trace)
    {
        var matches=trace.Events.Where(e=>e.Problem && e.Ms>=anchor.Time-10_000 &&
            e.Ms<anchor.Time+anchor.Duration+5_000).OrderByDescending(e=>e.Severity).ThenBy(e=>e.Ms).ToArray();
        if(matches.Length==0) throw new InvalidDataException("No warning or error overlaps the selected capture. Check the trace clock.");
        var events=matches.Take(12).Select(e=>e with { Label=null }).ToArray();
        return new(anchor.Id,events,trace.Dropped,matches.Length-events.Length);
    }
}

public sealed class CaseAsset
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid Source { get; init; }
    public int Number { get; init; }
    public EvidenceKind Kind { get; init; }
    public long Time { get; set; }
    public long Duration { get; set; }
    public long CheckedUntil { get; set; }
    public bool LocalOnly { get; set; }
    public string? Digest { get; set; }
    public long Offset { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public Bounds? Crop { get; set; }
    public Drawing[] Ink { get; set; } = [];
    public VoiceLine[]? Speech { get; set; }
    public Guid[] References { get; set; } = [];
    public bool Imported { get; init; }
    public bool HasAudio { get; set; }
    public bool Include { get; set; }
    public int Revision { get; set; }
    [JsonIgnore] public string Extension => Kind switch { EvidenceKind.Photo => ".png", EvidenceKind.Video => ".mp4", _ => ".wav" };
    [JsonIgnore] public string FileName => Id.ToString("N") + Extension;
    public override string ToString() => $"@{Number}  {Kind}";
}

public sealed partial class ReportCase
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public int Number { get; init; }
    public int Next { get; set; } = 1;
    public string Title { get; set; } = "";
    public string Draft { get; set; } = "";
    public Guid? Editing { get; set; }
    public Category Kind { get; set; }
    public bool Done { get; set; }
    public bool Include { get; set; } = true;
    public Outcome Verification { get; set; }
    public CaseSignals? Signals { get; set; }
    public List<CaseAsset> Items { get; init; } = [];
    public List<CaseNote> Notes { get; init; } = [];
    [JsonIgnore] public string Label => $"C{Number:000}";
    public override string ToString() => $"{Label}   {(Title.Length == 0 ? Kind : Title)}{(Done ? "  ✓" : "")}";

    [GeneratedRegex(@"(?<![\p{L}\p{N}_.@])@([0-9]+)(?![\p{L}\p{N}_])")]
    private static partial Regex Mention();
    public Guid[] Resolve(string text) => Mention().Matches(text).Select(m =>
        int.TryParse(m.Groups[1].Value, out var n) && Items.Find(i => i.Number == n) is { } item
            ? item.Id : throw new InvalidDataException("Choose a valid attachment from this case.")).Distinct().ToArray();
    public void Post(long time)
    {
        string text = Draft.Trim();
        if (text.Length == 0) throw new InvalidDataException("Write a comment first.");
        var ids = Resolve(text);
        if (Editing is Guid id)
        {
            int at = Notes.FindIndex(n => n.Id == id);
            if (at < 0) throw new InvalidDataException("The selected comment is missing.");
            Notes[at] = Notes[at] with { Text = text, References = ids };
        }
        else Notes.Add(new(Guid.NewGuid(), time, text, ids));
        Draft = "";
        Editing = null;
    }
}

public sealed record PendingEvidence(Guid Owner, CaseAsset Item);
public sealed class CaseSession
{
    public string Schema { get; init; } = "cluetape-case/1";
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Project { get; set; } = "";
    public string Name { get; set; } = "";
    public string Objective { get; set; } = "Triage";
    public string Instructions { get; set; } = "";
    public string Language { get; set; } = "English";
    public int Revision { get; set; }
    public long SavedTime { get; set; }
    public Guid? Active { get; set; }
    public List<ReportCase> Cases { get; init; } = [];
    public List<PendingEvidence> Pending { get; init; } = [];
    public List<PrivateSpan> Private { get; init; } = [];
    [JsonIgnore] public ReportCase? Current => Cases.Find(c => c.Id == Active);

    public ReportCase NewCase()
    {
        var c = new ReportCase { Number = Cases.Count + 1 };
        Cases.Add(c);
        Active = c.Id;
        return c;
    }

    public bool Protected(long time, long length = 0) =>
        Private.Any(p => time < p.Until && checked(time + Math.Max(1, length)) > p.From);
    public bool Protected(CaseAsset item) => item.LocalOnly ||
        Protected(item.Time, Math.Max(item.Duration, item.CheckedUntil - item.Time));

    internal void Validate()
    {
        static void Require(bool ok)
        {
            if (!ok) throw new InvalidDataException("Invalid case data. The original has been preserved.");
        }
        Require(Schema == "cluetape-case/1" && Id != Guid.Empty && SavedTime >= 0 && Revision >= 0);
        Require(Project != null && Name != null && Objective != null && Instructions != null && Language != null);
        Require(Active is null || Current != null);
        Require(Private.All(p => p.From >= 0 && p.Until > p.From));
        var ids = new HashSet<Guid> { Guid.Empty, Id };
        Require(Pending.All(p => Cases.Exists(c => c.Id == p.Owner)));
        foreach (var c in Cases)
        {
            Require(ids.Add(c.Id) && c.Number > 0 && c.Number <= Cases.Count && c.Title != null && c.Draft != null && c.Next > 0);
            Require(c.Editing is null || c.Notes.Exists(n => n.Id == c.Editing));
            if(c.Signals is { } signals)
                Require(signals.Events.Length is > 0 and <= 12 && signals.Dropped>=0 && signals.Omitted>=0 &&
                    c.Items.Exists(i=>i.Id==signals.Anchor) &&
                    signals.Events.All(e=>e.Label==null && e.Ms>=0 && e.DurationMs>=0 && e.Problem &&
                        e.Track is [ 'T' or 'W' or 'H', >= '1' and <= '6' ] &&
                        e.Kind is "http" or "xhr" or "fetch" or "terminalWarning" or "terminalError" or "error" or
                            "consoleWarn" or "consoleError" or "rejection" or "longFrame"));
            HashSet<int> numbers = [];
            foreach (var item in c.Items.Concat(Pending.Where(p => p.Owner == c.Id).Select(p => p.Item)))
            {
                Require(ids.Add(item.Id) && numbers.Add(item.Number) && item.Number > 0 && item.Number < c.Next);
                Require(item.Time >= 0 && item.Duration >= 0 && item.Duration < long.MaxValue - item.Time && item.Offset >= 0);
                Require(item.CheckedUntil >= 0 && (item.CheckedUntil == 0 || item.CheckedUntil >= item.Time));
                Require(!c.Items.Contains(item) || item.Digest is { Length:64 });
                Require(item.Width >= 0 && item.Height >= 0 && (long)item.Width * item.Height <= 80_000_000);
                if (item.Crop is Bounds b)
                    Require(b.Valid && b.Left >= 0 && b.Top >= 0 && b.Left <= item.Width - b.Width && b.Top <= item.Height - b.Height);
                Require(item.Ink.All(d => d.Points.Length >= 2 && d.Points.All(p => p.Valid) && d.Start >= 0 && (d.End == null || d.End >= d.Start)));
                Require(item.References.All(r => r != item.Id && c.Items.Exists(e => e.Id == r)));
                Require(item.Speech == null || item.Kind == EvidenceKind.Voice && item.Speech.All(l =>
                    l.From >= 0 && l.Until >= l.From && l.Until <= item.Duration && l.Text != null));
            }
            foreach (var n in c.Notes)
                Require(ids.Add(n.Id) && n.Time >= 0 && n.References.SequenceEqual(c.Resolve(n.Text)));
        }
        Require(Cases.Select(c => c.Number).Distinct().Count() == Cases.Count);
    }
}

public sealed class CaseStore : IDisposable
{
    public const string Manifest = "case-session.json";
    public string Folder { get; }
    public CaseSession Data { get; }
    private readonly FileStream lease;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly long epoch;
    public Guid Source { get; } = Guid.NewGuid();
    public DateTimeOffset AnchorUtc { get; }
    public long SegmentStart=>epoch;
    public long Now => checked(epoch + clock.ElapsedMilliseconds);

    public static CaseStore Create(string root, string project, string name)
    {
        var folder = Path.Combine(root, "CT-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return new(folder, new() { Project = project, Name = name });
    }
    public CaseStore(string folder) : this(folder, null) { }
    private CaseStore(string folder, CaseSession? data)
    {
        Folder = Path.GetFullPath(folder);
        NoLink(Folder);
        lease = Disk.BeginReview(Folder);
        try
        {
            Data = data ?? Read(Folder);
            epoch = Math.Max(Data.SavedTime, Data.Cases.SelectMany(c => c.Items)
                .Select(i => i.Time + i.Duration).DefaultIfEmpty().Max()) + 1;
            AnchorUtc=DateTimeOffset.UtcNow.AddMilliseconds(-Now);
            if (data != null) Save();
        }
        catch { lease.Dispose(); throw; }
    }
    internal static void NoLink(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Linked paths are unavailable in a case library.");
    }
    public static CaseSession Read(string folder)
    {
        NoLink(folder);
        var path = Path.Combine(folder, Manifest);
        NoLink(path);
        if (new FileInfo(path).Length > MaxBytes) throw new InvalidDataException("Case file is too large.");
        try
        {
            var data = JsonSerializer.Deserialize<CaseSession>(File.ReadAllBytes(path), Disk.Compact)
                ?? throw new InvalidDataException("Empty case file.");
            data.Validate();
            return data;
        }
        catch (Exception ex) when (ex is JsonException or NullReferenceException or ArgumentNullException)
        { throw new InvalidDataException("Unreadable case file.", ex); }
    }

    private const int MaxBytes = 32 * 1024 * 1024;
    public void Save()
    {
        Data.Validate();
        Data.SavedTime = Now;
        Data.Revision++;
        var bytes = JsonSerializer.SerializeToUtf8Bytes(Data, Disk.Compact);
        if (bytes.Length > MaxBytes) throw new InvalidDataException("Case file is too large. Start a new session.");
        var path = Path.Combine(Folder, Manifest);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            f.Write(bytes);
            f.Flush(true);
        }
        File.Move(temp, path, true);
    }
    public string Original(CaseAsset item) => Path.Combine(Folder, item.FileName);
    public async Task<FileStream> Verified(CaseAsset item, CancellationToken token)
    {
        var path = Original(item);
        NoLink(path);
        var input = File.OpenRead(path);
        try
        {
            if (Convert.ToHexString(await SHA256.HashDataAsync(input, token)) != item.Digest)
                throw new InvalidDataException("This original changed. Import it separately and review any masks.");
            input.Position = 0;
            return input;
        }
        catch { input.Dispose(); throw; }
    }
    public string Staging(CaseAsset item) => Path.Combine(Folder, item.Id.ToString("N") + ".partial" + item.Extension);
    public PendingEvidence Begin(ReportCase c, EvidenceKind kind, bool imported = false)
    {
        if (!Data.Cases.Contains(c)) throw new InvalidOperationException("Unknown case.");
        var p = new PendingEvidence(c.Id, new CaseAsset { Number = c.Next++, Kind = kind, Time = Now,
            Source = Source, Imported = imported, Include = kind == EvidenceKind.Photo });
        Data.Pending.Add(p);
        try { Save(); }
        catch { Data.Pending.Remove(p); throw; }
        return p;
    }
    public void Cancel(PendingEvidence p)
    {
        Data.Pending.Remove(p);
        Save();
    }
    public async Task Commit(PendingEvidence p)
    {
        if (!Data.Pending.Contains(p)) throw new InvalidOperationException("Unknown pending file.");
        var c = Data.Cases.Single(c => c.Id == p.Owner);
        var item = p.Item;
        var stage = Staging(item);
        var path = Original(item);
        if (File.Exists(stage))
        {
            NoLink(stage);
            if (new FileInfo(stage).Length == 0) throw new InvalidDataException("Empty attachment.");
            File.Move(stage, path);
        }
        NoLink(path);
        if (new FileInfo(path).Length == 0) throw new InvalidDataException("Empty attachment.");
        using var source = File.OpenRead(path);
        item.Digest = Convert.ToHexString(await SHA256.HashDataAsync(source));
        Data.Pending.Remove(p);
        c.Items.Add(item);
        try { Save(); }
        catch { c.Items.Remove(item); Data.Pending.Add(p); throw; }
    }
    public void Dispose() => lease.Dispose();
}
