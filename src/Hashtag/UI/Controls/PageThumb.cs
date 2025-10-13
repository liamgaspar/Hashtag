using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Hashtag.Domain;

namespace Hashtag.UI.Controls;

public class PageThumb : UserControl
{
    private readonly PictureBox _preview;
    private readonly Label _title;

    public PageThumb()
    {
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
            Height = 28
        };

        Controls.Add(_preview);
        Controls.Add(_title);

        Height = 160;
        Width = 140;
        Margin = new Padding(6);
        Cursor = Cursors.Hand;
    }

    public Page? Page { get; private set; }

    public event EventHandler<Page>? PageSelected;

    public void Bind(Page page)
    {
        Page = page;
        _title.Text = $"{page.Index + 1}. {page.Title}";

        if (page.ThumbnailPath is { } thumb && File.Exists(thumb))
        {
            _preview.Image?.Dispose();
            _preview.Image = Image.FromFile(thumb);
        }
        else
        {
            _preview.Image = null;
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (Page is not null)
        {
            PageSelected?.Invoke(this, Page);
        }
    }
}
