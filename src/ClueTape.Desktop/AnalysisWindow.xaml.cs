using Microsoft.Win32;
using System.Globalization;
using System.Text.Json;

namespace ClueTape.Desktop;

public partial class AnalysisWindow : Window
{
    private readonly string folder;
    private readonly Session data;
    private readonly long anchor;
    private string? comparison;
    private readonly CancellationTokenSource stop = new();
    private ExportOptions options;
    private CancellationTokenSource? probing;
    internal string? ContextAddition { get; private set; }
    internal long? JumpTo { get; private set; }
    internal Allowance Current => options.Allowance;
    internal bool RulesChanged { get; private set; }

    internal AnalysisWindow(string folder, Session session, long position, ExportOptions settings)
    {
        this.folder = folder;
        data = session;
        anchor = position;
        options = settings;
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Time.Text = TimeText.Format(position);
        Begin.Text = TimeText.Format(Math.Max(0, position - 2000));
        End.Text = TimeText.Format(Math.Min(data.DurationMs, position + 2000));
        Limits.SelectedIndex = (int)settings.Allowance;
        Closed += (_, _) => { stop.Cancel(); stop.Dispose(); Samples.ItemsSource = null; };
        RefreshRules();
        if (data.Protected) Page.SelectedIndex = 2;
    }

