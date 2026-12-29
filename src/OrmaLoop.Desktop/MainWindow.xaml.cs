using Microsoft.Win32;
using System.Windows.Threading;

namespace OrmaLoop.Desktop;

public partial class MainWindow : Window
{
    private readonly string root = Disk.Archive(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos));
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private Hud? hud;
    private Window? overlay;
    private CaptureJob? job;
    private long started, stopping;
    private bool busy;
    public MainWindow() : this(null) { }
    private readonly Func<List<Target>> listSources;
    internal MainWindow(string? archive, Func<List<Target>>? listSources = null)
    {
        this.listSources = listSources ?? Native.Sources;
        if (archive != null) root = archive;
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        if (!Path.IsPathFullyQualified(root))
            root = Path.Combine(Disk.Archive(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)), "Sessions");
        UpdateEstimate();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.F && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
            {
                Search.Focus();
                Search.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == System.Windows.Input.Key.F1)
            {
                e.Handled = true;
                KeysClick(this, e);
            }
        };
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
        Loaded += (_, _) => Refresh();
    }
    private void Refresh()
    {
        SetSources(listSources());
        var firstRefresh = Mics.ItemsSource == null;
        var previous = Mics.SelectedItem as Microphone;
        List<Microphone> mics = [new("Predefinito di Windows", null)];
        Status.Text = "I file restano sul PC. Li trovi in Archivio.";
        Status.ToolTip = root;
        try
        {
            mics.AddRange(CaptureJob.Devices());
        }
        catch (Exception ex) { Status.Text = "Microfoni non enumerati. " + ex.GetBaseException().Message; }
        Mics.ItemsSource = mics;
        Mics.SelectedItem = firstRefresh ? mics[0] : mics.FirstOrDefault(x => previous != null && x.Id == previous.Id);
        if (Mics.SelectedItem == null)
            Status.Text = "Il microfono selezionato non è più disponibile. Scegline un altro o disattivalo.";
    }
    private void RefreshClick(object sender, RoutedEventArgs e) => Refresh();
    private void ArchiveClick(object sender, RoutedEventArgs e) => App.OpenFolder(root);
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
        WindowsTab.Content = $"Finestre  {sources.Count(t => !t.IsDisplay)}";
        DisplaysTab.Content = $"Schermi  {sources.Count(t => t.IsDisplay)}";
        SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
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
        PreviewButton.Content = "Mostra anteprima";
        Prompt.Text = "Anteprima in pausa";
    }

    private void ShowTarget(Target? t)
    {
        ClearPreview();
        bool screens = DisplaysTab.IsChecked == true;
        Start.IsEnabled = t != null && t.IsDisplay == screens && t.Alive && t.Area.Valid;
        Start.ToolTip = Start.IsEnabled ? "Avvia la registrazione della sorgente selezionata" : "Scegli una sorgente disponibile";
        PreviewTitle.Text = t?.Label ?? "Anteprima";
        PreviewTitle.ToolTip = t?.Label;
        Privacy.Foreground = (Brush)FindResource(screens ? "Lime" : "Soft");
        Privacy.Text = screens ? "Tutto lo schermo sarà visibile, incluse altre app e notifiche." :
            t == null ? "L’anteprima rimane sul PC. Nessuna registrazione in corso." : "Solo questa finestra. Lasciala aperta durante la registrazione.";
        Prompt.Text = t == null ? (screens ? "Seleziona uno schermo" : "Seleziona una finestra") :
            !Start.IsEnabled ? "Sorgente non disponibile" : screens ? "Anteprima su richiesta" : "Anteprima in pausa";
        PreviewButton.Visibility = Start.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        PreviewButton.Content = "Mostra anteprima";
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
                PreviewButton.Content = "Nascondi";
                return;
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        ClearPreview();
        Prompt.Text = "Anteprima non disponibile";
    }

    private void PreviewClick(object sender, RoutedEventArgs e)
    {
        if (preview.Active || MonitorShot.Source != null)
        {
            ClearPreview();
            Prompt.Text = "Anteprima in pausa";
            PreviewButton.Content = "Mostra anteprima";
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
            PreviewButton.Content = "Mostra anteprima";
            Prompt.Text = "Anteprima non disponibile";
        }
    }
    private void PreviewResized(object sender, SizeChangedEventArgs e) => FitPreview();
    private void ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        FitPreview();
        RefreshTiles();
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
    private void UpdateEstimate() => Estimate.Text = $"{Value(Rate)} Mbit/s   ·   circa {Value(Rate) * 7.5:0.#} MB/min di video";
    private void Expand(bool show)
    {
        Advanced.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        AdvancedButton.Content = show ? "Meno impostazioni" : "Altre impostazioni";
        if (show) Dispatcher.InvokeAsync(() => Advanced.BringIntoView());
    }
    private void AdvancedClick(object sender, RoutedEventArgs e) => Expand(!Advanced.IsVisible);

    private bool trial;
    private async void StartClick(object sender, RoutedEventArgs e)
    {
        if (busy || SourceList.SelectedItem is not Target target || target.IsDisplay != (DisplaysTab.IsChecked == true))
            return;
        if (!target.Alive || !target.Area.Valid)
        {
            Refresh();
            Status.Text = "Finestra non disponibile. Selezionala di nuovo.";
            return;
        }
        if (Mic.IsChecked == true && Mics.SelectedItem == null)
        {
            Status.Text = "Scegli un microfono o disattivalo prima di registrare.";
            return;
        }
        var s = new Session
        {
            Source = target.IsDisplay ? "monitor" : "window",
            TargetFps = Value(Fps),
            VideoMbps = Value(Rate),
            HideCursor = ShowCursor.IsChecked != true,
            Pointer = Pointer.IsChecked == true,
            Microphone = Mic.IsChecked == true,
            SystemAudio = Loopback.IsChecked == true,
            HardwareRequested = Hardware.IsChecked == true
        };
        try
        {
            var disk = new DriveInfo(Path.GetPathRoot(root)!);
            if (disk.AvailableFreeSpace < 500_000_000 &&
                MessageBox.Show(this, "Restano meno di 500 MB. Il video potrebbe interrompersi. Continuare?",
                    "OrmaLoop · Spazio disponibile", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        }
        catch (IOException) { Status.Text = "Spazio disco non disponibile."; }
        catch (UnauthorizedAccessException) { Status.Text = "Spazio disco non disponibile."; }
        trial = ReferenceEquals(sender, Trial);
        ClearPreview();
        SourceList.SelectedIndex = -1;
        busy = true;
        UpdatePreviews();
        InputSession? input = null;
        CaptureJob? capture = null;
        string? failure = null, dir = null;
        try
        {
            capture = job = new(root, target, s);
            dir = job.Folder;
            stopping = 0;
            hud = new Hud(Handle);
            if (trial) hud.Feedback.Text = "Prova di 5 secondi · arresto automatico";
            hud.AudioSource.Text = (s.Microphone, s.SystemAudio) switch
            {
                (true, true) => "Mic + PC",
                (true, false) => "Microfono",
                (false, true) => "Audio PC",
                _ => "Senza audio"
            };
            hud.AudioMeter.Visibility = s.Microphone || s.SystemAudio ? Visibility.Visible : Visibility.Collapsed;
            hud.Show();
            input = new InputSession(this, job, Handle);
            if (!hud.Excluded)
                input.Missing.Add("esclusione pannello dalla cattura");
            if (input.Missing.Count > 0)
                hud.Warn("Non disponibili · " + string.Join(", ", input.Missing));
            Hide();
            Native.ReturnFocus(target);
            job.Start(Mics.SelectedItem as Microphone);
            started = Environment.TickCount64;
            timer.Start();
            failure = await job.Finished;
        }
        catch (Exception ex) { failure = ex.GetBaseException().Message; }
        finally
        {
            timer.Stop();
            input?.Dispose();
            overlay?.Close();
            overlay = null;
            hud?.Dismiss();
            hud = null;
            if (job != null)
            {
                s.DurationMs = job.Now;
                try
                {
                    await job.DisposeAsync();
                    Disk.Save(job.Folder, s);
                }
                catch (Exception ex) { failure ??= ex.GetBaseException().Message; }
                job = null;
            }
            Show();
            Activate();
            busy = false;
            UpdatePreviews();
        }
        if (failure != null || dir == null)
        {
            Status.Text = "Acquisizione interrotta. I file già scritti restano in archivio.";
            MessageBox.Show(this, (failure ?? "Nessun file") + "\n\nControlla la sorgente e il microfono. Se il problema riguarda il video, prova 30 fps senza encoder hardware.\n" + dir,
                "Registrazione non completata", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (s.FramesObserved == 0)
        {
            Status.Text = "Nessun fotogramma ricevuto. Sessione conservata. Riprova e attendi il contatore prima di fermarti.";
            return;
        }
        await Review(dir, s, capture);
    }
    private void Handle(Command command)
    {
        if (job == null || hud == null || stopping != 0 || job.Finished.IsCompleted)
            return;
        if (command == Command.Stop)
        {
            stopping = Environment.TickCount64;
            overlay?.Close();
            overlay = null;
            hud.Feedback.Text = "Finalizzo il video…";
            hud.Show();
            hud.Controls.IsEnabled = false;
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
                    hud.Warn("Ripristina la finestra da annotare.");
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
                var win = new TextPrompt();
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
        catch (Exception ex) { overlay = null; hud.Show(); hud.Warn(ex.GetBaseException().Message); }
    }
    private void Mark(long ms, Category kind, string note, Annotation? shape = null)
    {
        if (job is not { Running: true } || hud == null)
            return;
        var marker = job.Info.Add(ms, kind, note, shape);
        hud.Feedback.Text = $"✓  {job.Info.Markers.Count}   ·   {marker.Caption}   ·   {marker.Time}";
        try
        {
            Disk.Save(job.Folder, job.Info);
        }
        catch (Exception ex) { hud.Warn(ex.Message); }
    }
    private void Tick()
    {
        if (job == null || hud == null)
            return;
        hud.Clock.Text = job.Frames > 0 ? TimeText.Format(job.Now)[..8] : "Attesa…";
        hud.AudioMeter.Value = double.IsFinite(job.Gain) ? Math.Clamp(job.Gain, 0, 1) : 0;
        if (stopping != 0)
        {
            if (Environment.TickCount64 - stopping > 15000)
                hud.Warn("Windows sta ancora chiudendo il video. Lascia aperto il processo.");
            return;
        }
        if (trial && job.Running && job.Now >= 5000)
        {
            Handle(Command.Stop);
            return;
        }
        if (!job.Target.Alive || (job.Frames == 0 && Environment.TickCount64 - started > 15000))
        {
            hud.Warn("Sorgente chiusa o priva di fotogrammi. Arresto in corso.");
            Handle(Command.Stop);
        }
    }
    private async void OpenClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Sessione OrmaLoop|session.json", InitialDirectory = root };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            var dir = Path.GetDirectoryName(dialog.FileName)!;
            await Review(dir, null);
        }
        catch (Exception ex) { Status.Text = ex.GetBaseException().Message; }
    }
    private async void ImportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Registrazione MP4|*.mp4" };
        if (dialog.ShowDialog(this) == true) await Import(dialog.FileName);
    }
    private async Task Import(string path)
    {
        try
        {
            IsEnabled = false;
            Status.Text = "Creo una copia locale del video…";
            var dir = Disk.Create(root);
            await Task.Run(() => File.Copy(path, Path.Combine(dir, Disk.Video)));
            var info = new Session { Source = "import", TargetFps = 0 };
            await Review(dir, info);
        }
        catch (Exception ex) { Status.Text = ex.GetBaseException().Message; }
        finally { IsEnabled = true; }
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
            var hasAudio = await MediaWriter.Inspect(video, info);
            capture?.AlignToVideo();
            foreach (var m in info.Markers)
                m.AtMs = Math.Min(m.AtMs, info.DurationMs - 1);
            Disk.Save(dir, info);
            IsEnabled = true;
            Status.Text = "Sessione locale   ·   " + Path.GetFileName(dir);
            if (capture != null && (info.Microphone || info.SystemAudio) && (!hasAudio || !capture.HeardAudio))
                MessageBox.Show(this, hasAudio ? "Nessun segnale audio rilevato nel mix. Riascolta il video e verifica le sorgenti." :
                    "Il video non contiene la traccia audio richiesta. Verifica le sorgenti prima di registrare di nuovo.",
                    "OrmaLoop · Verifica audio", MessageBoxButton.OK, MessageBoxImage.Warning);
            new Editor(dir, info) { Owner = this }.ShowDialog();
        }
        catch (Exception ex)
        {
            Status.Text = "Video non aperto. " + ex.GetBaseException().Message;
            MessageBox.Show(this, Status.Text + "\n\n" + dir, "OrmaLoop · Archivio");
        }
        finally { IsEnabled = true; }
    }
}
