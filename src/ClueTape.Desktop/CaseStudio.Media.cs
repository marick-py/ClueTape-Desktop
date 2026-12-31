using Microsoft.Win32;
using System.Windows.Media.Imaging;
using Windows.Media.Editing;
using Windows.Storage;

namespace ClueTape.Desktop;

public partial class CaseStudio
{
    private CaseVideo? movie;
    private CaseVoice? voice;
    private CaseOverlay? overlay;
    private PendingEvidence? videoFile, voiceFile;
    private Bounds region;
    private long nextSample;
    private bool checking;
    private string? warning;
    private void UpdateControls()
    {
        Arm.Content=history==null ? "History…" : "■ History";
        Arm.Foreground=history==null ? (Brush)FindResource("Ink") : Brushes.Salmon;
        Arm.IsEnabled=Photo.IsEnabled && movie==null && voice==null;
        Video.Content=history!=null ? "Save last" : movie==null ? "Video" : "■ Video";
        Voice.Content=voice==null ? "Voice" : "■ Voice";
        Video.Foreground=movie==null ? (Brush)FindResource("Ink") : Brushes.Salmon;
        Voice.Foreground=voice==null ? (Brush)FindResource("Ink") : Brushes.Salmon;
        Tools.Visibility=movie==null ? Visibility.Collapsed : Visibility.Visible;
        if(!Body.IsVisible) Height=movie==null ? 184 : 260;
        if(!Recording) { monitor.Stop();warning=null;return; }
        monitor.Start();
    }
    private void Effects(object sender,RoutedEventArgs e)
    {
        try { overlay?.Configure(Halo.IsChecked==true,Clicks.IsChecked==true,Spotlight.IsChecked==true,Laser.IsChecked==true); }
        catch(Exception ex) { Status.Text=App.Describe(ex); }
    }
    private void CheckSpace()
    {
        if(Native.AvailableSpace(store.Folder)<=reserve*1_000_000L)
            throw new InvalidDataException("Not enough free space above the selected reserve.");
    }

    private async void Watch(object? sender,EventArgs args)
    {
        if(checking || !Recording)return;
        checking=true;
        try
        {
            if(Environment.TickCount64>=nextSample)
            {
                nextSample=Environment.TickCount64+5000;
                long? bytes=await Task.Run(()=>Native.AvailableSpace(store.Folder));
                if(bytes<=reserve*1_000_000L)warning="Disk reserve reached.";
            }
            if(history!=null && (history.Ended || !SameSize()))warning="History interrupted. Check the source and encoder.";
            if(movie!=null && (movie.Ended || !SameSize()))
            {
                videoFile!.Item.LocalOnly=true;
                warning="Source changed. Clip kept private.";
            }
            if(voice?.Interrupted==true) warning="Microphone disconnected.";
            if(warning!=null)
            {
                Status.Text=warning;
                if(!working)
                {
                    var message=warning;
                    warning=null;
                    Run(async ()=>{await StopAll(); Status.Text=message+" Check the saved files.";});
                }
                return;
            }
            var part=new List<string>();
            if(history!=null)part.Add((history.Continuous?"Continuous ":"Replay ")+TimeText.Format(store.Now-history.Start));
            if(movie!=null)part.Add($"Video {TimeText.Format(store.Now-videoFile!.Item.Time)} · {movie.Frames:N0} frames");
            if(voice!=null)part.Add($"Mic {TimeText.Format(store.Now-voiceFile!.Item.Time)}");
            if(part.Count>0)Badge.Text="●  "+(voice!=null && part.Count>1?"Mic + ":"")+string.Join("    ",part);
        }
        catch(Exception) { warning="Check the source and available disk space."; }
        finally {checking=false;}
    }

