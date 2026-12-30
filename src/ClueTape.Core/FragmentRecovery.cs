using System.Buffers.Binary;
using System.Text;

namespace ClueTape.Core;

// Recovery is limited to complete moof/mdat pairs. Never repair in place.
// Scan headers only. A capture can be many gigabytes.
public static class FragmentRecovery
{
    private readonly record struct Box(string Type,long Start,long End);
    private sealed record Track(uint Scale, bool Video)
    {
        public long Ticks;
    }
    private static uint Read32(Stream file)
    {
        Span<byte> value = stackalloc byte[4];
        file.ReadExactly(value);
        return BinaryPrimitives.ReadUInt32BigEndian(value);
    }
    private static long Read64(Stream file) => checked((long)(((ulong)Read32(file)<<32) | Read32(file)));
    private static string FourCC(Stream file)
    {
        Span<byte> bytes = stackalloc byte[4];
        file.ReadExactly(bytes);
        return Encoding.ASCII.GetString(bytes);
    }
    private static IEnumerable<Box> Children(Stream stream, long from, long until, bool allowTail=false)
    {
        for (long p=from; p<until;)
        {
            if (until-p < 8)
            {
                if (allowTail) yield break;
                throw Invalid();
            }
            stream.Position=p;
            long length=Read32(stream);
            string type=FourCC(stream);
            if (length==1 && until-p>=16) length=Read64(stream);
            if (length<stream.Position-p || length>until-p)
            {
                if (allowTail) yield break;
                throw Invalid();
            }
            yield return new(type,stream.Position,p+length);
            p+=length;
        }
    }

    private static InvalidDataException Invalid() => new("No supported, complete video fragments were found. Keep the original and review the saved notes.");
    private static Box Child(Stream file,Box parent,string type)
    {
        var box=Children(file,parent.Start,parent.End).FirstOrDefault(b=>b.Type==type);
        if (box.End==0) throw Invalid();
        return box;
    }
    private static uint HeaderField(Stream file,Box header)
    {
        file.Position=header.Start;
        var version=Read32(file)>>24;
        if (version>1) throw Invalid();
        file.Position+=version==1 ? 16 : 8;
        if (file.Position+4>header.End) throw Invalid();
        return Read32(file);
    }

    private static long ReadRun(Stream file,Box traf,Dictionary<uint,Track> tracks,List<long>? frames)
    {
        var header=Child(file,traf,"tfhd");
        file.Position=header.Start;
        uint flags=Read32(file);
        if (!tracks.TryGetValue(Read32(file),out var track)) throw Invalid();
        if ((flags&1)!=0) file.Position+=8;
        if ((flags&2)!=0) file.Position+=4;
        uint duration=(flags&8)!=0 ? Read32(file) : 0;
        uint size=(flags&16)!=0 ? Read32(file) : 0;
        if (file.Position>header.End) throw Invalid();
        long bytes=0;
        foreach (var run in Children(file,traf.Start,traf.End))
        {
            file.Position=run.Start;
            if (run.Type=="tfdt")
            {
                var version=Read32(file)>>24;
                var start=version==1 ? Read64(file) : Read32(file);
                if (version>1 || file.Position>run.End || start!=track.Ticks) throw Invalid();
            }
            if (run.Type!="trun") continue;
            uint fields=Read32(file), count=Read32(file);
            if (count is 0 or > 100000) throw Invalid();
            if ((fields&1)!=0) file.Position+=4;
            if ((fields&4)!=0) file.Position+=4;
            for (int i=0;i<count;i++)
            {
                var ticks=(fields&256)!=0 ? Read32(file) : duration;
                var length=(fields&512)!=0 ? Read32(file) : size;
                if ((fields&1024)!=0) file.Position+=4;
                long composition=0;
                if ((fields&2048)!=0)
                {
                    uint offset=Read32(file);
                    composition=(fields>>24)==1 ? unchecked((int)offset) : offset;
                }
                if (frames != null && track.Video)
                {
                    if (frames.Count >= 2000000 || (fields>>24)>1) throw Invalid();
                    var pts=checked(track.Ticks+composition);
                    if (pts<0) throw Invalid();
                    frames.Add((long)Math.Round(pts*1000m/track.Scale));
                }
                if (ticks==0 || length==0 || file.Position>run.End) throw Invalid();
                track.Ticks=checked(track.Ticks+ticks);
                bytes=checked(bytes+length);
            }
            if (file.Position!=run.End) throw Invalid();
        }
        return bytes;
    }

    private static long Trailer(Stream file)
    {
        if (file.Length<24) return -1;
        file.Position=file.Length-16;
        if (Read32(file)!=16 || FourCC(file)!="mfro" || Read32(file)!=0) return -1;
        long size=Read32(file);
        if (size<24 || size>file.Length) return -1;
        file.Position=file.Length-size;
        return Read32(file)==size ? file.Position : -1;
    }

    public static bool ClosedIndex(string path)
    {
        using var file=File.OpenRead(path);
        return Trailer(file)>=0 && FourCC(file) is "mfra" or "free";
    }

