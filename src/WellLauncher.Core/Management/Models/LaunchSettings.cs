namespace WellLauncher.Core.Management.Models;

/// <summary>
/// 用户在本机为一款软件设置的启动选项，切换或更新版本时保留。
/// </summary>
public sealed record LaunchSettings
{
    /// <summary>用户指定的启动参数。空数组表示使用所选版本清单中的参数。</summary>
    public required string[] DefaultArguments { get; init; }

    /// <summary>打开启动器时是否自动启动该软件。</summary>
    public required bool AutoStart { get; init; }

    /// <summary>是否将该软件纳入一键快捷启动。</summary>
    public required bool QuickStart { get; init; }

    /// <summary>进程以非零退出码结束时是否自动重试一次。手动停止不会触发重试。</summary>
    public required bool AutoRetry { get; init; }

    /// <summary>是否捕获进程的标准输出与错误输出。</summary>
    public required bool RedirectOutput { get; init; }
}
