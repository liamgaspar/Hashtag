using System.Windows.Forms;

namespace Hashtag.UI.Forms;

public class MainForm : Form
{
    public MainForm()
    {
        Text = "Hashtag";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new System.Drawing.Size(640, 480);
    }
}
