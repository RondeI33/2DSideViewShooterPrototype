using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace SpriteSheetSlicer;

public sealed class ImageCanvas : Control
{
    private const int HandleSize = 8;
    private const int EdgeHitSize = 6;

    private readonly Font _labelFont = new("Segoe UI", 9.0f, FontStyle.Bold);
    private IList<SliceRect> _rectangles = new List<SliceRect>();
    private DragMode _dragMode = DragMode.None;
    private Point _dragStartImagePoint;
    private SliceRect? _dragStartRect;
    private bool _drawingNewRect;
    private Point _drawStartImagePoint;
    private SliceRect? _previewRect;

    public ImageCanvas()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(32, 32, 32);
        TabStop = true;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Bitmap? DisplayBitmap { get; set; }

    public Size ImageSize { get; private set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float Zoom { get; set; } = 1.0f;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex { get; set; } = -1;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool PickColorMode { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool DrawRectMode { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<SliceRect> Rectangles
    {
        get => _rectangles;
        set => _rectangles = value;
    }

    public event Action<int>? SelectionChanged;

    public event Action? RectanglesChanged;

    public event Action<int, int>? ImagePixelClicked;

    public event Action<SliceRect>? RectCreated;

    public void SetImage(Bitmap? bitmap)
    {
        DisplayBitmap = bitmap;
        ImageSize = bitmap == null ? Size.Empty : bitmap.Size;
        UpdateCanvasSize();
        Invalidate();
    }

    public void UpdateCanvasSize()
    {
        if (DisplayBitmap == null)
        {
            Size = new Size(32, 32);
            return;
        }

        Size = new Size(
            Math.Max(1, (int)Math.Ceiling(DisplayBitmap.Width * Zoom)),
            Math.Max(1, (int)Math.Ceiling(DisplayBitmap.Height * Zoom)));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.None;
        graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        DrawCheckerboard(graphics, ClientRectangle);

        if (DisplayBitmap == null)
        {
            TextRenderer.DrawText(
                graphics,
                "Open an image to start.",
                Font,
                ClientRectangle,
                Color.Gainsboro,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        Rectangle imageRect = new Rectangle(
            0,
            0,
            (int)Math.Round(DisplayBitmap.Width * Zoom),
            (int)Math.Round(DisplayBitmap.Height * Zoom));
        graphics.DrawImage(DisplayBitmap, imageRect);

        for (int i = 0; i < _rectangles.Count; i++)
        {
            DrawSliceRect(graphics, _rectangles[i], i, i == SelectedIndex);
        }

        if (_previewRect != null)
        {
            using Pen previewPen = new(Color.DeepSkyBlue, 2.0f) { DashStyle = DashStyle.Dash };
            graphics.DrawRectangle(previewPen, ScaleRect(_previewRect));
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        if (DisplayBitmap == null || e.Button != MouseButtons.Left)
        {
            return;
        }

        Point imagePoint = ScreenToImagePoint(e.Location);
        if (!IsInsideImage(imagePoint))
        {
            return;
        }

        if (PickColorMode)
        {
            ImagePixelClicked?.Invoke(imagePoint.X, imagePoint.Y);
            return;
        }

        if (DrawRectMode)
        {
            _drawingNewRect = true;
            _drawStartImagePoint = imagePoint;
            _previewRect = new SliceRect { X = imagePoint.X, Y = imagePoint.Y, Width = 1, Height = 1 };
            Invalidate();
            return;
        }

        HitResult hit = HitTest(e.Location);
        if (hit.Index >= 0)
        {
            if (SelectedIndex != hit.Index)
            {
                SelectedIndex = hit.Index;
                SelectionChanged?.Invoke(SelectedIndex);
            }

            _dragMode = hit.Mode;
            _dragStartImagePoint = imagePoint;
            _dragStartRect = _rectangles[SelectedIndex].Clone();
        }
        else
        {
            SelectedIndex = -1;
            SelectionChanged?.Invoke(SelectedIndex);
            _dragMode = DragMode.None;
            _dragStartRect = null;
        }

        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (DisplayBitmap == null)
        {
            return;
        }

        Point imagePoint = ScreenToImagePoint(e.Location);
        if (_drawingNewRect)
        {
            _previewRect = MakeRectFromPoints(_drawStartImagePoint, ClampPointToImage(imagePoint));
            Invalidate();
            return;
        }

        if (_dragMode != DragMode.None && _dragStartRect != null && SelectedIndex >= 0 && SelectedIndex < _rectangles.Count)
        {
            int dx = imagePoint.X - _dragStartImagePoint.X;
            int dy = imagePoint.Y - _dragStartImagePoint.Y;
            ApplyDrag(_rectangles[SelectedIndex], _dragStartRect, dx, dy, _dragMode);
            RectanglesChanged?.Invoke();
            Invalidate();
            return;
        }

        HitResult hit = HitTest(e.Location);
        Cursor = CursorForDragMode(hit.Mode);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (_drawingNewRect)
        {
            _drawingNewRect = false;
            if (_previewRect != null && _previewRect.Width > 1 && _previewRect.Height > 1)
            {
                RectCreated?.Invoke(_previewRect.Clone());
            }

            _previewRect = null;
            Invalidate();
        }

        if (_dragMode != DragMode.None)
        {
            _dragMode = DragMode.None;
            _dragStartRect = null;
            RectanglesChanged?.Invoke();
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (!_drawingNewRect && _dragMode == DragMode.None)
        {
            Cursor = Cursors.Default;
        }
    }

    private void DrawCheckerboard(Graphics graphics, Rectangle bounds)
    {
        const int tileSize = 16;
        using SolidBrush dark = new(Color.FromArgb(58, 58, 58));
        using SolidBrush light = new(Color.FromArgb(82, 82, 82));

        for (int y = bounds.Top; y < bounds.Bottom; y += tileSize)
        {
            for (int x = bounds.Left; x < bounds.Right; x += tileSize)
            {
                bool useLight = ((x / tileSize) + (y / tileSize)) % 2 == 0;
                graphics.FillRectangle(useLight ? light : dark, x, y, tileSize, tileSize);
            }
        }
    }

    private void DrawSliceRect(Graphics graphics, SliceRect rect, int index, bool selected)
    {
        Rectangle screenRect = ScaleRect(rect);
        if (screenRect.Width <= 0 || screenRect.Height <= 0)
        {
            return;
        }

        using Pen pen = new(selected ? Color.Lime : Color.Red, selected ? 2.0f : 1.0f);
        graphics.DrawRectangle(pen, screenRect);

        string label = (index + 1).ToString("000");
        Size labelSize = TextRenderer.MeasureText(label, _labelFont);
        Rectangle labelRect = new(screenRect.Left, screenRect.Top, labelSize.Width + 4, labelSize.Height);
        using SolidBrush labelBack = new(Color.FromArgb(190, 0, 0, 0));
        graphics.FillRectangle(labelBack, labelRect);
        TextRenderer.DrawText(graphics, label, _labelFont, labelRect, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        if (selected)
        {
            foreach (Rectangle handle in GetHandleRects(screenRect))
            {
                graphics.FillRectangle(Brushes.White, handle);
                graphics.DrawRectangle(Pens.Black, handle);
            }
        }
    }

    private Rectangle ScaleRect(SliceRect rect)
    {
        return new Rectangle(
            (int)Math.Round(rect.X * Zoom),
            (int)Math.Round(rect.Y * Zoom),
            Math.Max(1, (int)Math.Round(rect.Width * Zoom)),
            Math.Max(1, (int)Math.Round(rect.Height * Zoom)));
    }

    private Point ScreenToImagePoint(Point point)
    {
        if (Zoom <= 0)
        {
            return Point.Empty;
        }

        return new Point(
            (int)Math.Floor(point.X / Zoom),
            (int)Math.Floor(point.Y / Zoom));
    }

    private bool IsInsideImage(Point point)
    {
        return point.X >= 0 && point.Y >= 0 && point.X < ImageSize.Width && point.Y < ImageSize.Height;
    }

    private Point ClampPointToImage(Point point)
    {
        if (ImageSize.Width <= 0 || ImageSize.Height <= 0)
        {
            return Point.Empty;
        }

        return new Point(
            Math.Clamp(point.X, 0, ImageSize.Width - 1),
            Math.Clamp(point.Y, 0, ImageSize.Height - 1));
    }

    private HitResult HitTest(Point screenPoint)
    {
        if (_rectangles.Count == 0)
        {
            return new HitResult(-1, DragMode.None);
        }

        if (SelectedIndex >= 0 && SelectedIndex < _rectangles.Count)
        {
            DragMode selectedHit = HitModeForRect(ScaleRect(_rectangles[SelectedIndex]), screenPoint);
            if (selectedHit != DragMode.None)
            {
                return new HitResult(SelectedIndex, selectedHit);
            }
        }

        for (int i = _rectangles.Count - 1; i >= 0; i--)
        {
            DragMode mode = HitModeForRect(ScaleRect(_rectangles[i]), screenPoint);
            if (mode != DragMode.None)
            {
                return new HitResult(i, mode);
            }
        }

        return new HitResult(-1, DragMode.None);
    }

    private static DragMode HitModeForRect(Rectangle rect, Point point)
    {
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return DragMode.None;
        }

        DragMode[] handleModes =
        {
            DragMode.NorthWest,
            DragMode.North,
            DragMode.NorthEast,
            DragMode.East,
            DragMode.SouthEast,
            DragMode.South,
            DragMode.SouthWest,
            DragMode.West
        };

        Rectangle[] handles = GetHandleRects(rect);
        for (int i = 0; i < handles.Length; i++)
        {
            if (handles[i].Contains(point))
            {
                return handleModes[i];
            }
        }

        Rectangle inflated = rect;
        inflated.Inflate(EdgeHitSize, EdgeHitSize);
        if (!inflated.Contains(point))
        {
            return DragMode.None;
        }

        bool nearLeft = Math.Abs(point.X - rect.Left) <= EdgeHitSize;
        bool nearRight = Math.Abs(point.X - rect.Right) <= EdgeHitSize;
        bool nearTop = Math.Abs(point.Y - rect.Top) <= EdgeHitSize;
        bool nearBottom = Math.Abs(point.Y - rect.Bottom) <= EdgeHitSize;

        if (nearLeft && nearTop) return DragMode.NorthWest;
        if (nearRight && nearTop) return DragMode.NorthEast;
        if (nearRight && nearBottom) return DragMode.SouthEast;
        if (nearLeft && nearBottom) return DragMode.SouthWest;
        if (nearTop) return DragMode.North;
        if (nearRight) return DragMode.East;
        if (nearBottom) return DragMode.South;
        if (nearLeft) return DragMode.West;

        return rect.Contains(point) ? DragMode.Move : DragMode.None;
    }

    private static Rectangle[] GetHandleRects(Rectangle rect)
    {
        int half = HandleSize / 2;
        int centerX = rect.Left + rect.Width / 2;
        int centerY = rect.Top + rect.Height / 2;
        return
        [
            CenteredHandle(rect.Left, rect.Top, half),
            CenteredHandle(centerX, rect.Top, half),
            CenteredHandle(rect.Right, rect.Top, half),
            CenteredHandle(rect.Right, centerY, half),
            CenteredHandle(rect.Right, rect.Bottom, half),
            CenteredHandle(centerX, rect.Bottom, half),
            CenteredHandle(rect.Left, rect.Bottom, half),
            CenteredHandle(rect.Left, centerY, half)
        ];
    }

    private static Rectangle CenteredHandle(int x, int y, int half)
    {
        return new Rectangle(x - half, y - half, HandleSize, HandleSize);
    }

    private void ApplyDrag(SliceRect target, SliceRect start, int dx, int dy, DragMode mode)
    {
        int left = start.X;
        int top = start.Y;
        int right = start.X + start.Width;
        int bottom = start.Y + start.Height;

        if (mode == DragMode.Move)
        {
            target.X = Math.Clamp(start.X + dx, 0, Math.Max(0, ImageSize.Width - start.Width));
            target.Y = Math.Clamp(start.Y + dy, 0, Math.Max(0, ImageSize.Height - start.Height));
            return;
        }

        if (mode is DragMode.NorthWest or DragMode.West or DragMode.SouthWest)
        {
            left = Math.Clamp(left + dx, 0, right - 1);
        }

        if (mode is DragMode.NorthEast or DragMode.East or DragMode.SouthEast)
        {
            right = Math.Clamp(right + dx, left + 1, ImageSize.Width);
        }

        if (mode is DragMode.NorthWest or DragMode.North or DragMode.NorthEast)
        {
            top = Math.Clamp(top + dy, 0, bottom - 1);
        }

        if (mode is DragMode.SouthWest or DragMode.South or DragMode.SouthEast)
        {
            bottom = Math.Clamp(bottom + dy, top + 1, ImageSize.Height);
        }

        target.X = left;
        target.Y = top;
        target.Width = Math.Max(1, right - left);
        target.Height = Math.Max(1, bottom - top);
    }

    private static SliceRect MakeRectFromPoints(Point a, Point b)
    {
        int left = Math.Min(a.X, b.X);
        int top = Math.Min(a.Y, b.Y);
        int right = Math.Max(a.X, b.X);
        int bottom = Math.Max(a.Y, b.Y);
        return new SliceRect
        {
            X = left,
            Y = top,
            Width = Math.Max(1, right - left + 1),
            Height = Math.Max(1, bottom - top + 1)
        };
    }

    private static Cursor CursorForDragMode(DragMode mode)
    {
        return mode switch
        {
            DragMode.Move => Cursors.SizeAll,
            DragMode.North or DragMode.South => Cursors.SizeNS,
            DragMode.East or DragMode.West => Cursors.SizeWE,
            DragMode.NorthWest or DragMode.SouthEast => Cursors.SizeNWSE,
            DragMode.NorthEast or DragMode.SouthWest => Cursors.SizeNESW,
            _ => Cursors.Default
        };
    }

    private readonly record struct HitResult(int Index, DragMode Mode);

    private enum DragMode
    {
        None,
        Move,
        North,
        East,
        South,
        West,
        NorthWest,
        NorthEast,
        SouthEast,
        SouthWest
    }
}
