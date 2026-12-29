using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using OrmaLoop.Core;
using OrmaLoop.Desktop;

internal static partial class Program
{
    [DllImport("user32")]
    private static extern nint SendMessage(nint hwnd, int message, nint command, nint data);

    static T? Open<T>() where T : Window => Application.Current.Windows.OfType<T>().SingleOrDefault();

    static async Task WaitUntil(Func<bool> ready)
    {
        var limit = Environment.TickCount64 + 20000;
        while (!ready())
        {
            if (Environment.TickCount64 >= limit) throw new TimeoutException("Attesa della finestra di test.");
            await Task.Delay(100);
        }
    }

    static async Task CheckResize(string dir, Session info)
    {
        var box = info.Markers.Last().Shapes.Single();
        foreach (var marker in info.Markers) marker.Include = marker == info.Markers.Last();
        // Inspect the unpainted source so the stroke cannot hide the actual edges.
        info.Markers.Last().Shapes.Clear();
        var output = await Exporter.RunAsync(dir, info, new MediaWriter(Path.Combine(dir, Disk.Video)), new(1, 1));
        using var stream = File.OpenRead(Path.Combine(output, "R001.png"));
        var image = System.Windows.Media.Imaging.BitmapFrame.Create(stream);
        var pixels = new System.Windows.Media.Imaging.FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var column = new byte[4 * pixels.PixelHeight];
        pixels.CopyPixels(new Int32Rect(pixels.PixelWidth / 2, 0, 1, pixels.PixelHeight), column, 4, 0);
        var rows = Enumerable.Range(0, pixels.PixelHeight).Where(y =>
            Math.Max(column[4 * y], Math.Max(column[4 * y + 1], column[4 * y + 2])) > 50).ToArray();
        var top = box.From.Y * pixels.PixelHeight;
        var bottom = box.To.Y * pixels.PixelHeight;
        Console.WriteLine($"Bordi visibili {rows.First()}..{rows.Last()}, previsti {top:F1}..{bottom:F1}");
        Check(top > 0 && Math.Abs(rows.First() - top) <= 4 && Math.Abs(rows.Last() + 1 - bottom) <= 4, "Coordinate dopo ridimensionamento");
    }

