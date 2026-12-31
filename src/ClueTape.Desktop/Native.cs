using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Text;


namespace ClueTape.Desktop;

internal sealed record Target(string Label, nint Hwnd, string? Device, Bounds Display, uint Pid)
{
    public string Symbol => IsDisplay ? "\uE7F4" : "\uE737";
    public string Dimensions => Area is { Valid: true } b ? $"{b.Width} × {b.Height}" : "";
    internal bool IsDisplay => Hwnd == 0;
    internal Bounds Area => IsDisplay ? Display : Native.WindowBounds(Hwnd);
    internal bool Alive => IsDisplay ? Native.Displays().Any(t => t.Device == Device && t.Display == Display) : Native.SameWindow(Hwnd, Pid);
    public override string ToString() => Label;
}
internal static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        public int Left, Top, Right, Bottom; public readonly Bounds Bounds => new(Left, Top, Right - Left, Bottom - Top);
    }
    [StructLayout(LayoutKind.Sequential)]
    internal struct P
    {
        public int X, Y;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Full, Work;
        public int Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
    }
    private delegate bool EnumProc(nint hwnd, nint arg);
    private delegate bool MonitorProc(nint monitor, nint dc, nint rc, nint arg);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetDiskFreeSpaceEx(string folder, out long available, nint total, nint free);

    internal static long? AvailableSpace(string path)
    {
        try
        {
            var dir = new DirectoryInfo(path);
            while (dir != null && !dir.Exists) dir = dir.Parent;
            if (dir != null && GetDiskFreeSpaceEx(Path.EndsInDirectorySeparator(dir.FullName) ? dir.FullName : dir.FullName + Path.DirectorySeparatorChar,
                out var bytes, 0, 0)) return bytes;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
        return null;
    }
    [DllImport("user32")] private static extern bool EnumWindows(EnumProc callback, nint arg);
    [DllImport("user32")] private static extern bool EnumDisplayMonitors(nint hdc, nint clip, MonitorProc callback, nint data);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint hwnd, StringBuilder text, int max);
    [DllImport("user32")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32")] internal static extern bool IsIconic(nint hwnd);
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32")] private static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern nint GetAncestor(nint hwnd, uint flags);
    [DllImport("user32")] private static extern nint WindowFromPoint(P position);
    [DllImport("user32")] private static extern bool SetForegroundWindow(nint hwnd);
    internal static void ReturnFocus(Target? target)
    {
        if (target is { IsDisplay: false, Alive: true })
            SetForegroundWindow(target.Hwnd);
    }
    [DllImport("user32")] private static extern bool GetWindowRect(nint hwnd, out Rect r);
    [DllImport("dwmapi")] private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);

    // Keep Windows snap layouts, system commands and standard resize handles.
    internal static void StyleCaption(Window window)
    {
        if (window.WindowStyle == WindowStyle.None || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) ||
            SystemParameters.HighContrast) return;
        var handle = new WindowInteropHelper(window).Handle;
        int dark = 1, caption = 0x1B1211; // COLORREF for the shell background.
        _ = DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
        _ = DwmSetWindowAttribute(handle, 35, ref caption, sizeof(int));
    }

    [DllImport("dwmapi")] private static extern int DwmGetWindowAttribute(nint hwnd, int attribute, out Rect rect, int size);
    [DllImport("dwmapi", EntryPoint = "DwmGetWindowAttribute")] private static extern int DwmGetCloaked(nint hwnd, int attribute, out int result, int size);
    [DllImport("user32")] private static extern bool GetCursorPos(out P p);
    [DllImport("user32")] private static extern bool SetWindowDisplayAffinity(nint hwnd, uint mode);
    [DllImport("user32")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);
    internal static bool Exclude(Window w) => SetWindowDisplayAffinity(new WindowInteropHelper(w).Handle, 0x11);
    internal static void Fit(Window w, Bounds b) => SetWindowPos(new WindowInteropHelper(w).Handle, -1, b.Left, b.Top, b.Width, b.Height, 0x40);
    internal static bool SameWindow(nint hwnd, uint id) => GetWindowThreadProcessId(hwnd, out uint current) != 0 && current == id;
    internal static Bounds WindowBounds(nint hwnd)
    {
        if (IsIconic(hwnd))
            return default;
        if (DwmGetWindowAttribute(hwnd, 9, out var r, 16) == 0)
            return r.Bounds;
        return GetWindowRect(hwnd, out r) ? r.Bounds : default;
    }
    internal static UV? Cursor(Target target, Bounds frame)
    {
        if (!GetCursorPos(out var p)) return null;
        var hit = WindowFromPoint(p);
        if (hit == 0) return null;
        if (target.IsDisplay)
        {
            GetWindowThreadProcessId(hit, out uint pid);
            if (pid == Environment.ProcessId) return null;
        }
        else if (!OwnsPoint(target, GetForegroundWindow(), hit)) return null;
        var area = target.Area;
        return area.Point(p.X, p.Y) is { } point ? area.InFrame(point, frame) : null;
    }
    internal static bool OwnsPoint(Target target, nint foreground, nint hit) =>
        foreground == target.Hwnd && GetAncestor(hit, 2) == target.Hwnd && target.Alive;
    internal static List<Target> Sources()
    {
        List<Target> items = [];
        EnumWindows((h, arg) =>
        {
            GetWindowThreadProcessId(h, out var pid);
            if (pid == Environment.ProcessId || !IsWindowVisible(h) || IsIconic(h) ||
               (DwmGetCloaked(h, 14, out var cloaked, 4) == 0 && cloaked != 0))
                return true;
            StringBuilder title = new(256);
            if (GetWindowText(h, title, title.Capacity) > 0 && WindowBounds(h).Valid)
                items.Add(new(title.ToString(), h, null, default, pid));
            return true;
        }, 0);
        items.AddRange(Displays());
        return items;
    }
    internal static List<Target> Displays()
    {
        List<Target> items = [];
        int n = 0;
        EnumDisplayMonitors(0, 0, (h, dc, rc, arg) =>
        {
            MonitorInfo info = new()
            {
                Size = Marshal.SizeOf<MonitorInfo>(),
                Name = ""
            };
            if (GetMonitorInfo(h, ref info))
            {
                var b = info.Full.Bounds;
                items.Add(new($"Screen {++n}" + ((info.Flags & 1) != 0 ? "  ·  Primary" : ""), 0, info.Name, b, 0));
            }
            return true;
        }, 0);
        return items;
    }
}

