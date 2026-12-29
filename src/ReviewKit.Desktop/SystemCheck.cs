using System.IO.Compression;
using System.Reflection;
using System.Windows.Media.Imaging;
using System.Runtime.CompilerServices;

namespace ReviewKit.Desktop;

// Run from PowerShell with Start-Process -Wait. Never opens a capture stream.
internal static class SystemCheck
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string? NativeVersion() =>
        System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(ScreenRecorderLib.Recorder).Assembly.Location).ProductVersion;

    private static string Failure(Exception e)
    {
        var cause = e.GetBaseException();
        return $"{cause.GetType().Name} (0x{cause.HResult:X8}) · {cause.Message}";
    }

    internal static async Task<int> Run(string sample, string root)
    {
        Directory.CreateDirectory(root);
        var log = Path.Combine(root, "check.txt");
        File.WriteAllText(log, "");
        void Report(string message) => File.AppendAllText(log, message + Environment.NewLine);
        bool failed = false;
        var version = typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        Report($"ReviewKit {version} | {DateTimeOffset.UtcNow:O}");
        try
        {
            if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "ScreenRecorderLib.dll")))
                throw new FileNotFoundException("ScreenRecorderLib.dll assente. Estrai la cartella portable completa.");
            Report($"OK · ScreenRecorderLib {NativeVersion()} · x64");
            try
            {
                Report($"OK · microfoni enumerati: {CaptureJob.Devices().Count()}");
            }
            catch (Exception ex) { failed = true; Report("ERRORE · enumerazione audio: " + Failure(ex)); }
        }
        catch (Exception ex) { failed = true; Report("ERRORE · libreria o runtime nativo: " + Failure(ex)); }
        try
        {
            var dir = Disk.Create(root);
            var file = Path.Combine(dir, Disk.Video);
            File.Copy(sample, file);
            var session = new Session { Source = "import" };
            if (!await MediaWriter.Inspect(file, session) || Math.Abs(session.DurationMs - 5000) > 100)
                throw new InvalidDataException("Usa il campione di 5 secondi con audio incluso in samples.");
            session.Add(2000, Category.Interface, "Verifica freccia", new(Ink.Arrow, new(.2, .25), new(.7, .5)));
            Disk.Save(dir, session);
            Report($"OK · lettura MP4 {session.VideoWidth}x{session.VideoHeight} · {session.DurationMs} ms");
            foreach (bool sound in new[] { true, false })
            {
                var outDir = await Exporter.RunAsync(dir, session, new MediaWriter(file), new(1, 1, false, sound));
                using var archive = ZipFile.OpenRead(Path.Combine(outDir, "review.zip"));
                if (archive.GetEntry("R001.mp4") is not { Length: > 0 } || archive.GetEntry("index.json") is not { Length: > 0 } ||
                    archive.GetEntry("R001.png") is not { Length: > 0 } || archive.GetEntry("REVIEW.md") is not { Length: > 0 })
                    throw new InvalidDataException("Archivio incompleto.");
                using var f = File.OpenRead(Path.Combine(outDir, "R001.png"));
                var shot = BitmapFrame.Create(f, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                if (shot.PixelWidth != session.VideoWidth || shot.PixelHeight != session.VideoHeight)
                    throw new InvalidDataException("Dimensione PNG errata.");
                var pixel = new byte[4];
                var bitmap = new FormatConvertedBitmap(shot, PixelFormats.Bgra32, null, 0);
                bitmap.CopyPixels(new Int32Rect((int)(shot.PixelWidth * .45), (int)(shot.PixelHeight * .375), 1, 1), pixel, 4, 0);
                if (pixel[2] < 200 || pixel[1] > 120 || pixel[0] > 60)
                    throw new InvalidDataException("Tratto della freccia assente dal PNG.");
                Report($"OK · export nativo · audio richiesto={sound} · {Path.GetFileName(outDir)}");
            }
        }
        catch (Exception ex) { failed = true; Report("ERRORE · media: " + Failure(ex)); }
        Report(failed ? "FAIL" : "PASS");
        return failed ? 1 : 0;
    }
}
