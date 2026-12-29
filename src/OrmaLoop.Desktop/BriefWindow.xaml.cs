namespace OrmaLoop.Desktop;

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
        Scope.Items.Add("Tutte le segnalazioni");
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
        Summary.Text = $"{text.Length:N0} caratteri   ·   Il limite vale per la copia. Lo ZIP conserva tutti gli ID inclusi.";
        Feedback.Text = "Controlla note ed estratti prima di condividerli.";
    }

    private void CopyClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(Body.Text);
            Feedback.Text = "Testo copiato negli appunti.";
        }
        catch (System.Runtime.InteropServices.COMException) { Feedback.Text = "Appunti occupati. Riprova."; }
    }
}