    private bool SameSize() => target is { Alive:true } && target.Area is var bounds &&
        bounds.Width==region.Width && bounds.Height==region.Height;
    private void Available()
    {
        if(target==null || !target.Alive || !target.Area.Valid || target.IsDisplay && !excluded)
            throw new InvalidDataException("Choose the source again. No desktop fallback was used.");
        CheckSpace();
    }
    private async Task Uploaded(PendingEvidence p)
    {
        await store.Commit(p);
        RefreshCase();
        Expand(true);
        Status.Text=$"{p.Item} saved · {store.Data.Current?.Notes.Count} notes · original on this PC";
    }
    private void Snap(object sender,RoutedEventArgs e)=>Run(async ()=>
    {
        Available();
        if(movie!=null)throw new InvalidDataException("Stop the clip before taking a still.");
        Status.Text="Freezing the selected source…";
        long at=store.Now;
        string temp=Path.Combine(store.Folder,Guid.NewGuid().ToString("N")+".shot.png");
        try
        {
            var pic=await CaseCapture.Photo(target!,temp);
            long observed=store.Now;
            var edit=new CaseAsset();
            if(new CasePhoto(pic,edit){Owner=this}.ShowDialog()!=true) {Status.Text="Photo canceled.";return;}
            var p=store.Begin(Ensure(),EvidenceKind.Photo);
            var a=p.Item;
            a.Time=at;
            a.CheckedUntil=observed+1;
            a.Width=pic.PixelWidth;
            a.Height=pic.PixelHeight;
            a.Crop=edit.Crop;
            a.Ink=edit.Ink;
            store.Save();
            File.Move(temp,store.Staging(a));
            await Uploaded(p);
        }
        finally { if(File.Exists(temp))File.Delete(temp); }
    });

    private void Film(object sender,RoutedEventArgs e)
    {
        if(history!=null) { SaveLast();return; }
        Run(StartOrStopVideo);
    }
    private async Task StartOrStopVideo()
    {
        if(movie!=null) { await StopVideo();return; }
        Available();
        region=target!.Area;
        string temp=Path.Combine(store.Folder,Guid.NewGuid().ToString("N")+".region.png");
        var crop=new CaseAsset();
        try
        {
            var pic=await CaseCapture.Photo(target,temp);
            if(new CasePhoto(pic,crop,true){Owner=this}.ShowDialog()!=true){Status.Text="Video canceled.";return;}
            if(region!=target.Area || Math.Abs(pic.PixelWidth-region.Width)>1 || Math.Abs(pic.PixelHeight-region.Height)>1)
                throw new InvalidDataException("The source bounds changed. Select the region again.");
        }
        finally {if(File.Exists(temp))File.Delete(temp);}
        videoFile=store.Begin(Ensure(),EvidenceKind.Video);
        var item=videoFile.Item;
        try
        {
            movie=CaseVideo.Start(target,store.Staging(item),settings,crop.Crop);
            overlay=new CaseOverlay(target,item,crop.Crop,()=>store.Now-item.Time);
            Effects(this,new());
        }
        catch
        {
            if(movie!=null){await movie.DisposeAsync();movie=null;}
            if(!File.Exists(store.Staging(item)))store.Cancel(videoFile);
            videoFile=null;
            throw;
        }
        RefreshCase();
        Status.Text=settings.SystemAudio ? "Recording · PC audio on" : "Recording · PC audio off";
        Native.ReturnFocus(target);
    }
    private void Draw(object sender,RoutedEventArgs e)
    {
        if(working || overlay==null || sender is not Button {Tag:string value})return;
        try { overlay.Draw(Enum.Parse<DrawTool>(value)); }
        catch(Exception ex){Status.Text=App.Describe(ex);}
    }
    private void Speak(object sender,RoutedEventArgs e)=>Run(async ()=>
    {
        if(voice!=null) { await StopVoice();return; }
        if(mic==null)throw new InvalidDataException("Choose a microphone in source setup first.");
        CheckSpace();
        voiceFile=store.Begin(Ensure(),EvidenceKind.Voice);
        try
        {
            voice=await CaseVoice.Start(mic,store.Staging(voiceFile.Item));
        }
        catch
        {
            if(!File.Exists(store.Staging(voiceFile.Item)))store.Cancel(voiceFile);
            voiceFile=null;
            throw;
        }
        RefreshCase();
        Status.Text="Microphone on · stop Voice to save the private note.";
        Native.ReturnFocus(target);
    });
    private async Task StopAll()
    {
        if(!Recording)return;
        await Task.WhenAll(StopCaseFiles(),StopHistory());
    }
    private Task StopCaseFiles()=>Task.WhenAll(StopVoice(),StopVideo());
    private async Task StopVoice()
    {
        if(voice==null)return;
        var recording=voice;
        var pending=voiceFile!;
        voice=null;
        voiceFile=null;
        Status.Text="Saving voice note…";
        try
        {
            await recording.Stop(pending.Item);
            pending.Item.CheckedUntil=store.Now+1;
            pending.Item.LocalOnly=recording.Interrupted;
            await Uploaded(pending);
            if(recording.Interrupted)Status.Text="Microphone interrupted. Check the saved note.";
        }
        finally { await recording.DisposeAsync(); }
    }
    private async Task StopVideo()
    {
        if(movie==null)return;
        var recording=movie;
        var pending=videoFile!;
        overlay?.Dispose();overlay=null;
        movie=null;
        videoFile=null;
        Status.Text="Checking clip playback…";
        try
        {
            await recording.Stop(pending.Item);
            var item=pending.Item;
            item.CheckedUntil=store.Now+1;
            item.LocalOnly|=recording.Interrupted || !SameSize();
            item.Ink=item.Ink.Where(s=>s.Start<item.Duration).Select(s=>s with {End=Math.Min(item.Duration,s.End??item.Duration)}).ToArray();
            await Uploaded(pending);
            if(recording.Interrupted)Status.Text="Video interrupted. Check the saved clip.";
        }
        finally { await recording.DisposeAsync(); }
    }

