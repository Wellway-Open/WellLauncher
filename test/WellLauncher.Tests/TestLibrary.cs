using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using WellLauncher.Core.Management;
using WellLauncher.Core.Management.Models;
using Xunit;

namespace WellLauncher.Tests;

public abstract class TestLibrary : IDisposable
{
    protected readonly string Root = Directory.CreateTempSubdirectory("WellLauncher.Tests-").FullName;
    protected readonly string Id = Guid.NewGuid().ToString("N");
    protected readonly SoftwareManager Manager;

    protected TestLibrary() => Manager = new SoftwareManager(Root);

    protected InstalledSoftware Current => Assert.Single(Manager.Items);

    protected string Pack(string version, string stage = "Stable", bool corrupt = false,
        string entry = "app.exe", byte[]? exe = null, string[]? arguments = null)
    {
        var files = new Dictionary<string, byte[]>
        {
            [entry] = exe ?? Encoding.UTF8.GetBytes(version),
            ["config/settings.txt"] = "default"u8.ToArray()
        };
        var hashes = files.ToDictionary(x => x.Key, x => Convert.ToHexStringLower(SHA256.HashData(x.Value)));
        if (corrupt)
            hashes[entry] = new string('0', 64);

        string path = Path.Combine(Root, Path.GetRandomFileName() + ".zip");
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        using (var stream = archive.CreateEntry("manifest.json").Open())
            JsonSerializer.Serialize(stream, new
            {
                schemaVersion = "1.0.0", packageId = Guid.NewGuid().ToString("N"), packagedAt = DateTimeOffset.Now,
                softwareId = Id, name = "示例软件", publisher = "测试", description = "测试", license = "",
                version, buildNumber = 1, stage, releaseNotes = "测试版本", runtimeIdentifier = "win-x64",
                minimumOsVersion = "10.0.19045", minimumLauncherVersion = "1.0.0", prerequisites = Array.Empty<string>(),
                entryPoint = entry, workingDirectory = ".", arguments = arguments ?? ["--demo"],
                unpackedSizeBytes = files.Values.Sum(file => file.Length), preservePaths = new[] { "config" },
                fileSha256 = hashes
            });
        foreach (var file in files)
        {
            using var stream = archive.CreateEntry(file.Key).Open();
            stream.Write(file.Value);
        }
        return path;
    }

    public void Dispose() => Directory.Delete(Root, true);
}
