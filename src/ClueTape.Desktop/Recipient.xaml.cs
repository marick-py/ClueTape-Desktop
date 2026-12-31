using System.IO.Compression;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;

namespace ClueTape.Desktop;

public partial class Recipient : Window
{
    private readonly string folder;
    private readonly ZipArchive archive;
    private CancellationTokenSource? loading;
    private bool playing;

    internal Recipient(AgentExport result)
    {
        InitializeComponent();
        Height = Math.Min(Height,SystemParameters.WorkArea.Height);
        Width = Math.Min(Width,SystemParameters.WorkArea.Width);
        folder = result.Folder;
        archive = ZipFile.OpenRead(Path.Combine(folder,"review.zip"));
        Closed += (_,_) => { loading?.Cancel(); Player.Close(); archive.Dispose(); };
        Contents.Text = $"review.zip · {archive.Entries.Count} files · {result.Scope}";
        Files.ItemsSource = archive.Entries.OrderByDescending(e => e.FullName == "REVIEW.md").ThenBy(e=>e.FullName).ToArray();
        Files.SelectedIndex = 0;
    }

    private async void Selected(object sender, SelectionChangedEventArgs e)
    {
        loading?.Cancel();
        Player.Close();
        playing = false;
        Play.Content = "Play clip";
        Page.Visibility = Picture.Visibility = Video.Visibility = Visibility.Collapsed;
        Page.Text = "";
        Picture.Source = null;
        if (Files.SelectedItem is not ZipArchiveEntry entry) return;
        using var request = new CancellationTokenSource();
        loading = request;
        var token = request.Token;
        try
        {
            Status.Text = "Checking the selected file…";
            using var input = entry.Open();
            switch (Path.GetExtension(entry.Name))
            {
                case ".md" or ".json" or ".srt" when entry.Length <= 4_000_000:
                    using (var reader = new StreamReader(input)) Page.Text = reader.ReadToEnd();
                    Page.ScrollToHome();
                    Page.Visibility = Visibility.Visible;
                    break;
                case ".png" when entry.Length <= 128_000_000:
                    // WIC can defer non-seekable ZIP streams and return a 1px placeholder.
                    using (var buffer = new MemoryStream((int)entry.Length))
                    {
                        input.CopyTo(buffer);
                        buffer.Position = 0;
                        var png = BitmapFrame.Create(buffer,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                        png.Freeze();
                        Picture.Source = png;
                    }
                    Picture.Visibility = Visibility.Visible;
                    break;
                case ".mp4" when (entry.Name == entry.FullName || entry.FullName == "clips/"+entry.Name) && entry.Name.Length == 8 &&
                     entry.Name[0] == 'R' && entry.Name[1..4].All(char.IsAsciiDigit):
                    var clip = new FileInfo(Path.Combine(folder,entry.FullName));
                    if (clip.Directory?.LinkTarget != null) throw new InvalidDataException();
                    if (!clip.Exists || clip.LinkTarget != null || clip.Length != entry.Length) throw new InvalidDataException();
                    await using (var file = clip.OpenRead())
                    {
                        var digest = await SHA256.HashDataAsync(input,token);
                        var actual = await SHA256.HashDataAsync(file,token);
                        if (!digest.SequenceEqual(actual)) throw new InvalidDataException();
                    }
                    token.ThrowIfCancellationRequested();
                    Player.Source = new Uri(clip.FullName);
                    Video.Visibility = Visibility.Visible;
                    break;
                default: throw new InvalidDataException();
            }
            Status.Text = $"{entry.Name} · {entry.Length:N0} bytes · inside review.zip";
        }
        catch (Exception) { if (!token.IsCancellationRequested) Status.Text = "Cannot verify this file. Create a fresh ZIP before sharing."; }
        finally { if (loading == request) loading = null; }
    }

    private void Dismiss(object sender,RoutedEventArgs e) => Close();
    private void PlayClick(object sender,RoutedEventArgs e)
    {
        if (playing) Player.Pause(); else Player.Play();
        playing = !playing;
        Play.Content = playing ? "Pause" : "Play clip";
    }
    private void Ended(object sender,RoutedEventArgs e)
    {
        Player.Stop();
        playing = false;
        Play.Content = "Play clip";
    }
    private void Failed(object sender,ExceptionRoutedEventArgs e)
    {
        Video.Visibility = Visibility.Collapsed;
        Status.Text = "Cannot play this clip. Check the export before sending it.";
    }
}
