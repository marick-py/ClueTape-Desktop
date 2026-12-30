using System.Windows.Input;

namespace ClueTape.Desktop;

public sealed class StrokeView : FrameworkElement
{
    public Ink Tool { get; set; } = Ink.Arrow;
    public List<Annotation> Shapes { get; set; } = [];
    public event Action<Annotation>? Drawn;
    private UV? start;
    private UV current;

    private UV Get(MouseEventArgs e)
    {
        var p = e.GetPosition(this);
        return UV.Clamped(p.X / Math.Max(1, ActualWidth), p.Y / Math.Max(1, ActualHeight));
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (!IsEnabled)
            return;
        current = Get(e);
        start = current;
        CaptureMouse();
        e.Handled = true;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (start.HasValue)
        {
            current = Get(e);
            InvalidateVisual();
        }
    }
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        start = null;
        InvalidateVisual();
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        var from = start;
        current = Get(e);
        start = null;
        ReleaseMouseCapture();
        InvalidateVisual();
        if (from is { } p) CompleteStroke(p, current);
        e.Handled = true;
    }
    internal void CompleteStroke(UV from, UV to)
    {
        if (from.Valid && to.Valid && Math.Abs(from.X - to.X) + Math.Abs(from.Y - to.Y) > .005)
            Drawn?.Invoke(new(Tool, from, to));
    }
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        foreach (var a in Shapes)
            Paint(dc, a, ActualWidth, ActualHeight);
        if (start is { } p)
            Paint(dc, new(Tool, p, current), ActualWidth, ActualHeight);
    }
    internal static void Paint(DrawingContext dc, Annotation a, double w, double h)
    {
        var p = new Point(a.From.X * w, a.From.Y * h);
        var q = new Point(a.To.X * w, a.To.Y * h);
        var size = Math.Clamp(Math.Min(w, h) / 165, 2.7, 18);
        var diff = p - q;
        var r = Math.Min(diff.Length * .55, size * 4.8);
        var theta = Math.Atan2(diff.Y, diff.X);
        Point Tip(double delta) => new(q.X + r * Math.Cos(theta + delta), q.Y + r * Math.Sin(theta + delta));
        foreach (bool edge in new[] { true, false })
        {
            var pen = new Pen(edge ? Brushes.Black : Brushes.OrangeRed, size * (edge ? 1.65 : 1))
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            if (a.Tool == Ink.Box)
                dc.DrawRectangle(null, pen, new Rect(p, q));
            else
            {
                dc.DrawLine(pen, p, q);
                dc.DrawLine(pen, q, Tip(.57));
                dc.DrawLine(pen, q, Tip(-.57));
            }
        }
    }
}

internal sealed class DrawWindow : Window
{
    public Annotation? Result
    {
        get; private set;
    }
    public DrawWindow(Bounds b, Ink tool, Action stop)
    {
        AllowsTransparency = true;
        WindowStyle = WindowStyle.None;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromArgb(21, 3, 12, 20));
        var canvas = new StrokeView { Tool = tool, Cursor = Cursors.Cross };
        var layer = new Grid();
        layer.Children.Add(canvas);
        layer.Children.Add(new Border
        {
            Background = (Brush)FindResource("Panel"),
            BorderBrush = (Brush)FindResource("Rule"), BorderThickness = new Thickness(1),
            Opacity = .97,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(10, 10, 84, 10),
            IsHitTestVisible = false,
            Child = new TextBlock
            {
                Foreground = (Brush)FindResource("Lime"), FontWeight = FontWeights.SemiBold, FontSize = 13,
                Margin = new Thickness(14, 8, 14, 8),
                Text = "● REC   ·   " + (tool == Ink.Arrow ? "Arrow" : "Box") + "   ·   Drag to draw   ·   Esc to cancel",
                TextWrapping = TextWrapping.Wrap
            }
        });
        var end = new Button
        {
            Content = "Stop", Background = new SolidColorBrush(Color.FromRgb(142,54,63)),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(10)
        };
        end.Click += (_, _) => stop();
        layer.Children.Add(end);
        Content = layer;
        SourceInitialized += (_, _) => Native.Exclude(this);
        Loaded += (_, _) => { Native.Fit(this, b); Activate(); };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        canvas.Drawn += a => { Result = a; Close(); };
    }
}
