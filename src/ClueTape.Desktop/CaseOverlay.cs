using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace ClueTape.Desktop;

internal sealed class CaseOverlay : IDisposable
{
    private readonly Target target;
    private readonly CaseAsset item;
    private readonly Func<long> elapsedMs;
    private readonly Bounds original;
    private readonly Bounds region;
    private readonly DispatcherTimer timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(50) };
    private OverlayWindow? overlay;
    private Bounds placement;
    private Drawing? latest;
    private UV? pointer;
    private UV? click;
    private long clickUntil;
    private bool highlight, clickFeedback, spotlight, laser, leftWasDown, disposed;

    internal CaseOverlay(Target target, CaseAsset item, Bounds? sourceCrop, Func<long> elapsedMs)
    {
        this.target = target;
        this.item = item;
        this.elapsedMs = elapsedMs;
        original = CaseCapture.RequireVisible(target);
        var source = sourceCrop ?? new Bounds(0, 0, original.Width, original.Height);
        region = source with { Width = source.Width & ~1, Height = source.Height & ~1 };
        if (!region.Valid || region.Left < 0 || region.Top < 0 || region.Left > original.Width - region.Width ||
            region.Top > original.Height - region.Height)
            throw new InvalidOperationException("The drawing area no longer matches the recording.");
        timer.Tick += Monitor;
    }

    internal void Configure(bool cursorHighlight, bool clickFeedback, bool spotlight, bool laser)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        (highlight, this.clickFeedback, this.spotlight, this.laser) = (cursorHighlight, clickFeedback, spotlight, laser);
        if (!clickFeedback) click = null;
        leftWasDown = IsLeftButtonDown();
        if (overlay?.Tool == null) Refresh();
    }

    internal void Draw(DrawTool tool)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (tool is not (DrawTool.Arrow or DrawTool.Box or DrawTool.Pen)) throw new ArgumentOutOfRangeException(nameof(tool));
        if (overlay?.Tool != null) return;
        if (Area() is not { } area) throw new InvalidOperationException("The drawing area no longer matches the recording.");
        CloseOverlay();
        if (!target.IsDisplay)
        {
            Native.ReturnFocus(target);
            if (GetForegroundWindow() != target.Hwnd)
                throw new InvalidOperationException("Bring the selected window to the foreground to draw on it.");
        }
        Open(tool, Place(area));
        timer.Start();
    }

    internal void CancelDrawing()
    {
        if (overlay?.Tool != null) CloseOverlay();
    }

    private Bounds? Area()
    {
        if (!target.Alive) return null;
        var area = target.Area;
        return area.Width == original.Width && area.Height == original.Height ? area : null;
    }

    private Bounds Place(Bounds area) => new(area.Left + region.Left, area.Top + region.Top, region.Width, region.Height);

    private void Open(DrawTool? tool, Bounds area)
    {
        var window = new OverlayWindow(this, tool);
        var handle = new WindowInteropHelper(window).EnsureHandle();
        try
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041) || !Native.Exclude(window))
                throw new InvalidOperationException("Windows could not exclude the drawing layer from capture.");
            const int extendedStyle = -20;
            const int clickThrough = 0x08000020; // WS_EX_NOACTIVATE | WS_EX_TRANSPARENT
            if (tool == null)
            {
                _ = SetWindowLong(handle, extendedStyle, GetWindowLong(handle, extendedStyle) | clickThrough);
                if ((GetWindowLong(handle, extendedStyle) & clickThrough) != clickThrough)
                    throw new InvalidOperationException("Windows could not make the presentation layer click-through.");
            }
            overlay = window;
            window.Closed += OverlayClosed;
            window.Show();
            if (tool == null && (GetWindowLong(handle, extendedStyle) & clickThrough) != clickThrough)
                throw new InvalidOperationException("Windows could not keep the presentation layer click-through.");
            Fit(window, area);
            window.Opacity = 1;
            if (tool.HasValue && !window.Activate())
                throw new InvalidOperationException("Windows could not activate the drawing layer.");
        }
        catch
        {
            window.Closed -= OverlayClosed;
            overlay = null;
            window.Close();
            if (tool.HasValue) Native.ReturnFocus(target);
            throw;
        }
    }

    private void Fit(OverlayWindow window, Bounds area)
    {
        Native.Fit(window, area);
        var handle = new WindowInteropHelper(window).Handle;
        if (!GetWindowRect(handle, out var actual) || actual.Bounds != area)
            throw new InvalidOperationException("Windows could not align the drawing layer to the selected source.");
        placement = area;
    }

    private void CloseOverlay() => overlay?.Close();

    private void OverlayClosed(object? sender, EventArgs args)
    {
        overlay = null;
        if (sender is OverlayWindow { Tool: not null } window && !window.LostFocusToAnotherWindow)
            Native.ReturnFocus(target);
        if (!disposed && (latest != null || highlight || clickFeedback || spotlight || laser)) timer.Start();
        else timer.Stop();
    }

    private void Complete(OverlayWindow window, Drawing stroke)
    {
        if (overlay == window && Area() is { } area && Place(area) == placement)
        {
            latest = stroke;
            item.Ink = [.. item.Ink, stroke];
        }
        window.Close();
    }

    private void Monitor(object? sender, EventArgs args)
    {
        if (overlay?.Tool != null)
        {
            if (Area() is not { } area || Place(area) != placement) CancelDrawing();
            return;
        }
        try { Refresh(); }
        catch (InvalidOperationException)
        {
            (highlight, clickFeedback, spotlight, laser) = (false, false, false, false);
            latest = null;
            CloseOverlay();
            timer.Stop();
        }
    }

    private void Refresh()
    {
        long now = elapsedMs();
        if (latest?.End <= now) latest = null;
        if (clickUntil <= now) click = null;
        bool pointerEffects = highlight || clickFeedback || spotlight || laser;
        if ((!pointerEffects && latest == null) || Area() is not { } area)
        {
            CloseOverlay();
            timer.Stop();
            return;
        }

        pointer = null;
        if (pointerEffects && Native.Cursor(target, area) is { } p)
        {
            var relative = new UV((p.X * area.Width - region.Left) / region.Width,
                (p.Y * area.Height - region.Top) / region.Height);
            if (relative.Valid) pointer = relative;
        }
        if (clickFeedback)
        {
            bool down = IsLeftButtonDown();
            if (down && !leftWasDown && pointer is { } pressed)
            {
                click = pressed;
                clickUntil = now + 280;
            }
            leftWasDown = down;
        }

        if (latest == null && (pointer == null || !(highlight || spotlight || laser)) && click == null)
            CloseOverlay();
        else
        {
            var areaToFit = Place(area);
            if (overlay == null) Open(null, areaToFit);
            else if (placement != areaToFit) Fit(overlay, areaToFit);
            overlay?.Surface.InvalidateVisual();
        }
        timer.Start();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        timer.Stop();
        timer.Tick -= Monitor;
        CloseOverlay();
    }

    private static bool IsLeftButtonDown() => (GetAsyncKeyState(1) & 0x8000) != 0;
    [DllImport("user32")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] private static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern bool GetWindowRect(nint handle, out Native.Rect rect);
    [DllImport("user32", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint handle, int index);
    [DllImport("user32", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(nint handle, int index, int style);

    private sealed class OverlayWindow : Window
    {
        internal DrawTool? Tool { get; }
        internal OverlaySurface Surface { get; }
        internal bool LostFocusToAnotherWindow { get; private set; }
        private bool closing;

        internal OverlayWindow(CaseOverlay owner, DrawTool? tool)
        {
            Tool = tool;
            Title = "ClueTape · Live drawing";
            AllowsTransparency = true;
            WindowStyle = WindowStyle.None;
            ShowInTaskbar = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            ShowActivated = tool.HasValue;
            // A fully transparent layered pixel passes input to the window beneath it.
            Background = tool.HasValue ? new SolidColorBrush(Color.FromArgb(16, 3, 12, 20)) : Brushes.Transparent;
            Opacity = 0;
            Surface = new OverlaySurface(owner, this) { Cursor = tool.HasValue ? Cursors.Cross : null };
            AutomationProperties.SetName(Surface, "Live drawing area");
            var layer = new Grid { ClipToBounds = true };
            layer.Children.Add(Surface);
            if (tool.HasValue)
            {
                layer.Children.Add(new Border
                {
                    Style = (Style)FindResource("Card"),
                    IsHitTestVisible = false,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(8),
                    Padding = new Thickness(10, 5, 10, 5),
                    Child = new TextBlock { Foreground = (Brush)FindResource("Lime"), Text = $"{tool} · Drag to draw · Esc to cancel" }
                });
                PreviewKeyDown += (_, e) =>
                {
                    if (e.Key != Key.Escape) return;
                    e.Handled = true;
                    Close();
                };
                Deactivated += (_, _) =>
                {
                    if (closing) return;
                    LostFocusToAnotherWindow = true;
                    Close();
                };
            }
            Closing += (_, _) => closing = true;
            Content = layer;
        }
    }

    private sealed class OverlaySurface(CaseOverlay owner, OverlayWindow window) : FrameworkElement
    {
        private static readonly SolidColorBrush Dim = Frozen(new SolidColorBrush(Color.FromArgb(110, 0, 0, 0)));
        private static readonly Pen Highlight = Frozen(new Pen(Brushes.MediumAquamarine, 2));
        private static readonly Pen Click = Frozen(new Pen(Brushes.Orange, 3));
        private readonly List<UV> gesture = [];
        private UV tip;
        private long start;

        private static T Frozen<T>(T value) where T : Freezable { value.Freeze(); return value; }
        private UV Read(MouseEventArgs e)
        {
            var p = e.GetPosition(this);
            return UV.Clamped(p.X / Math.Max(1, ActualWidth), p.Y / Math.Max(1, ActualHeight));
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (!window.Tool.HasValue || !CaptureMouse()) return;
            start = Math.Max(0, owner.elapsedMs());
            tip = Read(e);
            gesture.Add(tip);
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (gesture.Count == 0) return;
            tip = Read(e);
            if (window.Tool == DrawTool.Pen && gesture.Count < 1024 && (Pixel(tip) - Pixel(gesture[^1])).LengthSquared >= 9)
                gesture.Add(tip);
            InvalidateVisual();
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            if (gesture.Count == 0) return;
            gesture.Clear();
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (gesture.Count == 0 || window.Tool is not { } tool) return;
            tip = Read(e);
            bool drawn = gesture.Count > 1 || (Pixel(tip) - Pixel(gesture[0])).LengthSquared >= 4;
            UV[] points = [.. gesture, tip];
            gesture.Clear();
            ReleaseMouseCapture();
            e.Handled = true;
            if (drawn) owner.Complete(window, new(tool, points, start, Math.Max(start, owner.elapsedMs()) + 3000));
            else window.Close();
        }

        protected override void OnRender(DrawingContext dc)
        {
            var frame = new Rect(RenderSize);
            if (window.Tool is { } tool)
            {
                dc.DrawRectangle(Brushes.Transparent, null, frame);
                if (gesture.Count > 0) Paint(dc, tool, gesture, tip);
                return;
            }
            if (owner.pointer is { } p)
            {
                var at = Pixel(p);
                if (owner.spotlight)
                    dc.DrawGeometry(Dim, null, new CombinedGeometry(GeometryCombineMode.Exclude,
                        new RectangleGeometry(frame), new EllipseGeometry(at, 95, 95)));
                if (owner.highlight) dc.DrawEllipse(null, Highlight, at, 16, 16);
                if (owner.laser) dc.DrawEllipse(Brushes.OrangeRed, null, at, 5, 5);
            }
            if (owner.click is { } clicked) dc.DrawEllipse(null, Click, Pixel(clicked), 23, 23);
            if (owner.latest is { } mark) Paint(dc, mark.Tool, mark.Points, mark.Points[^1]);
        }

        private Point Pixel(UV p) => new(p.X * ActualWidth, p.Y * ActualHeight);

        private void Paint(DrawingContext dc, DrawTool tool, IReadOnlyList<UV> points, UV end)
        {
            if (tool != DrawTool.Pen)
            {
                StrokeView.Paint(dc, new(tool == DrawTool.Arrow ? Ink.Arrow : Ink.Box, points[0], end), ActualWidth, ActualHeight);
                return;
            }
            var path = new StreamGeometry();
            using (var draw = path.Open())
            {
                draw.BeginFigure(Pixel(points[0]), false, false);
                for (int i = 1; i < points.Count; i++) draw.LineTo(Pixel(points[i]), true, true);
                if (points[^1] != end) draw.LineTo(Pixel(end), true, true);
            }
            double width = Math.Clamp(Math.Min(ActualWidth, ActualHeight) / 165, 2.7, 18);
            dc.DrawGeometry(null, new Pen(Brushes.Black, width * 1.65) { LineJoin = PenLineJoin.Round }, path);
            dc.DrawGeometry(null, new Pen(Brushes.OrangeRed, width) { LineJoin = PenLineJoin.Round }, path);
        }
    }
}
