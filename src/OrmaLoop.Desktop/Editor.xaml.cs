using Microsoft.Win32;
using System.Windows.Input;
using System.Windows.Threading;

namespace OrmaLoop.Desktop;

public partial class Editor : Window
{
    private static string? Ffmpeg => Environment.GetEnvironmentVariable("ORMALOOP_FFMPEG") ??
        Environment.GetEnvironmentVariable("REVIEWKIT_FFMPEG");
    private readonly string folder;
    private readonly Session data;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(65) };
    private readonly DispatcherTimer autosave = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private Marker? active;
    private WebEvent[]? web;
    private long diagnosticsLost;
    private IReadOnlyList<Cue>? captions;
    private CancellationTokenSource? export;
    private bool syncing, playing, ready;
    private long position;
    private Allowance allowance;
    internal Editor(string folder, Session data)
    {
        this.folder = folder;
        this.data = data;
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Kind.ItemsSource = Enum.GetValues<Category>().Select(TimeText.Title);
        Info.Text = $"{data.VideoWidth} × {data.VideoHeight}   ·   {TimeText.Format(data.DurationMs)}   ·   " + (data.Source == "import" ? "Importato" : $"{data.FramesObserved} callback   ·   {data.EventsLost} eventi persi");
        Web.IsEnabled = data.Source != "import";
        External.IsEnabled = File.Exists(Ffmpeg);
        External.Visibility = External.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        Web.Visibility = Web.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        Events.IsChecked = Events.IsEnabled = File.Exists(Path.Combine(folder, Disk.Log));
        Events.Visibility = Events.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        UpdateDelivery();
        Seek.Maximum = data.DurationMs - 1;
        Layer.Drawn += a => { if (active != null && AtMarker()) { active.Shapes.Add(a); Layer.InvalidateVisual(); Changed(); } };
        timer.Tick += (_, _) => { if (playing) Position((long)Player.Position.TotalMilliseconds); };
        autosave.Tick += (_, _) => Save();
        Loaded += (_, _) =>
        {
            Player.Source = new Uri(Path.Combine(folder, Disk.Video));
            Player.Play();
            Player.Pause();
            timer.Start();
            Fit();
            Reload(data.Markers.OrderBy(m => m.AtMs).FirstOrDefault());
        };
        Closing += (_, e) =>
        {
            if (export != null)
            {
                e.Cancel = true;
                Status.Text = "Annulla o attendi l’esportazione.";
                return;
            }
            if (!Save() && MessageBox.Show(this, "Uscire senza salvare le ultime modifiche?", "OrmaLoop", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                e.Cancel = true;
        };
        Closed += (_, _) => { timer.Stop(); autosave.Stop(); Player.Close(); };
        PreviewKeyDown += (_, e) =>
        {
            if (export != null || Keyboard.FocusedElement is TextBox or ComboBox || Keyboard.Modifiers != ModifierKeys.None)
                return;
            if (e.Key == Key.M)
            {
                AddClick(this, e);
                e.Handled = true;
            }
            if (e.Key == Key.Space && Keyboard.FocusedElement is not Button and not CheckBox)
            {
                PlayClick(this, e);
                e.Handled = true;
            }
        };
    }
    private void OnMedia(object sender, RoutedEventArgs e)
    {
        ready = true;
        Fit();
        Go(position);
    }
    private void MediaFailed(object sender, ExceptionRoutedEventArgs e)
    {
        playing = false;
        ready = false;
        Status.Text = "Anteprima non disponibile. " + e.ErrorException.Message;
    }
    private void Resize(object sender, SizeChangedEventArgs e) => Fit();
    private void Fit()
    {
        if (Layer == null || data.VideoWidth <= 0 || data.VideoHeight <= 0)
            return;
        var factor = Math.Min(Stage.ActualWidth / data.VideoWidth, Stage.ActualHeight / data.VideoHeight);
        Layer.Width = data.VideoWidth * factor;
        Layer.Height = data.VideoHeight * factor;
    }
    private bool AtMarker() => !playing && active != null && position == active.AtMs;
    private void Position(long t)
    {
        position = Math.Clamp(t, 0, data.DurationMs - 1);
        syncing = true;
        Seek.Value = position;
        syncing = false;
        Clock.Text = TimeText.Format(position);
        Layer.Visibility = AtMarker() ? Visibility.Visible : Visibility.Hidden;
        Layer.IsHitTestVisible = AtMarker() && ready;
        Tip.Text = AtMarker() ? "Trascina sul video per indicare un elemento. Le forme sono salvate nel PNG." :
            active == null ? "Premi M o Segnala per aggiungere una nota in questo punto." : "Premi M per aggiungere un segno o sposta qui quello selezionato.";
        Play.Tag = playing ? "\uE769" : "\uE768";
        Play.Content = playing ? "Pausa" : "Riproduci";
    }
    private void Go(long t)
    {
        playing = false;
        if (ready)
            Player.Pause();
        Position(t);
        if (ready)
            Player.Position = TimeSpan.FromMilliseconds(position);
    }
    private void PlayClick(object sender, RoutedEventArgs e)
    {
        if (!ready)
            return;
        if (playing)
        {
            Go((long)Player.Position.TotalMilliseconds);
            return;
        }
        if (position >= data.DurationMs - 60)
            Go(0);
        playing = true;
        Player.Play();
        Position(position);
    }
    private void OnEnd(object sender, RoutedEventArgs e) => Go(data.DurationMs - 1);
    private void Back(object sender, RoutedEventArgs e) => Go(position - 50);
    private void Forward(object sender, RoutedEventArgs e) => Go(position + 50);
    private void SeekChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!syncing && IsLoaded)
            Go((long)e.NewValue);
    }
    private void Reload(Marker? selected)
    {
        syncing = true;
        List.ItemsSource = data.Markers.OrderBy(m => m.AtMs).ToArray();
        List.SelectedItem = selected;
        syncing = false;
        SelectItem(selected);
        Count();
        DrawFlags();
    }
    private void FlagSizeChanged(object sender, SizeChangedEventArgs e) => DrawFlags();
    private void DrawFlags()
    {
        Flags.Children.Clear();
        foreach (var marker in data.Markers)
        {
            var flag = new Button
            {
                Content = "◆", Width = 16, Height = 14, FontSize = 11, Padding = new(0),
                Foreground = (Brush)FindResource(data.Shared(marker) ? "Lime" : "Soft"),
                Background = Brushes.Transparent, BorderThickness = new(0),
                ToolTip = marker.Time + " · " + marker.Caption,
                Focusable = false
            };
            Canvas.SetLeft(flag, Flags.ActualWidth * marker.AtMs / Math.Max(1, Seek.Maximum) - 8);
            flag.Click += (_, _) =>
            {
                if (List.SelectedItem == marker) Go(marker.AtMs);
                else List.SelectedItem = marker;
            };
            Flags.Children.Add(flag);
        }
    }
    private void Count()
    {
        int n = data.Markers.Count(data.Shared);
        Total.Text = $"Segnalazioni   {n} / {data.Markers.Count}";
        BriefButton.IsEnabled = Export.IsEnabled = n > 0 && export == null;
    }
    private void SelectItem(Marker? m)
    {
        active = m;
        syncing = true;
        Empty.Visibility = m == null ? Visibility.Visible : Visibility.Collapsed;
        Edit.Visibility = List.Visibility = DrawingTools.Visibility = m != null ? Visibility.Visible : Visibility.Collapsed;
        Layer.Shapes = m?.Shapes ?? [];
        Layer.InvalidateVisual();
        Kind.SelectedIndex = m == null ? -1 : (int)m.Kind;
        NoteBox.Text = m?.Note ?? "";
        Include.IsEnabled = m != null && !data.IsPrivate(m.AtMs);
        Include.IsChecked = m != null && data.Shared(m);
        syncing = false;
        if (m != null)
            List.ScrollIntoView(m);
        Go(m?.AtMs ?? position);
    }
    private void Selection(object sender, SelectionChangedEventArgs e)
    {
        if (!syncing && List.SelectedItem is Marker m)
            SelectItem(m);
    }
    private void Changed()
    {
        syncing = true;
        List.Items.Refresh();
        syncing = false;
        Count();
        autosave.Stop();
        autosave.Start();
        Status.Text = "Modifiche in corso…";
    }
    private bool Save()
    {
        autosave.Stop();
        try
        {
            Disk.Save(folder, data);
            Status.Text = "Note salvate nella sessione.";
            return true;
        }
        catch (Exception ex) { Status.Text = "Errore di salvataggio. " + ex.Message; return false; }
    }
    private void NoteChanged(object sender, TextChangedEventArgs e)
    {
        if (!syncing && active != null)
        {
            active.Note = NoteBox.Text;
            Changed();
        }
    }
    private void KindChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!syncing && active != null && Kind.SelectedIndex >= 0)
        {
            active.Kind = (Category)Kind.SelectedIndex;
            Changed();
        }
    }
    private void IncludeClick(object sender, RoutedEventArgs e)
    {
        if (active != null && !data.IsPrivate(active.AtMs))
        {
            active.Include = Include.IsChecked == true;
            DrawFlags();
            Changed();
        }
    }
    private void ToolChange(object sender, SelectionChangedEventArgs e)
    {
        if (Layer != null)
            Layer.Tool = Tool.SelectedIndex == 1 ? Ink.Box : Ink.Arrow;
    }
    private void AddClick(object sender, RoutedEventArgs e)
    {
        if (playing)
            Go((long)Player.Position.TotalMilliseconds);
        Reload(data.Add(position, Category.Note));
        Changed();
    }
    private void Undo(object sender, RoutedEventArgs e)
    {
        if (active != null && active.Shapes.Count > 0)
        {
            active.Shapes.RemoveAt(active.Shapes.Count - 1);
            Go(active.AtMs);
            Layer.InvalidateVisual();
            Changed();
        }
    }
    private void MoveClick(object sender, RoutedEventArgs e)
    {
        if (active == null)
            return;
        if (data.IsPrivate(active.AtMs) || data.IsPrivate(position))
        {
            Status.Text = "Spostamento bloccato da un intervallo privato.";
            return;
        }
        active.AtMs = position;
        Reload(active);
        Changed();
    }
    private void Remove(object sender, RoutedEventArgs e)
    {
        if (active == null || MessageBox.Show(this, "Eliminare il segno e le relative annotazioni? Il video rimarrà intatto.", "OrmaLoop", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            return;
        data.Markers.Remove(active);
        Reload(data.Markers.MinBy(m => Math.Abs(m.AtMs - position)));
        Changed();
    }
    private void FolderClick(object sender, RoutedEventArgs e) => App.OpenFolder(folder);
    private void SignalChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Signals.SelectedItem is not WebEvent signal) return;
        Go(signal.Ms);
        Status.Text = signal.ToString() + " · allineamento approssimativo";
        Signals.SelectedIndex = -1;
    }
    internal void Attach(string[] paths)
    {
        web = WebTrace.ReadFiles(paths, data, out diagnosticsLost);
        Signals.ItemsSource = web;
        Signals.Tag = $"{web.Length} eventi · {web.Count(e => e.Problem)} anomalie · Vai a…";
        Signals.Visibility = Visibility.Visible;
        Web.Content = "Rimuovi tracce";
        Status.Text = diagnosticsLost > 0 ? $"Tracce incomplete · {diagnosticsLost} eventi omessi." : "Seleziona un evento per rivederlo. Tempi approssimativi.";
    }
    private void WebClick(object sender, RoutedEventArgs e)
    {
        if (web != null)
        {
            web = null;
            diagnosticsLost = 0;
            Signals.ItemsSource = null;
            Signals.Visibility = Visibility.Collapsed;
            Web.Content = "Allega tracce";
            Status.Text = "Tracce rimosse.";
            return;
        }
        var picker = new OpenFileDialog
        {
            Filter = "Tracce OrmaLoop · web e terminale|*.json;*.jsonl",
            Title = "Seleziona insieme le tracce web e terminale della registrazione", Multiselect = true
        };
        if (picker.ShowDialog(this) != true) return;
        try { Attach(picker.FileNames); }
        catch (Exception ex) { Status.Text = "Traccia non caricata. " + ex.Message; }
    }

    private void DeliveryChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) UpdateDelivery();
    }
    private void UpdateDelivery()
    {
        if (data.Protected && Delivery.SelectedIndex != (int)Package.Text) Delivery.SelectedIndex = (int)Package.Text;
        Delivery.IsEnabled = ContextBox.IsEnabled = Sub.IsEnabled = !data.Protected;
        Web.IsEnabled = data.Source != "import" && !data.Protected;
        var mode = (Package)Delivery.SelectedIndex;
        ClipOptions.Visibility = mode == Package.Clips ? Visibility.Visible : Visibility.Collapsed;
        if (mode != Package.Clips) Full.IsChecked = false;
        Export.Content = mode == Package.Clips ? "Esporta clip e ZIP" : "Esporta sintesi";
        var prefix = allowance switch { Allowance.Small => "Essenziale · ", Allowance.Medium => "Intermedio · ", _ => "" };
        DeliveryHint.Text = prefix + (data.Protected ? "Sessione protetta · solo testo dei segni esterni. Tracce, contesto, SRT e media bloccati." : mode switch
        {
            Package.Text => "Solo testo. Include note, coordinate ed estratti di tracce e SRT, se allegati. Niente video, audio o log grezzi.",
            Package.Images => "Testo e un PNG annotato per segnalazione, lato massimo 1024 px. Controlla i dati visibili nelle immagini.",
            _ => "Clip, PNG e indice. Le clip e gli SRT sovrapposti possono includere dati privati. Per risparmiare inizia da Anteprima AI."
        });
    }
    private ExportOptions? Settings(Package mode)
    {
        if (!int.TryParse(Pre.Text, out var before) || !int.TryParse(Post.Text, out var after) ||
            before is < 1 or > 60 || after is < 1 or > 60)
        {
            Status.Text = "Usa valori interi da 1 a 60 secondi.";
            return null;
        }
        bool clips = mode == Package.Clips;
        return new(before, after, clips && Events.IsChecked == true, clips && Sound.IsChecked == true,
            clips && Full.IsChecked == true, captions, ContextBox.Text.Trim(), web, mode, diagnosticsLost, allowance);
    }
    private void AnalyzeClick(object sender, RoutedEventArgs e)
    {
        if (export != null || !Save() || Settings((Package)Delivery.SelectedIndex) is not { } settings) return;
        Go(position);
        var dialog = new AnalysisWindow(folder, data, position, settings) { Owner = this };
        dialog.ShowDialog();
        allowance = dialog.Current;
        if (dialog.RulesChanged)
        {
            if (data.Protected)
            {
                web = null;
                captions = null;
                diagnosticsLost = 0;
                Signals.ItemsSource = null;
                Signals.Visibility = Visibility.Collapsed;
                Web.Content = "Allega tracce";
                Sub.Content = "Allega SRT";
            }
            Reload(active);
            Save();
        }
        UpdateDelivery();
        if (dialog.JumpTo is long ms)
        {
            Go(ms);
            Status.Text = "Verifica l’istante, poi scegli «Sposta segno qui» o «Segnala».";
        }
    }
    private void BriefClick(object sender, RoutedEventArgs e)
    {
        if (export != null || Settings(Package.Text) is not { } settings) return;
        try
        {
            Go(position);
            new BriefWindow(data, settings) { Owner = this }.ShowDialog();
        }
        catch (Exception ex) { Status.Text = ex.Message; }
    }
    private void SubClick(object sender, RoutedEventArgs e)
    {
        if (captions != null)
        {
            captions = null;
            Sub.Content = "Allega SRT";
            Status.Text = "Sottotitoli rimossi.";
            return;
        }
        var picker = new OpenFileDialog { Filter = "Sottotitoli UTF-8|*.srt" };
        if (picker.ShowDialog(this) != true)
            return;
        try
        {
            if (new FileInfo(picker.FileName).Length > 8 * 1024 * 1024)
                throw new InvalidDataException("Limite di 8 MB per i sottotitoli.");
            captions = Captions.Read(File.ReadAllText(picker.FileName));
            Sub.Content = "Rimuovi SRT";
            Status.Text = $"SRT attivo · {captions.Count} frasi incluse se sovrapposte alle clip.";
        }
        catch (Exception ex) { Status.Text = ex.Message; }
    }
    private void CancelClick(object sender, RoutedEventArgs e)
    {
        export?.Cancel();
        Status.Text = "Annullamento…";
    }
    private async void ExportClick(object sender, RoutedEventArgs e)
    {
        if (export != null || !Save())
            return;
        if (Settings((Package)Delivery.SelectedIndex) is not { } settings) return;
        if (settings.CopyFullVideo && MessageBox.Show(this, "Includere l’intero filmato originale, compresi audio e intervalli senza segni?", "Controlla i contenuti", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            return;
        Go(position);
        export = new();
        Work.IsEnabled = Options.IsEnabled = Export.IsEnabled = BriefButton.IsEnabled = Signals.IsEnabled = Analyze.IsEnabled = Web.IsEnabled = false;
        Cancel.Visibility = Visibility.Visible;
        var operation = export;
        try
        {
            var progress = new Progress<string>(s => { if (export == operation) Status.Text = s; });
            var path = Path.Combine(folder, Disk.Video);
            IMediaWriter renderer = settings.Package == Package.Clips && External.IsChecked == true ?
                new FfmpegWriter(Ffmpeg ?? "", path, MediaWriter.Annotate) :
                new MediaWriter(path);
            var dest = await Exporter.RunAsync(folder, data, renderer, settings, progress, export.Token);
            Status.Text = "Esportazione completata   ·   " + Path.GetFileName(dest);
            App.OpenFolder(dest);
        }
        catch (OperationCanceledException) { Status.Text = "Esportazione annullata. Sessione conservata."; }
        catch (Exception ex) { Status.Text = "Export non riuscito. " + ex.GetBaseException().Message; }
        finally
        {
            export.Dispose();
            export = null;
            Work.IsEnabled = Options.IsEnabled = Signals.IsEnabled = Analyze.IsEnabled = true;
            UpdateDelivery();
            Cancel.Visibility = Visibility.Collapsed;
            Count();
        }
    }
}
