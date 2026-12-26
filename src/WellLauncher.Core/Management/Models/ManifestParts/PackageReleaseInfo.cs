using System.Text.Json.Serialization;

namespace WellLauncher.Core.Management.Models.ManifestParts;

/// <summary>
/// 本次发布提供的版本、构建编号、发布阶段和发布说明。
/// </summary>
public sealed class PackageReleaseInfo
{
    /// <summary>
    /// 供 JSON 反序列化器创建实例。
    /// </summary>
    [JsonConstructor]
    private PackageReleaseInfo() { }

    /// <inheritdoc cref="PackageManifest.Version"/>
    public required string Version { get; init; }

    /// <inheritdoc cref="PackageManifest.BuildNumber"/>
    public required long BuildNumber { get; init; }

    /// <inheritdoc cref="PackageManifest.Stage"/>
    public required string Stage { get; init; }

    /// <inheritdoc cref="PackageManifest.ReleaseNotes"/>
    public required string ReleaseNotes { get; init; }
}
