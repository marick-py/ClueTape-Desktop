using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using ReviewKit.Core;
using ReviewKit.Desktop;

internal static partial class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        Application app = args is ["--editor" or "--workflow" or "--preview"] ? new App { ListSources = () => [] } : new Application();
        if (app is App desktop) desktop.InitializeComponent();
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        app.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                var root = Path.GetFullPath("artifacts/windows-" + Guid.NewGuid().ToString("N")[..8]);
                Directory.CreateDirectory(root);
                Console.WriteLine(root);
                switch (args)
                {
                    case ["--preview"]:
                        await Preview(root);
                        break;
                    case ["--workflow"]:
                        await Workflow(root);
                        break;
                    case ["--editor"]:
                        await EditorTest(root);
                        break;
                    case ["--light"]:
                        await Capture(root, 15, true, 6);
                        break;
                    case ["--probe"]:
                        await Capture(root, 30, false, 5);
                        await Capture(root, 60, true, 5);
                        break;
                    case ["--capture"]:
                        await Capture(root, 30, false, 30);
                        await CaptureExport(Directory.GetDirectories(root, "RK-*").Single());
                        break;
                    case ["--long"]:
                        await Capture(root, 30, true, 600);
                        for (int i = 0; i < 3; i++)
                            await Capture(root, 30, true, 5);
                        break;
                    case ["--matrix"]:
                        foreach (var fps in new[] { 30, 60 })
                            foreach (var hardware in new[] { false, true })
                                await Capture(root, fps, hardware, 60, true);
                        break;
                    default: throw new ArgumentException("--editor | --preview | --workflow | --light | --probe | --capture | --long | --matrix");
                }
                Console.WriteLine("PASS");
                app.Shutdown(0);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e);
                app.Shutdown(1);
            }
        }, System.Windows.Threading.DispatcherPriority.Background);
        return app.Run();
    }

    private static async Task CaptureExport(string dir)
    {
        var video = Path.Combine(dir, Disk.Video);
        var original = new FileInfo(video).Length;
        var writer = new MediaWriter(video);
        var session = Disk.Load(dir);
        var previous = await Exporter.RunAsync(dir, session, writer, new(1, 1));
        var index = System.Text.Json.JsonSerializer.Deserialize<IndexFile>(
            File.ReadAllText(Path.Combine(previous, "index.json")), Disk.Compact)!;
        Check(index.Items.All(i => i.Observations?.Frames > 0 && i.ClipMs == 1000), "Clip con callback");
        using (var stream = File.OpenRead(Path.Combine(previous, "R001.png")))
        {
            var frame = System.Windows.Media.Imaging.BitmapFrame.Create(stream);
            var pixels = new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
            foreach (int x in new[] { 12, session.VideoWidth - 12 })
                foreach (int y in new[] { 12, session.VideoHeight - 12 })
                {
                    var p = new Bounds(0, 0, session.VideoWidth, session.VideoHeight).Point(x, y)!.Value;
                    var color = new byte[4];
                    pixels.CopyPixels(new Int32Rect((int)(p.X * pixels.PixelWidth), (int)(p.Y * pixels.PixelHeight), 1, 1), color, 4, 0);
                    Check(color[0] < 60 && color[1] > 190 && color[2] < 60, $"Angolo {x}, {y} nel PNG");
                }
        }
        using var cancel = new CancellationTokenSource();
        var task = Exporter.RunAsync(dir, session, writer, new(30, 30), token: cancel.Token);
        await WaitUntil(() => task.IsCompleted || Directory.EnumerateDirectories(dir, "*.partial")
            .Any(p => File.Exists(Path.Combine(p, "R001.mp4"))));
        cancel.Cancel();
        try
        {
            await task;
            throw new InvalidDataException("Annullamento ignorato");
        }
        catch (OperationCanceledException) { }
        Check(Disk.Load(dir).Id == session.Id && File.Exists(Path.Combine(previous, "review.zip")) &&
            new FileInfo(video).Length == original && !Directory.EnumerateDirectories(dir, "*.partial").Any(),
            "Annullamento in corso, sessione e ZIP precedente conservati");
    }

    static nint MaxSize(nint hwnd, int message, nint w, nint l, ref bool handled)
    {
        if (message == 0x24) // WM_GETMINMAXINFO, ptMaxTrackSize
        {
            System.Runtime.InteropServices.Marshal.WriteInt32(l, 32, 2560);
            System.Runtime.InteropServices.Marshal.WriteInt32(l, 36, 1440);
            handled = true;
        }
        return 0;
    }

    static async Task Capture(string root, int fps, bool hardware, int seconds, bool large = false)
    {
        var label = new TextBlock { Foreground = Brushes.White, FontSize = 24, Margin = new Thickness(30) };
        var stop = new Button { Content = "Stop", Width = 100, Height = 48 };
        var grid = new Grid { Children = { label, stop } };
        if (seconds == 30)
            foreach (var x in new[] { HorizontalAlignment.Left, HorizontalAlignment.Right })
                foreach (var y in new[] { VerticalAlignment.Top, VerticalAlignment.Bottom })
                    grid.Children.Add(new Border { Background = Brushes.Lime, Width = 24, Height = 24,
                        HorizontalAlignment = x, VerticalAlignment = y });
        var window = new Window
        {
            Title = "ReviewKit · REC sintetica senza audio", WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize, ShowActivated = false, Left = 0, Top = 0,
            Width = 640, Height = 360, Content = grid, Background = Brushes.DarkBlue
        };
        // Allow a 1440p synthetic surface even on a smaller desktop.
        if (large)
            window.SourceInitialized += (_, _) =>
                HwndSource.FromHwnd(new WindowInteropHelper(window).Handle)!.AddHook(MaxSize);
        window.Show();
        if (large)
        {
            var dpi = VisualTreeHelper.GetDpi(window);
            window.Width = 2560 / dpi.DpiScaleX;
            window.Height = 1440 / dpi.DpiScaleY;
        }
        await Task.Delay(350);
        var target = new Target("Test", new WindowInteropHelper(window).Handle, null, default, (uint)Environment.ProcessId);
        if (target.IsDisplay || !target.Alive) throw new InvalidOperationException("Target di prova assente.");
        if (large && (target.Area.Width != 2560 || target.Area.Height != 1440))
            throw new InvalidOperationException($"Dimensioni di prova non disponibili: {target.Area}");
        var data = new Session { TargetFps = fps, HardwareRequested = hardware, VideoMbps = fps == 15 ? 4 : 0, HideCursor = fps == 15 };
        var job = new CaptureJob(root, target, data);
        using var proc = Process.GetCurrentProcess();
        Console.WriteLine($"{Path.GetFileName(job.Folder)} {target.Area} {fps} fps HW={hardware} {seconds}s dpi={VisualTreeHelper.GetDpi(window).PixelsPerInchX}");
        var cpu = proc.TotalProcessorTime;
        var clock = Stopwatch.StartNew();
        bool cancelled = false;
        stop.Click += (_, _) => cancelled = true;
        try
        {
            job.Start(null);
            var next = 1500;
            var report = 5000;
            while (!cancelled && target.Alive && !job.Finished.IsCompleted && job.Now < seconds * 1000)
            {
                if (!job.Running && clock.Elapsed.TotalSeconds > 15) break;
                long ms = job.Now;
                label.Text = $"REC · TEST SENZA AUDIO   {(seconds == 600 ? ms / 1000 * 1000 : ms)} ms";
                if (ms >= next)
                {
                    data.Add(ms, Category.Bug, "Cambio colore");
                    window.Background = data.Markers.Count % 2 == 1 ? Brushes.White : Brushes.DarkBlue;
                    label.Foreground = data.Markers.Count % 2 == 1 ? Brushes.Black : Brushes.White;
                    next = data.Markers.Count == 1 ? seconds * 1000 - 1500 : int.MaxValue;
                    Disk.Save(job.Folder, data);
                }
                if (ms >= report)
                {
                    proc.Refresh();
                    Console.WriteLine($"{ms} ms · {job.Frames} callback · {proc.WorkingSet64 >> 20} MiB");
                    report += 60000;
                }
                await Task.Delay(14);
            }
            Console.WriteLine($"Stop a {job.Now} ms");
            job.Stop();
            if (await job.Finished is { } error) throw new InvalidOperationException(error);
        }
        finally
        {
            await job.DisposeAsync();
            if (window.IsVisible) window.Close();
        }
        if (await MediaWriter.Inspect(Path.Combine(job.Folder, Disk.Video), data))
            throw new InvalidDataException("Traccia audio inattesa.");
        job.AlignToVideo();
        Disk.Save(job.Folder, data);
        Console.WriteLine($"Offset {data.EventOffsetMs} ms");
        Console.WriteLine($"MP4 {data.VideoWidth}x{data.VideoHeight} {data.DurationMs}ms · {data.FramesObserved} callback · persi {data.EventsLost} · CPU {(proc.TotalProcessorTime - cpu) / clock.Elapsed / Environment.ProcessorCount:P2}");
        if (cancelled || data.Markers.Count != 2 || data.EventsLost != 0 || data.FramesObserved == 0 ||
            Math.Abs(data.DurationMs - data.EventOffsetMs - seconds * 1000) > 500) throw new InvalidDataException("Cattura incompleta.");
    }
}
