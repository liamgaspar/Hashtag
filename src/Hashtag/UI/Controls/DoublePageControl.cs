using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Hashtag.Domain;

namespace Hashtag.UI.Controls;

public class DoublePageControl : UserControl
{
    private readonly FlowLayoutPanel _panel;
    private readonly List<PageThumb> _thumbs = new();

    public DoublePageControl()
    {
        _panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            WrapContents = true
        };

        Controls.Add(_panel);
    }

    public event EventHandler<Page>? PageSelected;

    public void BindPages(IEnumerable<Page> pages)
    {
        _panel.SuspendLayout();
        _panel.Controls.Clear();
        _thumbs.Clear();

        foreach (var page in pages.OrderBy(p => p.Index))
        {
            var thumb = new PageThumb();
            thumb.Bind(page);
            thumb.PageSelected += (_, p) => PageSelected?.Invoke(this, p);
            _thumbs.Add(thumb);
            _panel.Controls.Add(thumb);
        }

        _panel.ResumeLayout();
    }
}
