using System.Text.Json;

namespace ClueTape.Core;

public sealed record SpokenWord(long? From, long? Until, string Text);
public static class SpeechTiming
{
    public const string Filename = ".cluetape-speech.json";
    private sealed record Stored(Guid? Owner,long From,long Until,string Text,SpokenWord[]? Words);
    private sealed record Local(Guid Session,Stored[] Cues);

    public static void Save(string folder, Session session, IReadOnlyList<Cue> cues)
    {
        if (session.NotesOnly) throw new InvalidOperationException("Speech is unavailable for this session.");
        Disk.SaveJson(Path.Combine(folder,Filename),new Local(session.Id,
            cues.Select(c=>new Stored(c.Owner,c.From,c.Until,c.Text,c.Words)).ToArray()));
    }

    public static IReadOnlyList<Cue> Load(string folder,Session session)
    {
        var file = new FileInfo(Path.Combine(folder,Filename));
        if (session.NotesOnly || !file.Exists || file.LinkTarget!=null || file.Length>32*1024*1024)
            throw new InvalidDataException("Local speech unavailable.");
        var saved = JsonSerializer.Deserialize<Local>(File.ReadAllText(file.FullName),Disk.Compact);
        if (saved==null || saved.Session!=session.Id || saved.Cues is not {Length: <=50000})
            throw new InvalidDataException("Speech does not belong to this session.");
        var ids = session.Markers.Where(session.Shared).Select(m=>m.Id).ToHashSet();
        List<Cue> result=[];
        foreach (var cue in saved.Cues)
        {
            if (cue==null || cue.Owner is not Guid owner || !ids.Contains(owner)) continue;
            if (cue.From<0 || cue.Until<=cue.From || cue.Until>session.DurationMs ||
                string.IsNullOrWhiteSpace(cue.Text) || cue.Text.Contains('\n') || cue.Text.Contains('\r'))
                throw new InvalidDataException("Invalid local speech interval.");
            var words=cue.Words;
            if (words!=null && (words.Any(w=>w==null || w.From.HasValue!=w.Until.HasValue ||
                w.From<cue.From || w.Until>cue.Until || w.Until<=w.From) ||
                string.Join(" ",words.Select(w=>w.Text))!=cue.Text)) words=null;
            result.Add(new(cue.From,cue.Until,cue.Text) {Owner=owner,Words=words});
        }
        if (result.Count==0) throw new InvalidDataException("No saved speech for included markers.");
        return result;
    }

    // whisper.cpp's full JSON contains estimated *token* boundaries, often within words.
    // Return no word timings when the tokens do not faithfully reconstruct this phrase.
    public static IReadOnlyList<Cue> Read(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var cues = new List<Cue>();
        foreach (var phrase in doc.RootElement.GetProperty("transcription").EnumerateArray())
        {
            var text = phrase.GetProperty("text").GetString()?.Trim();
            var span = phrase.GetProperty("offsets");
            var from = span.GetProperty("from").GetInt64();
            var until = span.GetProperty("to").GetInt64();
            if (string.IsNullOrEmpty(text) || from < 0 || until <= from) continue;
            cues.Add(new(from,until,text) { Words = Words(phrase,text,from,until) });
        }
        if (cues.Count == 0) throw new InvalidDataException("No timed speech was detected.");
        return cues;
    }

    private static SpokenWord[]? Words(JsonElement phrase, string text, long from, long until)
    {
        if (!phrase.TryGetProperty("tokens",out var tokens) || tokens.ValueKind != JsonValueKind.Array) return null;
        List<SpokenWord> words = [];
        foreach (var token in tokens.EnumerateArray())
        {
            var part = token.GetProperty("text").GetString();
            if (string.IsNullOrWhiteSpace(part) || part.StartsWith("[_",StringComparison.Ordinal)) continue;
            long begin = 0, end = 0;
            bool valid = token.TryGetProperty("offsets",out var span) && span.ValueKind == JsonValueKind.Object &&
                span.TryGetProperty("from",out var a) && a.ValueKind == JsonValueKind.Number && a.TryGetInt64(out begin) &&
                span.TryGetProperty("to",out var b) && b.ValueKind == JsonValueKind.Number && b.TryGetInt64(out end) &&
                begin >= from && end <= until && end > begin && !(words.Count > 0 && begin < words[^1].Until);
            if (words.Count == 0 || char.IsWhiteSpace(part[0]))
                words.Add(new(valid ? begin : null,valid ? end : null,part.Trim()));
            else
            {
                var previous = words[^1];
                var combined = previous.Text + part;
                if (part.All(char.IsPunctuation)) words[^1] = previous with { Text=combined };
                else if (valid && previous.From != null) words[^1] = previous with { Text=combined,Until=end };
                else words[^1] = new(null,null,combined);
            }
        }
        return words.Any(w=>w.From.HasValue) && string.Join(" ",words.Select(w=>w.Text)) == text ? words.ToArray() : null;
    }
}
