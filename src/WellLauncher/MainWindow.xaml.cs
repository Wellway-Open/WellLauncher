using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WellLauncher.Core.Models;
using WellLauncher.Core.Services;
using WellLauncher.Infrastructure;

namespace WellLauncher;

public partial class MainWindow : Window
{
    private readonly string _root;
    private readonly PackageFiles _files;
    private readonly SoftwareRuntime _host;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(750) };
    private SoftwareCatalog _catalog = null!;
    private PackageService _packages = null!;
    private RuntimeService _runtime = null!;
    private int _running;
    private bool _showOutput;
    private InstalledSoftware? SelectedSoftware => Library.SelectedValue as InstalledSoftware;
    private SoftwareInstallation? SelectedInstallation => Versions.SelectedValue as SoftwareInstallation;

    public MainWindow() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WellLauncher"))
    {
    }

    public MainWindow(string root)
    {
        _root = root;
        _files = new PackageFiles(root);
        _host = new SoftwareRuntime(root);
        InitializeComponent();
        var area = SystemParameters.WorkArea;
        double scale = Math.Min(1, Math.Min(area.Width / Layout.Width, area.Height / Layout.Height));
        Layout.LayoutTransform = new ScaleTransform(scale, scale);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _catalog = new SoftwareCatalog(new SoftwareStore(_root));
            _packages = new PackageService(_catalog, _files);
            _runtime = new RuntimeService(_catalog, _host);
            Refresh();
        }
        catch (Exception ex)
        {
            ShowError("无法加载安装记录", ex);
            Close();
            return;
        }
        _timer.Tick += OnTick;
        _timer.Start();
        if (_catalog.Items.Any(s => s.Settings.AutoStart))
            RunAction("自动启动", _runtime.AutoStart);
    }

    private void Refresh(string? softwareId = null, string? installationId = null)
    {
        softwareId ??= SelectedSoftware?.SoftwareId;
        installationId ??= SelectedInstallation?.InstallationId;
        var items = _catalog.Items;
        _running = items.Count(item => _runtime.IsRunning(item.SoftwareId));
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
        if (_catalog != null)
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
        bool running = _runtime.IsRunning(software.SoftwareId);
        var active = running ? _host.LastInstallation(software.SoftwareId) : null;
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
        UpdateButton.IsEnabled = RemoveButton.IsEnabled = !_runtime.IsRunning(software.SoftwareId) ||
            _host.LastInstallation(software.SoftwareId)?.InstallationId != installation.InstallationId;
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
            string output = _host.GetOutput(item.Manifest.SoftwareId);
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

    private void OnTick(object? sender, EventArgs e)
    {
        if (Busy.IsVisible)
            return;
        if (_running != _catalog.Items.Count(item => _runtime.IsRunning(item.SoftwareId)))
            Refresh();
        if (_showOutput && SelectedSoftware != null)
            ShowDetails();
    }

    private void RunAction(string action, Action execute)
    {
        try
        {
            execute();
            Status.Text = $"{action}完成";
        }
        catch (Exception ex) { ShowError(action + "失败", ex); }
        Refresh();
    }

    private void StartStop(object sender, RoutedEventArgs e)
    {
        if (SelectedSoftware is not { } software || SelectedInstallation is not { } item)
            return;
        if (_runtime.IsRunning(software.SoftwareId))
            RunAction("停止", () => _runtime.Stop(software.SoftwareId));
        else
            RunAction("启动", () => _runtime.Start(software.SoftwareId, item.InstallationId));
    }

    private void QuickStart(object sender, RoutedEventArgs e)
    {
        if (!_catalog.Items.Any(s => s.Settings.QuickStart))
        {
            MessageBox.Show(this, "请先在软件的启动设置中勾选“加入快捷启动”。", "快捷启动");
            return;
        }
        RunAction("快捷启动", _runtime.QuickStart);
    }

    private void Settings(object sender, RoutedEventArgs e)
    {
        if (SelectedSoftware is not { } software)
            return;
        var dialog = new SettingsWindow(software) { Owner = this };
        if (dialog.ShowDialog() == true)
            RunAction("保存设置", () => _catalog.SetSettings(software.SoftwareId, dialog.Settings));
    }

    private void SetDefault(object sender, RoutedEventArgs e)
    {
        if (SelectedInstallation is { } item)
            RunAction("设置默认版本", () => _catalog.SetDefault(item.Manifest.SoftwareId, item.InstallationId));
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

    private void ShowError(string title, Exception error)
    {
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
        if (Busy.IsVisible)
        {
            e.Cancel = true;
            return;
        }
        if (_catalog != null && _catalog.Items.Any(s => _host.IsRunning(s.SoftwareId)))
        {
            if (MessageBox.Show(this, "退出将停止本次启动的所有软件。请先保存工作，是否继续？",
                    "退出 Well Launcher", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            try { _runtime.StopAll(); }
            catch (Exception ex)
            {
                e.Cancel = true;
                ShowError("停止软件失败", ex);
                return;
            }
        }
        _timer.Stop();
    }
}
