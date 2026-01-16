using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Hashtag.Domain;
using Hashtag.UI.Controls;
using Hashtag.Utils;

namespace Hashtag.UI.Forms;

public class BoardForm : Form
{
    private readonly Guid _pageId;
    private Page? _page;
    private readonly CanvasEditor _editor;
    private readonly Button _saveButton;
    private readonly Button _undoButton;
    private readonly Button _redoButton;
    private readonly Button _addTextButton;
    private readonly Button _addShapeButton;
    private readonly Button _importImageButton;
    private readonly Button _snapshotButton;
    private readonly Button _exportImageButton;
    private readonly CheckBox _snapToGridCheck;
    private readonly ContextMenuStrip _shapeMenu;
    private readonly Panel _loadingOverlay;

    public BoardForm(Guid pageId)
    {
        _pageId = pageId;
        Text = "Canvas";
        Width = 1200;
        Height = 800;
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;
        BackColor = Theme.Background;
        Font = Theme.BodyFont;

        // Loading overlay
        _loadingOverlay = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(200, Theme.Background),
            Visible = false
        };
        var loadingLabel = new Label
        {
            Text = "Saving...",
            AutoSize = true,
            Font = Theme.SubtitleFont,
            ForeColor = Theme.TextSecondary
        };
        _loadingOverlay.Controls.Add(loadingLabel);
        _loadingOverlay.Resize += (_, _) =>
        {
            loadingLabel.Location = new Point(
                (_loadingOverlay.Width - loadingLabel.Width) / 2,
                (_loadingOverlay.Height - loadingLabel.Height) / 2);
        };

        _editor = new CanvasEditor
        {
            Dock = DockStyle.Fill
        };

        _saveButton = CreateButton("Save", async (_, _) => await SavePageAsync());
        _undoButton = CreateButton("Undo", (_, _) => _editor.Undo());
        _redoButton = CreateButton("Redo", (_, _) => _editor.Redo());
        _addTextButton = CreateButton("Add Text", (_, _) => AddText());
        _addShapeButton = CreateButton("Add Shape", (_, _) => ShowShapeMenu());
        _importImageButton = CreateButton("Import Image", async (_, _) => await ImportImageAsync());
        _snapshotButton = CreateButton("Snapshot", async (_, _) => await CreateSnapshotAsync());
        _exportImageButton = CreateButton("Export PNG", (_, _) => ExportImage());

        _snapToGridCheck = new CheckBox
        {
            Text = "Snap to grid",
            AutoSize = true,
            Checked = true,
            ForeColor = Theme.TextPrimary,
            Font = Theme.BodyFont
        };
        _snapToGridCheck.CheckedChanged += (_, _) => ToggleSnap();

