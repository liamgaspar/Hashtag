using System;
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
}
