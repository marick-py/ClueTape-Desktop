using Microsoft.Win32;
using System.Windows.Threading;

namespace ReviewKit.Desktop;

public partial class MainWindow : Window
{
    private readonly string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "ReviewKit");
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private Hud? hud;
    private Window? overlay;
    private CaptureJob? job;
    private long started, stopping;
    private bool busy;
    public MainWindow() : this(null) { }
    internal MainWindow(string? archive)
    {
        if (archive != null) root = archive;
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        if (!Path.IsPathFullyQualified(root))
            root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ReviewKit", "Sessions");
        KeyList.ItemsSource = new Dictionary<string, string>
        {
            ["1"] = "Segnala un bug",
            ["2"] = "Interfaccia",
            ["3"] = "Prestazioni",
            ["4"] = "Promemoria",
            ["A"] = "Disegna una freccia",
            ["R"] = "Evidenzia un’area",
            ["N"] = "Scrivi una nota",
            ["S"] = "Termina e rivedi"
        };
        Closing += (_, e) => { if (busy) { e.Cancel = true; Handle(Command.Stop); } };
        timer.Tick += (_, _) => Tick();
        Loaded += (_, _) => Refresh();
    }
    private void Refresh()
    {
        var old = SourceList.SelectedItem as Target;
        var list = Native.Sources();
        SourceList.ItemsSource = list;
        SourceList.SelectedItem = old == null ? null : list.FirstOrDefault(x => x.Hwnd == old.Hwnd && x.Pid == old.Pid && x.Device == old.Device);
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
    private void SourceChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Start == null || Privacy == null)
            return;
        var t = SourceList.SelectedItem as Target;
        Start.IsEnabled = t != null;
        Start.ToolTip = t == null ? "Seleziona una sorgente video per iniziare" : "Avvia la registrazione della sorgente selezionata";
        Privacy.Foreground = (Brush)FindResource(t?.IsDisplay == true ? "Lime" : "Soft");
        Privacy.Text = t == null ? "Per limitare la cattura a una sola app, scegli una finestra." : t.IsDisplay ?
            "Saranno visibili anche altre finestre e notifiche su questo monitor." :
            "Solo questa finestra. Lasciala aperta durante la prova.";
    }

    private async void StartClick(object sender, RoutedEventArgs e)
    {
        if (busy || SourceList.SelectedItem is not Target target)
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
            TargetFps = Fps.SelectedIndex == 0 ? 60 : 30,
            Pointer = Pointer.IsChecked == true,
            Microphone = Mic.IsChecked == true,
            SystemAudio = Loopback.IsChecked == true,
            HardwareRequested = Hardware.IsChecked == true
        };
        busy = true;
        InputSession? input = null;
        CaptureJob? capture = null;
        string? failure = null, dir = null;
        try
        {
            capture = job = new(root, target, s);
            dir = job.Folder;
            stopping = 0;
            hud = new Hud(Handle);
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
        if (!job.Target.Alive || (job.Frames == 0 && Environment.TickCount64 - started > 15000))
        {
            hud.Warn("Sorgente chiusa o priva di fotogrammi. Arresto in corso.");
            Handle(Command.Stop);
        }
    }
    private async void OpenClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Sessione ReviewKit|session.json", InitialDirectory = root };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            var dir = Path.GetDirectoryName(dialog.FileName)!;
            await Review(dir, Disk.Load(dir));
        }
        catch (Exception ex) { Status.Text = ex.GetBaseException().Message; }
    }
    private async void ImportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Registrazione MP4|*.mp4" };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            IsEnabled = false;
            Status.Text = "Creo una copia locale del video…";
            var dir = Disk.Create(root);
            await Task.Run(() => File.Copy(dialog.FileName, Path.Combine(dir, Disk.Video)));
            var info = new Session { Source = "import", TargetFps = 0 };
            await Review(dir, info);
        }
        catch (Exception ex) { Status.Text = ex.GetBaseException().Message; }
        finally { IsEnabled = true; }
    }
    private async Task Review(string dir, Session info, CaptureJob? capture = null)
    {
        try
        {
            IsEnabled = false;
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
                    "ReviewKit · Verifica audio", MessageBoxButton.OK, MessageBoxImage.Warning);
            new Editor(dir, info) { Owner = this }.ShowDialog();
        }
        catch (Exception ex)
        {
            Status.Text = "Video non aperto. " + ex.GetBaseException().Message;
            MessageBox.Show(this, Status.Text + "\n\n" + dir, "ReviewKit · Archivio");
        }
        finally { IsEnabled = true; }
    }
}
