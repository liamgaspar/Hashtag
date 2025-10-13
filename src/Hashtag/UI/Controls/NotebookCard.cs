using System;
using System.Drawing;
using System.Windows.Forms;
using Hashtag.Domain;
using Hashtag.Utils;

namespace Hashtag.UI.Controls;

public class NotebookCard : UserControl
{
    private readonly Label _titleLabel;
    private readonly Label _updatedLabel;
    private readonly PictureBox _coverPicture;
    private readonly ContextMenuStrip _contextMenu;
    private readonly FlowLayoutPanel _actionsPanel;
    private readonly Button _renameButton;
    private readonly Button _deleteButton;

    public NotebookCard()
    {
        DoubleBuffered = true;
        BackColor = SystemColors.Control;

        _coverPicture = new PictureBox
        {
            Dock = DockStyle.Top,
            Height = 120,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.FromArgb(240, 240, 240)
        };

        _titleLabel = new Label
        {
            Dock = DockStyle.Top,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Times New Roman", 16f, FontStyle.Bold),
            Padding = new Padding(8, 4, 8, 0)
        };

        _updatedLabel = new Label
        {
            Dock = DockStyle.Top,
            Padding = new Padding(8, 0, 8, 8),
            ForeColor = Color.DimGray
        };

        _actionsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(6, 0, 6, 6)
        };

        _renameButton = new Button
        {
            Text = "Rename",
            AutoSize = true,
            Margin = new Padding(0, 4, 4, 0)
        };
        _renameButton.Click += (_, _) =>
        {
            if (Notebook is not null)
            {
                NotebookRenameRequested?.Invoke(this, Notebook);
            }
        };

        _deleteButton = new Button
        {
            Text = "Delete",
            AutoSize = true,
            Margin = new Padding(0, 4, 0, 0)
        };
        _deleteButton.Click += (_, _) =>
        {
            if (Notebook is not null)
            {
                NotebookDeleteRequested?.Invoke(this, Notebook);
            }
        };

        _actionsPanel.Controls.Add(_renameButton);
        _actionsPanel.Controls.Add(_deleteButton);

        Controls.Add(_actionsPanel);
        Controls.Add(_updatedLabel);
        Controls.Add(_titleLabel);
        Controls.Add(_coverPicture);

        _contextMenu = new ContextMenuStrip();
        var renameItem = new ToolStripMenuItem("Rename Notebook");
        renameItem.Click += (_, _) =>
        {
            if (Notebook is not null)
            {
                NotebookRenameRequested?.Invoke(this, Notebook);
            }
        };
        var deleteItem = new ToolStripMenuItem("Delete Notebook");
        deleteItem.Click += (_, _) =>
        {
            if (Notebook is not null)
            {
                NotebookDeleteRequested?.Invoke(this, Notebook);
            }
        };
        _contextMenu.Items.AddRange(new ToolStripItem[]
        {
            renameItem,
            deleteItem
        });

        ContextMenuStrip = _contextMenu;
        _coverPicture.ContextMenuStrip = _contextMenu;
        _titleLabel.ContextMenuStrip = _contextMenu;
        _updatedLabel.ContextMenuStrip = _contextMenu;
        _actionsPanel.ContextMenuStrip = _contextMenu;
        _renameButton.ContextMenuStrip = _contextMenu;
        _deleteButton.ContextMenuStrip = _contextMenu;

        Height = 180;
        Width = 200;
        Margin = new Padding(10);
        Cursor = Cursors.Hand;

        MouseEnter += (_, _) => BackColor = Color.AliceBlue;
        MouseLeave += (_, _) => BackColor = SystemColors.Control;

        AttachClickRelay(_coverPicture);
        AttachClickRelay(_titleLabel);
        AttachClickRelay(_updatedLabel);
    }

    public Notebook? Notebook { get; private set; }

    public event EventHandler<Notebook>? NotebookSelected;
    public event EventHandler<Notebook>? NotebookRenameRequested;
    public event EventHandler<Notebook>? NotebookDeleteRequested;

    public void Bind(Notebook notebook)
    {
        Notebook = notebook;
        _titleLabel.Text = notebook.Name;
        _updatedLabel.Text = $"Updated {notebook.UpdatedAt:g}";

        var updated = false;
        if (notebook.CoverImagePath is { Length: > 0 })
        {
            var normalizedCover = AppServices.Paths.NormalizeToRelative(notebook.CoverImagePath);
            if (!string.Equals(normalizedCover, notebook.CoverImagePath, StringComparison.Ordinal))
            {
                notebook.CoverImagePath = normalizedCover;
                updated = true;
            }

            var resolvedCover = AppServices.Paths.ResolveToAbsolute(notebook.CoverImagePath);
            if (System.IO.File.Exists(resolvedCover))
            {
                _coverPicture.Image?.Dispose();
                _coverPicture.Image = Image.FromFile(resolvedCover);
            }
            else
            {
                _coverPicture.Image?.Dispose();
                _coverPicture.Image = null;
            }
        }
        else
        {
            _coverPicture.Image?.Dispose();
            _coverPicture.Image = null;
        }

        if (updated)
        {
            AppServices.Notebooks.Update(notebook);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (Notebook is not null)
        {
            NotebookSelected?.Invoke(this, Notebook);
        }
    }

    private void AttachClickRelay(Control control)
    {
        control.Click += (_, e) => OnClick(e);
        control.DoubleClick += (_, e) => OnClick(e);
    }

    private void UpdateCover(string? path)
    {
        _coverPicture.Image?.Dispose();
        _coverPicture.Image = ImageLoader.TryLoad(path);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _coverPicture.Image?.Dispose();
        }

        base.Dispose(disposing);
    }
}
