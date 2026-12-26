using System.Windows;
using WellLauncher.Core.Settings;
using WellLauncher.Dialogs;

namespace WellLauncher;

public partial class MainWindow
{
    private readonly SettingsStore _settingsStore;
    private LauncherSettings _settings = new();

    private void LoadSettings()
    {
        try { _settings = _settingsStore.Load(); }
        catch (Exception ex)
        {
            _settings = new LauncherSettings { ExitProtectionEnabled = true, QuickStopProtectionEnabled = true };
            ShowError("无法读取启动器设置，已临时开启防关闭，请在启动器设置中重新保存", ex);
        }
    }

    private void OpenLauncherSettings(object sender, RoutedEventArgs e)
    {
        var dialog = new LauncherSettingsWindow(_settings) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            RunAction("保存启动器设置", () =>
            {
                var settings = dialog.Settings;
                _settingsStore.Save(settings);
                _settings = settings;
            });
        }
    }

    private bool VerifyExit() =>
        !_settings.ExitProtectionEnabled || VerificationWindow.ConfirmExit(this, _settings.ExitSlogan);
}
