using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ClueTape.Desktop;

public partial class CaseStudio : Window
{
    private readonly CaseStore store;
    private readonly Target? target;
    private readonly Session settings;
    private readonly Microphone? mic;
    private readonly int reserve;
    private readonly string keys;
    private readonly DispatcherTimer autosave=new() { Interval=TimeSpan.FromMilliseconds(550) };
    private readonly DispatcherTimer monitor=new() { Interval=TimeSpan.FromMilliseconds(350) };
    private readonly Dictionary<Guid,BitmapSource> thumbs=[];
    private readonly List<int> shortcuts=[];
    private HwndSource? hwnd;
    private bool ready, working, excluded;
    private int mentionStart=-1;
    private (ReportCase Owner,CaseNote Note,int Index)? deleted;
    private ReportCase? Current => store.Data.Current;
    private bool Recording => movie!=null || voice!=null || history!=null;
    private double fullHeight;

    internal CaseStudio(CaseStore store, Target? target, Session settings, Microphone? mic, string keys, int reserve)
    {
        this.store=store;
        this.target=target;
        this.settings=settings;
        this.mic=mic;
        this.keys=keys;
        this.reserve=reserve;
        InitializeComponent();
        Kind.ItemsSource=Enum.GetValues<Category>();
        OutcomeBox.ItemsSource=Enum.GetValues<Outcome>();
        var desk=SystemParameters.WorkArea;
        fullHeight=Math.Min(Height,desk.Height-18);
        Left=desk.Right-Width-10;
        Top=Math.Max(desk.Top,desk.Top+(desk.Height-fullHeight)/2);
        Arm.IsEnabled=Photo.IsEnabled=Video.IsEnabled=target!=null;
        Voice.IsEnabled=mic!=null;
        ToolTipService.SetShowOnDisabled(Voice,true);
        Status.Text=keys.Length>=4 ? $"Ctrl+Alt   ·   {keys[0]} Photo   {keys[1]} Video   {keys[2]} Voice   {keys[3]} Stop" : "Choose a capture or start a case.";
        Voice.ToolTip=mic==null ? "Enable the microphone in source setup first." : "Start or stop a private voice note";
        if (target==null) Status.Text="Notes and imports only. No source selected.";
        autosave.Tick+=(_,_)=>Flush();
        monitor.Tick+=Watch;
        SourceInitialized+=Register;
        Loaded+=(_,_)=>{ if (store.Data.Pending.Count!=0) Run(Recover); };
        Closing+=(_,e)=>
        {
            if (working || Recording) { e.Cancel=true; Status.Text="Finish the current operation or stop recording first."; return; }
            if (!Flush()) { e.Cancel=true; return; }
            monitor.Stop();
            if (hwnd!=null)
            {
                foreach(var id in shortcuts) InputSession.UnregisterHotKey(hwnd.Handle,id);
                hwnd.RemoveHook(Receive);
            }
        };
        RefreshCase();
        Expand(Current!=null);
    }

    private void Register(object? sender,EventArgs e)
    {
        excluded=Native.Exclude(this);
        if (!excluded && target is { IsDisplay:true })
        {
            Arm.IsEnabled=Photo.IsEnabled=Video.IsEnabled=false;
            Status.Text="Windows cannot hide the controls on this screen. Choose a window.";
        }
        hwnd=(HwndSource)PresentationSource.FromVisual(this)!;
        hwnd.AddHook(Receive);
        for(int i=0;i<keys.Length;i++)
        {
            if(i==2 && mic==null || (i<2 || i==4) && !Photo.IsEnabled) continue;
            if(InputSession.RegisterHotKey(hwnd.Handle,700+i,0x4003,keys[i])) shortcuts.Add(700+i);
            else Status.Text=$"Ctrl+Alt+{keys[i]} unavailable. Use the button or change shortcuts.";
        }
    }

    private nint Receive(nint h,int msg,nint id,nint param,ref bool handled)
    {
        if(msg!=0x312 || !shortcuts.Contains((int)id)) return 0;
        handled=true;
        if(id==703 && working && Recording)
        {
            warning="Stop requested.";
            foreach(var modal in OwnedWindows.OfType<CasePhoto>().ToArray()) modal.Close();
            return 0;
        }
        if(!IsEnabled || working) return 0;
        Dispatcher.InvokeAsync(()=>
        {
            if(working || !IsEnabled || !IsVisible) return;
            if(id==700) Snap(this,new());
            if(id==701 && history==null) Film(this,new());
            if(id==702) Speak(this,new());
            if(id==703) Run(StopAll);
            if(id==704) SaveLast();
        });
        return 0;
    }

