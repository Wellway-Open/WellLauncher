using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using WellLauncher.Core.Logging;
using WellLauncher.Core.Management;
using WellLauncher.Core.Management.Models;
using WellLauncher.Core.Runtime;
using WellLauncher.Core.Settings;

namespace WellLauncher;

public partial class MainWindow : Window
{
    private readonly string _root;
    private SoftwareManager _manager = null!;
    private bool _showOutput;
    private InstalledSoftware? SelectedSoftware => Library.SelectedValue as InstalledSoftware;
    private SoftwareInstallation? SelectedInstallation => Versions.SelectedValue as SoftwareInstallation;

    public MainWindow() : this(AppContext.BaseDirectory)
    {
    }

    public MainWindow(string root)
    {
        _root = root;
        Log = new LauncherLog(root);
        _settingsStore = new SettingsStore(root);
        _runtime = new SoftwareRuntime(root, Log);
        InitializeComponent();
        var area = SystemParameters.WorkArea;
        double scale = Math.Min(1, Math.Min(area.Width / Layout.Width, area.Height / Layout.Height));
        Layout.LayoutTransform = new ScaleTransform(scale, scale);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Log.Write("启动器", $"已启动 · PID {Environment.ProcessId}");
        try
        {
            _manager = new SoftwareManager(_root);
            Refresh();
        }
        catch (Exception ex)
        {
            ShowError("无法加载安装记录", ex);
            Close();
            return;
        }
        LoadSettings();
        StartRuntime();
    }

