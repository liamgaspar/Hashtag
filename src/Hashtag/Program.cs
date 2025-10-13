using System;
using System.Windows.Forms;
using Hashtag.UI.Forms;

namespace Hashtag;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LibraryForm());
    }
}
