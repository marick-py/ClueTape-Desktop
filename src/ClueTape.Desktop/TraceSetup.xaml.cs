using Microsoft.Win32;

namespace ClueTape.Desktop;

public partial class TraceSetup : Window
{
    private readonly string module, terminal;
    private string? logPath;
    private const string Download = "window.clueTape.download()";

    internal TraceSetup(string? root = null)
    {
        root ??= Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, ".."));
        module = Path.Combine(root, "integrations", "web", "cluetape.mjs");
        terminal = Path.Combine(root, "tools", "Trace-Terminal.ps1");
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Update();
    }

    private void Changed(object sender, RoutedEventArgs e)
    {
        if (Finish != null) Update();
    }

    private static string Quote(string path) => "'" + path.Replace("'","''") + "'";

    private void Update()
    {
        bool web = Mode.SelectedIndex == 0;
        bool log = Mode.SelectedIndex == 2;
        int limit = Limit.SelectedIndex switch { 0 => 500, 1 => 2000, _ => 20000 };
        Js.Visibility = CopyFile.Visibility = Stop.Visibility = web ? Visibility.Visible : Visibility.Collapsed;
        Choose.Visibility = log ? Visibility.Visible : Visibility.Collapsed;
        bool har = Mode.SelectedIndex == 3;
        CaptureOptions.Visibility = har ? Visibility.Collapsed : Visibility.Visible;
        if (har)
        {
            Scope.Text = "ClueTape reads the file locally. Only request start times, durations and HTTP status codes become events. Console messages are not imported.";
            Steps.Text = "Keep Chrome or Edge DevTools in a separate window, outside the recording. Keep the file private, even after sanitizing it.";
            Snippet.Text = "1. Open DevTools → Network. Clear the request list.\n2. Record the browser window and reproduce the problem.\n3. Stop recording. In Network, choose Export HAR (sanitized).\n4. In ClueTape, select Attach traces and choose the .har file.";
            Copy.Content = "Copy steps";
            Copy.IsEnabled = true;
            Finish.Text = "Up to 8 MiB and 20,000 requests. For a larger file, repeat just the relevant step. Use a single network trace to avoid duplicates.";
            Status.Text = "The original can contain sensitive URLs and content. Never attach it to the handoff.";
            return;
        }
        FocusLevel.Content = web ? "Warnings and actions" : "Errors and warnings";
        CopyFile.IsEnabled = File.Exists(module);
        Copy.IsEnabled = web ? CopyFile.IsEnabled : File.Exists(terminal) && (!log || logPath != null);
        Status.Text = File.Exists(web ? module : terminal) ? "Record the video, then choose Attach traces in the editor." :
            "Tool missing. Use the complete Windows release folder.";
        if (web)
        {
            string detail = Level.SelectedIndex switch { 0 => "errors", 1 => "focus", _ => "all" };
            Scope.Text = Level.SelectedIndex == 1 ?
                "Errors, warnings, labeled actions, long frames and requests of at least 800 ms. No URLs, payloads or console text." :
                "Levels and timings only. No URLs, payloads or console text. Use generic data-review labels.";
            Steps.Text = "Copy cluetape.mjs next to the test page’s JavaScript module. Add this code only to the development build. For clicks, set data-review on selected elements.";
            Snippet.Text = "import { startReview } from './cluetape.mjs';\nwindow.clueTape?.stop?.();\n" +
                $"window.clueTape = startReview({{ detail: '{detail}', limit: {limit},\n" +
                $"  consoleLevels: {(ConsoleLevels.IsChecked == true ? "true" : "false")}, network: {(Network.IsChecked == true ? "true" : "false")} }});";
            Copy.Content = "Copy code";
            Finish.Text = "Before reloading or closing the page, run " + Download + " in the development console. Attach the saved JSON.";
        }
        else
        {
            var level = Level.SelectedIndex switch { 0 => "Errors", 1 => "Warnings", _ => "All" };
            Scope.Text = "Each entry keeps the time and a severity inferred from keywords. The original output stays visible in the terminal.";
            Steps.Text = log ? "Choose the app log. This command follows new lines only. Run it in PowerShell and press Ctrl+C to stop." :
                "Append this suffix to the command you use to launch the program in PowerShell. Use an app that emits lines of text without interactive terminal controls.";
            string source = log ? $"Get-Content -LiteralPath {Quote(logPath ?? "app.log")} -Tail 0 -Wait" : "2>&1";
            Snippet.Text = $"{source} | & {Quote(terminal)} -Level {level} -Limit {limit}";
            Copy.Content = log ? "Copy command" : "Copy suffix";
            Finish.Text = "Attach the cluetape-terminal-….jsonl file created in your current folder. Select it together with any web trace.";
        }
    }

    private void ChooseClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Log files|*.log;*.txt;*.jsonl|All files|*.*" };
        if (dialog.ShowDialog(this) != true) return;
        logPath = dialog.FileName;
        Update();
    }
    private void FileClick(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetFileDropList(new() { module }); Status.Text = "Module copied. Paste it into the test page folder."; }
        catch (Exception ex) { Status.Text = App.Describe(ex); }
    }
    private void CopyClick(object sender, RoutedEventArgs e) => Put(Snippet.Text);
    private void StopClick(object sender, RoutedEventArgs e) => Put(Download);
    private void Put(string text)
    {
        try { Clipboard.SetText(text); Status.Text = Mode.SelectedIndex == 3 ? "Steps copied." : "Text copied. Review before running."; }
        catch (System.Runtime.InteropServices.COMException) { Status.Text = "Clipboard busy. Try again."; }
    }
}