    private void Refresh(string? softwareId = null, string? installationId = null)
    {
        softwareId ??= SelectedSoftware?.SoftwareId;
        installationId ??= SelectedInstallation?.InstallationId;
        var items = _manager.Items;
        _running = _runtime.RunningCount;
        Count.Text = items.Count.ToString();
        Summary.Text = $"{items.Count} 款软件    ·    {_running} 个运行中";
        var rows = items.Select(item => new
        {
            Software = item,
            Name = item.DefaultInstallation.Manifest.Name,
            Initial = StringInfo.GetNextTextElement(item.DefaultInstallation.Manifest.Name),
            Version = $"v{item.DefaultInstallation.Manifest.Version}  ·  {item.Installations.Count} 个版本",
            Dot = _runtime.IsRunning(item.SoftwareId) ? "#6FE9BE" : "#637F7F"
        }).Where(item => item.Name.Contains(Search.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        Library.ItemsSource = rows;
        Library.SelectedItem = rows.FirstOrDefault(row => row.Software.SoftwareId == softwareId) ?? rows.FirstOrDefault();
        if (SelectedSoftware is { } software &&
            software.Installations.FirstOrDefault(i => i.InstallationId == installationId) is { } selected)
            Versions.SelectedValue = selected;

        bool empty = rows.Count == 0;
        NoItems.Visibility = Welcome.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        Detail.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        NoItems.Text = items.Count == 0 ? "暂无安装记录" : "未找到软件";
        WelcomeTitle.Text = items.Count == 0 ? "安装你的第一款软件" : "没有匹配的软件";
        WelcomeHint.Text = items.Count == 0 ? "将 ZIP 安装包拖到这里，或从本机选择文件。" : "换个关键词，或清空左侧的搜索框。";
        Browse.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnSearch(object sender, RoutedEventArgs e)
    {
        Placeholder.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_manager != null)
            Refresh();
    }

    private void OnSoftwareSelected(object sender, RoutedEventArgs e)
    {
        if (SelectedSoftware is not { } software)
            return;
        var current = software.DefaultInstallation.Manifest;
        SoftwareName.Text = current.Name;
        Publisher.Text = $"{current.Publisher}    ·    默认 v{current.Version}    ·    最新 v{software.LatestInstallation.Manifest.Version}";
        Description.Text = current.Description;
        Description.ToolTip = current.Description;
        var active = _runtime.RunningInstallation(software.SoftwareId);
        bool running = active != null;
        RunStatus.Text = running ? "运行中" : "未运行";
        RunButton.Content = running ? "停止运行" : "启动所选版本";
        RunButton.Background = running ? Brushes.Firebrick : (Brush)FindResource("Accent");
        VersionsTitle.Text = $"已安装版本   {software.Installations.Count}";
        Versions.ItemsSource = software.Installations.Select(item => new
        {
            Installation = item,
            Version = $"v{item.Manifest.Version}  ·  #{item.Manifest.BuildNumber}",
            Stage = item.Manifest.Stage,
            Runtime = item.Manifest.RuntimeIdentifier,
            Installed = item.InstalledAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
            Default = item.InstallationId == software.DefaultInstallationId ? "默认启动" : "",
            Running = item.InstallationId == active?.InstallationId ? "运行中" : ""
        }).ToList();
        Versions.SelectedValue = software.DefaultInstallation;
    }

    private void OnVersionSelected(object sender, RoutedEventArgs e)
    {
        if (SelectedSoftware is not { } software || SelectedInstallation is not { } installation)
            return;
        Versions.ScrollIntoView(Versions.SelectedItem);
        DefaultButton.IsEnabled = software.DefaultInstallationId != installation.InstallationId;
        UpdateButton.IsEnabled = RemoveButton.IsEnabled =
            _runtime.RunningInstallation(software.SoftwareId)?.InstallationId != installation.InstallationId;
        ShowDetails();
    }

    private void ShowDetails()
    {
        if (SelectedInstallation is not { } item)
            return;
        InfoTab.Background = _showOutput ? Brushes.Transparent : (Brush)FindResource("Line");
        OutputTab.Background = _showOutput ? (Brush)FindResource("Line") : Brushes.Transparent;
        if (_showOutput)
        {
            string output = _runtime.GetOutput(item.Manifest.SoftwareId);
            if (output.Length == 0)
                output = "暂无运行记录。可在启动设置中启用输出记录，重新启动软件后生效。";
            if (Details.Text != output)
            {
                Details.Text = output;
                Details.ScrollToEnd();
            }
            return;
        }

        var m = item.Manifest;
        Details.Text = $"发布说明    {m.ReleaseNotes}\n\n" +
            $"安装目录    {item.InstallDirectory}\n启动入口    {m.EntryPoint}    ·    工作目录    {m.WorkingDirectory}\n" +
            $"打包时间    {m.PackagedAt:yyyy-MM-dd HH:mm zzz}    ·    大小    {m.UnpackedSizeBytes / 1048576.0:N2} MiB\n" +
            $"系统要求    Windows {m.MinimumOsVersion}    ·    启动器 ≥ {m.MinimumLauncherVersion}\n" +
            $"前置依赖    {(m.Prerequisites.Length == 0 ? "无" : string.Join("、", m.Prerequisites))}\n" +
            $"许可证        {(m.License.Length == 0 ? "未提供" : m.License)}\n安装包 ID    {m.PackageId}\n" +
            $"保留路径    {(m.PreservePaths.Length == 0 ? "无" : string.Join("、", m.PreservePaths))}";
        Details.ScrollToHome();
    }

    private void ShowInfo(object sender, RoutedEventArgs e) { _showOutput = false; ShowDetails(); }
    private void ShowOutput(object sender, RoutedEventArgs e) { _showOutput = true; ShowDetails(); }

    private void RunAction(string action, Action execute)
    {
        try
        {
            execute();
            Status.Text = $"{action}完成";
            Log.Write("操作", Status.Text);
        }
        catch (Exception ex) { ShowError(action + "失败", ex); }
        Refresh();
    }

    private void ShowError(string title, Exception error)
    {
        Log.Write("错误", $"{title} · {error.GetType().Name}");
        Status.Text = title;
        MessageBox.Show(this, error.Message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void DragWindow(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Exit(object sender, RoutedEventArgs e) => Close();

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        Log.Write("启动器", "请求退出");
        e.Cancel = Busy.IsVisible || !VerifyExit() || !StopRuntime();
        if (e.Cancel)
            Log.Write("启动器", "已取消退出");
    }

    protected override void OnClosed(EventArgs e)
    {
        Log.Write("启动器", $"已退出 · PID {Environment.ProcessId}");
        base.OnClosed(e);
    }
}
