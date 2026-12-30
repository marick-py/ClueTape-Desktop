namespace ClueTape.Desktop;

internal partial class MarkerPicker : Window
{
    private sealed record Choice(string Id, string Time, string Type, string Caption, string Expected, Segment Clip)
    {
        public override string ToString() => $"{Id} · {Time} · {Type} · {Caption}";
    }

    private readonly Choice[] choices;
    private readonly HashSet<string> picked;
    private bool filtering;
    private readonly string? video;
    private MediaWriter? reader;
    private readonly SemaphoreSlim decode = new(1,1);
    internal string[] Selected => choices.Where(c => picked.Contains(c.Id)).Select(c => c.Id).ToArray();

    internal MarkerPicker(Segment[] clips, IReadOnlyList<string>? current, IReadOnlyList<string> masks, string? video = null)
    {
        this.video = masks.Count == 0 ? video : null;
        string Mask(string text)
        {
            foreach (var mask in masks) text = text.Replace(mask, "[hidden]", StringComparison.OrdinalIgnoreCase);
            return text;
        }
        choices = clips.Select(clip =>
        {
            var m = clip.Marker;
            var expected = Mask(m.Expected ?? "");
            var caption = string.IsNullOrWhiteSpace(m.Note) ? expected : Mask(m.Note);
            if (string.IsNullOrWhiteSpace(caption)) caption = "No note";
            return new Choice(clip.Id, m.Time, TimeText.Title(m.Kind), caption.ReplaceLineEndings(" "), expected, clip);
        }).ToArray();
        picked = (current ?? choices.Select(c => c.Id).ToArray()).ToHashSet(StringComparer.Ordinal);
        InitializeComponent();
        if (this.video == null) Frames.Visibility = Visibility.Collapsed;
        Frames.Unchecked += (_, _) => reader = null;
        Closed += (_, _) => Frames.IsChecked = false;
        Search.TextChanged += FilterChanged;
        Height = Math.Min(Height,SystemParameters.WorkArea.Height);
        Kind.ItemsSource = Enum.GetValues<Category>().Select(TimeText.Title).Prepend("All types").ToArray();
        Kind.SelectedIndex = 0;
        Loaded += (_, _) => Search.Focus();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != System.Windows.Input.Key.F || System.Windows.Input.Keyboard.Modifiers != System.Windows.Input.ModifierKeys.Control) return;
            Search.Focus();
            Search.SelectAll();
            e.Handled = true;
        };
    }

    private void ReleasePreview(object sender, RoutedEventArgs? e)
    {
        var image = (Image)sender;
        (image.Tag as CancellationTokenSource)?.Cancel();
        image.Tag = image.Source = null;
        image.ToolTip = null;
    }

    // Only decode realized rows on explicit request. Cancel queued or stale rows on a scroll or filter.
    private async void PreviewChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var image = (Image)sender;
        ReleasePreview(image, null);
        if (video == null || !image.IsVisible || Frames.IsChecked != true || image.DataContext is not Choice row) return;
        using var request = new CancellationTokenSource();
        image.Tag = request;
        try
        {
            await Task.Delay(100, request.Token);
            await decode.WaitAsync(request.Token);
            try
            {
                reader ??= new MediaWriter(video);
                var frame = await reader.Picture(row.Clip, 224, null, request.Token);
                if (!request.IsCancellationRequested) image.Source = frame;
            }
            finally { decode.Release(); }
        }
        catch (Exception)
        {
            if (!request.IsCancellationRequested) image.ToolTip = "Preview unavailable. Use the time and note to choose this marker.";
        }
        finally { if (image.Tag == request) image.Tag = null; }
    }

    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (Options == null || Kind.SelectedIndex < 0) return;
        var query = Search.Text.Trim();
        bool Match(string field) => field.Contains(query, StringComparison.OrdinalIgnoreCase);
        var visible = choices.Where(c => (Kind.SelectedIndex == 0 || c.Type == (string)Kind.SelectedItem)
            && (Match(c.Id) || Match(c.Caption) || Match(c.Expected) || Match(c.Time))).ToArray();
        filtering = true;
        try
        {
            Options.ItemsSource = visible;
            foreach (var choice in visible)
                if (picked.Contains(choice.Id)) Options.SelectedItems.Add(choice);
        }
        finally { filtering = false; }
        Empty.Visibility = visible.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Shown.Text = $"{visible.Length} shown";
        CountPicked();
    }

    private void ScopeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (filtering) return;
        foreach (Choice c in e.RemovedItems) picked.Remove(c.Id);
        foreach (Choice c in e.AddedItems) picked.Add(c.Id);
        CountPicked();
    }
    private void CountPicked()
    {
        Apply.IsEnabled = picked.Count > 0;
        Summary.Text = $"{picked.Count} of {choices.Length} selected";
    }
    private void SelectClick(object sender, RoutedEventArgs e) => Options.SelectAll();
    private void ClearClick(object sender, RoutedEventArgs e) => Options.UnselectAll();
    private void ApplyClick(object sender, RoutedEventArgs e) => DialogResult = true;
}