    private void PageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Panels == null) return;
        for (int i = 0; i < Panels.Children.Count; i++)
            Panels.Children[i].Visibility = i == Page.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        Message.Text = "";
        if (Page.SelectedIndex == 1) ShowLimits();
        if (Page.SelectedIndex == 3)
        {
            Health.Text = $"{data.VideoWidth} × {data.VideoHeight} · {TimeText.Format(data.DurationMs)}\n" +
                $"Recorder events lost {data.EventsLost} · omitted from traces {options.DiagnosticsLost}\n" +
                (data.Source == "import" ? "Imported file · original devices unknown." :
                    $"Microphone requested {(data.Microphone ? "yes" : "no")} · PC audio requested {(data.SystemAudio ? "yes" : "no")}\n" +
                    $"Capture detail · {TimeText.Detail(data.Recording)}{(data.MouseUnavailable ? " · mouse unavailable" : "")}\n" +
                    $"{data.FramesObserved} callbacks · initial offset {data.EventOffsetMs} ms\n" +
                    (data.FramesObserved == 0 ? "Check the video. No callbacks received." :
                        Session.SparseUpdates(data.FramesObserved, data.DurationMs - data.EventOffsetMs, data.TargetFps) ?
                            "Few video updates. This can happen in a static scene. Check movement and sync in the video." : "Check sync visually."));
            try { Health.Text += $"\nFree space {new DriveInfo(Path.GetPathRoot(folder)!).AvailableFreeSpace / 1e9:0.0} GB"; }
            catch (Exception) { Health.Text += "\nDisk space unavailable."; }
        }
        if (data.Protected && Page.SelectedIndex is 0 or 4) Message.Text = "Trace analysis disabled for this protected session.";
    }

    private async void FindClick(object sender, RoutedEventArgs e)
    {
        Find.IsEnabled = false;
        Message.Text = "Reading local events…";
        var token = stop.Token;
        try
        {
            var result = await Task.Run(() => ReviewTools.Earlier(Path.Combine(folder, Disk.Log), data, options, anchor, token), token);
            if (data.Protected || token.IsCancellationRequested) return;
            Choices.ItemsSource = result.Choices;
            Choices.SelectedIndex = result.Choices.Length > 1 ? 1 : 0;
            if (Page.SelectedIndex == 0) Message.Text = result.Status;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Message.Text = App.Describe(ex); }
        finally { Find.IsEnabled = !data.Protected; }
    }
    private void MomentChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Sample == null) return;
        probing?.Cancel();
        Samples.ItemsSource = null;
        Samples.Visibility = Visibility.Collapsed;
        Response.Text = "";
        UseResponse.Visibility = Visibility.Collapsed;
        Sample.IsEnabled = Choices.SelectedItem is Moment moment && ClickResponse.Available(data, moment);
    }

    private async void SampleClick(object sender, RoutedEventArgs e)
    {
        if (Choices.SelectedItem is not Moment moment || !ClickResponse.Available(data, moment)) return;
        using var request = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        probing = request;
        Sample.IsEnabled = false;
        UseResponse.Visibility = Visibility.Collapsed;
        Samples.ItemsSource = null;
        Samples.Visibility = Visibility.Collapsed;
        Response.Text = "Comparing four small frames…";
        try
        {
            var writer = new MediaWriter(Path.Combine(folder, Disk.Video));
            var (text, samples) = await writer.CheckResponse(data, moment, options, request.Token);
            if (request.IsCancellationRequested || data.Protected) return;
            Samples.ItemsSource = samples;
            Samples.Visibility = Visibility.Visible;
            Response.Text = text;
            UseResponse.Visibility = Visibility.Visible;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!request.IsCancellationRequested) Response.Text = App.Describe(ex); }
        finally
        {
            if (probing == request)
            {
                probing = null;
                Sample.IsEnabled = Choices.SelectedItem is Moment selected && ClickResponse.Available(data, selected);
            }
        }
    }

    private void FrameClick(object sender, RoutedEventArgs e)
    {
        if (data.NotesOnly || sender is not Button { DataContext: ResponseFrame sample }) return;
        JumpTo = sample.Time;
        Close();
    }

    private void UseResponseClick(object sender, RoutedEventArgs e)
    {
        if (data.Protected || !UseResponse.IsVisible || probing != null) return;
        if (options.Context.Length + Response.Text.Length + 1 > 2000)
        {
            Message.Text = "Shorten the existing review context before adding a sample report.";
            return;
        }
        ContextAddition = Response.Text;
        Close();
    }

    private void JumpClick(object sender, RoutedEventArgs e)
    {
        if (Choices.SelectedItem is not Moment m || data.Protected) return;
        JumpTo = m.Ms;
        Close();
    }
    private void LimitsChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LimitText == null) return;
        options = options with { Allowance = (Allowance)Limits.SelectedIndex };
        if (Page.SelectedIndex == 1) ShowLimits();
    }

    private void ShowLimits()
    {
        LimitText.Text = Delivery.Maximum(Current)?.Summary ?? "App safety limits still apply.";
        Estimate.Text = "No markers available for export.";
        Message.Text = "";
        try
        {
            var clips = Timeline.Plan(data, options.Before, options.After);
            if (clips.Length > 200) throw new InvalidOperationException("Select 200 markers or fewer.");
            var estimate = Delivery.Estimate(data, clips, options);
            Estimate.Text = estimate.Summary;
            estimate.Check(options);
            Message.Text = "Selection fits the profile.";
        }
        catch (Exception ex) { Message.Text = App.Describe(ex); }
    }

    private void RefreshRules()
    {
        Ranges.ItemsSource = data.PrivateRanges?.ToArray();
        Ranges.SelectedIndex = data.Protected ? 0 : -1;
        Unprotect.IsEnabled = data.Protected;
        Find.IsEnabled = Compare.IsEnabled = Inspect.IsEnabled = !data.Protected;
        if (!data.Protected) return;
        comparison = null;
        Diff.Clear();
        CopyDiff.IsEnabled = false;
        Choices.ItemsSource = null;
        probing?.Cancel();
        Samples.ItemsSource = null;
        Samples.Visibility = Visibility.Collapsed;
        Response.Text = "";
        UseResponse.Visibility = Visibility.Collapsed;
        Sample.IsEnabled = false;
        options = options with { Package = Package.Text, CopyFullVideo = false, Web = null, Sources = null, Context = "", Captions = null, DiagnosticsLost = 0 };
    }
    private static long ParseTime(string value)
    {
        var parts = value.Trim().Split(':', '.');
        if (parts.Length != 4 || parts[3].Length != 3 || parts.Any(x => !int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out _)))
            throw new InvalidDataException("Use the format 00:00:00.000");
        var t = parts.Select(int.Parse).ToArray();
        if (t[1] > 59 || t[2] > 59) throw new InvalidDataException("Minutes and seconds must be between 00 and 59.");
        return ((t[0] * 60L + t[1]) * 60 + t[2]) * 1000 + t[3];
    }
    private void ProtectClick(object sender, RoutedEventArgs e)
    {
        try
        {
            data.Protect(ParseTime(Begin.Text), ParseTime(End.Text));
            PersistRules();
        }
        catch (Exception ex) { Message.Text = App.Describe(ex); }
    }
    private void UnprotectClick(object sender, RoutedEventArgs e)
    {
        if (Ranges.SelectedItem is not PrivateRange range ||
            !Notice.ShowFor(this, "Remove this private range?",
                "Excluded markers will stay unchecked. Removing the last range makes media available for export again. Review it before sharing.", "Remove range")) return;
        data.Unprotect(range);
        PersistRules();
    }
    private void PersistRules()
    {
        RulesChanged = true;
        RefreshRules();
        try
        {
            Disk.Save(folder, data);
            Message.Text = "Rules saved. Existing exports are unchanged.";
        }
        catch (Exception ex) { Message.Text = "Rules active only in memory. Could not save. " + App.Describe(ex); }
    }

    private async void InspectClick(object sender, RoutedEventArgs e)
    {
        Inspect.IsEnabled = false;
        try
        {
            var dark = await MediaWriter.DarkFrames(Path.Combine(folder, Disk.Video), stop.Token);
            if (!data.Protected)
                Message.Text = dark == 0 ? "All three samples contain light. Check whether the content is readable." :
                    $"{dark} of 3 samples are nearly black. Check the source and those parts of the video.";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Message.Text = App.Describe(ex); }
        finally { Inspect.IsEnabled = !data.Protected; }
    }
    private void CopyDiffClick(object sender, RoutedEventArgs e)
    {
        if (data.Protected || Diff.Text.Length == 0) return;
        try
        {
            Clipboard.SetText(Diff.Text);
            Message.Text = "Changes copied to clipboard.";
        }
        catch (System.Runtime.InteropServices.COMException) { Message.Text = "Clipboard busy. Try again."; }
    }
    private void ComparisonChanged(object sender, SelectionChangedEventArgs e) => ShowComparison();
    private void ShowComparison()
    {
        if (comparison == null || data.Protected) return;
        int limit = DiffLimit.SelectedIndex switch { 0 => 2000, 1 => 6000, _ => int.MaxValue };
        Diff.Text = ReviewTools.ComparisonPreview(comparison, limit);
        CopyDiff.IsEnabled = true;
        Message.Text = $"Local comparison · {Diff.Text.Length:N0} characters. Check the results before copying.";
    }
    private async void CompareClick(object sender, RoutedEventArgs e)
    {
        var picker = new OpenFileDialog { Filter = "Previous index|index.json" };
        if (data.Protected || picker.ShowDialog(this) != true) return;
        try
        {
            comparison = null;
            Diff.Clear();
            CopyDiff.IsEnabled = Compare.IsEnabled = false;
            string file = picker.FileName;
            var token = stop.Token;
            var settings = options;
            // Do not let an old comparison reappear after private ranges change.
            Protect.IsEnabled = false;
            Message.Text = "Comparing locally…";
            var report = await Task.Run(() =>
            {
                using var input = File.OpenRead(file);
                if (input.Length > 8 * 1024 * 1024) throw new InvalidDataException("Index exceeds 8 MB.");
                var previous = JsonSerializer.Deserialize<IndexFile>(input, Disk.Compact);
                token.ThrowIfCancellationRequested();
                return ReviewTools.Compare(previous ?? throw new InvalidDataException("Empty index."), data, settings);
            },token);
            if (!token.IsCancellationRequested && !data.Protected) { comparison = report; ShowComparison(); }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Message.Text = App.Describe(ex); }
        finally { Compare.IsEnabled = !data.Protected; Protect.IsEnabled = true; }
    }
}
