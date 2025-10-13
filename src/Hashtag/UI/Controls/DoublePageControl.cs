using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Hashtag.Domain;
using Hashtag.Utils;

namespace Hashtag.UI.Controls;

public class DoublePageControl : UserControl
{
    private readonly TableLayoutPanel _layout;
    private readonly Panel _leftPanel;
    private readonly Panel _rightPanel;
    private readonly PictureBox _leftPreview;
    private readonly PictureBox _rightPreview;
    private readonly Label _leftTitle;
    private readonly Label _rightTitle;
    private Page? _leftPage;
    private Page? _rightPage;

    public DoublePageControl()
    {
        DoubleBuffered = true;
        TabStop = true;
        BackColor = Color.White;

        _layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(24),
            BackColor = Color.White
        };
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        _leftPanel = CreatePagePanel(out _leftPreview, out _leftTitle, "Left page");
        _rightPanel = CreatePagePanel(out _rightPreview, out _rightTitle, "Right page");

        _layout.Controls.Add(_leftPanel, 0, 0);
        _layout.Controls.Add(_rightPanel, 1, 0);

        Controls.Add(_layout);

        SetStyle(ControlStyles.Selectable, true);
    }

    public event EventHandler<Page>? PageActivated;

    public event EventHandler<int>? WheelScrolled;

    public void ShowPages(Page? left, Page? right, bool isSpread)
    {
        _leftPage = left;
        _rightPage = right;

        _layout.SuspendLayout();
        ConfigurePanel(_leftPanel, _leftPreview, _leftTitle, _leftPage, isSpread ? "Spread" : "Left page");

        if (isSpread)
        {
            _layout.SetColumnSpan(_leftPanel, 2);
            _rightPanel.Visible = false;
            ConfigurePanel(_rightPanel, _rightPreview, _rightTitle, null, string.Empty);
        }
        else
        {
            _layout.SetColumnSpan(_leftPanel, 1);
            _rightPanel.Visible = true;
            ConfigurePanel(_rightPanel, _rightPreview, _rightTitle, _rightPage, "Right page");
        }

        _layout.ResumeLayout();
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        WheelScrolled?.Invoke(this, e.Delta);
    }

    private Panel CreatePagePanel(out PictureBox preview, out Label title, string accessibleName)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(12),
            Padding = new Padding(16),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            AccessibleName = accessibleName,
            Cursor = Cursors.Hand
        };

        title = new Label
        {
            Dock = DockStyle.Top,
            Height = 32,
            Font = new Font("Times New Roman", 16f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand
        };

        preview = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.White,
            Cursor = Cursors.Hand
        };

        panel.Controls.Add(preview);
        panel.Controls.Add(title);

        void Attach(Control control)
        {
            control.DoubleClick += (_, _) => ActivatePage(panel);
            control.Click += (_, _) => ActivatePage(panel);
            control.MouseWheel += (_, e) => WheelScrolled?.Invoke(this, e.Delta);
        }

        Attach(panel);
        Attach(preview);
        Attach(title);

        return panel;
    }

    private void ConfigurePanel(Panel panel, PictureBox preview, Label title, Page? page, string slotTitle)
    {
        panel.Tag = page;

        if (page is not null)
        {
            var name = string.IsNullOrWhiteSpace(page.Title) ? $"Page {page.Index + 1}" : page.Title;
            title.Text = page.Layout == PageLayout.Spread
                ? $"Spread {page.Index + 1} · {name}"
                : $"Page {page.Index + 1} · {name}";
            title.AccessibleDescription = $"Page {page.Index + 1}, {page.Layout}";

            var updated = false;
            if (page.ThumbnailPath is { Length: > 0 })
            {
                var normalizedThumb = AppServices.Paths.NormalizeToRelative(page.ThumbnailPath);
                if (!string.Equals(normalizedThumb, page.ThumbnailPath, StringComparison.Ordinal))
                {
                    page.ThumbnailPath = normalizedThumb;
                    updated = true;
                }

                var resolvedThumb = AppServices.Paths.ResolveToAbsolute(page.ThumbnailPath);
                if (File.Exists(resolvedThumb))
                {
                    preview.Image?.Dispose();
                    preview.Image = Image.FromFile(resolvedThumb);
                }
                else
                {
                    preview.Image?.Dispose();
                    preview.Image = null;
                }
            }
            else
            {
                preview.Image?.Dispose();
                preview.Image = null;
            }

            if (updated)
            {
                AppServices.Pages.Update(page);
            }
        }
        else
        {
            preview.Image?.Dispose();
            title.Text = string.IsNullOrWhiteSpace(slotTitle) ? "Empty" : slotTitle;
            title.AccessibleDescription = "Empty page slot";
            preview.Image = null;
        }
    }

    private void ActivatePage(Panel panel)
    {
        if (panel.Tag is Page page)
        {
            PageActivated?.Invoke(this, page);
        }
    }

    private static void UpdatePreview(PictureBox preview, string? path)
    {
        preview.Image?.Dispose();
        var image = ImageLoader.TryLoad(path);
        preview.Image = image;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _leftPreview.Image?.Dispose();
            _rightPreview.Image?.Dispose();
        }
        else
        {
            _layout.SetColumnSpan(_leftPanel, 1);
            _rightPanel.Visible = true;
            ConfigurePanel(_rightPanel, _rightPreview, _rightTitle, _rightPage, "Right page");
        }

        _layout.ResumeLayout();
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        WheelScrolled?.Invoke(this, e.Delta);
    }

        base.Dispose(disposing);
    }
}
