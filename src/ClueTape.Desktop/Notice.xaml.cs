namespace ClueTape.Desktop;

internal sealed class Preparation : IDisposable
{
    private readonly Notice window;
    private bool done;
    internal TextBlock Detail => window.Detail;
    internal Preparation(Window owner, CancellationTokenSource stop, string message)
    {
        window = new Notice("Local processing",message) { Owner=owner };
        window.Dismiss.IsCancel = false;
        window.Dismiss.Content = "Cancel";
        window.Dismiss.Click += (_,_) => window.Close();
        window.Closing += (_, e) =>
        {
            if (done) return;
            e.Cancel = true;
            window.Dismiss.IsEnabled = false;
            window.Detail.Text = "Canceling…";
            stop.Cancel();
        };
        owner.IsEnabled = false;
        window.Show();
    }
    public void Dispose()
    {
        done = true;
        window.Owner.IsEnabled = true;
        window.Close();
    }
}

internal partial class Notice : Window
{
    internal Notice(string heading, string detail, string? action = null)
    {
        InitializeComponent();
        Heading.Text = heading;
        Detail.Text = detail;
        Title = "ClueTape  ·  " + heading;
        System.Windows.Automation.AutomationProperties.SetHelpText(this, detail);
        if (action == null)
        {
            Dismiss.Content = "Close";
            Dismiss.Margin = default;
            Proceed.Visibility = Visibility.Collapsed;
        }
        else Proceed.Content = action;
        Loaded += (_, _) => Dismiss.Focus();
    }

    private void ProceedClick(object sender, RoutedEventArgs e) => DialogResult = true;

    internal static bool ShowFor(Window? owner, string heading, string detail, string? action = null)
    {
        var notice = new Notice(heading, detail, action);
        if (owner?.IsVisible == true) notice.Owner = owner;
        else notice.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        return notice.ShowDialog() == true;
    }
}
