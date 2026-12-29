using System.Diagnostics;
using System.Globalization;
namespace ReviewKit.Core;

// Optional offline renderer. The caller supplies an explicit path, never a command from a session file.
public sealed class FfmpegWriter(string ffmpeg, string source,
    Action<string, IReadOnlyList<Annotation>>? paint = null) : IMediaWriter
{
    private static string Time(long ms) => (ms / 1000d).ToString("0.000", CultureInfo.InvariantCulture);
    private async Task Run(IEnumerable<string> args, CancellationToken cancel)
    {
        if (!Path.IsPathFullyQualified(ffmpeg) || !File.Exists(ffmpeg))
            throw new FileNotFoundException("Specifica il percorso assoluto di FFmpeg.");
        var start = new ProcessStartInfo(ffmpeg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        foreach (var arg in args)
            start.ArgumentList.Add(arg);
        cancel.ThrowIfCancellationRequested();
        using var process = Process.Start(start) ?? throw new InvalidOperationException("FFmpeg non avviato.");
        var error = process.StandardError.ReadToEndAsync();
        try
        {
            await process.WaitForExitAsync(cancel);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                try
                {
                    process.Kill(true);
                }
                catch (InvalidOperationException) { }
            }
            await process.WaitForExitAsync();
            throw;
        }
        var detail = await error;
        if (process.ExitCode != 0)
            throw new InvalidOperationException("FFmpeg · " + detail[..Math.Min(420, detail.Length)]);
    }
    public async Task WriteAsync(Segment s, string movie, string image, bool audio, CancellationToken token)
    {
        if (s.Marker.Shapes.Count != 0 && paint == null)
            throw new InvalidOperationException("Manca il disegno per le annotazioni.");
        string[] global = ["-nostdin", "-hide_banner", "-v", "error", "-n"];
        string[] sound = audio ? ["-map", "0:a:0?", "-c:a", "aac", "-b:a", "160k"] : ["-an"];
        await Run([..global,"-ss",Time(s.From),"-i",source,"-t",Time(s.Length),"-map","0:v:0",..sound,
            "-map_metadata","-1","-map_chapters","-1","-vf","pad=ceil(iw/2)*2:ceil(ih/2)*2",
            "-c:v","libx264","-preset","veryfast","-crf","18","-pix_fmt","yuv420p","-fps_mode","vfr",
            "-movflags","+faststart",movie], token);
        await Run([.. global, "-ss", Time(s.From + s.Position), "-i", source, "-map", "0:v:0", "-frames:v", "1", "-update", "1", image], token);
        if (!File.Exists(image))
        {
            // At EOF there is no next frame. Select the last decoded frame of this same clip.
            await Run([.. global, "-sseof", "-0.25", "-i", movie, "-vf", "reverse", "-frames:v", "1", "-update", "1", image], token);
        }
        if (s.Marker.Shapes.Count != 0)
            paint!(image, s.Marker.Shapes);
    }
}
