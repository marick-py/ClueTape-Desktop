namespace ClueTape.Desktop;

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
