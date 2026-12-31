using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using ClueTape.Core;
using ClueTape.Desktop;

internal static partial class Program
{
    static void Render(Window window, string name)
    {
        window.UpdateLayout();
        RenderElement((FrameworkElement)window.Content,name);
    }

    static void RenderElement(FrameworkElement view, string name)
    {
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
        if (secondary) ShowOnSecondary(demo);
        else demo.Show();
        return demo;
    }

    static async Task CapturePicker(MainWindow main, string root)
    {
        // Only the test picker with its seeded synthetic sources, no desktop and no audio.
        var target = new Target("Test picker", new WindowInteropHelper(main).Handle, null, default, (uint)Environment.ProcessId);
        if (main.SourceList.Items.Cast<Target>().Any(t => t.IsDisplay || t.Pid != Environment.ProcessId))
            throw new InvalidOperationException("Unexpected test source");
        var data = new Session { TargetFps = 30, HideCursor = true };
        var job = new CaptureJob(root, target, data);
        await using (job)
        {
            job.Start(null);
            try
            {
                for (int i = 0; i < 28; i++)
                {
                    main.Status.Text = i % 2 == 0 ? "Files stay on this PC. Find them in the library." : "Files stay on this PC. Find them in the library. ";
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
            Check(Math.Max(frame.PixelWidth,frame.PixelHeight) <= 1024, "Actual PNG resize");
        }
        await new MediaWriter(file).WriteAsync(clip, Path.Combine(job.Folder,"picker.mp4"), Path.GetFullPath(main.LargeTiles.IsChecked == true ? "artifacts/picker-large.png" : "artifacts/picker.png"), false, CancellationToken.None);
    }

    private static async Task EventChecks()
    {
        WebEvent[] events = [
            new(740,"route","Cart",0,null,"W1"),
            new(1125,"fetch",null,846,200,"W1"),
            new(1401,"terminalWarning",null,0,null,"T2"),
            new(1940,"click","Save",0,null,"W1"),
            new(2100,"fetch",null,342,503,"W1"),
            new(2230,"consoleError",null,0,null,"W1"),
            new(2350,"terminalError",null,0,null,"T2"),
            new(7101,"mark","Retry",0,null,"W1")];
        TraceInfo[] sources = [new("W1","Web · actions and warnings",8,0,true,true,15,20),
            new("T2","Terminal",12,0,HasSummary:false)];
        var picker = new EventPicker(events,sources,2100);
        picker.Show();
        await Task.Delay(150);
        Check(picker.Events.SelectedIndex == 4 && picker.Coverage.Text.Contains("±20 ms"), "Event nearest the playhead with clock uncertainty");
        Render(picker,"events");
        picker.Near.IsChecked = true;
        picker.Near.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Check(picker.Events.Items.Count == 7, "Five-second event window");
        picker.Kind.SelectedIndex = 1;
        Check(picker.Events.Items.Count == 3, "Errors exclude warnings");
        picker.Track.SelectedIndex = 2;
        Check(picker.Events.Items.Count == 1 && picker.Coverage.Text.Contains("no final counts"), "Source filter and missing counts");
        picker.Search.Text = "503";
        Check(!picker.Confirm.IsEnabled && !picker.Mark.IsEnabled && picker.Empty.IsVisible, "No action on an empty event filter");
        picker.Track.SelectedIndex = 0;
        Check(picker.Events.Items.Count == 1 && picker.Selection.Text == "00:00:02.100", "Find status code after clearing the source filter");
        picker.Search.Clear();
        picker.Kind.SelectedIndex = 4;
        Check(picker.Events.Items.Count == 1 && picker.Selection.Text == "00:00:01.125", "Slow HTTP request filter");
        picker.Kind.SelectedIndex = 5;
        picker.Search.Text = "save";
        Check(picker.Events.Items.Count == 1 && picker.Selection.Text == "00:00:01.940", "Search named actions without changing the trace");
        picker.Close();
        var large = Enumerable.Range(0,20000).Select(i => new WebEvent(i,"fetch",null,40,i == 19999 ? 503 : 200,"W1")).ToArray();
        var many = new EventPicker(large,sources,0);
        many.Show();
        await Task.Delay(100);
        Check(many.Events.Items.Count == 20000 && many.Events.ItemContainerGenerator.ContainerFromIndex(12500) == null, "Large event list keeps unused rows virtualized");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        many.Search.Text = "HTTP 503";
        Check(many.Events.Items.Count == 1 && many.Selection.Text == "00:00:19.999", $"Find the last HTTP 503 in 20,000 events · {watch.ElapsedMilliseconds} ms");
        many.Close();
    }

    static async Task ThemeChecks(MainWindow main)
    {
        var menu = main.Search.ContextMenu;
        Check(menu?.Items.OfType<MenuItem>().Count() == 6 &&
              menu.Items.OfType<MenuItem>().Any(item => item.Command == System.Windows.Input.ApplicationCommands.SelectAll),
              "Text editing commands use the themed menu");
        var originalHeight = main.Height;
        main.Height = 520;
        main.UpdateLayout();
        var bar = (System.Windows.Controls.Primitives.ScrollBar)main.Viewport.Template.FindName("PART_VerticalScrollBar",main.Viewport);
        var scrollMenu = bar.ContextMenu;
        scrollMenu.PlacementTarget = bar;
        scrollMenu.IsOpen = true;
        await Task.Delay(130);
        static void CheckIcons(ContextMenu menu)
        {
            foreach (var item in menu.Items.OfType<MenuItem>())
            {
                var icon = (TextBlock)item.Template.FindName("MenuGlyph",item);
                if (!new Typeface(icon.FontFamily, icon.FontStyle, icon.FontWeight, icon.FontStretch).TryGetGlyphTypeface(out var type) ||
                    !type.CharacterToGlyphMap.ContainsKey(icon.Text.Single()))
                    throw new InvalidDataException("Unavailable menu icon for " + item.Header);
            }
        }
        CheckIcons(scrollMenu);
        var page = scrollMenu.Items.OfType<MenuItem>().Single(i => i.Command == System.Windows.Controls.Primitives.ScrollBar.PageDownCommand);
        RenderElement(scrollMenu, "scroll-menu");
        Check(page.CommandTarget == bar && page.IsEnabled, $"Menu targets its own scroll area · target={page.CommandTarget==bar} enabled={page.IsEnabled} bar={bar.IsEnabled} visible={bar.IsVisible} range={main.Viewport.ScrollableHeight} can={System.Windows.Controls.Primitives.ScrollBar.PageDownCommand.CanExecute(null,bar)}");
        scrollMenu.IsOpen = false;
        ((System.Windows.Input.RoutedCommand)page.Command).Execute(null,bar);
        await WaitUntil(() => main.Viewport.VerticalOffset > 0);
        Check(main.Viewport.VerticalOffset > 0, "Themed menu scrolls by one page");
        var horizontal = (System.Windows.Controls.Primitives.ScrollBar)main.Viewport.Template.FindName("PART_HorizontalScrollBar",main.Viewport);
        var other = horizontal.ContextMenu;
        other.PlacementTarget = horizontal;
        other.IsOpen = true;
        await Task.Delay(130);
        RenderElement(other, "scroll-horizontal");
        CheckIcons(other);
        other.IsOpen = false;
        main.Viewport.ScrollToTop();
        main.Height = originalHeight;
        main.UpdateLayout();
        var pick = main.Detail;
        pick.IsDropDownOpen = true;
        await Task.Delay(130);
        var popup = (System.Windows.Controls.Primitives.Popup)pick.Template.FindName("PART_Popup", pick);
        var selected = (ComboBoxItem)pick.ItemContainerGenerator.ContainerFromIndex(pick.SelectedIndex);
        Check(popup.IsOpen && popup.Child.RenderSize.Width >= pick.ActualWidth &&
            ((FrameworkElement)selected.Template.FindName("Tick",selected)).IsVisible, "Open menu marks the selected option");
        RenderElement((FrameworkElement)popup.Child,"choices");
        pick.IsDropDownOpen = false;
        var notice = new Notice("Delete this marker?", "The marker at 00:01.234 and its annotations will be removed. The original video stays intact.", "Delete marker") { Owner = main };
        notice.Show();
        await Task.Delay(100);
        Render(notice, "confirm");
        Check(notice.Dismiss.IsDefault && notice.Dismiss.IsCancel && !notice.Proceed.IsDefault, "Destructive confirmation defaults to cancel");
        notice.Close();
    }

    static async Task PickerLayout(MainWindow main)
    {
        // Disconnected examples only. This test never requests a desktop snapshot.
        main.ReadMonitor = (_, _) => throw new InvalidOperationException("Unexpected screen read");
        main.SetSources([new Target("Synthetic window", -1, null, default, 0),
            new Target("Synthetic screen", 0, "test", new(0,0,1920,1080), 0)]);
        async Task<double> Width()
        {
            await main.Dispatcher.InvokeAsync(main.UpdateLayout, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            var row = (ListBoxItem)main.SourceList.ItemContainerGenerator.ContainerFromIndex(0);
            var border = (Border)VisualTreeHelper.GetChild(row,0);
            var presenter = ((Grid)border.Child).Children.OfType<ContentPresenter>().Single();
            return ((Border)presenter.ContentTemplate.FindName("Tile",presenter)).ActualWidth;
        }
        Check(await Width() == 112, "Standard thumbnail size");
        main.LargeTiles.IsChecked = true;
        main.LargeTiles.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Check(await Width() == 176, "Enlarged window thumbnail");
        main.DisplaysTab.IsChecked = true;
        Check(await Width() == 176 && !main.Start.IsEnabled, "Same large size on the screens tab without selecting a source");
        Render(main,"isolated-picker");
        main.Miniatures.IsChecked = false;
        Check(await Width() == 32 && !main.LargeTiles.IsEnabled, "Turn thumbnails off while large");
        main.Miniatures.IsChecked = true;
        Check(await Width() == 176 && main.LargeTiles.IsEnabled, "Restore large thumbnails");
        main.SetSources([]);
        await ThemeChecks(main);
    }

    static async Task Preview(string root)
    {
        var main = (MainWindow)Application.Current.MainWindow;
        await Task.Delay(350);
        var source = Demo("Catalog", "#FFDC8E", "#96322E", "Collections", "01     Natural light|02     Materials and surfaces|03     Design and objects");
        var second = Demo("Code editor", "#90C9FF", "#16416E", "Project  /  app.js", "import { startReview } from './cluetape.mjs'|const review = startReview()|review.mark('Start')");
        var third = Demo("Documentation", "#CEFFA9", "#10665B", "Quick guide", "1    Select a window|2    Mark an issue|3    Share the result");
        Target Example(Window window) => new(window.Title, new WindowInteropHelper(window).Handle, null, default, (uint)Environment.ProcessId);
        var example = Example(source);
        var screen = new Target("Screen 1  ·  Primary", 0, "test", new(0,0,1920,1080), 0);
        main.SetSources([example, Example(second), Example(third), screen]);
        if (!secondary) main.Activate();
        main.ListMicrophones = () => [new Microphone("Test input","test")];
        main.Status.Text = "Files stay on this PC. Find them in the library.";
        await Task.Delay(250);
        Render(main, "home");
        Check(main.SourceList.Items.Count == 3 && !main.Start.IsEnabled, "Windows separate from screens");
        Check(main.LiveTiles == 3, $"Three thumbnails visible before selection ({main.LiveTiles})");
        main.SourceList.SelectedIndex = 0;
        await Task.Delay(350);
        await CapturePicker(main, root);
        main.LargeTiles.IsChecked = true;
        main.LargeTiles.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        await Task.Delay(250);
        Check(main.LiveTiles == 2 && main.LivePreview && ReferenceEquals(main.SourceList.SelectedItem, example),
            "Two larger live tiles without changing the selection");
        if (secondary) await CapturePicker(main, root);
        main.LargeTiles.IsChecked = false;
        main.LargeTiles.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        await Task.Delay(250);
        Check(main.LiveTiles == 3, "Restore the standard thumbnail size");
        var many = Enumerable.Range(1, 16).Select(n => Example(n % 2 == 0 ? second : third) with { Label = "Page " + n }).ToList();
        main.SetSources([example, .. many, screen]);
        main.SourceList.ScrollIntoView(many.Last());
        await Task.Delay(350);
        Check(main.LiveTiles is > 0 and <= 3 && main.VisibleWindows.Contains(many.Last()) &&
            !main.VisibleWindows.Contains(example), "Long scroll and thumbnails for visible rows only");
        main.Miniatures.IsChecked = false;
        main.Miniatures.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Check(main.LiveTiles == 0 && !main.LivePreview, "Disable thumbnails");
        main.Miniatures.IsChecked = true;
        main.Miniatures.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        main.Search.Text = "catalog";
        await Task.Delay(200);
        Check(main.LiveTiles == 1, "Search detaches other thumbnails");
        Check(main.SourceList.Items.Count == 1, "Search by title");
        main.SourceList.SelectedIndex = 0;
        await Task.Delay(200);
        Check(main.LivePreview && main.Start.IsEnabled && SourcePreview.Snapshot(example) == null, "DWM preview without screen fallback");
        Click(main, "Hide");
        Check(!main.LivePreview, "Preview removed");
        Click(main, "Show preview");
        Check(main.LivePreview, "Preview resumed");
        main.DisplaysTab.IsChecked = true;
        await Task.Delay(150);
        Check(!main.LivePreview && main.LiveTiles == 0 && !main.Start.IsEnabled && main.SourceList.Items.Count == 1 && main.Search.Text == "", "Switch groups without implicit selection");
        main.SourceList.SelectedIndex = 0;
        Check(!main.Start.IsEnabled && main.MonitorShot.Source == null, "Disconnected display and no automatic image");
        if (secondary)
        {
            main.Close(); source.Close(); second.Close(); third.Close();
            Check(main.LiveTiles == 0 && !main.LivePreview, "All native thumbnails released on close");
            return;
        }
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
        Check(main.ScreenTiles == 1 && samples >= 1, "Screen thumbnail from synthetic image");
        main.SourceList.SelectedIndex = 0;
        var snapshot = main.MonitorShot.Source;
        await Task.Delay(1300);
        Check(snapshot != null && main.MonitorShot.Source != null && snapshot != main.MonitorShot.Source, "Synthetic screen refresh");
        main.Mic.IsChecked = true;
        main.Preset.SelectedIndex = 0;
        Check(main.Fps.SelectedIndex == 2 && main.Rate.SelectedIndex == 0 && main.Mics.IsEnabled, "Light profile");
        main.Preset.SelectedIndex = 2;
        Check(main.Fps.SelectedIndex == 0 && main.Rate.SelectedIndex == 2, "Smooth profile");
        main.Detail.SelectedIndex = (int)LogDetail.Sampled;
        Check(main.DetailHint.Text.Contains("10") && main.Fps.SelectedIndex == 0, "Capture detail independent of video quality");
        main.Preset.SelectedIndex = 3;
        main.Rate.SelectedIndex = 3;
        main.Width = 810; main.Height = 650;
        await Task.Delay(350);
        Render(main,"small");
        main.WindowsTab.IsChecked = true;
        main.SourceList.SelectedIndex = 0;
        main.Hide();
        Check(!main.LivePreview && main.LiveTiles == 0 && main.ScreenTiles == 0, "Previews detached for hidden window");
        source.Close(); second.Close(); third.Close();
        await ReviewPreview(root);
    }

    private static async Task CheckLibrary(string root)
    {
        var empty = new LibraryWindow(root);
        empty.Show();
        await WaitUntil(() => empty.Status.Text.Contains("0 of 0"));
        Check(!Directory.Exists(root) && !empty.Open.IsEnabled, "An empty library does not write anything");
        empty.Close();
        string[] names = ["Cart · retry after timeout", "Settings · contrast", "Load a project", "First sign-in", "Compare charts"];
        for (int i = 0; i < 27; i++)
        {
            var dir = Path.Combine(root,$"RK-202612{29-i:D2}-161245-1234abcd");
            Directory.CreateDirectory(dir);
            if (i == 9) { File.WriteAllText(Path.Combine(dir,Disk.Manifest),"{"); continue; }
            var data = new Session
            {
                Source = (i%3) switch { 0 => "window", 1 => "import", _ => "monitor" },
                LocalName = i == 26 ? "First run" : names[i%names.Length], DurationMs = 42000L+i*10000,
                PendingVideo = i == 3
            };
            for (int j = 0; j < i%5+1; j++) data.Add(1000+j*3000,Category.Note,"PRIVATE");
            if (i == 2) data.Protect(0,2000);
            Disk.Save(dir,data);
            File.WriteAllText(Path.Combine(dir,Disk.Video),"not a video");
        }
        var library = new LibraryWindow(root);
        library.Show();
        await WaitUntil(() => library.Sessions.Items.Count == 24);
        Check(library.More.IsVisible && library.Open.IsEnabled && library.SelectedFolder!.Contains("20261229") &&
            library.Sessions.Items.Cast<LibraryWindow.Entry>().All(row => !row.ToString().Contains("PRIVATE")),
            "Newest page first without loading the videos or displaying notes");
        await Task.Delay(100);
        Render(library, "library");
        library.Search.Text = "FIRST RUN";
        Check(!library.Open.IsEnabled, "Search covers just the pages loaded by the user");
        Click(library, "Load older");
        await WaitUntil(() => library.Open.IsEnabled);
        Check(library.Sessions.Items.Count == 1 && library.SelectedFolder!.Contains("20261203") && !library.More.IsVisible,
            "Load older keeps the active search");
        library.Search.Text = "2026-12-20";
        Check(library.Browse.IsEnabled && !library.Open.IsEnabled, "A damaged manifest does not block the rest of the library");
        var clear = (Button)library.Search.Template.FindName("PART_Clear", library.Search);
        Check(clear.IsVisible, "Search offers a clear action");
        clear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(!clear.IsVisible && library.Sessions.Items.Count == 27, "Clear restores all loaded sessions");
        library.Kind.SelectedIndex = 3;
        Check(library.Sessions.Items.Count == 9, "Filter imports");
        library.Kind.SelectedIndex = 4;
        Check(library.Sessions.Items.Count == 3 && library.Sessions.Items.Cast<LibraryWindow.Entry>().Any(row => row.State == "Private ranges"),
            "Find pending, protected or damaged sessions");
        library.Close();
    }

    private static async Task MarkerFrames(string file, Session info)
    {
        var clips = Timeline.Plan(info, 1, 1);
        var masked = new MarkerPicker(clips,null,["button"],file);
        Check(masked.Frames.Visibility == Visibility.Collapsed, "Text masks disable marker previews");
        masked.Close();
        var picker = new MarkerPicker(clips, ["R001","R003"], [], file);
        Image? Row(int i)
        {
            if (picker.Options.ItemContainerGenerator.ContainerFromIndex(i) is not ListBoxItem row) return null;
            var border = (Border)VisualTreeHelper.GetChild(row,0);
            var view = ((Grid)border.Child).Children.OfType<ContentPresenter>().Single();
            return (Image)view.ContentTemplate.FindName("Frame", view);
        }
        picker.Show();
        await Task.Delay(180);
        Check(picker.Frames.IsVisible && Row(0) is { IsVisible:false, Source:null }, "Text starts without decoding marker frames");
        picker.Frames.IsChecked = true;
        await WaitUntil(() => Enumerable.Range(0,3).All(i => Row(i)?.Source != null));
        Check(Row(0)?.Source is BitmapSource { PixelWidth:224, PixelHeight:126 } && Row(1)?.Source != null &&
            picker.Selected.SequenceEqual(new[]{"R001","R003"}), "Small previews for each marker preserve selection");
        Render(picker, "marker-frames");
        var old = Row(1)!;
        picker.Search.Text = "R003";
        await WaitUntil(() => picker.Options.Items.Count == 1 && Row(0)?.Source != null);
        Check(old.Source == null && picker.Options.SelectedItems.Count == 1, "Filtering releases old frames and retains the checked marker");
        picker.Search.Clear();
        picker.Frames.IsChecked = false;
        await Task.Delay(220);
        Check(Row(0)?.Source == null && Row(1)?.Source == null && picker.Selected.Length == 2, "Switching back to text cancels queued previews");
        picker.Close();
    }

    private static async Task ReviewPreview(string root)
    {
        await CheckLibrary(Path.Combine(root,"library"));
        var setup = new TraceSetup(Path.GetFullPath("."));
        setup.Show();
        await Task.Delay(150);
        Check(setup.Copy.IsEnabled && setup.CopyFile.IsEnabled && setup.Snippet.Text.Contains("detail: 'focus', limit: 2000"),
            "Web module and capture level generator");
        Render(setup, "trace-setup");
        setup.Mode.SelectedIndex = 1;
        setup.Level.SelectedIndex = 0;
        setup.Limit.SelectedIndex = 0;
        Check(setup.Snippet.Text.StartsWith("2>&1 | & '") && setup.Snippet.Text.EndsWith("-Level Errors -Limit 500") &&
            setup.Copy.IsEnabled, "Terminal suffix with quoted path and filter");
        setup.Mode.SelectedIndex = 2;
        Check(!setup.Copy.IsEnabled, "Wait for explicit log selection");
        setup.Mode.SelectedIndex = 3;
        Check(!setup.CaptureOptions.IsVisible && !setup.Js.IsVisible && !setup.Choose.IsVisible && setup.Copy.IsEnabled &&
            setup.Snippet.Text.Contains("Export HAR (sanitized)") && !setup.Snippet.Text.Contains("PowerShell"),
            "Browser network instructions require no application code");
        Render(setup,"har-setup");
        setup.Close();
        var guide = new Guide(Path.GetFullPath("."));
        guide.Show();
        await Task.Delay(200);
        Check(guide.Demo.IsEnabled && guide.Demo.IsDefault, "Sample is the default Enter action");
        Render(guide, "guide");
        guide.Keys.IsChecked = true;
        await WaitUntil(() => guide.Shortcuts.IsVisible);
        Render(guide, "guide-keys");
        guide.Share.IsChecked = true;
        await WaitUntil(() => guide.Handoff.IsVisible);
        Render(guide, "guide-share");
        Check(!guide.Welcome.IsVisible && !guide.Shortcuts.IsVisible && guide.Tools.IsEnabled && guide.Demo.IsDefault,
            "The guide keeps the sample available across all sections");
        guide.Close();
        var note = new TextPrompt(3901);
        note.Show();
        note.Note.Text = "   ";
        Check(!note.Commit.IsEnabled && note.Timestamp.Text == "00:00:03.901", "Note uses the opening time and ignores blank text");
        note.Note.Text = "  The counter stays at 38 after pressing Save.  ";
        Render(note,"note");
        Click(note,"Save note");
        Check(!note.IsVisible && note.Answer == "The counter stays at 38 after pressing Save.", "Save note trims outer spaces");
        var discard = new TextPrompt(0);
        discard.Show();
        discard.Note.Text = new string('x',5000);
        Check(discard.Count.Text.StartsWith("0 characters"), "Note limit feedback");
        Click(discard,"Cancel");
        Check(discard.Answer == null && !discard.IsVisible, "Cancel does not create a marker");
        var hud = new Hud(_ => { });
        hud.SetShortcuts(c => "1234ARNS"[(int)c-1].ToString());
        hud.SetAudio(true,true);
        hud.Clock.Text = "00:02:13";
        hud.Show();
        hud.ShowLevels(.53f,.29f);
        Check(hud.AudioMeter.IsVisible && hud.PcMeter.IsVisible && hud.AudioMeter.Value > hud.PcMeter.Value, "Separate microphone and PC levels");
        hud.ShowLevels(null,.38f);
        Check(!hud.AudioMeter.IsVisible && hud.AudioSource.Text.Contains("no meter") && hud.PcMeter.IsVisible, "Missing meter is not a silent microphone");
        hud.SetAudio(false,false);
        Check(!hud.AudioMeter.IsVisible && !hud.PcMeter.IsVisible && hud.AudioSource.Text == "No audio", "Both meters hidden with audio off");
        hud.SetAudio(true,true);
        hud.ShowLevels(.53f,.29f);
        await Task.Delay(100);
        Render(hud,"hud");
        var keys = hud.Controls.Children.OfType<Button>().ToList();
        Check(hud.Modifiers.IsVisible && keys.Count == 8 && keys.All(k => k.CommandParameter != null) &&
            System.Windows.Automation.AutomationProperties.GetAcceleratorKey(keys[^1]) == "Ctrl+Alt+S", "Recorder panel shortcuts are visible and accessible");
        hud.SetShortcuts(c => c == Command.Stop ? "S" : null);
        Check(hud.Modifiers.IsVisible && keys.Count(k => k.CommandParameter != null) == 1, "Unavailable shortcuts are hidden");
        hud.SetShortcuts(_ => null);
        Render(hud, "hud-panel");
        Check(!hud.Modifiers.IsVisible && keys.All(k => k.CommandParameter == null && k.IsEnabled), "Panel keeps working without global shortcuts");
        hud.FrameStatus(12, 1000, 30);
        hud.FrameStatus(12, 9000, 30);
        Check(hud.Quiet.IsVisible && hud.Controls.IsVisible, "A long pause between frames warns without stopping");
        hud.FrameStatus(13, 9300, 30);
        Check(!hud.Quiet.IsVisible, "The warning clears when frames resume");
        hud.FrameStatus(35, 17299, 30);
        Check(!hud.Quiet.IsVisible, "A shorter interval does not warn early");
        hud.FrameStatus(36, 17300, 30);
        Check(hud.Quiet.IsVisible && hud.Quiet.Text.StartsWith("Few"), "Warn about a trickle of updates");
        hud.FrameStatus(280, 25300, 30);
        Check(!hud.Quiet.IsVisible, "Regular updates clear a slow recording warning");
        Check(!Session.SparseUpdates(1, 2000, 60) && !Session.SparseUpdates(60, 8000, 30)
            && Session.SparseUpdates(59, 8000, 30), "Rate check allows short tests and motionless intervals");
        hud.Progress(37,3_000_000,2,900_000_000,1000,0,false);
        Check(hud.SpaceWarning.IsVisible && hud.ProgressLine.Text.Contains("37 updates") &&
            hud.ProgressLine.Text.Contains("2 markers saved"), "Recording progress distinguishes data and warns without a dialog");
        hud.Saving();
        Check(!hud.SpaceWarning.IsVisible && hud.Feedback.Text.Contains("released"),"Stop exposes shortcut release before save");
        hud.SlowSave(root, false);
        Check(hud.Recovery.IsVisible && !hud.Exit.IsVisible && !hud.Controls.IsVisible, "Slow save can be minimized");
        hud.SlowSave(root, true);
        Check(hud.Exit.IsVisible, "Explicit exit option after an extended wait");
        Render(hud, "hud-saving");
        hud.Dismiss();
        var file = Path.Combine(root, Disk.Video);
        File.Copy("samples/test-pattern.mp4", file);
        var info = new Session { Source = "import" };
        await MediaWriter.Inspect(file, info);
        info.Add(1234, Category.Interface, "Move the button to the right", new(Ink.Arrow, new(.27, .32), new(.73, .55)));
        info.Add(2190, Category.Bug, "The counter stops after a click");
        info.Add(4210, Category.Note, "Confirm the new wording");
        await MarkerFrames(file,info);
        await EventChecks();
        var editor = new Editor(root, info);
        editor.Show();
        await Task.Delay(950);
        Render(editor,"editor");
        var brief = new BriefWindow(info, new ExportOptions(Package: Package.Text, Web: [
            new(2210, "fetch", null, 342, 500), new(2230, "consoleError", null, 0, null), new(2350, "terminalWarning", null, 0, null)
        ])) { Owner = editor };
        brief.Show();
        await Task.Delay(300);
        Check(brief.Body.Text.Contains("HTTP 500") && brief.Body.Text.Length <= 2000, "Short AI preview with errors");
        Render(brief, "brief");
        brief.Scope.SelectedIndex = 2;
        Check(brief.Body.Text.Contains("R002") && !brief.Body.Text.Contains("R001") && !brief.Body.Text.Contains("R003"), "Copy limited to one marker");
        brief.Purpose.SelectedIndex = 1;
        Check(brief.Body.Text.Contains("- [ ] R002"), "Single-ID checklist");
        brief.Close();
        var analysis = new AnalysisWindow(root, info, 2500, new ExportOptions(Package: Package.Images,
            Web: [new(2200,"click","Save",0,null), new(2450,"http","Save",220,500)])) { Owner = editor };
        analysis.Show();
        Click(analysis, "Search local data");
        await WaitUntil(() => analysis.Choices.Items.Count == 3);
        analysis.Choices.SelectedIndex = 1;
        Check(!analysis.Sample.IsEnabled, "An error is not treated as a click");
        analysis.Choices.SelectedIndex = 2;
        Click(analysis, "Check response");
        await WaitUntil(() => analysis.UseResponse.IsVisible);
        Check(analysis.Response.Text.Contains("HTTP 500") && analysis.Response.Text.Contains("+1200 ms") &&
            analysis.Response.Text.Contains("Save") && analysis.ContextAddition == null, "Local click response from video with optional context");
        await Task.Delay(150);
        var frames = analysis.Samples.Items.Cast<ResponseFrame>().ToArray();
        Check(frames.Select(s => s.Time).SequenceEqual(new long[]{2080,2350,2700,3400}) &&
            frames.All(s => Math.Max(s.Image.PixelWidth,s.Image.PixelHeight) <= ClickResponse.Side),
            "Check response reuses the four small frames on the video timeline");
        Render(analysis, "earlier");
        analysis.Page.SelectedIndex = 1;
        analysis.Limits.SelectedIndex = 1;
        await Task.Delay(200);
        Check(analysis.Message.Text.Contains("Limit exceeded"), "Three images exceed a limit of two");
        Render(analysis, "analysis");
        analysis.Page.SelectedIndex = 2;
        await Task.Delay(100);
        Render(analysis, "privacy");
        analysis.Page.SelectedIndex = 0;
        Click(analysis,"Add to context");
        Check(analysis.ContextAddition?.Contains("HTTP 500") == true && analysis.Samples.Items.Count == 0,
            "Explicit text-only addition releases local samples");
        var options = new ExportOptions(1,1,Package:Package.Text, Context:"Local build test", Web:[
            new(1950,"click","Save",0,null), new(2100,"fetch",null,342,500), new(2140,"consoleError",null,0,null),
            new(2350,"terminalWarning",null,0,null)]);
        info.FirstRead = AgentProfile.Review;
        var agent = new AgentWindow(root, info, options) { Owner = editor };
        agent.Show();
        await WaitUntil(() => agent.Create.IsEnabled);
        Check(agent.Copy.Style == agent.FindResource("Action") && agent.Copy.Content.ToString() == "Copy for chat" && agent.Body.Text.Contains("HTTP 500") &&
            agent.Body.Text.Contains("counter") && !agent.Body.Text.Contains(".md"), "Standalone message needs no uploads");
        Render(agent,"chat");
        agent.Query.Text = "COUNTER";
        Click(agent, "Hide text");
        await WaitUntil(() => agent.Create.IsEnabled && agent.Body.Text.Contains("[hidden]"));
        Check(!agent.Media.IsEnabled && agent.Masks.IsVisible && info.Markers[1].Note.Contains("counter") &&
            !agent.Body.Text.Contains("counter"), "Masked text cannot silently reappear in a media handoff");
        Click(agent, "Reset masks");
        await WaitUntil(() => agent.Create.IsEnabled && agent.Media.IsEnabled);
        agent.Pages.SelectedItem = "REVIEW.md";
        Check(agent.Body.Text.Contains("HTTP 500") && agent.Body.Text.IndexOf("R002.md") < agent.Body.Text.IndexOf("R001.md") &&
            agent.Level.SelectedIndex == 1 && agent.Media.SelectedIndex == 0 && agent.Create.Style == agent.FindResource("Action"), "Priority index and initial profile");
        agent.Budget.SelectedIndex = (int)Allowance.Small;
        agent.Media.SelectedIndex = 2;
        await WaitUntil(() => agent.Message.Text.Contains("Limit exceeded"));
        Check(!agent.Create.IsEnabled && agent.Pages.Items.Count > 0, "In-place budget blocks three images before rendering");
        agent.Budget.SelectedIndex = (int)Allowance.Standard;
        agent.Media.SelectedIndex = 1;
        agent.ImageSize.SelectedIndex = 0;
        await WaitUntil(() => agent.Create.IsEnabled && agent.Totals.Text.Contains("2 PNG"));
        await Task.Delay(150);
        Render(agent,"agent");
        Check(agent.Pages.Items.Contains("START-HERE.md") && agent.Pages.Items.Contains("timeline.json"),
            "Smart package metadata in the preview");
        agent.Pages.SelectedItem = "observations/R002.md";
        Check(agent.Body.Text.Contains("click Save") && agent.Body.Text.Contains("R002.png"), "Details include context preceding the error");
        agent.Query.Text = "click Save";
        agent.Pages.SelectedIndex = 0;
        Click(agent, "Find");
        Check(agent.Pages.SelectedItem?.ToString() == "observations/R002.md" && agent.Body.SelectedText == "click Save", "Search across preview pages");
        agent.Query.Clear();
        agent.Width = 750; agent.Height = 500;
        await Task.Delay(250);
        Render(agent,"agent-small");
        agent.Width = 1040; agent.Height = 786;
        Click(agent, "View PNG");
        await WaitUntil(() => agent.Picture.Source is not null);
        Check(agent.Picture.Source.Width == 512 && !agent.Body.IsVisible && agent.Copy.Content.ToString() == "Copy PNG", "PNG preview on demand");
        agent.Media.SelectedIndex = 0;
        await WaitUntil(() => agent.Create.IsEnabled);
        Check(agent.Picture.Source == null && agent.Body.IsVisible, "Preview released on profile change");
        agent.Signals.SelectedIndex = 0;
        agent.Level.SelectedIndex = 0;
        await WaitUntil(() => agent.Create.IsEnabled);
        Check(agent.Signals.SelectedIndex == 0 && !agent.Body.Text.Contains("HTTP"),"Explicit opt-out preserved");
        agent.Level.SelectedIndex = 1;
        agent.Signals.SelectedIndex = 2;
        await WaitUntil(() => agent.Create.IsEnabled && agent.Body.Text.Contains("HTTP"));
        _ = agent.Dispatcher.InvokeAsync(() => Click(agent, "Create folder and ZIP"));
        await WaitUntil(() => Open<ShareWindow>() != null);
        var share = Open<ShareWindow>()!;
        var files = share.Attachment().GetFileDropList();
        _ = share.Dispatcher.InvokeAsync(()=>Click(share,"Preview ZIP"));
        await WaitUntil(()=>Open<Recipient>() != null);
        var recipient = Open<Recipient>()!;
        using (var zip = System.IO.Compression.ZipFile.OpenRead(files[0]!))
        {
            using var index = new StreamReader(zip.GetEntry("REVIEW.md")!.Open());
            Check(zip.GetEntry("observations/R002.md") != null && zip.GetEntry("timeline.json") != null &&
                zip.GetEntry("START-HERE.md") != null && share.Request.Text.Contains("START-HERE.md"),
                "Copy request starts with the Smart Review instructions in the export");
            Check(recipient.Page.Text.ReplaceLineEndings() == index.ReadToEnd().ReplaceLineEndings() && recipient.Files.Items.Count == zip.Entries.Count &&
                recipient.Contents.Text.Contains("no video or audio"), "Recipient sees exact archived index and file count");
        }
        recipient.Close();
        Check(files.Count == 1 && files[0]!.EndsWith("review.zip") && File.Exists(files[0]) &&
            share.Request.Text.Contains(Path.GetDirectoryName(files[0])!) && share.Request.Text.Contains("REVIEW.md"),
            "Only ZIP in attachments and handoff path in local instructions");
        Check(share.Request.Text.Contains("Do not edit") && share.RequestFix.IsVisible, "Analysis only by default");
        share.RequestFix.IsChecked = true;
        share.RequestFix.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Check(share.Request.Text.Contains("regression tests") && !share.Request.Text.Contains("Do not edit"), "Explicit local fix request");
        share.Target.SelectedIndex = 1;
        Check(!share.Request.Text.Contains(root) && share.Request.Text.Contains("attached") && share.Request.Text.Contains("Do not edit") && !share.RequestFix.IsVisible, "Chat instructions exclude local paths");
        await Task.Delay(100);
        Render(share,"share");
        Click(share,"Use as baseline");
        Check(share.Saved, "Baseline saved only on request");
        share.Close();
        await WaitUntil(() => agent.Delta.IsVisible);
        agent.Close();
        info.Markers[1].Outcome = Outcome.Fixed;
        var revision = new AgentWindow(root,info,options) { Owner = editor };
        revision.Show();
        await WaitUntil(() => revision.Create.IsEnabled);
        revision.Delta.IsChecked = true;
        revision.Delta.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        await WaitUntil(() => revision.Create.IsEnabled && revision.Body.Text.Contains("unchanged 2"));
        Check(revision.Body.Text.Contains("Fixed") && !revision.Body.Text.Contains("R001.md"), "Update after fix");
        Render(revision,"delta");
        revision.Close();
        editor.Close();
        var empty = new Editor(root, new Session { Source = "import", DurationMs = 5000, VideoWidth = 640, VideoHeight = 360 }) { Width = 960, Height = 660 };
        empty.Show();
        await Task.Delay(500);
        Render(empty,"empty");
        empty.Close();
    }
}
