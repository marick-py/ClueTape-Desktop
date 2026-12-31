using ClueTape.Desktop;

internal static partial class Program
{
    private static void EditorResumeChecks(string root)
    {
        Check(Editor.LoopRange(5000, 10000) == (3000L, 7000L), "Marker loop spans two seconds on either side");
        Check(Editor.LoopRange(0, 10000) == (0L, 2000L), "Loop at the first frame starts at zero");
        Check(Editor.LoopRange(9999, 10000) == (7999L, 10000L), "Loop at the final frame reaches the playable end");
        Check(Editor.LoopRange(1100, 2300) == (0L, 2300L), "Short video loops across its available range");
    }
}