internal enum Command
{
    Bug = 1, Ui, Perf, Memo, Arrow, Box, Text, Stop
}
internal sealed class InputSession : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct RawDevice
    {
        public ushort Page, Usage; public uint Flags; public nint Target;
    }
    // Win64 RAWINPUTHEADER = 24 bytes. RAWMOUSE.ulButtons begins at offset 4.
    [StructLayout(LayoutKind.Explicit, Size = 48)]
    internal struct Packet
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(28)] public ushort Buttons;
        [FieldOffset(30)] public short Wheel;
        [FieldOffset(36)] public int Dx;
        [FieldOffset(40)] public int Dy;
    }
    [DllImport("user32", SetLastError = true)] private static extern bool RegisterRawInputDevices(RawDevice[] devices, uint count, uint size);
    [DllImport("user32")] private static extern uint GetRawInputData(nint raw, uint command, out Packet result, ref uint size, uint header);
    [DllImport("user32")] internal static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32")] internal static extern bool UnregisterHotKey(nint hwnd, int id);
    private readonly HwndSource source;
    private readonly Action<Command> action;
    private readonly CaptureJob job;
    private readonly List<int> keys = [];
    private readonly bool registered;
    public List<string> Missing { get; } = [];
    private static bool Raw(nint hwnd, uint flags) => RegisterRawInputDevices(
        [new RawDevice { Page = 1, Usage = 2, Flags = flags, Target = hwnd }], 1, (uint)Marshal.SizeOf<RawDevice>());
    private const string Names = "1234ARNS";
    internal string? RegisteredKey(Command command) =>
        keys.Contains((int)command) ? Names[(int)command - 1].ToString() : null;

    public InputSession(Window host, CaptureJob job, Action<Command> action, bool shortcuts)
    {
        this.job = job;
        this.action = action;
        source = HwndSource.FromHwnd(new WindowInteropHelper(host).Handle)!;
        source.AddHook(Receive);
        if (shortcuts)
        {
            foreach (var cmd in Enum.GetValues<Command>())
            {
                char key = Names[(int)cmd - 1];
                if (RegisterHotKey(source.Handle, (int)cmd, 0x4003, key))
                    keys.Add((int)cmd);
                else
                    Missing.Add("Ctrl+Alt+" + key);
            }
        }
        if (job.Info.Pointer)
        {
            registered = Raw(source.Handle, 0x100);
            if (!registered)
            {
                job.Info.MouseUnavailable = true;
                Missing.Add("mouse events");
            }
        }
    }
    private static readonly string[] buttons = ["leftDown", "leftUp", "rightDown", "rightUp", "middleDown", "middleUp", "x1Down", "x1Up", "x2Down", "x2Up"];
    private nint Receive(nint hwnd, int msg, nint wp, nint lp, ref bool handled)
    {
        if (msg == 0x312 && keys.Contains((int)wp))
        {
            handled = true;
            source.Dispatcher.InvokeAsync(() => action((Command)(int)wp));
        }
        if (msg != 0xff || !registered || !job.Running)
            return 0;
        uint size = 48;
        if (GetRawInputData(lp, 0x10000003, out var m, ref size, 24) != 48 || m.Type != 0)
            return 0;
        LogMouse(job, m, null, job.Now);
        return 0; // let DefWindowProc clean up WM_INPUT
    }
    private static bool WantsMouse(CaptureJob job, ref Packet m, long ms)
    {
        if (!job.Info.Pointer || job.Info.MouseUnavailable) return false;
        if ((m.Dx != 0 || m.Dy != 0) && job.AcceptMove(ms)) return true;
        m.Dx = m.Dy = 0;
        return m.Buttons != 0;
    }
    internal static void LogMouse(CaptureJob job, Packet m, UV? position, long ms)
    {
        if (!WantsMouse(job, ref m, ms) || (position ?? Native.Cursor(job.Target, job.OutputArea)) is not { } p)
            return;
        if (m.Dx != 0 || m.Dy != 0)
            job.Log(new(ms, "move", p));
        for (int i = 0; i < buttons.Length; i++)
            if ((m.Buttons & (1 << i)) != 0)
                job.Log(new(ms, buttons[i], p));
        if ((m.Buttons & 1024) != 0)
            job.Log(new(ms, "wheel", p, Delta: m.Wheel));
        if ((m.Buttons & 2048) != 0)
            job.Log(new(ms, "hWheel", p, Delta: m.Wheel));
    }
    public void Dispose()
    {
        if (registered)
            Raw(0, 1);
        foreach (var k in keys)
            UnregisterHotKey(source.Handle, k);
        source.RemoveHook(Receive);
    }
}
