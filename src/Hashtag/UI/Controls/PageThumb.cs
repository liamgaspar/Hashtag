using System;
using System.Drawing;
using System.Windows.Forms;
using Hashtag.Domain;
using Hashtag.Utils;

namespace Hashtag.UI.Controls;

public class PageThumb : UserControl
{
    private readonly PictureBox _preview;
    private readonly Label _title;
    private readonly Label _layoutLabel;
    private bool _isActive;

    public PageThumb()
    {
        DoubleBuffered = true;

        _preview = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.White
        };

        _title = new Label
        {
            Dock = DockStyle.Bottom,
            TextAlign = ContentAlignment.MiddleCenter,
            Height = 28,
            Font = new Font("Times New Roman", 12f, FontStyle.Regular)
        };

        _layoutLabel = new Label
        {
            Dock = DockStyle.Top,
            TextAlign = ContentAlignment.MiddleCenter,
            Height = 20,
            ForeColor = Color.DimGray
        };

        _layoutLabel = new Label
        {
            Dock = DockStyle.Top,
            TextAlign = ContentAlignment.MiddleCenter,
            Height = 20,
            ForeColor = Color.DimGray
        };

        Controls.Add(_preview);
        Controls.Add(_layoutLabel);
        Controls.Add(_title);

        Height = 160;
        Width = 140;
        Margin = new Padding(6);
        Cursor = Cursors.Hand;
        BackColor = Color.White;

        AttachClickRelay(this);
        AttachClickRelay(_preview);
        AttachClickRelay(_title);
        AttachClickRelay(_layoutLabel);
    }

    public Page? Page { get; private set; }

    public event EventHandler<Page>? PageSelected;

    public void Bind(Page page)
    {
        Page = page;
        _title.Text = $"{page.Index + 1}. {page.Title}";
        _layoutLabel.Text = page.Layout == PageLayout.Spread ? "Spread" : "Single";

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
                _preview.Image?.Dispose();
                _preview.Image = Image.FromFile(resolvedThumb);
            }
            else
            {
                _preview.Image?.Dispose();
                _preview.Image = null;
            }
        }
        else
        {
            _preview.Image?.Dispose();
            _preview.Image = null;
        }

        if (updated)
        {
            AppServices.Pages.Update(page);
        }

        UpdateVisualState();
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (Page is not null)
        {
            PageSelected?.Invoke(this, Page);
        }
    }

    public void SetActive(bool isActive)
    {
        _isActive = isActive;
        UpdateVisualState();
    }

    private void UpdateVisualState()
    {
        BackColor = _isActive ? Color.FromArgb(235, 243, 255) : Color.White;
        BorderStyle = _isActive ? BorderStyle.FixedSingle : BorderStyle.None;
    }

    private void AttachClickRelay(Control control)
    {
        control.Click += (_, e) => OnClick(e);
        control.DoubleClick += (_, e) => OnClick(e);
    }

    private void UpdatePreview(string? path)
    {
        _preview.Image?.Dispose();
        _preview.Image = ImageLoader.TryLoad(path);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _preview.Image?.Dispose();
        }

        base.Dispose(disposing);
    }
}
