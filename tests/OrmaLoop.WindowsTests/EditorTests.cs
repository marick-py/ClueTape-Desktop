using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using OrmaLoop.Core;
using OrmaLoop.Desktop;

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
            "Mouse sintetico, trascinamento, rotelle, tasti laterali e coda");
    }

    static async Task EditorTest(string root)
    {
        var main = (MainWindow)Application.Current.MainWindow;
        await Task.Delay(350);
        Check(!main.Start.IsEnabled && main.Fps.SelectedIndex == 1 && main.Mic.IsChecked == false && main.Loopback.IsChecked == false,
            "Avvio senza sorgente e audio disattivato");
        Check(!new Target("Test", 0, "missing", new(0, 0, 100, 100), 0).Alive, "Monitor assente respinto");
        main.Mics.SelectedIndex = -1;
        Click(main, "Aggiorna");
        Click(main, "Aggiorna");
        Check(main.Mics.SelectedIndex == -1, "Nessun ripiego automatico sul microfono predefinito");
        var mic = CaptureJob.Devices().FirstOrDefault();
        var silent = CaptureJob.AudioSettings(new(), null);
        Check(silent.AudioSources.Count == 0 && silent.IsAudioPacketPreviewEnabled == false, "Audio disattivato");
        if (mic != null)
        {
            var selected = CaptureJob.AudioSettings(new() { Microphone = true }, mic);
            Check(selected.AudioSources.Count == 1 && selected.IsAudioPacketPreviewEnabled == true, "Configurazione indicatore microfono senza aprire il flusso");
        }
        try
        {
            CaptureJob.AudioSettings(new() { Microphone = true }, new("Test", "invalid-device"));
            throw new InvalidDataException("Accettato dispositivo inesistente.");
        }
        catch (InvalidOperationException) { Console.WriteLine("OK · microfono assente respinto"); }

        var folder = Disk.Create(root);
        var video = Path.Combine(folder, Disk.Video);
        File.Copy("samples/test-pattern.mp4", video);
        var session = new Session { Source = "import" };
        await MediaWriter.Inspect(video, session);
        Check(await MediaWriter.DarkFrames(video, CancellationToken.None) == 0, "Campioni leggibili sul pattern di test");
        var legacy = Path.GetFullPath("artifacts/legacy-rc3");
        if (Directory.Exists(legacy))
        {
            var before = Disk.Load(legacy);
            await MediaWriter.Inspect(Path.Combine(legacy, Disk.Video), before);
            Check(before.Markers.Count == 2 && before.Schema == 1 && before.EventOffsetMs == 988 &&
                before.DurationMs == 31000 && before.Markers.All(m => m.Note == "Cambio colore"), "Apertura campione Windows RC3");
            var old = new Editor(legacy, before);
            old.Show();
            await WaitUntil(() => old.Player.NaturalDuration.HasTimeSpan);
            Check(old.List.Items.Count == 2 && old.Seek.Value == 2491, "Riproduzione e segni della RC3");
            old.Close();
        }
        var editor = new Editor(folder, session) { ShowActivated = false };
        editor.Show();
        var host = new WindowInteropHelper(main).Handle;
        var other = new WindowInteropHelper(editor).Handle;
        var target = new Target("Test", host, null, default, (uint)Environment.ProcessId);
        Check(Native.OwnsPoint(target, host, host) && !Native.OwnsPoint(target, other, host) &&
            !Native.OwnsPoint(target, host, other), "Rifiuto focus esterno e finestra sovrapposta");
        await MouseTest(root, target);
        await WaitUntil(() => editor.Player.NaturalDuration.HasTimeSpan);
        Check(editor.Empty.IsVisible && !editor.Export.IsEnabled, "Guida iniziale senza segni");
        Click(editor, "Riproduci");
        await WaitUntil(() => editor.Player.Position.TotalMilliseconds > 100);
        Console.WriteLine("OK · Riproduzione MP4");
        editor.Seek.Value = 2000;
        await Task.Delay(300);
        Check(Math.Abs(editor.Player.Position.TotalMilliseconds - 2000) < 70, "Seek 2 s");
        Click(editor, "＋  Segnala");
        editor.NoteBox.Text = "È una prova\r\nseconda riga";
        editor.Kind.SelectedIndex = (int)Category.Interface;
        editor.Layer.CompleteStroke(new(.2, .25), new(.7, .5));
        editor.Tool.SelectedIndex = 1;
        editor.Layer.CompleteStroke(new(.1, .2), new(.4, .4));
        Check(session.Markers.Single().Shapes is [{ Tool: Ink.Arrow }, { Tool: Ink.Box }], "Strumenti vettoriali");
        Click(editor, "Annulla tratto");
        Click(editor, "+50 ms");
        Click(editor, "Sposta segno qui");
        editor.Close();
        var loaded = Disk.Load(folder);
        var again = new Editor(folder, loaded) { ShowActivated = false, Width = 960, Height = 660 };
        again.Show();
        await Task.Delay(800);
        Check(again.Seek.Value == 2050 && again.NoteBox.Text == "È una prova\r\nseconda riga" &&
            again.Kind.SelectedIndex == (int)Category.Interface && again.Layer.Shapes is [{ Tool: Ink.Arrow }],
            "Riapertura con nota, categoria, posizione e freccia");
        again.Seek.Value = 500;
        ((Button)again.Flags.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(again.Seek.Value == 2050 && again.Edit.IsVisible, "Salto diretto dal segno sulla barra del tempo");
        Check(again.Stage.ActualHeight > 70 && again.List.ActualHeight > 30 && again.Export.IsEnabled, "Editor compatto");
        again.Width = 910;
        again.Height = 470;
        await Task.Delay(250);
        Check(again.Viewport.ScrollableHeight > 0 && again.Viewport.ScrollableWidth > 0 &&
            again.Stage.ActualHeight > 70 && again.List.ActualHeight > 30, "Area logica ridotta con scorrimento");
        again.Full.IsChecked = true;
        again.Delivery.SelectedIndex = 1;
        Check(!again.ClipOptions.IsVisible && again.Full.IsChecked == false && again.BriefButton.IsEnabled,
            "Sintesi senza video completo");
        again.Delivery.SelectedIndex = 2;
        Check(again.DeliveryHint.Text.Contains("1024"), "Profilo visivo");
        again.Delivery.SelectedIndex = 0;
        Check(again.ClipOptions.IsVisible && again.Full.IsChecked == false, "Ripristino clip senza riattivare il video completo");
        again.Close();
        var example = new Session { DurationMs = 5000, VideoWidth = 640, VideoHeight = 360 };
        var diagnostics = new Editor(folder, example);
        diagnostics.Show();
        var trace = Path.Combine(root, "terminal.jsonl");
        File.WriteAllLines(trace, ["""{"format":"reviewkit-terminal/1"}""",
            JsonSerializer.Serialize(new { utcMs = example.StartUtc.ToUnixTimeMilliseconds() + 1440, kind = "terminalWarning" })]);
        diagnostics.Attach([trace]);
        diagnostics.Signals.SelectedIndex = 0;
        Check(diagnostics.Seek.Value == 1440 && diagnostics.Signals.IsVisible, "Salto al tempo dell’avviso del terminale");
        Click(diagnostics, "Rimuovi tracce");
        Check(!diagnostics.Signals.IsVisible, "Rimozione tracce");
        example.Add(1440, Category.Note, "Locale");
        var analysis = new AnalysisWindow(folder, example, 1440, new ExportOptions());
        analysis.Show();
        analysis.Page.SelectedIndex = 2;
        Click(analysis, "Proteggi intervallo");
        Check(analysis.RulesChanged && !analysis.Find.IsEnabled && !analysis.Compare.IsEnabled &&
            Disk.Load(folder).IsPrivate(1440), "Intervallo salvato dalla finestra di analisi");
        analysis.Close();
        diagnostics.Close();
        var locked = new Editor(folder, example);
        locked.Show();
        Check(!locked.Delivery.IsEnabled && locked.Delivery.SelectedIndex == 1 &&
            !locked.Web.IsEnabled && !locked.Sub.IsEnabled && !locked.Include.IsEnabled &&
            !locked.Export.IsEnabled, "Editor protetto dopo la riapertura");
        locked.Close();
        Disk.Save(folder, loaded);
        main.Close();
        var captions = Captions.Read(File.ReadAllText("samples/test-pattern.srt"));
        loaded.Add(2400, Category.Note, "PRIVATO", new(Ink.Box, new(.3, .4), new(.8, .9))).Include = false;
        loaded.Add(loaded.DurationMs - 1, Category.Bug, "Fine");
        var writer = new MediaWriter(video);
        var stills = await Exporter.RunAsync(folder, loaded, writer, new(Package: Package.Images));
        using (var zip = ZipFile.OpenRead(Path.Combine(stills, "review.zip")))
            Check(zip.Entries.Count == 3 && zip.GetEntry("R001.png")?.Length > 0 && zip.GetEntry("R002.png")?.Length > 0 &&
                zip.GetEntry("REVIEW.md") != null && !File.ReadAllText(Path.Combine(stills, "REVIEW.md")).Contains("PRIVATO"), "ZIP visivo senza MP4 o segni esclusi");
        foreach (bool sound in new[] { true, false })
        {
            var output = await Exporter.RunAsync(folder, loaded, writer, new(1, 1, false, sound, Captions: captions, Context: "Prova"));
            using var archive = ZipFile.OpenRead(Path.Combine(output, "review.zip"));
            var index = JsonSerializer.Deserialize<IndexFile>(File.ReadAllText(Path.Combine(output, "index.json")), Disk.Compact)!;
            Check(index.Items is [{ Shapes.Count: 1, Captions.Length: 2 }, { Shapes.Count: 0 }] &&
                archive.Entries.Count == 6 && !File.ReadAllText(Path.Combine(output, "REVIEW.md")).Contains("PRIVATO"),
                $"ZIP nativo con SRT, esclusioni, ultimo ms, audio={sound}");
        }
    }
}
