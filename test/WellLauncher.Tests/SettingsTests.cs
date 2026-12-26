using System.Text.Json;
using WellLauncher.Core.Settings;
using Xunit;

namespace WellLauncher.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("WellLauncher.Settings-").FullName;

    [Fact]
    public void MissingFileLeavesProtectionOffAndSloganEmpty()
    {
        var settings = new SettingsStore(_root).Load();
        Assert.False(settings.ExitProtectionEnabled);
        Assert.False(settings.QuickStopProtectionEnabled);
        Assert.Empty(settings.ExitSlogan);
    }

    [Fact]
    public void OlderSettingsKeepExitProtectionAndLeaveQuickStopUnprotected()
    {
        File.WriteAllText(Path.Combine(_root, "settings.json"),
            """{"exitProtectionEnabled":true,"exitSlogan":"请先保存工作。"}""");
        var settings = new SettingsStore(_root).Load();
        Assert.True(settings.ExitProtectionEnabled);
        Assert.False(settings.QuickStopProtectionEnabled);
        Assert.Equal("请先保存工作。", settings.ExitSlogan);
    }

    [Fact]
    public void ProtectionOptionsAndSloganSurviveRestartIndependently()
    {
        var store = new SettingsStore(_root);
        var settings = new LauncherSettings
        {
            ExitProtectionEnabled = true,
            QuickStopProtectionEnabled = true,
            ExitSlogan = "请先保存工作。"
        };
        store.Save(settings);

        using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(_root, "settings.json")));
        Assert.Equal(3, file.RootElement.EnumerateObject().Count());
        Assert.True(file.RootElement.GetProperty("exitProtectionEnabled").GetBoolean());
        Assert.True(file.RootElement.GetProperty("quickStopProtectionEnabled").GetBoolean());
        Assert.Equal(settings.ExitSlogan, file.RootElement.GetProperty("exitSlogan").GetString());
        Assert.Equal(settings, new SettingsStore(_root).Load());

        var quickStopOnly = settings with { ExitProtectionEnabled = false };
        store.Save(quickStopOnly);
        Assert.Equal(quickStopOnly, new SettingsStore(_root).Load());
    }

    [Fact]
    public void InvalidFileIsReportedWithoutOverwritingIt()
    {
        string path = Path.Combine(_root, "settings.json");
        File.WriteAllText(path, "{");
        Assert.ThrowsAny<JsonException>(() => new SettingsStore(_root).Load());
        Assert.Equal("{", File.ReadAllText(path));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
