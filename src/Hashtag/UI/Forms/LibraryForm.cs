using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Hashtag.Domain;
using Hashtag.Utils;
using Hashtag.UI.Controls;

namespace Hashtag.UI.Forms;

public class LibraryForm : Form
{
    private readonly FlowLayoutPanel _libraryPanel;
    private readonly Button _newNotebookButton;
    private readonly Button _importButton;
    private readonly Panel _loadingOverlay;

    public LibraryForm()
    {
        Text = "Notebook Library";
        Width = 1024;
        Height = 720;
        StartPosition = FormStartPosition.CenterScreen;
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
            Text = "Loading...",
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

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = Theme.ToolbarHeight,
            Padding = new Padding(10),
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Theme.ToolbarBackground
        };

        _newNotebookButton = new Button
        {
            Text = "New Notebook",
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 8)
        };
        Theme.ApplyButtonStyle(_newNotebookButton, isPrimary: true);
        _newNotebookButton.Click += async (_, _) => await CreateNotebookAsync();

        _importButton = new Button
        {
            Text = "Import ZIP",
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 8)
        };
        Theme.ApplyButtonStyle(_importButton);
        _importButton.Click += async (_, _) => await ImportNotebookAsync();

        toolbar.Controls.AddRange(new Control[]
        {
            _newNotebookButton,
            _importButton
        });

        _libraryPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(10),
            BackColor = Theme.Background
        };

        Controls.Add(_loadingOverlay);
        Controls.Add(_libraryPanel);
        Controls.Add(toolbar);
        _loadingOverlay.BringToFront();

        Load += async (_, _) => await RefreshLibraryAsync();
    }

    private void ShowLoading(bool show)
    {
        _loadingOverlay.Visible = show;
        _loadingOverlay.BringToFront();
    }

    private async Task RefreshLibraryAsync()
    {
        ShowLoading(true);
        try
        {
            _libraryPanel.SuspendLayout();
            _libraryPanel.Controls.Clear();

            var notebooks = await AppServices.Notebooks.GetAllAsync();
            foreach (var notebook in notebooks)
            {
                var card = new NotebookCard();
                card.Bind(notebook);
                card.NotebookSelected += (_, n) => OpenNotebook(n);
                card.NotebookRenameRequested += async (_, n) => await RenameNotebookAsync(n);
                card.NotebookDeleteRequested += async (_, n) => await DeleteNotebookAsync(n);
                _libraryPanel.Controls.Add(card);
            }

            _libraryPanel.ResumeLayout();
        }
        finally
        {
            ShowLoading(false);
        }
    }

    private async Task CreateNotebookAsync()
    {
        ShowLoading(true);
        try
        {
            var notebook = new Notebook
            {
                Name = "Untitled Notebook",
                Description = ""
            };

            await AppServices.Notebooks.AddAsync(notebook);

            var firstPage = new Page
            {
                NotebookId = notebook.Id,
                Title = "Cover",
                Index = 0,
                Layout = PageLayout.Spread,
                Document = new CanvasDocument
                {
                    Settings = new CanvasSettings
                    {
                        CanvasWidth = 3840,
                        CanvasHeight = 1080
                    }
                }
            };

            await AppServices.Pages.AddAsync(firstPage);
            notebook.AddPage(firstPage);
            await AppServices.Notebooks.UpdateAsync(notebook);

            await RefreshLibraryAsync();
            OpenNotebook(notebook);
        }
        finally
        {
            ShowLoading(false);
        }
    }

    private async Task ImportNotebookAsync()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Notebook ZIP|*.zip"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            ShowLoading(true);
            try
            {
                var id = await AppServices.Zip.ImportNotebookAsync(dialog.FileName);
                var notebook = await AppServices.Notebooks.GetAsync(id);
                if (notebook is not null)
                {
                    await RefreshLibraryAsync();
                    OpenNotebook(notebook);
                }
            }
            finally
            {
                ShowLoading(false);
            }
        }
    }

    private void OpenNotebook(Notebook notebook)
    {
        using var form = new NotebookForm(notebook.Id);
        form.ShowDialog(this);
        _ = RefreshLibraryAsync();
    }

    private async Task RenameNotebookAsync(Notebook notebook)
    {
        var newName = PromptForText("Rename Notebook", "Notebook name:", notebook.Name, "Rename");
        if (newName is null)
        {
            return;
        }

        try
        {
            var trimmedName = newName.Trim();
            if (!string.Equals(trimmedName, notebook.Name, StringComparison.Ordinal))
            {
                notebook.Rename(trimmedName);
                await AppServices.Notebooks.UpdateAsync(notebook);
                await RefreshLibraryAsync();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Rename Notebook", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task DeleteNotebookAsync(Notebook notebook)
    {
        var confirm = MessageBox.Show(
            this,
            $"Delete '{notebook.Name}' and all of its pages? This action cannot be undone.",
            "Delete Notebook",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        ShowLoading(true);
        try
        {
            foreach (var pageId in notebook.PageIds)
            {
                await AppServices.Pages.DeleteAsync(pageId);
            }

            await AppServices.Notebooks.DeleteAsync(notebook.Id);
            await RefreshLibraryAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Delete Notebook", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            ShowLoading(false);
        }
    }

    private string? PromptForText(string title, string prompt, string defaultValue, string confirmText)
    {
        using var dialog = new Form
        {
            Text = title,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(400, 150),
            BackColor = Theme.BackgroundAlt,
            Font = Theme.BodyFont
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var promptLabel = new Label
        {
            Text = prompt,
            Dock = DockStyle.Fill,
            AutoSize = true,
            ForeColor = Theme.TextPrimary
        };

        var input = new TextBox
        {
            Dock = DockStyle.Top,
            Text = defaultValue,
            Margin = new Padding(0, 8, 0, 8),
            Font = Theme.BodyFont
        };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true
        };

        var confirmButton = new Button
        {
            Text = confirmText,
            DialogResult = DialogResult.OK,
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6)
        };
        Theme.ApplyButtonStyle(confirmButton, isPrimary: true);

        var cancelButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6)
        };
        Theme.ApplyButtonStyle(cancelButton);

        buttons.Controls.Add(confirmButton);
        buttons.Controls.Add(cancelButton);

        layout.Controls.Add(promptLabel, 0, 0);
        layout.Controls.Add(input, 0, 1);
        layout.Controls.Add(buttons, 0, 2);

        dialog.Controls.Add(layout);
        dialog.AcceptButton = confirmButton;
        dialog.CancelButton = cancelButton;

        input.SelectAll();

        return dialog.ShowDialog(this) == DialogResult.OK ? input.Text : null;
    }
}
