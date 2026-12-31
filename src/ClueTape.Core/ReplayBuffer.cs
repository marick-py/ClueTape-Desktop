using System.Buffers.Binary;
using System.Text;

namespace ClueTape.Core;

// The pinned Media Foundation muxer writes one H.264 track and one run per fragment.
// Reject other layouts before publishing a portion of the stream.
public sealed class ReplayBuffer : Stream
{
    private readonly int seconds, maxBytes;
    private readonly object gate = new();
    private readonly LinkedList<Fragment> fragments = new();
    private readonly byte[] boxHeader = new byte[8];
    private byte[]? ftyp, moov, pending, moof;
    private int headerBytes, received, reserved;
    private long position, length, moovOffset, ticks;
    private uint trackId, scale;
    private int skip;
    private bool failed, disposed;

    private sealed record Fragment(byte[] Header, byte[] Data, Run Run, long From, long Until);
    private readonly record struct Run(int Sequence, int Track, int Base, int Table, int Count, long Bytes,
        long Duration, long PresentationEnd, long PresentationStart);
    private readonly record struct Box(int Start, int Payload, int End);
    private readonly record struct Movie(Box MovieHeader, Box TrackHeader, Box MediaHeader);

    public ReplayBuffer(int seconds, int maxBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxBytes, 1024);
        (this.seconds, this.maxBytes) = (seconds, maxBytes);
    }

    public override bool CanRead => false;
    public override bool CanSeek => !disposed;
    public override bool CanWrite => !disposed;
    public override long Length { get { lock (gate) return length; } }
    public long CompleteMs { get { lock (gate) return scale==0 ? 0 : ticks*1000/scale; } }
    public override long Position
    {
        get { lock (gate) return position; }
        set => Seek(value, SeekOrigin.Begin);
    }
    public override long Seek(long offset, SeekOrigin origin)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            long next = checked(offset + (origin switch
            {
                SeekOrigin.Begin => 0, SeekOrigin.Current => position, SeekOrigin.End => length,
                _ => throw new ArgumentOutOfRangeException(nameof(origin))
            }));
            Require(next >= 0 && next <= length);
            return position = next;
        }
    }
    public override void Flush() { }
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override void SetLength(long value)
    {
        lock (gate) Require(value == length);
    }
    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            Require(!failed);
            try
            {
                if (position != length)
                {
                    // The muxer can seek back to rewrite initialization metadata when it stops.
                    Require(moov != null && position >= moovOffset && position + buffer.Length <= moovOffset + moov.Length);
                    buffer.CopyTo(moov.AsSpan((int)(position - moovOffset)));
                    position += buffer.Length;
                    return;
                }
                while (!buffer.IsEmpty)
                {
                    if (skip > 0)
                    {
                        int ignored = Math.Min(skip, buffer.Length);
                        skip -= ignored;
                        buffer = buffer[ignored..];
                        Advance(ignored);
                        continue;
                    }
                    if (pending == null)
                    {
                        int count = Math.Min(8 - headerBytes, buffer.Length);
                        buffer[..count].CopyTo(boxHeader.AsSpan(headerBytes));
                        headerBytes += count;
                        buffer = buffer[count..];
                        Advance(count);
                        if (headerBytes != 8) continue;
                        headerBytes = 0;
                        int size = checked((int)U32(boxHeader, 0));
                        Require(size >= 8);
                        var type = Type(boxHeader, 4);
                        if (type is "uuid" or "pdin" or "free" or "mfra")
                        {
                            Require(moof == null && (type != "mfra" || moov != null));
                            skip = size - 8;
                            continue;
                        }
                        Require(type is "ftyp" or "moov" or "moof" or "mdat");
                        Require(type == "mdat" || size <= 1_048_576);
                        Reserve(size);
                        pending = new byte[size];
                        boxHeader.CopyTo(pending, 0);
                        received = 8;
                    }
                    int copied = Math.Min(pending.Length - received, buffer.Length);
                    buffer[..copied].CopyTo(pending.AsSpan(received));
                    received += copied;
                    buffer = buffer[copied..];
                    Advance(copied);
                    if (received == pending.Length)
                    {
                        Accept(pending);
                        pending = null;
                    }
                }
            }
            catch (Exception ex) when (ex is InvalidDataException or OverflowException or ArgumentOutOfRangeException)
            {
                failed = true;
                throw Invalid();
            }

        }
    }

    private void Advance(int count) => length = position = checked(length + count);

    private void Reserve(int size)
    {
        while (size > maxBytes - reserved && Evict()) { }
        Require(size <= maxBytes - reserved);
        reserved += size;
    }

    private bool Evict()
    {
        if (fragments.First is not { } entry) return false;
        reserved -= entry.Value.Header.Length + entry.Value.Data.Length;
        fragments.RemoveFirst();
        return true;
    }

    private void Accept(byte[] box)
    {
        switch (Type(box, 4))
        {
            case "ftyp":
                Require(ftyp == null && moov == null && box.Length >= 16);
                ftyp = box;
                break;
            case "moov":
                Require(ftyp != null && moov == null);
                moovOffset = length - box.Length;
                moov = box;
                InspectMovie(box, out trackId, out scale);
                break;
            case "moof":
                Require(moov != null && moof == null);
                moof = box;
                break;
            case "mdat":
                Require(moof != null);
                var header = moof!;
                var run = InspectRun(header, trackId, length - box.Length + 8, ticks);
                Require(run.Bytes == box.Length - 8);
                long until = checked(ticks + run.Duration);
                fragments.AddLast(new Fragment(header, box, run, ticks, until));
                moof = null;
                ticks = until;
                while (fragments.First is { } first && first.Value.Until <= ticks - (long)seconds * scale) Evict();
                break;
        }
    }

    public (long From, long Until) Snapshot(string output, long requestedEndMs)
    {
        List<Fragment> pinned = [];
        byte[] init, fileType;
        int cut = 0, skipBytes = 0;
        long origin = 0, until;
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            Require(!failed && moov != null && ftyp != null && requestedEndMs >= 0);
            var movie = InspectMovie(moov!, out uint id, out uint units);
            Require(id == trackId && units == scale);
            long end = checked((long)((decimal)requestedEndMs * scale / 1000));
            long cutoff = Math.Max(0, end - (long)seconds * scale);
            var last = fragments.Last;
            while (last != null && Math.Max(last.Value.Until, last.Value.Run.PresentationEnd) > end) last = last.Previous;
            if (last == null || last.Value.Until <= cutoff) throw Invalid();

            // A reordered presentation frame in a later fragment must also be inside the request.
            LinkedListNode<Fragment>? first = last;
            for (var entry = last.Previous; entry != null &&
                 Math.Max(entry.Value.Until, entry.Value.Run.PresentationEnd) <= end && entry.Value.Until > cutoff;
                 entry = entry.Previous) first = entry;
            while (first != null)
            {
                if (FindSync(first.Value, cutoff, out cut, out skipBytes, out origin)) break;
                if (first == last) throw Invalid();
                first = first.Next;
            }
            if (first == null) throw Invalid();
            until = Math.Max(last.Value.Until, last.Value.Run.PresentationEnd);
            for (var entry = first.Next; entry != last.Next && entry != null; entry = entry.Next)
            {
                Require(entry.Value.Run.PresentationStart >= origin);
                until = Math.Max(until, entry.Value.Run.PresentationEnd);
            }

            fileType = ftyp!;
            init = (byte[])moov!.Clone();
            SetDuration(init, movie.MovieHeader, false, until - origin);
            SetDuration(init, movie.TrackHeader, true, until - origin,
                U32(init, Field(init, movie.MovieHeader)));
            SetDuration(init, movie.MediaHeader, false, until - origin);
            for (var entry = first; entry != last.Next && entry != null; entry = entry.Next)
                pinned.Add(entry.Value);
        }
        // The studio permits one save at a time. Never hold the encoder lock during disk I/O.
        using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        file.Write(fileType);
        file.Write(init);
        uint sequence = 1;
        foreach (var fragment in pinned)
        {
            WriteFragment(file, fragment, cut, skipBytes, sequence++);
            cut = skipBytes = 0;
        }
        return ((long)Math.Ceiling(origin * 1000m / scale), (long)Math.Ceiling(until * 1000m / scale));
    }

    private static bool FindSync(Fragment fragment, long cutoff, out int cut, out int skipBytes, out long origin)
    {
        var (header, data, run, from, _) = fragment;
        origin = from;
        skipBytes = 0;
        for (cut = 0; cut < run.Count; cut++)
        {
            int sample = run.Table + 16 * cut;
            int size = checked((int)U32(header, sample + 4));
            if (origin >= cutoff && (U32(header, sample + 8) & 0x10000) == 0 && IsIdr(data.AsSpan(8 + skipBytes, size)))
            {
                long cursor = origin;
                bool safe = true;
                for (int i = sample; i < header.Length; i += 16)
                {
                    safe &= cursor + unchecked((int)U32(header, i + 12)) >= origin;
                    cursor += U32(header, i);
                }
                if (safe) return true;
            }
            origin += U32(header, sample);
            skipBytes += size;
        }
        return false;
    }

    private static bool IsIdr(ReadOnlySpan<byte> sample)
    {
        while (sample.Length >= 5)
        {
            uint size = U32(sample, 0);
            if (size == 0 || size > sample.Length - 4) return false;
            int type = sample[4] & 31;
            if (type is >= 1 and <= 5) return type == 5;
            sample = sample[(4 + (int)size)..];
        }
        return false;
    }

    private static void WriteFragment(Stream file, Fragment fragment, int cut, int skipBytes, uint sequence)
    {
        var run = fragment.Run;
        int removed = cut * 16;
        var header = new byte[fragment.Header.Length - removed];
        fragment.Header.AsSpan(0, run.Table).CopyTo(header);
        fragment.Header.AsSpan(run.Table + removed).CopyTo(header.AsSpan(run.Table));
        Put(header, 0, (uint)header.Length);
        Put(header, run.Track, U32(header, run.Track) - (uint)removed);
        int trun = run.Table - 20;
        Put(header, trun, U32(header, trun) - (uint)removed);
        Put(header, run.Table - 8, (uint)(run.Count - cut));
        Put(header, run.Sequence, sequence);
        BinaryPrimitives.WriteUInt64BigEndian(header.AsSpan(run.Base), (ulong)(file.Position + header.Length + 8));
        file.Write(header);
        Span<byte> dataHeader = stackalloc byte[8];
        fragment.Data.AsSpan(0, 8).CopyTo(dataHeader);
        Put(dataHeader, 0, (uint)(fragment.Data.Length - skipBytes));
        file.Write(dataHeader);
        file.Write(fragment.Data.AsSpan(8 + skipBytes));
    }

    private Movie InspectMovie(byte[] data, out uint id, out uint units)
    {
        var root = new Box(0, 8, data.Length);
        var movie = Child(data, root, "mvhd");
        var track = Child(data, root, "trak");
        Require(!Has(data, track, "edts"));
        var header = Child(data, track, "tkhd");
        var media = Child(data, track, "mdia");
        var mdhd = Child(data, media, "mdhd");
        var handler = Child(data, media, "hdlr");
        var table = Child(data, Child(data, media, "minf"), "stbl");
        var description = Child(data, table, "stsd");
        Require(description.End - description.Payload >= 94 && U32(data, description.Payload + 4) == 1 &&
            Type(data, description.Payload + 12) == "avc1");
        var codec = Child(data, new Box(description.Start, description.Payload + 94, description.End), "avcC");
        Require(codec.End - codec.Payload >= 5 && (data[codec.Payload + 4] & 3) == 3 &&
            handler.End - handler.Payload >= 12 && Type(data, handler.Payload + 8) == "vide");
        foreach (var name in new[] { "stts", "stsc", "stco" })
        {
            var empty = Child(data, table, name);
            Require(empty.End - empty.Payload == 8 && U32(data, empty.Payload + 4) == 0);
        }
        var size = Child(data, table, "stsz");
        Require(size.End - size.Payload == 12 && U32(data, size.Payload + 8) == 0 && !Has(data, table, "co64"));
        id = U32(data, Field(data, header));
        units = U32(data, Field(data, mdhd));
        var defaults = Child(data, Child(data, root, "mvex"), "trex");
        Require(defaults.End - defaults.Payload == 24 && U32(data, defaults.Payload + 4) == id &&
            U32(data, defaults.Payload + 8) == 1 && id != 0 && units != 0 && U32(data, Field(data, movie)) != 0);
        return new(movie, header, mdhd);
    }

    private static Run InspectRun(byte[] data, uint id, long dataOffset, long from)
    {
        var root = new Box(0, 8, data.Length);
        var seq = Child(data, root, "mfhd");
        var track = Child(data, root, "traf");
        var settings = Child(data, track, "tfhd");
        var run = Child(data, track, "trun");
        Require(seq.Payload == 16 && seq.End == track.Start && track.End == data.Length &&
            settings.Start == track.Payload && settings.End == run.Start && run.End == track.End &&
            settings.End - settings.Payload == 20 && U32(data, settings.Payload) == 1 &&
            U32(data, settings.Payload + 4) == id && U32(data, settings.Payload + 16) == 0 &&
            BinaryPrimitives.ReadUInt64BigEndian(data.AsSpan(settings.Payload + 8)) == (ulong)dataOffset &&
            run.End - run.Payload >= 28 && U32(data, run.Payload) == 0x01000f01 && U32(data, run.Payload + 8) == 0);
        int table = run.Payload + 12, count = checked((int)U32(data, run.Payload + 4));
        Require(count > 0 && count <= 100_000 && run.End - table == 16 * count);
        long bytes = 0, cursor = from, until = 0, earliest = long.MaxValue;
        for (int pos = table; pos < run.End; pos += 16)
        {
            uint duration = U32(data, pos), size = U32(data, pos + 4);
            long pts = checked(cursor + unchecked((int)U32(data, pos + 12)));
            Require(duration != 0 && size != 0 && pts >= 0);
            bytes += size;
            cursor += duration;
            until = Math.Max(until, pts + duration);
            earliest = Math.Min(earliest, pts);
        }
        return new(seq.Payload + 4, track.Start, settings.Payload + 8, table, count, bytes, cursor - from, until, earliest);
    }

    private void SetDuration(byte[] data, Box box, bool track, long ticks, uint units = 0)
    {
        int field = Field(data, box);
        uint timeScale = units == 0 ? U32(data, field) : units;
        ulong duration = checked((ulong)Math.Ceiling((decimal)ticks * timeScale / scale));
        int at = field + (track ? 8 : 4);
        Require(at + (data[box.Payload] == 1 ? 8 : 4) <= box.End);
        if (data[box.Payload] == 1) BinaryPrimitives.WriteUInt64BigEndian(data.AsSpan(at), duration);
        else Put(data, at, checked((uint)duration));
    }

    private static int Field(byte[] data, Box box)
    {
        Require(box.Payload < box.End && data[box.Payload] <= 1);
        int at = box.Payload + (data[box.Payload] == 1 ? 20 : 12);
        Require(at + 4 <= box.End);
        return at;
    }

    private static bool Has(byte[] data, Box parent, string name) => Find(data, parent, name).End != 0;
    private static Box Child(byte[] data, Box parent, string name)
    {
        var box = Find(data, parent, name);
        Require(box.End != 0);
        return box;
    }

    private static Box Find(byte[] data, Box parent, string name)
    {
        Box result = default;
        for (int position = parent.Payload; position < parent.End;)
        {
            Require(parent.End - position >= 8);
            uint length = U32(data, position);
            Require(length >= 8 && length <= parent.End - position);
            int end = position + (int)length;
            if (Type(data, position + 4) == name)
            {
                Require(result.End == 0);
                result = new(position, position + 8, end);
            }
            position = end;
        }
        return result;
    }

    private static uint U32(ReadOnlySpan<byte> data, int at) => BinaryPrimitives.ReadUInt32BigEndian(data[at..]);
    private static void Put(Span<byte> data, int at, uint value) => BinaryPrimitives.WriteUInt32BigEndian(data[at..], value);
    private static string Type(ReadOnlySpan<byte> data, int at) => Encoding.ASCII.GetString(data.Slice(at, 4));
    private static InvalidDataException Invalid() => new("No supported complete video interval is available in Replay.");
    private static void Require(bool condition) { if (!condition) throw Invalid(); }

    protected override void Dispose(bool disposing)
    {
        lock (gate)
        {
            disposed = true;
            ftyp = moov = pending = moof = null;
            fragments.Clear();
        }
        base.Dispose(disposing);
    }
}
