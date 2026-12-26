using System.Text.Json.Serialization;

namespace WellLauncher.Core.Management.Models.ManifestParts;

/// <summary>
/// 同一软件在同一目标平台上可跨版本复用的打包配置。
/// </summary>
public sealed class PackageTemplate
{
    /// <summary>
    /// 供 JSON 反序列化器创建实例。
    /// </summary>
    [JsonConstructor]
    private PackageTemplate() { }

    /// <inheritdoc cref="PackageManifest.SoftwareId"/>
    public required string SoftwareId { get; init; }

    /// <inheritdoc cref="PackageManifest.Name"/>
    public required string Name { get; init; }

    /// <inheritdoc cref="PackageManifest.Publisher"/>
    public required string Publisher { get; init; }

    /// <inheritdoc cref="PackageManifest.Description"/>
    public required string Description { get; init; }

    /// <inheritdoc cref="PackageManifest.License"/>
    public required string License { get; init; }

    /// <inheritdoc cref="PackageManifest.RuntimeIdentifier"/>
    public required string RuntimeIdentifier { get; init; }

    /// <inheritdoc cref="PackageManifest.MinimumOsVersion"/>
    public required string MinimumOsVersion { get; init; }

    /// <inheritdoc cref="PackageManifest.MinimumLauncherVersion"/>
    public required string MinimumLauncherVersion { get; init; }

    /// <inheritdoc cref="PackageManifest.Prerequisites"/>
    public required string[] Prerequisites { get; init; }

    /// <inheritdoc cref="PackageManifest.EntryPoint"/>
    public required string EntryPoint { get; init; }

    /// <inheritdoc cref="PackageManifest.WorkingDirectory"/>
    public required string WorkingDirectory { get; init; }

    /// <inheritdoc cref="PackageManifest.Arguments"/>
    public required string[] Arguments { get; init; }

    /// <inheritdoc cref="PackageManifest.PreservePaths"/>
    public required string[] PreservePaths { get; init; }
}
