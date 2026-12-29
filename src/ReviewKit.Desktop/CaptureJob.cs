using System.Diagnostics;
using ScreenRecorderLib;

namespace ReviewKit.Desktop;

internal sealed record Microphone(string Label, string? Id)
{
    public override string ToString() => Label;
}
internal sealed class CaptureJob : IAsyncDisposable
{
    private Recorder? recorder;
    private readonly TraceWriter writer;
    private long epoch, frames, requested, startupMs, stoppedMs;
    private int signal;
    internal bool HeardAudio => Volatile.Read(ref signal) != 0;
    private int ended, stopping;
    private double level;
    private readonly TaskCompletionSource<string?> finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task<string?> Finished => finished.Task;
    public Target Target
    {
        get;
    }
    public Session Info
    {
        get;
    }
    public string Folder
    {
        get;
    }
    internal Bounds OutputArea { get; private set; }
    public long Frames => Interlocked.Read(ref frames);
    public double Gain => Volatile.Read(ref level);
    public DateTimeOffset Anchor
    {
        get; private set;
    }
    public bool Running => Volatile.Read(ref epoch) != 0 && Volatile.Read(ref ended) == 0 && Volatile.Read(ref stopping) == 0;
    public long Now
    {
        get
        {
            long anchor = Volatile.Read(ref epoch);
            return anchor == 0 ? 0 : (long)Stopwatch.GetElapsedTime(anchor).TotalMilliseconds;
        }
    }
    public CaptureJob(string root, Target target, Session info)
    {
        Info = info;
        Target = target;
        Folder = Disk.Create(root);
        Disk.Save(Folder, Info);
        writer = new TraceWriter(Path.Combine(Folder, Disk.Log));
    }
    public static IEnumerable<Microphone> Devices() => Recorder.GetSystemAudioCaptureDevices()
        .Select(m => new Microphone(m.FriendlyName, m.DeviceName)).ToArray();
    public void Start(Microphone? mic)
    {
        OutputArea = Target.Area;
        if (!Target.Alive || !OutputArea.Valid)
            throw new InvalidOperationException("La sorgente non è più visibile.");
        var o = RecorderOptions.Default;
        RecordingSourceBase src = Target.IsDisplay
            ? new DisplayRecordingSource(Target.Device) { RecorderApi = RecorderApi.WindowsGraphicsCapture, IsCursorCaptureEnabled = !Info.HideCursor, IsBorderRequired = true }
            : new WindowRecordingSource(Target.Hwnd) { IsCursorCaptureEnabled = !Info.HideCursor, IsBorderRequired = true };
        o.SourceOptions.RecordingSources = [src];
        o.OutputOptions.RecorderMode = RecorderMode.Video;
        o.VideoEncoderOptions = new VideoEncoderOptions
        {
            Framerate = Info.TargetFps,
            Bitrate = (Info.VideoMbps == 0 ? (Info.TargetFps == 60 ? 18 : 10) : Info.VideoMbps) * 1_000_000,
            IsFixedFramerate = true,
            IsHardwareEncodingEnabled = Info.HardwareRequested,
            IsFragmentedMp4Enabled = false,
            IsMp4FastStartEnabled = false,
            Encoder = new H264VideoEncoder { BitrateMode = H264BitrateControlMode.CBR, EncoderProfile = H264Profile.Main }
        };
        o.AudioOptions = AudioSettings(Info, mic);
        o.MouseOptions.IsMousePointerEnabled = true;
        o.MouseOptions.IsMouseClicksDetected = false;
        o.LogOptions.IsLogEnabled = false;
        recorder = Recorder.CreateRecorder(o);
        recorder.OnFrameRecorded += Frame;
        recorder.OnAudioPacketRecorded += Audio;
        recorder.OnRecordingComplete += Complete;
        recorder.OnRecordingFailed += Failed;
        requested = Stopwatch.GetTimestamp();
        recorder.Record(Path.Combine(Folder, Disk.Video));
    }
    internal static AudioOptions AudioSettings(Session info, Microphone? mic)
    {
        var audio = new AudioOptions
        {
            IsAudioEnabled = info.Microphone || info.SystemAudio,
            IsAudioPacketPreviewEnabled = info.Microphone || info.SystemAudio,
            Channels = AudioChannels.Stereo,
            Bitrate = AudioBitrate.bitrate_128kbps
        };
        if (info.Microphone)
        {
            if (mic == null || (mic.Id != null && !Devices().Any(d => d.Id == mic.Id)))
                throw new InvalidOperationException("Microfono non disponibile. Aggiorna l’elenco e scegli un dispositivo.");
            var device = mic.Id is { } id ? new CaptureAudioSource(id) : CaptureAudioSource.Default;
            if (device == null || string.IsNullOrEmpty(device.DeviceName))
                throw new InvalidOperationException("Microfono non disponibile.");
            audio.AudioSources.Add(device);
        }
        if (info.SystemAudio)
        {
            var speaker = LoopbackAudioSource.Default;
            if (speaker == null || string.IsNullOrEmpty(speaker.DeviceName))
                throw new InvalidOperationException("Uscita audio non disponibile.");
            speaker.Volume = info.Microphone ? 0.35f : 1f;
            audio.AudioSources.Add(speaker);
        }
        return audio;
    }
    public void Log(ReviewKit.Core.Trace e) => writer.Push(e);
    private void Frame(object? sender, FrameRecordedEventArgs e)
    {
        if (Volatile.Read(ref ended) != 0)
            return;
        try
        {
            if (Volatile.Read(ref epoch) == 0)
            {
                startupMs = (long)Stopwatch.GetElapsedTime(requested).TotalMilliseconds;
                Anchor = DateTimeOffset.UtcNow;
                Interlocked.CompareExchange(ref epoch, Stopwatch.GetTimestamp(), 0);
            }
            var ms = Now;
            Interlocked.Increment(ref frames);
            Log(new(ms, "frame", Info.Pointer ? Native.Cursor(Target, OutputArea) : null, e.FrameNumber));
        }
        catch (Exception ex) { Debug.WriteLine(ex.Message); }
    }
    private void Audio(object? sender, AudioDataRecordedEventArgs e)
    {
        if (e.AudioData is { } data)
        {
            Volatile.Write(ref level, data.Gain);
            if (data.Gain > 0) Volatile.Write(ref signal, 1);
        }
    }
    private void Complete(object? sender, RecordingCompleteEventArgs e) => Finish(null);
    private void Failed(object? sender, RecordingFailedEventArgs e) => Finish(e.Error ?? "Errore della registrazione.");
    private void Finish(string? error)
    {
        if (Interlocked.Exchange(ref ended, 1) == 0)
            finished.TrySetResult(error);
    }
    public void Stop()
    {
        if (Interlocked.Exchange(ref stopping, 1) == 0 && !Finished.IsCompleted)
        {
            stoppedMs = Now;
            try
            {
                recorder?.Stop();
            }
            catch (Exception e) { Finish(e.Message); }
        }
    }
    // A static WGC source can encode a blank lead-in before the first callback.
    // Use the stop request, never the end of muxing, and bound by observed startup.
    internal void AlignToVideo()
    {
        if (stoppedMs <= 0 || Anchor == default || Info.EventOffsetMs != 0) return;
        var lead = Info.DurationMs - stoppedMs;
        if (lead <= Math.Ceiling(1000d / Info.TargetFps) || lead > startupMs) return;
        Info.EventOffsetMs = lead;
        Info.StartUtc = Anchor.AddMilliseconds(-lead);
        foreach (var marker in Info.Markers)
            marker.AtMs = Math.Min(marker.AtMs + lead, Info.DurationMs - 1);
    }
    public async ValueTask DisposeAsync()
    {
        Interlocked.Exchange(ref ended, 1);
        try
        {
            if (recorder is { } r)
            {
                r.OnFrameRecorded -= Frame;
                r.OnAudioPacketRecorded -= Audio;
                r.OnRecordingComplete -= Complete;
                r.OnRecordingFailed -= Failed;
                await Task.Run(() => r.Dispose());
            }
        }
        finally
        {
            Info.FramesObserved = Frames;
            if (Anchor != default)
                Info.StartUtc = Anchor;
            await writer.DisposeAsync();
            Info.EventsLost = writer.Lost;
        }
    }
}