    static async Task Workflow(string root)
    {
        Application.Current.MainWindow.Hide();
        var main = new MainWindow(root, () => []);
        main.Show();
        var hwnd = new WindowInteropHelper(main).Handle;
        // Deliver only WM_HOTKEY to our own test window, never inject system keystrokes.
        void Hotkey(Command command) => SendMessage(hwnd, 0x312, (int)command, 0);
        foreach (var mode in new[] { "avvio", "pannello", "scorciatoia", "disegno", "chiusura", "prova" })
        {
            var source = new Window
            {
                Title = "OrmaLoop · Prova locale", Width = 580, Height = 350,
                Background = Brushes.DarkBlue, Content = new TextBlock
                {
                    Text = "TEST · Solo questa finestra · Audio spento", Foreground = Brushes.White,
                    FontSize = 21, Margin = new Thickness(32)
                }
            };
            source.Show();
            var target = new Target("Test", new WindowInteropHelper(source).Handle, null, default, (uint)Environment.ProcessId);
            Check(!target.IsDisplay && target.Alive, "Finestra sintetica");
            main.SourceList.ItemsSource = new[] { target };
            main.SourceList.SelectedIndex = 0;
            main.Mic.IsChecked = main.Loopback.IsChecked = main.Pointer.IsChecked = main.Hardware.IsChecked = false;
            main.Fps.SelectedIndex = 1;
            if (mode == "prova") Click(main, "Prova 5 s");
            else main.Start.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (mode == "avvio")
            {
                Click(Open<Hud>()!, "Stop");
                await WaitUntil(() => main.IsVisible && main.IsEnabled && Open<Hud>() == null);
                Check(main.Status.Text.Contains("Nessun fotogramma") && Open<Editor>() == null &&
                    Disk.Load(Directory.GetDirectories(root, "RK-*").Single()).FramesObserved == 0, "Stop immediato senza aprire un file vuoto");
                source.Close();
                continue;
            }
            await WaitUntil(() => Open<Hud>()?.Clock.Text.StartsWith("00:") == true);
            var hud = Open<Hud>()!;
            Console.WriteLine($"Pannello escluso={hud.Excluded} · {hud.Warnings.Text}");
            Check(hud.AudioSource.Text == "Senza audio" && !hud.AudioMeter.IsVisible, "Stato audio sul pannello");
            if (mode == "prova")
            {
                await WaitUntil(() => Open<Editor>() != null);
                var trial = Open<Editor>()!;
                Check(trial.Seek.Maximum is >= 4500 and <= 7500 && trial.List.Items.Count == 0 &&
                    Open<Hud>() == null, "Arresto automatico e revisione della prova · " + trial.Seek.Maximum + " ms");
                trial.Close();
                source.Close();
                continue;
            }
            Click(hud, "Bug");
            Click(hud, "UI");
            Click(hud, "Lag");
            Click(hud, "Memo");
            Click(hud, "Freccia");
            await Task.Delay(180);
            var draw = Open<DrawWindow>()!;
            Check(Native.WindowBounds(new WindowInteropHelper(draw).Handle) == target.Area, "Bordi overlay e target");
            Children<StrokeView>(draw).Single().CompleteStroke(new(.01, .01), new(.99, .99));
            Click(hud, "Testo");
            var prompt = Open<TextPrompt>()!;
            Children<TextBox>(prompt).Single().Text = "Nota sintetica";
            Click(prompt, "Salva nota    Ctrl + Invio");
            if (mode == "chiusura")
            {
                source.WindowState = WindowState.Minimized;
                await Task.Delay(400);
                Check(!target.Area.Valid && target.Alive, "Finestra minimizzata senza cambio sorgente");
                source.WindowState = WindowState.Normal;
                source.Width = 750;
                source.Height = 300;
                await Task.Delay(500);
                Check(target.Area.Valid && Open<Hud>() == hud, "Ripristino e ridimensionamento");
                Click(hud, "Riquadro");
                await Task.Delay(180);
                Children<StrokeView>(Open<DrawWindow>()!).Single().CompleteStroke(new(.1, 0), new(.9, 1));
            }
            source.Background = Brushes.DarkGreen;
            await Task.Delay(1300);
            if (mode == "pannello") Click(hud, "Stop");
            else if (mode == "chiusura") source.Close();
            else if (mode == "disegno")
            {
                Click(hud, "Riquadro");
                Click(Open<DrawWindow>()!, "Stop");
            }
            else
            {
                Hotkey(Command.Stop);
                await Task.Delay(350);
                if (hud.IsVisible && hud.Controls.IsEnabled)
                {
                    Click(hud, "Stop");
                    throw new InvalidOperationException("Scorciatoia non disponibile.");
                }
            }
            await WaitUntil(() => Open<Editor>() != null);
            var editor = Open<Editor>()!;
            Check(editor.List.Items.Count == (mode == "chiusura" ? 7 : 6) && Open<Hud>() == null, "Stop via " + mode + " e revisione");
            editor.Close();
            if (source.IsVisible) source.Close();
            await Task.Delay(250);
        }
        var completed = Directory.GetDirectories(root, "RK-*").Where(d => Disk.Load(d).FramesObserved > 0).ToArray();
        Check(completed.Length == 5, "Quattro registrazioni e una prova completate");
        foreach (var dir in completed)
        {
            var info = Disk.Load(dir);
            if (info.Markers.Count == 0)
            {
                Check(!info.Microphone && !info.SystemAudio && info.EventsLost == 0, "Prova senza audio né perdite");
                continue;
            }
            Check(info.Markers[4].Shapes is [{ Tool: Ink.Arrow, To: { X: .99, Y: .99 } }] &&
                  info.Markers[5].Note == "Nota sintetica" && info.FramesObserved > 0 &&
                  !info.Microphone && !info.SystemAudio && info.EventsLost == 0, "Sessione salvata");
            if (info.Markers.Count == 7) await CheckResize(dir, info);
        }
        main.Close();
    }
}
