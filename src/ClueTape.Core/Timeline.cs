using System.Globalization;
using System.Text.RegularExpressions;

namespace ClueTape.Core;

public record Segment(string Id, Marker Marker, long From, long Until, long Position)
{
    public long Length => Until - From;
    public bool Contains(long ms) => ms >= From && ms < Until;
}
public static class Timeline
{
    public static Segment[] Plan(Session session, int preSec, int postSec)
    {
        session.Validate();
        long length = session.DurationMs;
        if (length <= 0)
            throw new InvalidOperationException("Video duration unavailable.");
        if (preSec is < 1 or > 60 || postSec is < 1 or > 60)
            throw new ArgumentOutOfRangeException(nameof(preSec), "Use 1–60 seconds.");
        var selected = session.Markers.Where(session.Shared).OrderBy(m => m.AtMs).ToArray();
        if (selected.Length == 0)
            throw new InvalidOperationException("Select at least one marker to share.");
        return selected.Select((m, i) =>
        {
            long t = Math.Min(length - 1, m.AtMs), start = Math.Max(0, t - preSec * 1000L);
            return new Segment($"R{i + 1:D3}", m, start, Math.Min(length, t + postSec * 1000L), t - start);
        }).ToArray();
    }
}

public record Cue(long From, long Until, string Text)
{
    [System.Text.Json.Serialization.JsonIgnore] public SpokenWord[]? Words { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public Guid? Owner { get; init; }
}
public static partial class Captions
{
    [GeneratedRegex(@"^(?<a>\d{1,3}:\d\d:\d\d[.,]\d{3})\s+-->\s+(?<b>\d{1,3}:\d\d:\d\d[.,]\d{3})")]
    private static partial Regex Timing();
    public static IReadOnlyList<Cue> Read(string input)
    {
        static long Parse(string value)
        {
            var f = value.Split(':', ',', '.').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            if (f[1] > 59 || f[2] > 59)
                throw new InvalidDataException("Invalid SRT timestamp.");
            return ((f[0] * 60L + f[1]) * 60 + f[2]) * 1000 + f[3];
        }
        var result = new List<Cue>();
        using var lines = new StringReader(input.TrimStart('\uFEFF'));
        while (lines.ReadLine() is { } line)
        {
            var match = Timing().Match(line.Trim());
            if (!match.Success)
                continue;
            var a = Parse(match.Groups["a"].Value);
            var b = Parse(match.Groups["b"].Value);
            List<string> text = [];
            while (lines.ReadLine() is { } s && !string.IsNullOrWhiteSpace(s))
                text.Add(s.Trim());
            if (a < b && text.Count > 0)
                result.Add(new(a, b, string.Join(" ", text)));
        }
        return result.Count > 0 ? result : throw new InvalidDataException("No SRT cues with valid timestamps found.");
    }
    public static IEnumerable<Cue> Within(IEnumerable<Cue> cues, Segment clip)
        => cues.Where(c => (c.Owner == null || c.Owner == clip.Marker.Id) && c.From < clip.Until && c.Until > clip.From)
               .Select(c => new Cue(Math.Max(c.From - clip.From, 0), Math.Min(c.Until - clip.From, clip.Length), c.Text));
}
