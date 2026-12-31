using System.IO;
using System.Windows;
using ClueTape.Core;
using ClueTape.Desktop;

internal static partial class Program
{
    // Load the app's styles without the source picker, playback or any visible windows.
    private static void Layout(Window window, string name, int width, int height)
    {
        var view = (FrameworkElement)window.Content;
        view.Measure(new Size(width, height));
        view.Arrange(new Rect(0,0,width,height));
        Render(window, "offline-" + name);
    }

    private static async Task ScrollCheck()
    {
        var viewer = new System.Windows.Controls.ScrollViewer
        {
            HorizontalScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility.Auto,
            Content = new System.Windows.Controls.Border { Height=1200, Width=860,
                Background=System.Windows.Media.Brushes.MidnightBlue }
        };
        var shell = new Window { Content=viewer };
        Layout(shell,"scroll",280,184);
        var v = (System.Windows.Controls.Primitives.ScrollBar)viewer.Template.FindName("PART_VerticalScrollBar",viewer);
        var h = (System.Windows.Controls.Primitives.ScrollBar)viewer.Template.FindName("PART_HorizontalScrollBar",viewer);
        System.Windows.Controls.Primitives.Track Track(System.Windows.Controls.Primitives.ScrollBar bar) =>
            (System.Windows.Controls.Primitives.Track)bar.Template.FindName("PART_Track",bar);
        Check(v.ActualWidth == Math.Max(16,SystemParameters.VerticalScrollBarWidth) &&
            h.ActualHeight == Math.Max(16,SystemParameters.HorizontalScrollBarHeight) &&
            Track(v).IsDirectionReversed && !Track(h).IsDirectionReversed &&
            Track(v).Thumb.Template.FindName("Grip",Track(v).Thumb) is System.Windows.Controls.Border &&
            Track(h).Thumb.Template.FindName("Grip",Track(h).Thumb) is System.Windows.Controls.Border &&
            Track(v).Thumb.ActualHeight > 8 && Track(h).Thumb.ActualWidth > 8, $"Two themed scrollbar grips · {v.ActualWidth}/{h.ActualHeight} · {Track(v).Thumb.ActualHeight}/{Track(h).Thumb.ActualWidth}");
        static bool HasCommand(System.Windows.Controls.Primitives.ScrollBar bar, System.Windows.Input.ICommand command)
        {
            var commands = bar.ContextMenu?.Items.OfType<System.Windows.Controls.MenuItem>().ToArray();
            return commands?.Length == 7 && commands.Any(i => i.Command == command) && commands.All(i => i.Style != null);
        }
        Check(HasCommand(v, System.Windows.Controls.Primitives.ScrollBar.ScrollToTopCommand) &&
              HasCommand(h, System.Windows.Controls.Primitives.ScrollBar.ScrollToRightEndCommand),
              "Each scrollbar has the appropriate menu commands");
        viewer.ScrollToVerticalOffset(360);
        viewer.ScrollToHorizontalOffset(200);
        await viewer.Dispatcher.InvokeAsync(viewer.UpdateLayout,System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        Layout(shell,"scroll-moved",280,184);
        Check(v.Value == 360 && h.Value == 200 && Track(v).Thumb.TranslatePoint(default,v).Y > 8 &&
              Track(h).Thumb.TranslatePoint(default,h).X > 8, "Both grips track content position");
    }

    private static void StartupChecks(string root)
    {
        var tall = new MainWindow(root, () => []);
        tall.SetSources(Enumerable.Range(1,36).Select(i =>
            new Target($"Window {i} · Document", -1, null, default, 0)).ToList());
        void Resize(int width, int height)
        {
            var content = (FrameworkElement)tall.Content;
            content.Measure(new Size(width,height));
            content.Arrange(new Rect(0,0,width,height));
            content.UpdateLayout();
        }
        Resize(1150,860);
        double initial = tall.SourceList.ActualHeight;
        Resize(1920,1280);
        Render(tall,"offline-tall");
        double enlarged = tall.SourceList.ActualHeight;
        tall.Advanced.Visibility = Visibility.Visible;
        Resize(1920,1280);
        double advanced = tall.SourceList.ActualHeight;
        double scroll = tall.Viewport.ScrollableHeight;
        tall.Advanced.Visibility = Visibility.Collapsed;
        Resize(1150,860);
        Check(initial >= 232 && enlarged >= initial + 350 && advanced < enlarged - 75 &&
            scroll < 2 && Math.Abs(tall.SourceList.ActualHeight - initial) < 1,
            $"Source list grows and makes room for settings · {initial} / {enlarged} / {advanced} / {tall.SourceList.ActualHeight} · overflow {scroll}");
        var settings = Path.Combine(root,"settings");
        var window = new MainWindow(root, () => [], settings);
        Check(window.Shortcuts.IsChecked == true && window.Miniatures.IsChecked == true && window.Detail.SelectedIndex == (int)LogDetail.Clicks &&
            !Directory.Exists(settings), "Defaults do not create a settings file");
        window.LargeTiles.IsChecked = true;
        window.Shortcuts.IsChecked = false;
        window.Detail.SelectedIndex = (int)LogDetail.Markers;
        window.FirstRead.SelectedIndex = (int)AgentProfile.Technical;
        window.Rate.SelectedIndex = 3;
        window.Reserve.SelectedIndex = 2;
        window.Search.Text = "PRIVATE";
        window.Advanced.Visibility = Visibility.Visible;
        Click(window,"Save setup");
        var file = Path.Combine(settings,"startup.json");
        var raw = File.ReadAllText(file);
        Check(!raw.Contains("PRIVATE") && !raw.Contains("audio",StringComparison.OrdinalIgnoreCase) &&
            !raw.Contains("mic",StringComparison.OrdinalIgnoreCase) && !raw.Contains(root), "Startup file excludes audio, sources, paths and search");
        var next = new MainWindow(root, () => [], settings);
        next.Advanced.Visibility = Visibility.Visible;
        Layout(next, "setup", 1000, 960);
        Check(next.Mic.IsChecked == false && next.Loopback.IsChecked == false && next.LargeTiles.IsChecked == true &&
            next.Preset.SelectedIndex == 3 && next.Rate.SelectedIndex == 3 && next.Detail.SelectedIndex == 0 &&
            next.Reserve.SelectedIndex == 2 && next.FirstRead.SelectedIndex == 2 && next.Shortcuts.IsChecked == false, "Saved profile keeps shortcuts disabled and audio off");
        Layout(next,"small-setup",760,560);
        next.Viewport.ScrollToEnd();
        Layout(next,"small-advanced",760,560);
        Click(next,"Use defaults");
        Check(next.FirstRead.SelectedIndex == 0 && next.Rate.SelectedIndex == 1 && next.Shortcuts.IsChecked == true &&
            StartupSetup.Load(settings) is { Large:true, Shortcuts:false },
            "Restoring controls does not overwrite the saved profile");
        File.WriteAllText(file,"{\"fps\":999}");
        var fallback = new MainWindow(root, () => [], settings);
        Check(fallback.Shortcuts.IsChecked == false && fallback.Miniatures.IsChecked == false && fallback.Detail.SelectedIndex == 0 &&
            fallback.Mic.IsChecked == false && fallback.Loopback.IsChecked == false,
            "Invalid settings disable previews and logging");
    }

    private static async Task Offline(string root)
    {
        System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        Application.Current.Resources = new ResourceDictionary { Source = new Uri("/ClueTape;component/Theme.xaml", UriKind.Relative) };
        await ScrollCheck();
        CasePhotoChecks(root);
        EditorResumeChecks(root);
        await CaseStudioChecks(root);
        StartupChecks(root);
        var info = new Session { Source = "import", DurationMs = 5000, VideoWidth = 640, VideoHeight = 360 };
        info.Add(1234, Category.Interface, "Move the button to the right", new(Ink.Arrow, new(.27, .32), new(.73, .55)));
        var bug = info.Add(2190, Category.Bug, "The counter stops after a click");
        bug.Expected = "One more item in the cart";
        info.Add(4210, Category.Note, "Confirm the new wording");
        info.FirstRead = AgentProfile.Review;
        var options = new ExportOptions(1,1,Package:Package.Text, Context:"Local build test", Web:[
            new(1950,"click","Save",0,null,"W1"), new(2100,"fetch",null,342,500,"W1"),
            new(2140,"consoleError",null,0,null,"W1"), new(2350,"terminalWarning",null,0,null,"T2")]);
        var agent = new AgentWindow(root, info, options, bug);
        Layout(agent, "loading", 1024, 750);
        agent.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
        await WaitUntil(() => agent.Create.IsEnabled);
        Layout(agent, "chat", 1024, 750);
        Check(agent.Copy.Style == agent.FindResource("Action") && agent.Copy.Content.ToString() == "Copy for chat" && agent.Body.Text.Contains("HTTP 500") &&
            agent.Body.Text.Contains("cart") && !agent.Body.Text.Contains(".md"), "Chat with expected result and HTTP error");
        agent.Query.Text = "COUNTER";
        Click(agent, "Hide text");
        await WaitUntil(() => agent.Body.Text.Contains("[hidden]"));
        Layout(agent, "narrow", 724, 445);
        Check(agent.Media.IsEnabled == false && agent.Masks.Visibility == Visibility.Visible &&
            info.Markers[1].Note.Contains("counter") && !agent.Body.Text.Contains("counter"), "Mask and keep the original");
        Check(agent.Body.ActualHeight >= 90 && agent.Body.ActualWidth > 240,
            $"Narrow preview remains readable · {agent.Body.ActualWidth} x {agent.Body.ActualHeight}");
        Click(agent,"Reset masks");
        await WaitUntil(() => agent.Create.IsEnabled && agent.Media.IsEnabled);
        agent.Budget.SelectedIndex = (int)Allowance.Small;
        agent.Media.SelectedIndex = (int)AgentMedia.Images;
        await WaitUntil(() => agent.Message.Text.Contains("Limit exceeded"));
        Layout(agent, "limit", 724, 445);
        Check(!agent.Create.IsEnabled && agent.Pages.Items.Count > 0 && agent.Body.ActualHeight >= 90, "Limits block export without hiding the preview");
        Click(agent,"Only R002");
        await WaitUntil(() => agent.Create.IsEnabled);
        Layout(agent,"one",1024,750);
        Check(agent.Create.Style == agent.FindResource("Action") && agent.Body.Text.Contains("R002.md") &&
            !agent.Body.Text.Contains("R001.md"), "Narrow to a single ID and offer the folder for images");
        Check(agent.Smart.IsChecked == true && agent.Pages.Items.Contains("START-HERE.md") &&
            agent.Pages.Items.Contains("timeline.json"), "Smart metadata visible before publication");
        agent.Pages.SelectedItem = "observations/R002.md";
        agent.Level.SelectedIndex = 2;
        await WaitUntil(() => agent.Create.IsEnabled);
        Check(agent.Pages.SelectedItem as string == "observations/R002.md" && agent.Bytes.Text.StartsWith("Page "),
            "Changing detail keeps the same card with its own byte count");
        agent.Media.SelectedIndex = 0;
        await WaitUntil(() => agent.Create.IsEnabled);
        agent.Pages.SelectedIndex = 0;
        Check(agent.Bytes.Text.Contains($"{2000:N0}"),
            "Chat shows the smaller active limit");
        agent.Smart.IsChecked=false;
        agent.Smart.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        await WaitUntil(() => agent.Create.IsEnabled && agent.Pages.Items.Contains("R002.md"));
        Check(!agent.Pages.Items.Contains("timeline.json"), "Flat handoff keeps the original card names");
        Click(agent,"All included");
        await WaitUntil(() => agent.Create.IsEnabled && agent.Scope.SelectedIndex == 0);
        Check(info.Markers.All(m => m.Include), "One-marker shortcut preserves selection on return");
        var picker = new MarkerPicker(Timeline.Plan(info,1,1), null, []);
        Layout(picker, "picker-all", 626,526);
        picker.Search.Text = "cart";
        Check(picker.Options.Items.Count == 1, "Filter markers by expected result");
        Click(picker,"Clear shown");
        picker.Search.Text = "";
        Layout(picker, "picker-chosen", 626,526);
        Check(picker.Selected.SequenceEqual(new[]{"R001","R003"}) && picker.Options.SelectedItems.Count == 2,
            "Filtering preserves choices outside the visible subset");
        agent.Smart.IsChecked=true;
        agent.Smart.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        await WaitUntil(() => agent.Create.IsEnabled || agent.Message.Text.Contains("Limit exceeded"));
        agent.ApplyScope(picker.Selected);
        await WaitUntil(() => agent.Create.IsEnabled && agent.Scope.SelectedIndex > 3);
        Layout(agent, "subset", 724,445);
        Check(agent.Pages.Items.Contains("observations/R003.md") && !agent.Pages.Items.Contains("observations/R002.md") && !agent.Body.Text.Contains("HTTP 500")
            && info.Markers.All(m => m.Include), "Subset never reassigns overlapping diagnostics or modifies original markers");
        picker.Kind.SelectedIndex = 1;
        Click(picker,"Select shown");
        Check(picker.Selected.Length == 3, "Add the filtered bug");
        picker.Kind.SelectedIndex = 0;
        Click(picker,"Clear shown");
        Check(!picker.Apply.IsEnabled && picker.Selected.Length == 0, "Empty selection blocks Apply");
        agent.Scope.SelectedIndex = 0;
        agent.Signals.SelectedIndex = 0;
        agent.Level.SelectedIndex = 2;
        await WaitUntil(() => agent.Create.IsEnabled);
        Check(!agent.Body.Text.Contains("HTTP") && agent.Signals.SelectedIndex == 0, "Explicit trace exclusion survives profile changes");
        var recovered = new AgentWindow(root, info.SavedNotes(), options);
        recovered.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
        await WaitUntil(() => recovered.Create.IsEnabled);
        Layout(recovered, "notes", 940, 620);
        Check(!recovered.Media.IsEnabled && !recovered.Signals.IsEnabled && !recovered.Context.IsEnabled &&
            recovered.Body.Text.Contains("unverified") && !recovered.Body.Text.Contains("HTTP"), "Recovery window uses only saved notes");
        var guide = new TraceSetup(Directory.GetCurrentDirectory());
        Layout(guide, "trace", 820,600);
        Check(guide.CopyFile.IsEnabled && guide.Snippet.Text.Contains("limit: 2000"), "Web helper available");
        guide.Mode.SelectedIndex = 1;
        Check(guide.Snippet.Text.Contains("Trace-Terminal.ps1") && guide.Snippet.Text.Contains("-Level Warnings"), "Terminal helper available");
        Check(!Application.Current.Windows.OfType<Window>().Any(w => w.IsVisible), "No windows displayed");
    }
}
