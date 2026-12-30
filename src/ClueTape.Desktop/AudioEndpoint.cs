using System.Runtime.InteropServices;

namespace ClueTape.Desktop;

// Read the selected Windows endpoint only while that source is enabled.
// Peak values are sampled by the HUD. They are never persisted or sent to the encoder.
internal sealed class AudioEndpoint : IDisposable
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class DeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevices
    {
        void EnumAudioEndpoints(int flow, uint mask, out nint collection);
        void GetDefaultAudioEndpoint(int flow, int role, out IDevice endpoint);
        void GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IDevice endpoint);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevice
    {
        void Activate(ref Guid id, uint context, nint parameters, out IMeter meter);
        void OpenPropertyStore(uint access, out nint store);
        void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        void GetState(out uint state);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMeter { void GetPeakValue(out float peak); }

    private IDevice? device;
    private IMeter? meter;
    internal string Id { get; }
    internal bool Lost { get; private set; }
    internal bool Available { get; private set; }
    internal bool Detected { get; private set; }
    internal float Peak { get; private set; }

    private static bool DeviceError(Exception ex) => ex is COMException or InvalidComObjectException or
        InvalidCastException or UnauthorizedAccessException or ArgumentException or FileNotFoundException or
        NotSupportedException;

    private AudioEndpoint(IDevice device, string id)
    {
        this.device = device;
        Id = id;
        var iid = typeof(IMeter).GUID;
        try
        {
            device.Activate(ref iid, 23 /* CLSCTX_ALL */, 0, out meter);
            Available = meter != null;
        }
        catch (Exception ex) when (DeviceError(ex))
        {
            // A missing meter is not a silent input. The recording can still work.
        }
    }

    internal static AudioEndpoint Open(bool microphone, string? selected = null)
    {
        string failure = microphone ? "Microphone unavailable. Refresh and choose a device." : "Audio output unavailable.";
        IDevices? devices = null;
        IDevice? endpoint = null;
        try
        {
            devices = (IDevices)new DeviceEnumerator();
            if (selected == null)
                devices.GetDefaultAudioEndpoint(microphone ? 1 : 0, microphone ? 2 : 0, out endpoint);
            else devices.GetDevice(selected, out endpoint);
            endpoint.GetState(out uint state);
            endpoint.GetId(out string id);
            if (state != 1 || string.IsNullOrWhiteSpace(id) || selected != null && id != selected)
                throw new InvalidOperationException(failure);
            var result = new AudioEndpoint(endpoint, id);
            endpoint = null;
            return result;
        }
        catch (Exception ex) when (DeviceError(ex))
        {
            throw new InvalidOperationException(failure);
        }
        finally
        {
            Release(endpoint);
            Release(devices);
        }
    }

    internal void Update()
    {
        if (device == null || Lost) return;
        Peak = 0;
        try
        {
            device.GetState(out uint state);
            Lost = state != 1;
        }
        catch (Exception ex) when (DeviceError(ex)) { Lost = true; }
        if (Lost || !Available || meter == null) return;
        try
        {
            meter.GetPeakValue(out float value);
            Peak = float.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0;
            Detected |= Peak > 0;
        }
        catch (Exception ex) when (DeviceError(ex)) { Available = false; }
    }

    private static void Release(object? instance)
    {
        if (instance == null) return;
        try { Marshal.ReleaseComObject(instance); }
        catch (Exception ex) when (DeviceError(ex)) { }
    }

    public void Dispose()
    {
        Release(Interlocked.Exchange(ref meter, null));
        Release(Interlocked.Exchange(ref device, null));
    }
}
