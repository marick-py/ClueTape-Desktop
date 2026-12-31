using ClueTape.Core;
using ClueTape.Desktop;
using System.IO;
using System.Windows;
using System.Windows.Controls;

internal static partial class Program
{
    private static async Task CaseStudioChecks(string root)
    {
        using var store=CaseStore.Create(root,"Test workspace","Dashboard review");
        var c=store.Data.NewCase();
        c.Title="Save status";
        foreach (var n in new[]{1,2})
        {
            var p=store.Begin(c,EvidenceKind.Photo);
            File.Copy(Path.Combine(root,"photo-original.png"),store.Staging(p.Item));
            p.Item.Width=1800;p.Item.Height=1200;
            if(n==2)p.Item.Crop=new(100,100,1000,470);
            await store.Commit(p);
        }
        c.Draft="Compare @1 and @2 after saving.";
        c.Post(1200);
        var win=new CaseStudio(store,null,new Session(),null,"",500);
        Layout(win,"cases",452,720);
        Check(win.Voice.IsEnabled==false && !win.Video.IsEnabled && win.Assets.Children.Count==2,"Notes-only case needs no hardware or permissions");
        win.Draft.Text="Look at @";
        win.Draft.CaretIndex=win.Draft.Text.Length;
        Layout(win,"mentions",452,720);
        Check(win.Suggestions.Items.Count==2 && win.LargePreview.Source!=null && win.Choices.Visibility==Visibility.Visible,"Inline evidence suggestions with preview");
        win.Draft.Text="See @1";
        win.Draft.CaretIndex=win.Draft.Text.Length;
        Check(win.Suggestions.Items.Count==1 && win.Suggestions.SelectedItem==c.Items[0],"Numeric evidence filter");
        win.Post.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(c.Notes.Count==2 && c.Notes.Last().References.Single()==c.Items[0].Id,"UI links a note to its immutable attachment");
        var home=new CaseHome(root,null,null,10,500,false,true);
        Layout(home,"case-library",760,580);
        var editor=new CasePhoto(CasePhoto.Load(store.Original(c.Items[1])),c.Items[1]);
        Layout(editor,"case-photo",940,650);
        var share=new CaseShare(store,AgentProfile.Review);
        Layout(share,"case-share",970,680);
        share.PrepareButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitUntil(()=>share.PrepareButton.IsEnabled);
        Check(share.SaveButton.IsEnabled && share.Detail.Text.Contains("C001") && !share.LocalButton.IsEnabled,
            "Case selection renders a real preview before publishing");
        Layout(share,"case-preview",990,700);
        share.TextOnly.IsChecked=true;
        Check(!share.SaveButton.IsEnabled && string.IsNullOrEmpty(share.Detail.Text),"Changed selection invalidates the package preview");
        share.Close();
        using(var pack=await CasePackage.Prepare(store,new(),CasePhoto.Render))
        {
            var result=pack.Publish(root,store.Data.Revision);
            using var zip=System.IO.Compression.ZipFile.OpenRead(result.Zip);
            Check(zip.GetEntry("cases/C001/1.png")!=null && zip.GetEntry("cases/C001/2.png")!=null &&
                File.ReadAllText(Path.Combine(result.Folder,"cases/C001/report.md")).Contains("Compare @1 and @2"),
                "Two synthetic photos and their comment survive a complete folder and ZIP handoff");
        }
        win.Close();
        editor.Close();
        home.Close();
    }
}
