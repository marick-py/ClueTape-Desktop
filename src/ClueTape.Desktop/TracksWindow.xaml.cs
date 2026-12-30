using System.Globalization;

namespace ClueTape.Desktop;

public partial class TracksWindow : Window
{
    private readonly Session data;
    private readonly long cursor;
    private readonly string[] paths;
    private TraceTrack[] tracks = [];
    private readonly WebEvent?[] anchors;
    private bool syncing, closed;
    internal TraceBundle? Result { get; private set; }

    internal TracksWindow(string[] paths, Session session, long position)
    {
        this.paths = paths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        anchors = new WebEvent?[this.paths.Length];
        data = session;
        cursor = position;
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        if (session.Source == "import")
        {
            Intro.Text = "Imported MP4 · no recording clock. Select a reference event in each trace and match it to the playhead. Nothing is attached until you confirm.";
            Heading.Text = "Manual sync";
            SyncHint.Text = "After matching, the offset places the first event on the video timeline. Adjust each trace separately. Leave uncertainty blank if unknown.";
        }
        CursorTime.Text = "Playhead " + TimeText.Format(cursor);
        Closed += (_,_) => closed = true;
        Loaded += async (_,_) =>
        {
            Status.Text = "Checking local files…";
            try
            {
                tracks = await Task.Run(() => WebTrace.Inspect(this.paths,data,manual:true));
                if (closed) return;
                for (int i = 0; i < tracks.Length; i++)
                    Track.Items.Add($"{tracks[i].Info.Code} · {Path.GetFileName(this.paths[i])}");
                Track.SelectedIndex = 0;
            }
            catch (Exception ex) { Status.Text = "Could not load trace. " + App.Describe(ex); }
        };
    }

    private void TrackChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Track.SelectedIndex < 0) return;
        var track = tracks[Track.SelectedIndex];
        syncing = true;
        Shift.Text = track.Info.ShiftMs.ToString(CultureInfo.InvariantCulture);
        Error.Text = track.Info.UncertaintyMs?.ToString(CultureInfo.InvariantCulture) ?? "";
        Adjust.IsEnabled = true;
        syncing = false;
        Update();
    }

    private void TimingChanged(object sender, TextChangedEventArgs e)
    {
        if (!syncing && Track.SelectedIndex >= 0) Update();
    }
    private void Update()
    {
        bool uncertain = !string.IsNullOrWhiteSpace(Error.Text);
        int uncertainty = 0;
        bool valid = int.TryParse(Shift.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ms) &&
            ms is >= -86400000 and <= 86400000 && (!uncertain ||
            int.TryParse(Error.Text, NumberStyles.None, CultureInfo.InvariantCulture, out uncertainty) && uncertainty <= 86400000);
        Confirm.IsEnabled = Track.IsEnabled = valid;
        if (!valid)
        {
            Status.Text = "Use whole milliseconds within 24 hours. Uncertainty cannot be negative.";
            return;
        }
        var index = Track.SelectedIndex;
        var track = tracks[index];
        var info = track.Info with { ShiftMs = ms, UncertaintyMs = uncertain ? uncertainty : null };
        tracks[index] = track with { Info = info };
        Shift.IsEnabled = !track.FirstUtc.HasValue || info.RelativeToFirst;
        if (anchors[index] is { } anchor)
        {
            long origin = track.FirstUtc ?? data.StartUtc.ToUnixTimeMilliseconds();
            long adjusted = anchor.Ms + ms;
            string target = adjusted < 0 || adjusted >= data.DurationMs ? "outside video" : TimeText.Format(adjusted);
            Anchor.Text = $"{EventPicker.LocalTime(anchor,origin)} · {anchor.Detail}   →   {target}";
        }
        else Anchor.Text = "Search local times, labels and HTTP statuses, then match one event to the playhead.";
        if (!Shift.IsEnabled)
        {
            Confirm.IsEnabled = false;
            Details.Text = "Reference event required";
            Coverage.Text = info.Level;
            Status.Text = "Choose Find reference to match this trace.";
            return;
        }
        int within = track.Events.Count(e => e.Ms + ms >= 0 && e.Ms + ms < data.DurationMs);
        Details.Text = $"Events in video · {within:N0} / {track.Events.Length:N0}";
        Coverage.Text = info.Summary;
        int pending = tracks.Count(t => t.FirstUtc.HasValue && !t.Info.RelativeToFirst);
        Confirm.IsEnabled = false;
        if (pending > 0) { Status.Text = $"Traces still to match · {pending}. Choose the next trace above."; return; }
        int total = 0;
        foreach (var t in tracks)
        {
            int n = t.Events.Count(e => e.Ms + t.Info.ShiftMs >= 0 && e.Ms + t.Info.ShiftMs < data.DurationMs);
            if (n == 0) { Status.Text = $"No events from {t.Info.Code} overlap the video. Check that trace."; return; }
            total += n;
        }
        Confirm.IsEnabled = total <= 20000;
        Status.Text = Confirm.IsEnabled ? $"Events to attach · {total:N0}   ·   Selected traces · {tracks.Length}" :
            $"{total:N0} events. Select shorter traces to stay within the 20,000 event limit.";
    }

    private void ResetClick(object sender, RoutedEventArgs e)
    {
        var i = Track.SelectedIndex;
        tracks[i] = tracks[i] with { Info=tracks[i].Info with { RelativeToFirst=false } };
        Shift.Text = "0";
        Error.Clear();
        anchors[i] = null;
        Update();
    }
    private void MatchClick(object sender, RoutedEventArgs e)
    {
        int i = Track.SelectedIndex;
        var track = tracks[i];
        var picker = new EventPicker(track.Events, [track.Info], cursor,
            track.FirstUtc ?? data.StartUtc.ToUnixTimeMilliseconds()) { Owner=this };
        if (picker.ShowDialog() != true || picker.Result is not { } selected) return;
        long shift = cursor - selected.Ms;
        if (shift is < -86400000 or > 86400000) { Status.Text = "Offset exceeds 24 hours. Check the file."; return; }
        anchors[i] = selected;
        if (tracks[i].FirstUtc.HasValue)
            tracks[i] = tracks[i] with { Info=tracks[i].Info with { RelativeToFirst=true } };
        Shift.Text = shift.ToString(CultureInfo.InvariantCulture);
        Update();
    }
    private void ConfirmClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Result = WebTrace.Align(tracks, data);
            DialogResult = true;
        }
        catch (Exception ex) { Status.Text = App.Describe(ex); }
    }
}
