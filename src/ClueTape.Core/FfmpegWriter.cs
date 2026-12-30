using System.Diagnostics;
using System.Globalization;
namespace ClueTape.Core;

// Optional offline renderer. The caller supplies an explicit path, never a command from a session file.
public sealed class FfmpegWriter(string ffmpeg, string source,
    Action<string, IReadOnlyList<Annotation>>? paint = null) : IMediaWriter
{
    private static string Time(long ms) => (ms / 1000d).ToString("0.000", CultureInfo.InvariantCulture);
    private async Task Run(IEnumerable<string> args, CancellationToken cancel)
    {
        if (!Path.IsPathFullyQualified(ffmpeg) || !File.Exists(ffmpeg))
            throw new FileNotFoundException("Provide the full path to FFmpeg.");
        var start = new ProcessStartInfo(ffmpeg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        foreach (var arg in args)
            start.ArgumentList.Add(arg);
        cancel.ThrowIfCancellationRequested();
        using var process = Process.Start(start) ?? throw new InvalidOperationException("FFmpeg could not start.");
        // Diagnostics may contain private paths. Drain stderr without retaining the file contents.
        var drain = process.StandardError.BaseStream.CopyToAsync(Stream.Null);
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
            await drain;
            throw;
        }
        await drain;
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"FFmpeg exited with code {process.ExitCode}. Check the MP4, available space and encoder support.");
    }
    // Keep every stream intact. Some Windows decoders seek early with reordered MP4 frames.
    public async Task CopyForWindowsAsync(string destination, CancellationToken token)
    {
        if (File.Exists(destination)) throw new IOException("The destination already exists.");
        var temp = destination + "." + Guid.NewGuid().ToString("N") + ".mp4";
        try
        {
            await Run(["-nostdin", "-hide_banner", "-v", "error", "-n", "-protocol_whitelist", "file",
                "-f", "mov", "-i", source, "-map", "0", "-c", "copy", "-movflags", "+negative_cts_offsets+faststart", temp], token);
            token.ThrowIfCancellationRequested();
            if (new FileInfo(temp).Length == 0) throw new InvalidDataException("Empty MP4 timing copy.");
            File.Move(temp, destination);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public async Task WriteAsync(Segment s, string movie, string image, bool audio, CancellationToken token)
    {
        if (s.Marker.Shapes.Count != 0 && paint == null)
            throw new InvalidOperationException("An annotation renderer is required.");
        string[] global = ["-nostdin", "-hide_banner", "-v", "error", "-n", "-protocol_whitelist", "file", "-f", "mov"];
        string[] sound = audio ? ["-map", "0:a:0?", "-c:a", "aac", "-b:a", "160k"] : ["-an"];
        await Run([..global,"-ss",Time(s.From),"-i",source,"-t",Time(s.Length),"-map","0:v:0",..sound,
            "-map_metadata","-1","-map_chapters","-1","-vf","pad=ceil(iw/2)*2:ceil(ih/2)*2",
            "-c:v","libx264","-preset","veryfast","-crf","18","-pix_fmt","yuv420p","-fps_mode","vfr",
            "-movflags","+negative_cts_offsets+faststart",movie], token);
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
