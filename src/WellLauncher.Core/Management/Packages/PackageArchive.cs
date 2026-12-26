using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using WellLauncher.Core.Management.Models;

namespace WellLauncher.Core.Management.Packages;

/// <summary>预览时只读清单。安装时使用已确认的清单逐项核对文件，不信任 ZIP 提供的目标路径。</summary>
internal static class PackageArchive
{
    private const string ManifestName = "manifest.json";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false
    };

    public static PackageManifest Read(string zipPath)
    {
        using var zip = ZipFile.OpenRead(zipPath);
        var entry = zip.GetEntry(ManifestName)
            ?? throw new InvalidDataException("ZIP 根目录缺少 manifest.json。");
        if (entry.Length > 16 * 1024 * 1024)
            throw new InvalidDataException("安装清单超过 16 MiB。");

        using var stream = entry.Open();
        var manifest = JsonSerializer.Deserialize<PackageManifest>(stream, JsonOptions)
            ?? throw new InvalidDataException("安装清单为空。");
        if (!Guid.TryParseExact(manifest.SoftwareId, "N", out _) ||
            !Guid.TryParseExact(manifest.PackageId, "N", out _) ||
            !Version.TryParse(manifest.Version, out var version) || version.Build < 0 || version.Revision >= 0)
            throw new InvalidDataException("请检查软件标识、包标识和三段式版本号。");
        if (string.IsNullOrWhiteSpace(manifest.Name) || string.IsNullOrWhiteSpace(manifest.Publisher) ||
            manifest.Stage is not ("Alpha" or "Beta" or "RC" or "Stable"))
            throw new InvalidDataException("软件名称或发布者为空，或发布阶段不受支持。");
        if (!PackagePaths.Relative(manifest.EntryPoint).EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            || !manifest.FileSha256.ContainsKey(manifest.EntryPoint))
            throw new InvalidDataException("清单的入口必须是摘要表内的 EXE 文件。");
        if (manifest.WorkingDirectory != ".")
            PackagePaths.Relative(manifest.WorkingDirectory);
        foreach (string path in manifest.PreservePaths)
            PackagePaths.Relative(path);
        return manifest;
    }

    public static void Extract(string zipPath, PackageManifest manifest, string target)
    {
        using var zip = ZipFile.OpenRead(zipPath);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        byte[] buffer = new byte[65536];
        long total = 0;
        foreach (var entry in zip.Entries)
        {
            if (entry.FullName.EndsWith('/'))
            {
                Directory.CreateDirectory(Path.Combine(target, PackagePaths.Relative(entry.FullName[..^1])));
                continue;
            }

            string name = PackagePaths.Relative(entry.FullName);
            if (!names.Add(name))
                throw new InvalidDataException($"安装包包含重复文件：{name}");
            if (name == ManifestName)
                continue;
            if (!manifest.FileSha256.TryGetValue(name, out var hash))
                throw new InvalidDataException($"文件未在清单中登记：{name}");
            total = checked(total + entry.Length);
            if (total > manifest.UnpackedSizeBytes)
                throw new InvalidDataException("文件总大小超过清单声明值。");

            string path = Path.Combine(target, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (!ExtractFile(entry, path, buffer).Equals(hash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"文件摘要不匹配：{name}");
        }

        if (!names.Remove(ManifestName) || names.Count != manifest.FileSha256.Count ||
            total != manifest.UnpackedSizeBytes || !File.Exists(Path.Combine(target, manifest.EntryPoint)))
            throw new InvalidDataException("压缩包与清单中的文件列表或大小不符。");
        if (!Directory.Exists(PackagePaths.WorkingDirectory(target, manifest.WorkingDirectory)))
            throw new InvalidDataException("安装包内缺少指定的工作目录。");
    }

    // 边解压边计算摘要，不重复读盘，也不允许实际解压量超过条目声明的大小。
    private static string ExtractFile(ZipArchiveEntry entry, string path, byte[] buffer)
    {
        using var input = entry.Open();
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int count;
        while ((count = input.Read(buffer)) != 0)
        {
            if (output.Position + count > entry.Length)
                throw new InvalidDataException($"文件大小不匹配：{entry.FullName}");
            hash.AppendData(buffer, 0, count);
            output.Write(buffer, 0, count);
        }
        if (output.Position != entry.Length)
            throw new InvalidDataException($"文件不完整：{entry.FullName}");
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }
}
