using System.Text.Json.Serialization;

namespace WellLauncher.Core.Management.Models;

/// <summary>
/// 一款软件在本机的所有安装及用户选择，按软件标识归组。
/// </summary>
public sealed record InstalledSoftware
{
    /// <summary>跨版本保持不变的软件标识。</summary>
    public required string SoftwareId { get; init; }

    /// <summary>默认启动的安装标识，覆盖更新后仍指向同一份安装。</summary>
    public required string DefaultInstallationId { get; init; }

    /// <summary>按首次安装顺序排列的本机安装记录。</summary>
    public required IReadOnlyList<SoftwareInstallation> Installations { get; init; }

    /// <summary>各版本共用的本机启动设置。</summary>
    public required LaunchSettings Settings { get; init; }

    /// <summary>用户当前选定的默认安装。</summary>
    [JsonIgnore]
    public SoftwareInstallation DefaultInstallation =>
        Installations.First(item => item.InstallationId == DefaultInstallationId);

    /// <summary>本机已安装的最高版本。版本号相同时优先选最近完成安装的包。</summary>
    [JsonIgnore]
    public SoftwareInstallation LatestInstallation =>
        Installations.MaxBy(item => (Version.Parse(item.Manifest.Version), item.InstalledAt))!;
}
