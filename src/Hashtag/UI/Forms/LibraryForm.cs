using System;
using System.Drawing;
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

    public LibraryForm()
    {
        Text = "Notebook Library";
        Width = 1024;
        Height = 720;
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(10),
            FlowDirection = FlowDirection.LeftToRight
        };

        _newNotebookButton = new Button
        {
            Text = "New Notebook",
            AutoSize = true
        };
        _newNotebookButton.Click += (_, _) => CreateNotebook();

        _importButton = new Button
        {
            Text = "Import ZIP",
            AutoSize = true
        };
        _importButton.Click += (_, _) => ImportNotebook();

        toolbar.Controls.AddRange(new Control[]
        {
            _newNotebookButton,
            _importButton
        });

        _libraryPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(10)
        };

        Controls.Add(_libraryPanel);
        Controls.Add(toolbar);

        Load += (_, _) => RefreshLibrary();
    }

    private void RefreshLibrary()
    {
        _libraryPanel.SuspendLayout();
        _libraryPanel.Controls.Clear();

        foreach (var notebook in AppServices.Notebooks.GetAll())
        {
            var card = new NotebookCard();
            card.Bind(notebook);
            card.NotebookSelected += (_, n) => OpenNotebook(n);
            card.NotebookRenameRequested += (_, n) => RenameNotebook(n);
            card.NotebookDeleteRequested += (_, n) => DeleteNotebook(n);
            _libraryPanel.Controls.Add(card);
        }

        _libraryPanel.ResumeLayout();
    }

    private void CreateNotebook()
    {
        var notebook = new Notebook
        {
            Name = "Untitled Notebook",
            Description = ""
        };

        AppServices.Notebooks.Add(notebook);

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

        AppServices.Pages.Add(firstPage);
        notebook.AddPage(firstPage);
        AppServices.Notebooks.Update(notebook);

        RefreshLibrary();
        OpenNotebook(notebook);
    }

    private void ImportNotebook()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Notebook ZIP|*.zip"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            var id = AppServices.Zip.ImportNotebook(dialog.FileName);
            var notebook = AppServices.Notebooks.Get(id);
            if (notebook is not null)
            {
                RefreshLibrary();
                OpenNotebook(notebook);
            }
        }
    }

    private void OpenNotebook(Notebook notebook)
    {
        using var form = new NotebookForm(notebook.Id);
        form.ShowDialog(this);
        RefreshLibrary();
    }

    private void RenameNotebook(Notebook notebook)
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
                AppServices.Notebooks.Update(notebook);
                RefreshLibrary();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Rename Notebook", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteNotebook(Notebook notebook)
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

        try
        {
            foreach (var pageId in notebook.PageIds)
            {
                AppServices.Pages.Delete(pageId);
            }

            AppServices.Notebooks.Delete(notebook.Id);
            RefreshLibrary();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Delete Notebook", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            ClientSize = new Size(400, 150)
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
            AutoSize = true
        };

        var input = new TextBox
        {
            Dock = DockStyle.Top,
            Text = defaultValue,
            Margin = new Padding(0, 8, 0, 8)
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
            AutoSize = true
        };

        var cancelButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            AutoSize = true
        };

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
