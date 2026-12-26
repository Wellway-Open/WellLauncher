using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using WellLauncher.Core.Management.Models;
using WellLauncher.Dialogs;

namespace WellLauncher;

public partial class MainWindow
{
    private async void Install(object sender, RoutedEventArgs e) => await SelectPackage(null);

    private async void Update(object sender, RoutedEventArgs e)
    {
        if (SelectedInstallation is { } item)
            await SelectPackage(item);
    }

    private async Task SelectPackage(SoftwareInstallation? target)
    {
        var dialog = new OpenFileDialog
        {
            Title = target == null ? "选择安装包" : "选择覆盖更新包",
            Filter = "Well Launcher 安装包 (*.zip)|*.zip"
        };
        if (dialog.ShowDialog(this) == true)
            await Import(dialog.FileName, target);
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (Busy.IsVisible)
            return;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } paths &&
            string.Equals(Path.GetExtension(paths[0]), ".zip", StringComparison.OrdinalIgnoreCase))
        {
            Log.Write("操作", "拖入 ZIP 安装包");
            await Import(paths[0], null);
        }
        else
            Status.Text = "请一次拖入一个 ZIP 安装包。";
    }

    private async Task Import(string zipPath, SoftwareInstallation? target)
    {
        string action = target == null ? "安装" : "覆盖更新";
        try
        {
            SetBusy("正在读取安装清单…");
            var (manifest, existing) = await Task.Run(() =>
                _manager.Preview(zipPath, typeof(App).Assembly.GetName().Version!, target));
            string package = $"{manifest.Name} v{manifest.Version}";
            if (existing != null)
            {
                Log.Write("软件管理", $"已安装，选中已有版本 · {package}");
                SelectResult(existing);
                Status.Text = "这个安装包已安装，已选中对应版本。";
                return;
            }

            string plan = target == null ? "安装为独立版本" :
                $"覆盖 v{target.Manifest.Version} · {target.Manifest.Stage} · #{target.Manifest.BuildNumber}\n{target.InstallDirectory}";
            string requirements = manifest.Prerequisites.Length == 0 ? "无" : string.Join("、", manifest.Prerequisites);
            string message = $"{manifest.Name}   v{manifest.Version}   {manifest.Stage}   #{manifest.BuildNumber}\n" +
                $"{manifest.Publisher}   ·   {manifest.RuntimeIdentifier}   ·   {manifest.UnpackedSizeBytes / 1048576.0:N2} MiB\n" +
                $"请自行确认前置组件：{requirements}\n\n{plan}\n\n仅安装来自可信来源的软件包。是否继续？";
            if (MessageBox.Show(this, message, action, MessageBoxButton.YesNo, MessageBoxImage.Question,
                    MessageBoxResult.No) != MessageBoxResult.Yes)
            {
                Log.Write("软件管理", $"取消{action} · {package}");
                return;
            }

            Log.Write("软件管理", $"确认{action} · {package}");
            SetBusy("正在核对文件并" + action + "…");
            var result = await Task.Run(() => target == null
                ? _manager.Install(zipPath, manifest)
                : _manager.Update(target.InstallationId, zipPath, manifest));
            Log.Write("软件管理", $"{action}完成 · {package}");
            SelectResult(result);
            Status.Text = $"{action}完成   ·   {manifest.Name}  v{manifest.Version}";
        }
        catch (Exception ex) { ShowError(action + "失败", ex); }
        finally { SetBusy(null); }
    }

    private void SelectResult(SoftwareInstallation item)
    {
        Search.Clear();
        _showOutput = false;
        Refresh(item.Manifest.SoftwareId, item.InstallationId);
    }

    private async void Uninstall(object sender, RoutedEventArgs e)
    {
        if (SelectedInstallation is not { } item)
            return;
        string message = $"卸载 {item.Manifest.Name}  v{item.Manifest.Version}（{item.Manifest.Stage}）？\n\n" +
            $"此目录及其中的配置和存档也将删除，请先备份。\n{item.InstallDirectory}";
        if (MessageBox.Show(this, message, "确认卸载", MessageBoxButton.YesNo, MessageBoxImage.Warning,
                MessageBoxResult.No) != MessageBoxResult.Yes)
        {
            Log.Write("软件管理", $"取消卸载 · {item.Manifest.Name} v{item.Manifest.Version}");
            return;
        }

        try
        {
            SetBusy("正在卸载…");
            await Task.Run(() => _manager.Uninstall(item.Manifest.SoftwareId, item.InstallationId));
            Log.Write("软件管理", $"卸载完成 · {item.Manifest.Name} v{item.Manifest.Version}");
            Refresh();
            Status.Text = "已卸载所选版本";
        }
        catch (Exception ex) { ShowError("卸载失败", ex); }
        finally { SetBusy(null); }
    }

    private void SetBusy(string? text)
    {
        ProgressText.Text = text;
        Busy.Visibility = text == null ? Visibility.Collapsed : Visibility.Visible;
        Layout.IsEnabled = text == null;
    }

    private void Settings(object sender, RoutedEventArgs e)
    {
        if (SelectedSoftware is not { } software)
            return;
        var dialog = new LaunchSettingsWindow(software) { Owner = this };
        if (dialog.ShowDialog() == true)
            RunAction("保存设置", () => _manager.SetSettings(software.SoftwareId, dialog.Settings));
    }

    private void SetDefault(object sender, RoutedEventArgs e)
    {
        if (SelectedInstallation is { } item)
            RunAction("设置默认版本", () => _manager.SetDefault(item.Manifest.SoftwareId, item.InstallationId));
    }

    private void OpenStorage(object sender, RoutedEventArgs e) =>
        RunAction("打开存储目录", () => OpenDirectory(Directory.CreateDirectory(_root).FullName));

    private void OpenInstallation(object sender, RoutedEventArgs e)
    {
        if (SelectedInstallation is { } item)
            RunAction("打开安装目录", () => OpenDirectory(item.InstallDirectory));
    }

    private static void OpenDirectory(string path)
    {
        if (!Directory.Exists(path))
            throw new DirectoryNotFoundException(path);
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
    }
}
