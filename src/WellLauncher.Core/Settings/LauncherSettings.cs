namespace WellLauncher.Core.Settings;

/// <summary>本机启动器的全局设置，独立于各款软件的启动选项。</summary>
public sealed record LauncherSettings
{
    public bool ExitProtectionEnabled { get; init; }
    public bool QuickStopProtectionEnabled { get; init; }
    public string ExitSlogan { get; init; } = "";
}
