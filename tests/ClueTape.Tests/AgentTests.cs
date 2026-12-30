using ClueTape.Core;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

internal static class AgentTests
{
    internal static async Task Run(string root, Action<bool,string> check)
    {
        async Task Blocked<T>(Func<Task> run, string name) where T : Exception
        {
            try { await run(); }
            catch (T) { check(true, name); return; }
            throw new Exception(name);
        }

        var folder = Disk.Create(root);
        var settings = Path.Combine(root,"local-settings");
        Directory.CreateDirectory(settings);
        File.WriteAllText(Path.Combine(settings,"startup.json"),"{\"fps\":30}");
        check(StartupSetup.Load(settings).Shortcuts, "existing setup keeps default shortcut behavior");
        check(Session.MinutesLeft(1_000_000_000,1000,4,false) == 0 &&
            Session.MinutesLeft(2_000_000_000,1000,10,false) == 12 &&
            Session.MinutesLeft(2_000_000_000,1000,30,false) == 4 &&
            Session.MinutesLeft(2_000_000_000,1000,4,true) < Session.MinutesLeft(2_000_000_000,1000,4,false),
            "storage estimate respects the reserve, audio and bitrate");
        var startup = new StartupSetup(60,18,false,false,LogDetail.Sampled,AgentProfile.Technical,false,true,false,5000);
        var previous = Path.Combine(settings,"OrmaLoop");
        var current = Path.Combine(settings,"ClueTape");
        startup.Save(previous);
        check(StartupSetup.Load(current) == startup && !Directory.Exists(current), "read the previous setup without moving it");
        new StartupSetup().Save(current);
        check(StartupSetup.Load(current) == new StartupSetup() && StartupSetup.Load(previous) == startup, "new setup takes precedence");
        startup.Save(settings);
        check(StartupSetup.Load(settings) == startup, "restore non-audio preferences");
        await Blocked<InvalidDataException>(() =>
        {
            (startup with { Detail=(LogDetail)500 }).Save(settings);
            return Task.CompletedTask;
        },"unsupported settings cannot replace the last setup");
        check(StartupSetup.Load(settings) == startup, "last setup is intact");
        // Minimal movie header, payload and optional random-access trailer.
        byte[] fixture = Convert.FromHexString(
            "000000246D6F6F760000001C6D766864000000000000000000000000000003E80000157C" +
            "0000000C6D64617411223344000000186D667261000000106D66726F0000000000000018");
        var fresh=Path.Combine(folder,"synthetic-finish.mp4");
        File.WriteAllBytes(fresh,fixture);
        FragmentRecovery.FinishNewCapture(fresh);
        var finishedBytes=File.ReadAllBytes(fresh);
        "free"u8.CopyTo(fixture.AsSpan(fixture.Length-20));
        check(finishedBytes.SequenceEqual(fixture) && FragmentRecovery.ClosedIndex(fresh),
            "new recording retains all payload bytes and its completion footer");
        FragmentRecovery.FinishNewCapture(fresh);
        check(File.ReadAllBytes(fresh).SequenceEqual(fixture),"repeated finalization is inert");
        File.WriteAllBytes(fresh,fixture[..^1]);
        FragmentRecovery.FinishNewCapture(fresh);
        check(!FragmentRecovery.ClosedIndex(fresh) && File.ReadAllBytes(fresh).SequenceEqual(fixture[..^1]),
            "unfinished tail cannot be finalized");
        var damaged = Path.Combine(folder,"damaged.mp4");
        File.WriteAllBytes(damaged, [0,0,0,20,109,111,111,102,0,1,2]);
        var destination = Path.Combine(folder,"recovered.mp4");
        await Blocked<InvalidDataException>(()=>FragmentRecovery.CopyAsync(damaged,destination,default),
            "an incomplete header cannot produce recovered media");
        check(!File.Exists(destination) && !FragmentRecovery.ClosedIndex(damaged),"failed recovery leaves no partial output");
        var failedCapture = new Session {DurationMs=9000,PendingVideo=true,Fragmented=true,Pointer=true};
        failedCapture.Add(500,Category.Bug,"First").Include=false;
        failedCapture.Add(800,Category.Note,"Next");
        failedCapture.Add(5000,Category.Note,"Late");
        var partial = failedCapture.PartialCopy(5000);
        check(partial.Id != failedCapture.Id && partial.Recovered && !partial.Pointer && !partial.PendingVideo &&
            partial.Markers.Count == 2 && !partial.Markers[0].Include && failedCapture.Markers[2].AtMs == 5000 &&
            AgentPack.Prepare(partial,new(),new()).Index.Contains("recovered part"),"recovery never clamps a late marker or reuses the original ID");
        failedCapture.Protect(1,2);
        await Blocked<InvalidOperationException>(()=>Task.FromResult(failedCapture.PartialCopy(5000)),"partial recovery cannot bypass privacy");
        var local = new Session { DurationMs=4000 };
        var chosen = local.Add(500,Category.Note);
        var resume = new ReviewState(local.Id,6000,chosen.Id,"DRAFT","503",1,"W1",true);
        resume.Save(folder,local);
        check(ReviewState.Load(folder,local) == (resume with {Playhead=3999}) &&
            ReviewState.Load(folder,new Session {DurationMs=4000}) == null,"restore local filters, clamp playhead and reject unrelated state");
        local.Protect(1,2);
        resume.Save(folder,local);
        check(ReviewState.Load(folder,local) == null && !File.ReadAllText(Path.Combine(folder,".cluetape-review.json")).Contains("DRAFT"),
            "private review drops local draft and filter history");
        var rate = new Session { DurationMs = 9000, EventOffsetMs = 1000, TargetFps = 30, FramesObserved = 60 };
        rate.Add(3000,Category.Bug,"Click did not appear to work");
        var normal = AgentPack.Prepare(rate,new(),new());
        const string caution = "Few video updates";
        check(!normal.Index.Contains(caution) && !normal.Chat!.Contains(caution), "use active time after the initial offset for update rate");
        rate.FramesObserved--;
        var slow = AgentPack.Prepare(rate,new(),new());
        check(slow.Index.Contains(caution) && slow.Chat!.Contains(caution) &&
            Brief.Build(rate,Timeline.Plan(rate,1,1),new()).Contains(caution) &&
            !JsonSerializer.Serialize(rate,Disk.Compact).Contains("fewUpdates"), "report infrequent updates without changing the saved session format");
        var rateChange = AgentPack.Prepare(rate,new(),new(Since:normal.Reference));
        check(rateChange.Index.Contains(caution) && rateChange.Count == 0, "include a changed update warning even with unchanged cards");
        rate.Source = "import";
        check(!AgentPack.Prepare(rate,new(),new()).Index.Contains(caution), "imported movies have no measured capture rate");
        rate.Source = "window";
        rate.Protect(1,2);
        check(!AgentPack.Prepare(rate,new(),new()).Index.Contains(caution), "private sessions do not expose capture performance");
        var data = new Session { VideoWidth = 2560, VideoHeight = 1440, DurationMs = 410000, EventOffsetMs = 50, EventsLost = 2 };
        data.SetDetail(LogDetail.Clicks);
        for (int i = 0; i < 160; i++)
            data.Add(2000 + i * 2500, Category.Note, $"Step {i} " + string.Concat(Enumerable.Repeat("💡à🧭", 18)));
        var bug = data.Markers.Last();
        bug.Kind = Category.Bug;
        bug.Expected = "Should save";
        bug.Note = "Cannot save";
        bug.Outcome = Outcome.Reproduced;
        data.Markers[60].Shapes.Add(new(Ink.Arrow, new(.1,.2), new(.3,.4)));
        data.Add(403000, Category.Bug, "PRIVATE").Include = false;
        var events = Enumerable.Range(0, 19996).Select(i =>
            new WebEvent(2000 + (i % 159) * 2500 + i % 61, "consoleWarn", null, 0, null)).ToList();
        events.AddRange([new(bug.AtMs-350,"click","Save",0,null), new(bug.AtMs-310,"mark","Submit",0,null),
            new(bug.AtMs-250,"fetch",null,301,500), new(bug.AtMs-200,"fetch",null,120,500)]);
        data.LocalName = "PRIVATE local label";
        var opts = new ExportOptions(1,1,Web:events,DiagnosticsLost:3,Context:"Panel sample",
            Captions:[new(bug.AtMs - 50,bug.AtMs + 50,"Speech sample")]);
        var profile = new AgentOptions(Signals:AgentSignals.Context);
        var log = Path.Combine(folder,Disk.Log);
        File.WriteAllLines(log,Enumerable.Range(1,4).Select(n => JsonSerializer.Serialize(
            new Trace(bug.AtMs - 50 - n * 10,"leftDown",new(.6,.4),Detail:"PRIVATE"),Disk.Compact)));
        var timer = Stopwatch.StartNew();
        var prepared = AgentPack.Prepare(data,opts,profile);
        timer.Stop();
        check(!prepared.Files.Values.Any(text => text.Contains("PRIVATE")) && !prepared.Chat!.Contains("PRIVATE") &&
            !Brief.Build(data,Timeline.Plan(data,1,1),opts).Contains("PRIVATE"),
            "library names stay out of both summaries and the assistant handoff");
        int bytes = Encoding.UTF8.GetByteCount(prepared.Index[..prepared.Index.IndexOf("HTTP 500",StringComparison.Ordinal)]);
        Console.WriteLine($"160 markers and 20,000 events · {timer.ElapsedMilliseconds} ms · {bytes} bytes before HTTP 500 · index {prepared.FirstBytes} bytes");
        check(bytes < 512 && prepared.Index.Contains("R160.md") && prepared.Index.Contains("errors 2") &&
            prepared.Index.Contains("lost 2") && prepared.Index.Contains("omitted 3"), "first error, frequency and losses on opening page");
        foreach (var level in Enum.GetValues<AgentProfile>())
        {
            var pack = AgentPack.Prepare(data,opts,profile with { Profile=level });
            check(pack.Chat != null && !pack.Chat.Contains(".md") && !pack.Chat.Contains("PRIVATE") &&
                pack.Chat.Contains("HTTP 500") && pack.Chat.Contains("R160") && pack.Chat.Contains("omitted IDs") &&
                Encoding.UTF8.GetByteCount(pack.Chat) <= pack.PageLimit, $"standalone chat {level} · UTF-8 limit, IDs and error");
            var pages = pack.Files.Where(p => p.Key == "REVIEW.md" || p.Key.StartsWith("INDEX-")).ToArray();
            var index = string.Concat(pages.Select(p => p.Value));
            check(pages.Length > 1 && pages.All(p => Encoding.UTF8.GetByteCount(p.Value) <= pack.PageLimit) &&
                pages.Skip(1).All(p => index.Contains(p.Key)) &&
                Enumerable.Range(1,160).All(n => index.Split($"R{n:D3}.md").Length == 2), $"index {level} · bounded UTF-8 pages and 160 IDs");
        }
        check(prepared.Files["R160.md"].Contains("Submit") && !prepared.Files["R160.md"].Contains("click Save") &&
            prepared.Files["R160.md"].Contains("Should save") && prepared.Files["R160.md"].Contains("Reproduced") &&
            prepared.Files["R160.md"].Contains("×2") && prepared.Files["R160.md"].Contains("Speech sample"),
            "grouped error, preceding event, expected and actual results");
        var focus = AgentPack.Prepare(data,opts,profile with { Only=["R160"], IncludeSpeech=false, IncludeContext=false, Signals=AgentSignals.Off });
        check(focus.Files.Count == 2 && focus.Files.All(f => !f.Value.Contains("Speech") && !f.Value.Contains("HTTP") &&
            !f.Value.Contains("Panel") && !f.Value.Contains("R001") && !f.Value.Contains("PRIVATE")) && focus.Reference == null,
            "only the requested ID without SRT, diagnostics or context");
        var pair = AgentPack.Prepare(data,opts,profile with { Only=["R001","R160"], IncludeContext=false });
        check(pair.Count == 2 && pair.Reference == null && pair.Files.Count == 3 && pair.Files.ContainsKey("R001.md") &&
            pair.Files.ContainsKey("R160.md") && pair.Chat!.Contains("HTTP 500") && !pair.Chat.Contains("R002"),
            "custom scope keeps IDs, ranks errors and cannot replace a full baseline");
        await Blocked<InvalidOperationException>(() => Task.FromResult(AgentPack.Prepare(data,opts,profile with { Only=["R001","R999"] })),
            "unknown marker never expands scope");
        await Blocked<InvalidOperationException>(() => Task.FromResult(AgentPack.Prepare(data,opts,profile with { Only=[] })),
            "empty scope never expands to all");
        var standalone = AgentPack.Prepare(data, opts with { Allowance=Allowance.Small },profile with {Profile=AgentProfile.Technical});
        check(standalone.Chat!.Length <= 2000 && standalone.Chat.Contains("HTTP 500") && !focus.Chat!.Contains("HTTP") &&
            !focus.Chat.Contains("Speech") && !focus.Chat.Contains("Panel"), "chat honors small budget and explicit exclusions");
        var wordy = new Session { DurationMs=4000, VideoWidth=640, VideoHeight=360 };
        var longNote = wordy.Add(1000,Category.Bug,"Spinner stuck " + new string('界',1200));
        longNote.Expected = "One more item in the cart " + new string('界',1100);
        var wordyInputs = new ExportOptions(1,1,Web:[new(914,"click","Save",0,null),new(992,"fetch",null,11,500)]);
        foreach (var level in Enum.GetValues<AgentProfile>())
        {
            var draft = AgentPack.Prepare(wordy,wordyInputs,profile with { Profile=level });
            check(draft.Chat!.Contains("Spinner stuck") && draft.Chat.Contains("Expected · One more item in the cart") &&
                draft.Chat.Contains("click Save") && draft.Chat.Contains("HTTP 500") && draft.Chat.Contains("Abridged 1") &&
                Encoding.UTF8.GetByteCount(draft.Chat) <= draft.PageLimit, $"oversized ticket preserves observed, expected and last action · {level}");
        }
        longNote.Note = "";
        check(AgentPack.Prepare(wordy,wordyInputs,profile).Index.Contains("Expected · One more item"),
            "an expectation is not presented as an observation");
        var otherInterval = AgentPack.Prepare(data,opts,profile with { Only=["R001"],Signals=AgentSignals.Context });
        check(otherInterval.Chat!.Contains("no matching errors") && !otherInterval.Chat.Contains("HTTP 500"),
            "attached diagnostics without a matching error are distinguished from an absent trace");
        var redactedData = new Session { DurationMs=4000, VideoWidth=640, VideoHeight=360 };
        var originalMarker = redactedData.Add(1000,Category.Bug,new string('X',396) + "Sensitive");
        originalMarker.Expected = "sensitive should be absent";
        var unmasked = new ExportOptions(1,1,Context:"Sensitive reference",Captions:[new(1000,1020,"Sensitive info")],
            Web:[new(1000,"http","Sensitive",20,504)]);
        var mask = profile with { Hide=["SENSITIVE"] };
        var masked = AgentPack.Prepare(redactedData,unmasked,mask);
        check(masked.Reference == null && !masked.Files.Values.Append(masked.Chat!).Any(s => s.Contains("Sens",StringComparison.OrdinalIgnoreCase)) &&
            masked.Files["R001.md"].Contains("[hidden]") && masked.Files["CONTEXT.md"].Contains("[hidden]") &&
            originalMarker.Note.EndsWith("Sensitive") && originalMarker.Expected.StartsWith("sensitive"),
            "mask before excerpts · notes, expected, SRT, web labels, context and chat without changing originals");
        var maskedExport = await masked.WriteAsync(folder,new Frames());
        using (var zip = ZipFile.OpenRead(Path.Combine(maskedExport.Folder,"review.zip")))
            check(zip.Entries.All(entry =>
            {
                using var reader = new StreamReader(entry.Open());
                return !reader.ReadToEnd().Contains("Sens",StringComparison.OrdinalIgnoreCase);
            }),"no hidden text anywhere in the ZIP");
        await Blocked<InvalidOperationException>(() => Task.FromResult(AgentPack.Prepare(redactedData,unmasked,mask with {Media=AgentMedia.Images})),
            "no media with text masks");
        await Blocked<InvalidOperationException>(() => Task.FromResult(AgentPack.Prepare(redactedData,unmasked,mask with {Hide=["R001"]})),
            "metadata collision is explicit");
        var split = Path.Combine(root,"split-clicks.jsonl");
        var line = JsonSerializer.Serialize(new Trace(bug.AtMs,"leftDown",new(.6,.4)),Disk.Compact);
        int middle = line.IndexOf("leftDown",StringComparison.Ordinal) + 3;
        var prefix = new string(' ',32768 - middle - 2) + "\r\n";
        File.WriteAllText(split, prefix + line + "\n" + line + "\r" + line + "\r\n" + line, Encoding.Unicode);
        var across = ClickMap.Read(split,data,1,1,default);
        check(AgentPack.Prepare(data,opts,profile,across).Files["R160.md"].Contains("Left clicks 4, last 3"),
            "Click parsing across block, BOM, CRLF and final line boundaries");
        await Blocked<OperationCanceledException>(() => Task.FromResult(ClickMap.Read(split,data,1,1,new(true))),
            "Cancel long click scans");
        var clickMap = ClickMap.Read(log,data,1,1,default);
        var smartReview=AgentPack.Prepare(data,opts,profile with { Smart=true },clickMap);
        using (var map = JsonDocument.Parse(smartReview.Files["timeline.json"]))
        {
            var incident = map.RootElement.GetProperty("items").EnumerateArray().Single(i=>i.GetProperty("id").GetString()=="R160");
            int first = Encoding.UTF8.GetByteCount(smartReview.Index[..smartReview.Index.IndexOf("HTTP 500",StringComparison.Ordinal)]);
            check(first<512 && smartReview.FirstBytes<=1024 && incident.GetProperty("clicks").GetArrayLength()==3 &&
                incident.GetProperty("events").GetArrayLength()>0 && incident.GetProperty("cue").GetArrayLength()>0 &&
                smartReview.Files[incident.GetProperty("card").GetString()!].Contains("Should save") &&
                !smartReview.Files.Values.Any(v=>v.Contains("PRIVATE")),
                "Smart Review links speech, clicks and errors with the selected observation");
            Console.WriteLine($"Smart Review · {first} bytes before HTTP 500 · {smartReview.FirstBytes} bytes first read");
        }
        var withMouse = AgentPack.Prepare(data,opts,profile,clickMap);
        check(withMouse.Files["R160.md"].Contains("Left clicks 4, last 3") &&
            withMouse.Files["R160.md"].Contains("(60,40)") && !withMouse.Files["R160.md"].Contains("PRIVATE"),
            "optional click summary without log text");
        var writer = new Frames();
        using (File.Open(log,FileMode.Open,FileAccess.Read,FileShare.None))
        {
            var text = await AgentPack.Prepare(data,opts,profile).WriteAsync(folder,writer);
            using var zip = ZipFile.OpenRead(Path.Combine(text.Folder,"review.zip"));
            check(writer.Calls == 0 && zip.Entries.Count == prepared.Files.Count && zip.Entries.All(entry =>
            {
                using var reader = new StreamReader(entry.Open());
                return entry.Name.EndsWith(".md") && reader.ReadToEnd() == prepared.Files[entry.Name];
            }), "text ZIP matches preview without renderer, raw traces or JSON");
        }
        var pictures = AgentPack.Prepare(data,opts,profile with { Media=AgentMedia.Important,MaxSide=512 });
        check(pictures.Size.Images == 2 && pictures.Size.Pixels == 2 * 512 * 288, "images for error and arrow only, aspect ratio preserved");
        var visuals = await pictures.WriteAsync(folder,writer);
        using (var zip = ZipFile.OpenRead(Path.Combine(visuals.Folder,"review.zip")))
        {
            var detail = zip.GetEntry("R160.md")!;
            using var reader = new StreamReader(detail.Open());
            check(visuals.Reused == 1 && visuals.Size.Pixels == 512 * 288 && writer.Calls == 2 &&
                writer.MaxSide == 512 && zip.Entries.Count(e => e.Name.EndsWith(".png")) == 1 &&
                reader.ReadToEnd().Contains("R061.png") && zip.GetEntry("R061.md") != null,
                "identical PNG reused with both markers intact");
        }
        var limited = AgentPack.Prepare(data,opts with { Allowance=Allowance.Small },profile with { Media=AgentMedia.Images });
        await Blocked<InvalidOperationException>(() => limited.WriteAsync(folder,writer), "handoff budget before rendering");
        check(writer.Calls == 2, "no rendering beyond the limit");
        await Blocked<OperationCanceledException>(() => pictures.WriteAsync(folder,writer,token:new(true)), "package cancellation");
        check(!Directory.EnumerateDirectories(folder,"*.partial").Any(), "no partial folders");
        long start = data.StartUtc.ToUnixTimeMilliseconds();
        string terminal = Path.Combine(root,"synthetic.jsonl");
        File.WriteAllLines(terminal, ["""{"format":"reviewkit-terminal/1"}""",
            JsonSerializer.Serialize(new { utcMs = start-1050, kind = "terminalError", text="PRIVATE" }),
            """{"utcMs":0,"kind":"summary","level":"Errors","filtered":500,"dropped":15}"""]);
        string browser = Path.Combine(root,"synthetic.json");
        File.WriteAllText(browser,JsonSerializer.Serialize(new { format="reviewkit-web/1", network=true, consoleLevels=false,
            detail="focus", filtered=25, dropped=2, events=new[]{ new { utcMs=start+2000, kind="fetch", status=503 } } }));
        var imported = new Session { Source="import", DurationMs=4000, StartUtc=data.StartUtc.AddYears(1) };
        var har = Path.Combine(root,"PRIVATE.har");
        var stamp = data.StartUtc.AddSeconds(2).ToOffset(TimeSpan.FromHours(2)).ToString("O");
        object RequestAt(string date, int status) => new
        {
            startedDateTime=date, time=148.67,
            request=new { method="PRIVATE", url="https://example.invalid/PRIVATE", headers=new[]{ new { name="PRIVATE", value="PRIVATE" } } },
            response=new { status, statusText="PRIVATE", content=new { text="PRIVATE" } },
            comment="PRIVATE"
        };
        var firstStamp = data.StartUtc.AddMilliseconds(1980).UtcDateTime.ToString("O");
        File.WriteAllText(har,JsonSerializer.Serialize(new { log=new { entries=new[]{RequestAt(stamp,503),RequestAt(firstStamp,0)} } }));
        var harBundle = WebTrace.Align(WebTrace.Inspect([har],data),data);
        check(harBundle.Events is [{Ms:1980, Status:null,Label:null,Track:"H1"},{Ms:2000,Status:503,Kind:"http",DurationMs:149}] &&
            harBundle.Events[0].Description.Contains("unavailable") && harBundle.Sources.Single().IsHar,
            "HAR · time zones, sorting, duration and unknown status");
        var harOptions = new ExportOptions(1,1,Web:harBundle.Events,Sources:harBundle.Sources);
        var harPack = AgentPack.Prepare(data,harOptions,new(Only:["R001"]));
        var harText = JsonSerializer.Serialize(harBundle,Disk.Compact) + string.Join("",harPack.Files.Values) + harPack.Chat;
        check(harPack.Chat!.Contains("HTTP 503") && harPack.Chat.Contains("HAR coverage unknown") &&
            harPack.Files["TRACES.md"].Contains("status only") && !harText.Contains("PRIVATE") &&
            !harText.Contains("example.invalid") && !harText.Contains(stamp),
            "HAR · no request text, URLs, paths, response data or wall clock in handoffs");
        check(ReviewTools.Earlier("missing",data,harOptions,2500,default).Status.Contains("HAR coverage unknown"),
            "HAR · look back does not imply full network coverage");
        var harManual = WebTrace.Inspect([har],imported,manual:true).Single();
        check(harManual.Events[1].Ms == 20 && harManual.FirstUtc == start + 1980,
            "HAR · relative clock for imported video");
        File.WriteAllText(har, JsonSerializer.Serialize(new { log=new { entries=new[]{RequestAt("2026-03-10T12:15:21.500",200)} } }));
        await Blocked<InvalidDataException>(() => Task.FromResult(WebTrace.Inspect([har],data)), "HAR · no implicit time zone");
        File.WriteAllText(har, "{\"log\":{\"entries\":[{\"request\":\"PRIVATE\"}]}}");
        await Blocked<InvalidDataException>(() => Task.FromResult(WebTrace.Inspect([har],data)), "HAR · malformed row rejected");
        var manual = WebTrace.Inspect([browser, terminal], imported, manual:true);
        check(manual[0].FirstUtc == start + 2000 && manual[0].Events[0].Ms == 0 && manual[1].Events[0].Ms == 0,
            "import uses first event as a reference without inferring the recording clock");
        manual[0] = manual[0] with { Info=manual[0].Info with { ShiftMs=1900, RelativeToFirst=true }};
        await Blocked<InvalidOperationException>(() => Task.FromResult(WebTrace.Align(manual,imported)), "every imported trace needs an explicit anchor");
        manual[1] = manual[1] with { Info=manual[1].Info with { ShiftMs=1200, RelativeToFirst=true }};
        var aligned = WebTrace.Align(manual,imported);
        check(aligned.Events is [{Ms:1200,Track:"T2"},{Ms:1900,Track:"W1"}] && aligned.Sources.All(s => s.RelativeToFirst) &&
            !JsonSerializer.Serialize(aligned, Disk.Compact).Contains("firstUtc"),"manual MP4 alignment independent of date, UTC origins stay private");
        var tracks = WebTrace.Inspect([terminal,browser],data);
        await Blocked<InvalidDataException>(() => Task.FromResult(WebTrace.Align(tracks,data)), "non-overlapping external clock rejected");
        tracks[0] = tracks[0] with { Info=tracks[0].Info with { ShiftMs=3050,UncertaintyMs=15 } };
        var bundle = WebTrace.Align(tracks,data);
        check(bundle.Dropped==17 && bundle.Filtered==525 && bundle.Events is [{Ms:2000,Track:"T1"},{Ms:2000,Track:"W2"}] &&
            bundle.Sources[1].Console==false && bundle.Sources[1].Network==true, "aligned traces · origin, filters, losses and coverage");
        var linked = new ExportOptions(1,1,Web:bundle.Events,DiagnosticsLost:bundle.Dropped,Sources:bundle.Sources);
        var timeline = AgentPack.Prepare(data,linked,profile);
        check(timeline.Files["TRACES.md"].Contains("±15 ms") && timeline.Files["TRACES.md"].Contains("filtered 500") &&
            timeline.Files["R001.md"].Contains("[T1]") && timeline.Files["R001.md"].Contains("[W2]") &&
            !timeline.Files.Values.Any(value => value.Contains("PRIVATE") || value.Contains("synthetic")), "distinct sources and uncertainty without file names");
        var unavailable = new TraceInfo("W1","Web",20,0,false,false,NetworkRequested:true);
        check(unavailable.Summary.Contains("network unavailable"),"requested but unavailable network observer reported");
        var unfinished = Path.Combine(root, "unfinished.jsonl");
        File.WriteAllLines(unfinished, ["""{"format":"reviewkit-terminal/1"}""",
            JsonSerializer.Serialize(new { utcMs=start+2000, kind="terminalWarning", text="PRIVATE" })]);
        var old = WebTrace.Inspect([unfinished],data).Single();
        var errorsOnly = AgentPack.Prepare(data,new(1,1,Web:old.Events.Select(e => e with { Track="T1" }).ToArray(),
            Sources:[old.Info]),new(Signals:AgentSignals.Errors,Only:["R001"]));
        check(old.Info.HasSummary==false && bundle.Sources[0].HasSummary==true &&
            errorsOnly.Files["TRACES.md"].Contains("no final counts") && errorsOnly.Chat!.Contains("counts unconfirmed") &&
            errorsOnly.Files["R001.md"].Contains("Other events omitted · 1") &&
            !errorsOnly.Files.Values.Any(v => v.Contains("warning") || v.Contains("PRIVATE")),
            "legacy or live terminal is readable with unconfirmed coverage, without omitted detail");
        var simultaneous = AgentPack.Prepare(data,new(1,1,Web:[
            new(2000,"consoleWarn",null,0,null,"W1"), new(2000,"click","Save",0,null,"W1"),
            new(2000,"fetch",null,2,503,"W1"), new(2001,"click","Future",0,null,"W1")]),
            new(Signals:AgentSignals.Context,Only:["R001"]));
        check(simultaneous.Chat!.Contains("order uncertain") && simultaneous.Chat.Contains("click Save") &&
            simultaneous.Chat.Contains("HTTP 503") && !simultaneous.Chat.Contains("Future") &&
            !simultaneous.Chat.Contains("Before the error"), "same-millisecond click and request retain the action without claiming order");
        var muted = AgentPack.Prepare(data,linked,profile with {Signals=AgentSignals.Off});
        check(!muted.Files.ContainsKey("TRACES.md") && !muted.Index.Contains("503") && muted.Size.Signals == 0,
            "no diagnostics when traces are disabled");
        tracks[0] = tracks[0] with { Info=tracks[0].Info with { ShiftMs=86400001 } };
        await Blocked<InvalidDataException>(() => Task.FromResult(WebTrace.Align(tracks,data)), "offset over 24 hours rejected");
        var boxOpts = profile with { Media=AgentMedia.Box, MaxSide=512 };
        await Blocked<InvalidOperationException>(() => Task.FromResult(AgentPack.Prepare(data,opts,boxOpts)), "no full images when boxes are missing");
        var marked = data.Markers[60];
        marked.Shapes.Add(new(Ink.Box,new(.75,.75),new(.25,.25)));
        marked.Shapes.Add(new(Ink.Box,new(0,0),new(1,1)));
        var cropped = AgentPack.Prepare(data,opts,boxOpts);
        check(cropped.PictureFor("R061.md")?.Crop == new Bounds(640,360,1280,720) && cropped.PictureFor("R160.md") == null &&
            cropped.Size.Pixels == 512*288 && cropped.Size.Images == 1 && cropped.Files["R061.md"].Contains("First box"),
            "first reversed box, arrow ignored and excluded pixels removed");
        var pairOptions = boxOpts with { Media=AgentMedia.Pair, Only=["R061"] };
        var compare = AgentPack.Prepare(data,opts,pairOptions);
        var left = compare.PictureFor("R061.md")!.Value;
        var right = compare.PictureFor("R061.md",true)!.Value;
        check(left.Crop == right.Crop && left.Clip.Position == 0 && right.Clip.Position == 1999 &&
            compare.Size.Images == 2 && compare.Size.Pixels == 2*512*288 && compare.TextBytes ==
            compare.Files.Values.Sum(s=>Encoding.UTF8.GetByteCount(s)) &&
            compare.Files["R061.md"].Contains("00:02:31.000") && compare.Files["R061.md"].Contains("00:02:32.999"),
            "before and after share the first box and stay inside the chosen interval");
        await Blocked<InvalidOperationException>(()=>Task.FromResult(AgentPack.Prepare(data,opts,pairOptions with { Only=null })),
            "pair requires exactly one selected marker");
        await Blocked<InvalidOperationException>(()=>Task.FromResult(AgentPack.Prepare(data,opts,pairOptions with { Only=["R001"] })),
            "pair cannot silently include the full frame");
        marked.Shapes[1] = new(Ink.Box,new(.213,.1),new(.214,.1));
        await Blocked<InvalidDataException>(() => Task.FromResult(AgentPack.Prepare(data,opts,boxOpts)), "zero-height area rejected");
        await Blocked<InvalidOperationException>(() => cropped.WriteAsync(folder,writer),"changing coordinates after preview blocks export");
        marked.Shapes.RemoveRange(1,2);
        var baseline = prepared.Reference!;
        baseline.Save(folder,data);
        var saved = Revision.Load(folder,data)!;
        check(saved.Code == baseline.Code && !File.ReadAllText(Path.Combine(folder,".cluetape-base.json")).Contains("Cannot save"),
            "local baseline with hashes and IDs only");
        File.Move(Path.Combine(folder,".cluetape-base.json"),Path.Combine(folder,".ormaloop-base.json"));
        check(Revision.Exists(folder) && Revision.Load(folder,data)?.Code == saved.Code, "read the previous local baseline");
        saved.Save(folder,data);
        File.WriteAllText(Path.Combine(folder,".ormaloop-base.json"),"{}");
        check(Revision.Load(folder,data)?.Code == saved.Code, "new baseline takes precedence over the previous one");
        var deltaOpts = profile with { Since=saved };
        await Blocked<InvalidOperationException>(() => Task.FromResult(AgentPack.Prepare(data,opts,deltaOpts)), "no resending an unchanged handoff");
        bug.Outcome = Outcome.Fixed;
        data.Add(100,Category.Note,"Added step");
        var delta = AgentPack.Prepare(data,opts,deltaOpts);
        check(delta.Chat == null && delta.Count == 2 && delta.Index.Contains(saved.Code) && delta.Index.Contains("changed from R160") &&
            delta.Index.Contains("R161.md") && delta.Index.Contains("R001.md") && delta.Index.Contains("Fixed") &&
            !delta.Files.ContainsKey("R061.md") && !delta.Files.ContainsKey("CONTEXT.md") && delta.Index.Contains("shared data from the baseline"), "only changed and new markers against explicit baseline, even after renumbering");
        await Blocked<InvalidDataException>(() => Task.FromResult(AgentPack.Prepare(data,opts,profile with { Since=saved with { SessionId=Guid.NewGuid() } })),
            "unrelated baseline rejected");
        await Blocked<InvalidOperationException>(() => Task.FromResult(AgentPack.Prepare(data,opts,deltaOpts with { Media=AgentMedia.Images })),
            "text update without implicit media");
        var failed = new Session { PendingVideo=true };
        failed.Add(57000,Category.Bug,"Lost video");
        failed.Add(58000,Category.Note,"PRIVATE").Include=false;
        var copy = failed.SavedNotes();
        var restored = AgentPack.Prepare(copy,opts,profile,clickMap);
        check(failed.DurationMs==0 && copy.DurationMs==58001 && restored.Reference == null &&
            restored.Chat!.Contains("00:00:57.000") && restored.Chat.Contains("video unverified") &&
            restored.Files.Values.All(value => !value.Contains("PRIVATE") && !value.Contains("Panel") && !value.Contains("HTTP")),
            "saved notes keep timestamps and exclusions when the MP4 is incomplete");
        await Blocked<InvalidOperationException>(() => Task.FromResult(AgentPack.Prepare(copy,opts,profile with { Media=AgentMedia.Images })),
            "no visual evidence for an unverified video");
        await Blocked<InvalidOperationException>(() => Exporter.RunAsync(folder, copy, writer, opts), "no clips from a recovery view");
        failed.DurationMs = 4100;
        await Blocked<InvalidDataException>(() => Task.Run(() => failed.VerifyDuration(0)), "truncated video cannot move markers");
        failed.DurationMs = 60000;
        await Blocked<InvalidDataException>(() => Task.Run(() => failed.VerifyDuration(69000)), "short video detected even after the last marker");
        failed.VerifyDuration(60050);
        check(!failed.PendingVideo && failed.Markers[0].AtMs==57000, "verified recording leaves recovery mode");
        failed.Protect(56000,57500);
        failed.Add(59000, Category.Note, "Public");
        var rescue = AgentPack.Prepare(failed.SavedNotes(),opts,profile);
        check(rescue.Count == 1 && rescue.Chat!.Contains("Public") && !rescue.Chat.Contains("Lost video"),
            "recovery respects existing private ranges");
        data.Protect(bug.AtMs-600,bug.AtMs+400);
        await Blocked<InvalidOperationException>(() => pictures.WriteAsync(folder,writer),"stale plan rejected after protection");
        await Blocked<InvalidOperationException>(() => Task.FromResult(AgentPack.Prepare(data,opts,profile with { Media=AgentMedia.Clips })),
            "no clips with a private range");
        await Blocked<InvalidOperationException>(() => Task.FromResult(AgentPack.Prepare(data,opts,deltaOpts)), "no comparison with a private range");
        var safe = AgentPack.Prepare(data,opts,profile,clickMap);
        var protectedExport = await safe.WriteAsync(folder,writer);
        using (var zip = ZipFile.OpenRead(Path.Combine(protectedExport.Folder,"review.zip")))
            check(!safe.Chat!.Contains("PRIVATE") && !safe.Chat.Contains("HTTP") && Revision.Load(folder,data) == null && protectedExport.Reference == null && zip.Entries.All(entry =>
            {
                using var reader = new StreamReader(entry.Open());
                var text = reader.ReadToEnd();
                return entry.Name.EndsWith(".md") && !new[] { "PRIVATE","HTTP","left clicks","Cannot save","Speech","Panel","Should", saved.Code }
                    .Any(value => text.Contains(value,StringComparison.OrdinalIgnoreCase));
            }), "protected agent ZIP even with attachments and clicks already loaded");
    }

    private sealed class Frames : IMediaWriter, IFrameWriter
    {
        internal int Calls;
        internal int MaxSide;
        public Task WriteAsync(Segment segment, string movie, string image, bool audio, CancellationToken token) =>
            throw new InvalidOperationException("Unexpected video.");
        public Task WriteFrameAsync(Segment segment, string image, CancellationToken token, int maxSide = 1024, Bounds? crop = null)
        {
            Calls++;
            MaxSide = maxSide;
            return File.WriteAllTextAsync(image,"Same synthetic image",token);
        }
    }
}