        _shapeMenu = new ContextMenuStrip { ShowImageMargin = false };
        AddShapeMenuItem("Rectangle", ShapeKind.Rectangle);
        AddShapeMenuItem("Ellipse", ShapeKind.Ellipse);
        AddShapeMenuItem("Line", ShapeKind.Line);
        AddShapeMenuItem("Arrow", ShapeKind.Arrow);
        AddShapeMenuItem("Sticky note", ShapeKind.StickyNote);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = Theme.ToolbarHeight,
            Padding = new Padding(8),
            AutoSize = true,
            BackColor = Theme.ToolbarBackground
        };

        toolbar.Controls.AddRange(new Control[]
        {
            _saveButton,
            _undoButton,
            _redoButton,
            _addTextButton,
            _addShapeButton,
            _importImageButton,
            _snapshotButton,
            _exportImageButton,
            _snapToGridCheck
        });

        Controls.Add(_loadingOverlay);
        Controls.Add(_editor);
        Controls.Add(toolbar);
        _loadingOverlay.BringToFront();

        Load += async (_, _) => await LoadPageAsync();
        Shown += (_, _) => _editor.Focus();
        KeyDown += BoardForm_KeyDown;
    }

    private Button CreateButton(string text, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4)
        };
        Theme.ApplyButtonStyle(button);
        button.Click += onClick;
        return button;
    }

    private void ShowLoading(bool show, string message = "Saving...")
    {
        if (_loadingOverlay.Controls.Count > 0 && _loadingOverlay.Controls[0] is Label label)
        {
            label.Text = message;
        }
        _loadingOverlay.Visible = show;
        _loadingOverlay.BringToFront();
    }

    private async Task LoadPageAsync()
    {
        ShowLoading(true, "Loading...");
        try
        {
            _page = await AppServices.Pages.GetAsync(_pageId);
            if (_page is null)
            {
                MessageBox.Show(this, "Page not found", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
                return;
            }

            NormalizePaths(_page);

            Text = _page.Title;
            _editor.LoadDocument(_page.Document);
            _snapToGridCheck.Checked = _page.Document.Settings.SnapToGrid;
        }
        finally
        {
            ShowLoading(false);
        }
    }

    private async Task SavePageAsync()
    {
        if (_page is null)
        {
            return;
        }

        ShowLoading(true, "Saving...");
        try
        {
            _page.Document = _editor.ExportDocument();
            _page.Touch();
            await AppServices.Pages.UpdateAsync(_page);

            var thumbPath = AppServices.Paths.CreateThumbnailPath(_page.Id);
            await AppServices.Thumbnails.GenerateAsync(_page, thumbPath);
            _page.ThumbnailPath = AppServices.Paths.ToRelative(thumbPath);
            await AppServices.Pages.UpdateAsync(_page);

            var notebook = await AppServices.Notebooks.GetAsync(_page.NotebookId);
            notebook?.Touch();
            if (notebook is not null)
            {
                await AppServices.Notebooks.UpdateAsync(notebook);
            }

            MessageBox.Show(this, "Page saved", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        finally
        {
            ShowLoading(false);
        }
    }

    private void AddText()
    {
        var obj = new TextCanvasObject
        {
            Text = string.Empty,
            Width = 360,
            Height = 180,
            X = 220,
            Y = 220,
            ZIndex = _editor.Document.Objects.Count,
            FontFamily = "Segoe UI",
            FontSize = 20f
        };
        _editor.Add(obj);
        _editor.BeginTextEdit(obj);
    }

    private void ShowShapeMenu()
    {
        var location = _addShapeButton.PointToScreen(new Point(0, _addShapeButton.Height));
        _shapeMenu.Show(location);
    }

    private void AddShapeMenuItem(string text, ShapeKind kind)
    {
        var item = new ToolStripMenuItem(text);
        item.Click += (_, _) => CreateShape(kind);
        _shapeMenu.Items.Add(item);
    }

    private void CreateShape(ShapeKind kind)
    {
        var obj = new ShapeCanvasObject
        {
            Shape = kind,
            Width = kind is ShapeKind.Line or ShapeKind.Arrow ? 320 : 220,
            Height = kind is ShapeKind.Line or ShapeKind.Arrow ? 12 : 220,
            X = 200,
            Y = 200,
            ZIndex = _editor.Document.Objects.Count,
            FillColorArgb = kind == ShapeKind.StickyNote ? unchecked((int)0xFFFFF5A5) : unchecked((int)0xFFD3D3D3),
            StrokeColorArgb = unchecked((int)0xFF000000),
            StrokeWidth = kind is ShapeKind.Line or ShapeKind.Arrow ? 4f : 2f
        };

        _editor.Add(obj);
    }

    private async Task ImportImageAsync()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            ShowLoading(true, "Importing image...");
            try
            {
                var assetPath = await AppServices.Assets.ImportAssetAsync(dialog.FileName);
                var relativeAssetPath = AppServices.Paths.ToRelative(assetPath);
                using var image = Image.FromFile(dialog.FileName);
                const float maxDimension = 640f;
                var scale = Math.Min(1f, maxDimension / Math.Max(image.Width, image.Height));
                var obj = new ImageCanvasObject
                {
                    AssetPath = relativeAssetPath,
                    Width = Math.Max(60f, (float)(image.Width * scale)),
                    Height = Math.Max(60f, (float)(image.Height * scale)),
                    X = 180,
                    Y = 180,
                    ZIndex = _editor.Document.Objects.Count
                };
                _editor.Add(obj);
            }
            finally
            {
                ShowLoading(false);
            }
        }
    }

    private async Task CreateSnapshotAsync()
    {
        if (_page is null)
        {
            return;
        }

        var name = Prompt("Snapshot name", "Snapshot");
        if (name is null)
        {
            return;
        }

        ShowLoading(true, "Creating snapshot...");
        try
        {
            _page.Document = _editor.ExportDocument();
            var snapshot = await AppServices.Snapshots.CreateSnapshotAsync(_page, name);
            var snapshotPath = snapshot.AssetPath is null ? string.Empty : AppServices.Paths.ToAbsolute(snapshot.AssetPath);
            MessageBox.Show(this, $"Snapshot saved to {snapshotPath}", "Snapshot", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        finally
        {
            ShowLoading(false);
        }
    }

    private static void NormalizePaths(Page page)
    {
        var updated = false;

        if (!string.IsNullOrWhiteSpace(page.ThumbnailPath))
        {
            var normalizedThumb = AppServices.Paths.ToRelative(page.ThumbnailPath);
            if (!string.Equals(normalizedThumb, page.ThumbnailPath, StringComparison.Ordinal))
            {
                page.ThumbnailPath = normalizedThumb;
                updated = true;
            }
        }

        if (!string.IsNullOrWhiteSpace(page.BackgroundAssetPath))
        {
            var normalizedBackground = AppServices.Paths.ToRelative(page.BackgroundAssetPath);
            if (!string.Equals(normalizedBackground, page.BackgroundAssetPath, StringComparison.Ordinal))
            {
                page.BackgroundAssetPath = normalizedBackground;
                updated = true;
            }
        }

        foreach (var image in page.Document.Objects.OfType<ImageCanvasObject>())
        {
            if (string.IsNullOrWhiteSpace(image.AssetPath))
            {
                continue;
            }

            var normalizedAsset = AppServices.Paths.ToRelative(image.AssetPath);
            if (!string.Equals(normalizedAsset, image.AssetPath, StringComparison.Ordinal))
            {
                image.AssetPath = normalizedAsset;
                updated = true;
            }
        }

        if (updated)
        {
            AppServices.Pages.Update(page);
        }
    }

    private void ExportImage()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "PNG Image|*.png",
            FileName = "page.png"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            using var bitmap = _editor.RenderToBitmap(_editor.Size);
            bitmap.Save(dialog.FileName, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    private void ToggleSnap()
    {
        var document = _editor.Document;
        document.Settings = document.Settings with { SnapToGrid = _snapToGridCheck.Checked };
        _editor.LoadDocument(document);
    }

    private void BoardForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Delete)
        {
            _editor.DeleteSelected();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    private static string? Prompt(string text, string caption)
    {
        using var form = new Form
        {
            Width = 400,
            Height = 150,
            Text = caption,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false,
            MaximizeBox = false,
            BackColor = Theme.BackgroundAlt,
            Font = Theme.BodyFont
        };

        var input = new TextBox
        {
            Dock = DockStyle.Top,
            Margin = new Padding(8),
            Font = Theme.BodyFont
        };

        var message = new Label
        {
            Text = text,
            Dock = DockStyle.Top,
            Padding = new Padding(8),
            ForeColor = Theme.TextPrimary
        };

        var okButton = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Dock = DockStyle.Bottom,
            Padding = new Padding(8, 6, 8, 6)
        };
        Theme.ApplyButtonStyle(okButton, isPrimary: true);

        form.Controls.Add(message);
        form.Controls.Add(input);
        form.Controls.Add(okButton);
        form.AcceptButton = okButton;

        return form.ShowDialog() == DialogResult.OK ? input.Text : null;
    }
}
