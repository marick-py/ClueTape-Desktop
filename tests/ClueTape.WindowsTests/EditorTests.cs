using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media;
using ClueTape.Core;
using ClueTape.Desktop;

internal static partial class Program
{
    static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidDataException(name);
        Console.WriteLine("OK · " + name);
    }

    static IEnumerable<T> Children<T>(DependencyObject control)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(control).OfType<DependencyObject>())
        {
            if (child is T item) yield return item;
            foreach (var nested in Children<T>(child)) yield return nested;
        }
    }

    static void Click(DependencyObject control, string caption)
    {
        var button = Children<Button>(control).Single(b => b.Content as string == caption);
        if (!button.IsEnabled) throw new InvalidOperationException(caption);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    static async Task MouseTest(string root, Target target)
    {
        var job = new CaptureJob(root, target, new() { Pointer = true });
        var area = target.Area;
        var a = area.Point(area.Left, area.Top)!.Value;
        var b = area.Point(area.Left + area.Width - 1, area.Top + area.Height - 1)!.Value;
        await using (job)
        {
            InputSession.LogMouse(job, new() { Buttons = 1 }, a, 0);
            for (int i = 0; i < 8000; i++)
                InputSession.LogMouse(job, new() { Dx = 1 }, new(i / 8000d, .5), i / 8);
            InputSession.LogMouse(job, new() { Buttons = 2 }, b, 1000);
            InputSession.LogMouse(job, new() { Buttons = 1024, Wheel = -120 }, b, 1010);
            InputSession.LogMouse(job, new() { Buttons = 2048, Wheel = 120 }, a, 1020);
            InputSession.LogMouse(job, new() { Buttons = 64 | 128 | 256 | 512 }, a, 1030);
        }
        var events = File.ReadLines(Path.Combine(job.Folder, Disk.Log))
            .Select(line => JsonSerializer.Deserialize<Trace>(line, Disk.Compact)!).ToArray();
        Check(job.Info.EventsLost == 0 && events.Length == 8008 && events[0] == new Trace(0, "leftDown", a) &&
            events[8001] == new Trace(1000, "leftUp", b) && events.Count(e => e.Event == "move") == 8000 &&
            events[8002] is { Event: "wheel", Delta: -120 } && events[8003] is { Event: "hWheel", Delta: 120 } &&
            events.Skip(8004).Select(e => e.Event).SequenceEqual(["x1Down", "x1Up", "x2Down", "x2Up"]),
            "Synthetic mouse, dragging, scrolling, side buttons and queue");
        foreach (var level in Enum.GetValues<LogDetail>())
        {
            var session = new Session();
            session.SetDetail(level);
            var sample = new CaptureJob(root, target, session);
            await using (sample)
            {
                for (int i = 0; i < 8000; i++)
                    InputSession.LogMouse(sample, new() { Dx = 1, Buttons = (ushort)(i == 9 ? 1 : 0) }, a, i / 8);
                InputSession.LogMouse(sample, new() { Buttons = 2 }, a, 1001);
                InputSession.LogMouse(sample, new() { Buttons = 1024, Wheel = -120 }, b, 1002);
            }
            var log = Path.Combine(sample.Folder, Disk.Log);
            long count = File.Exists(log) ? File.ReadLines(log).LongCount() : 0;
            long expected = level switch { LogDetail.Full => 8003, LogDetail.Sampled => 13, LogDetail.Clicks => 3, _ => 0 };
            Check(count == expected && session.EventsLost == 0 && File.Exists(log) == (level != LogDetail.Markers) &&
                Disk.Load(sample.Folder).Recording == level, $"{level} · {count} records from 8,000 moves and 3 actions");
        }
    }

    static async Task EditorTest(string root)
    {
        var main = (MainWindow)Application.Current.MainWindow;
        await Task.Delay(350);
        Check((LogDetail)main.Detail.SelectedIndex == LogDetail.Clicks && main.FirstRead.SelectedIndex == 0,
            "Initial profile with clicks and quick first read");
        Check(!main.Start.IsEnabled && main.Fps.SelectedIndex == 1 && main.Mic.IsChecked == false && main.Loopback.IsChecked == false,
            "Start without a selected source and with audio off");
        Check(!new Target("Test", 0, "missing", new(0, 0, 100, 100), 0).Alive, "Missing display rejected");
        int calls = 0;
        main.ListMicrophones = () => ++calls == 1 ? [new("First","one")] : [new("Second","two")];
        Click(main, "Refresh");
        Check(calls == 0 && main.Mics.ItemsSource == null, "Launching and refreshing with audio off skip microphone discovery");
        main.Mic.IsChecked = true;
        Check(calls == 1 && main.Mics.Items.Count == 2, "Microphone selection lists inputs on demand");
        main.Mics.SelectedIndex = 1;
        Click(main, "Refresh");
        Click(main, "Refresh");
        Check(calls == 3 && main.Mics.SelectedIndex == -1, "No silent fallback to the default microphone");
        main.Mic.IsChecked = false;
        var silent = CaptureJob.AudioSettings(new(), "unused", "unused");
        Check(silent.IsAudioEnabled == false && silent.IsInputDeviceEnabled == false && silent.IsOutputDeviceEnabled == false &&
            string.IsNullOrEmpty(silent.AudioInputDevice) && string.IsNullOrEmpty(silent.AudioOutputDevice), "Audio off");
        foreach (bool input in new[] { true, false })
        {
            try
            {
                CaptureJob.AudioSettings(new() { Microphone = input, SystemAudio = !input }, null, " ");
                throw new InvalidDataException("An empty endpoint would follow the system default.");
            }
            catch (InvalidOperationException ex)
            {
                Check(ex.Message == (input ? "Choose a microphone." : "Choose an audio output."),
                    "No fallback to a different audio endpoint");
            }
        }
        var selected = CaptureJob.AudioSettings(new() { Microphone = true }, "synthetic input", null);
        Check(selected.IsInputDeviceEnabled == true && selected.IsOutputDeviceEnabled == false && selected.AudioInputDevice == "synthetic input",
            "Selected microphone only, without opening a stream");
        var pc = CaptureJob.AudioSettings(new() { SystemAudio = true }, null, "synthetic output");
        Check(pc.IsInputDeviceEnabled == false && pc.IsOutputDeviceEnabled == true && pc.OutputVolume == 1f, "PC output only");
        var both = CaptureJob.AudioSettings(new() { SystemAudio=true, Microphone=true }, "input", "output");
        Check(both.IsInputDeviceEnabled == true && both.IsOutputDeviceEnabled == true && both.OutputVolume == 0.35f &&
            both.AudioOutputDevice == "output" && both.AudioInputDevice == "input", "Explicit endpoints with attenuated PC audio");
        try
        {
            CaptureJob.ValidateMicrophone(new("Test", "invalid-device"));
            throw new InvalidDataException("Nonexistent device accepted.");
        }
        catch (InvalidOperationException) { Console.WriteLine("OK · missing microphone rejected"); }

        var folder = Disk.Create(root);
        var video = Path.Combine(folder, Disk.Video);
        File.Copy("samples/test-pattern.mp4", video);
        var session = new Session { Source = "import" };
        await MediaWriter.Inspect(video, session);
        Check(await MediaWriter.DarkFrames(video, CancellationToken.None) == 0, "Readable frames from the test pattern");
        var legacy = Path.GetFullPath("artifacts/legacy-rc3");
        if (Directory.Exists(legacy))
        {
            var before = Disk.Load(legacy);
            await MediaWriter.Inspect(Path.Combine(legacy, Disk.Video), before);
            Check(before.Markers.Count == 2 && before.Schema == 1 && before.EventOffsetMs == 988 &&
                before.DurationMs == 31000 && before.Markers.All(m => m.Note.Length == 13) && before.Markers[0].Note == before.Markers[1].Note, "Open RC3 Windows sample");
            var old = new Editor(legacy, before);
            old.Show();
            await WaitUntil(() => old.Player.NaturalDuration.HasTimeSpan);
            Check(old.List.Items.Count == 2 && old.Seek.Value == 2491, "RC3 playback and markers");
            old.Close();
        }
        var editor = new Editor(folder, session) { ShowActivated = false };
        editor.Show();
        var host = new WindowInteropHelper(main).Handle;
        var other = new WindowInteropHelper(editor).Handle;
        var target = new Target("Test", host, null, default, (uint)Environment.ProcessId);
        Check(Native.OwnsPoint(target, host, host) && !Native.OwnsPoint(target, other, host) &&
            !Native.OwnsPoint(target, host, other), "Reject external focus and overlapping window");
        await MouseTest(root, target);
        await WaitUntil(() => editor.Player.NaturalDuration.HasTimeSpan);
        Check(editor.Empty.IsVisible && !editor.Export.IsEnabled, "Empty-state guidance");
        editor.Player.IsMuted = true;
        Click(editor, "Play");
        await WaitUntil(() => editor.Player.Position.TotalMilliseconds > 100);
        Console.WriteLine("OK · MP4 playback");
        editor.Seek.Value = 0;
        Check(editor.Shortcut(Key.T,ModifierKeys.Control) && !editor.Shortcut(Key.M,ModifierKeys.None),
            "Local timeline shortcut and no shortcut inside plain text");
        Slider.IncreaseLarge.Execute(null,editor.Seek);
        Slider.IncreaseLarge.Execute(null,editor.Seek);
        await Task.Delay(300);
        Check(Math.Abs(editor.Player.Position.TotalMilliseconds - 2000) < 70, "Seek 2 s");
        Check(editor.Shortcut(Key.M,ModifierKeys.Control) && editor.NoteBox.IsVisible && session.Markers.Count == 1,
            "Ctrl+M creates a marker ready for a note");
        editor.LibraryName.Text = "  Checkout retry  ";
        editor.NoteBox.Text = "Test café\r\nsecond line";
        editor.Kind.SelectedIndex = (int)Category.Interface;
        Check(editor.Shortcut(Key.E,ModifierKeys.Control) && editor.Expected.IsVisible, "Expected result shortcut");
        editor.Expected.Text = "Updated state";
        editor.State.SelectedIndex = (int)Outcome.Reproduced;
        editor.Layer.CompleteStroke(new(.2, .25), new(.7, .5));
        editor.Tool.SelectedIndex = 1;
        editor.Layer.CompleteStroke(new(.1, .2), new(.4, .4));
        Check(session.Markers.Single().Shapes is [{ Tool: Ink.Arrow }, { Tool: Ink.Box }], "Vector drawing tools");
        Click(editor, "Undo stroke");
        Click(editor, "+50 ms");
        Click(editor, "Move marker here");
        editor.ContextBox.Text = "LOCAL_DRAFT";
        editor.ShareDraft.IsChecked = true;
        editor.Seek.Value = 3210;
        editor.Close();
        var loaded = Disk.Load(folder);
        var again = new Editor(folder, loaded) { ShowActivated = false, Width = 960, Height = 660 };
        again.Show();
        await Task.Delay(800);
        Check(loaded.LocalName == "Checkout retry" && again.LibraryName.Text == loaded.LocalName, "Local label survives reopening");
        Check(again.ContextBox.Text == "LOCAL_DRAFT" && again.ShareDraft.IsChecked == false &&
            !File.ReadAllText(Path.Combine(folder,Disk.Manifest)).Contains("LOCAL_DRAFT"),"Reopen a local draft without sharing it");
        Check(again.Seek.Value == 3210 && again.NoteBox.Text == "Test café\r\nsecond line" &&
            again.Kind.SelectedIndex == (int)Category.Interface && again.Expected.Text == "Updated state" &&
            again.State.SelectedIndex == (int)Outcome.Reproduced && again.Layer.Shapes is [{ Tool: Ink.Arrow }],
            "Reopen with note, category, position and arrow");
        Check(again.Shortcut(Key.L,ModifierKeys.Control) && (string)again.Loop.Content == "Stop loop" &&
            again.Seek.Value == 50, "Loop from two seconds before the marker");
        again.Shortcut(Key.L,ModifierKeys.Control);
        Check(again.Seek.Value == 2050 && (string)again.Loop.Content == "Loop ±2 s", "End loop at marker");
        again.Seek.Value = 500;
        ((Button)again.Flags.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(again.Seek.Value == 2050 && again.Edit.IsVisible, "Jump directly from timeline marker");
        Check(again.Stage.ActualHeight > 70 && again.List.ActualHeight > 30 && again.Export.IsEnabled, "Compact editor");
        again.Width = 910;
        again.Height = 470;
        await Task.Delay(250);
        Check(again.Viewport.ScrollableHeight > 0 && again.Viewport.ScrollableWidth > 0 &&
            again.Stage.ActualHeight > 70 && again.List.ActualHeight > 30, "Small logical viewport with scrolling");
        Check(again.Delivery.SelectedIndex == (int)Package.Text && !again.ClipOptions.IsVisible &&
            again.Sound.IsChecked == false && again.Events.IsChecked == false, "A new review starts with text, no audio or raw events");
        again.Delivery.SelectedIndex = (int)Package.Clips;
        again.Sound.IsChecked = again.Full.IsChecked = again.Events.IsChecked = true;
        again.ExportLimit.SelectedIndex = (int)Allowance.Small;
        Check(!again.Full.IsEnabled && !again.Events.IsEnabled && again.Full.IsChecked == false &&
            again.Events.IsChecked == false && again.DeliveryHint.Text.Contains("2,000"), "An explicit limit clears incompatible attachments");
        again.ExportLimit.SelectedIndex = (int)Allowance.Standard;
        Check(again.Full.IsEnabled && again.Full.IsChecked == false, "Restoring standard leaves full video off");
        again.Full.IsChecked = true;
        again.Delivery.SelectedIndex = 1;
        Check(!again.ClipOptions.IsVisible && again.Full.IsChecked == false && again.BriefButton.IsEnabled,
            "Summary without full video");
        again.Delivery.SelectedIndex = 2;
        Check(again.DeliveryHint.Text.Contains("1024"), "Visual profile");
        again.Delivery.SelectedIndex = 0;
        Check(again.ClipOptions.IsVisible && again.Full.IsChecked == false && again.Sound.IsChecked == false, "Switching back to clips keeps full video and sound off");
        _ = again.Dispatcher.InvokeAsync(() => again.Shortcut(Key.Enter,ModifierKeys.Control));
        await WaitUntil(() => Open<AgentWindow>()?.Create.IsEnabled == true);
        var agent = Open<AgentWindow>()!;
        Check(agent.Smart.IsChecked == true && agent.Pages.Items.Contains("START-HERE.md") &&
            agent.Pages.Items.Contains("timeline.json") && agent.Pages.Items.Contains("observations/R001.md"),
            "Smart Review defaults to progressive reading");
        Check(!agent.Mouse.IsEnabled && !agent.Signals.IsEnabled && agent.Body.Text.Contains("R001") && !agent.Body.Text.Contains(".md"), "Editor handoff without invented events");
        string? copied = null;
        agent.CopyText = value => copied = value;
        Check(!agent.CopyShortcut(Key.C,ModifierKeys.Control) && copied == null &&
            agent.CopyShortcut(Key.C,ModifierKeys.Control | ModifierKeys.Shift), "Copy shortcut leaves Ctrl+C available for a selection");
        Check(copied != null && copied.Contains("Updated state") && copied.Contains("Test café") &&
            copied.ReplaceLineEndings() == agent.Body.Text.ReplaceLineEndings(), "Copy action matches preview using a test sink");
        agent.Close();
        again.Close();
        var example = new Session { DurationMs = 5000, VideoWidth = 640, VideoHeight = 360 };
        var diagnostics = new Editor(folder, example);
        diagnostics.Show();
        var trace = Path.Combine(root, "terminal.jsonl");
        File.WriteAllLines(trace, ["""{"format":"reviewkit-terminal/1"}""",
            JsonSerializer.Serialize(new { utcMs = example.StartUtc.ToUnixTimeMilliseconds() + 1440, kind = "terminalWarning" })]);
        var manual = new TracksWindow([trace], loaded, 2500);
        _ = diagnostics.Dispatcher.InvokeAsync(() => manual.ShowDialog());
        await WaitUntil(() => manual.Adjust.IsEnabled);
        Check(!manual.Confirm.IsEnabled && !manual.Shift.IsEnabled, "Imported video needs an explicit anchor");
        async Task Match(TracksWindow dialog)
        {
            _ = dialog.Dispatcher.InvokeAsync(() => Click(dialog,"Find reference…"));
            await WaitUntil(() => Open<EventPicker>()?.Confirm.IsEnabled == true);
            var events = Open<EventPicker>()!;
            Check(!events.Mark.IsVisible && !events.Near.IsVisible && events.Events.Items.Count == 1, "Reference mode is separate from review");
            events.Search.Text = "terminal";
            Click(events,"Match to playhead");
            await WaitUntil(() => dialog.Confirm.IsEnabled);
        }
        await Match(manual);
        Check(manual.Confirm.IsEnabled && manual.Shift.Text == "2500","Align to an imported MP4 playhead");
        Click(manual,"Reset");
        Check(!manual.Confirm.IsEnabled && !manual.Shift.IsEnabled,"Reset removes the manual anchor");
        manual.Close();
        var align = new TracksWindow([trace], example, 1700);
        _ = diagnostics.Dispatcher.InvokeAsync(() => align.ShowDialog());
        await WaitUntil(() => align.Confirm.IsEnabled);
        await Match(align);
        await Task.Delay(150);
        Render(align,"align");
        Check(align.Shift.Text == "260", "Manual trace offset by reference event");
        align.Error.Text = "-1";
        Check(!align.Confirm.IsEnabled, "Negative uncertainty rejected");
        Click(align, "Reset");
        Click(align, "Attach traces");
        diagnostics.Attach(align.Result!);
        _ = diagnostics.Dispatcher.InvokeAsync(() => diagnostics.Shortcut(Key.J,ModifierKeys.Control));
        await WaitUntil(() => Open<EventPicker>()?.Confirm.IsEnabled == true);
        Click(Open<EventPicker>()!,"Go to event");
        await WaitUntil(() => diagnostics.Seek.Value == 1440);
        Check(diagnostics.Signals.IsVisible && example.Markers.Count == 0, "Jump to terminal warning without adding it");
        _ = diagnostics.Dispatcher.InvokeAsync(() => Click(diagnostics,"Events · 1"));
        await WaitUntil(() => Open<EventPicker>()?.Confirm.IsEnabled == true);
        Click(Open<EventPicker>()!,"New marker");
        await WaitUntil(() => example.Markers.Count == 1);
        Check(example.Markers[0].AtMs == 1440 && example.Markers[0].Note.Length == 0,
            "Explicit marker at event time copies no diagnostic text");
        Click(diagnostics, "Remove traces");
        Check(!diagnostics.Signals.IsVisible, "Remove traces");
        Check(!diagnostics.Shortcut(Key.J,ModifierKeys.Control), "Removed events cannot be reopened");
        example.Markers[0].Note = "Local";
        var analysis = new AnalysisWindow(folder, example, 1440, new ExportOptions());
        analysis.Show();
        analysis.Page.SelectedIndex = 2;
        Click(analysis, "Protect range");
        Check(analysis.RulesChanged && !analysis.Find.IsEnabled && !analysis.Compare.IsEnabled &&
            Disk.Load(folder).IsPrivate(1440), "Range saved from analysis window");
        analysis.Close();
        diagnostics.Close();
        var locked = new Editor(folder, example);
        locked.Show();
        Check(!locked.Delivery.IsEnabled && locked.Delivery.SelectedIndex == 1 &&
            !locked.Web.IsEnabled && !locked.Sub.IsEnabled && !locked.Include.IsEnabled &&
            !locked.Export.IsEnabled, "Editor protected after reopening");
        Check(!locked.AgentButton.IsEnabled, "Handoff disabled if all markers are private");
        example.Add(4400,Category.Note,"Outside");
        var guarded = new AgentWindow(folder,example,new()) { Owner=locked };
        guarded.Show();
        await WaitUntil(() => guarded.Create.IsEnabled);
        Check(guarded.Body.Text.Contains("Outside") && !guarded.Body.Text.Contains("Local") && !guarded.Media.IsEnabled && !guarded.Speech.IsEnabled && !guarded.Signals.IsEnabled &&
            !guarded.Mouse.IsEnabled && !guarded.Delta.IsVisible, "Protection applies to all handoff choices");
        guarded.Close();
        locked.Close();
        Disk.Save(folder, loaded);
        main.Close();
        var captions = Captions.Read(File.ReadAllText("samples/test-pattern.srt"));
        loaded.Add(2400, Category.Note, "PRIVATE", new(Ink.Box, new(.3, .4), new(.8, .9))).Include = false;
        loaded.Add(loaded.DurationMs - 1, Category.Bug, "End");
        var writer = new MediaWriter(video);
        var sample = loaded.Markers[0];
        sample.Shapes.Add(new(Ink.Box,new(.75,.75),new(.25,.25)));
        var cropPack = AgentPack.Prepare(loaded,new(1,1),new(Media:AgentMedia.Box));
        var targetImage = cropPack.PictureFor("R001.md")!.Value;
        var cropPreview = await writer.Picture(targetImage.Clip,768,targetImage.Crop,default);
        var cropExport = await cropPack.WriteAsync(folder,writer);
        using (var png = File.OpenRead(Path.Combine(cropExport.Folder,"R001.png")))
        {
            var frame = System.Windows.Media.Imaging.BitmapFrame.Create(png);
            Check(frame.PixelWidth == loaded.VideoWidth/2 && frame.PixelHeight == loaded.VideoHeight/2 &&
                Pixels(frame).SequenceEqual(Pixels(cropPreview)) && cropExport.Size.Pixels == frame.PixelWidth*frame.PixelHeight,
                "Center crop, preview pixel match and verified pixel count");
        }
        var pairPack = AgentPack.Prepare(loaded,new(1,1),new(Media:AgentMedia.Pair,Only:["R001"]));
        var pairExport = await pairPack.WriteAsync(folder,writer);
        foreach (bool after in new[]{ false,true })
        {
            var pairTarget = pairPack.PictureFor("R001.md",after)!.Value;
            var expected = await writer.Picture(pairTarget.Clip,768,pairTarget.Crop,default);
            using var png = File.OpenRead(Path.Combine(pairExport.Folder,after ? "R001-after.png" : "R001-before.png"));
            Check(Pixels(expected).SequenceEqual(Pixels(System.Windows.Media.Imaging.BitmapFrame.Create(png))),
                $"Two-frame follow-up matches the preview · after={after}");
        }
        var received = new Recipient(pairExport) { ShowActivated=false };
        received.Show();
        received.Files.SelectedItem = received.Files.Items.Cast<System.IO.Compression.ZipArchiveEntry>().First(e=>e.Name.EndsWith("-after.png"));
        Check(received.Picture.Source is System.Windows.Media.Imaging.BitmapSource still && still.PixelWidth == loaded.VideoWidth/2,
            $"Recipient opens exact cropped attachment from the ZIP · {received.Status.Text} expected={loaded.VideoWidth/2} actual={received.Picture.Source?.Width}");
        received.Close();
        sample.Shapes.RemoveAt(1);
        var agentImages = AgentPack.Prepare(loaded,new(1,1),new(Media:AgentMedia.Images,MaxSide:512));
        var snapshots = await agentImages.WriteAsync(folder,writer);
        using (var stream = File.OpenRead(Path.Combine(snapshots.Folder,"R001.png")))
        {
            var frame = System.Windows.Media.Imaging.BitmapFrame.Create(stream);
            Check(frame.PixelWidth == 512 && frame.PixelHeight == 288 && snapshots.Size.Images == 2,
                "Agent PNG scaled to 512 with aspect ratio preserved");
        }
        var agentClips = await AgentPack.Prepare(loaded,new(1,1),new(Only:["R001"],Media:AgentMedia.Clips)).WriteAsync(folder,writer);
        var audio = await MediaWriter.Inspect(Path.Combine(agentClips.Folder,"R001.mp4"), new Session {Source="import"});
        Check(!audio && agentClips.Size.VideoMs == 2000 &&
            !Directory.EnumerateFiles(agentClips.Folder, "R002*").Any(), "Single ID clip without implicit audio");
        var stills = await Exporter.RunAsync(folder, loaded, writer, new(Package: Package.Images));
        using (var zip = ZipFile.OpenRead(Path.Combine(stills, "review.zip")))
            Check(zip.Entries.Count == 3 && zip.GetEntry("R001.png")?.Length > 0 && zip.GetEntry("R002.png")?.Length > 0 &&
                zip.GetEntry("REVIEW.md") != null && !File.ReadAllText(Path.Combine(stills, "REVIEW.md")).Contains("PRIVATE"), "Visual ZIP excludes MP4 and unselected markers");
        foreach (bool sound in new[] { true, false })
        {
            var output = await Exporter.RunAsync(folder, loaded, writer, new(1, 1, false, sound, Captions: captions, Context: "Test"));
            using var archive = ZipFile.OpenRead(Path.Combine(output, "review.zip"));
            var index = JsonSerializer.Deserialize<IndexFile>(File.ReadAllText(Path.Combine(output, "index.json")), Disk.Compact)!;
            Check(index.Items is [{ Shapes.Count: 1, Captions.Length: 2 }, { Shapes.Count: 0 }] &&
                archive.Entries.Count == 6 && !File.ReadAllText(Path.Combine(output, "REVIEW.md")).Contains("PRIVATE"),
                $"Native ZIP with SRT, exclusions, final ms, audio={sound}");
        }
    }
}
