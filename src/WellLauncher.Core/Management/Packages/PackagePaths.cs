namespace WellLauncher.Core.Management.Packages;

/// <summary>安装标识决定目录名称，ZIP 内的路径只能指向该目录下的文件。</summary>
internal static class PackagePaths
{
    public static string DirectoryFor(string root, string id)
    {
        if (!Guid.TryParseExact(id, "N", out _))
            throw new InvalidDataException("本机安装标识无效。");
        return Path.Combine(root, "packages", id);
    }

    public static string Relative(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Contains('\\') || path.Contains(':') ||
            path.Split('/').Any(segment => segment is "" or "." or ".." ||
                segment.EndsWith('.') || segment.EndsWith(' ') ||
                segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
            throw new InvalidDataException($"安装包内的相对路径无效：{path}");
        return path;
    }

    public static string WorkingDirectory(string root, string relative) =>
        relative == "." ? root : Path.Combine(root, Relative(relative));
}
