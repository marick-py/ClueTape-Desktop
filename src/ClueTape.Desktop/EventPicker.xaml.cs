using System.Windows.Input;

namespace ClueTape.Desktop;

internal partial class EventPicker : Window
{
    // Only the visible rows need formatted text until someone searches.
    private sealed class Row(WebEvent item, string code, long? origin)
    {
        public WebEvent Event => item;
        public string Code => code;
        public bool Request => item.Kind is "http" or "xhr" or "fetch";
        public bool Action => item.Kind is "click" or "route" or "mark";
        public string Level => item.Severity switch
        {
            >= 2 => "Error", 1 => "Warning", _ => Action ? "Action" : Request ? "Request" : "Info"
        };
        public string Time => origin.HasValue ? LocalTime(item,origin.Value) : TimeText.Format(item.Ms);
        public string Description => item.Detail;
        private string? text;
        public string Text => text ??= $"{Time}   {Code} · {Level} · {Description}";
        public override string ToString() => Text;
    }

    private readonly Row[] rows;
    private readonly long cursor;
    private readonly IReadOnlyList<TraceInfo> sources;
    private readonly bool aligning;
    internal WebEvent? Result { get; private set; }
    internal bool AddMarker { get; private set; }

    internal static string LocalTime(WebEvent item, long origin) =>
        DateTimeOffset.FromUnixTimeMilliseconds(item.Ms + origin).ToLocalTime().ToString("HH:mm:ss.fff");

    internal EventPicker(WebEvent[] events, IReadOnlyList<TraceInfo> sources, long cursor, long? origin = null)
    {
        this.sources = sources;
        this.cursor = origin.HasValue ? cursor - sources[0].ShiftMs : cursor;
        aligning = origin.HasValue;
        rows = events.Select(e => new Row(e,e.Track ?? sources[0].Code,origin)).ToArray();
        InitializeComponent();
        Height = Math.Min(Height,SystemParameters.WorkArea.Height);
        Width = Math.Min(Width,SystemParameters.WorkArea.Width);
        Clock.Text = "Playhead " + TimeText.Format(cursor);
        if (aligning)
        {
            Title = "ClueTape  ·  Reference event";
            Heading.Text = "Choose a reference event";
            Hint.Text = "Times are local, before adjustment. Match an event that happens at the current video position.";
            Near.Visibility = Mark.Visibility = Visibility.Collapsed;
            Confirm.Content = "Match to playhead";
        }
        Track.Items.Add("All sources");
        foreach (var source in sources)
            Track.Items.Add(source.Code + " · " + (source.IsHar ? "HAR" : source.Code.StartsWith('T') ? "Terminal" : "Browser"));
        Track.SelectedIndex = 0;
        if (sources.Count < 2) Track.Visibility = Visibility.Collapsed;
        Search.TextChanged += Filter;
        Track.SelectionChanged += Filter;
        Kind.SelectionChanged += Filter;
        Near.Click += Filter;
        Events.SelectionChanged += (_,_) => Changed();
        Events.MouseDoubleClick += (_,e) =>
        {
            if (e.OriginalSource is DependencyObject target && ItemsControl.ContainerFromElement(Events,target) is ListBoxItem)
                Pick(Confirm,e);
        };
        Loaded += (_,_) => { Filter(this,new()); Search.Focus(); };
        PreviewKeyDown += (_,e) =>
        {
            if (e.Key != Key.F || Keyboard.Modifiers != ModifierKeys.Control) return;
            Search.Focus();
            Search.SelectAll();
            e.Handled = true;
        };
    }

    private void Filter(object sender, RoutedEventArgs args)
    {
        var query = Search.Text.Trim();
        string? code = Track.SelectedIndex > 0 ? sources[Track.SelectedIndex - 1].Code : null;
        bool near = Near.IsChecked == true;
        int kind = Kind.SelectedIndex;
        var keep = Events.SelectedItem as Row;
        var selected = rows.Where(r => (code == null || r.Code == code) && (!near || Math.Abs(r.Event.Ms - cursor) <= 5000) &&
            (kind switch
            {
                1 => r.Event.Severity >= 2, 2 => r.Event.Severity == 1, 3 => r.Request,
                4 => r.Request && r.Event.DurationMs >= 800, 5 => r.Action, _ => true
            }) && (query.Length == 0 || r.Text.Contains(query,StringComparison.OrdinalIgnoreCase))).ToArray();
        Events.ItemsSource = selected;
        Events.SelectedItem = keep != null && selected.Contains(keep) ? keep :
            selected.MinBy(r => Math.Abs(r.Event.Ms - cursor));
        if (Events.SelectedItem != null) Events.ScrollIntoView(Events.SelectedItem);
        Count.Text = $"{selected.Length:N0} of {rows.Length:N0} events   ·   {selected.Count(r => r.Event.Severity >= 2):N0} errors";
        if (kind == 4) Count.Text += "   ·   at least 800 ms";
        Empty.Visibility = selected.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Changed();
    }

    private void Changed()
    {
        var row = Events.SelectedItem as Row;
        Confirm.IsEnabled = Mark.IsEnabled = row != null;
        Selection.Text = row?.Time ?? "";
        Coverage.Text = row == null ? "" : aligning ? "Times shown before synchronization. " + sources[0].Level :
            sources.FirstOrDefault(t => t.Code == row.Code)?.Summary ?? row.Code;
    }

    private void Pick(object sender, RoutedEventArgs e)
    {
        if (Events.SelectedItem is not Row row) return;
        Result = row.Event;
        AddMarker = sender == Mark;
        DialogResult = true;
    }
}
