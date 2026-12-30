namespace ClueTape.Core;

// Run once on a fresh capture. Keep automatic captions separate from typed notes
// so removing speech, excluding a marker or protecting the session still works.
public static class LiveReview
{
    public static IReadOnlyList<Cue> Link(Session session, IReadOnlyList<Cue> transcript)
    {
        if (session.NotesOnly || session.DurationMs <= 0 || session.Markers.Any(m => !m.Include))
            throw new InvalidOperationException("Automatic review requires a fresh, unrestricted recording.");
        if (transcript.Count > 50000) throw new InvalidDataException("Too many speech segments.");
        Assigned[] marked = session.Markers.Count == 0 ? [] :
            Timeline.Plan(session, 8, 12).Select(c => new Assigned(c)).ToArray();
        int original = session.Markers.Count;
        var sorted = transcript.OrderBy(c=>c.From).ToArray();
        var result = Group(true);
        if (session.Markers.Count > 200 && original < 200)
        {
            // Preserve explicit markers. Re-group *only* generated notes for dense narration.
            session.Markers.RemoveRange(original,session.Markers.Count-original);
            result = Group(false);
        }
        return result;

        List<Cue> Group(bool splitPhrases)
        {
            var result = new List<Cue>();
            Marker? voice = null;
            int length = 0;
            foreach (var cue in sorted)
            {
                if (cue.From < 0 || cue.From >= session.DurationMs || cue.Until <= cue.From ||
                    string.IsNullOrWhiteSpace(cue.Text)) continue;
                var until = Math.Min(cue.Until, session.DurationMs);
                var center = cue.From + (until - cue.From) / 2;
                var owner = Assigned.Nearest(marked, cue.From, until, center)?.Clip.Marker;
                var last = result.LastOrDefault();
                var text = cue.Text.Trim();
                // Collapse only immediately repeated words in the same context.
                if (last != null && last.Owner == (owner ?? voice)?.Id && cue.From <= last.Until + 750 &&
                    text.Equals(last.Text, StringComparison.OrdinalIgnoreCase)) continue;
                if (owner == null)
                {
                    if (voice == null || center - voice.AtMs > 11000 || (splitPhrases &&
                        (cue.From - last!.Until > 4000 || length + text.Length > 195)))
                    {
                        voice = session.Add(center, Category.Note);
                        length = 0;
                    }
                    length += text.Length + 1;
                    owner = voice;
                }
                else voice = null;
                result.Add(cue with { Until=until, Text=text, Owner=owner.Id,
                    Words=cue.Words?.All(w => w.From == null || (w.From >= cue.From && w.Until <= until)) == true ? cue.Words : null });
            }
            return result;
        }
    }
}
