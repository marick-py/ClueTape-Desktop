using Microsoft.Win32;
using System.Globalization;
using System.Text.Json;

namespace OrmaLoop.Desktop;

public partial class AnalysisWindow : Window
{
    private readonly string folder;
    private readonly Session data;
    private readonly long anchor;
    private readonly CancellationTokenSource stop = new();
    private ExportOptions options;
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
        Closed += (_, _) => { stop.Cancel(); stop.Dispose(); };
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
                $"Eventi persi dal registratore {data.EventsLost} · omessi dalle tracce {options.DiagnosticsLost}\n" +
                (data.Source == "import" ? "File importato · dispositivi originali sconosciuti." :
                    $"Microfono richiesto {(data.Microphone ? "sì" : "no")} · audio PC richiesto {(data.SystemAudio ? "sì" : "no")}\n" +
                    $"{data.FramesObserved} callback · correzione iniziale {data.EventOffsetMs} ms\n" +
                    (data.FramesObserved == 0 ? "Controlla il video. Nessuna callback." : "Sincronizzazione da verificare visivamente."));
            try { Health.Text += $"\nSpazio disponibile {new DriveInfo(Path.GetPathRoot(folder)!).AvailableFreeSpace / 1e9:0.0} GB"; }
            catch (Exception) { Health.Text += "\nSpazio disco non disponibile."; }
        }
        if (data.Protected && Page.SelectedIndex is 0 or 4) Message.Text = "Analisi delle tracce disattivata per la sessione protetta.";
    }

    private async void FindClick(object sender, RoutedEventArgs e)
    {
        Find.IsEnabled = false;
        Message.Text = "Lettura degli eventi locali…";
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
        catch (Exception ex) { Message.Text = ex.GetBaseException().Message; }
        finally { Find.IsEnabled = !data.Protected; }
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
        LimitText.Text = Delivery.Maximum(Current)?.Summary ?? "Restano i limiti di sicurezza dell’app.";
        Estimate.Text = "Nessun segno esportabile.";
        Message.Text = "";
        try
        {
            var clips = Timeline.Plan(data, options.Before, options.After);
            if (clips.Length > 200) throw new InvalidOperationException("Riduci il numero di segni a 200.");
            var estimate = Delivery.Estimate(data, clips, options);
            Estimate.Text = estimate.Summary;
            estimate.Check(options);
            Message.Text = "Selezione compatibile con il profilo.";
        }
        catch (Exception ex) { Message.Text = ex.Message; }
    }

    private void RefreshRules()
    {
        Ranges.ItemsSource = data.PrivateRanges?.ToArray();
        Ranges.SelectedIndex = data.Protected ? 0 : -1;
        Unprotect.IsEnabled = data.Protected;
        Find.IsEnabled = Compare.IsEnabled = Inspect.IsEnabled = !data.Protected;
        if (!data.Protected) return;
        Diff.Clear();
        CopyDiff.IsEnabled = false;
        Choices.ItemsSource = null;
        options = options with { Package = Package.Text, CopyFullVideo = false, Web = null, Context = "", Captions = null };
    }
    private static long ParseTime(string value)
    {
        var parts = value.Trim().Split(':', '.');
        if (parts.Length != 4 || parts[3].Length != 3 || parts.Any(x => !int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out _)))
            throw new InvalidDataException("Usa il formato 00:00:00.000");
        var t = parts.Select(int.Parse).ToArray();
        if (t[1] > 59 || t[2] > 59) throw new InvalidDataException("Minuti e secondi devono essere fra 00 e 59.");
        return ((t[0] * 60L + t[1]) * 60 + t[2]) * 1000 + t[3];
    }
    private void ProtectClick(object sender, RoutedEventArgs e)
    {
        try
        {
            data.Protect(ParseTime(Begin.Text), ParseTime(End.Text));
            PersistRules();
        }
        catch (Exception ex) { Message.Text = ex.Message; }
    }
    private void UnprotectClick(object sender, RoutedEventArgs e)
    {
        if (Ranges.SelectedItem is not PrivateRange range ||
            MessageBox.Show(this, "Rimuovere il blocco? Le note escluse resteranno deselezionate. Controlla i media prima di esportarli.",
                "Intervallo privato", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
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
            Message.Text = "Regole salvate. Gli export già creati non cambiano.";
        }
        catch (Exception ex) { Message.Text = "Regole solo in memoria. Salvataggio fallito. " + ex.Message; }
    }

    private async void InspectClick(object sender, RoutedEventArgs e)
    {
        Inspect.IsEnabled = false;
        try
        {
            var dark = await MediaWriter.DarkFrames(Path.Combine(folder, Disk.Video), stop.Token);
            if (!data.Protected)
                Message.Text = dark == 0 ? "I tre campioni contengono luce. Controlla la leggibilità del filmato." :
                    $"{dark} campioni su 3 quasi neri. Controlla la sorgente e gli istanti interessati.";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Message.Text = ex.Message; }
        finally { Inspect.IsEnabled = !data.Protected; }
    }
    private void CopyDiffClick(object sender, RoutedEventArgs e)
    {
        if (data.Protected || Diff.Text.Length == 0) return;
        try
        {
            Clipboard.SetText(Diff.Text);
            Message.Text = "Differenze copiate negli appunti.";
        }
        catch (System.Runtime.InteropServices.COMException) { Message.Text = "Appunti occupati. Riprova."; }
    }
    private void CompareClick(object sender, RoutedEventArgs e)
    {
        var picker = new OpenFileDialog { Filter = "Indice precedente|index.json" };
        if (data.Protected || picker.ShowDialog(this) != true) return;
        try
        {
            Diff.Clear();
            CopyDiff.IsEnabled = false;
            if (new FileInfo(picker.FileName).Length > 8 * 1024 * 1024) throw new InvalidDataException("Indice oltre 8 MB.");
            var previous = JsonSerializer.Deserialize<IndexFile>(File.ReadAllText(picker.FileName), Disk.Compact);
            Diff.Text = ReviewTools.Compare(previous ?? throw new InvalidDataException("Indice vuoto."), data, options);
            CopyDiff.IsEnabled = true;
            Message.Text = $"Confronto locale · {Diff.Text.Length:N0} caratteri. Verifica gli esiti prima di copiare.";
        }
        catch (Exception ex) { Message.Text = ex.Message; }
    }
}
