using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace ClueTape.Desktop;

internal partial class CasePhoto : Window
{
    private readonly CaseAsset item;
    private readonly BitmapSource image;
    private readonly bool videoRegion;
    private readonly PhotoSurface canvas;
    private readonly Stack<(Bounds? Crop, Drawing[] Ink, bool Zoom)> undo = new();
    private Bounds? crop;
    private Drawing[] ink;
    private bool zoom;
    private DrawTool? tool;

    internal CasePhoto(BitmapSource bitmap, CaseAsset item, bool videoRegion = false)
    {
        this.item = item;
        this.videoRegion = videoRegion;
        image = bitmap;
        crop = item.Crop;
        ink = videoRegion ? [] : item.Ink;
        zoom = crop.HasValue;
        InitializeComponent();
        canvas = new PhotoSurface(this) { Cursor = Cursors.Cross };
        AutomationProperties.SetName(canvas, videoRegion ? "Video source preview" : "Photo editing surface");
        Surface.Child = canvas;
        SelectCrop.IsChecked = true;
        if (videoRegion)
        {
            Title = "ClueTape · Select video area";
            Heading.Text = "Select video area";
            foreach (var button in new[] { Arrow, Box, PenTool, Mask })
                button.Visibility = Visibility.Collapsed;
            ResetButton.Content = "Clear crop";
        }
        SourceInitialized += (_, _) => Native.Exclude(this);
        UpdateView();
    }

    private void SelectTool(object sender, RoutedEventArgs e)
    {
        tool = sender == Arrow ? DrawTool.Arrow : sender == Box ? DrawTool.Box : sender == PenTool ? DrawTool.Pen :
            sender == Mask ? DrawTool.Mask : null;
        zoom = tool.HasValue && crop.HasValue;
        UpdateView();
    }

    private void ToggleContext(object sender, RoutedEventArgs e)
    {
        zoom = !zoom;
        UpdateView();
    }

    private void Remember() => undo.Push((crop, ink, zoom));

    private void UndoClick(object sender, RoutedEventArgs e) => UndoEdit();

    private void UndoEdit()
    {
        if (!undo.TryPop(out var previous)) return;
        (crop, ink, zoom) = previous;
        UpdateView();
    }

    private void ResetClick(object sender, RoutedEventArgs e)
    {
        Remember();
        crop = null;
        ink = [];
        zoom = false;
        UpdateView();
    }