    private static async Task Validate(string file,CaseAsset a)
    {
        if((File.GetAttributes(file)&System.IO.FileAttributes.ReparsePoint)!=0) throw new InvalidDataException("Select a local file.");
        switch(a.Kind)
        {
            case EvidenceKind.Photo:
                var bitmap=CasePhoto.Load(file);
                a.Width=bitmap.PixelWidth;a.Height=bitmap.PixelHeight;
                break;
            case EvidenceKind.Video:
                var info=new Session();
                a.HasAudio=await MediaWriter.Inspect(file,info);
                await MediaWriter.ReadBack(file,info);
                a.Duration=info.DurationMs;a.Width=info.VideoWidth;a.Height=info.VideoHeight;
                break;
            case EvidenceKind.Voice:
                var audio=await BackgroundAudioTrack.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(file));
                a.Duration=(long)audio.OriginalDuration.TotalMilliseconds;
                if(a.Duration<=0)throw new InvalidDataException("This audio is empty.");
                break;
        }
    }
    private void Attach(object sender,RoutedEventArgs e)=>Run(async ()=>
    {
        if(Recording)throw new InvalidDataException("Stop the recordings before importing files.");
        var picker=new OpenFileDialog{Title="Add evidence",Filter="Photo, clip or voice|*.png;*.jpg;*.jpeg;*.mp4;*.wav",Multiselect=true};
        if(picker.ShowDialog(this)!=true)return;
        foreach(var file in picker.FileNames)
        {
            CheckSpace();
            var kind=Path.GetExtension(file).ToLowerInvariant() switch
            {
                ".mp4"=>EvidenceKind.Video,".wav"=>EvidenceKind.Voice,
                ".png" or ".jpg" or ".jpeg"=>EvidenceKind.Photo,
                _=>throw new InvalidDataException("Choose PNG, JPEG, MP4 or WAV.")
            };
            var p=store.Begin(Ensure(),kind,true);
            string dest=store.Staging(p.Item);
            try
            {
                if(kind==EvidenceKind.Photo)
                {
                    var source=CasePhoto.Load(file);
                    var png=new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(source));
                    using(var output=File.Open(dest,FileMode.CreateNew,FileAccess.Write)) png.Save(output);
                }
                else
                {
                    await using var input=File.OpenRead(file);
                    await using var output=File.Open(dest,FileMode.CreateNew,FileAccess.Write);
                    await input.CopyToAsync(output);
                }
                await Validate(dest,p.Item);
            }
            catch {store.Cancel(p);throw;}
            await Uploaded(p);
        }
    });

    private async Task Recover()
    {
        foreach(var p in store.Data.Pending.ToArray())
        {
            string path=store.Original(p.Item);
            if(!File.Exists(path)) path=store.Staging(p.Item);
            if(!File.Exists(path)) { store.Cancel(p);continue; }
            bool valid=false;
            try { await Validate(path,p.Item);valid=true; }
            catch(Exception) { Status.Text="An interrupted file could not be verified."; }
            if(valid && Notice.ShowFor(this,"Recover "+p.Item+"?","An unfinished save is readable. Keep it private in its original case for review?","Recover"))
            {
                p.Item.Include=false;
                p.Item.LocalOnly=true;
                await store.Commit(p);
            }
            else if(Notice.ShowFor(this,"Keep the file outside the review?","The original file stays in the session folder. Sharing remains blocked while recovery is pending.","Keep separately"))
                store.Cancel(p);
        }
        RefreshCase();
    }

    private async Task Inspect(CaseAsset item)
    {
        if(Recording)throw new InvalidDataException("Stop recording before opening a file.");
        await using var original=await store.Verified(item,default);
        var file=store.Original(item);
        if(item.Kind==EvidenceKind.Photo)
        {
            if(new CasePhoto(CasePhoto.Load(file),item){Owner=this}.ShowDialog()==true)
            { item.Revision++;thumbs.Remove(item.Id);Flush();RefreshCase(); }
        }
        else
        {
            var player=new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,Source=new Uri(file)};
            var wrap=new DockPanel{Margin=new(12)};
            var buttons=new WrapPanel();
            var play=Link("Play",player.Play);
            buttons.Children.Add(play);
            buttons.Children.Add(Link("Pause",player.Pause));
            buttons.Children.Add(Link("Restart",()=>{player.Position=TimeSpan.Zero;player.Play();}));
            DockPanel.SetDock(buttons,Dock.Bottom); wrap.Children.Add(buttons);
            if(item.Kind==EvidenceKind.Voice)
            {
                var links=new WrapPanel();
                var refs=Current!.Items.Where(i=>i.Id!=item.Id).Select(i=>new CheckBox{Content=i.ToString(),Tag=i.Id,IsChecked=item.References.Contains(i.Id),Margin=new(8)}).ToArray();
                links.Children.Add(new TextBlock{Text="Voice references",Margin=new(8)});
                foreach(var cb in refs)links.Children.Add(cb);
                DockPanel.SetDock(links,Dock.Top);wrap.Children.Add(links);
                buttons.Children.Add(Link("Save links",()=>{item.References=refs.Where(c=>c.IsChecked==true).Select(c=>(Guid)c.Tag).ToArray();Flush();}));
                if(item.Speech is { Length:>0 } lines)
                {
                    var transcript=new StackPanel();
                    var changes=new List<TextBox>();
                    foreach(var line in lines)
                    {
                        var edit=new TextBox{ Text=line.Text,TextWrapping=TextWrapping.Wrap,Margin=new(0,4,0,9) };
                        System.Windows.Automation.AutomationProperties.SetName(edit,"Transcript at "+TimeText.Format(line.From));
                        changes.Add(edit);
                        transcript.Children.Add(new TextBlock{Text=TimeText.Format(line.From)+" – "+TimeText.Format(line.Until), Style=(Style)FindResource("Hint")});
                        transcript.Children.Add(edit);
                    }
                    buttons.Children.Add(Link("Save transcript",()=>
                    {
                        item.Speech=lines.Select((line,index)=>changes[index].Text==line.Text ? line :
                            line with {Text=changes[index].Text,Words=null}).ToArray();
                        if(Flush())Status.Text="Edits saved. Edited phrases keep phrase timing only.";
                        else item.Speech=lines;
                    }));
                    DockPanel.SetDock(player,Dock.Bottom);player.Height=1;
                    wrap.Children.Add(player);
                    wrap.Children.Add(new ScrollViewer{Content=transcript,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
                }
            }
            if(player.Parent==null)wrap.Children.Add(player);
            var window=new Window {Owner=this,Style=(Style)FindResource("Shell"),Title=item+" · Private original",Width=660,Height=440,Content=wrap,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            try{window.ShowDialog();}finally{player.Close();}
        }
    }
    private async Task Transcribe(CaseAsset a)
    {
        if(Recording)throw new InvalidDataException("Stop recording before transcribing.");
        using var cancel=new CancellationTokenSource();
        await using var original=await store.Verified(a,cancel.Token);
        if(!SpeechKit.Present(SpeechKit.Folder))
        {
            if(!Notice.ShowFor(this,"Install local speech?","Download and verify the speech engine and model. Your audio stays on this PC.","Install"))return;
            using var setup=new Preparation(this,cancel,"Installing local speech…");
            await SpeechKit.Install(SpeechKit.Folder,cancel.Token);
        }
        if(a.Speech!=null && !Notice.ShowFor(this,"Transcribe again?","A successful run will replace your current transcript, including edits. The original audio stays intact.","Transcribe"))return;
        using var progress=new Preparation(this,cancel,"Transcribing a private copy locally…");
        var cues=await LocalSpeech.ReadInstalled(store.Folder,SpeechKit.Folder,cancel.Token,store.Original(a));
        cancel.Token.ThrowIfCancellationRequested();
        var result=cues.Where(c=>c.From>=0 && c.From<a.Duration && c.Until>c.From)
            .Select(c=>new VoiceLine(c.From,Math.Min(a.Duration,c.Until),c.Text,c.Words)).ToArray();
        if(result.Length==0) throw new InvalidDataException("No speech detected. The previous result is unchanged.");
        var previous=a.Speech;
        a.Speech=result;
        try {store.Save();}
        catch {a.Speech=previous;throw;}
        Status.Text="Transcript ready. Open the voice note to review.";
    }
    private void Trace(object sender,RoutedEventArgs e)=>Run(async ()=>
    {
        if(Recording || Current is not { } c || store.Data.Private.Count!=0)
            throw new InvalidDataException("Stop recording first. Traces are disabled for sessions with private ranges.");
        if(c.Items.Where(i=>i.Source==store.Source && !i.Imported && !i.LocalOnly).MaxBy(i=>i.Number) is not { } anchor)
            throw new InvalidDataException("Take a photo, clip or voice note during this review first.");
        var picker=new OpenFileDialog{Title=$"Trace near @{anchor.Number} · 10 seconds before to 5 seconds after",
            Filter="Web, terminal and network traces|*.json;*.jsonl;*.har",Multiselect=true};
        if(picker.ShowDialog(this)!=true)return;
        var paths=picker.FileNames;
        var clock=new Session{StartUtc=store.AnchorUtc,DurationMs=store.Now+1};
        var signals=await Task.Run(()=>
        {
            var bundle=WebTrace.Align(WebTrace.Inspect(paths,clock),clock);
            return CaseSignals.Summarize(anchor,bundle with { Events=bundle.Events.Where(t=>t.Ms>=store.SegmentStart).ToArray() });
        });
        if(!Notice.ShowFor(this,$"Keep {signals.Events.Length} signals near @{anchor.Number}?",
            "Clock alignment is approximate. No causal link is implied. This replaces any prior trace summary.\n\n"+
            string.Join("\n",signals.Events.Select(t=>t.ToString()))+$"\n\n{signals.Dropped} lost · {signals.Omitted} omitted","Attach summary"))return;
        c.Signals=signals;
        Flush();RefreshCase();
    });
    private void Share(object sender,RoutedEventArgs e)=>Run(async ()=>
    {
        if(Recording)throw new InvalidDataException("Stop video and voice before sharing.");
        if(store.Data.Pending.Count!=0)await Recover();
        if(!Flush())return;
        if(store.Data.Cases.Any(c=>c.Draft.Length!=0) && !Notice.ShowFor(this,"Unsent drafts are private","Save drafts as comments to include them. Continue without these drafts?","Continue"))return;
        new CaseShare(store,settings.FirstRead){Owner=this}.ShowDialog();
        RefreshCase();
    });
}
