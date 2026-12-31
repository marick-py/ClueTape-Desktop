using ClueTape.Core;
using ClueTape.Desktop;
using ScreenRecorderLib;
using System.Diagnostics;
using System.IO;
using System.Windows.Media.Imaging;

internal static partial class Program
{
    // Exercise the real encoder, time base and checkpoint with a single still.
    // No window handles, display capture, audio streams, input hooks or user files.
    private static async Task EncodeStill(string root, bool hardware, int seconds)
    {
        var info = new Session { TargetFps=30, HardwareRequested=hardware, HideCursor=true, VideoMbps=10 };
        info.SetDetail(LogDetail.Clicks);
        var path = Path.Combine(root,"still.png");
        if (!File.Exists(path))
        {
            // A plain color can hide stalls seen with text and fine detail.
            var sample = Path.GetFullPath("samples/test-pattern.mp4");
            var source = new Session { Source = "import" };
            await MediaWriter.Inspect(sample,source);
            source.Add(1233,Category.Note);
            var frame = await new MediaWriter(sample).Picture(Timeline.Plan(source,1,1).Single(),640,null,default);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(frame));
            using var output = File.Create(path);
            png.Save(output);
        }
        var job = new CaptureJob(root,new Target("Generated image",0,null,default,0),info);
        var elapsed = Stopwatch.StartNew();
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime;
        Console.WriteLine($"{Path.GetFileName(job.Folder)} · still · {seconds}s · HW requested={hardware}");
        await using (job)
        {
            job.StartSource(new ImageRecordingSource(path), null);
            int report = 60;
            while (!job.Finished.IsCompleted && job.Now < seconds * 1000)
            {
                if (!job.Running && elapsed.Elapsed.TotalSeconds > 12) break;
                if (job.Now >= 1000 && info.Markers.Count == 0) info.Add(job.Now, Category.Note, "First");
                if (job.Now >= seconds * 1000 - 1000 && info.Markers.Count == 1) info.Add(job.Now, Category.Note, "Last");
                if (job.Now >= report * 1000)
                {
                    Console.WriteLine($"{report}s · {job.Frames} callbacks");
                    report += 60;
                }
                await Task.Delay(20);
            }
            await FinishCapture(job);
        }
        var file = Path.Combine(job.Folder,Disk.Video);
        Check(FragmentRecovery.ClosedIndex(file),"Closed fragment index");
        Check(!await MediaWriter.Inspect(file,info), "No audio from a still image");
        await MediaWriter.ReadBack(file,info);
        job.AlignToVideo();
        Disk.Save(job.Folder,info);
        Console.WriteLine($"{info.DurationMs} ms · {info.FramesObserved} callbacks · {new FileInfo(file).Length} B · " +
            $"CPU {(process.TotalProcessorTime-cpu)/elapsed.Elapsed/Environment.ProcessorCount:P2} · peak {process.PeakWorkingSet64 >> 20} MiB");
        Check(info is { PendingVideo:false, VideoWidth:640, VideoHeight:360, EventsLost:0 } &&
            info.Markers.Count == 2 && info.FramesObserved >= seconds * 15 &&
            Math.Abs(info.DurationMs - info.EventOffsetMs - seconds * 1000) <= 500, "Still image timing and throughput");
        using var input = File.OpenRead(path);
        var expected = Pixels(BitmapFrame.Create(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad));
        var writer = new MediaWriter(file);
        foreach (var clip in Timeline.Plan(info,1,1))
        {
            var frame = await writer.Picture(clip, 640, null, default);
            var pixels = Pixels(frame);
            // Compare against the actual source, including the text and counter.
            // Allow H.264 color conversion and compression. Ignore alpha.
            long difference = 0;
            Check(pixels.Length == expected.Length, "Preserved image dimensions");
            for (int i=0; i<pixels.Length; i+=4)
                for (int c=0; c<3; c++) difference += Math.Abs(pixels[i+c]-expected[i+c]);
            double mean = difference / (pixels.Length * .75);
            Check(mean < 8, $"Readable frame at {clip.Marker.Time} · mean RGB error {mean:F2}");
        }
    }

    private static async Task FinishCapture(CaptureJob job)
    {
        var watch = Stopwatch.StartNew();
        job.Stop();
        if (await Task.WhenAny(job.Finished, Task.Delay(30000)) != job.Finished)
        {
            Console.Error.WriteLine("Synthetic recording failed to finalize within 30 seconds.");
            Environment.Exit(2);
        }
        if (await job.Finished is { } error) throw new InvalidOperationException(error);
        Console.WriteLine($"Finalized in {watch.ElapsedMilliseconds} ms");
    }
}
