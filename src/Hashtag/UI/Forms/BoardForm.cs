using System;
using System.Drawing;
using System.Windows.Forms;
using Hashtag.Domain;
using Hashtag.Utils;
using Hashtag.UI.Controls;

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

    public BoardForm(Guid pageId)
    {
        _pageId = pageId;
        Text = "Canvas";
        Width = 1200;
        Height = 800;
        StartPosition = FormStartPosition.CenterParent;

        _editor = new CanvasEditor
        {
            Dock = DockStyle.Fill
        };

        _saveButton = CreateButton("Save", (_, _) => SavePage());
        _undoButton = CreateButton("Undo", (_, _) => _editor.Undo());
        _redoButton = CreateButton("Redo", (_, _) => _editor.Redo());
        _addTextButton = CreateButton("Add Text", (_, _) => AddText());
        _addShapeButton = CreateButton("Add Shape", (_, _) => AddShape());
        _importImageButton = CreateButton("Import Image", (_, _) => ImportImage());
        _snapshotButton = CreateButton("Snapshot", (_, _) => CreateSnapshot());
        _exportImageButton = CreateButton("Export PNG", (_, _) => ExportImage());

        _snapToGridCheck = new CheckBox
        {
            Text = "Snap to grid",
            AutoSize = true,
            Checked = true
        };
        _snapToGridCheck.CheckedChanged += (_, _) => ToggleSnap();

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(8),
            AutoSize = true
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

        Controls.Add(_editor);
        Controls.Add(toolbar);

        Load += (_, _) => LoadPage();
    }

    private Button CreateButton(string text, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true
        };
        button.Click += onClick;
        return button;
    }

    private void LoadPage()
    {
        _page = AppServices.Pages.Get(_pageId);
        if (_page is null)
        {
            MessageBox.Show(this, "Page not found", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
            return;
        }

        Text = _page.Title;
        _editor.LoadDocument(_page.Document);
        _snapToGridCheck.Checked = _page.Document.Settings.SnapToGrid;
    }

    private void SavePage()
    {
        if (_page is null)
        {
            return;
        }

        _page.Document = _editor.ExportDocument();
        _page.Touch();
        AppServices.Pages.Update(_page);

        var thumbPath = AppServices.Paths.CreateThumbnailPath(_page.Id);
        AppServices.Thumbnails.Generate(_page, thumbPath);
        _page.ThumbnailPath = thumbPath;
        AppServices.Pages.Update(_page);

        var notebook = AppServices.Notebooks.Get(_page.NotebookId);
        notebook?.Touch();
        if (notebook is not null)
        {
            AppServices.Notebooks.Update(notebook);
        }

        MessageBox.Show(this, "Page saved", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void AddText()
    {
        var text = Prompt("Enter text", "Text");
        if (text is null)
        {
            return;
        }

        var obj = new TextCanvasObject
        {
            Text = text,
            Width = 320,
            Height = 120,
            ZIndex = _editor.Document.Objects.Count
        };
        _editor.Add(obj);
    }

    private void AddShape()
    {
        var obj = new ShapeCanvasObject
        {
            Width = 200,
            Height = 200,
            ZIndex = _editor.Document.Objects.Count
        };
        _editor.Add(obj);
    }

    private void ImportImage()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            var assetPath = AppServices.Assets.ImportAsset(dialog.FileName);
            var obj = new ImageCanvasObject
            {
                AssetPath = assetPath,
                Width = 320,
                Height = 240,
                ZIndex = _editor.Document.Objects.Count
            };
            _editor.Add(obj);
        }
    }

    private void CreateSnapshot()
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

        _page.Document = _editor.ExportDocument();
        var snapshot = AppServices.Snapshots.CreateSnapshot(_page, name);
        MessageBox.Show(this, $"Snapshot saved to {snapshot.AssetPath}", "Snapshot", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            MaximizeBox = false
        };

        var input = new TextBox
        {
            Dock = DockStyle.Top,
            Margin = new Padding(8)
        };

        var message = new Label
        {
            Text = text,
            Dock = DockStyle.Top,
            Padding = new Padding(8)
        };

        var okButton = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Dock = DockStyle.Bottom
        };

        form.Controls.Add(message);
        form.Controls.Add(input);
        form.Controls.Add(okButton);
        form.AcceptButton = okButton;

        return form.ShowDialog() == DialogResult.OK ? input.Text : null;
    }
}
