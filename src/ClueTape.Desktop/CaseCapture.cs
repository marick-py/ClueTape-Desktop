using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using ScreenRecorderLib;
using Windows.Devices.Enumeration;
using Windows.Media.Capture;
using Windows.Media.Editing;
using Windows.Media.MediaProperties;
using Windows.Storage;

namespace ClueTape.Desktop;

internal static class CaseCapture
{
    internal static Bounds RequireVisible(Target target)
    {
        if (target.Alive && target.Area is { Valid: true } area) return area;
        throw new InvalidOperationException("The selected source is no longer visible.");
    }

    internal static RecorderOptions Options(Target target, RecorderMode mode, bool cursor)
    {
        var options = RecorderOptions.Default;
        options.SourceOptions.RecordingSources = [target.IsDisplay
            ? new DisplayRecordingSource(target.Device) { RecorderApi = RecorderApi.WindowsGraphicsCapture,
                IsCursorCaptureEnabled = cursor, IsBorderRequired = true }
            : new WindowRecordingSource(target.Hwnd) { IsCursorCaptureEnabled = cursor, IsBorderRequired = true }];
        options.OutputOptions.RecorderMode = mode;
        options.AudioOptions = new() { IsAudioEnabled = false, IsInputDeviceEnabled = false, IsOutputDeviceEnabled = false };
        options.MouseOptions.IsMousePointerEnabled = cursor;
        options.MouseOptions.IsMouseClicksDetected = false;
        options.LogOptions.IsLogEnabled = false;
        return options;
    }

    internal static Task<BitmapSource> Photo(Target target, string output) => Task.Run(async () =>
    {
        RequireVisible(target);
        var options = Options(target, RecorderMode.Screenshot, false);
        options.SnapshotOptions.SnapshotFormat = ScreenRecorderLib.ImageFormat.PNG;
        var finished = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        using (var recorder = Recorder.CreateRecorder(options))
        {
            recorder.OnRecordingComplete += (_, _) => finished.TrySetResult(null);
            recorder.OnRecordingFailed += (_, args) => finished.TrySetResult(CaptureJob.NativeError(args.Error));
            recorder.Record(output);
            try
            {
                if (await finished.Task.WaitAsync(TimeSpan.FromSeconds(5)) is { } error)
                    throw new IOException(error);
            }
            catch (TimeoutException)
            {
                recorder.Stop();
                throw new IOException("The selected source did not return a screenshot in time.");
            }
        }
        RequireVisible(target);
        return CasePhoto.Load(output);
    });
}

internal sealed class CaseVideo : IAsyncDisposable
{
    private readonly Recorder recorder;
    private readonly string output;
    private readonly Bounds region;
    private readonly bool systemAudio;
    private readonly TaskCompletionSource<string?> finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly object gate = new();
    private Task? close;
    private long frames;
    internal long Frames => Interlocked.Read(ref frames);
    internal bool Ended => finished.Task.IsCompleted;
    internal bool Interrupted => finished.Task.IsCompletedSuccessfully && finished.Task.Result != null;

    private CaseVideo(Recorder recorder, string output, Bounds region, bool systemAudio)
    {
        this.recorder = recorder;
        this.output = output;
        this.region = region;
        this.systemAudio = systemAudio;
        recorder.OnFrameRecorded += Frame;
        recorder.OnRecordingComplete += Complete;
        recorder.OnRecordingFailed += Failed;
    }

    internal static CaseVideo Start(Target target, string output, Session settings, Bounds? crop)
    {
        var area = CaseCapture.RequireVisible(target);
        var region = crop ?? new Bounds(0, 0, area.Width, area.Height);
        if (region.Left < 0 || region.Top < 0 || !region.Valid || region.Left > area.Width - region.Width ||
            region.Top > area.Height - region.Height || (long)region.Width * region.Height > 80_000_000)
            throw new InvalidOperationException("Choose a video region inside the selected source.");

        // H.264 requires even dimensions. Keep every encoded pixel inside the selected region.
        region = region with { Width = region.Width & ~1, Height = region.Height & ~1 };
        var options = CaseCapture.Options(target, RecorderMode.Video, !settings.HideCursor);
        options.SourceOptions.RecordingSources[0].SourceRect = new ScreenRect(region.Left, region.Top, region.Width, region.Height);
        options.VideoEncoderOptions = CaptureJob.VideoSettings(settings, fragmented: false);
        if (settings.SystemAudio)
        {
            using var endpoint = AudioEndpoint.Open(false);
            options.AudioOptions = CaptureJob.AudioSettings(new Session { SystemAudio = true }, null, endpoint.Id);
        }
        var recorder = Recorder.CreateRecorder(options);
        var video = new CaseVideo(recorder, output, region, settings.SystemAudio);
        try
        {
            recorder.Record(output);
            return video;
        }
        catch
        {
            recorder.Dispose();
            throw;
        }
    }

    private void Frame(object? sender, FrameRecordedEventArgs args) => Interlocked.Increment(ref frames);
    private void Complete(object? sender, RecordingCompleteEventArgs args) => finished.TrySetResult(null);
    private void Failed(object? sender, RecordingFailedEventArgs args) => finished.TrySetResult(CaptureJob.NativeError(args.Error));

