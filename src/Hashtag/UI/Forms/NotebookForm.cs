using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Hashtag.Domain;
using Hashtag.UI.Controls;
using Hashtag.Utils;

namespace Hashtag.UI.Forms;

public class NotebookForm : Form
{
    private enum PageCreationMode
    {
        Spread,
        TwoSingles
    }

    private readonly Guid _notebookId;
    private Notebook? _notebook;
    private List<Page> _pages = new();
    private List<Page> _filteredPages = new();
    private List<PageSlot> _slots = new();
    private readonly DoublePageControl _doublePageControl;
    private readonly FlowLayoutPanel _timelinePanel;
    private readonly TextBox _searchBox;
    private readonly Label _titleLabel;
    private readonly Label _pageIndicator;
    private readonly Button _prevButton;
    private readonly Button _nextButton;
    private readonly ContextMenuStrip _newPageMenu;
    private readonly Button _newPageButton;
    private readonly Button _exportButton;
    private readonly Button _backButton;
    private readonly Panel _loadingOverlay;
    private int _currentSlotIndex;
    private readonly List<PageThumb> _timelineThumbs = new();
    private static PageCreationMode _lastCreationMode = PageCreationMode.Spread;

    public NotebookForm(Guid notebookId)
    {
        _notebookId = notebookId;
        Width = 1200;
        Height = 820;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Notebook";
        Font = Theme.BodyFont;
        KeyPreview = true;
        BackColor = Theme.Background;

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

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 64,
            ColumnCount = 6,
            Padding = new Padding(16, 12, 16, 12),
            BackColor = Theme.BackgroundAlt
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _backButton = new Button
        {
            Text = "← Library",
            AutoSize = true,
            FlatStyle = FlatStyle.Flat
        };
        _backButton.FlatAppearance.BorderSize = 0;
        _backButton.Click += (_, _) => Close();
        Theme.ApplyButtonStyle(_backButton);

        _titleLabel = new Label
        {
            Text = "Notebook",
            AutoSize = true,
            Font = Theme.TitleFont,
            ForeColor = Theme.TextPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0)
        };

        _searchBox = new TextBox
        {
            Width = 200,
            PlaceholderText = "Search pages...",
            Font = Theme.BodyFont,
            BorderStyle = BorderStyle.FixedSingle
        };
        _searchBox.TextChanged += (_, _) => ApplySearchFilter();

