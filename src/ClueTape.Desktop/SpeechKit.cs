using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;

namespace ClueTape.Desktop;

// Only the explicit setup action may access the network. Never pass session data here.
internal static class SpeechKit
{
    internal static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ClueTape","Speech","1.9.2-base-q5_1");

    private const string Runtime = "whisper-bin-x64.zip";
    private const string Model = "ggml-base-q5_1.bin";
    private const string Release = "https://github.com/ggml-org/whisper.cpp/releases/download/v1.9.2/";
    private const string Weights = "https://huggingface.co/ggerganov/whisper.cpp/resolve/5359861c739e955e79d9a303bcbc70fb988958b1/";
    internal static bool Present(string folder) =>
        File.Exists(Path.Combine(folder, Runtime)) && File.Exists(Path.Combine(folder, Model));

    internal static async Task Install(string folder, CancellationToken token)
    {
        if (Directory.Exists(folder)) throw new IOException("Speech folder already exists. Choose your own files or move the existing folder before retrying setup.");
        string stage = folder + "-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(stage);
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            async Task Fetch(string site, string name, int size)
            {
                using var response = await client.GetAsync(site + name, HttpCompletionOption.ResponseHeadersRead, token);
                response.EnsureSuccessStatusCode();
                using var input = await response.Content.ReadAsStreamAsync(token);
                await using var target = new FileStream(Path.Combine(stage,name),FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true);
                byte[] buffer = new byte[65536];
                int n;
                while ((n = await input.ReadAsync(buffer,token)) > 0)
                {
                    if (target.Position+n > size) throw new InvalidDataException("Unexpected speech download size.");
                    await target.WriteAsync(buffer.AsMemory(0,n),token);
                }
            }
            await Fetch(Release,Runtime,8194445);
            await Fetch(Weights,Model,59707625);
            await Verify(stage,token);
            token.ThrowIfCancellationRequested();
            Directory.Move(stage,folder);
        }
        finally { if (Directory.Exists(stage)) Directory.Delete(stage,true); }
    }

    private static async Task Verify(string folder, CancellationToken token)
    {
        async Task Check(string name, string hash)
        {
            using var file = File.OpenRead(Path.Combine(folder,name));
            if (!Convert.ToHexString(await SHA256.HashDataAsync(file,token)).Equals(hash,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Local speech files did not pass verification. Nothing was run.");
        }
        await Check(Runtime,"49dcc16de826f20bd53d44f947a1ae49dfa81f86cad67a64d80820cb192d674a");
        await Check(Model,"422f1ae452ade6f30a004d7e5c6a43195e4433bc370bf23fac9cc591f01a8898");
    }

    internal static async Task<LocalSpeech> Open(string folder, string stage, CancellationToken token)
    {
        using var runtime = File.OpenRead(Path.Combine(folder,Runtime));
        await Verify(folder,token);
        using var zip = new ZipArchive(runtime,ZipArchiveMode.Read);
        foreach (var item in zip.Entries)
        {
            token.ThrowIfCancellationRequested();
            if (item.FullName != "Release/" + item.Name ||
                !(item.Name == "whisper-cli.exe" || item.Name.EndsWith(".dll"))) continue;
            item.ExtractToFile(Path.Combine(stage,item.Name));
        }
        return new(Path.Combine(stage,"whisper-cli.exe"),Path.Combine(folder,Model));
    }
}
