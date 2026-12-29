using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ReviewKit.Core;
using ReviewKit.Desktop;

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

    static async Task Preview(string root)
    {
        var main = (MainWindow)Application.Current.MainWindow;
        await Task.Delay(350);
        main.SourceList.ItemsSource = new Target[] { new("Demo · Finestra di prova", -1, null, default, 0), new("Monitor 1   ·   1920 × 1080   ·   Schermo intero", 0, "test", default, 0) };
        main.Mics.ItemsSource = new[] { new Microphone("Predefinito di Windows", null) };
        main.Mics.SelectedIndex = 0;
        main.Status.Text = "I file restano sul PC. Li trovi in Archivio.";
        Render(main, "home");
        main.SourceList.IsDropDownOpen = true;
        await Task.Delay(200);
        Check(main.SourceList.ItemContainerGenerator.ContainerFromIndex(0) is FrameworkElement { ActualWidth: > 100 }, "Elenco sorgenti");
        main.SourceList.SelectedIndex = 0;
        main.SourceList.IsDropDownOpen = false;
        main.Mic.IsChecked = true;
        await Task.Delay(250);
        Check(main.Start.IsEnabled && main.Mics.IsEnabled, "Sorgente selezionata e microfono attivabile");
        Render(main, "selected");
        main.Width = 810; main.Height = 650;
        main.SourceList.SelectedIndex = 1;
        await Task.Delay(250);
        Render(main,"small");
        main.Hide();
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
        editor.Close();
        var empty = new Editor(root, new Session { Source = "import", DurationMs = 5000, VideoWidth = 640, VideoHeight = 360 }) { Width = 960, Height = 660 };
        empty.Show();
        await Task.Delay(500);
        Render(empty,"empty");
        empty.Close();
    }
}
