using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace ReviewKit.Core;

// Neither the capture callback nor the Windows message pump should wait for disk I/O.
public sealed class TraceWriter : IAsyncDisposable
{
    private readonly Channel<Trace> pipe;
    private readonly Task drain;
    private long lost;
    public long Lost => Interlocked.Read(ref lost);
    public TraceWriter(string path, int capacity = 16384)
    {
        pipe = Channel.CreateBounded<Trace>(new BoundedChannelOptions(capacity)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        });
        var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 65536, true);
        drain = Task.Run(async () =>
        {
            await using var text = new StreamWriter(stream, new UTF8Encoding(false), 65536);
            var last = Environment.TickCount64;
            await foreach (var item in pipe.Reader.ReadAllAsync())
            {
                await text.WriteLineAsync(JsonSerializer.Serialize(item, Disk.Compact));
                if (Environment.TickCount64 - last > 1000)
                {
                    await text.FlushAsync();
                    last = Environment.TickCount64;
                }
            }
        });
    }
    public void Push(Trace item)
    {
        if (!pipe.Writer.TryWrite(item))
            Interlocked.Increment(ref lost);
    }
    public async ValueTask DisposeAsync()
    {
        pipe.Writer.TryComplete();
        await drain.ConfigureAwait(false);
    }
}
