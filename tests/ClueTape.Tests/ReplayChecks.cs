using System.Buffers.Binary;
using System.Text;
using ClueTape.Core;

internal static class ReplayChecks
{
    internal static void Run(string root, Action<bool, string> check)
    {
        using var buffer = new ReplayBuffer(3, 4096);
        byte[] init = Header();
        Feed(buffer, init);
        for (int i = 0; i < 10; i++) Feed(buffer, Fragment(buffer.Length, i));

        var partial = Fragment(buffer.Length, 10);
        Feed(buffer, partial[..^2]);
        string output = Path.Combine(root, "bounded-replay.mp4");
        var saved = buffer.Snapshot(output, 11000);
        var bytes = File.ReadAllBytes(output);
        check(saved == (8500L, 10000L) && bytes.Length < 4096,
            "Replay starts on the next IDR within three seconds and ends before an incomplete fragment");
        check(FragmentRecovery.FrameTimes(output, default).SequenceEqual(new long[] { 0, 500, 1000 }),
            "Replay rebases the partial first run and preserves subsequent frame times");

        using var tight = new ReplayBuffer(60, 1024);
        Feed(tight, init);
        for (int i = 0; i < 8; i++) Feed(tight, Fragment(tight.Length, i));
        var capped = tight.Snapshot(Path.Combine(root, "byte-capped-replay.mp4"), 8000);
        check(capped.From > 0 && capped.Until == 8000, "Replay evicts old fragments at the byte cap");

        using var invalid = new ReplayBuffer(3, 4096);
        Feed(invalid, init);
        try
        {
            Feed(invalid, Fragment(invalid.Length + 1, 0));
            check(false, "Replay rejects mismatched absolute media offsets");
        }
        catch (InvalidDataException) { check(true, "Replay rejects mismatched absolute media offsets"); }
    }

    private static void Feed(Stream stream, byte[] bytes)
    {
        for (int at = 0; at < bytes.Length; at += 7)
            stream.Write(bytes.AsSpan(at, Math.Min(bytes.Length - at, 7)));
    }

    private static byte[] Header() =>
    [
        .. Box("ftyp", new byte[8]),
        .. Box("moov",
            Box("mvhd", Values(0, 0, 0, 1000, 0)),
            Box("trak", Box("tkhd", Values(0, 0, 0, 1, 0, 0)),
                Box("mdia", Box("mdhd", Values(0, 0, 0, 1000, 0)),
                    Box("hdlr", Values(0, 0), "vide"u8.ToArray()),
                    Box("minf", Box("stbl",
                        Box("stsd", Values(0, 1), Box("avc1", new byte[78], Box("avcC", [1, 0, 0, 0, 3]))),
                        Box("stts", Values(0, 0)), Box("stsc", Values(0, 0)),
                        Box("stco", Values(0, 0)), Box("stsz", Values(0, 0, 0)))))),
            Box("mvex", Box("trex", Values(0, 1, 1, 0, 0, 0))))
    ];

    private static byte[] Fragment(long at, int number)
    {
        const uint dependent = 0x10000;
        uint flags = number % 2 == 0 ? 0u : dependent;
        var moof = Box("moof", Box("mfhd", Values(0, (uint)number + 1)), Box("traf",
            Box("tfhd", Values(1, 1, 0, 0, 0)),
            Box("trun", Values(0x01000f01, 2, 0, 500, 5, dependent, 0, 500, 5, flags, 0))));
        BinaryPrimitives.WriteUInt64BigEndian(moof.AsSpan(48), (ulong)(at + moof.Length + 8));
        return [.. moof, .. Box("mdat", Values(1), [0x41], Values(1), [flags == 0 ? (byte)0x65 : (byte)0x41])];
    }

    private static byte[] Box(string type, params byte[][] contents) =>
        [.. Values(8 + (uint)contents.Sum(c => c.Length)), .. Encoding.ASCII.GetBytes(type), .. contents.SelectMany(c => c)];

    private static byte[] Values(params uint[] numbers)
    {
        byte[] data = new byte[4 * numbers.Length];
        for (int i = 0; i < numbers.Length; i++) BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(i * 4), numbers[i]);
        return data;
    }
}
