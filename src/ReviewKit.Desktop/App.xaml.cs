using System.Diagnostics;
namespace ReviewKit.Desktop;

public partial class App : Application
{
    internal Func<List<Target>> ListSources { get; init; } = Native.Sources;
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
                MessageBox.Show(ex.GetBaseException().Message, "ReviewKit · Avvio non riuscito");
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
        catch (Exception e) { MessageBox.Show(e.Message, "ReviewKit"); }
    }
}
