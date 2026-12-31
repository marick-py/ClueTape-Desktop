using ClueTape.Core;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

internal static class CaseChecks
{
    internal static async Task Run(string root, Action<bool,string> check)
    {
        static void Reject(Action call)
        {
            try { call(); }
            catch (Exception e) when (e is IOException or InvalidDataException) { return; }
            throw new Exception("Unsafe case change accepted.");
        }
        string folder;
        using (var store = CaseStore.Create(root, "Private project", "Test"))
        {
            folder = store.Folder;
            Reject(() => new CaseStore(folder).Dispose());
            var c = store.Data.NewCase();
            c.Draft = "Try @7";
            Reject(() => c.Post(10));
            c.Draft = "Email name@1.example";
            c.Post(12);
            c.Draft = "unsent";
            store.Save();
            check(!File.Exists(Path.Combine(folder,Disk.Video)), "exclusive text-only case storage without an MP4");
        }
        string moved = folder + "-moved";
        Directory.Move(folder,moved);
        using var s = new CaseStore(moved);
        var a = s.Data.Current!;
        check(a.Draft=="unsent" && a.Notes.Single().References.Length==0, "relocate case drafts and preserve email addresses");
        var one = s.Begin(a,EvidenceKind.Photo);
        var two = s.Begin(a,EvidenceKind.Photo);
        // Match the synthetic timeline below regardless of startup and disk latency.
        one.Item.Time=10;
        two.Item.Time=11;
        var b = s.Data.NewCase();
        foreach (var p in new[] {two,one})
        {
            File.WriteAllText(s.Staging(p.Item),"same fixture");
            await s.Commit(p);
        }
        a.Draft="Compare @1 and @2 with @1";
        a.Post(14);
        var note=a.Notes.Last();
        check(note.References.SequenceEqual([one.Item.Id,two.Item.Id]) && b.Items.Count==0,"stable references across late media completion and case switches");
        a.Editing=note.Id;
        a.Draft="Edited @2 then @1";
        a.Post(16);
        check(a.Notes.Last().Id==note.Id && a.Notes.Last().Time==14,"in-place case edit preserves identity and time");
        b.Draft="SECRET";
        b.Post(20);
        b.Include=false;
        var hidden=s.Begin(a,EvidenceKind.Voice);
        hidden.Item.Time=30;
        hidden.Item.Duration=500;
        hidden.Item.Include=true;
        hidden.Item.Speech=[new(0,100,"SECRET",null)];
        File.WriteAllText(s.Staging(hidden.Item),"SECRET");
        await s.Commit(hidden);
        s.Data.Private.Add(new(400,450));
        static Task<(int,int)> Render(CaseAsset i,string input,string output)
        {
            File.Copy(input,output);
            return Task.FromResult((20,30));
        }
        using var pack=await CasePackage.Prepare(s,new(Speech:true),Render);
        var result=pack.Publish(root,s.Data.Revision);
        using var zip=ZipFile.OpenRead(result.Zip);
        bool match=true;
        foreach (var entry in zip.Entries)
        {
            using var buf=new MemoryStream();
            using var input=entry.Open();
            input.CopyTo(buf);
            string value=Encoding.UTF8.GetString(buf.ToArray());
            match &= File.ReadAllBytes(Path.Combine(result.Folder,entry.FullName)).SequenceEqual(buf.ToArray())
                && !value.Contains("SECRET") && !value.Contains("unsent") && !value.Contains("Private project");
        }
        var card=File.ReadAllText(Path.Combine(result.Folder,"cases/C001/report.md"));
        check(match && pack.Images==1 && pack.Pixels==600 && pack.Omitted==2 && card.Contains("Edited @2 then @1"),
            "private overlap, excluded case, deduplication and verified ZIP parity");
        var map=JsonDocument.Parse(File.ReadAllText(Path.Combine(result.Folder,"timeline.json")));
        check(map.RootElement.GetProperty("cases")[0].GetProperty("media").EnumerateArray().All(
            e => File.Exists(Path.Combine(result.Folder,e.GetProperty("file").GetString()!))), "all exported media references resolve");
        two.Item.Include=false;
        using var redacted=await CasePackage.Prepare(s,new(),Render);
        check(redacted.Images==1 && !File.ReadAllText(Path.Combine(redacted.Folder,"cases/C001/report.md")).Contains("Edited"),
            "omitting a cited file also omits its comment without deleting shared pixels");
        Reject(()=>pack.Publish(root,s.Data.Revision));
        File.AppendAllText(Path.Combine(redacted.Folder,"REVIEW.md"),"tampered");
        Reject(()=>redacted.Publish(root,s.Data.Revision));
        for (int j=0;j<160;j++)
        {
            var next=s.Data.NewCase();
            next.Kind=j==159 ? Category.Bug : Category.Note;
            next.Draft=j==159 ? "HTTP 500" : new string('界',120);
            next.Post(4000+j);
        }
        using var text=await CasePackage.Prepare(s,new(TextOnly:true),(_,_,_)=>throw new Exception("Unexpected decoder"));
        check(text.Index.Contains("HTTP 500") && text.Files.Where(x=>x.StartsWith("REVIEW")).All(
            f=>new FileInfo(Path.Combine(text.Folder,f)).Length<=2048), "bounded UTF-8 case index, bug first and no decoder");
        check(File.ReadAllText(s.Original(two.Item))=="same fixture","originals untouched after failed and text exports");
        var pending=s.Begin(a,EvidenceKind.Photo);
        try { using var bad=await CasePackage.Prepare(s,new(),Render);throw new Exception("Published unfinished file."); }
        catch (InvalidDataException) { check(true,"pending files block sharing"); }
        s.Cancel(pending);
        var signals=Enumerable.Range(1,20).Select(j=>new WebEvent(j,"consoleWarn",null,0,null,"W1"))
            .Append(new(47,"http",null,15,500,"H1")).ToArray();
        a.Signals=CaseSignals.Summarize(one.Item,new([],signals));
        using(var noTrace=await CasePackage.Prepare(s,new(Diagnostics:true),Render))
            check(!noTrace.Files.Any(f=>f.StartsWith("diagnostics/")),"private ranges override diagnostic selection");
        s.Data.Private.Clear();
        using(var withTrace=await CasePackage.Prepare(s,new(Diagnostics:true),Render))
            check(withTrace.Files.Contains("diagnostics/C001.json") && withTrace.Index.Contains("HTTP 500") && withTrace.Index.Contains("47 ms")
                && a.Signals.Events.Length==12 && a.Signals.Omitted==9,"case HTTP error survives warning noise and index limit");
        s.Data.Private.Add(new(400,450));
        one.Item.CheckedUntil=400;
        check(!s.Data.Protected(one.Item),"an envelope ending at a private boundary does not overlap");
        one.Item.CheckedUntil=401;
        check(s.Data.Protected(one.Item),"capture envelope includes the uncertain start and stop edges");
        one.Item.CheckedUntil=0;
        File.WriteAllText(s.Original(one.Item),"changed file");
        try { using var bad=await CasePackage.Prepare(s,new(),Render);throw new Exception("Stale original accepted."); }
        catch(InvalidDataException) {check(true,"replaced source cannot inherit stale redactions");}
        File.WriteAllText(s.Original(one.Item),"same fixture");
        try
        {
            using var bad=await CasePackage.Prepare(s,new(),(a,src,dest)=>
            {
                File.WriteAllText(dest+".extra","SECRET");
                return Render(a,src,dest);
            });
            throw new Exception("Unexpected file published.");
        }
        catch(InvalidDataException) {check(true,"unlisted renderer output cannot enter the delivery");}
        one.Item.Crop=new(0,0,int.MaxValue,2);
        Reject(s.Save);
        check(CaseStore.Read(moved).Cases.First().Items.Last().Crop==null,"invalid crop preserves prior manifest");
    }
}
