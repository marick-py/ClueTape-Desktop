using System.Diagnostics;
namespace ClueTape.Desktop;

public partial class App : Application
{
    public App()
    {
        var english = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = english;
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = english;
        // A popup can open without keyboard focus. Refresh command availability
        // after its placement target has been bound, even without a key or click.
        EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent,
            new RoutedEventHandler((_,_) => System.Windows.Input.CommandManager.InvalidateRequerySuggested()));
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((sender, _) => Native.StyleCaption((Window)sender)));
    }

    // Keep our actionable validation messages. Windows and library errors may be
    // localized and include filenames or content from an untrusted recording.
    internal static string Describe(Exception error, bool withCode = true)
    {
        if (error.Source is "ClueTape" or "ClueTape.Core" &&
            error is InvalidDataException or InvalidOperationException or IOException)
            return error.Message;
        var cause = error.GetBaseException();
        var text = cause switch
        {
            OperationCanceledException => "Canceled.",
            _ when cause.HResult == unchecked((int)0x80070005) || cause is UnauthorizedAccessException =>
                "Access denied. Check the source and destination permissions.",
            _ when cause.HResult == unchecked((int)0x80070070) => "The drive is full. Free up some space and try again.",
            _ when cause.HResult == unchecked((int)0x80070020) => "File in use. Close the other app and try again.",
            PathTooLongException => "The path is too long. Choose a shorter location.",
            FileNotFoundException or DirectoryNotFoundException => "File or folder missing. Check the location and try again.",
            BadImageFormatException or DllNotFoundException or FileLoadException =>
                "Missing or incompatible component. Extract the entire ZIP and run Verify.cmd.",
            System.Text.Json.JsonException => "Invalid JSON. Check the file format and version.",
            IOException => "File unavailable. Check the folder, free space and permissions.",
            System.Runtime.InteropServices.COMException => "Windows could not complete this operation. Check the source and run Verify.cmd.",
            _ => "Could not complete the operation. Check the selected file and settings."
        };
        return withCode ? $"{text} (0x{cause.HResult:X8})" : text;
    }

    internal static string? Ffmpeg
    {
        get
        {
            var path = Environment.GetEnvironmentVariable("CLUETAPE_FFMPEG")
                ?? Environment.GetEnvironmentVariable("ORMALOOP_FFMPEG")
                ?? Environment.GetEnvironmentVariable("REVIEWKIT_FFMPEG");
            return !string.IsNullOrEmpty(path) && Path.IsPathFullyQualified(path) && File.Exists(path) ? path : null;
        }
    }

    internal Func<List<Target>>? ListSources { get; init; }
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            if (e.Args is ["--check", var sample, var output])
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                Shutdown(await SystemCheck.Run(Path.GetFullPath(sample), Path.GetFullPath(output)));
                return;
            }
            if (e.Args.Contains("--check"))
            {
                Shutdown(2);
                return;
            }
            MainWindow = new MainWindow(null, ListSources);
            MainWindow.Show();
        }
        catch (Exception ex)
        {
            if (ShutdownMode == ShutdownMode.OnExplicitShutdown)
                Console.Error.WriteLine(ex);
            else if (!e.Args.Contains("--check"))
                MessageBox.Show(Describe(ex), "ClueTape · Could not start");
            Shutdown(1);
        }
    }
    internal static void OpenFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = false, ArgumentList = { path } });
        }
        catch (Exception e) { Notice.ShowFor(Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive), "Could not open the folder", e.Message); }
    }
}
