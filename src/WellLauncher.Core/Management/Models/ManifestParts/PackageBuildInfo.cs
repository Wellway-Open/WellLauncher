using System.Text.Json.Serialization;

namespace WellLauncher.Core.Management.Models.ManifestParts;

/// <summary>
/// 打包工具根据输出格式、打包时间和实际入包文件生成的清单信息。
/// </summary>
public sealed class PackageBuildInfo
{
    /// <summary>
    /// 供 JSON 反序列化器创建实例。
    /// </summary>
    [JsonConstructor]
    private PackageBuildInfo() { }

    /// <inheritdoc cref="PackageManifest.SchemaVersion"/>
    public required string SchemaVersion { get; init; }

    /// <inheritdoc cref="PackageManifest.PackageId"/>
    public required string PackageId { get; init; }

    /// <inheritdoc cref="PackageManifest.PackagedAt"/>
    public required DateTimeOffset PackagedAt { get; init; }

    /// <inheritdoc cref="PackageManifest.UnpackedSizeBytes"/>
    public required long UnpackedSizeBytes { get; init; }

    /// <inheritdoc cref="PackageManifest.FileSha256"/>
    public required Dictionary<string, string> FileSha256 { get; init; }
}
