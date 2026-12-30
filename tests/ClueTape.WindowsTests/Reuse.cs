using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using ClueTape.Core;
using ClueTape.Desktop;

internal static partial class Program
{
    // Same video, labels, size and timestamps in both exporters. Only one rectangle
    // endpoint moves by one source pixel between the last two markers.
    private static async Task Reuse(string root)
    {
        var path = Path.GetFullPath("samples/test-pattern.mp4");
        var data = new Session { Source = "import" };
        await MediaWriter.Inspect(path,data);
        var t = data.DurationMs / 2;
        data.Add(t,Category.Note,"First observation");
        data.Add(t,Category.Bug,"Same screen");
        data.Add(t,Category.Interface,"Box",new(Ink.Box,new(.3,.3),new(.6,.6)));
        data.Add(t,Category.Interface,"One pixel wider",new(Ink.Box,new(.3,.3),new(.6 + 1d / data.VideoWidth,.6)));
        var plan = new ExportOptions(1,1,Package:Package.Images);
        var handoff = AgentPack.Prepare(data, plan, new(Media:AgentMedia.Images,MaxSide:1024));
        for (int i = 0; i < 3; i++)
        foreach (bool reuse in i == 1 ? new[] { true, false } : new[] { false, true })
        {
            var timer = Stopwatch.StartNew();
            var writer = new MediaWriter(path);
            var export = reuse ? (await handoff.WriteAsync(root, writer)).Folder :
                await Exporter.RunAsync(root, data, writer, plan);
            timer.Stop();
            Check(writer.Decodes == 1, "One source decode at one timestamp and size");
            var images = Directory.GetFiles(export, "*.png");
            long bytes = images.Sum(p => new FileInfo(p).Length);
            using var archive = ZipFile.OpenRead(Path.Combine(export,"review.zip"));
            long pixels = (long)data.VideoWidth * data.VideoHeight * images.Length;
            Console.WriteLine($"{(reuse ? "Cards" : "Summary")} · {images.Length} PNGs · {bytes} PNG bytes · {pixels} px · " +
                $"{new FileInfo(Path.Combine(export,"review.zip")).Length} ZIP bytes · {timer.ElapsedMilliseconds} ms");
            Check(images.Length == (reuse ? 3 : 4) &&
                archive.Entries.Count(e => e.Name.EndsWith(".png")) == images.Length &&
                File.Exists(Path.Combine(export,"R003.png")) && File.Exists(Path.Combine(export,"R004.png")),
                "Different annotations preserved");
            if (reuse)
            {
                var second = File.ReadAllText(Path.Combine(export,"R002.md"));
                Check(second.Contains("Same screen") && second.Contains(TimeText.Format(t)) &&
                    second.Contains("R001.png") && archive.GetEntry("R002.png") == null, "Duplicate points to the first PNG");
                if (i == 2)
                {
                    var clip = Timeline.Plan(data,1,1)[0];
                    await writer.Picture(clip,512,null,default);
                    await writer.Picture(clip with { Position = clip.Position+50 },512,null,default);
                    Check(writer.Decodes == 3, "Resizing and seeking both invalidate the small frame cache");
                }
            }
        }
    }
}
