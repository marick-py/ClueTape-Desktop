using System.IO;
using ScreenRecorderLib;
using ClueTape.Core;
using ClueTape.Desktop;
using System.Windows.Media.Imaging;

internal static partial class Program
{
    private static async Task CheckReplay(string root,string probe)
    {
        using var buffer=new ReplayBuffer(4,4*1024*1024);
        var movie=File.ReadAllBytes(probe);
        for(int p=0;p<movie.Length;p+=71)buffer.Write(movie,p,Math.Min(71,movie.Length-p));
        foreach (var time in new[] {5500,5900})
        {
            string path=Path.Combine(root,$"replay-{time}.mp4");
            var (from,until)=buffer.Snapshot(path,time);
            Console.WriteLine($"Replay {from}…{until} ms");
            var info=new Session();
            await MediaWriter.Inspect(path,info);
            await MediaWriter.ReadBack(path,info);
            Check(from>=time-4000 && until<=time && until>from && Math.Abs(info.DurationMs-(until-from))<=150,
                $"Overlapping saved range at {time} ms decodes after eviction · {info.DurationMs} ms");
        }
    }
    // One small generated still. Never instantiate a window, display, input listener or audio endpoint here.
    private static async Task CaseSource(string root)
    {
        var file=Path.Combine(root,"source.png");
        var pattern=new byte[320*192*3];
        for(int p=0;p<pattern.Length;p+=3)pattern[p+(p%960<480?2:0)]=240;
        var source=BitmapSource.Create(320,192,96,96,System.Windows.Media.PixelFormats.Bgr24,null,pattern,960);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using(var target=File.Create(file))encoder.Save(target);
        var shot=Path.Combine(root,"still.partial.png");
        foreach(bool still in new[] {true,false})
        {
            var options=RecorderOptions.Default;
            options.SourceOptions.RecordingSources=[new ImageRecordingSource(file){SourceRect=new ScreenRect(40,20,180,120)}];
            options.OutputOptions.RecorderMode=still ? RecorderMode.Screenshot:RecorderMode.Video;
            options.SnapshotOptions.SnapshotFormat=ImageFormat.PNG;
            options.VideoEncoderOptions=CaptureJob.VideoSettings(new Session{TargetFps=15,VideoMbps=2,HardwareRequested=false},true);
            options.AudioOptions=new(){IsAudioEnabled=false,IsInputDeviceEnabled=false,IsOutputDeviceEnabled=false};
            options.LogOptions.IsLogEnabled=false;
            options.MouseOptions.IsMousePointerEnabled=false;
            options.VideoEncoderOptions.IsLowLatencyEnabled=true;
            var done=new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
            string movie=Path.Combine(root,"probe.mp4");
            using var stream=new HistoryStream(6,4*1024*1024,still ? null : File.OpenWrite(movie));
            using(var recorder=Recorder.CreateRecorder(options))
            {
                recorder.OnRecordingComplete+=(_,_)=>done.TrySetResult(null);
                recorder.OnRecordingFailed+=(_,args)=>done.TrySetResult(CaptureJob.NativeError(args.Error));
                if(still)recorder.Record(shot);
                else
                {
                    recorder.Record(stream);
                    for(int i=1;i<=8 && !done.Task.IsCompleted;i++)
                    {
                        await Task.Delay(750);
                        Console.WriteLine($"Encoded stream at {i*750} ms · {stream.Length} B");
                        if(i>=7)
                        {
                            if(stream.Failed)throw new IOException("Stream failed during recording.");
                            string partial=Path.Combine(root,$"live-{i}.mp4");
                            var (from,until)=stream.Buffer.Snapshot(partial,i*750);
                            var clip=new Session();
                            await MediaWriter.Inspect(partial,clip);
                            await MediaWriter.ReadBack(partial,clip);
                            Check(until>from && until<=i*750 && Math.Abs(clip.DurationMs-until+from)<=150,
                                $"Live Replay {from}…{until} ms decodes while recording");
                        }
                    }
                    if(!done.Task.IsCompleted)recorder.Stop();
                }
                if(await done.Task.WaitAsync(TimeSpan.FromSeconds(10)) is string error)throw new IOException(error);
            }
            if(still)
            {
                var png=CasePhoto.Load(shot);
                Check(png.PixelWidth==180 && png.PixelHeight==120,$"Synthetic cropped source {png.PixelWidth}×{png.PixelHeight}");
            }
            else
            {
                stream.Dispose();
                Check(!stream.Failed,"Streaming muxer finalized without unsupported operations");
                FragmentRecovery.FinishNewCapture(movie);
                var info=new Session();
                await MediaWriter.Inspect(movie,info);
                await MediaWriter.ReadBack(movie,info);
                Check(info.VideoWidth==180 && info.VideoHeight==120,"Post-encode dimensions match the region");
                await CheckReplay(root,movie);
                var asset=new CaseAsset{Kind=EvidenceKind.Video,Duration=info.DurationMs,Imported=true};
                await MediaWriter.CleanImport(asset,movie,Path.Combine(root,"clean.mp4"),default);
                Check(new FileInfo(Path.Combine(root,"clean.mp4")).Length>0,"Clean video import preserves a decodable interval");
                var raw=Path.Combine(root,"synthetic.wav");
                using(var writer=new BinaryWriter(File.Create(raw)))
                {
                    writer.Write("RIFF"u8);writer.Write(32036);writer.Write("WAVEfmt "u8);
                    writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(16000);
                    writer.Write(32000);writer.Write((short)2);writer.Write((short)16);
                    writer.Write("data"u8);writer.Write(32000);writer.Write(new byte[32000]);
                }
                var silent=new CaseAsset{Kind=EvidenceKind.Voice,Duration=1000,Imported=true};
                await MediaWriter.CleanImport(silent,raw,Path.Combine(root,"clean.wav"),default);
                Check(new FileInfo(raw).Length==32044,"Synthetic silent WAV decodes into a separate file");
            }
        }
    }
}
