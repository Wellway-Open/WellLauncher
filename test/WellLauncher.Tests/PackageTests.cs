using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using WellLauncher.Core.Interfaces;
using WellLauncher.Core.Models;
using WellLauncher.Core.Services;
using WellLauncher.Infrastructure;
using Xunit;

namespace WellLauncher.Tests;

public sealed class PackageTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("WellLauncher.Tests-").FullName;
    private readonly string _id = Guid.NewGuid().ToString("N");
    private readonly PackageService _service;
    private readonly SoftwareCatalog _catalog;

    public PackageTests()
    {
        _catalog = new SoftwareCatalog(new SoftwareStore(_root));
        _service = new PackageService(_catalog, new PackageFiles(_root));
    }

    [Fact]
    public void SideBySideInstallsSurviveReloadAndDefaultFallsBackByNumericVersion()
    {
        var old = _service.Install(Pack("1.2.0"));
        var latest = _service.Install(Pack("1.10.0"));
        string betaZip = Pack("1.10.0", stage: "Beta");
        var beta = _service.Install(betaZip);
        Assert.Equal(beta.InstallationId, _service.Install(betaZip).InstallationId);
        Assert.Equal(old.InstallationId, Current.DefaultInstallationId);
        _catalog.SetDefault(_id, beta.InstallationId);
        _catalog.SetSettings(_id, Current.Settings with { QuickStart = true, DefaultArguments = ["Player One"] });

        var disk = Assert.Single(new SoftwareStore(_root).Load());
        Assert.Equal(3, disk.Installations.Count);
        Assert.Equal(beta.InstallationId, disk.DefaultInstallationId);
        Assert.True(disk.Settings.QuickStart);
        Assert.Equal("Player One", Assert.Single(disk.Settings.DefaultArguments));
        _service.Uninstall(_id, beta.InstallationId);
        Assert.Equal(latest.InstallationId, Current.DefaultInstallationId);
        Assert.False(Directory.Exists(beta.InstallDirectory));
        _service.Uninstall(_id, old.InstallationId);
        _service.Uninstall(_id, latest.InstallationId);
        Assert.Empty(new SoftwareStore(_root).Load());
    }

    [Fact]
    public void UpdateOnlyReplacesTargetAndKeepsLocalFiles()
    {
        var item = _service.Install(Pack("1.0.0"));
        var other = _service.Install(Pack("1.1.0"));
        string settings = Path.Combine(item.InstallDirectory, "config", "settings.txt");
        File.WriteAllText(settings, "custom");
        File.WriteAllText(Path.Combine(item.InstallDirectory, "save.txt"), "local");
        var result = _service.Update(item.InstallationId, Pack("2.0.0"));
        Assert.Equal(item.InstallDirectory, result.InstallDirectory);
        Assert.Equal(item.InstallationId, Current.DefaultInstallationId);
        Assert.Equal("2.0.0", File.ReadAllText(Path.Combine(result.InstallDirectory, "app.exe")));
        Assert.Equal("1.1.0", File.ReadAllText(Path.Combine(other.InstallDirectory, "app.exe")));
        Assert.Equal("custom", File.ReadAllText(settings));
        Assert.Equal("local", File.ReadAllText(Path.Combine(result.InstallDirectory, "save.txt")));
    }

    [Fact]
    public void FailedCatalogWriteRestoresOriginalInstallation()
    {
        var original = _service.Install(Pack("1.0.0"));
        var broken = new PackageService(new SoftwareCatalog(new FailedStore(_catalog.Items)), new PackageFiles(_root));
        Assert.Throws<IOException>(() => broken.Update(original.InstallationId, Pack("2.0.0")));
        Assert.Throws<IOException>(() => broken.Uninstall(_id, original.InstallationId));
        Assert.Throws<IOException>(() => broken.Install(Pack("3.0.0")));
        Assert.Equal("1.0.0", File.ReadAllText(Path.Combine(original.InstallDirectory, "app.exe")));
        Assert.Single(Directory.GetDirectories(Path.Combine(_root, "packages")));
    }

    [Fact]
    public void InvalidDigestLeavesInstalledVersionIntact()
    {
        var original = _service.Install(Pack("1.0.0"));
        Assert.Throws<InvalidDataException>(() => _service.Update(original.InstallationId, Pack("2.0.0", corrupt: true)));
        Assert.Equal(original, Current.DefaultInstallation);
        Assert.Equal("1.0.0", File.ReadAllText(Path.Combine(original.InstallDirectory, "app.exe")));
    }

    [Theory]
    [InlineData("../escape.exe")]
    [InlineData("C:/app.exe")]
    [InlineData("bin\\..\\app.exe")]
    [InlineData("/root.exe")]
    public void UnsafeEntriesAreRejected(string path)
    {
        Assert.Throws<InvalidDataException>(() => _service.Install(Pack("1.0.0", entry: path)));
        Assert.Empty(_catalog.Items);
    }

    [Fact]
    public void ManualAndBatchLaunchShareSettingsAndDoNotChangeDefault()
    {
        var first = _service.Install(Pack("1.0.0"));
        var other = _service.Install(Pack("2.0.0"));
        var host = new Host();
        var service = new RuntimeService(_catalog, host);
        service.Start(_id, other.InstallationId);
        Assert.Equal(other, host.Started);
        Assert.Equal("--demo", Assert.Single(host.Arguments));
        service.Stop(_id);
        _catalog.SetSettings(_id, Current.Settings with
        {
            AutoStart = true, QuickStart = true, DefaultArguments = ["--profile", "Player One"]
        });
        service.AutoStart();
        service.QuickStart();
        Assert.Equal(2, host.Count);
        Assert.Equal(first, host.Started);
        Assert.Equal("Player One", host.Arguments[1]);
        service.StopAll();
        service.QuickStart();
        Assert.Equal(3, host.Count);
    }

    [Fact]
    public async Task WindowsProcessWritesOutputAndExits()
    {
        if (!OperatingSystem.IsWindows())
            return;
        var item = _service.Install(Pack("1.0.0", exe: File.ReadAllBytes(Path.Combine(Environment.SystemDirectory, "cmd.exe"))));
        var host = new SoftwareRuntime(_root);
        host.Start(item, ["/d", "/c", "echo WellLauncher-Test"], true, false);
        for (int i = 0; i < 100 && host.IsRunning(_id); i++)
            await Task.Delay(50);
        Assert.False(host.IsRunning(_id));
        Assert.Contains("WellLauncher-Test", host.GetOutput(_id));
    }

    private InstalledSoftware Current => Assert.Single(_catalog.Items);

    private string Pack(string version, string stage = "Stable", bool corrupt = false,
        string entry = "app.exe", byte[]? exe = null)
    {
        var files = new Dictionary<string, byte[]>
        {
            [entry] = exe ?? Encoding.UTF8.GetBytes(version),
            ["config/settings.txt"] = "default"u8.ToArray()
        };
        var hashes = files.ToDictionary(x => x.Key, x => Convert.ToHexStringLower(SHA256.HashData(x.Value)));
        if (corrupt)
            hashes[entry] = new string('0', 64);

        string path = Path.Combine(_root, Path.GetRandomFileName() + ".zip");
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        using (var stream = archive.CreateEntry("manifest.json").Open())
            JsonSerializer.Serialize(stream, new
            {
                schemaVersion = "1.0.0", packageId = Guid.NewGuid().ToString("N"), packagedAt = DateTimeOffset.Now,
                softwareId = _id, name = "示例软件", publisher = "测试", description = "测试", license = "",
                version, buildNumber = 1, stage, releaseNotes = "测试版本", runtimeIdentifier = "win-x64",
                minimumOsVersion = "10.0.19045", minimumLauncherVersion = "1.0.0", prerequisites = Array.Empty<string>(),
                entryPoint = entry, workingDirectory = ".", arguments = new[] { "--demo" },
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

    public void Dispose() => Directory.Delete(_root, true);

    private sealed class FailedStore(IReadOnlyList<InstalledSoftware> items) : ISoftwareStore
    {
        public IReadOnlyList<InstalledSoftware> Load() => items;
        public void Save(IReadOnlyList<InstalledSoftware> software) => throw new IOException();
    }

    private sealed class Host : ISoftwareRuntime
    {
        public int Count { get; private set; }
        public SoftwareInstallation? Started { get; private set; }
        public IReadOnlyList<string> Arguments { get; private set; } = [];
        public bool IsRunning(string softwareId) => Started != null;
        public void Start(SoftwareInstallation item, IReadOnlyList<string> arguments, bool redirectOutput, bool autoRetry)
        {
            Count++;
            Started = item;
            Arguments = arguments;
        }
        public void Stop(string softwareId) => Started = null;
        public void StopAll() => Started = null;
    }
}
