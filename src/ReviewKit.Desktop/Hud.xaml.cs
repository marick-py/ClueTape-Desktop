using System.Windows.Input;

namespace ReviewKit.Desktop;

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
internal sealed class TextPrompt : Window
{
    internal string? Answer
    {
        get; private set;
    }
    internal TextPrompt()
    {
        Title = "Nuova nota  ·  ReviewKit";
        Topmost = true;
        Width = 440;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Style = (Style)FindResource("Shell");
        var panel = new StackPanel { Margin = new Thickness(18) };
        var note = new TextBox { Height = 108, AcceptsReturn = true, MaxLength = 5000, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var ok = new Button { Content = "Salva nota    Ctrl + Invio", Margin = new Thickness(0, 12, 0, 0), Style = (Style)FindResource("Action") };
        void Save()
        {
            Answer = note.Text.Trim();
            Close();
        }
        ok.Click += (_, _) => Save();
        panel.Children.Add(note);
        panel.Children.Add(ok);
        Content = panel;
        SourceInitialized += (_, _) => Native.Exclude(this);
        Loaded += (_, _) => note.Focus();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                Close();
            else if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
                Save();
        };
    }
}
