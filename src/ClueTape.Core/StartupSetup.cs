using System.Text.Json;

namespace ClueTape.Core;

// Only values the user explicitly saves for the next launch. Never persist a
// source, path, audio device, audio toggle, note, search, trace or export option.
public sealed record StartupSetup(
    int Fps = 30, int Mbps = 10, bool Hardware = true, bool Cursor = true,
    LogDetail Detail = LogDetail.Clicks, AgentProfile FirstRead = AgentProfile.Quick,
    bool Thumbnails = true, bool Large = false, bool Shortcuts = true, int ReserveMb = 1000)
{
    private StartupSetup Checked()
    {
        if (ReserveMb is not (500 or 1000 or 5000 or 10000) || Fps is not (15 or 30 or 60) || Mbps is not (4 or 10 or 18 or 30) ||
            !Enum.IsDefined(Detail) || !Enum.IsDefined(FirstRead))
            throw new InvalidDataException("Unsupported startup settings.");
        return this;
    }

    public static StartupSetup Load(string folder)
    {
        string path = Path.Combine(folder, "startup.json");
        if (!File.Exists(path) && Path.GetFileName(folder) == "ClueTape" && Path.GetDirectoryName(folder) is { } parent)
            path = Path.Combine(parent, "OrmaLoop", "startup.json");
        if (!File.Exists(path)) return new();
        using var file = File.OpenRead(path);
        if (file.Length > 8192) throw new InvalidDataException("Startup settings too large.");
        var setup = JsonSerializer.Deserialize<StartupSetup>(file, Disk.Compact)
            ?? throw new InvalidDataException("Empty startup settings.");
        return setup.Checked();
    }

    public void Save(string folder)
    {
        Checked();
        Directory.CreateDirectory(folder);
        Disk.SaveJson(Path.Combine(folder, "startup.json"), this);
    }
}