    private void DragBar(object sender,MouseButtonEventArgs e)
    {
        if (e.LeftButton==MouseButtonState.Pressed) DragMove();
    }
    private void Expand(bool show)
    {
        if (!show && Body.IsVisible) fullHeight=Height;
        Body.Visibility=show ? Visibility.Visible : Visibility.Collapsed;
        Fold.Content=show ? "Minimize" : "Expand";
        MinHeight=show ? 480 : 0;
        Height=show ? fullHeight : movie==null ? 184 : 260;
        if(show) Top=Math.Max(SystemParameters.WorkArea.Top,Math.Min(Top,SystemParameters.WorkArea.Bottom-Height));
    }
    private void Collapse(object sender,RoutedEventArgs e)=>Expand(!Body.IsVisible);
    private void ShowLocal(object sender,RoutedEventArgs e)
    {
        if(Recording) {Status.Text="Stop recording before opening the private library.";return;}
        if(Notice.ShowFor(this,"Open private originals?","This folder includes uncropped originals and excluded material. Use Review & share to prepare a safe copy.","Open private folder"))
            App.OpenFolder(store.Folder);
    }
    private void End(object sender,RoutedEventArgs e)
    {
        if(working) return;
        if(Recording) Run(async ()=>{await StopAll(); _=Dispatcher.InvokeAsync(Close, DispatcherPriority.Background);});
        else Close();
    }
    private bool Flush()
    {
        autosave.Stop();
        try { store.Save();return true; }
        catch(Exception ex) { Status.Text="Could not save. "+App.Describe(ex);return false; }
    }
    private void Changed()
    {
        autosave.Stop();
        autosave.Start();
    }
    private void Metadata(object sender,RoutedEventArgs e)
    {
        if(!ready || Current is not { } c) return;
        c.Title=Headline.Text;
        if(Kind.SelectedItem is Category kind) c.Kind=kind;
        if(OutcomeBox.SelectedItem is Outcome result) c.Verification=result;
        Changed();
    }

    private ReportCase Ensure()
    {
        if(Current is { } current) return current;
        var c=store.Data.NewCase();
        RefreshCase();
        return c;
    }
    private void Add(object sender,RoutedEventArgs e)=>Run(async ()=>
    {
        await StopCaseFiles();
        store.Data.NewCase();
        RefreshCase();
        Expand(true);
        Flush();
        Draft.Focus();
    });
    private void Switch(object sender,SelectionChangedEventArgs e)
    {
        if(!ready || Cases.SelectedItem is not ReportCase chosen || chosen==Current) return;
        Run(async ()=>
        {
            await StopCaseFiles();
            store.Data.Active=chosen.Id;
            chosen.Done=false;
            RefreshCase();
            Expand(true);
            Flush();
        });
    }
    private void Complete(object sender,RoutedEventArgs e)=>Run(async ()=>
    {
        await StopCaseFiles();
        if(Current is not { } c) return;
        if(!string.IsNullOrWhiteSpace(c.Draft)) c.Post(store.Now);
        c.Done=true;
        store.Data.Active=null;
        if(!Flush()) { store.Data.Active=c.Id; c.Done=false;return; }
        RefreshCase();
        Expand(false);
        Status.Text="Saved. Capture again for a new case or expand to reopen.";
        Native.ReturnFocus(target);
    });

    private async void Run(Func<Task> task)
    {
        if(working) return;
        working=true;
        Body.IsEnabled=false;
        try { await task(); }
        catch(OperationCanceledException) { Status.Text="Canceled. Original files kept."; }
        catch(Exception ex) { Status.Text=ex is InvalidDataException or InvalidOperationException ? ex.Message : App.Describe(ex); }
        finally
        {
            working=false;
            Body.IsEnabled=true;
            UpdateControls();
            if(Cases.SelectedItem!=Current) RefreshCase();
        }
    }

