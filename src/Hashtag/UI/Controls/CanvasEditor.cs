using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Hashtag.Domain;

namespace Hashtag.UI.Controls;

public class CanvasEditor : Control
{
    private readonly CanvasHistory _history = new();
    private readonly Pen _selectionPen = new(Color.DodgerBlue) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
    private readonly Pen _guidePen = new(Color.FromArgb(128, Color.Crimson)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };

    private bool _dragging;
    private PointF _dragOffset;
    private CanvasObject? _selected;
    private readonly List<Tuple<PointF, PointF>> _guides = new();

    public CanvasEditor()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
        AllowDrop = true;

        _history.StateChanged += (_, _) => HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? HistoryChanged;

    public CanvasDocument Document { get; private set; } = new();

    public CanvasSettings Settings => Document.Settings;

    public void LoadDocument(CanvasDocument document)
    {
        Document = document.Clone();
        _history.Clear();
        BackColor = Color.FromArgb(Document.Settings.BackgroundColorArgb);
        Invalidate();
    }

    public CanvasDocument ExportDocument() => Document.Clone();

    public void Add(CanvasObject obj)
    {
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

        _history.Capture(Document);
        Document.Remove(_selected.Id);
        _selected = null;
        Invalidate();
    }

    public void Undo()
    {
        if (_history.Undo(Document) is { } restored)
        {
            Document = restored;
            _selected = null;
            Invalidate();
        }
    }

    public void Redo()
    {
        if (_history.Redo(Document) is { } restored)
        {
            Document = restored;
            _selected = null;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Draw(e.Graphics, includeGuides: true);
    }

    private void Draw(Graphics graphics, bool includeGuides)
    {
        graphics.Clear(BackColor);

        foreach (var obj in Document.Objects.OrderBy(o => o.ZIndex))
        {
            var rect = new RectangleF(obj.X, obj.Y, obj.Width, obj.Height);
            switch (obj)
            {
                case TextCanvasObject text:
                    using (var brush = new SolidBrush(Color.FromArgb(text.ForeColorArgb)))
                    {
                        graphics.DrawString(text.Text, Font, brush, rect);
                    }
                    graphics.DrawRectangle(Pens.SlateGray, rect.X, rect.Y, rect.Width, rect.Height);
                    break;
                case ImageCanvasObject image:
                    if (!string.IsNullOrEmpty(image.AssetPath) && File.Exists(image.AssetPath))
                    {
                        using var img = Image.FromFile(image.AssetPath);
                        graphics.DrawImage(img, rect);
                    }
                    else
                    {
                        graphics.FillRectangle(Brushes.LightGray, rect);
                        graphics.DrawString("Image", Font, Brushes.Black, rect);
                    }
                    break;
                case ShapeCanvasObject shape:
                    using (var fill = new SolidBrush(Color.FromArgb(shape.FillColorArgb)))
                    using (var pen = new Pen(Color.FromArgb(shape.StrokeColorArgb), shape.StrokeWidth))
                    {
                        graphics.FillRectangle(fill, rect);
                        graphics.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
                    }
                    break;
            }

            if (_selected?.Id == obj.Id)
            {
                graphics.DrawRectangle(_selectionPen, rect.X, rect.Y, rect.Width, rect.Height);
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

    public Bitmap RenderToBitmap(Size size)
    {
        var bitmap = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height));
        using var graphics = Graphics.FromImage(bitmap);
        Draw(graphics, includeGuides: false);
        return bitmap;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        _selected = Document.Objects.LastOrDefault(o => new RectangleF(o.X, o.Y, o.Width, o.Height).Contains(e.Location));
        if (_selected is not null)
        {
            _dragging = true;
            _dragOffset = new PointF(e.X - _selected.X, e.Y - _selected.Y);
            Capture = true;
        }
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging || _selected is null)
        {
            return;
        }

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

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragging)
        {
            _history.Capture(Document);
        }

        _dragging = false;
        Capture = false;
        _guides.Clear();
        Invalidate();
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
}
