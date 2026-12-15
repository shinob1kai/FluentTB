using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
namespace FluentTB.Public;
public partial class LockPage : Page
{
    private readonly DeferredSettingsSave autoSave;
    private bool ready;
    public LockPage()
    {
        InitializeComponent();
        DataContext = App.Settings;
        autoSave = new DeferredSettingsSave(SavePendingChanges);
        Loaded += (_, _) => ready = true;
        IsVisibleChanged += (_, _) => { if (ready && !IsVisible) autoSave.Flush(); };
        Unloaded += (_, _) => { if (ready) autoSave.Flush(); ready = false; };
    }
    private void Settings_SourceUpdated(object sender, DataTransferEventArgs e)
    {
        if (!ready) return;
        autoSave.Queue();
    }
    private bool SavePendingChanges()
    {
        try { App.Settings.Save(); StatusText.Text = App.German ? "Sperrtasten-Einstellungen gespeichert" : "Lock-key settings saved"; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = ex.Message;
            MessageBox.Show(ex.Message, "FluentTB", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
        return true;
    }
}
