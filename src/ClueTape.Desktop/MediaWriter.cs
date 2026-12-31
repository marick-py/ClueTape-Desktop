using Windows.Media.Editing;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;
using System.Windows.Media.Imaging;

namespace ClueTape.Desktop;

internal sealed record ResponseFrame(long Time, string Offset, BitmapSource Image, string State)
{
    public string Description => $"Go to {TimeText.Format(Time)} · {Offset} · {State}";
}

internal sealed class MediaWriter(string path) : IMediaWriter, IFrameWriter
{
    internal static async Task<bool> Inspect(string path, Session session)
    {
        var video = await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(path));
        var props = video.GetVideoEncodingProperties();
        session.DurationMs = (long)video.OriginalDuration.TotalMilliseconds;
        session.VideoWidth = (int)props.Width;
        session.VideoHeight = (int)props.Height;
        if (session.Source == "import" && props.FrameRate.Denominator > 0)
            session.TargetFps = (int)Math.Round((double)props.FrameRate.Numerator / props.FrameRate.Denominator);
        if (session.DurationMs <= 0 || session.VideoHeight == 0 || session.VideoWidth == 0)
            throw new InvalidDataException("No readable video in this file.");
        return video.EmbeddedAudioTracks.Count != 0;
    }
    // Metadata alone can report the original duration even for a truncated file.
    internal static async Task ReadBack(string file, Session info)
    {
        var reader = new MediaWriter(file);
        long margin = Math.Min(200, info.DurationMs/4);
        foreach (long time in new[] { margin, info.DurationMs-1-margin })
        {
            var frame = await reader.Frame(time,160,default);
            if (frame.PixelWidth < 1 || frame.PixelHeight < 1)
                throw new InvalidDataException("This video did not pass the playback check.");
        }
    }

    // The caller holds the session lock. A recovered prefix gets a separate library
    // entry. Never change the original manifest or move later markers into the prefix.
    internal static async Task<string> RecoverCopy(string source,string library,CancellationToken cancel)
    {
        var original=Disk.Load(source);
        var media=new FileInfo(Path.Combine(source,Disk.Video));
        if (!original.CanRecoverVideo || !media.Exists || media.LinkTarget != null)
            throw new InvalidOperationException("Video recovery unavailable for this session.");
        var stage=Path.Combine(library,".recover-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        var path=Path.Combine(stage,Disk.Video);
        try
        {
            long length=await Task.Run(()=>FragmentRecovery.CopyAsync(media.FullName,path,cancel),cancel);
            var recovered=original.PartialCopy(length);
            var hasAudio=await Inspect(path,recovered);
            if (Math.Abs(recovered.DurationMs-length)>100 || ((original.Microphone || original.SystemAudio) && !hasAudio))
                throw new InvalidDataException("Recovered duration or audio could not be verified.");
            recovered.Markers.RemoveAll(m=>m.AtMs>=recovered.DurationMs);
            await ReadBack(path,recovered);
            cancel.ThrowIfCancellationRequested();
            Disk.Save(stage,recovered);
            var dest=Path.Combine(library,$"RK-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..8]}");
            Directory.Move(stage,dest);
            return dest;
        }
        catch
        {
            try
            {
                File.Delete(path);
                File.Delete(Path.Combine(stage,Disk.Manifest));
                Directory.Delete(stage);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            throw;
        }
    }

    internal static async Task<int> DarkFrames(string path, CancellationToken token)
    {
        var clip = await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(path));
        var composition = new MediaComposition();
        composition.Clips.Add(clip);
        int dark = 0;
        foreach (double fraction in new[] { .2, .5, .8 })
        {
            token.ThrowIfCancellationRequested();
            using var picture = await composition.GetThumbnailAsync(clip.OriginalDuration * fraction, 96, 54, VideoFramePrecision.NearestFrame);
            using var stream = picture.AsStreamForRead();
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var gray = new FormatConvertedBitmap(frame, PixelFormats.Gray8, null, 0);
            var pixels = new byte[gray.PixelWidth * gray.PixelHeight];
            gray.CopyPixels(pixels, gray.PixelWidth, 0);
            if (pixels.Count(p => p > 18) * 100 < pixels.Length) dark++;
        }
        token.ThrowIfCancellationRequested();
        return dark;
    }
    private MediaComposition? frames;
    // At most one small source image, before drawing. Never reuse across times or sizes.
    private (long Ms, int Width, int Height, BitmapFrame Source)? lastFrame;
    internal int Decodes { get; private set; }

    private async Task<BitmapSource> Frame(long ms, int maxSide, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (frames == null)
        {
            var clip = await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(path));
            frames = new MediaComposition();
            frames.Clips.Add(clip);
        }
        var source = frames.Clips[0].GetVideoEncodingProperties();
        var (w, h) = Delivery.FitImage((int)source.Width, (int)source.Height, maxSide);
        var sample = TimeSpan.FromMilliseconds(Math.Clamp(ms, 0, (long)frames.Duration.TotalMilliseconds - 1));
        if (lastFrame is { } cached && (ms,w,h) == (cached.Ms,cached.Width,cached.Height))
            return cached.Source;
        lastFrame = null;
        var request = frames.GetThumbnailAsync(sample, w, h, VideoFramePrecision.NearestFrame);
        using var reg = token.Register(() => request.Cancel());
        using var picture = await request;
        token.ThrowIfCancellationRequested();
        using var stream = picture.AsStreamForRead();
        var decoded = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        Decodes++;
        if ((long)decoded.PixelWidth * decoded.PixelHeight <= 1024 * 1024)
        {
            decoded.Freeze();
            lastFrame = (ms, w, h, decoded);
        }
        return decoded;
    }

    internal async Task<(string Text, ResponseFrame[] Samples)> CheckResponse(Session session, Moment click, ExportOptions options, CancellationToken token)
    {
        if (!ClickResponse.Available(session, click))
            throw new InvalidOperationException("This click does not have enough video before and after it.");

        static byte[] Read(BitmapSource frame)
        {
            var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgr24, null, 0);
            var pixels = new byte[converted.PixelWidth * converted.PixelHeight * 3];
            converted.CopyPixels(pixels, converted.PixelWidth * 3, 0);
            return pixels;
        }

        var initial = await Frame(click.Ms - ClickResponse.Before, ClickResponse.Side, token);
        var before = Read(initial);
        var changes = new bool[ClickResponse.After.Length];
        var samples = new ResponseFrame[changes.Length + 1];
        samples[0] = new(click.Ms - ClickResponse.Before, $"−{ClickResponse.Before} ms", initial, "Before");
        for (int i = 0; i < changes.Length; i++)
        {
            var point = click.Ms + ClickResponse.After[i];
            var next = await Frame(point, ClickResponse.Side, token);
            changes[i] = ClickResponse.Changed(before, Read(next), initial.PixelWidth, initial.PixelHeight, click.Cursor);
            samples[i + 1] = new(point, $"+{ClickResponse.After[i]} ms", next, changes[i] ? "Changed" : "Similar");
        }
        token.ThrowIfCancellationRequested();
        return (ClickResponse.Describe(session, click, options, changes), samples);
    }

    internal async Task<BitmapSource> Picture(Segment segment, int maxSide, Bounds? crop, CancellationToken token)
    {
        var frame = await Frame(segment.From + segment.Position, crop == null ? maxSide : int.MaxValue, token);
        if (crop is not { } box)
            return Draw(frame, frame.PixelWidth, frame.PixelHeight, segment.Marker.Shapes);
        if (box != Delivery.FirstBox(segment.Marker, frame.PixelWidth, frame.PixelHeight))
            throw new InvalidDataException("Image differs from the preview. Check the box.");
        var pixels = new CroppedBitmap(frame, new Int32Rect(box.Left, box.Top, box.Width, box.Height));
        var (w,h) = Delivery.FitImage(box.Width, box.Height, maxSide);
        return Draw(pixels, w, h, []);
    }

    public async Task WriteFrameAsync(Segment segment, string image, CancellationToken token,
        int maxSide = 1024, Bounds? crop = null) =>
        Save(await Picture(segment, maxSide, crop, token), image);

    internal static async Task CleanImport(CaseAsset item,string source,string target,CancellationToken token)
    {
        if(item.Kind==EvidenceKind.Voice)
        {
            await LocalSpeech.Decode(source,target,token);
            var clean=await BackgroundAudioTrack.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(target));
            if(Math.Abs(clean.OriginalDuration.TotalMilliseconds-item.Duration)>150)
                throw new InvalidDataException("Imported audio timing could not be verified.");
            return;
        }
        var cut=new Segment($"@{item.Number}",new Marker(),0,item.Duration,0);
        await new MediaWriter(source).RenderClip(cut,target,null,item.HasAudio,token);
        var info=new Session();
        if(await Inspect(target,info)!=item.HasAudio || Math.Abs(info.DurationMs-item.Duration)>150)
            throw new InvalidDataException("Check the imported clip and audio before sharing.");
        await ReadBack(target,info);
    }

    public Task WriteAsync(Segment segment, string movie, string image, bool audio, CancellationToken token)
        => RenderClip(segment,movie,image,audio,token);
    private async Task RenderClip(Segment segment,string movie,string? image,bool audio,CancellationToken token)
    {
        var input = await StorageFile.GetFileFromPathAsync(path);
        var clip = await MediaClip.CreateFromFileAsync(input);
        var source = clip.GetVideoEncodingProperties();
        var original = clip.OriginalDuration;
        clip.TrimTimeFromStart = TimeSpan.FromMilliseconds(segment.From);
        clip.TrimTimeFromEnd = original - TimeSpan.FromMilliseconds(segment.Until);
        if (!audio)
            clip.Volume = 0;
        var composition = new MediaComposition();
        composition.Clips.Add(clip);
        token.ThrowIfCancellationRequested();
        var sample = TimeSpan.FromMilliseconds(Math.Clamp(segment.Position, 0, Math.Max(0, segment.Length - 1)));
        int w = (int)source.Width, h = (int)source.Height;
        if (image!=null)
        using (var picture = await composition.GetThumbnailAsync(sample, w, h, VideoFramePrecision.NearestFrame))
        using (var stream = picture.AsStreamForRead())
        {
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            Save(Draw(frame, frame.PixelWidth, frame.PixelHeight, segment.Marker.Shapes), image);
        }
        token.ThrowIfCancellationRequested();
        var dir = await StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(movie)!);
        var target = await dir.CreateFileAsync(Path.GetFileName(movie), CreationCollisionOption.FailIfExists);
        var profile = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD1080p);
        profile.Video.Width = source.Width & ~1u;
        profile.Video.Height = source.Height & ~1u;
        if (source.FrameRate.Numerator > 0 && source.FrameRate.Denominator > 0)
        {
            profile.Video.FrameRate.Numerator = source.FrameRate.Numerator;
            profile.Video.FrameRate.Denominator = source.FrameRate.Denominator;
        }
        profile.Video.Bitrate = (uint)Math.Clamp((long)w * h * 6, 4_000_000L, 32_000_000L);
        if (!audio || clip.EmbeddedAudioTracks.Count == 0)
            profile.Audio = null;
        var render = composition.RenderToFileAsync(target, MediaTrimmingPreference.Precise, profile);
        using var reg = token.Register(() => render.Cancel());
        var result = await render;
        token.ThrowIfCancellationRequested();
        if (result != TranscodeFailureReason.None)
            throw new InvalidOperationException($"Windows could not finish clip {segment.Id} ({result}).");
        var check = await MediaClip.CreateFromFileAsync(target);
        if (!audio && check.EmbeddedAudioTracks.Count != 0)
            throw new InvalidDataException("The clip contains an unexpected audio track.");
        if (audio && clip.EmbeddedAudioTracks.Count > 0 && check.EmbeddedAudioTracks.Count == 0)
            throw new InvalidDataException("The export lost its audio track.");
        if (Math.Abs(check.OriginalDuration.TotalMilliseconds - segment.Length) > 500)
            throw new InvalidDataException("Exported clip duration differs from the requested cut.");
    }

    internal static void Annotate(string image, IReadOnlyList<Annotation> shapes)
    {
        BitmapFrame frame;
        using (var file = File.OpenRead(image))
            frame = BitmapFrame.Create(file, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        Save(Draw(frame, frame.PixelWidth, frame.PixelHeight, shapes), image);
    }
    private static BitmapSource Draw(BitmapSource frame, int w, int h, IReadOnlyList<Annotation> shapes)
    {
        var view = new DrawingVisual();
        using (var dc = view.RenderOpen())
        {
            dc.DrawImage(frame, new Rect(0, 0, w, h));
            foreach (var a in shapes)
                StrokeView.Paint(dc, a, w, h);
        }
        var output = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        output.Render(view);
        output.Freeze();
        return output;
    }

    private static void Save(BitmapSource output, string image)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(output));
        using var png = File.Create(image);
        encoder.Save(png);
    }
}
