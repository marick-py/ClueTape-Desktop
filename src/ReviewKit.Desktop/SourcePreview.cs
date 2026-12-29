using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace ReviewKit.Desktop;

// Windows renders the selected window directly. No frame buffer or recording session.
internal sealed class SourcePreview : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Properties
    {
        public int Flags;
        public Native.Rect Destination, Source;
        public byte Opacity;
        public int Visible, ClientOnly;
    }
    [DllImport("dwmapi")] private static extern int DwmRegisterThumbnail(nint host, nint source, out nint thumbnail);
    [DllImport("dwmapi")] private static extern int DwmUpdateThumbnailProperties(nint thumbnail, ref Properties properties);
    [DllImport("dwmapi")] private static extern int DwmUnregisterThumbnail(nint thumbnail);
    private nint thumbnail;
    internal bool Active => thumbnail != 0;
    internal Target? Connected { get; private set; }

    public bool Connect(Window host, Target source)
    {
        Dispose();
        if (source.IsDisplay || !source.Alive ||
            DwmRegisterThumbnail(new WindowInteropHelper(host).Handle, source.Hwnd, out thumbnail) != 0) return false;
        Connected = source;
        return true;
    }

    public bool Fit(Window host, FrameworkElement box, ScrollViewer viewport, Bounds area)
    {
        if (!Active || !area.Valid || PresentationSource.FromVisual(host) is not HwndSource window) return false;
        var pos = box.TranslatePoint(default, viewport);
        var visible = pos.Y >= 0 && pos.Y + box.ActualHeight <= viewport.ActualHeight && box.ActualWidth > 1;
        var scale = Math.Min(box.ActualWidth / area.Width, box.ActualHeight / area.Height);
        var w = scale * area.Width;
        var h = scale * area.Height;
        var origin = box.TranslatePoint(new((box.ActualWidth - w) / 2, (box.ActualHeight - h) / 2), host);
        var matrix = window.CompositionTarget.TransformToDevice;
        var a = matrix.Transform(origin);
        var b = matrix.Transform(new Point(origin.X + w, origin.Y + h));
        var props = new Properties
        {
            Flags = visible ? 9 : 8, Visible = visible ? 1 : 0,
            Destination = new() { Left = (int)a.X, Top = (int)a.Y, Right = (int)b.X, Bottom = (int)b.Y }
        };
        return DwmUpdateThumbnailProperties(thumbnail, ref props) == 0;
    }
    public void Dispose()
    {
        if (thumbnail != 0) DwmUnregisterThumbnail(thumbnail);
        thumbnail = 0;
        Connected = null;
    }

    [DllImport("user32")] private static extern nint GetDC(nint handle);
    [DllImport("user32")] private static extern int ReleaseDC(nint handle, nint dc);
    [DllImport("gdi32")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32")] private static extern nint CreateCompatibleBitmap(nint dc, int width, int height);
    [DllImport("gdi32")] private static extern nint SelectObject(nint dc, nint bitmap);
    [DllImport("gdi32")] private static extern bool DeleteObject(nint obj);
    [DllImport("gdi32")] private static extern bool DeleteDC(nint dc);
    [DllImport("gdi32")] private static extern int SetStretchBltMode(nint dc, int mode);
    [DllImport("gdi32")] private static extern bool StretchBlt(nint dc, int x, int y, int w, int h,
        nint source, int left, int top, int width, int height, uint operation);

    // Never substitute the desktop for a window. Only sample a visible monitor tile or the selected monitor.
    public static BitmapSource? Snapshot(Target target, int width = 800)
    {
        if (!target.IsDisplay || !target.Alive || !target.Display.Valid) return null;
        var area = target.Display;
        var ratio = Math.Min((double)width / area.Width, width * .5625 / area.Height);
        var w = Math.Max(1, (int)(ratio * area.Width));
        var h = Math.Max(1, (int)(ratio * area.Height));
        var screen = GetDC(0);
        if (screen == 0) return null;
        nint dest = 0, bitmap = 0, old = 0;
        try
        {
            dest = CreateCompatibleDC(screen);
            bitmap = CreateCompatibleBitmap(screen, w, h);
            if (dest == 0 || bitmap == 0 || (old = SelectObject(dest, bitmap)) == 0) return null;
            SetStretchBltMode(dest, 4);
            if (!StretchBlt(dest, 0, 0, w, h, screen, area.Left, area.Top, area.Width, area.Height, 0x00CC0020)) return null;
            SelectObject(dest, old);
            old = 0;
            return Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        }
        finally
        {
            if (old != 0) SelectObject(dest, old);
            if (bitmap != 0) DeleteObject(bitmap);
            if (dest != 0) DeleteDC(dest);
            ReleaseDC(0, screen);
        }
    }
}
