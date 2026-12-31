using Microsoft.Win32;
using System.Text.Json;

namespace ClueTape.Desktop;

internal record ReviewPreferences(string Root, string Project, string Keys);
internal record ReviewEntry(string Folder, string Project, string Title, string Detail, string Search, CaseAsset? Photo);
public partial class CaseHome : Window
{
    private readonly string? settings;
    private readonly int rate, reserve;
    private readonly bool audio;
    private string root;
    private List<ReviewEntry> entries = [];
    internal CaseStore? Store { get; private set; }
    internal string Keys => KeyString.IsEnabled ? KeyString.Text.Trim() : "";
    internal CaseHome(string root, string? settings, Target? source, int rate, int reserve, bool audio, bool shortcuts)
    {
        InitializeComponent();
        this.rate=rate;
        this.reserve=reserve;
        this.audio=audio;
        this.root=root;
        this.settings=settings==null ? null : Path.Combine(settings,"reviews.json");
        SourceHint.Text=source==null ? "Notes and imported files only. Select a window or screen first to use Photo and Video."
            : $"Manual  ·  {(source.IsDisplay ? "Entire screen" : "One window")}  ·  {source.Label}  ·  PC audio {(audio ? "on for clips" : "off")}";
        SessionName.Text=DateTime.Now.ToString("ddd d MMM · HH:mm",System.Globalization.CultureInfo.InvariantCulture);
        KeyString.IsEnabled=shortcuts;
        try
        {
            if (File.Exists(this.settings) && JsonSerializer.Deserialize<ReviewPreferences>(File.ReadAllText(this.settings)) is { Root:not null,Keys:not null,Project:not null } prefs &&
                Path.IsPathFullyQualified(prefs.Root))
            {
                this.root=prefs.Root;
                KeyString.Text=prefs.Keys.Length==4 ? prefs.Keys+"B" : prefs.Keys;
                Project.Text=prefs.Project;
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or ArgumentException)
        { Message.Text="Check the library folder and shortcuts."; }
        Loaded+=async (_,_)=>await Refresh();
    }

    private static List<ReviewEntry> Scan(string path, out int failed)
    {
        var list=new List<ReviewEntry>();
        failed=0;
        if (!Directory.Exists(path)) return list;
        foreach(var dir in new DirectoryInfo(path).EnumerateDirectories("CT-*").OrderByDescending(d=>d.LastWriteTimeUtc))
        {
            try
            {
                var s=CaseStore.Read(dir.FullName);
                var terms=s.Cases.SelectMany(c=>c.Notes.Select(n=>n.Text).Append(c.Title)
                    .Concat(c.Items.SelectMany(i=>i.Speech?.Select(l=>l.Text)??[])));
                long bytes=dir.EnumerateFiles().Sum(f=>f.Length);
                var detail=$"{s.Project}  ·  {s.Cases.Count} {(s.Cases.Count==1?"case":"cases")}  ·  {bytes/1e6:0.#} MB  ·  {dir.LastWriteTime:yyyy-MM-dd}";
                var photo=s.Cases.Where(c=>c.Include).SelectMany(c=>c.Items).FirstOrDefault(i=>
                    i.Kind==EvidenceKind.Photo && i.Include && !s.Protected(i));
                list.Add(new(dir.FullName,s.Project,s.Name,detail,string.Join(' ',terms),photo));
            }
            catch(Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or OverflowException) { failed++; }
        }
        return list;
    }
    private async Task Refresh()
    {
        IsEnabled=false;
        Location.Text=root;
        Location.ToolTip=root;
        try
        {
            int failed=0;
            entries=await Task.Run(()=>Scan(root,out failed));
            Filter(null,null);
            var bytes=Native.AvailableSpace(root);
            Message.Text=(root.Contains("OneDrive",StringComparison.OrdinalIgnoreCase) ? "This folder may sync online. " : "") +
                (failed>0 ? $"{failed} unreadable reviews. " : "") +
                (bytes.HasValue ? $"About {Session.MinutesLeft(bytes.Value,reserve,rate,audio):N0} min of video before your disk reserve." : "Check free space before recording.");
        }
        catch(Exception ex) { entries=[]; Filter(null,null); Message.Text=App.Describe(ex); }
        finally { IsEnabled=true; }
    }
    private void Filter(object? sender, TextChangedEventArgs? e)
    {
        if (Recent==null) return;
        Recent.ItemsSource=entries.Where(i=>(i.Title+" "+i.Detail+" "+i.Search).Contains(Find.Text.Trim(),StringComparison.OrdinalIgnoreCase)).ToList();
    }
    private async void ShowThumb(object sender,DependencyPropertyChangedEventArgs e)
    {
        if(sender is not Image image)return;
        image.Source=null;
        if(e.NewValue is not ReviewEntry {Photo:{ } photo} row)return;
        try
        {
            var preview=await Task.Run(()=>
            {
                string path=Path.Combine(row.Folder,photo.FileName);
                if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return null;
                using var input=File.OpenRead(path);
                if(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(input))!=photo.Digest)return null;
                return CasePhoto.Preview(photo,path,160);
            });
            if(ReferenceEquals(image.DataContext,row)) image.Source=preview;
        }
        catch(Exception) { /* An offline file must not prevent reopening notes. */ }
    }
    private async void Change(object sender,RoutedEventArgs e)
    {
        var picker=new OpenFolderDialog { Title="Choose the review library. Existing sessions stay where they are." };
        if (picker.ShowDialog(this)!=true) return;
        root=picker.FolderName;
        await Refresh();
    }
    private void Resume(object sender,RoutedEventArgs e)
    {
        if (Recent.SelectedItem is ReviewEntry item) Open(item.Folder);
        else Message.Text="Select a saved review first.";
    }
    private void Create(object sender,RoutedEventArgs e)=>Open(null);
    private void Open(string? folder)
    {
        if (KeyString.IsEnabled && (Keys.Length!=5 || Keys.Distinct().Count()!=5 || !Keys.All(char.IsAsciiLetterUpper)))
        { Message.Text="Use five different letters for Photo, Video, Voice, Stop and Save last."; return; }
        try
        {
            if(folder==null && (string.IsNullOrWhiteSpace(SessionName.Text) || string.IsNullOrWhiteSpace(Project.Text)))
            { Message.Text="Choose a project and a session name.";return; }
            if (settings!=null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settings)!);
                var temp=settings+"."+Guid.NewGuid().ToString("N")+".tmp";
                File.WriteAllText(temp,JsonSerializer.Serialize(new ReviewPreferences(root,Project.Text,KeyString.Text)));
                File.Move(temp,settings,true);
            }
            if (folder!=null) Store=new CaseStore(folder);
            else
            {
                Store=CaseStore.Create(root,Project.Text.Trim(),SessionName.Text.Trim());
                var prior=entries.FirstOrDefault(e=>e.Project==Project.Text.Trim());
                if (prior!=null)
                {
                    var p=CaseStore.Read(prior.Folder);
                    Store.Data.Objective=p.Objective;
                    Store.Data.Language=p.Language;
                    Store.Data.Instructions=p.Instructions;
                }
            }
            DialogResult=true;
        }
        catch (Exception ex) { Store?.Dispose(); Store=null; Message.Text=App.Describe(ex); }
    }
}
