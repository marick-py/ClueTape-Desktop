namespace ReviewKit.Desktop;

public partial class Guide : Window
{
    private readonly string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, ".."));
    internal string Sample => Path.Combine(root, "samples", "test-pattern.mp4");

    internal Guide()
    {
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Demo.IsEnabled = File.Exists(Sample);
        Tools.IsEnabled = Directory.Exists(Path.Combine(root, "tools"));
    }

    private void DemoClick(object sender, RoutedEventArgs e) => DialogResult = true;
    private void ToolsClick(object sender, RoutedEventArgs e) => App.OpenFolder(root);
}
