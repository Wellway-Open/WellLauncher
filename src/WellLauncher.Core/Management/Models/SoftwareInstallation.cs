using System.Text.Json.Serialization;

namespace WellLauncher.Core.Management.Models;

/// <summary>
/// 本机的一份安装。并排安装时新增记录，覆盖更新时沿用原标识和目录。
/// </summary>
public sealed record SoftwareInstallation
{
    /// <summary>这份安装的唯一标识，与安装包标识相互独立。</summary>
    public required string InstallationId { get; init; }

    /// <summary>根据当前启动器目录和安装标识确定，随启动器一起移动。</summary>
    [JsonIgnore]
    public string InstallDirectory { get; internal set; } = "";

    /// <summary>当前安装包的完整清单。</summary>
    public required PackageManifest Manifest { get; init; }

    /// <summary>当前安装包完成安装或覆盖更新的时间。</summary>
    public required DateTimeOffset InstalledAt { get; init; }
}