    private void AcceptClick(object sender, RoutedEventArgs e)
    {
        if (canvas.IsMouseCaptured) return;
        item.Width = image.PixelWidth;
        item.Height = image.PixelHeight;
        item.Crop = crop;
        if (!videoRegion) item.Ink = ink;
        DialogResult = true;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && canvas.IsMouseCaptured)
        {
            canvas.ReleaseMouseCapture();
            e.Handled = true;
        }
        if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control)
        {
            UndoEdit();
            e.Handled = true;
        }
        base.OnPreviewKeyDown(e);
    }

    private void UpdateView()
    {
        if (canvas.IsMouseCaptured) canvas.ReleaseMouseCapture();
        canvas.SetRegion(zoom ? crop : null);
        Context.IsEnabled = crop.HasValue;
        Context.Content = zoom ? "Show full source" : "Zoom to crop";
        UndoButton.IsEnabled = undo.Count > 0;
        ResetButton.IsEnabled = crop.HasValue || ink.Length > 0;
        Accept.Content = crop.HasValue ? "Use crop" : "Use full source";
        var region = SourceRegion(image, crop);
        var hint = tool switch
        {
            DrawTool.Pen => "Drag to draw freehand.",
            DrawTool.Mask => "Drag over private details to redact them.",
            DrawTool.Arrow => "Drag from the base to the tip.",
            DrawTool.Box => "Drag to draw a box.",
            _ => "Drag to select a crop. Enter accepts the selection."
        };
        Details.Text = $"{region.Width} × {region.Height} px · {hint}";
    }

    private void Complete(UV[] points)
    {
        if (tool is { } selected)
        {
            Remember();
            ink = [.. ink, new(selected, points)];
        }
        else
        {
            var region = RegionBetween(image, points[0], points[^1]);
            if (!region.Valid) return;
            Bounds? next = region.Width == image.PixelWidth && region.Height == image.PixelHeight ? null : region;
            if (next != crop) Remember();
            crop = next;
            zoom = crop.HasValue;
        }
        UpdateView();
    }

    private static Bounds RegionBetween(BitmapSource image, UV from, UV to)
    {
        int left = (int)Math.Floor(Math.Min(from.X, to.X) * image.PixelWidth);
        int top = (int)Math.Floor(Math.Min(from.Y, to.Y) * image.PixelHeight);
        int right = (int)Math.Ceiling(Math.Max(from.X, to.X) * image.PixelWidth);
        int bottom = (int)Math.Ceiling(Math.Max(from.Y, to.Y) * image.PixelHeight);
        return new(left, top, right - left, bottom - top);
    }

    private sealed class PhotoSurface(CasePhoto editor) : FrameworkElement
    {
        private static readonly Pen CropOutline = FrozenPen(Brushes.MediumAquamarine, 2);
        private BitmapSource displayed = editor.image;
        private Bounds region;
        private readonly List<UV> gesture = [];
        private Point origin;
        private Point lastSample;
        private UV current;

        private Rect Frame
        {
            get
            {
                var scale = Math.Min(ActualWidth / region.Width, ActualHeight / region.Height);
                var w = region.Width * scale;
                var h = region.Height * scale;
                return new((ActualWidth - w) / 2, (ActualHeight - h) / 2, w, h);
            }
        }

        internal void SetRegion(Bounds? crop)
        {
            region = SourceRegion(editor.image, crop);
            displayed = Slice(editor.image, crop);
            InvalidateVisual();
        }

        private UV ToSource(Point p, Rect frame)
        {
            var relative = UV.Clamped((p.X - frame.X) / frame.Width, (p.Y - frame.Y) / frame.Height);
            return new((region.Left + relative.X * region.Width) / editor.image.PixelWidth,
                (region.Top + relative.Y * region.Height) / editor.image.PixelHeight);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            var frame = Frame;
            origin = e.GetPosition(this);
            if (frame.Width <= 0 || frame.Height <= 0 || !frame.Contains(origin) || !CaptureMouse()) return;
            lastSample = origin;
            current = ToSource(origin, frame);
            gesture.Add(current);
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (gesture.Count == 0) return;
            var mouse = e.GetPosition(this);
            current = ToSource(mouse, Frame);
            if (editor.tool == DrawTool.Pen && (mouse - lastSample).LengthSquared >= 4)
            {
                gesture.Add(current);
                lastSample = mouse;
            }
            InvalidateVisual();
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            gesture.Clear();
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (gesture.Count == 0) return;
            var endpoint = e.GetPosition(this);
            if (gesture.Count > 1 || (endpoint - origin).LengthSquared >= 16)
            {
                gesture.Add(ToSource(endpoint, Frame));
                var points = gesture.ToArray();
                ReleaseMouseCapture();
                editor.Complete(points);
            }
            else ReleaseMouseCapture();
            e.Handled = true;
        }

        protected override void OnRender(DrawingContext dc)
        {
            var frame = Frame;
            if (frame.Width <= 0 || frame.Height <= 0) return;
            dc.PushClip(new RectangleGeometry(frame));
            dc.DrawImage(displayed, frame);
            PaintMarks(dc, editor.ink, editor.image, region, frame, solidMasks: false);
            if (gesture.Count > 0 && editor.tool is { } selected)
                PaintMarks(dc, [new(selected, [.. gesture, current])], editor.image, region, frame, solidMasks: false);
            if (editor.tool == null && gesture.Count > 0)
                Outline(dc, RegionBetween(editor.image, gesture[0], current), frame);
            else if (!editor.zoom && editor.crop is { } crop)
                Outline(dc, crop, frame);
            dc.Pop();
        }

        private void Outline(DrawingContext dc, Bounds selection, Rect frame)
        {
            var x = frame.Width / region.Width;
            var y = frame.Height / region.Height;
            var rect = new Rect(frame.X + (selection.Left - region.Left) * x, frame.Y + (selection.Top - region.Top) * y,
                selection.Width * x, selection.Height * y);
            dc.DrawRectangle(null, CropOutline, rect);
        }
    }
}
