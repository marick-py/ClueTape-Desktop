using System.Diagnostics;
namespace ReviewKit.Desktop;

public partial class App : Application
{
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
            MainWindow = new MainWindow();
            MainWindow.Show();
        }
        catch (Exception ex)
        {
            if (!e.Args.Contains("--check"))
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
