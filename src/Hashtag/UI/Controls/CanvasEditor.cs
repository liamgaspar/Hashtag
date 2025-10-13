using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Hashtag.Domain;
using Hashtag.Utils;

namespace Hashtag.UI.Controls;

public class CanvasEditor : Control
{
    private const float HandleSize = 10f;

    private readonly CanvasHistory _history = new();
    private readonly Pen _selectionPen = new(Color.DodgerBlue, 1.5f) { DashStyle = DashStyle.Dash };
    private readonly Pen _guidePen = new(Color.FromArgb(128, Color.Crimson)) { DashStyle = DashStyle.Dash };
    private readonly List<Tuple<PointF, PointF>> _guides = new();
    private readonly TextBox _textEditor;

    private CanvasObject? _selected;
    private TextCanvasObject? _editingText;
    private InteractionMode _interactionMode = InteractionMode.None;
    private ResizeHandle _activeHandle = ResizeHandle.None;
    private RectangleF _originalBounds;
    private PointF _dragOffset;

    public CanvasEditor()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
        AllowDrop = true;
        TabStop = true;

        _textEditor = new TextBox
        {
            Multiline = true,
            BorderStyle = BorderStyle.FixedSingle,
            Visible = false,
            AcceptsReturn = true,
            AcceptsTab = true
        };
        _textEditor.Leave += (_, _) => CommitTextEdit(true);
        _textEditor.KeyDown += TextEditorOnKeyDown;
        Controls.Add(_textEditor);

        _history.StateChanged += (_, _) => HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? HistoryChanged;

    public CanvasDocument Document { get; private set; } = new();

    public CanvasSettings Settings => Document.Settings;

    public CanvasObject? Selected => _selected;

    public void LoadDocument(CanvasDocument document)
    {
        Document = document.Clone();
        _history.Clear();
        BackColor = Color.FromArgb(Document.Settings.BackgroundColorArgb);
        _selected = null;
        CancelTextEdit();
        Invalidate();
    }

    public CanvasDocument ExportDocument()
    {
        CommitTextEdit(true);
        return Document.Clone();
    }

    public void Add(CanvasObject obj)
    {
        CommitTextEdit(true);
        _history.Capture(Document);
        Document.Add(obj);
        _selected = obj;
        Invalidate();
    }

    public void DeleteSelected()
    {
        if (_selected is null)
        {
            return;
        }

        var deletingText = _editingText?.Id == _selected.Id;
        if (deletingText)
        {
            CancelTextEdit();
        }

        _history.Capture(Document);
        Document.Remove(_selected.Id);
        _selected = null;
        Invalidate();
    }

    public void Undo()
    {
        CommitTextEdit(true);
        if (_history.Undo(Document) is { } restored)
        {
            Document = restored;
            _selected = null;
            Invalidate();
        }
    }

    public void Redo()
    {
        CommitTextEdit(true);
        if (_history.Redo(Document) is { } restored)
        {
            Document = restored;
            _selected = null;
            Invalidate();
        }
    }

    public void BeginTextEdit(TextCanvasObject text)
    {
        ArgumentNullException.ThrowIfNull(text);

        _history.Capture(Document);
        _editingText = text;
        _selected = text;

        _textEditor.Text = text.Text;
        _textEditor.ForeColor = Color.FromArgb(text.ForeColorArgb);
        _textEditor.Font = new Font(text.FontFamily, Math.Max(8f, text.FontSize), ParseFontStyle(text.FontStyle));
        _textEditor.SetBounds((int)text.X, (int)text.Y, (int)Math.Max(40, text.Width), (int)Math.Max(40, text.Height));
        _textEditor.Visible = true;
        _textEditor.BringToFront();
        _textEditor.Focus();
        _textEditor.SelectAll();
    }

