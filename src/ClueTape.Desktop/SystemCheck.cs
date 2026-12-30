using System.IO.Compression;
using System.Reflection;
using System.Windows.Media.Imaging;
using System.Runtime.CompilerServices;

namespace ClueTape.Desktop;

// Run from PowerShell with Start-Process -Wait. Never opens a capture stream.
internal static class SystemCheck
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string? NativeVersion() =>
        System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(ScreenRecorderLib.Recorder).Assembly.Location).ProductVersion;

    private static string Failure(Exception e)
    {
        var cause = e.GetBaseException();
        return $"{cause.GetType().Name} (0x{cause.HResult:X8}) · {App.Describe(e, withCode:false)}";
    }

    internal static async Task<int> Run(string sample, string root)
    {
        Directory.CreateDirectory(root);
        var log = Path.Combine(root, "check.txt");
        File.WriteAllText(log, "");
        void Report(string message) => File.AppendAllText(log, message + Environment.NewLine);
        bool failed = false;
        var version = typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        Report($"ClueTape {version} | {DateTimeOffset.UtcNow:O}");
        try
        {
            if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "ScreenRecorderLib.dll")))
                throw new FileNotFoundException("Missing ScreenRecorderLib.dll. Extract the entire portable folder.");
            Report($"OK · ScreenRecorderLib {NativeVersion()} · x64");
            try
            {
                Report($"OK · microphones found · {CaptureJob.Devices().Count()}");
            }
            catch (Exception ex) { failed = true; Report("ERROR · audio device enumeration · " + Failure(ex)); }
        }
        catch (Exception ex) { failed = true; Report("ERROR · native library or runtime · " + Failure(ex)); }
        try
        {
            var dir = Disk.Create(root);
            var file = Path.Combine(dir, Disk.Video);
            File.Copy(sample, file);
            var session = new Session { Source = "import" };
            if (!await MediaWriter.Inspect(file, session) || Math.Abs(session.DurationMs - 5000) > 100)
                throw new InvalidDataException("Use the 5-second video with audio from samples.");
            session.Add(2000, Category.Interface, "Check arrow", new(Ink.Arrow, new(.2, .25), new(.7, .5)));
            Disk.Save(dir, session);
            Report($"OK · MP4 opened {session.VideoWidth}x{session.VideoHeight} · {session.DurationMs} ms");
            var draft = AgentPack.Prepare(session, new(1,1), new(Only:["R001"]));
            if (draft.Chat == null || !draft.Chat.Contains("Check arrow") ||
                System.Text.Encoding.UTF8.GetByteCount(draft.Chat) > 1024 || draft.FirstBytes > 1024)
                throw new InvalidDataException("Chat preview failed.");
            var text = await draft.WriteAsync(dir,new MediaWriter(file));
            using (var zip = ZipFile.OpenRead(Path.Combine(text.Folder,"review.zip")))
                if (zip.Entries.Count != 2 || zip.GetEntry("R001.md") == null || zip.GetEntry("REVIEW.md") == null)
                    throw new InvalidDataException("Unexpected files in the text handoff.");
            Report("OK · Quick · standalone chat and one text card, no media");
            foreach (bool sound in new[] { true, false })
            {
                var outDir = await Exporter.RunAsync(dir, session, new MediaWriter(file), new(1, 1, false, sound));
                using var archive = ZipFile.OpenRead(Path.Combine(outDir, "review.zip"));
                if (archive.GetEntry("R001.mp4") is not { Length: > 0 } || archive.GetEntry("index.json") is not { Length: > 0 } ||
                    archive.GetEntry("R001.png") is not { Length: > 0 } || archive.GetEntry("REVIEW.md") is not { Length: > 0 })
                    throw new InvalidDataException("Incomplete archive.");
                using var f = File.OpenRead(Path.Combine(outDir, "R001.png"));
                var shot = BitmapFrame.Create(f, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                if (shot.PixelWidth != session.VideoWidth || shot.PixelHeight != session.VideoHeight)
                    throw new InvalidDataException("Incorrect PNG dimensions.");
                var pixel = new byte[4];
                var bitmap = new FormatConvertedBitmap(shot, PixelFormats.Bgra32, null, 0);
                bitmap.CopyPixels(new Int32Rect((int)(shot.PixelWidth * .45), (int)(shot.PixelHeight * .375), 1, 1), pixel, 4, 0);
                if (pixel[2] < 200 || pixel[1] > 120 || pixel[0] > 60)
                    throw new InvalidDataException("Arrow missing from PNG.");
                Report($"OK · native export · audio requested={sound} · {Path.GetFileName(outDir)}");
            }
        }
        catch (Exception ex) { failed = true; Report("ERROR · media · " + Failure(ex)); }
        Report(failed ? "FAIL" : "PASS");
        return failed ? 1 : 0;
    }
}
