using System.Text.Json;
using WellLauncher.Core.Management.Models;
using WellLauncher.Core.Management.Packages;

namespace WellLauncher.Core.Management;

/// <summary>先写入同目录的临时文件，完整写入后再替换本机安装记录。</summary>
internal sealed class SoftwareStore(string root)
{
    private readonly string _path = Path.Combine(root, "software.json");
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true
    };

    public IReadOnlyList<InstalledSoftware> Load()
    {
        if (!File.Exists(_path))
            return [];

        using var input = File.OpenRead(_path);
        var items = JsonSerializer.Deserialize<InstalledSoftware[]>(input, Options)
            ?? throw new InvalidDataException("软件记录为空，未覆盖原文件。");
        foreach (var installation in items.SelectMany(item => item.Installations))
            installation.InstallDirectory = PackagePaths.DirectoryFor(root, installation.InstallationId);
        return items;
    }

    public void Save(IReadOnlyList<InstalledSoftware> software)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        string temp = _path + ".tmp";
        using (var output = File.Create(temp))
            JsonSerializer.Serialize(output, software, Options);
        File.Move(temp, _path, overwrite: true);
    }
}
