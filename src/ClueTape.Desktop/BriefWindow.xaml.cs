namespace ClueTape.Desktop;

public partial class BriefWindow : Window
{
    private readonly Segment[] clips;
    private readonly Session data;
    private readonly ExportOptions options;

    internal BriefWindow(Session session, ExportOptions settings)
    {
        data = session;
        options = settings;
        clips = Timeline.Plan(data, options.Before, options.After);
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Scope.Items.Add("All markers");
        foreach (var clip in clips) Scope.Items.Add($"{clip.Id} · {TimeText.Title(clip.Marker.Kind)}");
        Scope.SelectedIndex = 0;
    }

    private void Refresh(object sender, SelectionChangedEventArgs e)
    {
        if (Body == null || Scope.SelectedIndex < 0) return;
        var id = Scope.SelectedIndex == 0 ? null : clips[Scope.SelectedIndex - 1].Id;
        int limit = Budget.SelectedIndex switch { 0 => 2000, 1 => 6000, 2 => 12000, _ => int.MaxValue };
        var text = Brief.Build(data, clips, options, id, limit, (BriefStyle)Purpose.SelectedIndex);
        Body.Text = text;
        Body.ScrollToHome();
        Summary.Text = $"{text.Length:N0} characters   ·   The limit applies to this copy. The ZIP keeps all included IDs.";
        Feedback.Text = "Review notes and excerpts before sharing.";
    }

    private void CopyClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(Body.Text);
            Feedback.Text = "Text copied to clipboard.";
        }
        catch (System.Runtime.InteropServices.COMException) { Feedback.Text = "Clipboard busy. Try again."; }
    }
}
