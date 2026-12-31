using System.Globalization;
using System.Text.Json;
using System.Windows.Input;

namespace ClueTape.Desktop;

internal partial class LibraryWindow : Window
{
    internal sealed record Entry(string Folder, string Name, string Source, string Details, string State, bool CanOpen)
    {
        public string Icon => Source switch { "Screen" => "\uE7F4", "Imported MP4" => "\uE8B2", _ => "\uE737" };
        public override string ToString() => $"{Name} · {Source} · {Details} · {State}";
    }

    private const int PageSize = 24;
    private readonly string root;
    private readonly List<Entry> loaded = [];
    private readonly CancellationTokenSource stop = new();
    private string[]? folders;
    private bool busy;
    internal string? SelectedFolder => (Sessions.SelectedItem as Entry)?.Folder;

    internal LibraryWindow(string root)
    {
        this.root = root;
        InitializeComponent();
        Search.TextChanged += Filter;
        Height = Math.Min(Height,SystemParameters.WorkArea.Height);
        Width = Math.Min(Width,SystemParameters.WorkArea.Width);
        Loaded += async (_, _) => { Search.Focus(); await LoadMore(); };
        Closed += (_, _) => { stop.Cancel(); stop.Dispose(); };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.F || Keyboard.Modifiers != ModifierKeys.Control) return;
            Search.Focus();
            Search.SelectAll();
            e.Handled = true;
        };
    }

    private static Entry Read(string folder)
    {
        var key = Path.GetFileName(folder);
        var date = key.Length >= 18 && DateTime.TryParseExact(key.AsSpan(3,15), "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var created) ? created.ToString("yyyy-MM-dd  HH:mm:ss", CultureInfo.InvariantCulture) : key;
        Entry Unavailable(string reason) => new(folder, key, "Session", date, reason, false);
        try
        {
            var info = new FileInfo(Path.Combine(folder,Disk.Manifest));
            if (!info.Exists) return Unavailable("No manifest");
            if ((info.Attributes & (FileAttributes.Offline | FileAttributes.ReparsePoint)) != 0)
                return Unavailable("Open manually");
            if (info.Length > 2 * 1024 * 1024)
                return new(folder, key, "Session", date, "Large manifest", true);
            // Inspect only this page of local manifests. Do not retain notes, load
            // the MP4, enumerate exports or read the input and diagnostic logs.
            var session = Disk.Load(folder);
            var source = session.Source switch { "monitor" => "Screen", "import" => "Imported MP4", _ => "Window" };
            var label = string.IsNullOrWhiteSpace(session.LocalName) ? source : session.LocalName.ReplaceLineEndings(" ");
            int count = session.Markers.Count;
            string detail = $"{date}   ·   {TimeText.Format(session.DurationMs)[..^4]}   ·   {count} {(count == 1 ? "marker" : "markers")}";
            string state = session.PendingVideo || !File.Exists(Path.Combine(folder,Disk.Video)) ? "Check video" :
                session.Protected ? "Private ranges" : session.Recovered ? "Recovered part" : "";
            return new(folder,label,source,detail,state,true);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            return Unavailable("Check folder");
        }
    }

    private async Task LoadMore()
    {
        if (busy) return;
        busy = true;
        var token = stop.Token;
        More.IsEnabled = false;
        Status.Text = "Reading local sessions…";
        try
        {
            var start = loaded.Count;
            var rows = await Task.Run(() =>
            {
                folders ??= !Directory.Exists(root) ? [] : Directory.EnumerateDirectories(root, "RK-*",
                    new EnumerationOptions { AttributesToSkip = FileAttributes.Offline | FileAttributes.ReparsePoint })
                    .OrderDescending(StringComparer.OrdinalIgnoreCase).ToArray();
                return folders.Skip(start).Take(PageSize).Select(path =>
                {
                    token.ThrowIfCancellationRequested();
                    return Read(path);
                }).ToArray();
            }, token);
            if (token.IsCancellationRequested) return;
            loaded.AddRange(rows);
            More.Visibility = loaded.Count < folders!.Length ? Visibility.Visible : Visibility.Collapsed;
            Filter(this,new());
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status.Text = "Could not read the library. Try opening its folder.";
        }
        finally { busy = false; More.IsEnabled = true; }
    }

    private void Filter(object sender, RoutedEventArgs e)
    {
        if (Sessions == null) return;
        var query = Search.Text.Trim();
        var keep = Sessions.SelectedItem as Entry;
        var rows = loaded.Where(row => (Kind.SelectedIndex switch
        {
            1 => row.Source == "Window", 2 => row.Source == "Screen", 3 => row.Source == "Imported MP4",
            4 => row.State.Length > 0, _ => true
        }) && (query.Length == 0 || row.ToString().Contains(query,StringComparison.OrdinalIgnoreCase) ||
            Path.GetFileName(row.Folder).Contains(query, StringComparison.OrdinalIgnoreCase))).ToArray();
        Sessions.ItemsSource = rows;
        Sessions.SelectedItem = keep != null && rows.Contains(keep) ? keep : rows.FirstOrDefault();
        SessionChanged(this,new());
        Empty.Visibility = rows.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Empty.Text = loaded.Count == 0 ? "Your recordings and imported videos will appear here." :
            "No match in the loaded sessions. Clear the filters or load older sessions.";
        Status.Text = $"{rows.Length} shown   ·   {loaded.Count} of {folders?.Length ?? 0} loaded";
    }
    private void SessionChanged(object sender, RoutedEventArgs e)
    {
        Open.IsEnabled = Sessions.SelectedItem is Entry { CanOpen:true };
        Browse.IsEnabled = SelectedFolder != null;
    }
    private void OpenClick(object sender, RoutedEventArgs e)
    {
        if (Open.IsEnabled) DialogResult = true;
    }
    private void DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject hit && ItemsControl.ContainerFromElement(Sessions,hit) is ListBoxItem)
            OpenClick(sender,e);
    }
    private async void MoreClick(object sender, RoutedEventArgs e) => await LoadMore();
    private void FolderClick(object sender, RoutedEventArgs e)
    {
        if (ReferenceEquals(sender, Browse))
        {
            if (SelectedFolder is { } folder && Directory.Exists(folder)) App.OpenFolder(folder);
            else Status.Text = "Session folder unavailable.";
        }
        else App.OpenFolder(root);
    }
}
