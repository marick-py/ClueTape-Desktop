namespace ClueTape.Desktop;

public partial class Guide : Window
{
    private readonly string root;
    internal string Sample => Path.Combine(root, "samples", "test-pattern.mp4");

    internal Guide(string? folder = null)
    {
        root = folder ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, ".."));
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Demo.IsEnabled = File.Exists(Sample);
        Loaded += (_, _) => { if (Demo.IsEnabled) Demo.Focus(); };
        Tools.IsEnabled = Directory.Exists(Path.Combine(root, "tools"));
    }

    private void DemoClick(object sender, RoutedEventArgs e) => DialogResult = true;
    private void ToolsClick(object sender, RoutedEventArgs e) => App.OpenFolder(root);
}
