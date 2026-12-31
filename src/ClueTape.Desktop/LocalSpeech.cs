using System.Diagnostics;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;

namespace ClueTape.Desktop;

internal sealed record LocalSpeech(string Executable, string Model)
{
    internal static async Task<AgentExport> Handoff(string dir, Session info, IReadOnlyList<Cue>? cues,
        IProgress<string>? progress, CancellationToken token)
    {
        if (info.NotesOnly) throw new InvalidOperationException("Use notes only for this session.");
        var pack = await Task.Run(() =>
        {
            var log = Path.Combine(dir, Disk.Log);
            var clicks = info.Pointer && !info.MouseUnavailable && File.Exists(log)
                ? ClickMap.Read(log,info,8,12,token) : null;
            return AgentPack.Prepare(info,new(WithSound:false,Captions:cues,Package:Package.Text),
                new(Profile:info.FirstRead,Media:AgentMedia.Important,Smart:true,
                    FrameTimes: info.Fragmented && info.Markers.Any(m=>info.Shared(m) && (m.Kind==Category.Bug || m.Shapes.Count>0))
                        ? FragmentRecovery.FrameTimes(Path.Combine(dir,Disk.Video),token) : null),clicks,token);
        },token);
        return await pack.WriteAsync(dir, new MediaWriter(Path.Combine(dir,Disk.Video)),progress,token);
    }

    internal static async Task Decode(string video, string output, CancellationToken token)
    {
        var input = await StorageFile.GetFileFromPathAsync(video);
        var dir = await StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(output)!);
        var wav = await dir.CreateFileAsync(Path.GetFileName(output), CreationCollisionOption.FailIfExists);
        var profile = MediaEncodingProfile.CreateWav(AudioEncodingQuality.Low);
        profile.Audio = AudioEncodingProperties.CreatePcm(16000, 1, 16);
        var transcoder = new MediaTranscoder();
        var job = await transcoder.PrepareFileTranscodeAsync(input, wav, profile).AsTask(token);
        if (!job.CanTranscode) throw new InvalidDataException("Windows could not decode the audio track.");
        await job.TranscodeAsync().AsTask(token);
        if (new FileInfo(output).Length < 100) throw new InvalidDataException("The audio track is empty.");
    }

    internal static async Task<IReadOnlyList<Cue>> ReadInstalled(string folder, string kit, CancellationToken token, string? voiceFile = null)
    {
        var stage = Directory.CreateTempSubdirectory("ClueTape-speech-");
        try
        {
            token.ThrowIfCancellationRequested();
            var engine = await SpeechKit.Open(kit,stage.FullName,token);
            string audio = Path.Combine(stage.FullName, "audio.wav");
            string output = Path.Combine(stage.FullName, "speech");
            await Decode(voiceFile ?? Path.Combine(folder, Disk.Video), audio, token);
            token.ThrowIfCancellationRequested();
            var start = new ProcessStartInfo(engine.Executable)
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = stage.FullName,
                RedirectStandardOutput = true, RedirectStandardError = true,
                ArgumentList = { "-m", engine.Model, "-f", audio, "-l", "auto", "-t", "4", "-ng", "-ml", "120",
                    "-sow", "-osrt", "-ojf", "-of", output }
            };
            using var child = Process.Start(start) ?? throw new IOException("Could not start whisper.cpp.");
            var stdout = child.StandardOutput.BaseStream.CopyToAsync(Stream.Null);
            var stderr = child.StandardError.BaseStream.CopyToAsync(Stream.Null);
            try
            {
                await child.WaitForExitAsync(token);
                await Task.WhenAll(stdout, stderr);
            }
            finally
            {
                if (!child.HasExited)
                {
                    child.Kill(entireProcessTree: true);
                    await child.WaitForExitAsync();
                }
            }
            var srt = new FileInfo(output + ".srt");
            if (child.ExitCode != 0 || !srt.Exists || srt.Length > 8 * 1024 * 1024)
                throw new InvalidDataException("Check whisper.cpp and your model. Local speech processing failed.");
            var timing = new FileInfo(output + ".json");
            if (!timing.Exists || timing.Length > 32*1024*1024) throw new InvalidDataException("Local speech timing unavailable.");
            var json = await File.ReadAllTextAsync(timing.FullName,token);
            var cues = await Task.Run(()=>SpeechTiming.Read(json),token);
            token.ThrowIfCancellationRequested();
            var prefix = Path.Combine(folder,"speech-" + Guid.NewGuid().ToString("N")[..8] + ".local");
            if (voiceFile == null) File.Copy(srt.FullName, prefix + ".srt");
            return cues;
        }
        finally { stage.Delete(true); }
    }
}
