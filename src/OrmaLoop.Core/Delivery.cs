namespace OrmaLoop.Core;

public enum Allowance { Standard, Small, Medium }
public sealed record Delivery(int Characters, int Images, long Pixels, long VideoMs, int Signals)
{
    public string Summary => $"{Characters:N0} caratteri · {Images} PNG ({Pixels / 1e6:0.##} MP) · {VideoMs / 1000d:0.#} s video · {Signals} eventi diagnostici";

    public static Delivery? Maximum(Allowance allowance) => allowance switch
    {
        Allowance.Standard => null,
        Allowance.Small => new(2000, 2, 2_500_000, 15000, 50),
        Allowance.Medium => new(6000, 6, 12_500_000, 60000, 300),
        _ => throw new InvalidDataException("Profilo non riconosciuto.")
    };

    public static Delivery Estimate(Session session, Segment[] clips, ExportOptions options)
    {
        var detailed = options.Package == Package.Clips;
        if (session.Protected && (options.Package != Package.Text || options.CopyFullVideo))
            throw new InvalidOperationException("Con intervalli privati puoi esportare solo la sintesi testuale.");
        int n = options.Package == Package.Text ? 0 : clips.Length;
        var width = session.VideoWidth;
        var height = session.VideoHeight;
        if (!detailed && Math.Max(width, height) > 1024)
        {
            double ratio = 1024d / Math.Max(width, height);
            width = Math.Max(1, (int)Math.Round(width * ratio));
            height = Math.Max(1, (int)Math.Round(height * ratio));
        }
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
            throw new InvalidOperationException("Con un limite attivo disattiva Eventi e video integrale, oppure usa una sintesi.");
        List<string> excess = [];
        if (Characters > max.Characters) excess.Add($"{Characters:N0}/{max.Characters:N0} caratteri");
        if (Images > max.Images) excess.Add($"{Images}/{max.Images} immagini");
        if (Pixels > max.Pixels) excess.Add($"{Pixels:N0}/{max.Pixels:N0} pixel");
        if (VideoMs > max.VideoMs) excess.Add($"{VideoMs / 1000d:0.###}/{max.VideoMs / 1000d:0} secondi");
        if (Signals > max.Signals) excess.Add($"{Signals}/{max.Signals} eventi");
        if (excess.Count > 0)
            throw new InvalidOperationException($"Limite superato · {string.Join(", ", excess)}. Riduci i contenuti o cambia profilo.");
    }
}