    // Only the writer of a new capture calls this, before handing it to the library.
    // Media Foundation can treat the last random-access point as the movie end.
    // Keep the entire optional index as padding. Read duration from the finalized
    // movie header. No sample, audio, offset or fragment is moved or rewritten.
    public static void FinishNewCapture(string path)
    {
        using var file=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.Read);
        long tag=Trailer(file);
        if (tag<0 || FourCC(file)!="mfra") return;
        var movie=Children(file,0,file.Length).FirstOrDefault(b=>b.Type=="moov");
        if (movie.End==0) return;
        var header=Child(file,movie,"mvhd");
        if (HeaderField(file,header)==0) return;
        bool wide=file.Position-header.Start==24;
        if (file.Position+(wide?8:4)>header.End || (wide?Read64(file):Read32(file))<=0) return;
        file.Position=tag;
        file.Write("free"u8);
        file.Flush(true);
    }

    // The sample table is independent of nominal FPS. Unsupported edit lists and
    // incomplete metadata must fall back to a labeled time request, never invented PTS.
    public static long[] FrameTimes(string path,CancellationToken cancel)
    {
        try
        {
            using var file=File.OpenRead(path);
            List<long> frames=[];
            Scan(file,cancel,frames);
            frames.Sort();
            return frames.ToArray();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or OverflowException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static (long Prefix,long DurationAt,uint MovieScale,bool Wide,decimal Seconds) Scan(
        Stream file,CancellationToken cancel,List<long>? frames)
    {
        var tracks=new Dictionary<uint,Track>();
        Box fragment=default;
        long prefix=0, durationAt=0;
        uint movieScale=0;
        bool wide=false;
        foreach (var box in Children(file,0,file.Length,true))
        {
            cancel.ThrowIfCancellationRequested();
            if (box.Type=="moov" && durationAt==0 && prefix==0)
            {
                var mvhd=Child(file,box,"mvhd");
                movieScale=HeaderField(file,mvhd);
                durationAt=file.Position;
                wide=durationAt-mvhd.Start==24;
                if (movieScale==0 || durationAt+(wide?8:4)>mvhd.End) throw Invalid();
                foreach (var track in Children(file,box.Start,box.End).Where(c=>c.Type=="trak"))
                {
                    if (frames!=null && Children(file,track.Start,track.End).Any(b=>b.Type=="edts")) throw Invalid();
                    uint id=HeaderField(file,Child(file,track,"tkhd"));
                    var media=Child(file,track,"mdia");
                    uint scale=HeaderField(file,Child(file,media,"mdhd"));
                    var handler=Child(file,media,"hdlr");
                    if (handler.End-handler.Start<12 || scale==0) throw Invalid();
                    file.Position=handler.Start+8;
                    var kind=FourCC(file);
                    if (kind is not ("vide" or "soun") || !tracks.TryAdd(id,new(scale,kind=="vide"))) throw Invalid();
                }
            }
            else if (box.Type=="moof" && fragment.End==0) fragment=box;
            else if (box.Type=="mdat" && fragment.End!=0)
            {
                long bytes=0;
                foreach(var traf in Children(file,fragment.Start,fragment.End).Where(c=>c.Type=="traf"))
                    bytes=checked(bytes+ReadRun(file,traf,tracks,frames));
                if (bytes==0 || bytes!=box.End-box.Start) throw Invalid();
                fragment=default;
                prefix=box.End;
            }
            else if (box.Type=="mfra") break;
            else if (box.Type is not ("ftyp" or "uuid" or "pdin" or "free" or "sidx")) throw Invalid();
        }
        if (prefix==0 || tracks.Values.Count(t=>t.Video)!=1 || tracks.Values.Any(t=>t.Ticks==0)) throw Invalid();
        var video=tracks.Values.Single(t=>t.Video);
        decimal seconds=(decimal)video.Ticks/video.Scale;
        if (seconds<0.25m || seconds>86400 || tracks.Values.Any(t=>Math.Abs((decimal)t.Ticks/t.Scale-seconds)>1)) throw Invalid();

        return (prefix,durationAt,movieScale,wide,seconds);
    }

    public static async Task<long> CopyAsync(string path,string destination,CancellationToken cancel)
    {
        using var file=File.OpenRead(path);
        var (prefix,durationAt,movieScale,wide,seconds)=Scan(file,cancel,null);
        // mvhd can still report the original duration after the final fragment was lost.
        var header=new byte[wide?8:4];
        long units=(long)Math.Round(seconds*movieScale);
        if (wide) BinaryPrimitives.WriteInt64BigEndian(header,units);
        else BinaryPrimitives.WriteUInt32BigEndian(header,checked((uint)units));
        file.Position=0;
        await using var target=new FileStream(destination,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true);
        var buffer=new byte[131072];
        while (file.Position<prefix)
        {
            int read=await file.ReadAsync(buffer.AsMemory(0,(int)Math.Min(buffer.Length,prefix-file.Position)),cancel);
            if (read==0) throw Invalid();
            await target.WriteAsync(buffer.AsMemory(0,read),cancel);
        }
        target.Position=durationAt;
        await target.WriteAsync(header,cancel);
        return (long)(seconds*1000);
    }
}
