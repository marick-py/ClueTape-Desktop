using OrmaLoop.Core;
using System.IO.Compression;
using System.Text.Json;
using System.Text;

var root = Path.Combine(Path.GetTempPath(), "OrmaLoop test è " + Guid.NewGuid().ToString("N"));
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
    throw new Exception("Attesa eccezione " + typeof(T).Name + " · " + name);
}
try
{
    var s = new Session { DurationMs = 20000, VideoWidth = 800, VideoHeight = 450 };
    var late = s.Add(19500, Category.Performance, "Scatto");
    var early = s.Add(300, Category.Interface, "È più a destra", new(Ink.Arrow, new(.1, .2), new(.4, .8)));
    var hidden = s.Add(15000, Category.Note, "SENSIBILE");
    hidden.Include = false;
    var plan = Timeline.Plan(s, 2, 3);
    Check(plan.Length == 2 && plan[0].Marker == early && plan[1].Marker == late, "ordine, selezione, associazione del segno");
    Check(plan[0].From == 0 && plan[0].Until == 3300 && plan[0].Position == 300, "taglio iniziale");
    Check(plan[1].From == 17500 && plan[1].Until == 20000 && plan[1].Position == 2000, "taglio finale");
    Check(plan[1].Contains(17500) && !plan[1].Contains(20000), "intervalli semiaperti");
    Check(TimeText.Format(3661002) == "01:01:01.002", "orari oltre un'ora");
    var bounds = new Bounds(-1920, 100, 1920, 1080);
    Check(bounds.Point(-960, 640) == new UV(.5, .5) && bounds.Point(0, 100) == null, "monitor con origine negativa");
    Check(default(Bounds).Point(0, 0) == null && bounds.Point(-1921, 80) == null, "punti esterni scartati");
    Check(UV.Clamped(-2, 1.15) == new UV(0, 1) && !new UV(double.NaN, 0).Valid, "coordinate e valori non validi");
    await Reject<ArgumentOutOfRangeException>(() => Task.FromResult(Timeline.Plan(s, 0, 3)), "intervallo non valido");
    await Reject<InvalidOperationException>(() => Task.FromResult(Timeline.Plan(new() { DurationMs = 1 }, 2, 3)), "nessun segno");
    var square = new Bounds(-50, 20, 200, 200);
    Check(new Bounds(0, 0, 400, 200).InFrame(new(1, 0), square) == new UV(1, .25) &&
        new Bounds(0, 0, 100, 200).InFrame(new(0, 1), square) == new UV(.25, 1), "bande orizzontali e verticali");
    Check(new Bounds(-100, 30, 200, 100).InFrame(new(.5, .5), square) == new UV(.5, .5) &&
        square.InFrame(new(.01, .99), square) == new UV(.01, .99), "centro e proporzioni invariate");
    var tiny = new Session { DurationMs = 1 };
    tiny.Add(142000, Category.Bug);
    Check(Timeline.Plan(tiny, 1, 1)[0].Position == 0, "segno oltre la durata reale");
    var captions = Captions.Read("\uFEFF1\r\n00:00:17,450 --> 00:00:18,200\r\nCiao\r\nprova\r\n\r\n2\r\n00:00:20.000 --> 00:00:21.000\r\nFuori\r\n");
    Check(Captions.Within(captions, plan[1]).Single() == new Cue(0, 700, "Ciao prova"), "SRT sovrapposto, multilinea e UTF-8 BOM");
    await Reject<InvalidDataException>(() => Task.FromResult(Captions.Read("errato")), "SRT non valido");
    string folder = Disk.Create(root);
    Disk.Save(folder, s);
    Disk.Save(folder, s);
    var restored = Disk.Load(folder);
    Check(restored.Markers[1].Shapes[0].To == new UV(.4, .8) && restored.Id == s.Id && !restored.Markers[2].Include, "persistenza atomica e forme");
    Check(!Directory.EnumerateFiles(folder, "*.tmp").Any(), "nessun temporaneo dopo il salvataggio");
    var original = Path.Combine(folder, Disk.Video);
    File.WriteAllText(original, "ORIGINALE");
    await using (var w = new TraceWriter(Path.Combine(folder, Disk.Log)))
    {
        w.Push(new(5, "frame", new(.1, .2), 1));
        w.Push(new(22, "frame", null, 2));
        w.Push(new(1000, "leftDown", new(.5, .7)));
        w.Push(new(4000, "move", Detail: "SENSIBILE"));
        w.Push(new(17600, "rightUp", new(.1, .4), Detail: "SENSIBILE"));
        w.Push(new(18200, "unknown", Detail: "SENSIBILE"));
    }
    long origin = s.StartUtc.ToUnixTimeMilliseconds();
    var web = WebTrace.Parse(JsonSerializer.Serialize(new
    {
        format = "reviewkit-web/1",
        events = new[]{
        new{utcMs=origin+17620,kind="longFrame",durationMs=120,label="https://invalid/SENSIBILE"},
        new{utcMs=origin-1,kind="error",durationMs=0,label="private"},
        new{utcMs=origin+125,kind="click",durationMs=0,label="OpenMenu"}}
    }), s);
    Check(web.Length == 2 && web[0].Ms == 125 && web[1].Label == null, "web · orologio e blocco testo libero");
    var invalidLabel = WebTrace.Parse(JsonSerializer.Serialize(new
    {
        format = "reviewkit-web/1",
        events = new[] { new { utcMs = origin + 12, kind = "click", label = "Test\n" } }
    }), s);
    Check(invalidLabel.Single().Label == null, "web · rifiuto etichette con a capo finale");
    var dir = await Exporter.RunAsync(folder, s, new SampleWriter(), new(2, 3, Captions: captions, Web: web));
    using (var z = ZipFile.OpenRead(Path.Combine(dir, "review.zip")))
    {
        Check(z.Entries.Count == 8 && z.GetEntry("full.mp4") == null, "archivio selettivo e file previsti");
        Check(!z.Entries.Any(e => e.FullName.Contains('/') || e.FullName == "session.json"), "nessun percorso della macchina");
        var index = JsonSerializer.Deserialize<IndexFile>(File.ReadAllText(Path.Combine(dir, "index.json")), Disk.Compact)!;
        Check(index.Items[1].Web.Single().Ms == 120 && index.Items[1].Web.Single().DurationMs == 120, "eventi web ribasati sulla clip");
        Check(index.Items[0].Observations == new Stats(2, 17, 1), "metriche callback per clip");
        Check(index.Items[1].Captions.Single().From == 0, "sottotitoli nella clip corretta");
        var lines = File.ReadAllLines(Path.Combine(dir, "R002.jsonl"));
        Check(lines.Length == 1 && JsonSerializer.Deserialize<Trace>(lines[0], Disk.Compact)!.Ms == 100, "filtri eventi e tempo relativo");
        Check(!Directory.GetFiles(dir).Where(f => !f.EndsWith(".zip")).Any(f => File.ReadAllText(f).Contains("SENSIBILE")), "esclusione campi, note ed eventi");
        Check(File.ReadAllText(Path.Combine(dir, "REVIEW.md")).Contains("È più a destra"), "note italiane leggibili");
    }
    await Reject<InvalidOperationException>(() => Exporter.RunAsync(folder, s, new SampleWriter(), new(CopyFullVideo: true)), "master vietato con note escluse");
    var terminalPath = Path.Combine(root, "traccia.jsonl");
    File.WriteAllLines(terminalPath, ["""{"format":"reviewkit-terminal/1"}""",
        JsonSerializer.Serialize(new { utcMs = origin + 450, kind = "terminalError", text = "SENSIBILE" }),
        JsonSerializer.Serialize(new { utcMs = origin + 20000, kind = "terminalLine" })]);
    var webPath = Path.Combine(root, "traccia.json");
    File.WriteAllText(webPath, JsonSerializer.Serialize(new {format = "reviewkit-web/1", dropped = 9, events = new[] {
        new {utcMs=origin+200,kind="consoleWarn",label="SENSIBILE",status=401},
        new {utcMs=origin+210,kind="consoleWarn",label="SENSIBILE",status=401},
        new {utcMs=origin+300,kind="fetch",label="SENSIBILE",status=502},
        new {utcMs=origin+310,kind="xhr",label="SENSIBILE",status=200}}}));
    var joined = WebTrace.ReadFiles([terminalPath, webPath],s, out var lost);
    Check(lost == 9, "conteggio degli eventi web non acquisiti");
    Check(joined.Length == 5 && joined.Last().Ms == 450 && joined.Count(e => e.Problem) == 4 &&
        joined[0].Status == null && joined[2].Status == 502 && joined.All(e => e.Label == null), "console, HTTP e terminale sincronizzati senza testo libero");
    await Reject<InvalidOperationException>(() => Task.FromResult(WebTrace.ReadFiles([terminalPath], new Session { Source = "import" })), "no orologio implicito per MP4");
    await Reject<InvalidDataException>(() => Task.FromResult(WebTrace.ReadFiles([Path.Combine(folder,Disk.Log)],s)), "rifiuto log grezzo");
    var lite = new ExportOptions(2, 3, Captions: captions, Web: joined, Context: new string('A', 700), Package: Package.Text);
    var shortDir = await Exporter.RunAsync(folder,s,new SampleWriter(true),lite);
    var summary = File.ReadAllText(Path.Combine(shortDir, "REVIEW.md"));
    using (var z = ZipFile.OpenRead(Path.Combine(shortDir, "review.zip")))
        Check(z.Entries is [{ FullName: "REVIEW.md" }] && !summary.Contains("SENSIBILE") && !summary.Contains(".mp4") &&
            summary.Contains("×2") && summary.Contains("HTTP 502") && summary.Contains("Terminale") &&
            summary.Contains("[estratto]") && summary.Contains("Freccia"), "sintesi testuale senza transcodifica, con coordinate, gruppi e limiti");
    await Reject<InvalidOperationException>(() => Exporter.RunAsync(folder,s,new SampleWriter(),lite with {CopyFullVideo=true}), "sintesi incompatibile con originale");
    var overlap = new Session { DurationMs = 5000 };
    overlap.Add(100, Category.Note);
    overlap.Add(400, Category.Note);
    var compact = Brief.Build(overlap, Timeline.Plan(overlap, 1, 1), lite with { Captions = [new Cue(50, 900, "ESEMPIO")] });
    Check(compact.Split("ESEMPIO").Length == 2 && compact.Split("Terminale").Length == 2 &&
        compact.IndexOf("Terminale") > compact.IndexOf("R002"), "sottotitoli ed eventi unici nelle finestre sovrapposte");
    var sharedWords = new Session { DurationMs = 35000, EventsLost = 11 };
    sharedWords.Add(10000, Category.Bug, new string('A', 1900));
    sharedWords.Add(18000, Category.Bug, "Ritardo");
    sharedWords.Add(14000, Category.Note, "SENSIBILE").Include = false;
    var parts = Timeline.Plan(sharedWords, 8, 12);
    var words = lite with { Captions = [new Cue(8000, 11000, new string('Z',505)), new Cue(17500,18500,"salvataggio fallito")] };
    var prose = Brief.Build(sharedWords, parts, words);
    Check(prose.Contains("salvataggio fallito") && prose.IndexOf("salvataggio fallito") > prose.IndexOf("## R002") &&
        !prose.Contains("SENSIBILE") && prose.Contains("[estratto]"), "frase vicina al secondo segno anche con SRT lungo nel primo");
    var tie = words with { Captions = [new Cue(13000,15000,"parità"), new Cue(17100,17200,new string('X',491)),
        new Cue(17400,17600,"precedente"), new Cue(17990,18100,"successiva")] };
    var firstOnly = Brief.Build(sharedWords, parts, tie, "R001");
    var secondOnly = Brief.Build(sharedWords, parts, tie, "R002");
    Check(firstOnly.Contains("parità") && !secondOnly.Contains("parità") && !secondOnly.Contains("R001") &&
        secondOnly.IndexOf("precedente") < secondOnly.IndexOf("successiva") && secondOnly.Contains("Frasi omesse: 1"),
        "parità risolta sul primo segno incluso, vicinanza e ordine temporale dei sottotitoli");
    var noise = Enumerable.Range(1, 120).Select(i => new WebEvent(17500 + i, "http", "Call" + i, 80, 200))
        .Append(new(17950,"fetch",null,301,500)).ToArray();
    var noisy = words with { DiagnosticsLost = lost, Web = noise };
    var capped = Brief.Build(sharedWords, parts, noisy, budget: 2000);
    int bytes = Encoding.UTF8.GetByteCount(capped[..capped.IndexOf("HTTP 500",StringComparison.Ordinal)]);
    Console.WriteLine($"Prima evidenza HTTP 500 a {bytes} byte UTF-8 · copia {capped.Length} caratteri");
    Check(bytes < 2048 && capped.Length <= 2000 && capped.Contains("R002 ~00:00:17.950") &&
        capped.Contains("Limite raggiunto") && capped.Contains("sessione 11, tracce allegate 9") &&
        Brief.Build(sharedWords, parts, noisy, "R002").Contains("Altri gruppi omessi: 115"), "budget e priorità errore HTTP fra gruppi ripetuti");
    using (File.Open(Path.Combine(folder,Disk.Log), FileMode.Open, FileAccess.Read, FileShare.None))
        Check(Directory.Exists(await Exporter.RunAsync(folder,s,new SampleWriter(true),lite)), "sintesi senza lettura del log mouse");
    Check(Path.GetFileName(Disk.Archive(root)) == "OrmaLoop" &&
        Directory.CreateDirectory(Path.Combine(root,"ReviewKit")).FullName == Disk.Archive(root), "archivio nuovo e precedente");
    var vault = Disk.Create(root);
    using (Disk.BeginReview(vault))
        await Reject<IOException>(() => Task.FromResult(Disk.BeginReview(vault)), "secondo editor bloccato per non sovrascrivere regole");
    using (Disk.BeginReview(vault)) Check(true,"riapertura dopo la chiusura dell’editor");
    var safe = new Session { DurationMs = 30000, VideoWidth = 3840, VideoHeight = 2160, Pointer = true, EventOffsetMs = 100 };
    safe.Add(9000, Category.Note, "Prima");
    var secret = safe.Add(10000, Category.Bug, "RISERVATO");
    var after = safe.Add(12000, Category.Bug, "Dopo");
    var stale = Timeline.Plan(safe, 8, 12);
    safe.Protect(10000, 12000);
    safe.Protect(11000, 11500);
    Disk.Save(vault,safe);
    var copy = Disk.Load(vault);
    Check(copy.Schema == 2 && !secret.Include && safe.Shared(after) && Timeline.Plan(copy,8,12).Length == 2 &&
        !copy.Add(11000,Category.Note).Include, "esclusione anche con finestre sovrapposte e nuovo segno privato");
    var filtered = new ExportOptions(Captions: [new Cue(8000,13000,"RISERVATO")], Context: "RISERVATO",
        Web: [new(11000,"http","RISERVATO",50,503)], Package: Package.Text);
    await Reject<InvalidOperationException>(() => Task.FromResult(Brief.Build(safe,stale,filtered)), "piano precedente alla protezione respinto");
    copy.Schema = 1;
    await Reject<InvalidDataException>(() => Task.FromResult(Timeline.Plan(copy,8,12)), "schema incompatibile con protezione respinto");
    secret.Include = true;
    foreach (var format in new[] { Package.Clips, Package.Images })
        await Reject<InvalidOperationException>(() => Exporter.RunAsync(vault,safe,new SampleWriter(true),filtered with { Package = format }),
            "protezione prima del renderer " + format);
    var sealedDir = await Exporter.RunAsync(vault,safe,new SampleWriter(true),filtered);
    using (var z = ZipFile.OpenRead(Path.Combine(sealedDir,"review.zip")))
    {
        using var entry = new StreamReader(z.Entries.Single().Open());
        var sharedText = entry.ReadToEnd();
        Check(z.Entries.Single().FullName == "REVIEW.md" && sharedText.Contains("Prima") && sharedText.Contains("Dopo") &&
            !sharedText.Contains("RISERVATO") && !sharedText.Contains("503"), "ZIP protetto · solo note esterne senza SRT, tracce, contesto o segno privato");
    }
    secret.Include = false;
    foreach (var range in safe.PrivateRanges!.ToArray()) safe.Unprotect(range);
    Check(!safe.Protected && safe.Schema == 1 && !secret.Include, "rimozione senza riattivare un segno privato");
    var two = Timeline.Plan(safe,8,12);
    var small = new ExportOptions(WithEvents:false, Allowance:Allowance.Small);
    var sizes = Delivery.Estimate(safe,two,small with {Package=Package.Images});
    Check(sizes is { Images:2, Pixels:1179648, VideoMs:0 } && Delivery.Estimate(safe,two,small).VideoMs == 40000,
        "stima pixel ridotti e durata totale incluse sovrapposizioni");
    sizes.Check(small);
    foreach (var over in new[] { sizes with { Characters = 2001 }, sizes with { Signals = 51 }, sizes with { Pixels = 2500001 },
        sizes with { Images = 3 }, sizes with { VideoMs = 15001 } })
        await Reject<InvalidOperationException>(() => Task.Run(() => over.Check(small)), "soglia · " + over.Summary);
    await Reject<InvalidOperationException>(() => Exporter.RunAsync(vault,safe,new SampleWriter(true),small), "blocco prima dei media oltre soglia");
    await Reject<InvalidOperationException>(() => Exporter.RunAsync(vault,safe,new SampleWriter(true),small with { WithEvents=true, Allowance=Allowance.Medium }),
        "log completo vietato con limiti");
    var trail = Path.Combine(vault,Disk.Log);
    File.WriteAllLines(trail,new[] { 10200, 10500, 10800, 12500 }.Select(t =>
        JsonSerializer.Serialize(new Trace(t,"leftDown",new(.3,.4)),Disk.Compact)));
    var steps = new ExportOptions(Web:[new(10600,"http","Save",80,500), new(12100,"error",null,0,null)], DiagnosticsLost:1);
    var prior = ReviewTools.Earlier(trail,safe,steps,12000,default);
    Check(prior.Choices.Select(x => x.Ms).SequenceEqual([12000L,10900L,10600L]) && prior.Status.Contains("ripetuti") &&
        prior.Status.Contains("incompleti"), "clic ripetuti corretti per offset, errore, dati mancanti e filtro futuro");
    var firstExport = await Exporter.RunAsync(vault,safe,new SampleWriter(),steps);
    var previous = JsonSerializer.Deserialize<IndexFile>(File.ReadAllText(Path.Combine(firstExport,"index.json")),Disk.Compact)!;
    after.Note = "Modificato";
    safe.Add(2000,Category.Note,"Nuovo");
    var delta = ReviewTools.Compare(previous,safe,steps);
    Check(delta.Contains("R001 · nuovo") && delta.Contains("R003 · nota") && !delta.Contains("RISERVATO"),
        "ID stabili anche con rinumerazione");
    var rerun = new Session { DurationMs=40000 };
    rerun.Add(10000,Category.Note,"Prima");
    rerun.Add(13600,Category.Bug,"Dopo");
    var changed = ReviewTools.Compare(previous,rerun,new(Web:[new(10800,"http","Save",90,200)]));
    Check(changed.Contains("600 ms") && changed.Contains("Save +10 ms") && changed.Contains("Associazioni 2"),
        "prove distinte · associazioni univoche, scarto relativo e durata massima");
    rerun.Add(20000,Category.Bug,"Dopo");
    Check(ReviewTools.Compare(previous,rerun,new()).Contains("Associazioni 1"), "nessun abbinamento per note ambigue");
    hidden.Include = true;
    await Reject<InvalidOperationException>(() => Exporter.RunAsync(folder, s, new SampleWriter(), new(WithSound: false, CopyFullVideo: true)), "master vietato con audio escluso");
    var full = await Exporter.RunAsync(folder, s, new SampleWriter(), new(WithEvents: false, CopyFullVideo: true));
    Check(File.ReadAllText(Path.Combine(full, "full.mp4")) == "ORIGINALE" && !Directory.EnumerateFiles(full, "*.jsonl").Any(), "master esplicito, eventi disattivati");
    var shared = await Exporter.RunAsync(folder, s, new SampleWriter(), new());
    Check(File.ReadAllText(Path.Combine(shared, "R002.jsonl")).Contains("rightUp") && File.ReadAllText(Path.Combine(shared, "R003.jsonl")).Contains("rightUp"), "eventi in segmenti sovrapposti");
    await Reject<IOException>(() => Exporter.RunAsync(folder, s, new SampleWriter(true), new()), "errore del renderer propagato");
    await Reject<OperationCanceledException>(() => Exporter.RunAsync(folder, s, new SampleWriter(), new(), token: new CancellationToken(true)), "annullamento prima di pubblicare");
    Check(!Directory.GetDirectories(folder, "*.partial").Any() && File.ReadAllText(original) == "ORIGINALE", "rollback e registrazione intatta");
    var file = Path.Combine(folder, "parallel.jsonl");
    await using (var writer = new TraceWriter(file, 64))
    {
        Parallel.For(0, 10000, i => writer.Push(new(i, "frame", Frame: i)));
        await writer.DisposeAsync();
        Check(File.ReadLines(file).LongCount() + writer.Lost == 10000, "concorrenza, backpressure e conteggio perdite");
    }
    Check(restored.EventOffsetMs == 0 && !File.ReadAllText(Path.Combine(folder, Disk.Manifest)).Contains("eventOffsetMs"),
        "sessione schema 1 senza offset");
    restored.EventOffsetMs = 900;
    Disk.Save(folder, restored);
    var corrected = Disk.Load(folder);
    var aligned = await Exporter.RunAsync(folder, corrected, new SampleWriter(), new(2, 3));
    var alignedEvents = File.ReadAllLines(Path.Combine(aligned, "R002.jsonl"));
    Check(alignedEvents.Length == 1 && JsonSerializer.Deserialize<Trace>(alignedEvents[0], Disk.Compact)!.Ms == 1000 &&
        File.ReadAllText(Path.Combine(folder, Disk.Log)).Contains("17600"), "offset applicato una sola volta, log originale integro");
    corrected.EventOffsetMs = -1;
    await Reject<InvalidDataException>(() => Task.Run(corrected.Validate), "offset negativo respinto");
    if (args.Length == 3 && args[0] == "--media")
    {
        var path = Path.GetFullPath(args[2]);
        var recording = Path.Combine(root, "video di prova.mp4");
        File.Copy(path, recording);
        var real = new Session { DurationMs = 5000, Source = "import" };
        real.Add(2100, Category.Interface, "Prova");
        real.Add(4999, Category.Note, "Ultimo fotogramma");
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
                Check(streams.Contains("video") && streams.Contains("audio") == sound && Math.Abs(duration - segment.Length / 1000d) < .08, $"MP4 {segment.Id} · audio={sound} · durata verificata");
                Check(File.ReadAllBytes(Path.Combine(rendered, segment.Id + ".png")).Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }), "PNG valido anche a fine video");
            }
        }
    }
    Console.WriteLine($"OK · {passed} verifiche");
}
finally { Directory.Delete(root, true); }

sealed class SampleWriter(bool fail = false) : IMediaWriter
{
    public Task WriteAsync(Segment segment, string movie, string image, bool audio, CancellationToken token)
    {
        if (fail)
            throw new IOException("Errore di test");
        File.WriteAllText(movie, "stub");
        File.WriteAllText(image, "stub");
        return Task.CompletedTask;
    }
}
