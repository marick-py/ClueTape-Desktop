namespace ClueTape.Desktop;

public partial class CaseStudio
{
    private CaseHistory? history;
    private void ArmClick(object sender,RoutedEventArgs e)=>Run(async ()=>
    {
        if(history!=null) {await StopHistory();return;}
        if(Recording)return;
        Available();
        var body=new StackPanel{Margin=new(22)};
        body.Children.Add(new TextBlock{Text="Keep recent activity",FontSize=21,FontWeight=FontWeights.SemiBold});
        body.Children.Add(new TextBlock{Text="Silent video of the entire selected source. No microphone or PC audio. Stop History to return to Manual.",Style=(Style)FindResource("Label")});
        var duration=new ComboBox{ItemsSource=new[]{"10 seconds","30 seconds","60 seconds"},SelectedIndex=1};
        System.Windows.Automation.AutomationProperties.SetName(duration,"Save last interval");
        body.Children.Add(duration);
        var dialog=new Window{Owner=this,Width=448,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Title="ClueTape · History",Style=(Style)FindResource("Shell"),Content=body,ResizeMode=ResizeMode.NoResize};
        bool continuous=false;
        void Option(string label,string description,bool keep)
        {
            body.Children.Add(new TextBlock{Text=description,Style=(Style)FindResource("Hint"),Margin=new(0,16,0,6)});
            var b=new Button{Content=label};
            b.Click+=(_,_)=>{continuous=keep;dialog.DialogResult=true;};
            body.Children.Add(b);
        }
        Option("Start Replay","Keep a rolling video buffer in memory up to 96 MiB. Only saved moments go to disk. The actual interval can be shorter.",false);
        Option("Start Continuous","Also keep a full private recording on disk. Save last adds a separate clip to the current case.",true);
        body.Children.Add(new Button{Content="Stay in Manual",IsCancel=true,Margin=new(0,14,0,0)});
        if(dialog.ShowDialog()!=true)return;
        int seconds=new[]{10,30,60}[duration.SelectedIndex];
        region=CaseCapture.RequireVisible(target!);
        history=new CaseHistory(store,target!,settings,seconds,continuous);
        Status.Text=$"Save up to {seconds} s"+(keys.Length>4?$" · Ctrl+Alt+{keys[4]}":"")+" · silent";
        Badge.Text=continuous?"● Continuous":"● Replay";
        Native.ReturnFocus(target);
    });
    private void SaveLast()=>Run(async ()=>
    {
        if(history==null)throw new InvalidDataException("Choose History before the event to save recent video.");
        var request=store.Now;
        if(!SameSize())throw new InvalidDataException("Source changed. Stop History and select it again.");
        CheckSpace();
        var pending=store.Begin(Ensure(),EvidenceKind.Video);
        var a=pending.Item;
        Status.Text="Saving recent video and checking both ends…";
        try
        {
            await history.Save(store.Staging(a),a,request);
            if(!SameSize() || warning!=null) a.LocalOnly=true;
        }
        catch
        {
            store.Cancel(pending);
            if(File.Exists(store.Staging(a)))File.Delete(store.Staging(a));
            throw;
        }
        await Uploaded(pending);
        Status.Text=$"@{a.Number} · {TimeText.Format(a.Time)} – {TimeText.Format(a.Time+a.Duration)} · review before sharing";
    });
    private async Task StopHistory()
    {
        if(history==null)return;
        var source=history;
        history=null;
        Status.Text="Releasing the source…";
        try
        {
            await source.Stop();
            Status.Text=source.Continuous?"Full recording saved privately. Shared clips stay separate.":"Replay stopped. Unsaved history released.";
        }
        finally{ RefreshCase(); }
    }
}