    private Task Close()
    {
        lock (gate) return close ??= Task.Run(async () =>
        {
            try
            {
                if (!Ended && recorder.Status != RecorderStatus.Finishing) recorder.Stop();
                await finished.Task.WaitAsync(TimeSpan.FromSeconds(15));
            }
            catch (TimeoutException)
            {
                finished.TrySetResult("Windows did not finish writing the video in time.");
                throw new IOException("Windows did not finish writing the video in time.");
            }
            finally
            {
                recorder.OnFrameRecorded -= Frame;
                recorder.OnRecordingComplete -= Complete;
                recorder.OnRecordingFailed -= Failed;
                recorder.Dispose();
            }
        });
    }

    internal async Task Stop(CaseAsset item)
    {
        await Close();
        if (Frames == 0) throw new IOException(finished.Task.Result ?? "The video did not contain any frames.");
        var info = new Session();
        if (await MediaWriter.Inspect(output, info) != systemAudio || info.VideoWidth != region.Width || info.VideoHeight != region.Height)
            throw new InvalidDataException("The video did not match the selected region or audio settings.");
        await MediaWriter.ReadBack(output, info);
        item.Width = info.VideoWidth;
        item.Height = info.VideoHeight;
        item.Duration = info.DurationMs;
        item.HasAudio = systemAudio;
        item.Crop = null;
    }

    public async ValueTask DisposeAsync() => await Close();
}

internal sealed class CaseVoice : IAsyncDisposable
{
    private readonly MediaCapture capture;
    private readonly StorageFile file;
    private readonly object gate = new();
    private Task? close;
    private int interrupted;
    internal bool Interrupted => Volatile.Read(ref interrupted) != 0;

    private CaseVoice(MediaCapture capture, StorageFile file)
    {
        this.capture = capture;
        this.file = file;
        capture.Failed += Failed;
    }

    internal static async Task<CaseVoice> Start(Microphone selected, string output)
    {
        using var endpoint = AudioEndpoint.Open(true, selected.Id);
        var interfaceId = (await DeviceInformation.FindAllAsync(DeviceClass.AudioCapture))
            .SingleOrDefault(device => device.IsEnabled && MatchesEndpoint(device.Id, endpoint.Id))?.Id;
        if (interfaceId == null) throw new InvalidOperationException("The selected microphone is unavailable. Refresh and choose a device.");

        var folder = await StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(output)!);
        var file = await folder.CreateFileAsync(Path.GetFileName(output), CreationCollisionOption.FailIfExists);
        var capture = new MediaCapture();
        var voice = new CaseVoice(capture, file);
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            await capture.InitializeAsync(new MediaCaptureInitializationSettings
            {
                AudioDeviceId = interfaceId,
                StreamingCaptureMode = StreamingCaptureMode.Audio
            }).AsTask(timeout.Token);
            if (!string.Equals(capture.MediaCaptureSettings.AudioDeviceId, interfaceId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Windows did not open the selected microphone.");
            var profile = MediaEncodingProfile.CreateWav(AudioEncodingQuality.Low);
            profile.Audio = AudioEncodingProperties.CreatePcm(16000, 1, 16);
            await capture.StartRecordToStorageFileAsync(profile, file).AsTask(timeout.Token);
            return voice;
        }
        catch (Exception ex)
        {
            capture.Failed -= voice.Failed;
            capture.Dispose();
            if (ex is COMException or UnauthorizedAccessException or OperationCanceledException)
                throw new IOException("Windows could not start the selected microphone. Check its availability and permissions.", ex);
            throw;
        }
    }

    // WinRT uses a device-interface path, while the existing picker uses the WASAPI endpoint ID.
    private static bool MatchesEndpoint(string path, string endpoint) =>
        path.Equals(endpoint, StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith(@"\\?\SWD#MMDEVAPI#" + endpoint + "#", StringComparison.OrdinalIgnoreCase);

    private void Failed(MediaCapture sender, MediaCaptureFailedEventArgs args) => Volatile.Write(ref interrupted, 1);

    private Task Close()
    {
        lock (gate) return close ??= Finish();
    }

    private async Task Finish()
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            await capture.StopRecordAsync().AsTask(timeout.Token);
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or OperationCanceledException)
        {
            Volatile.Write(ref interrupted, 1);
        }
        finally
        {
            capture.Failed -= Failed;
            capture.Dispose();
        }
    }

    internal async Task Stop(CaseAsset item)
    {
        await Close();
        if (!await Task.Run(() => CompleteWave(file.Path)))
            throw new InvalidDataException("Windows did not save a complete voice note.");
        var track = await BackgroundAudioTrack.CreateFromFileAsync(file);
        long length = (long)track.OriginalDuration.TotalMilliseconds;
        if (length <= 0) throw new InvalidDataException("The voice note did not contain readable audio.");
        item.Duration = length;
    }

    private static bool CompleteWave(string path)
    {
        using var reader = new BinaryReader(File.OpenRead(path));
        var stream = reader.BaseStream;
        if (stream.Length < 44 || reader.ReadUInt32() != 0x46464952) return false; // RIFF
        long end = reader.ReadUInt32() + 8L;
        if (end > stream.Length || reader.ReadUInt32() != 0x45564157) return false; // WAVE
        while (stream.Position <= end - 8)
        {
            uint kind = reader.ReadUInt32();
            uint size = reader.ReadUInt32();
            if (size > end - stream.Position) return false;
            if (kind == 0x61746164) return size > 1 && (size & 1) == 0; // data
            stream.Position += size + (size & 1L);
        }
        return false;
    }

    public async ValueTask DisposeAsync() => await Close();
}
