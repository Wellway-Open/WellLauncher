using WellLauncher.Core.Management.Models;

namespace WellLauncher.Core.Management.Packages;

internal sealed class PackageFiles(string root)
{
    public DirectoryChange Uninstall(string installationId)
    {
        string path = PackagePaths.DirectoryFor(root, installationId);
        return new DirectoryChange(path, null, Directory.Exists(path));
    }

    public DirectoryChange Deploy(string zipPath, string id, PackageManifest manifest, bool update)
    {
        string path = PackagePaths.DirectoryFor(root, id);
        string staging = path + ".new-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(staging);
        try
        {
            PackageArchive.Extract(zipPath, manifest, staging);
            if (update)
                MergeExisting(path, staging, manifest.PreservePaths);
            return new DirectoryChange(path, staging, update);
        }
        finally
        {
            if (Directory.Exists(staging))
                Directory.Delete(staging, true);
        }
    }

    // 覆盖更新：新包未提供的本地文件继续保留；受保护路径优先使用旧内容。
    private static void MergeExisting(string source, string target, string[] preservePaths)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            AttributesToSkip = 0,
            IgnoreInaccessible = false
        };
        if (File.GetAttributes(source).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("安装目录不能是链接。");
        foreach (var item in new DirectoryInfo(source).EnumerateFileSystemInfos("*", options))
        {
            if (item.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new IOException($"请先移除安装目录中的链接：{item.Name}");
            string relative = Path.GetRelativePath(source, item.FullName).Replace('\\', '/');
            string destination = Path.Combine(target, relative);
            if (item is DirectoryInfo)
            {
                Directory.CreateDirectory(destination);
                continue;
            }

            bool keep = preservePaths.Any(p => relative.Equals(p, StringComparison.OrdinalIgnoreCase) ||
                relative.StartsWith(p + "/", StringComparison.OrdinalIgnoreCase));
            if (keep || !File.Exists(destination))
                File.Copy(item.FullName, destination, overwrite: keep);
        }
    }
}
