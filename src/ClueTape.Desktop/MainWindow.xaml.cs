using Microsoft.Win32;
using System.Windows.Threading;

namespace ClueTape.Desktop;

public partial class MainWindow : Window
{
    private readonly string root = Disk.Archive(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos));
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private Hud? hud;
    private Window? overlay;
    private CaptureJob? job;
    private InputSession? input;
    private long started, stopping;
    private bool busy, sampling;
    private long? freeSpace;
    private readonly DispatcherTimer storageTimer = new() { Interval = TimeSpan.FromSeconds(10) };
    public MainWindow() : this(null) { }
    private readonly Func<List<Target>> listSources;
    private readonly string? settingsFolder;
    internal MainWindow(string? archive, Func<List<Target>>? listSources = null, string? settingsFolder = null)
    {
        this.listSources = listSources ?? Native.Sources;
        if (archive != null) root = archive;
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        if (App.Ffmpeg != null) ImportTiming.Visibility = Visibility.Visible;
        if (!Path.IsPathFullyQualified(root))
            root = Path.Combine(Disk.Archive(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)), "Sessions");
        this.settingsFolder = settingsFolder ?? (listSources == null
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClueTape") : null);
        SaveSetup.IsEnabled = Path.IsPathFullyQualified(this.settingsFolder ?? "");
        bool setupError = false;
        try { ApplySetup(SaveSetup.IsEnabled ? StartupSetup.Load(this.settingsFolder!) : new()); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
        {
            setupError = true;
            ApplySetup(new(Thumbnails:false, Detail:LogDetail.Markers, Shortcuts:false));
        }
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.F && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
            {
                Search.Focus();
                Search.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == System.Windows.Input.Key.L && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control && LargeTiles.IsEnabled)
            {
                LargeTiles.IsChecked = LargeTiles.IsChecked != true;
                ResizeTiles(LargeTiles, e);
                e.Handled = true;
            }
            else if (e.Key == System.Windows.Input.Key.O && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
            {
                e.Handled = true;
                if (!e.IsRepeat) ArchiveClick(this,e);
            }
            else if (e.Key == System.Windows.Input.Key.F1)
            {
                e.Handled = true;
                KeysClick(this, e);
            }
        };
        Viewport.SizeChanged += (_, e) => SourceHeading.Text = e.NewSize.Width < 840
            ? "Choose a source" : "What would you like to review?";
        SpeechStatus();
        Mic.Checked += (_, _) => { AutoPack.IsChecked = true; RefreshMicrophones(); };
        foreach (var toggle in new[] { Mic, Loopback })
        {
            toggle.Checked += (_,_) => SpeechStatus();
            toggle.Unchecked += (_,_) => SpeechStatus();
            toggle.Checked += StorageChanged;
            toggle.Unchecked += StorageChanged;
        }
        storageTimer.Tick += (_, _) => { if (!busy && IsVisible) SampleStorage(); };
        Closed += (_, _) => storageTimer.Stop();
        Viewport.SizeChanged += FitSources;
        SetupPane.SizeChanged += FitSources;
        thumbnails.Tick += (_, _) => UpdatePreviews();
        Closed += (_, _) =>
        {
            thumbnails.Stop();
            preview.Dispose();
            foreach (var item in tiles.Values) item.Dispose();
            tiles.Clear();
        };
        IsVisibleChanged += (_, _) => UpdatePreviews();
        IsEnabledChanged += (_, _) => UpdatePreviews();
        Activated += (_, _) => UpdatePreviews();
        StateChanged += (_, _) => UpdatePreviews();
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(UpdatePreviews);
        Closing += (_, e) => { if (busy) { e.Cancel = true; Handle(Command.Stop); } };
        timer.Tick += (_, _) => Tick();
        Loaded += (_, _) =>
        {
            Refresh();
            SampleStorage();
            storageTimer.Start();
            if (setupError) Status.Text = "Could not read startup settings. Thumbnails and event logging are off.";
        };
    }
    private void FitSources(object sender, SizeChangedEventArgs e)
    {
        // Keep the list virtualized inside the outer scroller. The settings take
        // their natural height and the source picker uses the remaining space.
        double rest = SetupPane.DesiredSize.Height - SourcePane.ActualHeight;
        SourcePane.Height = Math.Max(SourcePane.MinHeight, Math.Floor(Viewport.ActualHeight - rest));
    }

    private void Refresh()
    {
        SetSources(listSources());
        Status.Text = "Files stay on this PC. Find them in the library.";
        Status.ToolTip = root;
        if (Mic.IsChecked == true) RefreshMicrophones();
    }

    internal Func<IEnumerable<Microphone>> ListMicrophones { get; set; } = CaptureJob.Devices;
    private void RefreshMicrophones()
    {
        var firstRefresh = Mics.ItemsSource == null;
        var previous = Mics.SelectedItem as Microphone;
        List<Microphone> mics = [new("Windows default (communications)", null)];
        try { mics.AddRange(ListMicrophones()); }
        catch (Exception)
        {
            Mics.ItemsSource = Array.Empty<Microphone>();
            Status.Text = "Cannot list microphones. Refresh the list or turn the microphone off.";
            return;
        }
        Mics.ItemsSource = mics;
        Mics.SelectedItem = firstRefresh ? mics[0] : mics.FirstOrDefault(x => previous != null && x.Id == previous.Id);
        if (Mics.SelectedItem == null)
            Status.Text = "Selected microphone unavailable. Choose another device or turn it off.";
    }
    private void RefreshClick(object sender, RoutedEventArgs e) => Refresh();
    private async void ArchiveClick(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        var library = new LibraryWindow(root) { Owner = this };
        if (library.ShowDialog() == true && library.SelectedFolder is { } folder)
            await Review(folder, null);
    }
    private void TraceClick(object sender, RoutedEventArgs e) => new TraceSetup { Owner = this }.ShowDialog();
    private async void KeysClick(object sender, RoutedEventArgs e)
    {
        var guide = new Guide { Owner = this };
        if (guide.ShowDialog() == true) await Import(guide.Sample);
    }

    private readonly Dictionary<Image, SourcePreview> tiles = [];
    private readonly DispatcherTimer thumbnails = new() { Interval = TimeSpan.FromSeconds(1) };
    internal int LiveTiles => tiles.Values.Count(t => t.Active);
    internal IEnumerable<Target> VisibleWindows => tiles.Values.Where(t => t.Active).Select(t => t.Connected!);
    internal int ScreenTiles => tiles.Keys.Count(i => i.Source != null);
    internal Func<Target, int, ImageSource?> ReadMonitor { get; set; } = SourcePreview.Snapshot;

    private bool CanPreview => IsVisible && IsEnabled && WindowState != WindowState.Minimized && !busy;
    private void TileLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Image image || !tiles.TryAdd(image, new())) return;
        RefreshTiles();
    }
    private void TileUnloaded(object sender, RoutedEventArgs e)
    {
        var image = (Image)sender;
        if (tiles.Remove(image, out var tile)) tile.Dispose();
        image.Source = null;
    }
    private void TileChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var image = (Image)sender;
        if (!tiles.TryGetValue(image, out var tile)) return;
        tile.Dispose();
        image.Source = null;
        Dispatcher.InvokeAsync(() => RefreshTiles());
    }

    private void RefreshTiles(bool sample = false)
    {
        bool enabled = CanPreview && Miniatures.IsChecked == true;
        foreach (var (image, tile) in tiles)
        {
            var t = image.DataContext as Target;
            if (image.Parent is not Grid box) { tile.Dispose(); continue; }
            var visible = enabled && t != null && box.IsVisible && box.ActualWidth > 1 &&
                Fits(box, SourceList) && Fits(box, Viewport);
            if (!visible || !t!.Alive || t.IsDisplay != (DisplaysTab.IsChecked == true))
            {
                tile.Dispose();
                image.Source = null;
                continue;
            }
            if (t.IsDisplay)
            {
                if (IsActive && (image.Source == null || sample))
                    image.Source = ReferenceEquals(t, SourceList.SelectedItem) && MonitorShot.Source != null
                        ? MonitorShot.Source : ScreenImage(t, 240);
            }
            else
            {
                if (tile.Connected != t && !tile.Connect(this, t)) continue;
                if (!tile.Fit(this, box, Viewport, t.Area)) tile.Dispose();
            }
        }

        static bool Fits(FrameworkElement image, FrameworkElement container)
        {
            if (!container.IsAncestorOf(image)) return false;
            var point = image.TranslatePoint(default, container);
            return point.Y >= 0 && point.Y + image.ActualHeight <= container.ActualHeight + .5;
        }
    }

    private ImageSource? ScreenImage(Target t, int width)
    {
        try { return ReadMonitor(t, width); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); return null; }
    }

    private void UpdatePreviews()
    {
        if (!CanPreview)
        {
            thumbnails.Stop();
            ClearPreview();
        }
        else
        {
            if (Miniatures.IsChecked == true || MonitorShot.Source != null || preview.Active) thumbnails.Start();
            else thumbnails.Stop();
            if (SourceList.SelectedItem is Target t)
            {
                if (!t.Alive) ShowTarget(t);
                else if (IsActive && t.IsDisplay && MonitorShot.Source != null) MonitorShot.Source = ScreenImage(t, 800);
                else FitPreview();
            }
        }
        RefreshTiles(true);
    }

    private void ResizeTiles(object sender, RoutedEventArgs e)
    {
        SourceList.UpdateLayout();
        if (SourceList.SelectedItem is Target selected) SourceList.ScrollIntoView(selected);
        Dispatcher.InvokeAsync(() => RefreshTiles(), DispatcherPriority.Loaded);
    }

    private void ToggleMiniatures(object sender, RoutedEventArgs e)
    {
        ShowTarget(SourceList.SelectedItem as Target);
        UpdatePreviews();
    }

    private readonly SourcePreview preview = new();
    internal bool LivePreview => preview.Active;
    private List<Target> sources = [];
    internal void SetSources(List<Target> items)
    {
        sources = items;
        Filter();
    }

    private void GroupChanged(object sender, RoutedEventArgs e)
    {
        if (Search == null) return;
        if (Search.Text.Length > 0) Search.Clear();
        else Filter();
    }

    private void SearchChanged(object sender, TextChangedEventArgs e) => Filter();
    private void Filter()
    {
        if (SourceList == null) return;
        var old = SourceList.SelectedItem as Target;
        bool screens = DisplaysTab.IsChecked == true;
        var matches = sources.Where(t => t.IsDisplay == screens &&
            t.Label.Contains(Search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();
        WindowsTab.Content = $"Windows  {sources.Count(t => !t.IsDisplay)}";
        DisplaysTab.Content = $"Screens  {sources.Count(t => t.IsDisplay)}";
        NoSources.Visibility = matches.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        SourceList.ItemsSource = matches;
        SourceList.SelectedItem = old == null ? null : matches.FirstOrDefault(x => x.Hwnd == old.Hwnd &&
            x.Pid == old.Pid && x.Device == old.Device && x.Display == old.Display);
        if (SourceList.SelectedItem == null) ShowTarget(null);
    }

    private void SourceChanged(object sender, SelectionChangedEventArgs e) => ShowTarget(SourceList.SelectedItem as Target);

    private void ClearPreview()
    {
        preview.Dispose();
        MonitorShot.Source = null;
        Placeholder.Visibility = Visibility.Visible;
        PreviewButton.Content = "Show preview";
        Prompt.Text = "Preview paused";
    }

    private void ShowTarget(Target? t)
    {
        ClearPreview();
        bool screens = DisplaysTab.IsChecked == true;
        Start.IsEnabled = t != null && t.IsDisplay == screens && t.Alive && t.Area.Valid;
        Start.ToolTip = Start.IsEnabled ? "Start recording the selected source" : "Choose an available source";
        PreviewTitle.Text = t?.Label ?? "Preview";
        PreviewTitle.ToolTip = t?.Label;
        Privacy.Foreground = (Brush)FindResource(screens ? "Lime" : "Soft");
        Privacy.Text = screens ? "The entire screen will be visible, including other apps and notifications." :
            t == null ? "Previews stay on your PC. Recording has not started." : "Just this window. Keep it open while recording.";
        Prompt.Text = t == null ? (screens ? "Select a screen" : "Select a window") :
            !Start.IsEnabled ? "Source unavailable" : screens ? "Preview on demand" : "Preview paused";
        PreviewButton.Visibility = Start.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        PreviewButton.Content = "Show preview";
        if (Start.IsEnabled && CanPreview && Miniatures.IsChecked == true) StartPreview(t!);
    }

    private void StartPreview(Target target)
    {
        try
        {
            if (target.IsDisplay) MonitorShot.Source = ScreenImage(target, 800);
            else if (preview.Connect(this, target)) FitPreview();
            if (preview.Active || MonitorShot.Source != null)
            {
                Placeholder.Visibility = Visibility.Collapsed;
                thumbnails.Start();
                PreviewButton.Content = "Hide";
                return;
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        ClearPreview();
        Prompt.Text = "Preview unavailable";
    }

    private void PreviewClick(object sender, RoutedEventArgs e)
    {
        if (preview.Active || MonitorShot.Source != null)
        {
            ClearPreview();
            Prompt.Text = "Preview paused";
            PreviewButton.Content = "Show preview";
        }
        else if (SourceList.SelectedItem is Target t && t.Alive && !busy)
            StartPreview(t);
    }

    private void FitPreview()
    {
        if (!preview.Active || SourceList.SelectedItem is not Target t) return;
        if (!t.Alive || !preview.Fit(this, PreviewBox, Viewport, t.Area))
        {
            ClearPreview();
            PreviewButton.Content = "Show preview";
            Prompt.Text = "Preview unavailable";
        }
    }
    private void PreviewResized(object sender, SizeChangedEventArgs e) => FitPreview();
    private void ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        FitPreview();
        RefreshTiles();
    }

    private void ApplySetup(StartupSetup settings)
    {
        updating = true;
        Fps.SelectedIndex = settings.Fps switch { 60 => 0, 30 => 1, _ => 2 };
        Rate.SelectedIndex = settings.Mbps switch { 4 => 0, 10 => 1, 18 => 2, _ => 3 };
        Preset.SelectedIndex = Fps.SelectedIndex + Rate.SelectedIndex == 2 ? Rate.SelectedIndex : 3;
        Hardware.IsChecked = settings.Hardware;
        ShowCursor.IsChecked = settings.Cursor;
        Shortcuts.IsChecked = settings.Shortcuts;
        Reserve.SelectedIndex = settings.ReserveMb switch { 500 => 0, 5000 => 2, 10000 => 3, _ => 1 };
        Detail.SelectedIndex = (int)settings.Detail;
        FirstRead.SelectedIndex = (int)settings.FirstRead;
        Miniatures.IsChecked = settings.Thumbnails;
        LargeTiles.IsChecked = settings.Large;
        updating = false;
        UpdateEstimate();
        UpdateDetail();
    }

    private void SaveSetupClick(object sender, RoutedEventArgs e)
    {
        if (settingsFolder == null || !SaveSetup.IsEnabled) return;
        try
        {
            new StartupSetup(Value(Fps),Value(Rate),Hardware.IsChecked == true,ShowCursor.IsChecked == true,
                (LogDetail)Detail.SelectedIndex,(AgentProfile)FirstRead.SelectedIndex,
                Miniatures.IsChecked == true,LargeTiles.IsChecked == true,Shortcuts.IsChecked == true,Value(Reserve)).Save(settingsFolder);
            SetupHint.Text = "Saved for next launch.";
        }
        catch (Exception) { SetupHint.Text = "Could not save. Check local storage."; }
    }

    private void DefaultSetupClick(object sender, RoutedEventArgs e)
    {
        // Restoring defaults must not start showing a screen that was hidden.
        if (DisplaysTab.IsChecked == true && Miniatures.IsChecked != true) WindowsTab.IsChecked = true;
        ApplySetup(new());
        ToggleMiniatures(sender,e);
        SetupHint.Text = "Defaults applied here. Save to keep them.";
    }

    private bool updating;
    private static int Value(ComboBox input) => int.Parse((string)((ComboBoxItem)input.SelectedItem).Tag);
    private void PresetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (updating || !IsLoaded) return;
        if (Preset.SelectedIndex == 3)
        {
            Expand(true);
            return;
        }
        updating = true;
        Fps.SelectedIndex = 2 - Preset.SelectedIndex;
        Rate.SelectedIndex = Preset.SelectedIndex;
        updating = false;
        UpdateEstimate();
    }

    private void QualityChanged(object sender, SelectionChangedEventArgs e)
    {
        if (updating || !IsLoaded) return;
        updating = true;
        Preset.SelectedIndex = Fps.SelectedIndex + Rate.SelectedIndex == 2 ? Rate.SelectedIndex : 3;
        updating = false;
        UpdateEstimate();
    }
    private void DetailChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DetailHint != null) UpdateDetail();
    }
    private void UpdateDetail() => DetailHint.Text = (LogDetail)Detail.SelectedIndex switch
    {
        LogDetail.Markers => "Video and markers without event logs.",
        LogDetail.Clicks => "Mouse buttons, scrolling and their positions.",
        LogDetail.Sampled => "Clicks, scrolling and up to 10 moves per second.",
        LogDetail.Frames => "Frame times without mouse events.",
        _ => "Mouse events and frame times. Largest logs."
    };
    private void StorageChanged(object sender, RoutedEventArgs e)
    {
        if (IsLoaded && !updating) UpdateEstimate();
    }

    private long Minutes(long bytes) => Session.MinutesLeft(bytes, Value(Reserve), Value(Rate),
        Mic.IsChecked == true || Loopback.IsChecked == true);

    private void UpdateEstimate()
    {
        string left = freeSpace is long bytes ? $"~{Minutes(bytes):N0} min to reserve" : "Time unavailable";
        Estimate.Text = $"{Value(Rate) * 7.5:0.#} MB/min  ·  {left}";
        Estimate.ToolTip = $"{Value(Fps)} fps · {Value(Rate)} Mbit/s · stop before {Value(Reserve):N0} MB free. Actual file sizes vary.\n{root}";
    }

    private long nextSample;
    private async void SampleStorage()
    {
        if (sampling) return;
        sampling = true;
        var current = job;
        var path = current?.Folder ?? root;
        try
        {
            var state = await Task.Run(() =>
            {
                var space = Native.AvailableSpace(path);
                long? size = null;
                if (current != null)
                {
                    try { size = new FileInfo(Path.Combine(path,Disk.Video)).Length; }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                }
                return (space,size);
            });
            if (job != current || !IsLoaded) return;
            freeSpace = state.space;
            if (current == null) UpdateEstimate();
            else hud?.Progress(current.Frames,state.size,current.SavedMarkers,freeSpace,Value(Reserve),
                Minutes(freeSpace ?? 0), stopping != 0);
        }
        finally { sampling = false; }
    }
    private void Expand(bool show)
    {
        Advanced.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        AdvancedButton.Content = show ? "Fewer settings" : "More settings";
        if (show) Dispatcher.InvokeAsync(() => Advanced.BringIntoView());
    }
    private void AdvancedClick(object sender, RoutedEventArgs e) => Expand(!Advanced.IsVisible);

    private async Task<IReadOnlyList<Cue>?> PrepareHandoff(string dir, Session info, bool voice)
    {
        using var stop = new CancellationTokenSource();
        var progress = new Preparation(this,stop,"Reading local markers…");
        IReadOnlyList<Cue>? cues = null;
        AgentExport? result = null;
        string? warning = null;
        try
        {
            var token = stop.Token;
            if (voice)
            {
                progress.Detail.Text = "Transcribing the recorded mix locally. This can take several minutes…";
                try
                {
                    var raw = await LocalSpeech.ReadInstalled(dir,SpeechKit.Folder,token);
                    token.ThrowIfCancellationRequested();
                    cues = LiveReview.Link(info,raw);
                    Disk.Save(dir,info);
                    await Task.Run(()=>SpeechTiming.Save(dir,info,cues),token);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    warning = "Check local speech. " + App.Describe(ex);
                }
            }
            if (AutoPack.IsChecked == true && info.Markers.Any(info.Shared))
            {
                progress.Detail.Text = "Linking notes and recorded clicks…";
                result = await LocalSpeech.Handoff(dir, info, cues,
                    new Progress<string>(message => progress.Detail.Text = message),token);
            }
        }
        catch (OperationCanceledException) { Status.Text = "Preparation canceled. The recording is saved."; }
        catch (Exception ex) { warning = App.Describe(ex); }
        finally { progress.Dispose(); }
        if (warning != null)
            Notice.ShowFor(this,"Review preparation paused",warning + "\nThe recording is saved. Check the markers or attach an SRT in the editor.");
        if (result != null)
            new ShareWindow(result,dir,info,BriefStyle.Review,null) { Owner = this }.ShowDialog();
        return cues;
    }

    private void SpeechStatus()
    {
        bool installed = SpeechKit.Present(SpeechKit.Folder);
        SpeechSetup.Visibility = installed ? Visibility.Collapsed : Visibility.Visible;
        SpeechHint.Text = Loopback.IsChecked == true && Mic.IsChecked == true
            ? "Includes voice and PC audio in one mix. Original preserved."
            : installed ? "Ready offline with the microphone. Original preserved."
                        : "Set up once for microphone recordings. Original preserved.";
    }

    private async void ChooseSpeech(object sender, RoutedEventArgs e) => await SetupSpeech();

    private async Task SetupSpeech()
    {
        if (SpeechKit.Present(SpeechKit.Folder)) { SpeechStatus(); return; }
        if (!Notice.ShowFor(this,"Set up offline speech?",
            "Download whisper.cpp for CPU from GitHub and a multilingual model from Hugging Face (68 MB). No recording is sent. ClueTape checks both downloads before use.\n\nAfter Stop, local speech processes the entire recorded mix. Transcripts stay beside the original. Turn off Transcribe on Stop to skip this step.", "Download")) return;
        using var cancel = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        using var progress = new Preparation(this,cancel,"Downloading and verifying local speech files…");
        try
        {
            await SpeechKit.Install(SpeechKit.Folder,cancel.Token);
            SpeechStatus();
            Status.Text = "Offline speech ready. Choose Record when you are ready.";
        }
        catch (OperationCanceledException) { Status.Text = "Setup canceled. Turn off Transcribe on Stop to record without it."; }
        catch (Exception) { Status.Text = "Setup failed. Check your connection and free space, or turn off Transcribe on Stop."; }
    }

    private bool trial;
    private void StartCases(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        var target = SourceList.SelectedItem as Target;
        CaseStore? store = null;
        try
        {
            var home = new CaseHome(Path.Combine(root,"Reviews"), settingsFolder, target, Value(Rate), Value(Reserve),
                Loopback.IsChecked == true, Shortcuts.IsChecked == true) { Owner=this };
            if (home.ShowDialog() != true || home.Store == null) return;
            store = home.Store;
            var options = new Session { TargetFps=Value(Fps), VideoMbps=Value(Rate), HideCursor=ShowCursor.IsChecked!=true,
                SystemAudio=Loopback.IsChecked==true, HardwareRequested=Hardware.IsChecked==true,
                FirstRead=(AgentProfile)FirstRead.SelectedIndex };
            var studio = new CaseStudio(store, target, options, Mic.IsChecked==true ? Mics.SelectedItem as Microphone : null,
                home.Keys, Value(Reserve));
            studio.Closed += (_,_) =>
            {
                store.Dispose();
                busy=false;
                Show();
                Refresh();
                Status.Text="Review saved locally. Start review to reopen it.";
            };
            ClearPreview();
            SourceList.SelectedIndex=-1;
            busy=true;
            Hide();
            studio.Show();
            Native.ReturnFocus(target);
        }
        catch (Exception ex)
        {
            store?.Dispose();
            busy=false;
            Show();
            Status.Text=App.Describe(ex);
        }
    }
    private async void StartClick(object sender, RoutedEventArgs e)
    {
        if (busy || SourceList.SelectedItem is not Target target || target.IsDisplay != (DisplaysTab.IsChecked == true))
            return;
        if (!target.Alive || !target.Area.Valid)
        {
            Refresh();
            Status.Text = "Window unavailable. Select it again.";
            return;
        }
        if (Mic.IsChecked == true && Mics.SelectedItem == null)
        {
            Status.Text = "Choose a microphone or turn it off before recording.";
            return;
        }
        if (Mic.IsChecked == true && Transcribe.IsChecked == true && !ReferenceEquals(sender,Trial) &&
            !SpeechKit.Present(SpeechKit.Folder))
        {
            await SetupSpeech();
            return;
        }
        var s = new Session
        {
            Source = target.IsDisplay ? "monitor" : "window",
            TargetFps = Value(Fps),
            VideoMbps = Value(Rate),
            HideCursor = ShowCursor.IsChecked != true,
            FirstRead = (AgentProfile)FirstRead.SelectedIndex,
            Microphone = Mic.IsChecked == true,
            SystemAudio = Loopback.IsChecked == true,
            HardwareRequested = Hardware.IsChecked == true
        };
        s.SetDetail((LogDetail)Detail.SelectedIndex);
        freeSpace = Native.AvailableSpace(root);
        UpdateEstimate();
        if (freeSpace <= Value(Reserve) * 1_000_000L &&
            !Notice.ShowFor(this,"Low disk space","The drive is below your free space reserve. The recording may stop early.", "Record anyway")) return;
        nextSample = 0;
        trial = ReferenceEquals(sender, Trial);
        ClearPreview();
        SourceList.SelectedIndex = -1;
        busy = true;
        UpdatePreviews();
        CaptureJob? capture = null;
        string? failure = null, dir = null;
        try
        {
            capture = job = new(root, target, s);
            dir = job.Folder;
            stopping = 0;
            hud = new Hud(Handle);
            if (trial) hud.Feedback.Text = "5-second test · stops automatically";
            hud.SetAudio(s.Microphone, s.SystemAudio);
            input = new InputSession(this, job, Handle, Shortcuts.IsChecked == true);
            hud.SetShortcuts(input.RegisteredKey);
            hud.Show();
            if (!hud.Excluded)
                input.Missing.Add("hide recording controls from capture");
            if (input.Missing.Count > 0)
                hud.Warn("Unavailable · " + string.Join(", ", input.Missing));
            Hide();
            Native.ReturnFocus(target);
            job.Start(Mics.SelectedItem as Microphone);
            started = Environment.TickCount64;
            timer.Start();
            failure = await job.Finished;
        }
        catch (Exception ex) { failure = App.Describe(ex); }
        finally
        {
            ReleaseInput();
            overlay?.Close();
            overlay = null;
            if (job != null)
            {
                // A native error can arrive without a user Stop. Keep the recovery
                // controls and the saving timer alive through driver cleanup too.
                if (stopping == 0 && hud?.IsVisible == true)
                {
                    stopping = Environment.TickCount64;
                    hud.Saving();
                    timer.Start();
                }
                try { await job.DisposeAsync(); }
                catch (Exception ex) { failure ??= App.Describe(ex); }
                if (job.Released && hud != null) hud.Feedback.Text = "Source and shortcuts released · checking video…";
                job = null;
            }
            timer.Stop();
            hud?.Dismiss();
            hud = null;
            Show();
            Activate();
            busy = false;
            if (capture?.Released == true) Status.Text = "Source and shortcuts released. Checking video…";
            UpdatePreviews();
        }
        if (failure != null || dir == null)
        {
            Status.Text = "Capture interrupted. Saved files remain in the library.";
            bool canCheck = dir != null && File.Exists(Path.Combine(dir, Disk.Video));
            bool canRecover = dir != null && s.Markers.Any(s.Shared);
            if (Notice.ShowFor(this, "Recording incomplete", (failure ?? "No video file.") +
                "\n\nCheck your selected sources. For video issues, try 30 fps with hardware encoding off.\n" + dir,
                canCheck ? "Check saved video" : canRecover ? "Review saved notes" : null))
            {
                if (canCheck) await Review(dir!, null);
                else Recover(dir!);
            }
            return;
        }
        if (s.FramesObserved == 0)
        {
            Status.Text = "No frames received. Session preserved. Try again and wait for the timer before stopping.";
            return;
        }
        await Review(dir, s, capture);
    }
    private void ReleaseInput()
    {
        input?.Dispose();
        input = null;
    }
    private void Handle(Command command)
    {
        if (job == null || hud == null || stopping != 0 || job.Finished.IsCompleted)
            return;
        if (command == Command.Stop)
        {
            stopping = Environment.TickCount64;
            ReleaseInput();
            overlay?.Close();
            overlay = null;
            hud.Controls.IsEnabled = false;
            hud.Saving();
            job.Stop();
            return;
        }
        if (!job.Running || overlay != null)
            return;
        var ms = job.Now;
        Category kind = command switch
        {
            Command.Bug => Category.Bug,
            Command.Perf => Category.Performance,
            Command.Ui or Command.Arrow or Command.Box => Category.Interface,
            _ => Category.Note
        };
        try
        {
            if (command is Command.Arrow or Command.Box)
            {
                var bounds = job.Target.Area;
                if (!bounds.Valid)
                {
                    hud.Warn("Restore the window you want to annotate.");
                    return;
                }
                var frame = job.OutputArea;
                var win = new DrawWindow(bounds, command == Command.Arrow ? Ink.Arrow : Ink.Box, () => Handle(Command.Stop));
                overlay = win;
                hud.Hide();
                win.Closed += (_, _) =>
                {
                    overlay = null;
                    Native.ReturnFocus(job?.Target);
                    if (hud != null)
                        hud.Show();
                    if (win.Result is { } shape)
                        Mark(ms, kind, "", new(shape.Tool, bounds.InFrame(shape.From, frame), bounds.InFrame(shape.To, frame)));
                };
                win.Show();
            }
            else if (command == Command.Text)
            {
                var win = new TextPrompt(ms);
                overlay = win;
                win.Closed += (_, _) =>
                {
                    overlay = null;
                    Native.ReturnFocus(job?.Target);
                    if (!string.IsNullOrWhiteSpace(win.Answer))
                        Mark(ms, kind, win.Answer);
                };
                win.Show();
                win.Activate();
            }
            else
                Mark(ms, kind, "");
        }
        catch (Exception ex) { overlay = null; hud.Show(); hud.Warn(App.Describe(ex)); }
    }
    private void Mark(long ms, Category kind, string note, Annotation? shape = null)
    {
        if (job is not { Running: true } || hud == null)
            return;
        var marker = job.Info.Add(ms, kind, note, shape);
        hud.Feedback.Text = $"✓  {job.Info.Markers.Count}   ·   {marker.Caption}   ·   {marker.Time}";
        try
        {
            job.SaveMarkers();
        }
        catch (Exception ex) { hud.Warn(App.Describe(ex)); }
    }
    private void Tick()
    {
        if (job == null || hud == null)
            return;
        if (Environment.TickCount64 >= nextSample)
        {
            nextSample = Environment.TickCount64 + 3000;
            SampleStorage();
        }
        if (stopping != 0)
        {
            long elapsed = Environment.TickCount64 - stopping;
            if (elapsed >= 15000) hud.SlowSave(job.Folder, elapsed >= 60000);
            return;
        }
        // The native writer can start finalizing before it reports a recording error.
        // Release hooks and flush local data even if the final callback never arrives.
        if (job.Finalizing)
        {
            Handle(Command.Stop);
            return;
        }
        hud.FrameStatus(job.Frames, job.Now, job.Info.TargetFps);
        hud.Clock.Text = job.Frames > 0 ? TimeText.Format(job.Now)[..8] : "Waiting…";
        if (job.Running && (job.MicLevel != null || job.PcLevel != null))
        {
            job.MicLevel?.Update();
            job.PcLevel?.Update();
            if (job.MicLevel is { Lost:true } || job.PcLevel is { Lost:true })
            {
                hud.Warn("An audio device disconnected. Stopping to preserve this session.");
                Handle(Command.Stop);
                return;
            }
            hud.ShowLevels(job.MicLevel is { Available:true } mic ? mic.Peak : null,
                job.PcLevel is { Available:true } pc ? pc.Peak : null);
        }
        if (trial && job.Running && job.Now >= 5000)
        {
            Handle(Command.Stop);
            return;
        }
        if (!job.Target.Alive || (job.Frames == 0 && Environment.TickCount64 - started > 15000))
        {
            hud.Warn("Source closed or no frames received. Stopping.");
            Handle(Command.Stop);
        }
    }
    private async void OpenClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "ClueTape session|session.json", InitialDirectory = root };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            var dir = Path.GetDirectoryName(dialog.FileName)!;
            await Review(dir, null);
        }
        catch (Exception ex) { Status.Text = App.Describe(ex); }
    }
    private async void ImportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "MP4 recording|*.mp4" };
        if (dialog.ShowDialog(this) != true) return;
        var adjust = ImportTiming.IsChecked == true;
        ImportTiming.IsChecked = false;
        await Import(dialog.FileName, adjust);
    }
    private async Task Import(string path, bool adjust = false)
    {
        try
        {
            IsEnabled = false;
            Status.Text = adjust ? "Copying MP4 streams with adjusted timing…" : "Making a local copy of the video…";
            var dir = Disk.Create(root);
            var copy = Path.Combine(dir, Disk.Video);
            if (adjust)
                await new FfmpegWriter(App.Ffmpeg ?? "", path).CopyForWindowsAsync(copy, CancellationToken.None);
            else
                await Task.Run(() => File.Copy(path, copy));
            var info = new Session { Source = "import", TargetFps = 0, FirstRead = (AgentProfile)FirstRead.SelectedIndex };
            await Review(dir, info);
        }
        catch (Exception ex) { Status.Text = App.Describe(ex); }
        finally { IsEnabled = true; }
    }
    private void Recover(string dir)
    {
        try
        {
            var notes = Disk.Load(dir).SavedNotes();
            new AgentWindow(dir, notes, new()) { Owner = this }.ShowDialog();
        }
        catch (Exception ex) { Status.Text = "Could not read the saved markers. " + App.Describe(ex); }
    }

    private async Task Review(string dir, Session? info, CaptureJob? capture = null)
    {
        try
        {
            IsEnabled = false;
            // Keep a stale editor from overwriting newer privacy rules.
            using var lease = Disk.BeginReview(dir);
            info ??= Disk.Load(dir);
            var video = Path.Combine(dir, Disk.Video);
            var previous = info.DurationMs;
            bool hasAudio;
            try
            {
                if (info.Fragmented && !FragmentRecovery.ClosedIndex(video))
                    throw new InvalidDataException("The recording did not finish writing its index.");
                hasAudio = await MediaWriter.Inspect(video, info);
                if (info.PendingVideo) await MediaWriter.ReadBack(video,info);
                if (capture != null) capture.AlignToVideo();
                else info.VerifyDuration(previous);
            }
            catch (Exception ex) when (File.Exists(Path.Combine(dir, Disk.Manifest)) && (info.CanRecoverVideo || info.Markers.Any(info.Shared)))
            {
                IsEnabled = true;
                Status.Text = "Video unavailable. Original files and marker times preserved.";
                if (info.CanRecoverVideo && File.Exists(video) &&
                    Notice.ShowFor(this,"Recover the playable part?",
                    "Save complete fragments in a separate session. Later markers and raw logs stay in the original. Check timing and audio before sharing. The copy may need as much space as the original.", "Recover a copy"))
                {
                    IsEnabled = false;
                    Status.Text = "Reading complete fragments into a new session…";
                    string? recovered = null;
                    try { recovered = await MediaWriter.RecoverCopy(dir,root,default); }
                    catch (Exception error) { Status.Text = "Recovery failed. " + App.Describe(error); }
                    IsEnabled = true;
                    if (recovered != null) { await Review(recovered,null); return; }
                }
                if (!info.Markers.Any(info.Shared)) { Notice.ShowFor(this,"Incomplete recording",Status.Text); return; }
                if (Notice.ShowFor(this, "Recover markers", Status.Text + "\n" + App.Describe(ex), "Review saved notes"))
                    Recover(dir);
                return;
            }
            foreach (var m in info.Markers)
                m.AtMs = Math.Min(m.AtMs, info.DurationMs - 1);
            Disk.Save(dir, info);
            IsEnabled = true;
            Status.Text = (capture != null ? "Video read-back passed · " : "Local session · ") + Path.GetFileName(dir);
            if (capture != null && (info.Microphone || info.SystemAudio))
            {
                var warnings = new List<string>();
                if (!hasAudio) warnings.Add("The requested audio track is missing.");
                foreach (var (name, level) in new[] { ("Microphone",capture.MicLevel), ("PC audio",capture.PcLevel) })
                {
                    if (level is { Lost:true }) warnings.Add($"{name} disconnected. Recording stopped.");
                    else if (level is { Available:false }) warnings.Add($"{name} level could not be checked.");
                    else if (level is { Detected:false }) warnings.Add($"{name} had no sampled signal.");
                }
                if (warnings.Count > 0)
                    Notice.ShowFor(this, "Check audio", string.Join("\n", warnings) + "\nPlay the recording back and check the sources.");
            }
            IReadOnlyList<Cue>? speechCues = null;
            bool voice = info.Microphone && hasAudio && Transcribe.IsChecked == true;
            if (capture != null && !trial && (AutoPack.IsChecked == true || voice) && !info.NotesOnly)
                speechCues = await PrepareHandoff(dir, info, voice);
            new Editor(dir, info, speechCues) { Owner = this }.ShowDialog();
        }
        catch (Exception ex)
        {
            Status.Text = "Could not open video. " + App.Describe(ex);
            Notice.ShowFor(this, "Library", Status.Text + "\n\n" + dir);
        }
        finally { IsEnabled = true; }
    }
}
