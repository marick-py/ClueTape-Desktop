using Windows.Media.Editing;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;
using System.Windows.Media.Imaging;

namespace OrmaLoop.Desktop;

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
            throw new InvalidDataException("Questo file non contiene un video leggibile.");
        return video.EmbeddedAudioTracks.Count != 0;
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
    public Task WriteFrameAsync(Segment segment, string image, CancellationToken token)
        => Render(segment, null, image, false, token);
    public Task WriteAsync(Segment segment, string movie, string image, bool audio, CancellationToken token)
        => Render(segment, movie, image, audio, token);

    private async Task Render(Segment segment, string? movie, string image, bool audio, CancellationToken token)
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
        if (movie == null && Math.Max(w, h) > 1024)
        {
            double ratio = 1024d / Math.Max(w, h);
            w = Math.Max(1, (int)Math.Round(w * ratio));
            h = Math.Max(1, (int)Math.Round(h * ratio));
        }
        using (var picture = await composition.GetThumbnailAsync(sample, w, h, VideoFramePrecision.NearestFrame))
        using (var stream = picture.AsStreamForRead())
        {
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            Save(frame, image, segment.Marker.Shapes);
        }
        token.ThrowIfCancellationRequested();
        if (movie == null) return;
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
            throw new InvalidOperationException($"Windows non ha completato la clip {segment.Id} ({result}).");
        var check = await MediaClip.CreateFromFileAsync(target);
        if (!audio && check.EmbeddedAudioTracks.Count != 0)
            throw new InvalidDataException("La clip contiene una traccia audio inattesa.");
        if (audio && clip.EmbeddedAudioTracks.Count > 0 && check.EmbeddedAudioTracks.Count == 0)
            throw new InvalidDataException("L'esportazione ha perso la traccia audio.");
        if (Math.Abs(check.OriginalDuration.TotalMilliseconds - segment.Length) > 500)
            throw new InvalidDataException("La durata della clip esportata non coincide con il taglio.");
    }

    internal static void Annotate(string image, IReadOnlyList<Annotation> shapes)
    {
        BitmapFrame frame;
        using (var file = File.OpenRead(image))
            frame = BitmapFrame.Create(file, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        Save(frame, image, shapes);
    }
    private static void Save(BitmapFrame frame, string image, IReadOnlyList<Annotation> shapes)
    {
        int w = frame.PixelWidth, h = frame.PixelHeight;
        var view = new DrawingVisual();
        using (var dc = view.RenderOpen())
        {
            dc.DrawImage(frame, new Rect(0, 0, w, h));
            foreach (var a in shapes)
                StrokeView.Paint(dc, a, w, h);
        }
        var output = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        output.Render(view);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(output));
        using var png = File.Create(image);
        encoder.Save(png);
    }
}
