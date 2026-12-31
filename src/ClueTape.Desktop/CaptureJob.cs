using System.Diagnostics;
using ScreenRecorderLib;

namespace ClueTape.Desktop;

internal sealed record Microphone(string Label, string? Id)
{
    public override string ToString() => Label;
}
internal sealed class CaptureJob : IAsyncDisposable
{
    private Recorder? recorder;
    private readonly TraceWriter? writer;
    private readonly FileStream lease;
    private Task? checkpoint;
    private readonly LogDetail detail;
    private long nextMove;
    private long epoch, frames, requested, startupMs, stoppedMs;
    private int ended, stopping;
    internal AudioEndpoint? MicLevel { get; private set; }
    internal AudioEndpoint? PcLevel { get; private set; }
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
    internal int SavedMarkers { get; private set; }
    internal bool Released { get; private set; }
    internal void SaveMarkers()
    {
        Disk.Save(Folder, Info);
        SavedMarkers = Info.Markers.Count;
    }
    public long Frames => Interlocked.Read(ref frames);
    public DateTimeOffset Anchor
    {
        get; private set;
    }
    internal bool Finalizing => recorder?.Status == RecorderStatus.Finishing;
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
        lease = Disk.BeginReview(Folder);
        try
        {
            Info.PendingVideo = true;
            Info.Fragmented = true;
            Disk.Save(Folder, Info);
            detail = info.Recording;
            if (detail != LogDetail.Markers)
                writer = new TraceWriter(Path.Combine(Folder, Disk.Log));
        }
        catch { lease.Dispose(); throw; }
    }
    public static IEnumerable<Microphone> Devices() => Recorder.GetSystemAudioDevices(AudioDeviceSource.InputDevices)
        .Select(m => new Microphone(m.FriendlyName, m.DeviceName)).ToArray();
    public void Start(Microphone? mic)
    {
        OutputArea = Target.Area;
        if (!Target.Alive || !OutputArea.Valid)
            throw new InvalidOperationException("The source is no longer visible.");
        RecordingSourceBase src = Target.IsDisplay
            ? new DisplayRecordingSource(Target.Device) { RecorderApi = RecorderApi.WindowsGraphicsCapture, IsCursorCaptureEnabled = !Info.HideCursor, IsBorderRequired = true }
            : new WindowRecordingSource(Target.Hwnd) { IsCursorCaptureEnabled = !Info.HideCursor, IsBorderRequired = true };
        StartSource(src, mic);
    }
    internal void StartSource(RecordingSourceBase src, Microphone? mic)
    {
        var o = RecorderOptions.Default;
        o.SourceOptions.RecordingSources = [src];
        o.OutputOptions.RecorderMode = RecorderMode.Video;
        o.VideoEncoderOptions = VideoSettings(Info, Info.Fragmented);
        if (Info.Microphone)
        {
            ValidateMicrophone(mic);
            MicLevel = AudioEndpoint.Open(true, mic!.Id);
        }
        if (Info.SystemAudio) PcLevel = AudioEndpoint.Open(false);
        o.AudioOptions = AudioSettings(Info, MicLevel?.Id, PcLevel?.Id);
        o.MouseOptions.IsMousePointerEnabled = true;
        o.MouseOptions.IsMouseClicksDetected = false;
        o.LogOptions.IsLogEnabled = false;
        recorder = Recorder.CreateRecorder(o);
        recorder.OnFrameRecorded += Frame;
        recorder.OnRecordingComplete += Complete;
        recorder.OnRecordingFailed += Failed;
        requested = Stopwatch.GetTimestamp();
        recorder.Record(Path.Combine(Folder, Disk.Video));
    }
    internal static VideoEncoderOptions VideoSettings(Session info, bool fragmented) => new()
    {
        Framerate = info.TargetFps,
        Bitrate = (info.VideoMbps == 0 ? (info.TargetFps == 60 ? 18 : 10) : info.VideoMbps) * 1_000_000,
        IsFixedFramerate = true,
        IsHardwareEncodingEnabled = info.HardwareRequested,
        IsFragmentedMp4Enabled = fragmented,
        IsMp4FastStartEnabled = false,
        Encoder = new H264VideoEncoder { BitrateMode = H264BitrateControlMode.CBR, EncoderProfile = H264Profile.Main }
    };
    internal static void ValidateMicrophone(Microphone? selected)
    {
        if (selected == null || selected.Id != null && !Devices().Any(d => d.Id == selected.Id))
            throw new InvalidOperationException("Microphone unavailable. Refresh the list and choose a device.");
    }

    // Resolve both endpoints once at Start. An empty ID would follow the system default.
    internal static AudioOptions AudioSettings(Session info, string? input, string? output)
    {
        if (info.Microphone && string.IsNullOrWhiteSpace(input)) throw new InvalidOperationException("Choose a microphone.");
        if (info.SystemAudio && string.IsNullOrWhiteSpace(output)) throw new InvalidOperationException("Choose an audio output.");
        return new AudioOptions
        {
            IsAudioEnabled = info.Microphone || info.SystemAudio,
            IsInputDeviceEnabled = info.Microphone,
            IsOutputDeviceEnabled = info.SystemAudio,
            AudioInputDevice = info.Microphone ? input : null,
            AudioOutputDevice = info.SystemAudio ? output : null,
            OutputVolume = info.Microphone ? 0.35f : 1f,
            Channels = AudioChannels.Stereo,
            Bitrate = AudioBitrate.bitrate_128kbps
        };
    }
    // Called only on the dispatcher. Filter high-rate moves before querying window geometry.
    internal bool AcceptMove(long ms)
    {
        if (detail == LogDetail.Full) return true;
        if (detail != LogDetail.Sampled || ms < nextMove) return false;
        nextMove = ms + 100;
        return true;
    }
    internal void Log(ClueTape.Core.Trace e) => writer?.Push(e);
    private void Frame(object? sender, FrameRecordedEventArgs e)
    {
        if (Volatile.Read(ref ended) != 0 || Volatile.Read(ref stopping) != 0)
            return;
        try
        {
            if (Volatile.Read(ref epoch) == 0)
            {
                startupMs = (long)Stopwatch.GetElapsedTime(requested).TotalMilliseconds;
                Anchor = DateTimeOffset.UtcNow;
                Interlocked.CompareExchange(ref epoch, Stopwatch.GetTimestamp(), 0);
            }
            Interlocked.Increment(ref frames);
            if (detail is LogDetail.Frames or LogDetail.Full)
                Log(new(Now, "frame", detail == LogDetail.Full ? Native.Cursor(Target, OutputArea) : null, e.FrameNumber));
        }
        catch (Exception ex) { Debug.WriteLine(ex.Message); }
    }
    private void Complete(object? sender, RecordingCompleteEventArgs e) => Finish(null);
    private void Failed(object? sender, RecordingFailedEventArgs e) => Finish(NativeError(e.Error));

    // The native library combines English diagnostics with the Windows display language.
    // Present a short, consistent explanation and retain the original error code.
    internal static string NativeError(string? error)
    {
        if (string.IsNullOrWhiteSpace(error)) return "The recording stopped unexpectedly.";
        string code = System.Text.RegularExpressions.Regex.Match(error, @"0[xX][A-Fa-f0-9]{8}\b").Value;
        string message = code.ToLowerInvariant() switch
        {
            "0xc00d36b5" => "The video encoder stopped accepting frames.",
            "0xc00d4a3e" => "The video encoder ran out of available buffers.",
            "0x80070070" => "The recording drive is full.",
            "0x80070005" => "Access denied. Check the source and destination permissions.",
            _ when error.Contains("audio",StringComparison.OrdinalIgnoreCase) => "Audio capture failed. Check the selected devices.",
            _ when error.Contains("encoder",StringComparison.OrdinalIgnoreCase) => "The video encoder stopped.",
            _ when error.Contains("source",StringComparison.OrdinalIgnoreCase) => "The selected source is unavailable.",
            _ => "Windows could not complete the recording."
        };
        return code.Length == 0 ? message : $"{message} ({code})";
    }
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
            checkpoint = CheckpointAsync();
            try
            {
                if (!Finalizing) recorder?.Stop();
            }
            catch (Exception e) { Finish(NativeError(e.Message)); }
            finally { CloseMeters(); }
        }
    }
    // A static WGC source can encode a blank lead-in before the first callback.
    // Use the stop request, never the end of muxing, and bound by observed startup.
    internal void AlignToVideo()
    {
        Info.VerifyDuration(stoppedMs);
        if (stoppedMs <= 0 || Anchor == default || Info.EventOffsetMs != 0) return;
        var lead = Info.DurationMs - stoppedMs;
        if (lead <= Math.Ceiling(1000d / Info.TargetFps) || lead > startupMs) return;
        Info.EventOffsetMs = lead;
        Info.StartUtc = Anchor.AddMilliseconds(-lead);
        foreach (var marker in Info.Markers)
            marker.AtMs = Math.Min(marker.AtMs + lead, Info.DurationMs - 1);
    }
    // Save independently of the encoder. A stalled native finalizer must not hold
    // pending input in memory or be the only way to recover the timeline.
    private async Task CheckpointAsync()
    {
        Info.DurationMs = stoppedMs > 0 ? stoppedMs : Now;
        Info.FramesObserved = Frames;
        if (Anchor != default) Info.StartUtc = Anchor;
        try
        {
            if (writer != null) await writer.DisposeAsync();
        }
        finally
        {
            Info.EventsLost = writer?.Lost ?? 0;
            SaveMarkers();
        }
    }

    private void CloseMeters()
    {
        MicLevel?.Dispose();
        PcLevel?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        Interlocked.Exchange(ref ended, 1);
        try
        {
            CloseMeters();
            try { await (checkpoint ?? CheckpointAsync()); }
            finally
            {
                if (recorder is { } r)
                {
                    r.OnFrameRecorded -= Frame;
                    r.OnRecordingComplete -= Complete;
                    r.OnRecordingFailed -= Failed;
                    await Task.Run(() => r.Dispose());
                    Released = true;
                    if (Info.Fragmented && Frames>0 && Finished.IsCompletedSuccessfully && Finished.Result==null)
                        await Task.Run(()=>FragmentRecovery.FinishNewCapture(Path.Combine(Folder,Disk.Video)));
                }
            }
        }
        finally { lease.Dispose(); }
    }
}
