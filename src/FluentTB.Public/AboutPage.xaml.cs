using System.Windows.Controls;

namespace FluentTB.Public;

public partial class AboutPage : Page
{
    public AboutPage()
    {
        InitializeComponent();
        VersionText.Text = "v" + Release.AppRelease.Version;
    }
}
