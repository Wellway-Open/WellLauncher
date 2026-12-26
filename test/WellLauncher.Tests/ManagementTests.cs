using System.Text.Json.Nodes;
using WellLauncher.Core.Management;
using WellLauncher.Core.Settings;
using Xunit;

namespace WellLauncher.Tests;

public sealed class ManagementTests : TestLibrary
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MovingLauncherFolderKeepsSettingsAndRebuildsInstallPaths(bool legacyRecord)
    {
        string original = Path.Combine(Root, "original");
        string moved = Path.Combine(Root, "移动后的目录");
        var settings = new LauncherSettings { QuickStopProtectionEnabled = true };
        new SettingsStore(original).Save(settings);
        var item = new SoftwareManager(original).Install(Pack("1.0.0"));
        string file = Path.Combine(original, "software.json");
        var records = JsonNode.Parse(File.ReadAllText(file))!;
        var record = records[0]!["installations"]![0]!.AsObject();
        Assert.False(record.ContainsKey("installDirectory"));
        if (legacyRecord)
        {
            record["installDirectory"] = item.InstallDirectory;
            File.WriteAllText(file, records.ToJsonString());
        }

        Directory.Move(original, moved);
        Assert.Equal(settings, new SettingsStore(moved).Load());
        var manager = new SoftwareManager(moved);
        var loaded = Assert.Single(manager.Items).DefaultInstallation;
        Assert.Equal(Path.Combine(moved, "packages", item.InstallationId), loaded.InstallDirectory);
        manager.Update(loaded.InstallationId, Pack("2.0.0"));
        Assert.Equal("2.0.0", File.ReadAllText(Path.Combine(loaded.InstallDirectory, "app.exe")));
        manager.Uninstall(Id, loaded.InstallationId);
        Assert.False(Directory.Exists(loaded.InstallDirectory));
        Assert.False(Directory.Exists(original));
    }

    [Fact]
    public void SideBySideInstallsSurviveReloadAndDefaultFallsBackByNumericVersion()
    {
        var old = Manager.Install(Pack("1.2.0"));
        var latest = Manager.Install(Pack("1.10.0"));
        string betaZip = Pack("1.10.0", stage: "Beta");
        var beta = Manager.Install(betaZip);
        Assert.Equal(beta.InstallationId, Manager.Install(betaZip).InstallationId);
        Assert.Equal(old.InstallationId, Current.DefaultInstallationId);
        Manager.SetDefault(Id, beta.InstallationId);
        Manager.SetSettings(Id, Current.Settings with { QuickStart = true, DefaultArguments = ["Player One"] });

        var disk = Assert.Single(new SoftwareManager(Root).Items);
        Assert.Equal(3, disk.Installations.Count);
        Assert.Equal(beta.InstallationId, disk.DefaultInstallationId);
        Assert.True(disk.Settings.QuickStart);
        Assert.Equal("Player One", Assert.Single(disk.Settings.DefaultArguments));
        Manager.Uninstall(Id, beta.InstallationId);
        Assert.Equal(latest.InstallationId, Current.DefaultInstallationId);
        Assert.False(Directory.Exists(beta.InstallDirectory));
        Manager.Uninstall(Id, old.InstallationId);
        Manager.Uninstall(Id, latest.InstallationId);
        Assert.Empty(new SoftwareManager(Root).Items);
    }

    [Fact]
    public void PreviewChecksCompatibilityAndDetectsExistingPackageWithoutWriting()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var zip = Pack("1.0.0");
        Assert.Throws<NotSupportedException>(() => Manager.Preview(zip, new Version(0, 9, 0)));
        var (manifest, existing) = Manager.Preview(zip, new Version(1, 0, 0));
        Assert.Null(existing);
        Assert.Empty(Manager.Items);
        var installed = Manager.Install(zip, manifest);
        Assert.Equal(installed, Manager.Preview(zip, new Version(1, 0, 0)).Existing);
    }

    [Fact]
    public void UpdateOnlyReplacesTargetAndKeepsLocalFiles()
    {
        var item = Manager.Install(Pack("1.0.0"));
        var other = Manager.Install(Pack("1.1.0"));
        string settings = Path.Combine(item.InstallDirectory, "config", "settings.txt");
        File.WriteAllText(settings, "custom");
        File.WriteAllText(Path.Combine(item.InstallDirectory, "save.txt"), "local");
        var result = Manager.Update(item.InstallationId, Pack("2.0.0"));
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
        var original = Manager.Install(Pack("1.0.0"));
        // 锁住记录写入的临时文件，模拟目录已经变更但记录无法保存。
        using var locked = File.Create(Path.Combine(Root, "software.json.tmp"));
        Assert.ThrowsAny<IOException>(() => Manager.Update(original.InstallationId, Pack("2.0.0")));
        Assert.ThrowsAny<IOException>(() => Manager.Uninstall(Id, original.InstallationId));
        Assert.ThrowsAny<IOException>(() => Manager.Install(Pack("3.0.0")));
        Assert.Equal("1.0.0", File.ReadAllText(Path.Combine(original.InstallDirectory, "app.exe")));
        Assert.Equal(original, Current.DefaultInstallation);
        Assert.Single(Directory.GetDirectories(Path.Combine(Root, "packages")));
    }

    [Fact]
    public void InvalidDigestLeavesInstalledVersionIntact()
    {
        var original = Manager.Install(Pack("1.0.0"));
        Assert.Throws<InvalidDataException>(() => Manager.Update(original.InstallationId, Pack("2.0.0", corrupt: true)));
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
        Assert.Throws<InvalidDataException>(() => Manager.Install(Pack("1.0.0", entry: path)));
        Assert.Empty(Manager.Items);
    }
}
