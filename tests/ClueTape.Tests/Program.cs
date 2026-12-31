using ClueTape.Core;
using System.IO.Compression;
using System.Text.Json;
using System.Text;

var root = Path.Combine(Path.GetTempPath(), "ClueTape test café " + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
int passed = 0;
void Check(bool ok, string name)
{
    if (!ok)
        throw new Exception("FAIL  " + name);
    Console.WriteLine($"PASS  {++passed:D2}  {name}");
}
async Task Reject<T>(Func<Task> run, string name) where T : Exception
{
    try
    {
        await run();
    }
    catch (T) { Check(true, name); return; }
    throw new Exception("Expected exception " + typeof(T).Name + " · " + name);
}
try
{
    await CaseChecks.Run(root, Check);
    ReplayChecks.Run(root, Check);
    var s = new Session { DurationMs = 20000, VideoWidth = 800, VideoHeight = 450, LocalName = "SENSITIVE library label" };
    var late = s.Add(19500, Category.Performance, "Stutter");
    var early = s.Add(300, Category.Interface, "Move café to the right", new(Ink.Arrow, new(.1, .2), new(.4, .8)));
    var hidden = s.Add(15000, Category.Note, "SENSITIVE");
    hidden.Include = false;
    {
        var live = new Session { DurationMs = 1800000, VideoWidth = 1280, VideoHeight = 720 };
        var firstMark = live.Add(10000, Category.Bug);
        var nextMark = live.Add(18000, Category.Interface);
        var speech = LiveReview.Link(live, [new(9000,11000,"First issue"), new(17500,18500,"Failure here"),
            new(18500,19500,"failure HERE"), new(1700000,1703000,"Missing label"),
            new(1703500,1706000,"on Save"), new(1801000,1803000,"Out of bounds")]);
        Check(speech.Count == 4 && speech[0].Owner == firstMark.Id && speech[1].Owner == nextMark.Id,
            "live speech deduplicates adjacent repeats only at the same marker");
        Check(live.Markers.Count == 3 && speech[2].Owner == speech[3].Owner && speech[2].Owner == live.Markers.Last().Id,
            "speech without a marker creates one timed note late in a 30-minute session");
        nextMark.Include = false;
        var liveInputs = new ExportOptions(Captions:speech);
        string DraftText(bool voice) => string.Join(" ", AgentPack.Prepare(live,liveInputs,
            new(IncludeSpeech:voice)).Files.Values);
        var draftText = DraftText(true);
        Check(draftText.Contains("First issue") && draftText.Contains("Missing label") && draftText.Contains("on Save") &&
            !draftText.Contains("Failure here") && !DraftText(false).Contains("Missing label"),
            "speech stays with its original owner across exclusions and can be turned off");
        Check(Captions.Within(speech,Timeline.Plan(live,8,12)[0]).Single().Text == "First issue",
            "overlapping full clips cannot reclaim an excluded automatic cue");
        var wordCues = SpeechTiming.Read("""
            {"transcription":[{"text":" Saving click now.","offsets":{"from":1000,"to":2500},"tokens":[
                {"text":" Sav","offsets":{"from":1100,"to":1200}},
                {"text":"ing","offsets":{"from":1210,"to":1510}},
                {"text":" click","offsets":{"from":1600,"to":1600}},
                {"text":" now","offsets":{"from":1750,"to":2100}},
                {"text":".","offsets":{"from":2200,"to":2200}}]}]}
            """);
        var timedSession = new Session { DurationMs=3000, VideoWidth=640, VideoHeight=360 };
        var speechOptions = new ExportOptions(Captions:LiveReview.Link(timedSession,wordCues));
        var wordPack = AgentPack.Prepare(timedSession,speechOptions,new(WordTimes:true));
        Check(wordPack.Files["R001.md"].Contains("1100–1510 Saving ? click 1750–2100 now.") &&
            !AgentPack.Prepare(timedSession,speechOptions,new()).Files["R001.md"].Contains("1100–1510"),
            "merge subwords, leave missing times unknown, opt in to one ID only");
        Check(!AgentPack.Prepare(timedSession,speechOptions,new(WordTimes:true,Hide:["Saving"])).Files.Values
            .Any(page=>page.Contains("Saving")),"word detail cannot bypass a hidden phrase");
        var sampled = AgentPack.Prepare(timedSession,speechOptions,new(Media:AgentMedia.Images,FrameTimes:[0,54,1700,1880]));
        Check(sampled.PictureFor("R001.md")?.Clip.Position==1700 && sampled.Files["R001.md"].Contains("source PTS 00:00:01.700"),
            "frame selection uses presentation timestamps on a variable-rate timeline");
        var smart = AgentPack.Prepare(timedSession,speechOptions,new(WordTimes:true,Smart:true));
        var delivery = await smart.WriteAsync(root,new SampleWriter(true));
        using (var zip = ZipFile.OpenRead(Path.Combine(delivery.Folder,"review.zip")))
        {
            Check(zip.Entries.Count==smart.Files.Count && smart.Files.All(f=>zip.GetEntry(f.Key)!=null &&
                File.ReadAllText(Path.Combine(delivery.Folder,f.Key))==f.Value) &&
                smart.Index.Contains("observations/R001.md") && smart.FirstBytes<=1024 &&
                smart.Files["START-HERE.md"].Contains("REVIEW.md"),"Smart Review folder, ZIP and progressive index agree");
            using var sheet = JsonDocument.Parse(smart.Files["timeline.json"]);
            var row = sheet.RootElement.GetProperty("items")[0];
            Check(zip.GetEntry(row.GetProperty("card").GetString()!)!=null && row.GetProperty("at").GetInt64()==1750 &&
                row.GetProperty("cue")[0].GetInt32()==1 && smart.Files["transcript.srt"].Contains("00:00:01,000 --> 00:00:02,500") &&
                smart.Files["transcript.words.json"].Contains("1510"),"shared clock, speech and one-ID word timing references");
        }
        var maskedVoice = AgentPack.Prepare(timedSession,speechOptions,new(Smart:true,WordTimes:true,Hide:["Saving"]));
        Check(!maskedVoice.Files.ContainsKey("transcript.words.json") && maskedVoice.Files.Values.All(v=>!v.Contains("Saving")),
            "smart masks cover the index, SRT, cards and word data");
        var silent = AgentPack.Prepare(live,liveInputs,new(Smart:true,Only:["R002"],IncludeSpeech:false));
        Check(silent.Files.ContainsKey("observations/R002.md") && !silent.Files.Keys.Any(k=>k.StartsWith("transcript")) &&
            !string.Join(" ",silent.Files.Values).Contains("Failure here") && !silent.Files["timeline.json"].Contains("R001"),
            "smart selection excludes unselected observations and disabled speech");
        var videos = AgentPack.Prepare(live,liveInputs,new(Smart:true,Media:AgentMedia.Clips));
        var smartZip = await videos.WriteAsync(root,new SampleWriter());
        using (var zip = ZipFile.OpenRead(Path.Combine(smartZip.Folder,"review.zip")))
        {
            using var stream = zip.GetEntry("timeline.json")!.Open();
            using var sheet = JsonDocument.Parse(stream);
            var rows = sheet.RootElement.GetProperty("items");
            Check(rows.GetArrayLength()==2 && rows[0].GetProperty("clip").GetProperty("markerOffset").GetInt64()==8000 &&
                rows[0].GetProperty("clip").GetProperty("sourceStart").GetInt64()==2000 &&
                rows.EnumerateArray().All(row=>zip.GetEntry(row.GetProperty("clip").GetProperty("file").GetString()!)!=null &&
                    row.GetProperty("images")[0].GetProperty("file").GetString()=="screenshots/R001.png") &&
                zip.GetEntry("screenshots/R002.png")==null && zip.GetEntry("screenshots/R001.png")!=null &&
                zip.GetEntry("original/recording.mp4")==null,"smart ZIP reuses identical PNGs and retains clip offsets");
        }
        var localFolder=Disk.Create(root);
        SpeechTiming.Save(localFolder,timedSession,speechOptions.Captions!);
        Check(SpeechTiming.Load(localFolder,timedSession).Single().Words?.First().From==1100,
            "restore word detail locally without replay or transcription");
        timedSession.Markers[0].Include=false;
        await Reject<InvalidDataException>(()=>Task.FromResult(SpeechTiming.Load(localFolder,timedSession)),
            "no speech restored for excluded markers");
        timedSession.Markers[0].Include=true;
        var narrated = new Session {DurationMs=1800000,VideoWidth=1280,VideoHeight=720};
        narrated.Add(1500,Category.Interface,"Header");
        var phrases = LiveReview.Link(narrated,Enumerable.Range(0,450).Select(i=>
            new Cue(i*4000L,i*4000L+3700,$"Testing the annotated transition from the search screen to the product card number {i}.")).ToArray());
        var dense = AgentPack.Prepare(narrated,new(Captions:phrases),new(Smart:true,Profile:AgentProfile.Review));
        Check(phrases.Count==450 && dense.Count<=200 && dense.FirstBytes<=2048 &&
            dense.Files["transcript.srt"].Contains("number 449.") && dense.Files["transcript.srt"].Contains("number 0."),
            "30-minute synthetic timeline with 450 spoken phrases and a manual marker");
        Console.WriteLine($"Dense speech · {dense.Count} cards · {dense.FirstBytes} B first read · {dense.TextBytes} B total text");
        timedSession.Protect(0,200);
        var secureVoice = AgentPack.Prepare(timedSession,speechOptions,new(Smart:true,WordTimes:true));
        Check(secureVoice.Files.Keys.All(k=>!k.StartsWith("transcript")) &&
            !string.Join(" ",secureVoice.Files.Values).Contains("Saving") && !secureVoice.Files["timeline.json"].Contains("range"),
            "no speech, words or recording intervals leak from a protected session");
        var unmarked = new Session { DurationMs = 20000 };
        Check(LiveReview.Link(unmarked, [new(0,1000,"Start"),new(18000,21000,"End")]).Last().Until == 20000 &&
            unmarked.Markers.Count == 2, "voice-only review covers both ends without user markers");
        unmarked.Protect(0,1500);
        await Reject<InvalidOperationException>(() => Task.FromResult(LiveReview.Link(unmarked, speech)),
            "no automatic voice processing after protection");
    }
    var plan = Timeline.Plan(s, 2, 3);
    Check(plan.Length == 2 && plan[0].Marker == early && plan[1].Marker == late, "ordering, selection and marker association");
    Check(plan[0].From == 0 && plan[0].Until == 3300 && plan[0].Position == 300, "start cut");
    Check(plan[1].From == 17500 && plan[1].Until == 20000 && plan[1].Position == 2000, "end cut");
    Check(plan[1].Contains(17500) && !plan[1].Contains(20000), "half-open intervals");
    Check(TimeText.Format(3661002) == "01:01:01.002", "timestamps over an hour");
    var bounds = new Bounds(-1920, 100, 1920, 1080);
    Check(bounds.Point(-960, 640) == new UV(.5, .5) && bounds.Point(0, 100) == null, "display with negative origin");
    Check(default(Bounds).Point(0, 0) == null && bounds.Point(-1921, 80) == null, "outside points discarded");
    Check(UV.Clamped(-2, 1.15) == new UV(0, 1) && !new UV(double.NaN, 0).Valid, "invalid coordinates and values");
    await Reject<ArgumentOutOfRangeException>(() => Task.FromResult(Timeline.Plan(s, 0, 3)), "invalid interval");
    await Reject<InvalidOperationException>(() => Task.FromResult(Timeline.Plan(new() { DurationMs = 1 }, 2, 3)), "no markers");
    var square = new Bounds(-50, 20, 200, 200);
    Check(new Bounds(0, 0, 400, 200).InFrame(new(1, 0), square) == new UV(1, .25) &&
        new Bounds(0, 0, 100, 200).InFrame(new(0, 1), square) == new UV(.25, 1), "horizontal and vertical bars");
    Check(new Bounds(-100, 30, 200, 100).InFrame(new(.5, .5), square) == new UV(.5, .5) &&
        square.InFrame(new(.01, .99), square) == new UV(.01, .99), "center and aspect ratio preserved");
    var tiny = new Session { DurationMs = 1 };
    tiny.Add(142000, Category.Bug);
    Check(Timeline.Plan(tiny, 1, 1)[0].Position == 0, "marker beyond actual duration");
    var captions = Captions.Read("\uFEFF1\r\n00:00:17,450 --> 00:00:18,200\r\nHello\r\ntest\r\n\r\n2\r\n00:00:20.000 --> 00:00:21.000\r\nOutside\r\n");
    Check(Captions.Within(captions, plan[1]).Single() == new Cue(0, 700, "Hello test"), "overlapping, multiline SRT with UTF-8 BOM");
    await Reject<InvalidDataException>(() => Task.FromResult(Captions.Read("invalid")), "invalid SRT");
    string folder = Disk.Create(root);
    Disk.Save(folder, s);
    Disk.Save(folder, s);
    var restored = Disk.Load(folder);
    Check(restored.LocalName == s.LocalName && restored.Markers[1].Shapes[0].To == new UV(.4, .8) && restored.Id == s.Id && !restored.Markers[2].Include, "atomic save and shapes");
    Check(!Directory.EnumerateFiles(folder, "*.tmp").Any(), "no temporary files after saving");
    var original = Path.Combine(folder, Disk.Video);
    File.WriteAllText(original, "ORIGINAL");
    await using (var w = new TraceWriter(Path.Combine(folder, Disk.Log)))
    {
        w.Push(new(5, "frame", new(.1, .2), 1));
        w.Push(new(22, "frame", null, 2));
        w.Push(new(1000, "leftDown", new(.5, .7)));
        w.Push(new(4000, "move", Detail: "SENSITIVE"));
        w.Push(new(17600, "rightUp", new(.1, .4), Detail: "SENSITIVE"));
        w.Push(new(18200, "unknown", Detail: "SENSITIVE"));
    }
    long origin = s.StartUtc.ToUnixTimeMilliseconds();
    var web = WebTrace.Parse(JsonSerializer.Serialize(new
    {
        format = "reviewkit-web/1",
        events = new[]{
        new{utcMs=origin+17620,kind="longFrame",durationMs=120,label="https://invalid/SENSITIVE"},
        new{utcMs=origin-1,kind="error",durationMs=0,label="private"},
        new{utcMs=origin+125,kind="click",durationMs=0,label="OpenMenu"}}
    }), s);
    Check(web.Length == 2 && web[0].Ms == 125 && web[1].Label == null, "web · clock and free text blocked");
    var invalidLabel = WebTrace.Parse(JsonSerializer.Serialize(new
    {
        format = "reviewkit-web/1",
        events = new[] { new { utcMs = origin + 12, kind = "click", label = "Test\n" } }
    }), s);
    Check(invalidLabel.Single().Label == null, "web · reject labels with trailing newline");
    var dir = await Exporter.RunAsync(folder, s, new SampleWriter(), new(2, 3, Captions: captions, Web: web));
    using (var z = ZipFile.OpenRead(Path.Combine(dir, "review.zip")))
    {
        Check(z.Entries.Count == 8 && z.GetEntry("full.mp4") == null, "selective archive with expected files");
        Check(!z.Entries.Any(e => e.FullName.Contains('/') || e.FullName == "session.json"), "no local paths");
        var index = JsonSerializer.Deserialize<IndexFile>(File.ReadAllText(Path.Combine(dir, "index.json")), Disk.Compact)!;
        Check(index.Items[1].Web.Single().Ms == 120 && index.Items[1].Web.Single().DurationMs == 120, "web events rebased to clip");
        Check(index.Items[0].Observations == new Stats(2, 17, 1), "callback metrics per clip");
        Check(index.Items[1].Captions.Single().From == 0, "captions in correct clip");
        var lines = File.ReadAllLines(Path.Combine(dir, "R002.jsonl"));
        Check(lines.Length == 1 && JsonSerializer.Deserialize<Trace>(lines[0], Disk.Compact)!.Ms == 100, "event filters and relative time");
        Check(!Directory.GetFiles(dir).Where(f => !f.EndsWith(".zip")).Any(f => File.ReadAllText(f).Contains("SENSITIVE")), "local name, field, note and event exclusions");
        Check(File.ReadAllText(Path.Combine(dir, "REVIEW.md")).Contains("Move café to the right"), "Unicode notes remain readable");
    }
    await Reject<InvalidOperationException>(() => Exporter.RunAsync(folder, s, new SampleWriter(), new(CopyFullVideo: true)), "master disabled for excluded notes");
    var terminalPath = Path.Combine(root, "trace.jsonl");
    File.WriteAllLines(terminalPath, ["""{"format":"reviewkit-terminal/1"}""",
        JsonSerializer.Serialize(new { utcMs = origin + 450, kind = "terminalError", text = "SENSITIVE" }),
        JsonSerializer.Serialize(new { utcMs = origin + 20000, kind = "terminalLine" })]);
    var webPath = Path.Combine(root, "trace.json");
    File.WriteAllText(webPath, JsonSerializer.Serialize(new {format = "reviewkit-web/1", dropped = 9, events = new[] {
        new {utcMs=origin+200,kind="consoleWarn",label="SENSITIVE",status=401},
        new {utcMs=origin+210,kind="consoleWarn",label="SENSITIVE",status=401},
        new {utcMs=origin+300,kind="fetch",label="SENSITIVE",status=502},
        new {utcMs=origin+310,kind="xhr",label="SENSITIVE",status=200}}}));
    var joined = WebTrace.ReadFiles([terminalPath, webPath],s, out var lost);
    Check(lost == 9, "count missing web events");
    Check(joined.Length == 5 && joined.Last().Ms == 450 && joined.Count(e => e.Problem) == 4 &&
        joined[0].Status == null && joined[2].Status == 502 && joined.All(e => e.Label == null), "console, HTTP and terminal synced without free text");
    await Reject<InvalidOperationException>(() => Task.FromResult(WebTrace.ReadFiles([terminalPath], new Session { Source = "import" })), "no implicit clock for imported MP4");
    await Reject<InvalidDataException>(() => Task.FromResult(WebTrace.ReadFiles([Path.Combine(folder,Disk.Log)],s)), "raw log rejected");
    var lite = new ExportOptions(2, 3, Captions: captions, Web: joined, Context: new string('A', 700), Package: Package.Text);
    var shortDir = await Exporter.RunAsync(folder,s,new SampleWriter(true),lite);
    var summary = File.ReadAllText(Path.Combine(shortDir, "REVIEW.md"));
    using (var z = ZipFile.OpenRead(Path.Combine(shortDir, "review.zip")))
        Check(z.Entries is [{ FullName: "REVIEW.md" }] && !summary.Contains("SENSITIVE") && !summary.Contains(".mp4") &&
            summary.Contains("×2") && summary.Contains("HTTP 502") && summary.Contains("Terminal") &&
            summary.Contains("[excerpt]") && summary.Contains("Arrow"), "text summary without transcoding, with coordinates, groups and limits");
    await Reject<InvalidOperationException>(() => Exporter.RunAsync(folder,s,new SampleWriter(),lite with {CopyFullVideo=true}), "summary incompatible with master video");
    var overlap = new Session { DurationMs = 5000 };
    overlap.Add(100, Category.Note);
    overlap.Add(400, Category.Note);
    var compact = Brief.Build(overlap, Timeline.Plan(overlap, 1, 1), lite with { Captions = [new Cue(50, 900, "EXAMPLE")] });
    Check(compact.Split("EXAMPLE").Length == 2 && compact.Split("Terminal").Length == 2 &&
        compact.IndexOf("Terminal") > compact.IndexOf("R002"), "unique captions and events across overlaps");
    var sharedWords = new Session { DurationMs = 35000, EventsLost = 11 };
    sharedWords.Add(10000, Category.Bug, new string('A', 1900));
    sharedWords.Add(18000, Category.Bug, "Delay");
    sharedWords.Add(14000, Category.Note, "SENSITIVE").Include = false;
    var parts = Timeline.Plan(sharedWords, 8, 12);
    var words = lite with { Captions = [new Cue(8000, 11000, new string('Z',505)), new Cue(17500,18500,"save failed")] };
    var prose = Brief.Build(sharedWords, parts, words);
    Check(prose.Contains("save failed") && prose.IndexOf("save failed") > prose.IndexOf("## R002") &&
        !prose.Contains("SENSITIVE") && prose.Contains("[excerpt]"), "cue near second marker retained despite long first cue");
    var tie = words with { Captions = [new Cue(13000,15000,"tie"), new Cue(17100,17200,new string('X',491)),
        new Cue(17400,17600,"previous"), new Cue(17990,18100,"next")] };
    var firstOnly = Brief.Build(sharedWords, parts, tie, "R001");
    var secondOnly = Brief.Build(sharedWords, parts, tie, "R002");
    Check(firstOnly.Contains("tie") && !secondOnly.Contains("tie") && !secondOnly.Contains("R001") &&
        secondOnly.IndexOf("previous") < secondOnly.IndexOf("next") && secondOnly.Contains("Omitted cues · 1"),
        "ties favor the first included marker, closest captions in chronological order");
    var noise = Enumerable.Range(1, 120).Select(i => new WebEvent(17500 + i, "http", "Call" + i, 80, 200))
        .Append(new(17950,"fetch",null,301,500)).ToArray();
    var noisy = words with { DiagnosticsLost = lost, Web = noise };
    var capped = Brief.Build(sharedWords, parts, noisy, budget: 2000);
    int bytes = Encoding.UTF8.GetByteCount(capped[..capped.IndexOf("HTTP 500",StringComparison.Ordinal)]);
    Console.WriteLine($"First HTTP 500 evidence at {bytes} UTF-8 bytes · copy {capped.Length} characters");
    Check(bytes < 2048 && capped.Length <= 2000 && capped.Contains("R002 ~00:00:17.950") &&
        capped.Contains("Limit reached") && capped.Contains("session 11, attached traces 9") &&
        Brief.Build(sharedWords, parts, noisy, "R002").Contains("Other groups omitted · 115"), "budget and HTTP error priority across repeated groups");
    using (File.Open(Path.Combine(folder,Disk.Log), FileMode.Open, FileAccess.Read, FileShare.None))
        Check(Directory.Exists(await Exporter.RunAsync(folder,s,new SampleWriter(true),lite)), "summary skips the mouse log");
    Check(Path.GetFileName(Disk.Archive(root)) == "ClueTape" &&
        Directory.CreateDirectory(Path.Combine(root,"OrmaLoop")).FullName == Disk.Archive(root) &&
        Directory.CreateDirectory(Path.Combine(root,"ReviewKit")).FullName == Disk.Archive(root), "new and previous libraries");
    string library = Disk.Archive(root);
    using (Disk.BeginReview(library))
        Check(File.Exists(Path.Combine(library,".ormaloop.lock")), "previous editors see the same lease");
    var vault = Disk.Create(root);
    using (Disk.BeginReview(vault))
        await Reject<IOException>(() => Task.FromResult(Disk.BeginReview(vault)), "second editor blocked to prevent overwriting rules");
    using (Disk.BeginReview(vault)) Check(true,"reopening after editor closes");
    var safe = new Session { DurationMs = 30000, VideoWidth = 3840, VideoHeight = 2160, Pointer = true, EventOffsetMs = 100 };
    safe.Add(9000, Category.Note, "Before");
    var secret = safe.Add(10000, Category.Bug, "CONFIDENTIAL");
    var after = safe.Add(12000, Category.Bug, "After");
    var stale = Timeline.Plan(safe, 8, 12);
    safe.Protect(10000, 12000);
    safe.Protect(11000, 11500);
    Disk.Save(vault,safe);
    var copy = Disk.Load(vault);
    Check(copy.Schema == 2 && !secret.Include && safe.Shared(after) && Timeline.Plan(copy,8,12).Length == 2 &&
        !copy.Add(11000,Category.Note).Include, "excluded in overlapping windows and new private markers");
    var filtered = new ExportOptions(Captions: [new Cue(8000,13000,"CONFIDENTIAL")], Context: "CONFIDENTIAL",
        Web: [new(11000,"http","CONFIDENTIAL",50,503)], Package: Package.Text);
    await Reject<InvalidOperationException>(() => Task.FromResult(Brief.Build(safe,stale,filtered)), "stale plan rejected after adding a private range");
    copy.Schema = 1;
    await Reject<InvalidDataException>(() => Task.FromResult(Timeline.Plan(copy,8,12)), "reject incompatible protection schema");
    secret.Include = true;
    foreach (var format in new[] { Package.Clips, Package.Images })
        await Reject<InvalidOperationException>(() => Exporter.RunAsync(vault,safe,new SampleWriter(true),filtered with { Package = format }),
            "protection before renderer " + format);
    var sealedDir = await Exporter.RunAsync(vault,safe,new SampleWriter(true),filtered);
    using (var z = ZipFile.OpenRead(Path.Combine(sealedDir,"review.zip")))
    {
        using var entry = new StreamReader(z.Entries.Single().Open());
        var sharedText = entry.ReadToEnd();
        Check(z.Entries.Single().FullName == "REVIEW.md" && sharedText.Contains("Before") && sharedText.Contains("After") &&
            !sharedText.Contains("CONFIDENTIAL") && !sharedText.Contains("503"), "protected ZIP · outside notes only without SRT, traces, context or private marker");
    }
    secret.Include = false;
    foreach (var range in safe.PrivateRanges!.ToArray()) safe.Unprotect(range);
    Check(!safe.Protected && safe.Schema == 1 && !secret.Include, "removing a range does not re-enable a private marker");
    var two = Timeline.Plan(safe,8,12);
    var small = new ExportOptions(WithEvents:false, Allowance:Allowance.Small);
    var sizes = Delivery.Estimate(safe,two,small with {Package=Package.Images});
    Check(sizes is { Images:2, Pixels:1179648, VideoMs:0 } && Delivery.Estimate(safe,two,small).VideoMs == 40000,
        "resized pixels and total duration with overlaps");
    sizes.Check(small);
    foreach (var over in new[] { sizes with { Characters = 2001 }, sizes with { Signals = 51 }, sizes with { Pixels = 2500001 },
        sizes with { Images = 3 }, sizes with { VideoMs = 15001 } })
        await Reject<InvalidOperationException>(() => Task.Run(() => over.Check(small)), "threshold · " + over.Summary);
    await Reject<InvalidOperationException>(() => Exporter.RunAsync(vault,safe,new SampleWriter(true),small), "block before rendering above limit");
    await Reject<InvalidOperationException>(() => Exporter.RunAsync(vault,safe,new SampleWriter(true),small with { WithEvents=true, Allowance=Allowance.Medium }),
        "full log blocked with limits");
    var trail = Path.Combine(vault,Disk.Log);
    File.WriteAllLines(trail,new[] { 10200, 10500, 10800, 12500 }.Select(t =>
        JsonSerializer.Serialize(new Trace(t,"leftDown",new(.3,.4)),Disk.Compact)));
    var steps = new ExportOptions(Web:[new(10600,"http","Save",80,500), new(12100,"error",null,0,null)], DiagnosticsLost:1);
    var prior = ReviewTools.Earlier(trail,safe,steps,12000,default);
    Check(prior.Choices.Select(x => x.Ms).SequenceEqual([12000L,10900L,10600L]) && prior.Status.Contains("Repeated") &&
        prior.Status.Contains("Incomplete"), "repeated clicks corrected for offset, errors, incomplete data and future filtering");
    var click = prior.Choices[1];
    Check(ClickResponse.Available(safe,click) && click.Cursor == new UV(.3,.4) &&
        !ClickResponse.Available(safe.SavedNotes(), click) &&
        !ClickResponse.Available(safe,prior.Choices[2]) && !ClickResponse.Available(safe,click with {Ms=10}) &&
        !ClickResponse.Available(safe,click with {Ms=safe.DurationMs-1200}), "sample window needs an observable click and both sides");
    var rgb = new byte[192*108*3];
    var adjacent = new byte[rgb.Length];
    for (int y=51; y <= 57; y++)
        for (int x=93; x <= 99; x++) adjacent[(y*192+x)*3] = 220;
    Check(!ClickResponse.Changed(rgb,adjacent,192,108,new(.5,.5)) && !ClickResponse.Changed(rgb,rgb,192,108,null),
        "ignore a known cursor neighborhood and unchanged frames");
    for (int y=12; y<20; y++)
        for (int x=16; x<23; x++) adjacent[(y*192+x)*3+2] = 110;
    Check(ClickResponse.Changed(rgb,adjacent,192,108,new(.5,.5)), "small dense local change detected away from the cursor");
    var observed = steps with {Sources=[new("W1","Web",1,1,false,false)]};
    var reaction = ClickResponse.Describe(safe,click,observed,[true,false,false]);
    Check(reaction.Contains("+150 ms") && reaction.Contains("initial one") && reaction.Contains("JS error") &&
        reaction.Contains("filters active") && reaction.Contains("console capture off") && reaction.Contains("Events missing") &&
        !reaction.Contains("Save"), "transient difference, only following events, disabled channels and dropped data");
    Check(ClickResponse.Describe(safe,click,new(),[false,false,false]).Contains("No clear change") &&
        ClickResponse.Describe(safe,click,new(),[false,true,true]).Contains("Last sample differs"),"unchanged and sustained change signals");
    var guarded = new Session {DurationMs=30000};
    guarded.Protect(100,300);
    await Reject<InvalidOperationException>(() => Task.FromResult(ClickResponse.Describe(guarded,click,new(),[true,true,true])),
        "visual sample report blocked for a protected session");
    var firstExport = await Exporter.RunAsync(vault,safe,new SampleWriter(),steps);
    safe.SetDetail(LogDetail.Clicks);
    safe.FramesObserved = 12;
    var clickDir = await Exporter.RunAsync(vault,safe,new SampleWriter(),steps);
    Check(ClickResponse.Describe(safe,click,new(),[false,false,false]).Contains("Few video updates") &&
        File.ReadAllText(Path.Combine(clickDir,"REVIEW.md")).Contains("Few video updates") &&
        JsonSerializer.Deserialize<IndexFile>(File.ReadAllText(Path.Combine(clickDir,"index.json")),Disk.Compact)!.FewUpdates,
        "infrequent visual updates qualify click samples and clip evidence");
    safe.FramesObserved = 0;
    Check(File.ReadAllText(Path.Combine(clickDir,"REVIEW.md")).Contains("frame times not logged") &&
        !File.ReadAllText(Path.Combine(clickDir,"REVIEW.md")).Contains("0 video callbacks"), "missing frame metrics are not reported as zero");
    safe.SetDetail(LogDetail.Markers);
    var minimal = await Exporter.RunAsync(vault,safe,new SampleWriter(),steps);
    Check(!Directory.EnumerateFiles(minimal,"*.jsonl").Any(), "markers-only ignores any stale log");
    safe.SetDetail(LogDetail.Full);
    var previous = JsonSerializer.Deserialize<IndexFile>(File.ReadAllText(Path.Combine(firstExport,"index.json")),Disk.Compact)!;
    after.Note = "Changed";
    safe.Add(2000,Category.Note,"New");
    var delta = ReviewTools.Compare(previous,safe,steps);
    Check(delta.Contains("R001 · new") && delta.Contains("R003 · note") && !delta.Contains("CONFIDENTIAL"),
        "stable IDs after renumbering");
    var rerun = new Session { DurationMs=40000 };
    rerun.Add(10000,Category.Note,"Before");
    rerun.Add(13600,Category.Bug,"After");
    var changed = ReviewTools.Compare(previous,rerun,new(Web:[new(10800,"http","Save",90,200)]));
    Check(changed.Contains("600 ms") && changed.Contains("Save +10 ms") && changed.Contains("Matched 2"),
        "different runs · unique matches, relative offset and peak duration");
    var pathA = previous with { Items = [previous.Items[0] with { Web = [
        new(400,"click","Open",0,null,"W3"), new(530,"route","Cart",0,null,"W3"),
        new(840,"mark","PRIVATE",0,null,"W3"), new(900,"http","Submit",130,500,"W3")] }] };
    var pathB = new ExportOptions(Web:[
        new(9800,"click","Open",0,null,"W1"), new(9980,"route","Cart",0,null,"W1"),
        new(10420,"mark","Ready",0,null,"W1"), new(10450,"http","Submit",90,200,"W1")]);
    var different = ReviewTools.Compare(pathA,rerun,pathB);
    Check(different.Contains("first differing action #3") && different.Contains("now mark Ready") &&
        different.Contains("Submit HTTP 500 → 200") && !different.Contains("PRIVATE"),
        "compare ordered actions and response status without copying prior-only labels");
    var samePath = pathB with { Web = [pathB.Web![0],pathB.Web[1],pathB.Web[2] with { Label="PRIVATE" }] };
    var alignedSteps = ReviewTools.Compare(pathA, rerun, samePath);
    Check(alignedSteps.Contains("Cart → PRIVATE +130 ms") && !alignedSteps.Contains("first differing action"),
        "step intervals ignore the starting clock");
    var ambiguousSteps = ReviewTools.Compare(pathA,rerun,pathB with { Web = [..pathB.Web!,new(10500,"click","Retry",0,null,"W2")] });
    Check(ambiguousSteps.Contains("multiple action traces") && !ambiguousSteps.Contains("first differing action"),
        "no action alignment across ambiguous sources");
    var largeComparison = string.Concat(Enumerable.Repeat(different, 40));
    var excerpt = ReviewTools.ComparisonPreview(largeComparison,2000);
    Check(excerpt.Length <= 2000 && excerpt.Contains("More changes omitted") && excerpt.Contains("does not prove a fix") &&
        ReviewTools.ComparisonPreview(largeComparison,int.MaxValue)==largeComparison, "bounded comparison keeps caveats");
    rerun.Add(20000,Category.Bug,"After");
    Check(ReviewTools.Compare(previous,rerun,new()).Contains("Matched 1"), "no match for ambiguous notes");
    hidden.Include = true;
    await Reject<InvalidOperationException>(() => Exporter.RunAsync(folder, s, new SampleWriter(), new(WithSound: false, CopyFullVideo: true)), "master blocked without audio");
    var full = await Exporter.RunAsync(folder, s, new SampleWriter(), new(WithEvents: false, CopyFullVideo: true));
    Check(File.ReadAllText(Path.Combine(full, "full.mp4")) == "ORIGINAL" && !Directory.EnumerateFiles(full, "*.jsonl").Any(), "explicit master video, events off");
    var shared = await Exporter.RunAsync(folder, s, new SampleWriter(), new());
    Check(File.ReadAllText(Path.Combine(shared, "R002.jsonl")).Contains("rightUp") && File.ReadAllText(Path.Combine(shared, "R003.jsonl")).Contains("rightUp"), "events in overlapping segments");
    await Reject<IOException>(() => Exporter.RunAsync(folder, s, new SampleWriter(true), new()), "renderer error propagated");
    await Reject<OperationCanceledException>(() => Exporter.RunAsync(folder, s, new SampleWriter(), new(), token: new CancellationToken(true)), "cancel before publication");
    Check(!Directory.GetDirectories(folder, "*.partial").Any() && File.ReadAllText(original) == "ORIGINAL", "rollback leaves recording intact");
    var file = Path.Combine(folder, "parallel.jsonl");
    await using (var writer = new TraceWriter(file, 64))
    {
        Parallel.For(0, 10000, i => writer.Push(new(i, "frame", Frame: i)));
        await writer.DisposeAsync();
        Check(File.ReadLines(file).LongCount() + writer.Lost == 10000, "concurrency, backpressure and loss counts");
    }
    Check(restored.EventOffsetMs == 0 && !File.ReadAllText(Path.Combine(folder, Disk.Manifest)).Contains("eventOffsetMs"),
        "schema 1 session without offset");
    restored.EventOffsetMs = 900;
    Disk.Save(folder, restored);
    var corrected = Disk.Load(folder);
    var aligned = await Exporter.RunAsync(folder, corrected, new SampleWriter(), new(2, 3));
    var alignedEvents = File.ReadAllLines(Path.Combine(aligned, "R002.jsonl"));
    Check(alignedEvents.Length == 1 && JsonSerializer.Deserialize<Trace>(alignedEvents[0], Disk.Compact)!.Ms == 1000 &&
        File.ReadAllText(Path.Combine(folder, Disk.Log)).Contains("17600"), "offset applied once, original log intact");
    corrected.EventOffsetMs = -1;
    await Reject<InvalidDataException>(() => Task.Run(corrected.Validate), "negative offset rejected");
    if (args.Length == 3 && args[0] == "--media")
    {
        var path = Path.GetFullPath(args[2]);
        var recording = Path.Combine(root, "sample video.mp4");
        File.Copy(path, recording);
        var adjusted = Path.Combine(root,"adjusted sample.mp4");
        var copier = new FfmpegWriter(Path.GetFullPath(args[1]),recording);
        await copier.CopyForWindowsAsync(adjusted, default);
        Check(new FileInfo(adjusted).Length > 0 && File.ReadAllBytes(recording).SequenceEqual(File.ReadAllBytes(path)),
            "MP4 timing copy preserves the input");
        await Reject<IOException>(() => copier.CopyForWindowsAsync(adjusted,default), "Timing adjustment refuses to overwrite an existing file");
        await Reject<OperationCanceledException>(() => copier.CopyForWindowsAsync(Path.Combine(root,"cancel.mp4"),new(true)), "Cancel MP4 timing copy");
        var unreadable = Path.Combine(root,"PRIVATE_FILE.mp4");
        File.WriteAllText(unreadable,"Invalid synthetic media");
        try
        {
            await new FfmpegWriter(Path.GetFullPath(args[1]),unreadable)
                .CopyForWindowsAsync(Path.Combine(root,"invalid-output.mp4"), default);
            throw new InvalidDataException("A text file was accepted as an MP4.");
        }
        catch (InvalidOperationException ex)
        {
            Check(ex.Message.StartsWith("FFmpeg exited") && !ex.Message.Contains("PRIVATE_FILE") &&
                !File.Exists(Path.Combine(root,"invalid-output.mp4")), "Invalid MP4 keeps filenames and diagnostics out of errors");
        }
        var real = new Session { DurationMs = 5000, Source = "import" };
        real.Add(2100, Category.Interface, "Test");
        real.Add(4999, Category.Note, "Last frame");
        foreach (var sound in new[] { true, false })
        {
            var rendered = await Exporter.RunAsync(root, real, new FfmpegWriter(Path.GetFullPath(args[1]), recording),
                new(1, 1, false, sound));
            var probe = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1]))!, OperatingSystem.IsWindows() ? "ffprobe.exe" : "ffprobe");
            foreach (var segment in Timeline.Plan(real, 1, 1))
            {
                var movie = Path.Combine(rendered, segment.Id + ".mp4");
                var start = new System.Diagnostics.ProcessStartInfo(probe)
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    ArgumentList = { "-v", "error", "-show_entries", "stream=codec_type:format=duration", "-of", "json", movie }
                };
                using var process = System.Diagnostics.Process.Start(start)!;
                using var info = JsonDocument.Parse(await process.StandardOutput.ReadToEndAsync());
                await process.WaitForExitAsync();
                var streams = info.RootElement.GetProperty("streams").EnumerateArray().Select(e => e.GetProperty("codec_type").GetString()).ToArray();
                var duration = double.Parse(info.RootElement.GetProperty("format").GetProperty("duration").GetString()!, System.Globalization.CultureInfo.InvariantCulture);
                Check(streams.Contains("video") && streams.Contains("audio") == sound && Math.Abs(duration - segment.Length / 1000d) < .08, $"MP4 {segment.Id} · audio={sound} · verified duration");
                Check(File.ReadAllBytes(Path.Combine(rendered, segment.Id + ".png")).Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }), "valid PNG even at video end");
            }
        }
    }
    await AgentTests.Run(root, Check);
    Console.WriteLine($"OK · {passed} checks");
}
finally { Directory.Delete(root, true); }

sealed class SampleWriter(bool fail = false) : IMediaWriter
{
    public Task WriteAsync(Segment segment, string movie, string image, bool audio, CancellationToken token)
    {
        if (fail)
            throw new IOException("Test error");
        File.WriteAllText(movie, "stub");
        File.WriteAllText(image, "stub");
        return Task.CompletedTask;
    }
}