    private void RefreshCase()
    {
        ready=false;
        Choices.Visibility=Visibility.Collapsed;
        var c=Current;
        Cases.ItemsSource=store.Data.Cases.ToArray();
        Cases.SelectedItem=c;
        Badge.Text=c==null ? "Manual  ·  Ready" : $"Manual   /   {c.Label}    ·    {c.Items.Count} {(c.Items.Count==1?"file":"files")}";
        Composer.IsEnabled=Details.IsEnabled=Finish.IsEnabled=c!=null;
        Headline.Text=c?.Title??"";
        Kind.SelectedItem=c?.Kind;
        OutcomeBox.SelectedItem=c?.Verification;
        Draft.Text=c?.Draft??"";
        Draft.CaretIndex=Draft.Text.Length;
        Post.Content=c?.Editing!=null ? "Save edit" : "Add note";
        CancelEdit.Visibility=c?.Editing!=null ? Visibility.Visible : Visibility.Collapsed;
        Undo.Visibility=deleted?.Owner==c && c!=null ? Visibility.Visible : Visibility.Collapsed;
        Suggest.Content=c?.Items.MaxBy(i=>i.Number) is { } last ? $"@{last.Number}  Mention" : "@ Mention";
        Suggest.IsEnabled=c?.Items.Count>0;
        Empty.Visibility=c?.Items.Count>0 ? Visibility.Collapsed : Visibility.Visible;
        EvidenceTitle.Text=c?.Signals is { } t ? $"EVIDENCE   ·   {t.Events.Length} signals" : "EVIDENCE";
        Notes.Children.Clear();
        Assets.Children.Clear();
        foreach(var key in thumbs.Keys.Where(id=>c==null || !c.Items.Exists(i=>i.Id==id)).ToArray())thumbs.Remove(key);
        if(c!=null)
        {
            foreach(var a in c.Items.OrderBy(a=>a.Number)) Tile(a);
            foreach(var n in c.Notes) Comment(c,n);
        }
        ready=true;
    }

