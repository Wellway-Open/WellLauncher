using System.Globalization;
using System.Security.Cryptography;
using System.Windows;
using WellLauncher.Core.Logging;

namespace WellLauncher.Dialogs;

public partial class VerificationWindow : Window
{
    private readonly LauncherLog _log;

    public static bool ConfirmExit(MainWindow owner, string slogan) =>
        new VerificationWindow(owner, "退出 Well Launcher", "确认退出",
            "请输入下方的四位验证码以退出启动器。", slogan).ShowDialog() == true;

    public static bool ConfirmQuickStop(MainWindow owner) =>
        new VerificationWindow(owner, "快捷关闭", "确认关闭",
            "请输入下方的四位验证码以关闭所有运行中的软件。").ShowDialog() == true;

    private VerificationWindow(MainWindow owner, string title, string action, string prompt, string slogan = "")
    {
        InitializeComponent();
        _log = owner.Log;
        Owner = owner;
        Title = title;
        Heading.Text = action;
        Confirm.Content = action;
        Prompt.Content = prompt;
        Slogan.Text = slogan;
        if (string.IsNullOrWhiteSpace(slogan))
            SloganPanel.Visibility = Visibility.Collapsed;
        Code.Text = RandomNumberGenerator.GetInt32(1000, 10000).ToString(CultureInfo.InvariantCulture);
        _log.Write("验证", $"{Title} · 等待输入验证码");
    }

    private void Verify(object sender, RoutedEventArgs e)
    {
        if (CodeInput.Text == Code.Text)
        {
            _log.Write("验证", $"{Title} · 验证通过");
            DialogResult = true;
            return;
        }

        _log.Write("验证", $"{Title} · 验证失败");
        Error.Visibility = Visibility.Visible;
        CodeInput.Focus();
        CodeInput.SelectAll();
    }

    private void ClearError(object sender, RoutedEventArgs e) => Error.Visibility = Visibility.Collapsed;

    protected override void OnClosed(EventArgs e)
    {
        if (DialogResult != true)
            _log.Write("验证", $"{Title} · 已取消验证");
        base.OnClosed(e);
    }
}
