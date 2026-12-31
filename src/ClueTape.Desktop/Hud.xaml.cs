using System.Windows.Input;

namespace ClueTape.Desktop;

public partial class Hud : Window
{
    private readonly Action<Command> command;
    private bool canClose;
    internal bool Excluded
    {
        get; private set;
    }
    internal Hud(Action<Command> command)
    {
        this.command = command;
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width - 16);
        Top = SystemParameters.WorkArea.Top + 12;
        Left = Math.Max(0, SystemParameters.WorkArea.Right - Width - 18);
        SourceInitialized += (_, _) => Excluded = Native.Exclude(this);
        Closing += (_, e) => { if (!canClose) { e.Cancel = true; Dispatcher.InvokeAsync(() => command(Command.Stop)); } };
    }
    internal void SetShortcuts(Func<Command,string?> registeredKey)
    {
        bool any = false;
        foreach (var button in Controls.Children.OfType<Button>())
        {
            var key = registeredKey(Enum.Parse<Command>((string)button.Tag));
            button.CommandParameter = key;
            System.Windows.Automation.AutomationProperties.SetAcceleratorKey(button, key == null ? "" : "Ctrl+Alt+" + key);
            any |= key != null;
        }
        Modifiers.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
    }

    internal void SetAudio(bool mic, bool pc)
    {
        AudioSource.Text = mic ? (pc ? "Mic" : "Microphone") : pc ? "" : "No audio";
        AudioMeter.Visibility = mic ? Visibility.Visible : Visibility.Collapsed;
        PcSource.Visibility = PcMeter.Visibility = pc ? Visibility.Visible : Visibility.Collapsed;
        PcSource.Text = mic ? "PC" : "PC audio";
    }

    internal void ShowLevels(float? mic, float? pc)
    {
        if (AudioMeter.IsVisible)
        {
            AudioMeter.Value = mic ?? 0;
            if (mic == null) { AudioMeter.Visibility = Visibility.Collapsed; AudioSource.Text = "Mic · no meter"; }
        }
        if (PcMeter.IsVisible)
        {
            PcMeter.Value = pc ?? 0;
            if (pc == null) { PcMeter.Visibility = Visibility.Collapsed; PcSource.Text = "PC · no meter"; }
        }
    }

    private string? folder;
    private long observed, lastChange, sampleTime, sampleFrames;
    private bool sparse;
    internal void FrameStatus(long frames, long now, int fps)
    {
        if (frames == 0) return;
        if (frames != observed)
        {
            if (observed == 0 || now - lastChange >= 8000)
            {
                sampleTime = now;
                sampleFrames = frames;
                sparse = false;
            }
            observed = frames;
            lastChange = now;
        }
        if (now - sampleTime >= 8000)
        {
            sparse = Session.SparseUpdates(frames - sampleFrames, now - sampleTime, fps);
            sampleTime = now;
            sampleFrames = frames;
        }
        bool stalled = now - lastChange >= 8000;
        if (stalled || sparse)
            Quiet.Text = stalled ? "No new frames for 8 seconds. If the scene is moving, stop and check the recording."
                : "Few video updates. If the scene is moving, check the recording and try a lower frame rate.";
        Quiet.Visibility = stalled || sparse ? Visibility.Visible : Visibility.Collapsed;
    }

    internal void Progress(long frames, long? bytes, int saved, long? free, int threshold, long minutes, bool saving)
    {
        string written = bytes is long size ? $"{size / 1e6:0.##} MB on disk" : "File size unknown";
        ProgressLine.Text = $"{frames:N0} updates  ·  {written}  ·  {saved} markers saved";
        if (!saving && free != null) ProgressLine.Text += $"  ·  ~{minutes:N0} min to reserve";
        ProgressLine.Visibility = Visibility.Visible;
        bool low = !saving && free <= threshold * 1_000_000L;
        SpaceWarning.Text = low ? $"Low space · {free / 1e6:0} MB left. Stop soon to keep room for saving." : "";
        SpaceWarning.Visibility = low ? Visibility.Visible : Visibility.Collapsed;
    }

    internal void Saving()
    {
        Phase.Text = "SAVING";
        Modifiers.Visibility = Quiet.Visibility = AudioLevels.Visibility = Controls.Visibility = Visibility.Collapsed;
        Feedback.Text = "Shortcuts released · finishing video…";
        SpaceWarning.Visibility = Visibility.Collapsed;
        Show();
    }
    internal void SlowSave(string dir, bool allowExit)
    {
        folder = dir;
        Recovery.Visibility = Visibility.Visible;
        if (allowExit) Exit.Visibility = Visibility.Visible;
        Warn("Windows is still saving. You can minimize this window. If the video fails, reopen session.json to recover the saved markers.");
    }
    private void OpenFiles(object sender, RoutedEventArgs e)
    {
        if (folder != null) App.OpenFolder(folder);
    }
    private void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void ExitClick(object sender, RoutedEventArgs e)
    {
        if (Notice.ShowFor(this, "Exit while saving?", "Windows has not finished saving. Exiting now may leave an unusable MP4. " +
            "Already saved markers stay in the session folder.", "Exit ClueTape") && IsVisible)
            Application.Current.Shutdown(1);
    }
    internal void Dismiss()
    {
        canClose = true;
        Close();
    }
    internal void Warn(string message)
    {
        Warnings.Text = message;
        Warnings.Visibility = Visibility.Visible;
    }
    private void Pick(object sender, RoutedEventArgs e) => command(Enum.Parse<Command>((string)((Button)sender).Tag));
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var source = System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(this).Handle);
        source?.AddHook(KeepTargetActive);
    }
    private static nint KeepTargetActive(nint hwnd, int message, nint w, nint l, ref bool handled)
    {
        if (message != 0x0021) return 0; // WM_MOUSEACTIVATE
        handled = true;
        return 3; // MA_NOACTIVATE
    }
    private void DragBar(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }
}

internal sealed partial class TextPrompt : Window
{
    internal string? Answer { get; private set; }

    internal TextPrompt(long ms)
    {
        InitializeComponent();
        Timestamp.Text = TimeText.Format(ms);
        Note.TextChanged += (_, _) =>
        {
            Commit.IsEnabled = !string.IsNullOrWhiteSpace(Note.Text);
            Count.Text = Note.Text.Length >= Note.MaxLength - 250
                ? $"{Note.MaxLength - Note.Text.Length} characters left" : "Ctrl + Enter to save";
        };
        Commit.Click += (_, _) => Save();
        Discard.Click += (_, _) => Close();
        SourceInitialized += (_, _) => Native.Exclude(this);
        Loaded += (_, _) => Note.Focus();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { e.Handled = true; Close(); }
            else if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                Save();
            }
        };
    }

    private void Save()
    {
        if (!Commit.IsEnabled) return;
        Answer = Note.Text.Trim();
        Close();
    }
}
