using System.Windows;
using WellLauncher.Core.Management.Models;

namespace WellLauncher.Dialogs;

public partial class LaunchSettingsWindow : Window
{
    public LaunchSettingsWindow(InstalledSoftware software)
    {
        InitializeComponent();
        SoftwareName.Text = software.DefaultInstallation.Manifest.Name;
        var settings = software.Settings;
        AutoStart.IsChecked = settings.AutoStart;
        QuickStart.IsChecked = settings.QuickStart;
        AutoRetry.IsChecked = settings.AutoRetry;
        RedirectOutput.IsChecked = settings.RedirectOutput;
        Arguments.Text = string.Join(Environment.NewLine, settings.DefaultArguments);
    }

    public LaunchSettings Settings => new()
    {
        AutoStart = AutoStart.IsChecked == true,
        QuickStart = QuickStart.IsChecked == true,
        AutoRetry = AutoRetry.IsChecked == true,
        RedirectOutput = RedirectOutput.IsChecked == true,
        DefaultArguments = Arguments.Text.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
    };

    private void Save(object sender, RoutedEventArgs e) => DialogResult = true;
}
