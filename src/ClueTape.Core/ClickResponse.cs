namespace ClueTape.Core;

// Only an explicit post-recording check supplies these four low-resolution frames.
public static class ClickResponse
{
    public const int Side = 192;
    public const int Before = 120;
    public static ReadOnlySpan<int> After => [150, 500, 1200];

    public static bool Available(Session session, Moment moment) =>
        !session.NotesOnly && moment.IsClick && moment.Ms >= Before && moment.Ms < session.DurationMs - After[^1];

    public static bool Changed(ReadOnlySpan<byte> original, ReadOnlySpan<byte> next, int width, int height, UV? cursor)
    {
        if (width is < 1 or > Side || height is < 1 or > Side ||
            original.Length != width * height * 3 || next.Length != original.Length)
            throw new InvalidDataException("Frames cannot be compared at this resolution.");

        // A small dense change can be more informative than scattered codec noise.
        Span<int> tiles = stackalloc int[12 * 9];
        tiles.Clear();
        int localized = Math.Max(6, width * height / (tiles.Length * 10));
        int overall = Math.Max(16, width * height / 200);
        int changed = 0;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (cursor is { Valid: true } p && Math.Abs(p.X * width - x) <= 3 && Math.Abs(p.Y * height - y) <= 3)
                continue;
            int k = (y * width + x) * 3;
            if (Math.Abs(original[k] - next[k]) < 36 && Math.Abs(original[k+1] - next[k+1]) < 36 &&
                Math.Abs(original[k+2] - next[k+2]) < 36) continue;
            if (++changed >= overall || ++tiles[y * 9 / height * 12 + x * 12 / width] >= localized) return true;
        }
        return false;
    }

    public static string Describe(Session session, Moment click, ExportOptions options, ReadOnlySpan<bool> changed)
    {
        if (!Available(session,click) || changed.Length != After.Length)
            throw new InvalidOperationException("Choose a click with at least 120 ms before it and 1.2 s after it.");
        int first = changed.IndexOf(true);
        var visual = first < 0 ? "No clear change in the samples." :
            $"First visible difference at +{After[first]} ms. " +
            (changed[^1] ? "Last sample differs." : "Last sample looks like the initial one.");
        var result = $"{click.Reason} at {TimeText.Format(click.Ms)} · samples −120, +150, +500, +1200 ms. {visual}";
        if (session.FewUpdates) result += " " + Session.UpdateWarning;
        if (options.Web == null) result += " No traces attached.";
        else
        {
            var signals = options.Web.Where(e => e.Ms >= click.Ms && e.Ms <= click.Ms + After[^1]).ToArray();
            var error = signals.Where(e => e.Severity >= 2).MaxBy(e => e.Severity);
            int network = signals.Count(e => e.Kind is "http" or "fetch" or "xhr");
            result += $" Nearby trace data (approx.) · request starts {network}, errors {signals.Count(e => e.Severity >= 2)}.";
            if (error != null) result += $" {error.Description} at ~{TimeText.Format(error.Ms)}.";
            if (options.Sources is { } sources)
            {
                if (sources.Any(t => t.Network == false && t.NetworkRequested == true)) result += " Network observer unavailable.";
                else if (sources.Any(t => t.Network == false)) result += " Some network capture off or unavailable.";
                if (sources.Any(t => t.Console == false)) result += " Some console capture off.";
                if (sources.Any(t => t.Filtered > 0)) result += " Trace filters active.";
                if (sources.Any(t => t.IsHar)) result += " HAR coverage unknown.";
                if (sources.Any(t => t.HasSummary == false)) result += " Terminal counts unconfirmed.";
            }
        }
        if (session.EventsLost > 0 || options.DiagnosticsLost > 0) result += " Events missing.";
        return result + " Samples can miss changes. Timing alone cannot establish cause.";
    }
}
