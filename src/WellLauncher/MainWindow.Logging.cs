using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WellLauncher.Core.Logging;

namespace WellLauncher;

public partial class MainWindow
{
    internal LauncherLog Log { get; }

    static MainWindow()
    {
        // 在按钮自身的处理器之前记录，避免弹窗阻塞或按钮文字切换导致顺序错乱。
        EventManager.RegisterClassHandler(typeof(ButtonBase), ButtonBase.ClickEvent,
            new RoutedEventHandler(LogClick));
    }

    private static void LogClick(object sender, RoutedEventArgs e)
    {
        if (sender is not ButtonBase button || button is not (Button or CheckBox))
            return;
        var window = GetWindow(button);
        if (window == null || (window.Owner ?? window) is not MainWindow main)
            return;

        // 只读取按钮标签，绝不遍历窗口中的输入内容。
        string? label = button.Content switch
        {
            Panel panel => panel.Children.OfType<TextBlock>().LastOrDefault()?.Text,
            string text => button.ToolTip as string ?? text,
            _ => null
        };
        if (label == null)
            return;

        string state = button is CheckBox check ? (check.IsChecked == true ? "（已勾选）" : "（已取消）") : "";
        main.Log.Write("操作", $"{window.Title} · 点击「{label}」{state}");
    }
}
