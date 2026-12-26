using System.Windows;
using System.Windows.Threading;
using WellLauncher.Core.Runtime;
using WellLauncher.Dialogs;

namespace WellLauncher;

public partial class MainWindow
{
    private readonly SoftwareRuntime _runtime;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(750) };
    private int _running;

    private void StartRuntime()
    {
        _timer.Tick += OnTick;
        _timer.Start();
        if (_manager.Items.Any(s => s.Settings.AutoStart))
        {
            Log.Write("操作", "开始自动启动");
            RunAction("自动启动", () => _runtime.AutoStart(_manager.Items));
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (Busy.IsVisible)
            return;
        if (_running != _runtime.RunningCount)
            Refresh();
        if (_showOutput && SelectedSoftware != null)
            ShowDetails();
    }

    private void StartStop(object sender, RoutedEventArgs e)
    {
        if (SelectedSoftware is not { } software || SelectedInstallation is not { } item)
            return;
        if (_runtime.IsRunning(software.SoftwareId))
            RunAction("停止", () => _runtime.Stop(software.SoftwareId));
        else
            RunAction("启动", () => _runtime.Start(software, item.InstallationId));
    }

    private void QuickStart(object sender, RoutedEventArgs e)
    {
        if (!_manager.Items.Any(s => s.Settings.QuickStart))
        {
            Log.Write("操作", "快捷启动 · 未选择软件");
            MessageBox.Show(this, "请先在软件的启动设置中勾选“加入快捷启动”。", "快捷启动");
            return;
        }
        RunAction("快捷启动", () => _runtime.QuickStart(_manager.Items));
    }

    private void QuickStop(object sender, RoutedEventArgs e)
    {
        if (_runtime.RunningCount == 0)
        {
            Status.Text = "当前没有运行中的软件。";
            Log.Write("操作", "快捷关闭 · 没有运行中的软件");
            return;
        }
        if (_settings.QuickStopProtectionEnabled && !VerificationWindow.ConfirmQuickStop(this))
            return;

        Log.Write("操作", $"快捷关闭 · 请求停止 {_runtime.RunningCount} 款软件");
        RunAction("快捷关闭", _runtime.StopAll);
    }

    private bool StopRuntime()
    {
        if (_runtime.RunningCount > 0)
        {
            if (MessageBox.Show(this, "退出将停止本次启动的所有软件。请先保存工作，是否继续？",
                    "退出 Well Launcher", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                return false;

            Log.Write("操作", $"确认退出并停止 {_runtime.RunningCount} 款软件");
            try { _runtime.StopAll(); }
            catch (Exception ex)
            {
                ShowError("停止软件失败", ex);
                return false;
            }
        }
        _timer.Stop();
        return true;
    }
}
