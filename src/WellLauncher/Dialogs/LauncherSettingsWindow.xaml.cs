using System.Windows;
using WellLauncher.Core.Settings;

namespace WellLauncher.Dialogs;

public partial class LauncherSettingsWindow : Window
{
    public LauncherSettingsWindow(LauncherSettings settings)
    {
        InitializeComponent();
        ExitProtection.IsChecked = settings.ExitProtectionEnabled;
        QuickStopProtection.IsChecked = settings.QuickStopProtectionEnabled;
        Slogan.Text = settings.ExitSlogan;
    }

    public LauncherSettings Settings => new()
    {
        ExitProtectionEnabled = ExitProtection.IsChecked == true,
        QuickStopProtectionEnabled = QuickStopProtection.IsChecked == true,
        ExitSlogan = Slogan.Text.Trim()
    };

    private void Save(object sender, RoutedEventArgs e) => DialogResult = true;
}
