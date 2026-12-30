using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ClueTape.Core;

// Only hashes, anonymous local IDs and display codes are stored. No note or path.
public sealed record Revision(Guid SessionId, string Common, Dictionary<Guid, Revision.RevisionItem> Items)
{
    public sealed record RevisionItem(string Id, string Hash);
    private const string Filename = ".cluetape-base.json";
    internal static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    [System.Text.Json.Serialization.JsonIgnore]
    public string Code => Hash($"{SessionId:N}|{Common}|" +
        string.Join("|", Items.OrderBy(x => x.Key).Select(x => $"{x.Key:N}/{x.Value.Id}/{x.Value.Hash}")))[..12];

    private static string ExistingPath(string folder)
    {
        string path = Path.Combine(folder, Filename);
        return File.Exists(path) ? path : Path.Combine(folder, ".ormaloop-base.json");
    }

    public static bool Exists(string folder) => File.Exists(ExistingPath(folder));

    public static Revision? Load(string folder, Session session)
    {
        if (session.NotesOnly) return null;
        string path = ExistingPath(folder);
        if (!File.Exists(path)) return null;
        var file = new FileInfo(path);
        if (file.Length > 100_000 || file.LinkTarget != null) throw new InvalidDataException("Invalid local baseline.");
        var revision = JsonSerializer.Deserialize<Revision>(File.ReadAllText(path), Disk.Compact)
            ?? throw new InvalidDataException("Empty baseline.");
        revision.Validate(session);
        return revision;
    }

    internal void Validate(Session session)
    {
        static bool Digest(string? value) => value is { Length: 64 } && value.All(char.IsAsciiHexDigit);
        if (session.NotesOnly || SessionId != session.Id || !Digest(Common) || Items is not { Count: >= 1 and <= 200 } ||
            Items.Any(pair => pair.Key == Guid.Empty || pair.Value is not { Id: { Length: 4 } id } ||
                id[0] != 'R' || !id[1..].All(char.IsAsciiDigit) || !Digest(pair.Value.Hash)) ||
            Items.Values.Select(x => x.Id).Distinct().Count() != Items.Count)
            throw new InvalidDataException("Baseline damaged or from another session.");
    }

    public void Save(string folder, Session session)
    {
        Validate(session);
        Disk.SaveJson(Path.Combine(folder, Filename), this);
    }
}
