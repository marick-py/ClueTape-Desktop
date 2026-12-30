namespace ClueTape.Core;

public enum Allowance { Standard, Small, Medium }
public sealed record Delivery(int Characters, int Images, long Pixels, long VideoMs, int Signals)
{
    public string Summary => $"{Characters:N0} characters · {Images} PNG ({Pixels / 1e6:0.##} MP) · {VideoMs / 1000d:0.#} s of video · {Signals} diagnostic events";

    public static Delivery? Maximum(Allowance allowance) => allowance switch
    {
        Allowance.Standard => null,
        Allowance.Small => new(2000, 2, 2_500_000, 15000, 50),
        Allowance.Medium => new(6000, 6, 12_500_000, 60000, 300),
        _ => throw new InvalidDataException("Unknown profile.")
    };

    public static (int Width, int Height) FitImage(int width, int height, int maxSide)
    {
        if (Math.Max(width, height) <= maxSide) return (width, height);
        double ratio = (double)maxSide / Math.Max(width, height);
        return (Math.Max(1, (int)Math.Round(width * ratio)), Math.Max(1, (int)Math.Round(height * ratio)));
    }

    // Round inward so adjacent pixels never enter a cropped export.
    public static Bounds? FirstBox(Marker marker, int width, int height)
    {
        if (marker.Shapes.FirstOrDefault(a => a.Tool == Ink.Box) is not { } box) return null;
        int left = (int)Math.Ceiling(width * Math.Min(box.From.X, box.To.X));
        int top = (int)Math.Ceiling(height * Math.Min(box.From.Y, box.To.Y));
        int right = (int)Math.Floor(width * Math.Max(box.From.X, box.To.X));
        int bottom = (int)Math.Floor(height * Math.Max(box.From.Y, box.To.Y));
        if (!box.From.Valid || !box.To.Valid || right - left < 2 || bottom - top < 2)
            throw new InvalidDataException($"Box too small at {marker.Time}. Enlarge it in the editor.");
        return new(left, top, right - left, bottom - top);
    }

    public static Delivery Estimate(Session session, Segment[] clips, ExportOptions options)
    {
        var detailed = options.Package == Package.Clips;
        if (session.Protected && (options.Package != Package.Text || options.CopyFullVideo))
            throw new InvalidOperationException("With private ranges, you can only export a text summary.");
        int n = options.Package == Package.Text ? 0 : clips.Length;
        var width = session.VideoWidth;
        var height = session.VideoHeight;
        if (!detailed) (width, height) = FitImage(width, height, 1024);
        var signals = session.Protected ? 0 : detailed
            ? clips.Sum(c => options.Web?.Count(e => c.Contains(e.Ms)) ?? 0)
            : options.Web?.Count(e => clips.Any(c => c.Contains(e.Ms))) ?? 0;
        var chars = detailed ? Exporter.Markdown(Exporter.Index(session, clips, options)).Length
            : Brief.Build(session, clips, options).Length;
        var duration = detailed ? clips.Sum(c => c.Length) + (options.CopyFullVideo ? session.DurationMs : 0) : 0;
        return new(chars, n, checked((long)n * width * height), duration, signals);
    }

    public void Check(ExportOptions options)
    {
        if (Maximum(options.Allowance) is not { } max) return;
        if (options.Package == Package.Clips && (options.CopyFullVideo || options.WithEvents))
            throw new InvalidOperationException("With a limit enabled, turn off events and full video or choose a summary.");
        List<string> excess = [];
        if (Characters > max.Characters) excess.Add($"{Characters:N0}/{max.Characters:N0} characters");
        if (Images > max.Images) excess.Add($"{Images}/{max.Images} images");
        if (Pixels > max.Pixels) excess.Add($"{Pixels:N0}/{max.Pixels:N0} pixels");
        if (VideoMs > max.VideoMs) excess.Add($"{VideoMs / 1000d:0.###}/{max.VideoMs / 1000d:0} seconds");
        if (Signals > max.Signals) excess.Add($"{Signals}/{max.Signals} events");
        if (excess.Count > 0)
            throw new InvalidOperationException($"Limit exceeded · {string.Join(", ", excess)}. Reduce the scope or switch profiles.");
    }
}
