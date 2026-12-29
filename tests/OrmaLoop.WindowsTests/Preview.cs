using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using OrmaLoop.Core;
using OrmaLoop.Desktop;

internal static partial class Program
{
    static void Render(Window window, string name)
    {
        window.UpdateLayout();
        var view = (FrameworkElement)window.Content;
        var image = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        image.Render(view);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var output = File.Create($"artifacts/{name}.png");
        encoder.Save(output);
    }

    static Window Demo(string title, string accent, string body, string heading, string content)
    {
        Brush Hue(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;
        var panel = new StackPanel { Margin = new Thickness(42,32,42,0) };
        panel.Children.Add(new TextBlock { Text = title.ToUpperInvariant(), FontWeight = FontWeights.Bold, Foreground = Hue(accent), FontSize = 16 });
        panel.Children.Add(new TextBlock { Text = heading, FontWeight = FontWeights.SemiBold, FontSize = 38, Foreground = Brushes.White, Margin = new Thickness(0,20,0,20) });
        foreach (var line in content.Split('|'))
        {
            panel.Children.Add(new Border { Background = Hue("#20FFFFFF"), CornerRadius = new CornerRadius(8), Padding = new Thickness(14,9,10,9),
                Margin = new Thickness(0,0,0,10), Child = new TextBlock { Text = line, Foreground = Brushes.White, FontSize = 18 } });
        }
        var demo = new Window
        {
            Title = title, Width = 640, Height = 360, ShowActivated = false, WindowStyle = WindowStyle.None,
            Background = new LinearGradientBrush(((SolidColorBrush)Hue(body)).Color, Color.FromRgb(22,28,44), 40),
            Content = panel, ShowInTaskbar = false
        };
        demo.Show();
        return demo;
    }

    static async Task CapturePicker(MainWindow main, string root)
    {
        // Only the test picker with its seeded synthetic sources, no desktop and no audio.
        var target = new Target("Selettore di prova", new WindowInteropHelper(main).Handle, null, default, (uint)Environment.ProcessId);
        if (main.SourceList.Items.Cast<Target>().Any(t => t.IsDisplay || t.Pid != Environment.ProcessId))
            throw new InvalidOperationException("Sorgente di test inattesa");
        var data = new Session { TargetFps = 30, HideCursor = true };
        var job = new CaptureJob(root, target, data);
        await using (job)
        {
            job.Start(null);
            try
            {
                for (int i = 0; i < 28; i++)
                {
                    main.Status.Text = i % 2 == 0 ? "I file restano sul PC. Li trovi in Archivio." : "I file restano sul PC. Li trovi in Archivio. ";
                    main.Status.Opacity = i % 2 == 0 ? 1 : .96;
                    await Task.Delay(65);
                }
            }
            finally { job.Stop(); }
            if (await job.Finished is { } error) throw new InvalidOperationException(error);
        }
        var file = Path.Combine(job.Folder, Disk.Video);
        await MediaWriter.Inspect(file, data);
        data.Add(data.DurationMs - 200, Category.Note);
        var clip = Timeline.Plan(data, 1, 1).Single();
        var small = Path.Combine(job.Folder,"small.png");
        await new MediaWriter(file).WriteFrameAsync(clip, small, CancellationToken.None);
        using (var stream = File.OpenRead(small))
        {
            var frame = BitmapFrame.Create(stream);
            Check(Math.Max(frame.PixelWidth,frame.PixelHeight) <= 1024, "Riduzione reale del PNG");
        }
        await new MediaWriter(file).WriteAsync(clip, Path.Combine(job.Folder,"picker.mp4"), Path.GetFullPath("artifacts/picker.png"), false, CancellationToken.None);
    }

    static async Task Preview(string root)
    {
        var main = (MainWindow)Application.Current.MainWindow;
        await Task.Delay(350);
        var source = Demo("Catalogo", "#FFDC8E", "#96322E", "Le collezioni", "01     Luce naturale|02     Materiali e superfici|03     Design e oggetti");
        var second = Demo("Editor di codice", "#90C9FF", "#16416E", "Progetto  /  app.js", "import { startReview } from './reviewkit.mjs'|const review = startReview()|review.mark('Start')");
        var third = Demo("Documentazione", "#CEFFA9", "#10665B", "Guida rapida", "1    Seleziona una finestra|2    Segnala un problema|3    Condividi il risultato");
        Target Example(Window window) => new(window.Title, new WindowInteropHelper(window).Handle, null, default, (uint)Environment.ProcessId);
        var example = Example(source);
        var screen = new Target("Schermo 1  ·  Principale", 0, "test", new(0,0,1920,1080), 0);
        main.SetSources([example, Example(second), Example(third), screen]);
        main.Activate();
        main.Mics.ItemsSource = new[] { new Microphone("Predefinito di Windows", null) };
        main.Mics.SelectedIndex = 0;
        main.Status.Text = "I file restano sul PC. Li trovi in Archivio.";
        await Task.Delay(250);
        Render(main, "home");
        Check(main.SourceList.Items.Count == 3 && !main.Start.IsEnabled, "Finestre separate dagli schermi");
        Check(main.LiveTiles == 3, $"Tre miniature visibili prima della selezione ({main.LiveTiles})");
        main.SourceList.SelectedIndex = 0;
        await Task.Delay(350);
        await CapturePicker(main, root);
        var many = Enumerable.Range(1, 16).Select(n => Example(n % 2 == 0 ? second : third) with { Label = "Pagina " + n }).ToList();
        main.SetSources([example, .. many, screen]);
        main.SourceList.ScrollIntoView(many.Last());
        await Task.Delay(350);
        Check(main.LiveTiles is > 0 and <= 3 && main.VisibleWindows.Contains(many.Last()) &&
            !main.VisibleWindows.Contains(example), "Scorrimento lungo e miniature delle sole righe visibili");
        main.Miniatures.IsChecked = false;
        main.Miniatures.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Check(main.LiveTiles == 0 && !main.LivePreview, "Disattivazione miniature");
        main.Miniatures.IsChecked = true;
        main.Miniatures.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        main.Search.Text = "catalogo";
        await Task.Delay(200);
        Check(main.LiveTiles == 1, "Ricerca scollega le altre miniature");
        Check(main.SourceList.Items.Count == 1, "Ricerca per titolo");
        main.SourceList.SelectedIndex = 0;
        await Task.Delay(200);
        Check(main.LivePreview && main.Start.IsEnabled && SourcePreview.Snapshot(example) == null, "Anteprima DWM e nessun ripiego sullo schermo");
        Click(main, "Nascondi");
        Check(!main.LivePreview, "Anteprima rimossa");
        Click(main, "Mostra anteprima");
        Check(main.LivePreview, "Ripresa anteprima");
        main.DisplaysTab.IsChecked = true;
        await Task.Delay(150);
        Check(!main.LivePreview && main.LiveTiles == 0 && !main.Start.IsEnabled && main.SourceList.Items.Count == 1 && main.Search.Text == "", "Cambio gruppo senza selezione implicita");
        main.SourceList.SelectedIndex = 0;
        Check(!main.Start.IsEnabled && main.MonitorShot.Source == null, "Schermo disconnesso e nessuna immagine automatica");
        int samples = 0;
        main.ReadMonitor = (_, width) =>
        {
            samples++;
            var bitmap = new RenderTargetBitmap(width, width * 9 / 16, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render((FrameworkElement)source.Content);
            return bitmap;
        };
        main.SetSources([example, Native.Displays().First()]);
        main.Activate();
        await Task.Delay(250);
        Check(main.ScreenTiles == 1 && samples >= 1, "Miniatura dello schermo da immagine sintetica");
        main.SourceList.SelectedIndex = 0;
        var snapshot = main.MonitorShot.Source;
        await Task.Delay(1300);
        Check(snapshot != null && main.MonitorShot.Source != null && snapshot != main.MonitorShot.Source, "Aggiornamento schermo sintetico");
        main.Mic.IsChecked = true;
        main.Preset.SelectedIndex = 0;
        Check(main.Fps.SelectedIndex == 2 && main.Rate.SelectedIndex == 0 && main.Mics.IsEnabled, "Profilo leggero");
        main.Preset.SelectedIndex = 2;
        Check(main.Fps.SelectedIndex == 0 && main.Rate.SelectedIndex == 2, "Profilo fluido");
        main.Preset.SelectedIndex = 3;
        main.Rate.SelectedIndex = 3;
        main.Width = 810; main.Height = 650;
        await Task.Delay(350);
        Render(main,"small");
        main.WindowsTab.IsChecked = true;
        main.SourceList.SelectedIndex = 0;
        main.Hide();
        Check(!main.LivePreview && main.LiveTiles == 0 && main.ScreenTiles == 0, "Anteprime scollegate con la finestra nascosta");
        source.Close(); second.Close(); third.Close();
        var guide = new Guide();
        guide.Show();
        await Task.Delay(200);
        Render(guide, "guide");
        guide.Close();
        var hud = new Hud(_ => { });
        hud.AudioSource.Text = "Microfono";
        hud.Clock.Text = "00:02:13";
        hud.AudioMeter.Value = .53;
        hud.Show();
        await Task.Delay(100);
        Render(hud,"hud");
        hud.Dismiss();
        var file = Path.Combine(root, Disk.Video);
        File.Copy("samples/test-pattern.mp4", file);
        var info = new Session { Source = "import" };
        await MediaWriter.Inspect(file, info);
        info.Add(1234, Category.Interface, "Sposta il pulsante a destra", new(Ink.Arrow, new(.27, .32), new(.73, .55)));
        info.Add(2190, Category.Bug, "Il contatore si ferma dopo il clic");
        info.Add(4210, Category.Note, "Confermare il nuovo testo");
        var editor = new Editor(root, info);
        editor.Show();
        await Task.Delay(950);
        Render(editor,"editor");
        var brief = new BriefWindow(info, new ExportOptions(Package: Package.Text, Web: [
            new(2210, "fetch", null, 342, 500), new(2230, "consoleError", null, 0, null), new(2350, "terminalWarning", null, 0, null)
        ])) { Owner = editor };
        brief.Show();
        await Task.Delay(300);
        Check(brief.Body.Text.Contains("HTTP 500") && brief.Body.Text.Length <= 2000, "Anteprima AI breve con errori");
        Render(brief, "brief");
        brief.Scope.SelectedIndex = 2;
        Check(brief.Body.Text.Contains("R002") && !brief.Body.Text.Contains("R001") && !brief.Body.Text.Contains("R003"), "Copia limitata a una segnalazione");
        brief.Purpose.SelectedIndex = 1;
        Check(brief.Body.Text.Contains("- [ ] R002"), "Checklist sul singolo ID");
        brief.Close();
        var analysis = new AnalysisWindow(root, info, 2500, new ExportOptions(Package: Package.Images,
            Web: [new(2200,"click","Save",0,null), new(2450,"http","Save",220,500)])) { Owner = editor };
        analysis.Show();
        Click(analysis, "Cerca nei dati locali");
        await WaitUntil(() => analysis.Choices.Items.Count == 3);
        analysis.Choices.SelectedIndex = 1;
        await Task.Delay(150);
        Render(analysis, "earlier");
        analysis.Page.SelectedIndex = 1;
        analysis.Limits.SelectedIndex = 1;
        await Task.Delay(200);
        Check(analysis.Message.Text.Contains("Limite superato"), "Tre immagini oltre il limite di due");
        Render(analysis, "analysis");
        analysis.Page.SelectedIndex = 2;
        await Task.Delay(100);
        Render(analysis, "privacy");
        analysis.Close();
        editor.Close();
        var empty = new Editor(root, new Session { Source = "import", DurationMs = 5000, VideoWidth = 640, VideoHeight = 360 }) { Width = 960, Height = 660 };
        empty.Show();
        await Task.Delay(500);
        Render(empty,"empty");
        empty.Close();
    }
}