        _newPageButton = new Button
        {
            Text = "New Page",
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 8)
        };
        Theme.ApplyButtonStyle(_newPageButton, isPrimary: true);
        _newPageButton.Click += (_, _) => ShowNewPageMenu(_newPageButton);

        _exportButton = new Button
        {
            Text = "Export ZIP",
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 8)
        };
        Theme.ApplyButtonStyle(_exportButton);
        _exportButton.Click += async (_, _) => await ExportNotebookAsync();

        header.Controls.Add(_backButton, 0, 0);
        header.Controls.Add(_titleLabel, 1, 0);
        header.Controls.Add(_searchBox, 2, 0);
        header.Controls.Add(new Panel { Dock = DockStyle.Fill }, 3, 0);
        header.Controls.Add(_newPageButton, 4, 0);
        header.Controls.Add(_exportButton, 5, 0);

        _doublePageControl = new DoublePageControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0)
        };
        _doublePageControl.PageActivated += (_, page) => OpenPage(page);
        _doublePageControl.WheelScrolled += (_, delta) => HandleWheel(delta);

        _timelinePanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            AutoScroll = true,
            Padding = new Padding(16),
            WrapContents = false,
            BackColor = Theme.BackgroundPanel
        };

        var navigationPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            Padding = new Padding(16, 0, 16, 16),
            BackColor = Theme.BackgroundPanel
        };

        _prevButton = new Button
        {
            Text = "◀ Previous",
            AutoSize = true
        };
        Theme.ApplyButtonStyle(_prevButton);
        _prevButton.Click += (_, _) => GoToPreviousSlot();

        _pageIndicator = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleCenter,
            Padding = new Padding(12, 6, 12, 6),
            ForeColor = Theme.TextSecondary,
            Font = Theme.BodyFont
        };

        _nextButton = new Button
        {
            Text = "Next ▶",
            AutoSize = true
        };
        Theme.ApplyButtonStyle(_nextButton);
        _nextButton.Click += (_, _) => GoToNextSlot();

        navigationPanel.Controls.Add(_prevButton);
        navigationPanel.Controls.Add(_pageIndicator);
        navigationPanel.Controls.Add(_nextButton);

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 180,
            RowCount = 2,
            ColumnCount = 1,
            BackColor = Theme.BackgroundPanel
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 70f));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 30f));
        footer.Controls.Add(_timelinePanel, 0, 0);
        footer.Controls.Add(navigationPanel, 0, 1);

        Controls.Add(_loadingOverlay);
        Controls.Add(_doublePageControl);
        Controls.Add(footer);
        Controls.Add(header);
        _loadingOverlay.BringToFront();

        _newPageMenu = new ContextMenuStrip
        {
            ShowImageMargin = false
        };
        var spreadItem = new ToolStripMenuItem("Create Spread (double page)") { Tag = PageCreationMode.Spread };
        spreadItem.Click += async (_, _) => await CreateSpreadPageAsync();
        var singlesItem = new ToolStripMenuItem("Create Two Singles") { Tag = PageCreationMode.TwoSingles };
        singlesItem.Click += async (_, _) => await CreateSinglePairAsync();
        _newPageMenu.Items.Add(spreadItem);
        _newPageMenu.Items.Add(singlesItem);

        UpdateNewPageButtonLabel();
        UpdateNavButtonState(_prevButton);
        UpdateNavButtonState(_nextButton);

        Load += async (_, _) => await LoadNotebookAsync();
        Shown += (_, _) => _doublePageControl.Focus();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Left)
        {
            GoToPreviousSlot();
            return true;
        }

        if (keyData == Keys.Right)
        {
            GoToNextSlot();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void ShowNewPageMenu(Control anchor)
    {
        foreach (var item in _newPageMenu.Items.OfType<ToolStripMenuItem>())
        {
            if (item.Tag is PageCreationMode mode)
            {
                item.Checked = mode == _lastCreationMode;
                item.Font = new Font(item.Font, mode == _lastCreationMode ? FontStyle.Bold : FontStyle.Regular);
            }
        }

        var location = anchor.PointToScreen(new Point(0, anchor.Height));
        _newPageMenu.Show(location);
    }

    private void UpdateNewPageButtonLabel()
    {
        var label = _lastCreationMode == PageCreationMode.Spread ? "Spread" : "Two Singles";
        _newPageButton.Text = $"New Page · {label}";
    }

    private void ApplySearchFilter()
    {
        var query = _searchBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            _filteredPages = new List<Page>(_pages);
        }
        else
        {
            _filteredPages = _pages
                .Where(p =>
                    (!string.IsNullOrWhiteSpace(p.Title) && p.Title.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                    p.Index.ToString().Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    p.Layout.ToString().Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        PopulateTimeline(_filteredPages);

        if (_slots.Count > 0 && _currentSlotIndex < _slots.Count)
        {
            UpdateTimelineHighlight(_slots[_currentSlotIndex]);
        }
    }

    private void ShowLoading(bool show)
    {
        _loadingOverlay.Visible = show;
        _loadingOverlay.BringToFront();
    }

    private async Task LoadNotebookAsync(Guid? focusPageId = null)
    {
        ShowLoading(true);
        try
        {
            _notebook = await AppServices.Notebooks.GetAsync(_notebookId);
            if (_notebook is null)
            {
                MessageBox.Show(this, "Notebook not found", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
                return;
            }

            Text = _notebook.Name;
            _titleLabel.Text = _notebook.Name;

            var pages = await AppServices.Pages.GetByNotebookAsync(_notebookId);
            _pages = pages.OrderBy(p => p.Index).ToList();
            _slots = BuildSlots(_pages);

            ApplySearchFilter();

            if (focusPageId is Guid pageId)
            {
                var slotIndex = FindSlotIndex(pageId);
                if (slotIndex >= 0)
                {
                    _currentSlotIndex = slotIndex;
                }
            }

            if (_currentSlotIndex >= _slots.Count)
            {
                _currentSlotIndex = Math.Max(0, _slots.Count - 1);
            }

            DisplayCurrentSlot();
        }
        finally
        {
            ShowLoading(false);
        }
    }

    private static List<PageSlot> BuildSlots(IEnumerable<Page> pages)
    {
        var ordered = pages.OrderBy(p => p.Index).ToList();
        var slots = new List<PageSlot>();
        Page? pendingSingle = null;

        foreach (var page in ordered)
        {
            if (page.Layout == PageLayout.Spread)
            {
                if (pendingSingle is not null)
                {
                    slots.Add(new PageSlot(pendingSingle, null, false));
                    pendingSingle = null;
                }

                slots.Add(new PageSlot(page, null, true));
            }
            else
            {
                if (pendingSingle is null)
                {
                    pendingSingle = page;
                }
                else
                {
                    slots.Add(new PageSlot(pendingSingle, page, false));
                    pendingSingle = null;
                }
            }
        }

        if (pendingSingle is not null)
        {
            slots.Add(new PageSlot(pendingSingle, null, false));
        }

        return slots;
    }

    private void PopulateTimeline(IEnumerable<Page> pages)
    {
        _timelinePanel.SuspendLayout();

        var oldThumbs = _timelineThumbs.ToArray();
        _timelinePanel.Controls.Clear();

        foreach (var thumb in oldThumbs)
        {
            thumb.Dispose();
        }

        _timelineThumbs.Clear();

        foreach (var page in pages)
        {
            var thumb = new PageThumb();
            thumb.Bind(page);
            thumb.PageSelected += (_, p) => FocusPage(p);
            thumb.DoubleClick += (_, _) =>
            {
                FocusPage(page);
                OpenPage(page);
            };
            _timelineThumbs.Add(thumb);
            _timelinePanel.Controls.Add(thumb);
        }

        _timelinePanel.ResumeLayout();
    }

    private void DisplayCurrentSlot()
    {
        if (_slots.Count == 0)
        {
            _doublePageControl.ShowPages(null, null, false);
            _pageIndicator.Text = "No pages yet";
            _prevButton.Enabled = false;
            _nextButton.Enabled = false;
            return;
        }

        _currentSlotIndex = Math.Clamp(_currentSlotIndex, 0, _slots.Count - 1);
        var slot = _slots[_currentSlotIndex];

        if (slot.IsSpread && slot.Left is not null)
        {
            _doublePageControl.ShowPages(slot.Left, null, true);
            _pageIndicator.Text = $"Spread {slot.Left.Index + 1} of {_pages.Count}";
        }
        else
        {
            _doublePageControl.ShowPages(slot.Left, slot.Right, false);
            var leftIndex = slot.Left?.Index ?? slot.Right?.Index ?? 0;
            _pageIndicator.Text = $"Pages {leftIndex + 1} – {(slot.Right is null ? leftIndex + 1 : slot.Right.Index + 1)} of {_pages.Count}";
        }

        _prevButton.Enabled = _currentSlotIndex > 0;
        _nextButton.Enabled = _currentSlotIndex < _slots.Count - 1;

        UpdateTimelineHighlight(slot);
    }

    private void UpdateTimelineHighlight(PageSlot slot)
    {
        PageThumb? activeThumb = null;
        foreach (var thumb in _timelineThumbs)
        {
            var isActive = (slot.Left is not null && thumb.Page?.Id == slot.Left.Id) ||
                           (slot.Right is not null && thumb.Page?.Id == slot.Right.Id);
            thumb.SetActive(isActive);
            if (isActive && activeThumb is null)
            {
                activeThumb = thumb;
            }
        }

        if (activeThumb is not null)
        {
            _timelinePanel.ScrollControlIntoView(activeThumb);
        }
    }

    private static void UpdateNavButtonState(Button button)
    {
        if (button.Enabled)
        {
            button.BackColor = Theme.Primary;
            button.ForeColor = Theme.TextOnPrimary;
        }
        else
        {
            button.BackColor = Theme.Border;
            button.ForeColor = Theme.TextMuted;
        }
    }

    private void FocusPage(Page page)
    {
        var slotIndex = FindSlotIndex(page.Id);
        if (slotIndex >= 0)
        {
            _currentSlotIndex = slotIndex;
            DisplayCurrentSlot();
        }
    }

    private int FindSlotIndex(Guid pageId)
    {
        for (var i = 0; i < _slots.Count; i++)
        {
            if ((_slots[i].Left?.Id == pageId) || (_slots[i].Right?.Id == pageId))
            {
                return i;
            }
        }

        return -1;
    }

    private void HandleWheel(int delta)
    {
        if (delta > 0)
        {
            GoToPreviousSlot();
        }
        else if (delta < 0)
        {
            GoToNextSlot();
        }
    }

    private void GoToPreviousSlot()
    {
        if (_currentSlotIndex <= 0)
        {
            return;
        }

        _currentSlotIndex--;
        DisplayCurrentSlot();
    }

    private void GoToNextSlot()
    {
        if (_currentSlotIndex >= _slots.Count - 1)
        {
            return;
        }

        _currentSlotIndex++;
        DisplayCurrentSlot();
    }

    private async Task CreateSpreadPageAsync()
    {
        var page = new Page
        {
            NotebookId = _notebookId,
            Title = $"Spread {_pages.Count + 1}",
            Index = _pages.Count,
            Layout = PageLayout.Spread,
            Document = new CanvasDocument
            {
                Settings = new CanvasSettings
                {
                    CanvasWidth = 3840,
                    CanvasHeight = 1080,
                    SnapToGrid = true,
                    GridSize = 20,
                    ShowAlignmentGuides = true
                }
            }
        };

        _lastCreationMode = PageCreationMode.Spread;
        UpdateNewPageButtonLabel();
        await PersistNewPagesAsync(page);
    }

    private async Task CreateSinglePairAsync()
    {
        var leftIndex = _pages.Count;
        var left = new Page
        {
            NotebookId = _notebookId,
            Title = $"Page {leftIndex + 1}",
            Index = leftIndex,
            Layout = PageLayout.Single,
            Document = new CanvasDocument
            {
                Settings = new CanvasSettings
                {
                    CanvasWidth = 1920,
                    CanvasHeight = 1080,
                    SnapToGrid = true,
                    GridSize = 20,
                    ShowAlignmentGuides = true
                }
            }
        };

        var right = new Page
        {
            NotebookId = _notebookId,
            Title = $"Page {leftIndex + 2}",
            Index = leftIndex + 1,
            Layout = PageLayout.Single,
            Document = new CanvasDocument
            {
                Settings = new CanvasSettings
                {
                    CanvasWidth = 1920,
                    CanvasHeight = 1080,
                    SnapToGrid = true,
                    GridSize = 20,
                    ShowAlignmentGuides = true
                }
            }
        };

        _lastCreationMode = PageCreationMode.TwoSingles;
        UpdateNewPageButtonLabel();
        await PersistNewPagesAsync(left, right);
    }

    private async Task PersistNewPagesAsync(params Page[] pages)
    {
        ShowLoading(true);
        try
        {
            foreach (var page in pages)
            {
                await AppServices.Pages.AddAsync(page);
                _notebook?.AddPage(page);
            }

            if (_notebook is not null)
            {
                await AppServices.Notebooks.UpdateAsync(_notebook);
            }

            var focusPage = pages.LastOrDefault();
            await LoadNotebookAsync(focusPage?.Id);
        }
        finally
        {
            ShowLoading(false);
        }
    }

    private void OpenPage(Page page)
    {
        using var board = new BoardForm(page.Id);
        board.ShowDialog(this);
        _ = LoadNotebookAsync(page.Id);
    }

    private async Task ExportNotebookAsync()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "Notebook ZIP|*.zip",
            FileName = ($"{_notebook?.Name ?? "notebook"}.zip").Replace(' ', '_')
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            ShowLoading(true);
            try
            {
                await AppServices.Zip.ExportNotebookAsync(_notebookId, dialog.FileName);
                MessageBox.Show(this, "Export completed", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            finally
            {
                ShowLoading(false);
            }
        }
    }

    private readonly record struct PageSlot(Page? Left, Page? Right, bool IsSpread);
}
