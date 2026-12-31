using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ClueTape.Desktop;

internal partial class CaseShare : Window
{
    private const string ChatRequestEntry = "Chat request";
    private const string LocalRequestEntry = "Local request";
    private readonly CaseStore store;
    private readonly List<(ReportCase Case, CheckBox Selection)> cases = [];
    private readonly List<(CaseAsset Item, CheckBox Selection)> attachments = [];
    private CancellationTokenSource? active;
    private CasePackage? preview;
    private CaseDelivery? delivery;
    private (long Bytes, int Images, long Pixels, long MediaMs, int Omitted)? previousSize;
    private string? playbackFile;
    private bool ready;

    internal CaseShare(CaseStore store, AgentProfile profile)
    {
        this.store = store;
        InitializeComponent();
        SourceInitialized += (_, _) => Native.Exclude(this);
        MaxHeight = SystemParameters.WorkArea.Height;
        MaxWidth = SystemParameters.WorkArea.Width;
        ReviewName.Text = string.Join(" · ", new[] { store.Data.Project, store.Data.Name }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
        if (ReviewName.Text.Length == 0) ReviewName.Visibility = Visibility.Collapsed;
        Objective.Text = store.Data.Objective;
        ReplyLanguage.Text = store.Data.Language;
        Instructions.Text = store.Data.Instructions;
        PrivateRanges.Text = string.Join(Environment.NewLine, store.Data.Private.Select(p => $"{p.From}-{p.Until}"));
        Profile.ItemsSource = Enum.GetValues<AgentProfile>();
        Profile.SelectedItem = profile;
        foreach (var reviewCase in store.Data.Cases)
        {
            var selection = new CheckBox { Content = ShortCaseName(reviewCase), IsChecked = reviewCase.Include };
            var group = new StackPanel { Margin = new Thickness(18, 0, 0, 5), IsEnabled = reviewCase.Include };
            Scope.Children.Add(selection);
            Scope.Children.Add(group);
            cases.Add((reviewCase, selection));
            foreach (var item in reviewCase.Items)
            {
                var name = $"@{item.Number} · {item.Kind} · {item.Time:N0} ms";
                if (item.Duration > 0) name += $" · {item.Duration / 1000d:0.##} s";
                if (item.Imported) name+=" · imported";
                if (item.Kind==EvidenceKind.Video && item.HasAudio) name+=" · audio";
                if (item.LocalOnly) name+=" · local only";
                var attach = new CheckBox { Content = name, IsEnabled=!item.LocalOnly, IsChecked = !item.LocalOnly && item.Kind == EvidenceKind.Photo && item.Include };
                group.Children.Add(attach);
                attachments.Add((item, attach));
                attach.Checked += SettingsChanged;
                attach.Unchecked += SettingsChanged;
            }
            selection.Checked += (_, e) => { group.IsEnabled = true; SettingsChanged(selection, e); };
            selection.Unchecked += (_, e) => { group.IsEnabled = false; SettingsChanged(selection, e); };
        }
        ready = true;
        ClearPreview();
        Status.Text = "Choose what the recipient can see, then build a preview.";
    }

    private static TextBlock ShortCaseName(ReportCase reviewCase)
    {
        string title = string.IsNullOrWhiteSpace(reviewCase.Title) ? reviewCase.Kind.ToString() : reviewCase.Title;
        return new TextBlock { Text = $"{reviewCase.Label} · {title}", TextWrapping = TextWrapping.Wrap, ToolTip = title };
    }

    private void ChooseIntent(object sender,SelectionChangedEventArgs e)
    {
        if(!ready || Intention.SelectedIndex<=0)return;
        Objective.Text=(Intention.SelectedIndex-1) switch
        {
            1=>"Review usability and accessibility. Point to the exact evidence and suggest the smallest useful changes",
            2=>"Write reproducible steps with expected and observed behavior, then list missing prerequisites",
            3=>"Check the fix against the reported behavior. Separate verified improvements from possible regressions",
            _=>"Triage issues by impact. Cite each case and its attachments, and distinguish observed behavior from hypotheses"
        };
    }

    private void SettingsChanged(object sender, RoutedEventArgs e)
    {
        if (!ready) return;
        bool hadPreview = preview != null;
        ClearPreview();
        if (hadPreview) Status.Text = "Selections changed. Build a fresh preview to continue.";
    }

    private bool Fresh => preview != null && preview.Revision == store.Data.Revision;

    private void UpdateActions()
    {
        bool idle = active == null;
        Settings.IsEnabled = idle;
        Entries.IsEnabled = idle && Fresh;
        PrepareButton.IsEnabled = idle && cases.Any(row => row.Selection.IsChecked == true);
        SaveButton.IsEnabled = ChatButton.IsEnabled = idle && Fresh;
        LocalButton.IsEnabled = FolderButton.IsEnabled = idle && Fresh && delivery != null;
        StopButton.Visibility = idle ? Visibility.Collapsed : Visibility.Visible;
    }

    private void ClearPreview()
    {
        ClosePlayback();
        ImagePreview.Source = null;
        preview?.Dispose();
        preview = null;
        delivery = null;
        Entries.ItemsSource = null;
        Detail.Visibility = Visibility.Visible;
        ImageScroll.Visibility = MediaPreview.Visibility = Visibility.Collapsed;
        Detail.Text = "";
        Cost.Text = "Preview costs appear here after the package is built.";
        Delta.Text = "";
        UpdateActions();
    }

    private static int Limit(string value, string label)
    {
        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int limit)) return limit;
        throw new InvalidDataException($"{label} must be a whole number of zero or more.");
    }

    private CaseSelection ReadSelection()
    {
        int photos = Limit(Photos.Text.Trim(), "Maximum photos");
        int seconds = Limit(MediaSeconds.Text.Trim(), "Maximum media seconds");
        var ranges = new List<PrivateSpan>();
        foreach (string line in PrivateRanges.Text.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Split('-', StringSplitOptions.TrimEntries) is not [var start, var end] ||
                !long.TryParse(start, NumberStyles.None, CultureInfo.InvariantCulture, out var from) ||
                !long.TryParse(end, NumberStyles.None, CultureInfo.InvariantCulture, out var until) || until <= from)
                throw new InvalidDataException("A private range needs a start and a later end in milliseconds, such as 1000-2500.");
            ranges.Add(new(from, until));
        }
        string objective = Objective.Text.Trim();
        string language = ReplyLanguage.Text.Trim();
        if (objective.Length == 0 || language.Length == 0)
            throw new InvalidDataException("Enter a review objective and a reply language.");

        foreach (var row in cases) row.Case.Include = row.Selection.IsChecked == true;
        foreach (var row in attachments) row.Item.Include = row.Selection.IsChecked == true;
        store.Data.Objective = objective;
        store.Data.Language = language;
        store.Data.Instructions = Instructions.Text.Trim();
        store.Data.Private.Clear();
        store.Data.Private.AddRange(ranges);
        var profile = Profile.SelectedItem is AgentProfile selected ? selected : AgentProfile.Review;
        return new(profile, TextOnly.IsChecked == true, Speech.IsChecked == true, photos, seconds, Diagnostics.IsChecked==true);
    }

    private async void PrepareClick(object sender, RoutedEventArgs e)
    {
        if (active != null) return;
        try
        {
            var options = ReadSelection();
            ClearPreview();
            await Work("Building preview…", async token =>
            {
                preview = await Task.Run(() => CasePackage.Prepare(store, options, CasePhoto.Render, token, MediaWriter.CleanImport), token);
                if (token.IsCancellationRequested)
                {
                    ClearPreview();
                    token.ThrowIfCancellationRequested();
                }
                var size = (preview.TextBytes, preview.Images, preview.Pixels, preview.MediaMs, preview.Omitted);
                Cost.Text = preview.Summary;
                Delta.Text = previousSize is { } p
                    ? $"Since previous preview · {size.TextBytes - p.Bytes:+#,0;-#,0;0} B text · {size.Images - p.Images:+0;-0;0} images · " +
                      $"{(size.Pixels - p.Pixels) / 1e6:+0.00;-0.00;0} MP · {(size.MediaMs - p.MediaMs) / 1000d:+0.##;-0.##;0} s · {size.Omitted - p.Omitted:+0;-0;0} omitted"
                    : "Reading volume measured from the prepared files.";
                previousSize = size;
                Entries.ItemsSource = preview.Files.OrderBy(f => f != "REVIEW.md").ThenBy(f => f, StringComparer.Ordinal).Append(ChatRequestEntry).ToArray();
                Entries.SelectedIndex = 0;
                Status.Text = "Inspect the files and request, then save the package locally.";
            });
        }
        catch (Exception ex) { Status.Text = ex is InvalidDataException ? ex.Message : App.Describe(ex); }
    }

    private async Task Work(string message, Func<CancellationToken, Task> action)
    {
        using var cancel = new CancellationTokenSource();
        active = cancel;
        UpdateActions();
        Status.Text = message;
        try { await action(cancel.Token); }
        catch (OperationCanceledException) { Status.Text = "Operation canceled."; }
        catch (Exception ex) { Status.Text = ex is InvalidDataException ? ex.Message : App.Describe(ex); }
        finally { active = null; UpdateActions(); }
    }

    private async void PublishClick(object sender, RoutedEventArgs e)
    {
        if (active != null || !Fresh || preview is not { } package) return;
        var picker = new OpenFolderDialog { Title = "Choose where to save the folder and ZIP" };
        if (picker.ShowDialog(this) != true) return;
        if (!Fresh)
        {
            ClearPreview();
            Status.Text = "The review changed. Build a new preview.";
            return;
        }
        ClosePlayback();
        int revision = store.Data.Revision;
        await Work("Saving and verifying the folder and ZIP…", async token =>
        {
            delivery = await Task.Run(() => package.Publish(picker.FolderName, revision, token), token);
            if (!Fresh) return;
            string entry = Entries.SelectedItem as string ?? "REVIEW.md";
            Entries.ItemsSource = package.Files.OrderBy(f => f != "REVIEW.md").ThenBy(f => f, StringComparer.Ordinal)
                .Concat([ChatRequestEntry, LocalRequestEntry]).ToArray();
            Entries.SelectedItem = entry;
            Status.Text = $"Verified folder and ZIP saved in {Path.GetDirectoryName(delivery.Folder)}";
        });
    }

    private string Request(bool local)
    {
        string evidence = local && delivery != null
            ? $"Read only the exported review folder \"{delivery.Folder}\". "
            : "Review the attached ClueTape package. ";
        return evidence + preview?.Request;
    }

    private void EntryChanged(object sender, RoutedEventArgs e)
    {
        if (!ready || !Fresh || preview is not { } package || Entries.SelectedItem is not string entry) return;
        ClosePlayback();
        ImagePreview.Source = null;
        Detail.Text = "";
        Detail.Visibility = Visibility.Visible;
        ImageScroll.Visibility = MediaPreview.Visibility = Visibility.Collapsed;
        try
        {
            if (entry is ChatRequestEntry or LocalRequestEntry)
            {
                Detail.Text = Request(entry == LocalRequestEntry);
                return;
            }
            string file = Path.Combine(package.Folder, entry);
            switch (Path.GetExtension(file))
            {
                case ".png":
                    ImagePreview.Source = CasePhoto.Load(file);
                    ImageScroll.Visibility = Visibility.Visible;
                    break;
                case ".mp4" or ".wav":
                    playbackFile = file;
                    MediaInfo.Text = $"{entry} · {new FileInfo(file).Length:N0} bytes";
                    MediaPreview.Visibility = Visibility.Visible;
                    break;
                default:
                    using (var reader = File.OpenText(file))
                    {
                        var text = new char[64 * 1024];
                        int count = reader.ReadBlock(text, 0, text.Length);
                        Detail.Text = new string(text, 0, count) + (reader.EndOfStream ? "" : "\n\nPreview shortened. The package contains the full file.");
                    }
                    Detail.ScrollToHome();
                    return;
            }
            Detail.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex) { Detail.Text = "Could not open this preview. " + App.Describe(ex); }
    }

    private void PlayClick(object sender, RoutedEventArgs e)
    {
        if (active != null || !Fresh || playbackFile == null) return;
        Player.Source ??= new Uri(playbackFile);
        Player.Play();
    }

    private void StopPlaybackClick(object sender, RoutedEventArgs e) => Player.Stop();

    private void PlaybackFailed(object sender, ExceptionRoutedEventArgs e) =>
        Status.Text = "Windows could not play this file. " + App.Describe(e.ErrorException);

    private void ClosePlayback()
    {
        Player.Close();
        Player.Source = null;
        playbackFile = null;
    }

    private void CopyChatClick(object sender, RoutedEventArgs e) => CopyRequest(false);

    private void CopyLocalClick(object sender, RoutedEventArgs e) => CopyRequest(true);

    private void CopyRequest(bool local)
    {
        if (active != null || !Fresh || local && delivery == null) return;
        Entries.SelectedItem = local ? LocalRequestEntry : ChatRequestEntry;
        try
        {
            Clipboard.SetText(Request(local));
            Status.Text = local ? "Local request copied." : "Chat request copied. Attach the ZIP when you send it.";
        }
        catch (COMException) { Status.Text = "Clipboard busy. Try again."; }
    }

    private void OpenFolderClick(object sender, RoutedEventArgs e)
    {
        if (delivery != null && Fresh) App.OpenFolder(Path.GetDirectoryName(delivery.Folder)!);
    }

    private void StopClick(object sender, RoutedEventArgs e)
    {
        active?.Cancel();
        Status.Text = "Canceling…";
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (active != null)
        {
            e.Cancel = true;
            active.Cancel();
            Status.Text = "Canceling…";
        }
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        ClosePlayback();
        preview?.Dispose();
        base.OnClosed(e);
    }
}
