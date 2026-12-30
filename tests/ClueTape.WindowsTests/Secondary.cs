using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using ClueTape.Desktop;

internal static partial class Program
{
    [DllImport("user32", EntryPoint="GetWindowLongW")] private static extern int GetWindowLong(nint handle, int index);
    [DllImport("user32", EntryPoint="SetWindowLongW")] private static extern int SetWindowLong(nint handle, int index, int style);
    [DllImport("user32")] private static extern bool SetWindowPos(nint handle, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32")] private static extern nint GetForegroundWindow();

    // Test window only. No raw input, global shortcuts, focus requests or primary-display fallback.
    private static void ShowOnSecondary(Window window, int width = 640, int height = 360)
    {
        var monitor = Native.Displays().Select(t => t.Display).FirstOrDefault(b =>
            (b.Left != 0 || b.Top != 0) && b.Width >= width + 60 && b.Height >= height + 60);
        if (!monitor.Valid) throw new InvalidOperationException("Secondary display unavailable.");
        int left = monitor.Left + (monitor.Width - width) / 2;
        int top = monitor.Top + (monitor.Height - height) / 2;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.WindowStyle = WindowStyle.None;
        window.ResizeMode = ResizeMode.NoResize;
        window.Width = width;
        window.Height = height;
        window.Left = left;
        window.Top = top;
        window.ShowInTaskbar = window.ShowActivated = window.Focusable = window.IsHitTestVisible = false;
        window.AllowsTransparency = true;
        var handle = new WindowInteropHelper(window).EnsureHandle();
        const int extended = -20, styles = 0x08000000 | 0x00080000 | 0x00000080 | 0x00000020;
        SetWindowLong(handle, extended, GetWindowLong(handle,extended) | styles);
        void Place()
        {
            if ((GetWindowLong(handle,extended) & styles) != styles ||
                !SetWindowPos(handle, 1, left, top, width, height, 0x10 | 0x200) || GetForegroundWindow() == handle)
                throw new InvalidOperationException("Could not isolate the synthetic window.");
            var area = Native.WindowBounds(handle);
            if (area.Left < monitor.Left || area.Top < monitor.Top || area.Left + area.Width > monitor.Left + monitor.Width ||
                area.Top + area.Height > monitor.Top + monitor.Height || area.Width != width || area.Height != height)
                throw new InvalidOperationException("Unexpected secondary window geometry.");
        }
        Place();
        window.Show();
        Place();
    }
}