    public Bitmap RenderToBitmap(Size size)
    {
        var bitmap = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height));
        using var graphics = Graphics.FromImage(bitmap);
        Draw(graphics, includeGuides: false, includeSelection: false);
        return bitmap;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Draw(e.Graphics, includeGuides: true, includeSelection: true);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        if (_textEditor.Visible && !_textEditor.Bounds.Contains(e.Location))
        {
            CommitTextEdit(true);
        }

        var hit = HitTest(e.Location);
        if (hit is not null)
        {
            _selected = hit;
            var handle = HitTestHandle(e.Location, hit);
            if (handle != ResizeHandle.None)
            {
                _interactionMode = InteractionMode.Resize;
                _activeHandle = handle;
                _originalBounds = new RectangleF(hit.X, hit.Y, hit.Width, hit.Height);
                _history.Capture(Document);
                Capture = true;
            }
            else
            {
                _interactionMode = InteractionMode.Move;
                _dragOffset = new PointF(e.X - hit.X, e.Y - hit.Y);
                _history.Capture(Document);
                Capture = true;
            }
        }
        else
        {
            _selected = null;
            _interactionMode = InteractionMode.None;
            _activeHandle = ResizeHandle.None;
        }

        _guides.Clear();
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_selected is null)
        {
            return;
        }

        if (_interactionMode == InteractionMode.Move)
        {
            var newX = e.X - _dragOffset.X;
            var newY = e.Y - _dragOffset.Y;

            if (Document.Settings.SnapToGrid && Document.Settings.GridSize > 0)
            {
                newX = (float)Math.Round(newX / Document.Settings.GridSize) * Document.Settings.GridSize;
                newY = (float)Math.Round(newY / Document.Settings.GridSize) * Document.Settings.GridSize;
            }

            _selected.X = newX;
            _selected.Y = newY;
            UpdateGuides(_selected);
            Invalidate();
        }
        else if (_interactionMode == InteractionMode.Resize)
        {
            var resized = CalculateResize(e.Location, _originalBounds, _selected);
            _selected.X = resized.X;
            _selected.Y = resized.Y;
            _selected.Width = resized.Width;
            _selected.Height = resized.Height;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_interactionMode != InteractionMode.None)
        {
            Capture = false;
        }

        _interactionMode = InteractionMode.None;
        _activeHandle = ResizeHandle.None;
        _guides.Clear();
        Invalidate();
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        var hit = HitTest(e.Location);
        if (hit is TextCanvasObject text)
        {
            BeginTextEdit(text);
        }
    }

    private void Draw(Graphics graphics, bool includeGuides, bool includeSelection)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(BackColor);

        foreach (var obj in Document.Objects.OrderBy(o => o.ZIndex))
        {
            var rect = new RectangleF(obj.X, obj.Y, Math.Max(1f, obj.Width), Math.Max(1f, obj.Height));
            switch (obj)
            {
                case TextCanvasObject text:
                    DrawText(graphics, rect, text);
                    break;
                case ImageCanvasObject image:
                    DrawImage(graphics, rect, image);
                    break;
                case ShapeCanvasObject shape:
                    DrawShape(graphics, rect, shape);
                    break;
            }

            if (includeSelection && _selected?.Id == obj.Id)
            {
                DrawSelection(graphics, rect);
            }
        }

        if (includeGuides)
        {
            foreach (var guide in _guides)
            {
                graphics.DrawLine(_guidePen, guide.Item1, guide.Item2);
            }
        }
    }

    private void DrawText(Graphics graphics, RectangleF rect, TextCanvasObject text)
    {
        using var brush = new SolidBrush(Color.FromArgb(text.ForeColorArgb));
        using var font = new Font(text.FontFamily, Math.Max(6f, text.FontSize), ParseFontStyle(text.FontStyle));
        using var format = new StringFormat
        {
            Alignment = ParseAlignment(text.HorizontalAlignment),
            LineAlignment = StringAlignment.Near
        };
        graphics.FillRectangle(Brushes.Transparent, rect);
        graphics.DrawString(text.Text, font, brush, rect, format);
        graphics.DrawRectangle(Pens.LightGray, rect.X, rect.Y, rect.Width, rect.Height);
    }

    private void DrawImage(Graphics graphics, RectangleF rect, ImageCanvasObject image)
    {
        if (!string.IsNullOrEmpty(image.AssetPath))
        {
            var normalized = AppServices.Paths.NormalizeToRelative(image.AssetPath);
            if (!string.Equals(normalized, image.AssetPath, StringComparison.Ordinal))
            {
                image.AssetPath = normalized;
            }

            var resolvedPath = AppServices.Paths.ResolveToAbsolute(image.AssetPath);
            if (File.Exists(resolvedPath))
            {
                using var img = Image.FromFile(resolvedPath);
                if (image.Opacity < 1f)
                {
                    using var attrs = new ImageAttributes();
                    var matrix = new ColorMatrix { Matrix33 = Math.Clamp(image.Opacity, 0f, 1f) };
                    attrs.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    graphics.DrawImage(img, Rectangle.Round(rect), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, attrs);
                }
                else
                {
                    graphics.DrawImage(img, rect);
                }

                return;
            }
        }

        using var brush = new HatchBrush(HatchStyle.BackwardDiagonal, Color.LightGray, Color.White);
        graphics.FillRectangle(brush, rect);
        graphics.DrawRectangle(Pens.Gray, rect.X, rect.Y, rect.Width, rect.Height);
        graphics.DrawString("Image", Font, Brushes.Black, rect);
    }

    private void DrawShape(Graphics graphics, RectangleF rect, ShapeCanvasObject shape)
    {
        using var fill = new SolidBrush(Color.FromArgb(shape.FillColorArgb));
        using var pen = new Pen(Color.FromArgb(shape.StrokeColorArgb), Math.Max(1f, shape.StrokeWidth)) { LineJoin = LineJoin.Round };

        switch (shape.Shape)
        {
            case ShapeKind.Rectangle:
                graphics.FillRectangle(fill, rect);
                graphics.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
                break;
            case ShapeKind.Ellipse:
                graphics.FillEllipse(fill, rect);
                graphics.DrawEllipse(pen, rect.X, rect.Y, rect.Width, rect.Height);
                break;
            case ShapeKind.Triangle:
                var triangle = new[]
                {
                    new PointF(rect.Left + rect.Width / 2f, rect.Top),
                    new PointF(rect.Left, rect.Bottom),
                    new PointF(rect.Right, rect.Bottom)
                };
                graphics.FillPolygon(fill, triangle);
                graphics.DrawPolygon(pen, triangle);
                break;
            case ShapeKind.Line:
                var midY = rect.Top + rect.Height / 2f;
                graphics.DrawLine(pen, rect.Left, midY, rect.Right, midY);
                break;
            case ShapeKind.Arrow:
                DrawArrow(graphics, pen, rect);
                break;
            case ShapeKind.StickyNote:
                DrawSticky(graphics, fill, pen, rect);
                break;
        }
    }

    private void DrawArrow(Graphics graphics, Pen pen, RectangleF rect)
    {
        var midY = rect.Top + rect.Height / 2f;
        var start = new PointF(rect.Left, midY);
        var end = new PointF(rect.Right, midY);
        graphics.DrawLine(pen, start, end);

        var direction = new PointF(end.X - start.X, end.Y - start.Y);
        var length = Math.Max(1f, (float)Math.Sqrt(direction.X * direction.X + direction.Y * direction.Y));
        var unit = new PointF(direction.X / length, direction.Y / length);
        var normal = new PointF(-unit.Y, unit.X);
        var arrowSize = 12f;

        var tip1 = new PointF(end.X - unit.X * arrowSize + normal.X * (arrowSize / 2f), end.Y - unit.Y * arrowSize + normal.Y * (arrowSize / 2f));
        var tip2 = new PointF(end.X - unit.X * arrowSize - normal.X * (arrowSize / 2f), end.Y - unit.Y * arrowSize - normal.Y * (arrowSize / 2f));

        using var brush = new SolidBrush(pen.Color);
        graphics.FillPolygon(brush, new[] { end, tip1, tip2 });
    }

    private void DrawSticky(Graphics graphics, Brush fill, Pen pen, RectangleF rect)
    {
        graphics.FillRectangle(fill, rect);
        var headerHeight = Math.Min(24f, rect.Height * 0.25f);
        using var headerBrush = new SolidBrush(Color.FromArgb(60, Color.Black));
        graphics.FillRectangle(headerBrush, rect.Left, rect.Top, rect.Width, headerHeight);
        graphics.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
    }

    private void DrawSelection(Graphics graphics, RectangleF rect)
    {
        graphics.DrawRectangle(_selectionPen, rect.X, rect.Y, rect.Width, rect.Height);
        foreach (var handle in GetHandleRectangles(rect).Values)
        {
            graphics.FillRectangle(Brushes.White, handle);
            graphics.DrawRectangle(Pens.DodgerBlue, handle.X, handle.Y, handle.Width, handle.Height);
        }
    }

    private CanvasObject? HitTest(Point location)
    {
        return Document.Objects
            .OrderByDescending(o => o.ZIndex)
            .FirstOrDefault(o => new RectangleF(o.X, o.Y, o.Width, o.Height).Contains(location));
    }

    private ResizeHandle HitTestHandle(Point location, CanvasObject obj)
    {
        var rect = new RectangleF(obj.X, obj.Y, obj.Width, obj.Height);
        foreach (var (handle, area) in GetHandleRectangles(rect))
        {
            if (area.Contains(location))
            {
                return handle;
            }
        }

        return ResizeHandle.None;
    }

    private Dictionary<ResizeHandle, RectangleF> GetHandleRectangles(RectangleF rect)
    {
        var half = HandleSize / 2f;
        return new Dictionary<ResizeHandle, RectangleF>
        {
            [ResizeHandle.TopLeft] = new RectangleF(rect.Left - half, rect.Top - half, HandleSize, HandleSize),
            [ResizeHandle.TopRight] = new RectangleF(rect.Right - half, rect.Top - half, HandleSize, HandleSize),
            [ResizeHandle.BottomLeft] = new RectangleF(rect.Left - half, rect.Bottom - half, HandleSize, HandleSize),
            [ResizeHandle.BottomRight] = new RectangleF(rect.Right - half, rect.Bottom - half, HandleSize, HandleSize)
        };
    }

    private RectangleF CalculateResize(Point location, RectangleF original, CanvasObject obj)
    {
        var minSize = GetMinimumSize(obj);
        var left = original.Left;
        var top = original.Top;
        var right = original.Right;
        var bottom = original.Bottom;

        if (_activeHandle is ResizeHandle.TopLeft or ResizeHandle.BottomLeft)
        {
            left = Math.Min(location.X, right - minSize);
        }
        if (_activeHandle is ResizeHandle.TopRight or ResizeHandle.BottomRight)
        {
            right = Math.Max(location.X, left + minSize);
        }
        if (_activeHandle is ResizeHandle.TopLeft or ResizeHandle.TopRight)
        {
            top = Math.Min(location.Y, bottom - minSize);
        }
        if (_activeHandle is ResizeHandle.BottomLeft or ResizeHandle.BottomRight)
        {
            bottom = Math.Max(location.Y, top + minSize);
        }

        if (Document.Settings.SnapToGrid && Document.Settings.GridSize > 0)
        {
            left = (float)Math.Round(left / Document.Settings.GridSize) * Document.Settings.GridSize;
            top = (float)Math.Round(top / Document.Settings.GridSize) * Document.Settings.GridSize;
            right = (float)Math.Round(right / Document.Settings.GridSize) * Document.Settings.GridSize;
            bottom = (float)Math.Round(bottom / Document.Settings.GridSize) * Document.Settings.GridSize;
        }

        if (right - left < minSize)
        {
            right = left + minSize;
        }

        if (bottom - top < minSize)
        {
            bottom = top + minSize;
        }

        return RectangleF.FromLTRB(left, top, right, bottom);
    }

    private static float GetMinimumSize(CanvasObject obj)
    {
        return obj switch
        {
            ShapeCanvasObject shape when shape.Shape is ShapeKind.Line or ShapeKind.Arrow => 8f,
            _ => 24f
        };
    }

    private void UpdateGuides(CanvasObject moving)
    {
        _guides.Clear();
        if (!Document.Settings.ShowAlignmentGuides)
        {
            return;
        }

        var centerX = moving.X + moving.Width / 2f;
        var centerY = moving.Y + moving.Height / 2f;

        foreach (var other in Document.Objects.Where(o => o.Id != moving.Id))
        {
            var otherCenterX = other.X + other.Width / 2f;
            var otherCenterY = other.Y + other.Height / 2f;

            if (Math.Abs(centerX - otherCenterX) < 5)
            {
                moving.X = otherCenterX - moving.Width / 2f;
                _guides.Add(Tuple.Create(new PointF(otherCenterX, 0), new PointF(otherCenterX, Height)));
            }

            if (Math.Abs(centerY - otherCenterY) < 5)
            {
                moving.Y = otherCenterY - moving.Height / 2f;
                _guides.Add(Tuple.Create(new PointF(0, otherCenterY), new PointF(Width, otherCenterY)));
            }
        }
    }

    private void TextEditorOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && e.Modifiers == Keys.Control)
        {
            CommitTextEdit(true);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Escape)
        {
            CommitTextEdit(false);
            e.Handled = true;
        }
    }

    private void CommitTextEdit(bool commit)
    {
        if (_editingText is null)
        {
            _textEditor.Visible = false;
            return;
        }

        if (commit)
        {
            _editingText.Text = _textEditor.Text;
            _editingText.Width = Math.Max(40f, _textEditor.Width);
            _editingText.Height = Math.Max(40f, _textEditor.Height);
        }

        CancelTextEdit();
        Invalidate();
    }

    private void CancelTextEdit()
    {
        _textEditor.Visible = false;
        _editingText = null;
    }

    private static FontStyle ParseFontStyle(string style)
    {
        return Enum.TryParse<FontStyle>(style, ignoreCase: true, out var parsed) ? parsed : FontStyle.Regular;
    }

    private static StringAlignment ParseAlignment(string alignment)
    {
        return alignment?.ToLowerInvariant() switch
        {
            "center" => StringAlignment.Center,
            "far" => StringAlignment.Far,
            _ => StringAlignment.Near
        };
    }

    private enum InteractionMode
    {
        None,
        Move,
        Resize
    }

    private enum ResizeHandle
    {
        None,
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight
    }
}
