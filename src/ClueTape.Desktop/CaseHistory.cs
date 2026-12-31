using ScreenRecorderLib;

namespace ClueTape.Desktop;

// Keep errors inside the managed boundary. A native recorder callback must never throw into the encoder.
internal sealed class HistoryStream(int seconds, int maximum, FileStream? original) : Stream
{
    internal ReplayBuffer Buffer { get; } = new(seconds,maximum);
    private long position,length;
    private int failed;
    internal bool Failed => Volatile.Read(ref failed)!=0;
    public override bool CanRead=>false;
    public override bool CanSeek=>true;
    public override bool CanWrite=>true;
    public override long Length=>length;
    public override long Position {get=>position;set=>Seek(value,SeekOrigin.Begin);}
    public override void Flush()
    {
        try { original?.Flush(); }
        catch(Exception) { Interlocked.Exchange(ref failed,1); }
    }
    public override long Seek(long offset,SeekOrigin origin)
    {
        long next=(origin==SeekOrigin.Current?position:origin==SeekOrigin.End?length:0)+offset;
        try
        {
            if(next<0 || next>length)throw new IOException();
            original?.Seek(next,SeekOrigin.Begin);
            if(!Failed) Buffer.Seek(next,SeekOrigin.Begin);
        }
        catch(Exception) { Interlocked.Exchange(ref failed,1); }
        return position=Math.Max(0,next);
    }
    public override int Read(byte[] data,int offset,int count)=>0;
    public override void SetLength(long value)
    {
        if(value!=length) Interlocked.Exchange(ref failed,1);
    }
    public override void Write(byte[] data,int offset,int count)
    {
        try
        {
            original?.Write(data,offset,count);
            if(!Failed)Buffer.Write(data,offset,count);
        }
        catch(Exception) { Interlocked.Exchange(ref failed,1); }
        position+=count;
        length=Math.Max(length,position);
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing){ Buffer.Dispose();original?.Dispose(); }
        base.Dispose(disposing);
    }
}

internal sealed class CaseHistory
{
    internal const int Limit=96*1024*1024;
    private readonly TaskCompletionSource<string?> end=new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Recorder recorder;
    private readonly HistoryStream stream;
    private readonly string? path;
    internal bool Ended=>end.Task.IsCompleted || stream.Failed;
    internal bool Continuous=>path!=null;
    internal long Start {get;}
    internal CaseHistory(CaseStore store,Target target,Session settings,int seconds,bool continuous)
    {
        CaseCapture.RequireVisible(target);
        var options=CaseCapture.Options(target,RecorderMode.Video,!settings.HideCursor);
        options.VideoEncoderOptions=CaptureJob.VideoSettings(settings,true);
        options.VideoEncoderOptions.IsLowLatencyEnabled=true;
        path=continuous ? Path.Combine(store.Folder,"continuous-"+Guid.NewGuid().ToString("N")+".mp4") : null;
        stream=new(seconds,Limit,path==null ? null : new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.Read));
        try
        {
            recorder=Recorder.CreateRecorder(options);
            recorder.OnRecordingComplete+=(_,_)=>end.TrySetResult(null);
            recorder.OnRecordingFailed+=(_,args)=>end.TrySetResult(CaptureJob.NativeError(args.Error));
            Start=store.Now;
            recorder.Record(stream);
        }
        catch { recorder?.Dispose();stream.Dispose();throw; }
    }
    internal async Task Save(string output,CaseAsset item,long requested)
    {
        if(Ended)throw new InvalidDataException("This source does not support Replay. Stop and switch to Manual.");
        long endMs=requested-Start;
        // The muxer can lag behind the screen. Wait for the requested time but never include later frames.
        for(int i=0;i<35 && stream.Buffer.CompleteMs<endMs && !Ended;i++)await Task.Delay(100);
        if(Ended)throw new InvalidDataException("Replay stopped before this range could be checked.");
        var range=await Task.Run(()=>stream.Buffer.Snapshot(output,endMs));
        var info=new Session();
        if(await MediaWriter.Inspect(output,info) || Math.Abs(info.DurationMs-(range.Until-range.From))>150)
            throw new InvalidDataException("Replay timing could not be verified.");
        await MediaWriter.ReadBack(output,info);
        item.Time=Start+range.From;
        item.Offset=range.From;
        item.CheckedUntil=requested+1;
        item.Duration=info.DurationMs;
        item.Width=info.VideoWidth;
        item.Height=info.VideoHeight;
    }
    internal async Task Stop()
    {
        try
        {
            if(!end.Task.IsCompleted)recorder.Stop();
            if(await end.Task.WaitAsync(TimeSpan.FromSeconds(15)) is string error)
                throw new InvalidDataException(error);
        }
        finally
        {
            try { await Task.Run(recorder.Dispose); }
            finally { stream.Dispose(); }
        }
        if(path!=null)
        {
            await Task.Run(()=>FragmentRecovery.FinishNewCapture(path));
            var info=new Session();
            await MediaWriter.Inspect(path,info);
            await MediaWriter.ReadBack(path,info);
        }
        if(stream.Failed)throw new InvalidDataException("Replay stopped. Unsupported encoder output or disk error. Saved cases remain local.");
    }
}
