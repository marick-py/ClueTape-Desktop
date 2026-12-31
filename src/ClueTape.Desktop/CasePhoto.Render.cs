using System.Windows.Media.Imaging;

namespace ClueTape.Desktop;

internal partial class CasePhoto
{
    internal static BitmapSource Load(string file, int maxSide = 0)
    {
        using var stream = File.OpenRead(file);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        int width = decoder.Frames[0].PixelWidth, height = decoder.Frames[0].PixelHeight;
        if (width <= 0 || height <= 0 || (long)width * height > 80_000_000)
            throw new InvalidDataException("This image is too large to open.");

        stream.Position = 0;
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        if (maxSide > 0 && Math.Max(width, height) > maxSide)
        {
            if (width >= height) bitmap.DecodePixelWidth = maxSide;
            else bitmap.DecodePixelHeight = maxSide;
        }
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    internal static Task<(int Width, int Height)> Render(CaseAsset item, string input, string output)
    {
        int width = item.Width, height = item.Height;
        var crop = item.Crop;
        var ink = item.Ink;
        return Task.Run(() =>
        {
            var flattened = Flatten(Load(input), width, height, crop, ink, 1440);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(flattened));
            using var png = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
            encoder.Save(png);
            return (flattened.PixelWidth, flattened.PixelHeight);
        });
    }

    internal static BitmapSource Preview(CaseAsset item, string input, int maxSide) =>
        item.Crop==null && item.Ink.Length==0 ? Load(input,maxSide) :
            Flatten(Load(input), item.Width, item.Height, item.Crop, item.Ink, maxSide);

    private static BitmapSource Flatten(BitmapSource image, int width, int height, Bounds? crop, Drawing[] ink, int maxSide)
    {
        var region = SourceRegion(image, crop);
        if ((width != 0 && width != image.PixelWidth) || (height != 0 && height != image.PixelHeight) ||
            (width <= 0 || height <= 0) && (crop.HasValue || ink.Length > 0))
            throw new InvalidDataException("The saved edits do not match the photo dimensions.");
        if (ink.Any(mark => !Enum.IsDefined(mark.Tool) || mark.Points.Length < 2 || mark.Points.Any(p => !p.Valid)))
            throw new InvalidDataException("The photo contains an invalid drawing.");

        var scale = Math.Min(1, (double)Math.Max(1, maxSide) / Math.Max(region.Width, region.Height));
        int w = Math.Max(1, (int)Math.Round(region.Width * scale)), h = Math.Max(1, (int)Math.Round(region.Height * scale));
        var frame = new Rect(0, 0, w, h);
        var visual = new DrawingVisual();
        // Nearest-neighbor sampling keeps a redacted pixel from bleeding into surrounding colors.
        bool masked = ink.Any(mark => mark.Tool == DrawTool.Mask);
        RenderOptions.SetBitmapScalingMode(visual, masked ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
        {
            dc.PushClip(new RectangleGeometry(frame));
            dc.DrawImage(Slice(image, crop), frame);
            PaintMarks(dc, ink, image, region, frame, solidMasks: true);
            dc.Pop();
        }
        var output = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        output.Render(visual);
        output.Freeze();
        return output;
    }

    private static Bounds SourceRegion(BitmapSource image, Bounds? crop)
    {
        if (crop is not { } region) return new(0, 0, image.PixelWidth, image.PixelHeight);
        if (!region.Valid || region.Left < 0 || region.Top < 0 ||
            region.Left > image.PixelWidth - region.Width || region.Top > image.PixelHeight - region.Height)
            throw new InvalidDataException("The saved crop is outside the photo.");
        return region;
    }

    private static BitmapSource Slice(BitmapSource image, Bounds? crop) =>
        crop is { } b ? new CroppedBitmap(image, new Int32Rect(b.Left, b.Top, b.Width, b.Height)) : image;

    private static void PaintMarks(DrawingContext dc, IEnumerable<Drawing> ink, BitmapSource image, Bounds region,
        Rect frame, bool solidMasks)
    {
        UV InRegion(UV p) => new((p.X * image.PixelWidth - region.Left) / region.Width,
            (p.Y * image.PixelHeight - region.Top) / region.Height);

        Point ToFrame(UV p)
        {
            var mapped = InRegion(p);
            return new(mapped.X * frame.Width, mapped.Y * frame.Height);
        }

        dc.PushTransform(new TranslateTransform(frame.X, frame.Y));
        foreach (var mark in ink.Where(drawing => drawing.Tool == DrawTool.Mask))
        {
            var rect = new Rect(ToFrame(mark.Points[0]), ToFrame(mark.Points[^1]));
            if (solidMasks)
            {
                var start = new Point(Math.Floor(rect.Left) - 1, Math.Floor(rect.Top) - 1);
                var end = new Point(Math.Ceiling(rect.Right) + 1, Math.Ceiling(rect.Bottom) + 1);
                rect = new Rect(start, end);
            }
            dc.DrawRectangle(Brushes.Black, solidMasks ? null : MaskOutline, rect);
        }
        foreach (var mark in ink.Where(drawing => drawing.Tool != DrawTool.Mask))
        {
            if (mark.Tool == DrawTool.Pen)
            {
                var path = new StreamGeometry();
                using (var writer = path.Open())
                {
                    writer.BeginFigure(ToFrame(mark.Points[0]), false, false);
                    for (int i = 1; i < mark.Points.Length; i++)
                        writer.LineTo(ToFrame(mark.Points[i]), true, true);
                }
                var width = Math.Clamp(Math.Min(frame.Width, frame.Height) / 165, 2.7, 18);
                dc.DrawGeometry(null, new Pen(Brushes.Black, width * 1.65) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, path);
                dc.DrawGeometry(null, new Pen(Brushes.OrangeRed, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, path);
                continue;
            }
            var from = InRegion(mark.Points[0]);
            var to = InRegion(mark.Points[^1]);
            StrokeView.Paint(dc, new(mark.Tool == DrawTool.Box ? Ink.Box : Ink.Arrow, from, to), frame.Width, frame.Height);
        }
        dc.Pop();
    }

    private static readonly Pen MaskOutline = FrozenPen(Brushes.LightGray, 1);

    private static Pen FrozenPen(Brush brush, double width)
    {
        var pen = new Pen(brush, width);
        pen.Freeze();
        return pen;
    }
}