    private Button Link(string text,Action action)
    {
        var b=new Button { Content=text,Style=(Style)FindResource("Small") };
        b.Click+=(_,_)=>action();
        return b;
    }
    private void Tile(CaseAsset a)
    {
        var tile=new StackPanel { Width=119,Margin=new(1,1,6,6) };
        var body=new StackPanel();
        if(a.Kind==EvidenceKind.Photo)
        {
            try
            {
                if(!thumbs.TryGetValue(a.Id,out var image)) image=thumbs[a.Id]=CasePhoto.Preview(a,store.Original(a),220);
                body.Children.Add(new Image { Width=98,Height=57,Source=image,Stretch=Stretch.Uniform });
            }
            catch(Exception) { body.Children.Add(new TextBlock { Text="Unavailable" }); }
        }
        else body.Children.Add(new TextBlock { Text=(a.Kind==EvidenceKind.Video ? "▶  " : "◉  ")+TimeText.Format(a.Duration),Height=57,VerticalAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center,Padding=new(0,19,0,0) });
        body.Children.Add(new TextBlock { Text=a.ToString(),TextAlignment=TextAlignment.Center,Margin=new(0,4,0,0) });
        var open=new Button { Content=body, Padding=new(3,5,3,4), ToolTip="Open or edit "+a };
        System.Windows.Automation.AutomationProperties.SetName(open,"Open "+a);
        open.Click+=(_,_)=>Run(()=>Inspect(a));
        tile.Children.Add(open);
        var links=new WrapPanel();
        links.Children.Add(Link("Cite",()=>Insert(a,false)));
        if(a.Kind==EvidenceKind.Voice) links.Children.Add(Link("Speech",()=>Run(()=>Transcribe(a))));
        else if(a.Kind==EvidenceKind.Photo && !a.LocalOnly) links.Children.Add(Link(a.Include ? "Included" : "Private",()=>{a.Include=!a.Include; Flush();RefreshCase();}));
        else links.Children.Add(new TextBlock{Text=a.LocalOnly?"Local only":"Private",Style=(Style)FindResource("Hint"),VerticalAlignment=VerticalAlignment.Center});
        tile.Children.Add(links);
        Assets.Children.Add(tile);
    }
    private void Comment(ReportCase c, CaseNote n)
    {
        var panel=new StackPanel();
        panel.Children.Add(new TextBlock { Text=n.Text,TextWrapping=TextWrapping.Wrap });
        var actions=new DockPanel();
        actions.Children.Add(Link("Edit",()=>
        {
            if(c.Editing==null && c.Draft.Length>0) {Status.Text="Save your draft before editing.";return;}
            if(c.Editing!=null) { Status.Text="Finish editing the current comment.";return; }
            c.Editing=n.Id;c.Draft=n.Text;RefreshCase();Draft.Focus();Changed();
        }));
        actions.Children.Add(Link("Delete",()=>
        {
            deleted=(c,n,c.Notes.IndexOf(n));
            c.Notes.Remove(n);
            if(c.Editing==n.Id) { c.Editing=null; c.Draft=""; }
            Flush();RefreshCase();
        }));
        actions.Children.Add(new TextBlock { Text=TimeText.Format(n.Time),HorizontalAlignment=HorizontalAlignment.Right,Style=(Style)FindResource("Hint"),VerticalAlignment=VerticalAlignment.Center });
        panel.Children.Add(actions);
        Notes.Children.Add(new Border { Background=(Brush)FindResource("Panel"),CornerRadius=new(8),Padding=new(10,9,10,3),Margin=new(0,0,0,6),Child=panel });
    }
    private void RestoreNote(object sender,RoutedEventArgs e)
    {
        if(deleted is not { } d || d.Owner!=Current) return;
        d.Owner.Notes.Insert(Math.Min(d.Index,d.Owner.Notes.Count),d.Note);
        deleted=null;
        Flush();RefreshCase();
    }
    private void Typing(object sender,TextChangedEventArgs e)
    {
        if(!ready || Current==null) return;
        Current.Draft=Draft.Text;
        Changed();Match();
    }
    private void CursorChanged(object sender,RoutedEventArgs e) { if(ready) Match(); }
    private void Match()
    {
        Choices.Visibility=Visibility.Collapsed;
        if(Current==null || Draft.SelectionLength!=0) return;
        string left=Draft.Text[..Draft.CaretIndex];
        mentionStart=left.LastIndexOf('@');
        if(mentionStart<0 || (mentionStart>0 && (char.IsLetterOrDigit(left[mentionStart-1]) || "_.@".Contains(left[mentionStart-1])))) return;
        string query=left[(mentionStart+1)..];
        if(query.Any(char.IsWhiteSpace))return;
        var options=Current.Items.Where(i=>i.Number.ToString().StartsWith(query) || i.Kind.ToString().StartsWith(query,StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(i=>i.Number).ToArray();
        if(options.Length==0) return;
        Suggestions.ItemsSource=options;
        Suggestions.SelectedIndex=0;
        Choices.Visibility=Visibility.Visible;
    }
    private void SelectMention(object sender,SelectionChangedEventArgs e)
    {
        LargePreview.Source=Suggestions.SelectedItem is CaseAsset a ? thumbs.GetValueOrDefault(a.Id) : null;
    }
    private void DraftKey(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.Enter && Keyboard.Modifiers==ModifierKeys.Control) { Submit(sender,e);e.Handled=true;return; }
        if(!Choices.IsVisible)return;
        if(e.Key is Key.Up or Key.Down)
        {
            int n=Suggestions.Items.Count;
            Suggestions.SelectedIndex=(Suggestions.SelectedIndex+(e.Key==Key.Down?1:-1)+n)%n;
            Suggestions.ScrollIntoView(Suggestions.SelectedItem);
        }
        else if(e.Key is Key.Tab or Key.Enter) InsertMention(sender,e);
        else if(e.Key==Key.Escape) Choices.Visibility=Visibility.Collapsed;
        else return;
        e.Handled=true;
    }
    private void Mention(object sender,RoutedEventArgs e)
    {
        Draft.Focus();
        int at=Draft.SelectionStart;
        var value=at>0 && !char.IsWhiteSpace(Draft.Text[at-1]) ? " @" : "@";
        Draft.SelectedText=value;
        Draft.CaretIndex=at+value.Length;
        Match();
    }
    private void InsertMention(object sender,RoutedEventArgs e)
    {
        if(e is MouseButtonEventArgs click && ItemsControl.ContainerFromElement(Suggestions,click.OriginalSource as DependencyObject)==null)return;
        if(Suggestions.SelectedItem is CaseAsset a) Insert(a,true);
    }
    private void Insert(CaseAsset a,bool complete)
    {
        int start=complete?mentionStart:Draft.SelectionStart;
        if(start<0 || start>Draft.CaretIndex) return;
        int length=complete?Draft.CaretIndex-start:Draft.SelectionLength;
        if(complete)while(start+length<Draft.Text.Length && char.IsAsciiDigit(Draft.Text[start+length]))length++;
        string token=(start>0 && char.IsLetterOrDigit(Draft.Text[start-1]) ? " " : "")+"@"+a.Number+" ";
        Draft.Text=Draft.Text.Remove(start,length).Insert(start,token);
        Draft.CaretIndex=start+token.Length;
        Draft.Focus();
        Choices.Visibility=Visibility.Collapsed;
    }
    private void Submit(object sender,RoutedEventArgs e)
    {
        if(Current is not { } c) return;
        try { c.Post(store.Now);RefreshCase();if(Flush())Status.Text="Comment saved.";History.ScrollToBottom(); }
        catch(InvalidDataException ex){ Status.Text=ex.Message; }
    }
    private void CancelEditing(object sender,RoutedEventArgs e)
    {
        if(Current==null)return;
        Current.Draft="";Current.Editing=null;RefreshCase();Flush();
    }
}
