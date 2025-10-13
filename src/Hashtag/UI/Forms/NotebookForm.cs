using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Hashtag.Domain;
using Hashtag.Utils;
using Hashtag.UI.Controls;

namespace Hashtag.UI.Forms;

public class NotebookForm : Form
{
    private readonly Guid _notebookId;
    private readonly DoublePageControl _pageControl;
    private readonly Button _addPageButton;
    private readonly Button _exportButton;
    private Notebook? _notebook;
    private List<Page> _pages = new();

    public NotebookForm(Guid notebookId)
    {
        _notebookId = notebookId;
        Text = "Notebook";
        Width = 960;
        Height = 640;
        StartPosition = FormStartPosition.CenterParent;

        _pageControl = new DoublePageControl
        {
            Dock = DockStyle.Fill
        };
        _pageControl.PageSelected += (_, page) => OpenPage(page);

        _addPageButton = new Button
        {
            Text = "Add Page",
            AutoSize = true
        };
        _addPageButton.Click += (_, _) => AddPage();

        _exportButton = new Button
        {
            Text = "Export ZIP",
            AutoSize = true
        };
        _exportButton.Click += (_, _) => ExportNotebook();

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(8)
        };
        toolbar.Controls.AddRange(new Control[] { _addPageButton, _exportButton });

        Controls.Add(_pageControl);
        Controls.Add(toolbar);

        Load += (_, _) => LoadNotebook();
    }

    private void LoadNotebook()
    {
        _notebook = AppServices.Notebooks.Get(_notebookId);
        if (_notebook is null)
        {
            MessageBox.Show(this, "Notebook not found", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
            return;
        }

        Text = _notebook.Name;
        _pages = AppServices.Pages.GetByNotebook(_notebookId).ToList();
        _pageControl.BindPages(_pages);
    }

    private void AddPage()
    {
        var page = new Page
        {
            NotebookId = _notebookId,
            Title = $"Page {_pages.Count + 1}",
            Index = _pages.Count
        };

        AppServices.Pages.Add(page);
        _notebook?.AddPage(page);
        if (_notebook is not null)
        {
            AppServices.Notebooks.Update(_notebook);
        }

        LoadNotebook();
        OpenPage(page);
    }

    private void ExportNotebook()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "Notebook ZIP|*.zip",
            FileName = ($"{_notebook?.Name ?? "notebook"}.zip").Replace(' ', '_')
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            AppServices.Zip.ExportNotebook(_notebookId, dialog.FileName);
            MessageBox.Show(this, "Export completed", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void OpenPage(Page page)
    {
        using var board = new BoardForm(page.Id);
        board.ShowDialog(this);
        LoadNotebook();
    }
}
