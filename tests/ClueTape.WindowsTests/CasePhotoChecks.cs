using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ClueTape.Core;
using ClueTape.Desktop;

internal static partial class Program
{
    private static void CasePhotoChecks(string root)
    {
        const int width = 1800, height = 1200;
        var source = Path.Combine(root, "photo-original.png");
        var target = Path.Combine(root, "photo-export.png");
        var pixels = new byte[width * height * 3];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            var pixel = (y * width + x) * 3;
            if (x < 100 || x >= 1700) pixels[pixel + 2] = 255;
            else if (x >= 600 && x < 820 && y >= 300 && y < 650) pixels[pixel + 1] = 255;
            else pixels[pixel] = 255;
        }

        var frame = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr24, null, pixels, width * 3);
        var encoder = new PngBitmapEncoder();
        var metadata = new BitmapMetadata("png");
        const string titleQuery = "/tEXt/{str=Title}";
        metadata.SetQuery(titleQuery, "Private synthetic label");
        encoder.Frames.Add(BitmapFrame.Create(frame, null, metadata, null));
        using (var file = File.Create(source)) encoder.Save(file);
        var original = File.ReadAllBytes(source);
        var asset = new CaseAsset
        {
            Kind = EvidenceKind.Photo, Width = width, Height = height, Crop = new(100, 200, 1600, 800),
            Ink =
            [
                new(DrawTool.Mask, [new(600.0 / width, 300.0 / height), new(820.0 / width, 650.0 / height)]),
                new(DrawTool.Arrow, [new(.65, .25), new(.82, .35)]),
                new(DrawTool.Box, [new(.62, .48), new(.84, .56)]),
                new(DrawTool.Pen, [new(.63, .67), new(.70, .72), new(.84, .68)])
            ]
        };
        var size = CasePhoto.Render(asset, source, target).GetAwaiter().GetResult();
        Check(size == (1440, 720), "Case photo uses the crop aspect ratio and export size limit");
        Check(original.SequenceEqual(File.ReadAllBytes(source)), "Case photo original and metadata remain intact");
        var png = new FormatConvertedBitmap(CasePhoto.Load(target), PixelFormats.Bgr24, null, 0);
        var actual = new byte[size.Width * size.Height * 3];
        png.CopyPixels(actual, size.Width * 3, 0);
        bool Is(int x, int y, byte b, byte g, byte r)
        {
            int offset = (y * size.Width + x) * 3;
            return actual[offset] == b && actual[offset + 1] == g && actual[offset + 2] == r;
        }
        bool IsInk(int x, int y)
        {
            int offset = (y * size.Width + x) * 3;
            return actual[offset + 2] > 170 && actual[offset + 1] is > 15 and < 130;
        }

        Check(Is(0, 0, 255, 0, 0) && Is(1439, 719, 255, 0, 0), "Case photo excludes the outside strips");
        Check(Is(450, 90, 0, 0, 0) && Is(647, 404, 0, 0, 0) &&
            !actual.Where((value, index) => index % 3 == 1 && value == 255).Any(), "Case photo masks all private pixels at the edges");
        Check(IsInk(1148, 163) && IsInk(1130, 338) && IsInk(1044, 598), "Case photo flattens arrow, box and freehand ink");
        using var originalStream = File.OpenRead(source);
        var sourceFrame = BitmapFrame.Create(originalStream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        Check(sourceFrame.Metadata is BitmapMetadata sourceInfo && sourceInfo.ContainsQuery(titleQuery), "Synthetic original contains private metadata");
        using var rendered = File.OpenRead(target);
        var decoded = BitmapFrame.Create(rendered, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        Check(decoded.Metadata is not BitmapMetadata info || !info.ContainsQuery(titleQuery), "Case photo removes source metadata");
        var preview = CasePhoto.Preview(asset, source, 200);
        Check(preview.IsFrozen && preview.PixelWidth == 200 && preview.PixelHeight == 100, "Case photo produces bounded private thumbnails");
        Check(CasePhoto.Load(source, 150).PixelWidth == 150, "Case photo can decode a reduced copy");
    }
}
