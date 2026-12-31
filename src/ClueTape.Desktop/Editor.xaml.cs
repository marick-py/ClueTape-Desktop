using Microsoft.Win32;
using System.Windows.Input;
using System.Windows.Threading;

namespace ClueTape.Desktop;

public partial class Editor : Window
{
    private readonly string folder;
    private readonly Session data;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(65) };
    private readonly DispatcherTimer autosave = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private Marker? active;
    private WebEvent[]? web;
    private IReadOnlyList<TraceInfo>? sources;
    private long diagnosticsLost;
    private IReadOnlyList<Cue>? captions;
    private CancellationTokenSource? export;
    private bool syncing, playing, ready, restored, manifestChanged;
    private long position;
    private (long From, long Until)? loop;
    private ReviewState resume;
    private Allowance Limit => (Allowance)ExportLimit.SelectedIndex;
    internal Editor(string folder, Session data, IReadOnlyList<Cue>? speech = null)
    {
        this.folder = folder;
        this.data = data;
        InitializeComponent();
        if (speech?.Count > 0 && !data.NotesOnly)
        {
            captions = speech;
            Sub.Content = "Remove SRT";
        }
        var savedReview = ReviewState.Load(folder,data);
        resume = savedReview ?? new(data.Id,0,null,"");
        ContextBox.Text = resume.Draft;
        ContextBox.TextChanged += (_, _) => ScheduleSave();
        LibraryName.Text = data.LocalName ?? "";
        LibraryName.TextChanged += (_, _) =>
        {
            data.LocalName = string.IsNullOrWhiteSpace(LibraryName.Text) ? null : LibraryName.Text.Trim();
            Status.Text = "Editing local library name…";
            manifestChanged = true;
            ScheduleSave();
        };
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Kind.ItemsSource = Enum.GetValues<Category>().Select(TimeText.Title);
        State.ItemsSource = Enum.GetValues<Outcome>().Select(TimeText.Result);
        Info.Text = $"{data.VideoWidth} × {data.VideoHeight}   ·   {TimeText.Format(data.DurationMs)}   ·   " + (data.Source == "import" ? "Imported" : $"{data.FramesObserved} callbacks   ·   {data.EventsLost} events lost");
        if (data.Source != "import" && Session.SparseUpdates(data.FramesObserved, data.DurationMs - data.EventOffsetMs, data.TargetFps))
        {
            Info.Text = "Few video updates · Check playback   ·   " + Info.Text;
            Info.Foreground = (System.Windows.Media.Brush)FindResource("Lime");
        }
        if (data.Recovered) Info.Text = $"Recovered part · check timing   ·   {TimeText.Format(data.DurationMs)}";
        External.IsEnabled = App.Ffmpeg != null;
        External.Visibility = External.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        Events.Visibility = File.Exists(Path.Combine(folder, Disk.Log)) ? Visibility.Visible : Visibility.Collapsed;
        UpdateDelivery();
        Seek.Maximum = data.DurationMs - 1;
        Layer.Drawn += a => { if (active != null && AtMarker()) { active.Shapes.Add(a); Layer.InvalidateVisual(); Changed(); } };
        timer.Tick += (_, _) =>
        {
            if (!playing) return;
            long time = (long)Player.Position.TotalMilliseconds;
            if (loop is { } range && time >= range.Until) RestartLoop();
            else Position(time);
            if (!data.NotesOnly && loop == null && !autosave.IsEnabled && Math.Abs(position - resume.Playhead) >= 5000)
                ScheduleSave();
        };
        autosave.Tick += (_, _) => Save(forceManifest: false);
        Loaded += (_, _) =>
        {
            Player.Source = new Uri(Path.Combine(folder, Disk.Video));
            Player.Play();
            Player.Pause();
            timer.Start();
            Fit();
            Reload(data.Markers.FirstOrDefault(m => m.Id == resume.Selected) ?? data.Markers.MinBy(m => m.AtMs));
            if (savedReview != null) Go(resume.Playhead);
            restored = true;
            Seek.Focus();
        };
        Closing += (_, e) =>
        {
            if (export != null)
            {
                e.Cancel = true;
                Status.Text = "Cancel the export or wait for it to finish.";
                return;
            }
            if (!Save() && !Notice.ShowFor(this, "Leave without saving?", "The latest changes could not be saved. You can stay in the editor and try again.", "Leave without saving"))
                e.Cancel = true;
        };
        Closed += (_, _) => { timer.Stop(); autosave.Stop(); Player.Close(); };
        PreviewKeyDown += (_, e) =>
        {
            if (!e.IsRepeat && Shortcut(e.Key, Keyboard.Modifiers)) { e.Handled = true; return; }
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
    internal bool Shortcut(Key key, ModifierKeys modifiers)
    {
        if (export != null || modifiers != ModifierKeys.Control) return false;
        switch (key)
        {
            case Key.J when web != null && !data.Protected:
                FindEvent(this,new());
                return true;
            case Key.L when active != null && ready:
                LoopClick(this,new());
                return true;
            case Key.T:
                Seek.BringIntoView();
                Seek.Focus();
                return true;
            case Key.M:
                AddClick(this, new());
                NoteBox.BringIntoView();
                NoteBox.Focus();
                return true;
            case Key.E when active != null:
                Expected.BringIntoView();
                Expected.Focus();
                return true;
            case Key.Enter when AgentButton.IsEnabled:
                AgentClick(this, new());
                return true;
            default: return false;
        }
    }

    private void OnMedia(object sender, RoutedEventArgs e)
    {
        ready = true;
        Fit();
        Go(position, checkpoint: false);
    }
    private void MediaFailed(object sender, ExceptionRoutedEventArgs e)
    {
        playing = false;
        ready = false;
        loop = null;
        Loop.Content = "Loop ±2 s";
        Status.Text = "Preview unavailable. " + App.Describe(e.ErrorException);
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
        Tip.Text = AtMarker() ? "Drag on the video to mark an area. Drawings appear on the PNG." :
            active == null ? "Press M or click Mark to add a note here." : "Press M to add a marker or move the selected one here.";
        Play.Tag = playing ? "\uE769" : "\uE768";
        Play.Content = playing ? "Pause" : "Play";
    }
    private void Go(long t, bool checkpoint = true)
    {
        loop = null;
        Loop.Content = "Loop ±2 s";
        playing = false;
        if (ready)
            Player.Pause();
        Position(t);
        if (ready)
            Player.Position = TimeSpan.FromMilliseconds(position);
        if (checkpoint)
            ScheduleSave();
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
    private void LoopClick(object sender, RoutedEventArgs e)
    {
        if (active == null || !ready || export != null) return;
        if (loop != null) { Go(active.AtMs); return; }
        long playableMs = data.DurationMs;
        if (Player.NaturalDuration.HasTimeSpan)
            playableMs = Math.Min(playableMs, (long)Player.NaturalDuration.TimeSpan.TotalMilliseconds);
        if (active.AtMs >= playableMs)
        {
            Status.Text = "The selected marker is outside playable video.";
            return;
        }
        loop = LoopRange(active.AtMs, playableMs);
        Loop.Content = "Stop loop";
        RestartLoop();
    }
    internal static (long From, long Until) LoopRange(long marker, long playableMs) =>
        (Math.Max(0, marker - 2000), marker + Math.Min(2000, playableMs - marker));

    private void RestartLoop()
    {
        if (loop is not { } range) return;
        Player.Position = TimeSpan.FromMilliseconds(range.From);
        playing = true;
        Player.Play();
        Position(range.From);
    }
    private void OnEnd(object sender, RoutedEventArgs e)
    {
        if (loop != null) RestartLoop();
        else Go(data.DurationMs - 1);
    }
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
        Total.Text = $"Markers   {n} / {data.Markers.Count}";
        AgentButton.IsEnabled = BriefButton.IsEnabled = Export.IsEnabled = n > 0 && export == null;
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
        Expected.Text = m?.Expected ?? "";
        State.SelectedIndex = m == null ? -1 : (int)m.Outcome;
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
        manifestChanged = true;
        ScheduleSave();
        Status.Text = "Editing…";
    }
    private void ScheduleSave()
    {
        if (!restored || (data.NotesOnly && !manifestChanged)) return;
        autosave.Stop();
        autosave.Start();
    }

    private bool Save(bool forceManifest = true)
    {
        autosave.Stop();
        try
        {
            bool saveManifest = forceManifest || manifestChanged;
            if (saveManifest)
            {
                Disk.Save(folder, data);
                manifestChanged = false;
            }
            var checkpoint = resume with { Playhead = position, Selected = active?.Id, Draft = ContextBox.Text };
            try { checkpoint.Save(folder,data); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Status.Text = "Could not save local review settings.";
                return false;
            }
            resume = checkpoint;
            if (saveManifest)
                Status.Text = "Session saved.";
            return true;
        }
        catch (Exception ex) { Status.Text = "Could not save. " + App.Describe(ex); return false; }
    }
    private void NoteChanged(object sender, TextChangedEventArgs e)
    {
        if (!syncing && active != null)
        {
            active.Note = NoteBox.Text;
            Changed();
        }
    }
    private void ExpectedChanged(object sender, TextChangedEventArgs e)
    {
        if (syncing || active == null) return;
        active.Expected = string.IsNullOrWhiteSpace(Expected.Text) ? null : Expected.Text;
        Changed();
    }
    private void OutcomeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (syncing || active == null || State.SelectedIndex < 0) return;
        active.Outcome = (Outcome)State.SelectedIndex;
        Changed();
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
            Status.Text = "Cannot move this marker into a private range.";
            return;
        }
        active.AtMs = position;
        Reload(active);
        Changed();
    }
    private void Remove(object sender, RoutedEventArgs e)
    {
        if (active == null || !Notice.ShowFor(this, "Delete this marker?", $"The marker at {active.Time} and its annotations will be removed. The original video stays intact.", "Delete marker"))
            return;
        data.Markers.Remove(active);
        Reload(data.Markers.MinBy(m => Math.Abs(m.AtMs - position)));
        Changed();
    }
    private void FolderClick(object sender, RoutedEventArgs e) => App.OpenFolder(folder);
    private void FindEvent(object sender, RoutedEventArgs e)
    {
        if (web is not { } events || sources is not { } tracks || data.Protected || export != null) return;
        Go(position);
        var picker = new EventPicker(events,tracks,position) { Owner=this };
        picker.Search.Text = resume.Search;
        if ((uint)resume.EventKind < picker.Kind.Items.Count) picker.Kind.SelectedIndex = resume.EventKind;
        picker.Near.IsChecked = resume.Nearby;
        var source = tracks.ToList().FindIndex(s => s.Code == resume.Track);
        if (source >= 0) picker.Track.SelectedIndex = source + 1;
        void KeepFilters(object sender, RoutedEventArgs e)
        {
            resume = resume with
            {
                Search = picker.Search.Text, EventKind = picker.Kind.SelectedIndex,
                Track = picker.Track.SelectedIndex > 0 ? tracks[picker.Track.SelectedIndex - 1].Code : null,
                Nearby = picker.Near.IsChecked == true
            };
            ScheduleSave();
        }
        picker.Search.TextChanged += KeepFilters;
        picker.Kind.SelectionChanged += KeepFilters;
        picker.Track.SelectionChanged += KeepFilters;
        picker.Near.Checked += KeepFilters;
        picker.Near.Unchecked += KeepFilters;
        bool accepted = picker.ShowDialog() == true;
        if (!accepted || picker.Result is not { } signal) return;
        Go(signal.Ms);
        if (picker.AddMarker) Shortcut(Key.M, ModifierKeys.Control);
        Status.Text = signal.ToString() + " · approximate alignment";
    }
    private void RemoveTraces()
    {
        web = null;
        sources = null;
        diagnosticsLost = 0;
        Signals.Visibility = Visibility.Collapsed;
        Web.Content = "Attach traces";
    }
    internal void Attach(TraceBundle bundle)
    {
        if (data.Protected) throw new InvalidOperationException("Attachments blocked for this protected session.");
        web = bundle.Events;
        sources = bundle.Sources;
        diagnosticsLost = bundle.Dropped;
        Signals.Content = $"Events · {web.Length:N0}";
        Signals.Visibility = Visibility.Visible;
        Web.Content = "Remove traces";
        Status.Text = $"Traces {sources.Count} · reported filtered {bundle.Filtered} · lost {diagnosticsLost}. " +
            (sources.Any(t => t.IsHar) ? "HAR coverage unknown. " : "") + "Use Events (Ctrl+J) to search by time or status.";
    }
    private void WebClick(object sender, RoutedEventArgs e)
    {
        if (web != null)
        {
            RemoveTraces();
            Status.Text = "Traces removed.";
            return;
        }
        var picker = new OpenFileDialog
        {
            Filter = "ClueTape traces and HTTP archives|*.json;*.jsonl;*.har|HTTP archives|*.har",
            Title = "Choose web, HAR and terminal traces for this recording", Multiselect = true
        };
        if (picker.ShowDialog(this) != true) return;
        Go(position);
        try
        {
            var align = new TracksWindow(picker.FileNames,data,position) { Owner = this };
            if (align.ShowDialog() == true && align.Result != null) Attach(align.Result);
        }
        catch (Exception ex) { Status.Text = "Could not load trace. " + App.Describe(ex); }
    }

    private void DeliveryChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) UpdateDelivery();
    }
    private void UpdateDelivery()
    {
        if (data.Protected && Delivery.SelectedIndex != (int)Package.Text) Delivery.SelectedIndex = (int)Package.Text;
        SavedSpeech.Visibility = !data.NotesOnly && captions==null && File.Exists(Path.Combine(folder,SpeechTiming.Filename))
            ? Visibility.Visible : Visibility.Collapsed;
        Delivery.IsEnabled = ShareDraft.IsEnabled = ContextBox.IsEnabled = Sub.IsEnabled = !data.Protected;
        Web.IsEnabled = !data.Protected;
        if (data.Protected)
        {
            ShareDraft.IsChecked = false;
            resume = new(data.Id,0,null,"");
            ContextBox.Clear();
        }
        if (data.Source == "import") Web.ToolTip = "Match a reference event per trace to the video. Imported files have no recording clock.";
        var mode = (Package)Delivery.SelectedIndex;
        ClipOptions.Visibility = mode == Package.Clips ? Visibility.Visible : Visibility.Collapsed;
        // A summary never silently rearms sound, raw events or the original video.
        if (mode != Package.Clips) Sound.IsChecked = false;
        Events.IsEnabled = Full.IsEnabled = Limit == Allowance.Standard;
        if (mode != Package.Clips || !Full.IsEnabled) Full.IsChecked = Events.IsChecked = false;
        Export.Content = mode == Package.Clips ? "Export clips and ZIP" : "Export summary";
        var prefix = Limit switch
        {
            Allowance.Small => "Up to 2,000 characters · 2 PNG · 15 s · 50 events. ",
            Allowance.Medium => "Up to 6,000 characters · 6 PNG · 60 s · 300 events. ",
            _ => ""
        };
        DeliveryHint.Text = prefix + (data.Protected ? "Protected session · only text from markers outside private ranges. Traces, context, SRT and media blocked." : mode switch
        {
            Package.Text => "Text only. Includes notes, coordinates and excerpts from attached traces and SRT. No video, audio or raw logs.",
            Package.Images => "Text and one annotated PNG per marker, up to 1024 px. Check for sensitive content in the images.",
            _ => "Clips, PNGs and index. Overlapping clips can include private details. Check each file before sharing."
        });
    }
    private ExportOptions? Settings(Package mode)
    {
        if (!int.TryParse(Pre.Text, out var before) || !int.TryParse(Post.Text, out var after) ||
            before is < 1 or > 60 || after is < 1 or > 60)
        {
            Status.Text = "Enter whole seconds from 1 to 60.";
            return null;
        }
        bool clips = mode == Package.Clips;
        return new(before, after, clips && Events.IsChecked == true, clips && Sound.IsChecked == true,
            clips && Full.IsChecked == true, captions, ShareDraft.IsChecked == true && !data.NotesOnly ? ContextBox.Text.Trim() : "", web, mode, diagnosticsLost, Limit, sources);
    }
    private void AnalyzeClick(object sender, RoutedEventArgs e)
    {
        if (export != null || !Save() || Settings((Package)Delivery.SelectedIndex) is not { } settings) return;
        Go(position);
        var dialog = new AnalysisWindow(folder, data, position, settings) { Owner = this };
        dialog.ShowDialog();
        ExportLimit.SelectedIndex = (int)dialog.Current;
        if (dialog.RulesChanged)
        {
            if (data.Protected)
            {
                RemoveTraces();
                captions = null;
                Sub.Content = "Attach SRT";
            }
            Reload(active);
            Save();
        }
        UpdateDelivery();
        if (dialog.ContextAddition is { } observation && !data.Protected)
        {
            ContextBox.Text = (ContextBox.Text.Trim() + " " + observation).Trim();
            Status.Text = "Added to the local draft. Check Include context to share it.";
        }
        if (dialog.JumpTo is long ms)
        {
            Go(ms);
            Status.Text = "Check the time, then choose Move marker here or Mark.";
        }
    }
    private void AgentClick(object sender, RoutedEventArgs e)
    {
        if (export != null || !Save() || Settings(Package.Text) is not { } settings) return;
        try
        {
            Go(position);
            var dialog = new AgentWindow(folder, data, settings, active) { Owner = this };
            dialog.ShowDialog();
            ExportLimit.SelectedIndex = (int)dialog.CurrentLimit;
            UpdateDelivery();
        }
        catch (Exception ex) { Status.Text = App.Describe(ex); }
    }
    private void BriefClick(object sender, RoutedEventArgs e)
    {
        if (export != null || Settings(Package.Text) is not { } settings) return;
        try
        {
            Go(position);
            new BriefWindow(data, settings) { Owner = this }.ShowDialog();
        }
        catch (Exception ex) { Status.Text = App.Describe(ex); }
    }
    private void SpeechClick(object sender, RoutedEventArgs e)
    {
        try
        {
            captions = SpeechTiming.Load(folder,data);
            Sub.Content = "Remove SRT";
            UpdateDelivery();
            Status.Text = $"Restored {captions.Count} local phrases. Check them before sharing.";
        }
        catch (Exception ex) { Status.Text = App.Describe(ex); }
    }

    private void SubClick(object sender, RoutedEventArgs e)
    {
        if (captions != null)
        {
            captions = null;
            Sub.Content = "Attach SRT";
            UpdateDelivery();
            Status.Text = "Captions removed.";
            return;
        }
        var picker = new OpenFileDialog { Filter = "UTF-8 captions|*.srt" };
        if (picker.ShowDialog(this) != true)
            return;
        try
        {
            if (new FileInfo(picker.FileName).Length > 8 * 1024 * 1024)
                throw new InvalidDataException("Captions must be 8 MB or smaller.");
            captions = Captions.Read(File.ReadAllText(picker.FileName));
            Sub.Content = "Remove SRT";
            UpdateDelivery();
            Status.Text = $"SRT attached · {captions.Count} cues included where they overlap clips.";
        }
        catch (Exception ex) { Status.Text = App.Describe(ex); }
    }
    private void CancelClick(object sender, RoutedEventArgs e)
    {
        export?.Cancel();
        Status.Text = "Canceling…";
    }
    private async void ExportClick(object sender, RoutedEventArgs e)
    {
        if (export != null || !Save())
            return;
        if (Settings((Package)Delivery.SelectedIndex) is not { } settings) return;
        if (settings.CopyFullVideo && !Notice.ShowFor(this, "Include the entire video?", "The full original includes audio and unmarked intervals, even when you exclude individual markers or turn off clip audio.", "Include full video"))
            return;
        Go(position);
        export = new();
        Work.IsEnabled = Options.IsEnabled = Export.IsEnabled = BriefButton.IsEnabled = AgentButton.IsEnabled = Signals.IsEnabled = Analyze.IsEnabled = Web.IsEnabled = false;
        Cancel.Visibility = Visibility.Visible;
        var operation = export;
        try
        {
            var progress = new Progress<string>(s => { if (export == operation) Status.Text = s; });
            var path = Path.Combine(folder, Disk.Video);
            IMediaWriter renderer = settings.Package == Package.Clips && External.IsChecked == true ?
                new FfmpegWriter(App.Ffmpeg ?? "", path, MediaWriter.Annotate) :
                new MediaWriter(path);
            var dest = await Exporter.RunAsync(folder, data, renderer, settings, progress, export.Token);
            Status.Text = "Export complete   ·   " + Path.GetFileName(dest);
            App.OpenFolder(dest);
        }
        catch (OperationCanceledException) { Status.Text = "Export canceled. Your session is intact."; }
        catch (Exception ex) { Status.Text = "Export failed. " + App.Describe(ex); }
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
