using System.Text.Json;

namespace ClueTape.Core;

// Separate from the session and every export. No source path, trace or delivery permission.
public sealed record ReviewState(Guid SessionId, long Playhead, Guid? Selected, string Draft,
    string Search = "", int EventKind = 0, string? Track = null, bool Nearby = false)
{
    private const string FileName = ".cluetape-review.json";

    public static ReviewState? Load(string folder, Session session)
    {
        if (session.NotesOnly || session.DurationMs < 1) return null;
        var file = new FileInfo(Path.Combine(folder,FileName));
        try
        {
            if (!file.Exists || file.Length > 32000 || file.LinkTarget != null) return null;
            var state = JsonSerializer.Deserialize<ReviewState>(File.ReadAllText(file.FullName),Disk.Compact);
            if (state == null || state.SessionId != session.Id || state.Draft is not { Length: <= 2000 } ||
                state.Search is not { Length: <= 120 } || state.Track?.Length > 12) return null;
            return state with { Playhead = Math.Clamp(state.Playhead,0,session.DurationMs-1) };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    public void Save(string folder, Session session)
    {
        if (SessionId != session.Id || session.PendingVideo) return;
        var file = Path.Combine(folder,FileName);
        if (session.Protected)
        {
            // Clear prior local filters and draft once this review becomes private.
            Disk.SaveJson(file,new ReviewState(SessionId,0,null,""));
            return;
        }
        Disk.SaveJson(file,this);
    }
}
