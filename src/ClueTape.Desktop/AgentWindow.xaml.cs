using System.Windows.Input;

namespace ClueTape.Desktop;

public partial class AgentWindow : Window
{
    private readonly string folder;
    internal Action<string> CopyText { get; set; } = Clipboard.SetText;
    private readonly Session data;
    private readonly ExportOptions inputs;
    private readonly Segment[] clips;
    private readonly int currentMarker;
    private string[]? customSelection;
    private Revision? basis;
    private ClickMap? clicks;
    private long[]? frameTimes;
    private AgentPack? pack;
    private (int Bytes, Delivery Size)? previous;
    private bool PairMode => Media.SelectedIndex == (int)AgentMedia.Pair;
    private string? currentPage;
    private readonly List<string> hidden = [];
    private const string ChatPage = "Chat message · copy only";
    internal Allowance CurrentLimit => (Allowance)Budget.SelectedIndex;
    private bool ready, customSignals;
    private CancellationTokenSource? refresh, writing, showing;
    internal AgentWindow(string folder, Session session, ExportOptions settings, Marker? current = null)
    {
        this.folder = folder;
        data = session;
        inputs = settings;
        clips = Timeline.Plan(data, inputs.Before, inputs.After);
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Scope.Items.Add($"All included · {clips.Length}");
        foreach (var clip in clips)
            Scope.Items.Add($"{clip.Id} · {TimeText.Title(clip.Marker.Kind)} · {clip.Marker.Time}");
        currentMarker = Array.FindIndex(clips, c => c.Marker == current) + 1;
        if (clips.Length > 1 && currentMarker > 0) JustThis.Visibility = Visibility.Visible;
        if (clips.Length == 1) Choose.Visibility = Visibility.Collapsed;
        Scope.SelectedIndex = 0;
        Media.IsEnabled = !data.NotesOnly;
        Signals.IsEnabled = !data.NotesOnly && inputs.Web?.Count > 0;
        Sources.Text = data.PendingVideo ? "Video not verified. Only saved markers, times, results and coordinates are available." :
            data.Protected ? "Protected session. Only notes, results and coordinates outside private ranges." :
            Signals.IsEnabled ? $"{inputs.Web!.Count:N0} events in attached traces." :
            data.Source == "import" ? "Imported MP4. Attach traces manually in the editor." : "No traces attached in the editor.";
        Context.IsChecked = Context.IsEnabled = !data.NotesOnly && !string.IsNullOrWhiteSpace(inputs.Context);
        Speech.IsChecked = Speech.IsEnabled = !data.NotesOnly && inputs.Captions?.Count > 0;
        Mouse.IsEnabled = !data.NotesOnly && data.Pointer && !data.MouseUnavailable && File.Exists(Path.Combine(folder, Disk.Log));
        if (!Mouse.IsEnabled) Mouse.ToolTip = "Requires click logging and a session without private ranges.";
        ToolTipService.SetShowOnDisabled(Mouse, true);
        Budget.SelectedIndex = (int)inputs.Allowance;
        Level.SelectedIndex = (int)data.FirstRead;
        LoadReference();
        Loaded += (_, _) => { ready = true; Changed(this, new()); };
        Closing += (_, e) =>
        {
            if (writing != null) { e.Cancel = true; writing.Cancel(); }
            else { ready = false; refresh?.Cancel(); ClearPicture(); }
        };
        PreviewKeyDown += (_, e) =>
        {
            if (!e.IsRepeat && CopyShortcut(e.Key, Keyboard.Modifiers)) { e.Handled = true; return; }
            if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                Query.Focus();
                Query.SelectAll();
                e.Handled = true;
            }
            if (e.Key == Key.F3) { FindClick(this,e); e.Handled = true; }
            if (e.Key == Key.Escape && Query.IsKeyboardFocused && Query.Text.Length != 0) return;
            if (e.Key == Key.Escape && !Config.Children.OfType<ComboBox>().Any(c => c.IsDropDownOpen) && !Pages.IsDropDownOpen)
            {
                e.Handled = true;
                Close();
            }
        };
    }

    private void LayoutChanged(object sender, SizeChangedEventArgs e)
    {
        bool compact = e.NewSize.Height < 560;
        Intro.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        Heading.Margin = compact ? new(24,7,24,7) : new(24,18,24,16);
        Footer.Padding = compact ? new(16,7,16,7) : new(24,14,24,14);
    }

    private void LoadReference()
    {
        try
        {
            basis = Revision.Load(folder, data);
            if (basis == null) return;
            Delta.Visibility = Visibility.Visible;
            BaseText.Text = $"Changes only · the recipient has baseline {basis.Code}";
        }
        catch (Exception ex) { Sources.Text += " Baseline ignored. " + App.Describe(ex); }
    }

    private void LevelChanged(object sender, SelectionChangedEventArgs e)
    {
        bool update = ready;
        ready = false;
        if (!customSignals)
            Signals.SelectedIndex = Signals.IsEnabled ? Level.SelectedIndex + 1 : 0;
        LevelHint.Text = Level.SelectedIndex switch
        {
            0 => "Issues first. Up to 2 groups per marker.",
            1 => "More context. Up to 5 groups per marker.",
            _ => "In depth. Up to 10 groups per marker."
        };
        ready = update;
        Changed(sender,e);
    }

    private void JustThisClick(object sender, RoutedEventArgs e) =>
        Scope.SelectedIndex = Scope.SelectedIndex == currentMarker ? 0 : currentMarker;

    private string[]? SelectedIds() => Scope.SelectedIndex switch
    {
        0 => null,
        int i when i >= 1 && i <= clips.Length => [clips[i - 1].Id],
        _ => customSelection ?? []
    };

    private void ChooseClick(object sender, RoutedEventArgs e)
    {
        var picker = new MarkerPicker(clips, SelectedIds(), hidden,
            data.NotesOnly ? null : Path.Combine(folder, Disk.Video)) { Owner = this };
        if (picker.ShowDialog() == true) ApplyScope(picker.Selected);
    }

    internal void ApplyScope(string[] selected)
    {
        if (selected.Length == 0 || writing != null) return;
        var ids = selected.ToHashSet(StringComparer.Ordinal);
        if (clips.Count(c => ids.Contains(c.Id)) != selected.Length)
            throw new InvalidOperationException("The selected markers are unavailable.");
        ready = false;
        if (Scope.Items.Count > clips.Length + 1) Scope.Items.RemoveAt(clips.Length + 1);
        customSelection = null;
        if (selected.Length == clips.Length) Scope.SelectedIndex = 0;
        else if (selected.Length == 1) Scope.SelectedIndex = Array.FindIndex(clips, c => c.Id == selected[0]) + 1;
        else
        {
            customSelection = selected;
            Scope.SelectedIndex = Scope.Items.Add($"Selected · {selected.Length} of {clips.Length}");
        }
        ready = true;
        Changed(Scope, new());
    }

    private AgentOptions Selection() => new((AgentProfile)Level.SelectedIndex, (AgentSignals)Signals.SelectedIndex,
        (AgentMedia)Media.SelectedIndex, (ImageSize.SelectedIndex + 2) * 256, Audio.IsChecked == true,
        Context.IsChecked == true, Speech.IsChecked == true, SelectedIds(),
        (BriefStyle)Purpose.SelectedIndex, Delta.IsChecked == true ? basis : null, hidden.ToArray(), WordTimes.IsChecked == true && WordTimes.IsEnabled, Smart:Smart.IsChecked==true);

    private async void Changed(object sender, RoutedEventArgs e)
    {
        if (!ready || writing != null) return;
        if (ReferenceEquals(sender, Signals)) customSignals = true;
        if (currentMarker > 0)
            JustThis.Content = Scope.SelectedIndex == currentMarker ? "All included" : "Only " + clips[currentMarker - 1].Id;
        WordTimes.Visibility = inputs.Captions?.Any(c=>c.Words?.Length > 0) == true ? Visibility.Visible : Visibility.Collapsed;
        WordTimes.IsEnabled = Speech.IsChecked == true && hidden.Count == 0 && Delta.IsChecked != true &&
            (SelectedIds()?.Length ?? clips.Length) == 1;
        var settings = inputs with { Allowance = CurrentLimit };
        refresh?.Cancel();
        using var source = new CancellationTokenSource();
        refresh = source;
        var token = source.Token;
        ClearPicture();
        See.Visibility = Visibility.Collapsed;
        pack = null;
        Create.IsEnabled = Copy.IsEnabled = false;
        Pages.ItemsSource = null;
        Body.Clear();
        Totals.Text = Difference.Text = "";
        AfterPicture.Visibility = Visibility.Collapsed;
        Bytes.Text = "Calculating…";
        bool video = Media.SelectedIndex == (int)AgentMedia.Clips;
        Audio.Visibility = video ? Visibility.Visible : Visibility.Collapsed;
        if (!video) Audio.IsChecked = false;
        ImageSize.Visibility = !video && Media.SelectedIndex > 0 ? Visibility.Visible : Visibility.Collapsed;
        Media.IsEnabled = !data.NotesOnly && hidden.Count == 0;
        Delta.IsEnabled = Media.SelectedIndex == 0 && Scope.SelectedIndex == 0 && hidden.Count == 0;
        Mask.Visibility = Media.SelectedIndex == 0 && Delta.IsChecked != true ? Visibility.Visible : Visibility.Collapsed;
        Masks.Visibility = hidden.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        MaskInfo.Text = $"Hidden here · {hidden.Count}/12";
        if (!Delta.IsEnabled) Delta.IsChecked = false;
        var limited = CurrentLimit switch { Allowance.Small => "Small limit on. ", Allowance.Medium => "Medium limit on. ", _ => "" };
        Caution.Text = limited + (video ? $"Clips at original resolution · {inputs.Before} s before and {inputs.After} s after. Check for overlapping clips." :
            PairMode ? "Choose one ID with a box. Open its card to preview the same area up to two seconds before and after. No audio or video." :
            Media.SelectedIndex == (int)AgentMedia.Box ? "Inside the first box only, without drawings. Select a card and click View PNG. Markers without boxes get text only." :
            Media.SelectedIndex > 0 ? "Select a card to check its PNG. Identical images are reused." :
            "No images, video or raw logs. Review notes and excerpts before sharing.");
        try
        {
            var choice = Selection();
            bool needsImages = choice.Media == AgentMedia.Important
                ? inputs.Web?.Count > 0 || data.Markers.Any(m=>data.Shared(m) && (m.Kind==Category.Bug || m.Shapes.Count>0))
                : choice.Media != AgentMedia.Text;
            if (needsImages && !data.NotesOnly && data.Fragmented)
            {
                frameTimes ??= await Task.Run(()=>FragmentRecovery.FrameTimes(Path.Combine(folder,Disk.Video),token),token);
                token.ThrowIfCancellationRequested();
                choice = choice with { FrameTimes=frameTimes };
            }
            bool includeClicks = Mouse.IsChecked == true;
            if (includeClicks && clicks == null)
            {
                Message.Text = "Reading the local click log…";
                var loaded = await Task.Run(() => ClickMap.Read(Path.Combine(folder, Disk.Log), data, inputs.Before, inputs.After, token), token);
                token.ThrowIfCancellationRequested();
                clicks = loaded;
            }
            var preview = await Task.Run(() => AgentPack.Prepare(data,settings,choice,includeClicks ? clicks : null,token),token);
            token.ThrowIfCancellationRequested();
            pack = preview;
            Pages.ItemsSource = pack.Chat == null ? pack.Files.Keys.ToArray() : pack.Files.Keys.Prepend(ChatPage).ToArray();
            Pages.SelectedIndex = currentPage != null && Pages.Items.Contains(currentPage) ? Pages.Items.IndexOf(currentPage) : 0;
            Totals.Text = $"Folder · {pack.Count} {(pack.Count == 1 ? "marker" : "markers")} · {pack.Size.Summary}";
            var size = pack.Size;
            int bytes = pack.TextBytes;
            Totals.Text += $" · {bytes:N0} B text";
            if (previous is { } prior)
            {
                Difference.Text = $"Change · {bytes-prior.Bytes:+#,0;-#,0;0} B text  ·  {size.Images-prior.Size.Images:+0;-0;0} PNG  ·  " +
                    $"{(size.Pixels-prior.Size.Pixels)/1e6:+0.###;-0.###;0} MP  ·  {(size.VideoMs-prior.Size.VideoMs)/1000d:+0.###;-0.###;0} s";
            }
            pack.Check();
            previous = (bytes,size);
            Create.IsEnabled = true;
            Message.Text = choice.Since != null ? "Partial update. Keep the baseline available." :
                "Check the preview before copying or sharing.";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested)
            {
                if (pack == null) Bytes.Text = "No preview";
                Message.Text = App.Describe(ex);
            }
        }
        finally { if (refresh == source) refresh = null; }
    }

    private string PageText(string name) => name == ChatPage ? pack!.Chat! : pack!.Files[name];

    private void PageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (pack == null || Pages.SelectedItem is not string key) return;
        ClearPicture();
        var chat = key == ChatPage;
        var primary = (Style)FindResource("Action");
        var secondary = (Style)FindResource(typeof(Button));
        Copy.Style = chat ? primary : secondary;
        Create.Style = chat ? secondary : primary;
        Intro.Text = chat ? "Paste this message into a chat. No folder or attachment required." :
            "Check each card before sharing. Creating a ZIP saves files locally.";
        See.Visibility = pack.PictureFor(key) != null ? Visibility.Visible : Visibility.Collapsed;
        AfterPicture.Visibility = PairMode ? See.Visibility : Visibility.Collapsed;
        currentPage = key;
        var text = PageText(key);
        Body.Text = text;
        Copy.Content = chat ? "Copy for chat" : "Copy page";
        int bytes = System.Text.Encoding.UTF8.GetByteCount(text);
        Bytes.Text = chat ? $"Chat   {bytes:N0} / {pack.ChatLimit:N0} B" :
            key == "REVIEW.md" || key.StartsWith("INDEX-", StringComparison.Ordinal) ?
                $"Index   {bytes:N0} / {pack.PageLimit:N0} B" : $"Page   {bytes:N0} B";
        Body.ScrollToHome();
        Copy.IsEnabled = writing == null;
    }
    private void ClearPicture()
    {
        showing?.Cancel();
        Picture.Source = null;
        Copy.Content = Pages.SelectedItem as string == ChatPage ? "Copy for chat" : "Copy page";
        Picture.Visibility = Visibility.Collapsed;
        Body.Visibility = Visibility.Visible;
        See.Content = PairMode ? "Before" : "View PNG";
        AfterPicture.Content = "After";
    }

    private async void PictureClick(object sender, RoutedEventArgs e)
    {
        var clicked = (Button)sender;
        if (showing != null || clicked.Content as string == "View text") { ClearPicture(); return; }
        ClearPicture();
        if (pack == null || writing != null || Pages.SelectedItem is not string key) return;
        using var source = new CancellationTokenSource();
        showing = source;
        clicked.Content = "Cancel";
        try
        {
            if (pack.PictureFor(key,clicked == AfterPicture) is not { } target) return;
            var maxSide = Media.SelectedIndex == (int)AgentMedia.Clips ? int.MaxValue : Selection().MaxSide;
            var writer = new MediaWriter(Path.Combine(folder, Disk.Video));
            var image = await writer.Picture(target.Clip, maxSide, target.Crop, source.Token);
            source.Token.ThrowIfCancellationRequested();
            Picture.Source = image;
            Picture.Visibility = Visibility.Visible;
            Body.Visibility = Visibility.Collapsed;
            clicked.Content = "View text";
            if (PairMode) Message.Text = $"{(clicked == AfterPicture ? "After" : "Before")} · {TimeText.Format(target.Clip.From+target.Clip.Position)} · first box only";
            Copy.Content = "Copy PNG";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!source.IsCancellationRequested) Message.Text = "Cannot preview PNG. " + App.Describe(ex); }
        finally
        {
            showing = null;
            if (Picture.Source == null) ClearPicture();
        }
    }

    private void MaskClick(object sender, RoutedEventArgs e)
    {
        if (writing != null || Media.SelectedIndex != 0 || Delta.IsChecked == true) return;
        var phrase = Query.Text.Trim();
        if (phrase.Length == 0) { Message.Text = "Type the phrase you want to hide in the search box."; Query.Focus(); return; }
        if (hidden.Count >= 12) { Message.Text = "You can hide up to 12 phrases."; return; }
        if (!hidden.Contains(phrase,StringComparer.OrdinalIgnoreCase)) hidden.Add(phrase);
        Query.Clear();
        Changed(this,e);
    }
    private void ResetMasksClick(object sender, RoutedEventArgs e)
    {
        if (writing != null) return;
        hidden.Clear();
        Changed(this,e);
    }

    private void QueryKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { e.Handled = true; FindClick(sender,e); }
    }

    private void FindClick(object sender, RoutedEventArgs e)
    {
        if (pack == null || Pages.SelectedIndex < 0 || writing != null) return;
        var query = Query.Text.Trim();
        if (query.Length == 0) { Query.Focus(); return; }
        ClearPicture();
        int start = Pages.SelectedIndex;
        for (int i = 0; i <= Pages.Items.Count; i++)
        {
            var name = (string)Pages.Items[(start + i) % Pages.Items.Count];
            int from = i == 0 ? Body.SelectionStart + Body.SelectionLength : 0;
            var page = PageText(name).ReplaceLineEndings();
            int found = page.IndexOf(query, Math.Min(page.Length, from), StringComparison.OrdinalIgnoreCase);
            if (found < 0) continue;
            Pages.SelectedItem = name;
            Body.Select(found, query.Length);
            Body.ScrollToLine(Body.GetLineIndexFromCharacterIndex(found));
            Message.Text = $"Found in {name}. Press Enter or F3 for the next match.";
            return;
        }
        Message.Text = "No match in the text. Images and audio are outside the search.";
    }

    internal bool CopyShortcut(Key key, ModifierKeys modifiers)
    {
        if (key != Key.C || modifiers != (ModifierKeys.Control | ModifierKeys.Shift) || !Copy.IsEnabled) return false;
        CopyClick(this, new());
        return true;
    }

    private void CopyClick(object sender, RoutedEventArgs e)
    {
        if (pack == null || Pages.SelectedItem is not string key) return;
        try
        {
            if (Picture.Source is System.Windows.Media.Imaging.BitmapSource image)
            {
                Clipboard.SetImage(image);
                Message.Text = "Image copied. Paste it into a chat that accepts images.";
                return;
            }
            CopyText(PageText(key));
            Message.Text = key == ChatPage ? "Message copied. Paste it into your chat." : $"{key} copied as text.";
        }
        catch (System.Runtime.InteropServices.COMException) { Message.Text = "Clipboard busy. Try again."; }
    }
    private void DismissClick(object sender, RoutedEventArgs e) => Close();

    private async void CreateClick(object sender, RoutedEventArgs e)
    {
        if (pack == null || writing != null || refresh != null) return;
        ClearPicture();
        var settings = Selection();
        using var source = new CancellationTokenSource();
        writing = source;
        Config.IsEnabled = Budget.IsEnabled = Pages.IsEnabled = See.IsEnabled = AfterPicture.IsEnabled = Mask.IsEnabled = Masks.IsEnabled = Create.IsEnabled = Copy.IsEnabled = false;
        Dismiss.Content = "Cancel";
        try
        {
            var progress = new Progress<string>(s => { if (writing == source) Message.Text = s; });
            var result = await pack.WriteAsync(folder, new MediaWriter(Path.Combine(folder, Disk.Video)), progress, source.Token);
            writing = null;
            Message.Text = "Handoff ready. Nothing has been sent.";
            var share = new ShareWindow(result, folder, data, settings.Style, settings.Since?.Code) { Owner = this };
            share.ShowDialog();
            if (share.Saved) LoadReference();
        }
        catch (OperationCanceledException) { Message.Text = "Canceled. Your session is intact."; }
        catch (Exception ex) { Message.Text = "Handoff failed. " + App.Describe(ex); }
        finally
        {
            writing = null;
            Config.IsEnabled = Budget.IsEnabled = Pages.IsEnabled = See.IsEnabled = AfterPicture.IsEnabled = Mask.IsEnabled = Masks.IsEnabled = Create.IsEnabled = Copy.IsEnabled = true;
            Dismiss.Content = "Close";
        }
    }
}
