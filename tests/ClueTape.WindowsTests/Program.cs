using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using ClueTape.Core;
using ClueTape.Desktop;

internal static partial class Program
{
    private static bool secondary;
    [STAThread]
    static int Main(string[] args)
    {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        if (args is ["--isolated-editor" or "--isolated-review"])
            return IsolatedEditor(args[0] == "--isolated-editor" ? "--editor" : "--review");
        if (args is ["--secondary", var scenario])
        {
            if (scenario is not ("--picker" or "--steady" or "--steady-software" or "--light" or "--capture" or "--economy" or "--long" or "--motion"))
                throw new ArgumentException("Secondary mode requires a small synthetic capture scenario.");
            secondary = true;
            args = [scenario];
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
        }
        Application app = args is ["--editor" or "--workflow" or "--preview" or "--review"] ? new App { ListSources = () => [] } : new Application();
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
                    case ["--case-source"]:
                        await CaseSource(root);
                        break;
                    case ["--frame-table", var moviePath]:
                        var stamps = FragmentRecovery.FrameTimes(moviePath,default);
                        Check(stamps.Length>0,"Source presentation timestamps available");
                        File.WriteAllLines(Path.Combine(root,"pts.txt"),stamps.Select(ms=>ms.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                        break;
                    case ["--install-voice"]:
                        await SpeechKit.Install(Path.Combine(root,"kit"),default);
                        Check(SpeechKit.Present(Path.Combine(root,"kit")),"Verified local speech kit");
                        break;
                    case ["--voice", var sourceVideo, var kit, var expectedWord]:
                        var voiceFile = Path.Combine(root,Disk.Video);
                        File.Copy(sourceVideo,voiceFile);
                        var live = new Session { Fragmented=true };
                        Check(await MediaWriter.Inspect(voiceFile,live),"Synthetic voice track found");
                        string Digest() => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(voiceFile)));
                        var originalHash = Digest();
                        try
                        {
                            await LocalSpeech.ReadInstalled(root,kit,new CancellationToken(true));
                            throw new Exception("Expected canceled processing.");
                        }
                        catch (OperationCanceledException) { }
                        try
                        {
                            await LocalSpeech.ReadInstalled(root,root,default);
                            throw new Exception("Expected missing runtime.");
                        }
                        catch (FileNotFoundException) { }
                        Check(Digest()==originalHash,"Original preserved after cancellation and setup failure");
                        var cues = LiveReview.Link(live,await LocalSpeech.ReadInstalled(root,kit,default));
                        Check(Digest()==originalHash,"Original preserved after transcription");
                        Check(cues.Any(c=>c.Words?.Any(w=>w.From.HasValue)==true),"Word estimates available");
                        SpeechTiming.Save(root,live,cues);
                        var restoredPhrases = SpeechTiming.Load(root,live);
                        Check(restoredPhrases.Count==cues.Count && restoredPhrases.Zip(cues).All(pair=>
                            pair.First.Owner==pair.Second.Owner && pair.First.Text==pair.Second.Text &&
                            (pair.First.Words??[]).SequenceEqual(pair.Second.Words??[])),"Local speech round trip");
                        var frames = FragmentRecovery.FrameTimes(voiceFile,default);
                        Check(frames.Length>10 && frames[0]==0 && frames.Zip(frames.Skip(1),(a,b)=>b-a).Distinct().Count()>1,
                            "Fragmented source timestamps without frame-rate extrapolation");
                        Console.WriteLine($"{cues.Sum(c=>c.Words?.Count(w=>w.From.HasValue)??0)} estimated words");
                        Check(live.Markers.Count > 0 && cues.Count > 0,"Voice-only review without typed notes");
                        live.Markers[0].Shapes.Add(new(Ink.Arrow,new(.1,.2),new(.6,.4)));
                        var handoff = await LocalSpeech.Handoff(root,live,restoredPhrases,null,default);
                        using (var zip = System.IO.Compression.ZipFile.OpenRead(Path.Combine(handoff.Folder,"review.zip")))
                        {
                            Check(zip.Entries.Any(e=>e.Name.EndsWith(".png")) &&
                                zip.Entries.All(e=>e.Name.EndsWith(".md") || e.Name.EndsWith(".png") || e.Name is "timeline.json" or "transcript.srt"),
                                "Targeted image without audio, full transcript or raw logs");
                            var found = false;
                            bool pts = false;
                            foreach (var entry in zip.Entries.Where(e=>e.Name.EndsWith(".md")))
                            {
                                using var reader = new StreamReader(entry.Open());
                                var content = reader.ReadToEnd();
                                pts |= content.Contains("source PTS");
                                found |= content.Contains(expectedWord,StringComparison.OrdinalIgnoreCase);
                            }
                            Check(found && pts,"Speech and source image timestamp in the ready handoff");
                        }
                        Console.WriteLine($"{cues.Count} cues · {live.Markers.Count} cards · {handoff.Size.Summary}");
                        break;
                    case ["--decode-voice", var input]:
                        var wav = Path.Combine(root, "speech.wav");
                        await LocalSpeech.Decode(Path.GetFullPath(input),wav,default);
                        using (var stream = new BinaryReader(File.OpenRead(wav)))
                        {
                            if (stream.ReadUInt32() != 0x46464952 || stream.BaseStream.Length < 32000)
                                throw new InvalidDataException("No PCM output.");
                        }
                        Console.WriteLine("PASS  Offline speech decode");
                        break;
                    case ["--file-software"] or ["--file-hardware"]:
                        await EncodeStill(root,args[0] == "--file-hardware",75);
                        break;
                    case ["--file-long"]:
                        await EncodeStill(root,true,600);
                        for (int i = 0; i < 3; i++) await EncodeStill(root,true,5);
                        break;
                    case ["--reuse"]:
                        await Reuse(root);
                        break;
                    case ["--offline"]:
                        await Offline(root);
                        break;
                    case ["--checkpoint"]:
                        await Checkpoint(root);
                        break;
                    case ["--seek", var bar, var encoder]:
                        await FrameClock(bar,encoder);
                        break;
                    case ["--pulses", var input]:
                        await CheckPulses(input);
                        break;
                    case ["--recover", var fixture, var duration]:
                        var original = Path.GetFullPath(fixture);
                        var sourceFolder=Disk.Create(root);
                        var broken=new Session { DurationMs=12000, PendingVideo=true, Fragmented=true };
                        broken.Add(1000,Category.Note,"Keep");
                        broken.Add(11900,Category.Note,"Only original");
                        var sourcePath=Path.Combine(sourceFolder,Disk.Video);
                        File.Copy(original,sourcePath);
                        Disk.Save(sourceFolder,broken);
                        var recoveredFolder=await MediaWriter.RecoverCopy(sourceFolder,root,default);
                        var recovered=Disk.Load(recoveredFolder);
                        Check(recovered.Recovered && recovered.Markers.Count==1 && recovered.Markers[0].AtMs==1000 &&
                            Disk.Load(sourceFolder).Markers.Count==2 && File.ReadAllBytes(original).SequenceEqual(File.ReadAllBytes(sourcePath)),
                            "Preserve the interrupted file and late marker in the original session");
                        var copy = Path.Combine(recoveredFolder,Disk.Video);
                        var ms = recovered.DurationMs;
                        Console.WriteLine("Recovered file · "+copy);
                        var video = new Session { Source = "import" };
                        bool sound = await MediaWriter.Inspect(copy,video);
                        Console.WriteLine($"Expected {duration} · recovered {ms} · Windows {video.DurationMs} · audio {sound}");
                        Check(Math.Abs(ms-long.Parse(duration)) < 100 && Math.Abs(video.DurationMs-ms)<100,"Duration follows complete fragments");
                        Check(!recovered.PendingVideo,"Both ends decode before publishing the local copy");
                        break;
                    case ["--inspect", var file, var expected]:
                        await InspectSynthetic(root, file, long.Parse(expected, System.Globalization.CultureInfo.InvariantCulture));
                        break;
                    case ["--review"]:
                        await PickerLayout((MainWindow)Application.Current.MainWindow);
                        Application.Current.MainWindow.Hide();
                        await ReviewPreview(root);
                        break;
                    case ["--picker"] when secondary:
                        app.Resources = new ResourceDictionary { Source = new Uri("/ClueTape;component/Theme.xaml", UriKind.Relative) };
                        var picker = new MainWindow(root, () => []);
                        app.MainWindow = picker;
                        ShowOnSecondary(picker,1100,860);
                        await Preview(root);
                        break;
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
                    case ["--motion"]:
                        await Capture(root, 30, true, 75, detail:LogDetail.Clicks, animate:true);
                        break;
                    case ["--steady"] or ["--steady-software"]:
                        await Capture(root, 30, args[0] == "--steady", 75, detail:LogDetail.Clicks);
                        break;
                    case ["--economy"]:
                        foreach (var level in new[] { LogDetail.Frames, LogDetail.Clicks, LogDetail.Markers })
                            await Capture(root, 30, true, 30, detail:level);
                        break;
                    case ["--long"]:
                        await Capture(root, 30, true, 600, detail:LogDetail.Clicks);
                        for (int i = 0; i < 3; i++)
                            await Capture(root, 30, true, 5);
                        break;
                    case ["--matrix"]:
                        foreach (var fps in new[] { 30, 60 })
                            foreach (var hardware in new[] { false, true })
                                await Capture(root, fps, hardware, 60, true);
                        break;
                    default: throw new ArgumentException("--file-software | --file-hardware | --file-long | --reuse | --isolated-editor | --isolated-review | --offline | --checkpoint | --pulses pulses.mp4 | --seek frame-clock.mp4 ffmpeg.exe | --recover partial.mp4 expectedMs | --inspect synthetic.mp4 expectedMs | --editor | --preview | --secondary --picker | --workflow | --light | --probe | --capture | --motion | --steady | --steady-software | --economy | --long | --matrix");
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

    private static async Task Checkpoint(string root)
    {
        Check(CaptureJob.NativeError("Write error (0xc00d36b5) in video encoder: OS_TEXT") ==
            "The video encoder stopped accepting frames. (0xc00d36b5)" &&
            CaptureJob.NativeError("Write error (0xc00d4a3e) in video encoder").Contains("buffers"),
            "Native encoder error keeps its code and an English explanation");
        var external = new System.Runtime.InteropServices.COMException("PRIVATE_PATH", unchecked((int)0x80070005));
        Check(App.Describe(external) == "Access denied. Check the source and destination permissions. (0x80070005)" &&
            !App.Describe(new FileNotFoundException("PRIVATE_PATH")).Contains("PRIVATE_PATH"),
            "System errors keep a code and omit local diagnostic data");
        var job = new CaptureJob(root, new Target("Synthetic", 0, null, default, 0), new Session());
        var folder = job.Folder;
        await using (job)
        {
            bool locked = false;
            try { using var other = Disk.BeginReview(folder); }
            catch (IOException ex) { locked = App.Describe(ex).StartsWith("The session is already open"); }
            Check(locked, "No second editor during capture");
            job.Info.Add(1700, Category.Note, "Synthetic note");
            job.Log(new(1570,"frame"));
            job.Stop();
            job.Stop(); // A second hotkey must not reopen the writer or replace the checkpoint.
            await WaitUntil(() => Disk.Load(folder).Markers.Count == 1);
            var pending = Disk.Load(folder);
            Check(pending.PendingVideo && !job.Finished.IsCompleted && pending.SavedNotes().DurationMs == 1701 &&
                File.ReadAllLines(Path.Combine(folder,Disk.Log)).Length == 1,
                "Stop flushes markers and events without waiting for a native completion");
        }
        using var lease = Disk.BeginReview(folder);
        Check(Disk.Load(folder).Markers[0].AtMs == 1700, "Session reopens after interruption");
    }

    // Headless read-back of a synthetic recording. Does not open any devices or play sound.
    private static byte[] Pixels(System.Windows.Media.Imaging.BitmapSource input)
    {
        var converted = new System.Windows.Media.Imaging.FormatConvertedBitmap(input,PixelFormats.Bgra32,null,0);
        var pixels = new byte[converted.PixelWidth*converted.PixelHeight*4];
        converted.CopyPixels(pixels,converted.PixelWidth*4,0);
        return pixels;
    }

    private static async Task InspectSynthetic(string root, string file, long expected)
    {
        if (expected < 500) throw new ArgumentOutOfRangeException(nameof(expected));
        var input = Path.GetFullPath(file);
        var session = new Session { Source = "import" };
        var sound = await MediaWriter.Inspect(input, session);
        Console.WriteLine($"MP4 {session.VideoWidth}x{session.VideoHeight} {session.DurationMs}ms · audio={sound}");
        Check(Math.Abs(session.DurationMs - expected) < 400, "Synthetic duration");
        session.Add(200, Category.Note);
        session.Add(session.DurationMs - 200, Category.Note);
        var renderer = new MediaWriter(input);
        foreach (var clip in Timeline.Plan(session, 1, 1))
        {
            var image = await renderer.Picture(clip, 256, null, default);
            Check(image.PixelWidth > 0 && image.PixelHeight > 0, $"Seek to {clip.Marker.Time}");
        }
        var delivery = AgentPack.Prepare(session, new(1,1), new(Only: ["R002"], Media: AgentMedia.Clips));
        var export = await delivery.WriteAsync(root, renderer);
        var picture = delivery.PictureFor("R002.md")!.Value;
        var preview = await renderer.Picture(picture.Clip, int.MaxValue, null, default);
        using var stream = File.OpenRead(Path.Combine(export.Folder,"R002.png"));
        var imageOnDisk = System.Windows.Media.Imaging.BitmapFrame.Create(stream);
        Check(Pixels(preview).SequenceEqual(Pixels(imageOnDisk)), "Clip image matches the preview pixel for pixel");
        var result = new Session { Source = "import" };
        Check(!await MediaWriter.Inspect(Path.Combine(export.Folder, "R002.mp4"), result)
              && Math.Abs(result.DurationMs - 1200) < 150, "Last interval as a silent clip");
    }

    private static async Task FrameClock(string source, string ffmpeg)
    {
        var path = Path.GetFullPath(source);
        if (Path.GetFileName(path) != "frame-clock.mp4") throw new InvalidDataException("Use tests/AudioTiming.ps1.");
        var copy = Path.Combine(Path.GetDirectoryName(path)!, "adjusted.mp4");
        await new FfmpegWriter(ffmpeg,path).CopyForWindowsAsync(copy, default);
        var session = new Session { Source = "import" };
        if (!await MediaWriter.Inspect(copy, session) || session.DurationMs != 5000 || session.TargetFps != 30)
            throw new InvalidDataException("Unexpected track or timing in the adjusted MP4.");
        var writer = new MediaWriter(copy);
        foreach (long ms in new long[] { 0, 34, 467, 1234, 2190, 2800, 3200, 4210, 4900, 4999 })
            session.Add(ms, Category.Note);
        foreach (var clip in Timeline.Plan(session,1,1))
        {
            var image = await writer.Picture(clip,1024,null,default);
            var pixels = Pixels(image);
            // The first white pixel of each frame is four pixels further right.
            int x = 0;
            while (x < image.PixelWidth && pixels[4*x] < 128) x++;
            if (x == image.PixelWidth || Math.Abs(x - 4 * (clip.Marker.AtMs * 30 / 1000)) > 1)
                throw new InvalidDataException($"Frame clock mismatch at {clip.Marker.Time} · x = {x}.");
        }
        Check(writer.Decodes == 10, "MP4 with reordered frames · 10 native thumbnail positions including the last millisecond");
    }

    // tests/AudioTiming.ps1 generates the source and independently decodes both outputs.
    private static async Task CheckPulses(string input)
    {
        var file = Path.GetFullPath(input);
        string folder = Path.GetDirectoryName(file)!;
        var data = new Session { Source = "import" };
        if (Path.GetFileName(file) != "pulses.mp4" || !await MediaWriter.Inspect(file,data) ||
            Math.Abs(data.DurationMs - 8000) > 75 || (data.VideoWidth,data.VideoHeight) != (640,360))
            throw new InvalidDataException("Use tests/AudioTiming.ps1 to prepare the input.");
        data.Add(4230,Category.Note);
        foreach (bool sound in new[] { false, true })
        {
            var pack = AgentPack.Prepare(data,new(3,3),new(Media:AgentMedia.Clips,Audio:sound));
            var export = await pack.WriteAsync(folder, new MediaWriter(file));
            Check(export.Size.VideoMs == 6000, "Six-second interval starting at 1.230 s");
            File.Copy(Path.Combine(export.Folder,"R001.mp4"),Path.Combine(folder,sound ? "sound.mp4" : "mute.mp4"));
        }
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
        Check(index.Items.All(i => i.Observations?.Frames > 0 && i.ClipMs == 1000), "Clip with callbacks");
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
                    Check(color[0] < 60 && color[1] > 190 && color[2] < 60, $"Corner {x}, {y} in PNG");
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
            throw new InvalidDataException("Cancellation ignored");
        }
        catch (OperationCanceledException) { }
        Check(Disk.Load(dir).Id == session.Id && File.Exists(Path.Combine(previous, "review.zip")) &&
            new FileInfo(video).Length == original && !Directory.EnumerateDirectories(dir, "*.partial").Any(),
            "In-progress cancellation preserves session and previous ZIP");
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

    static async Task Capture(string root, int fps, bool hardware, int seconds, bool large = false, LogDetail detail = LogDetail.Frames, bool animate = false)
    {
        var label = new TextBlock { Foreground = Brushes.White, FontSize = 24, Margin = new Thickness(30) };
        var stop = new Button { Content = "Stop", Width = 100, Height = 48 };
        var grid = new Grid { Children = { label, stop } };
        if (secondary) stop.Visibility = Visibility.Collapsed;
        if (seconds == 30)
            foreach (var x in new[] { HorizontalAlignment.Left, HorizontalAlignment.Right })
                foreach (var y in new[] { VerticalAlignment.Top, VerticalAlignment.Bottom })
                    grid.Children.Add(new Border { Background = Brushes.Lime, Width = 24, Height = 24,
                        HorizontalAlignment = x, VerticalAlignment = y });
        var window = new Window
        {
            Title = "ClueTape · Silent synthetic recording", WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize, ShowActivated = false, Left = 0, Top = 0,
            Width = 640, Height = 360, Content = grid, Background = Brushes.DarkBlue
        };
        // Allow a 1440p synthetic surface even on a smaller desktop.
        if (large)
            window.SourceInitialized += (_, _) =>
                HwndSource.FromHwnd(new WindowInteropHelper(window).Handle)!.AddHook(MaxSize);
        if (secondary) ShowOnSecondary(window);
        else window.Show();
        if (large)
        {
            var dpi = VisualTreeHelper.GetDpi(window);
            window.Width = 2560 / dpi.DpiScaleX;
            window.Height = 1440 / dpi.DpiScaleY;
        }
        await Task.Delay(350);
        var target = new Target("Test", new WindowInteropHelper(window).Handle, null, default, (uint)Environment.ProcessId);
        if (target.IsDisplay || !target.Alive) throw new InvalidOperationException("Missing test target.");
        if (large && (target.Area.Width != 2560 || target.Area.Height != 1440))
            throw new InvalidOperationException($"Test dimensions unavailable · {target.Area}");
        var data = new Session { TargetFps = fps, HardwareRequested = hardware, VideoMbps = fps == 15 ? 4 : 0, HideCursor = true };
        data.SetDetail(detail);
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
                label.Text = $"REC · SILENT TEST   {(!animate && (seconds is 75 or 600) ? ms / 1000 * 1000 : ms)} ms";
                if (ms >= next)
                {
                    data.Add(ms, Category.Bug, "Color change");
                    // Synthetic packets only. These tests never register for user input.
                    InputSession.LogMouse(job, new() { Buttons = 1 }, new UV(.2,.3), ms);
                    InputSession.LogMouse(job, new() { Buttons = 2 }, new UV(.2,.3), ms);
                    window.Background = data.Markers.Count % 2 == 1 ? Brushes.White : Brushes.DarkBlue;
                    label.Foreground = data.Markers.Count % 2 == 1 ? Brushes.Black : Brushes.White;
                    next = data.Markers.Count == 1 ? seconds * 1000 - 1500 : int.MaxValue;
                    Disk.Save(job.Folder, data);
                }
                if (ms >= report)
                {
                    proc.Refresh();
                    Console.WriteLine($"{ms} ms · {job.Frames} callbacks · {proc.WorkingSet64 >> 20} MiB");
                    report += 60000;
                }
                await Task.Delay(14);
            }
            Console.WriteLine($"Stop at {job.Now} ms");
            await FinishCapture(job);
        }
        finally
        {
            await job.DisposeAsync();
            if (window.IsVisible) window.Close();
        }
        if (await MediaWriter.Inspect(Path.Combine(job.Folder, Disk.Video), data))
            throw new InvalidDataException("Unexpected audio track.");
        job.AlignToVideo();
        Disk.Save(job.Folder, data);
        Console.WriteLine($"Offset {data.EventOffsetMs} ms");
        Console.WriteLine($"MP4 {data.VideoWidth}x{data.VideoHeight} {data.DurationMs}ms · {data.FramesObserved} callbacks · lost {data.EventsLost} · CPU {(proc.TotalProcessorTime - cpu) / clock.Elapsed / Environment.ProcessorCount:P2}");
        var log = new FileInfo(Path.Combine(job.Folder, Disk.Log));
        long count = log.Exists ? File.ReadLines(log.FullName).LongCount() : 0;
        Console.WriteLine($"{detail} · {(log.Exists ? log.Length : 0)} log bytes · {count} lines · peak working set {proc.PeakWorkingSet64 >> 20} MiB");
        if (detail == LogDetail.Markers ? log.Exists : count != (detail == LogDetail.Clicks ? 4 : data.FramesObserved))
            throw new InvalidDataException("Unexpected detail or incomplete log.");
        if (cancelled || data.Markers.Count != 2 || data.EventsLost != 0 || data.FramesObserved == 0 ||
            Math.Abs(data.DurationMs - data.EventOffsetMs - seconds * 1000) > 500) throw new InvalidDataException("Incomplete capture.");
    }
}
