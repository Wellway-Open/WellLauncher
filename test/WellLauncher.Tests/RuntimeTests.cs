using WellLauncher.Core.Management.Models;
using WellLauncher.Core.Runtime;
using Xunit;

namespace WellLauncher.Tests;

public sealed class RuntimeTests : TestLibrary
{
    private string[] LogLines() => Directory.GetFiles(Path.Combine(Root, "logs"), "*.log")
        .Order().SelectMany(File.ReadAllLines).ToArray();

    private SoftwareInstallation InstallCommand(string version, params string[] arguments) =>
        Manager.Install(Pack(version, exe: File.ReadAllBytes(Path.Combine(Environment.SystemDirectory, "cmd.exe")),
            arguments: arguments));

    private async Task<string> WaitForExit(SoftwareRuntime runtime)
    {
        for (int i = 0; i < 200 && runtime.IsRunning(Id); i++)
            await Task.Delay(50);
        Assert.False(runtime.IsRunning(Id));
        return runtime.GetOutput(Id);
    }

    [Fact]
    public async Task ManualAndBatchLaunchShareSettingsAndDoNotChangeDefault()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var first = InstallCommand("1.0.0", "/d", "/c", "echo first");
        var other = InstallCommand("2.0.0", "/d", "/c", "echo --demo");
        var runtime = new SoftwareRuntime(Root);
        runtime.AutoStart(Manager.Items);
        runtime.QuickStart(Manager.Items);
        Assert.Empty(runtime.GetOutput(Id));

        Manager.SetSettings(Id, Current.Settings with { RedirectOutput = true });
        runtime.Start(Current, other.InstallationId);
        Assert.Contains("--demo", await WaitForExit(runtime));
        Assert.Equal(first, Current.DefaultInstallation);

        File.WriteAllText(Path.Combine(first.InstallDirectory, "args.cmd"), "@echo [%~1]");
        Manager.SetSettings(Id, Current.Settings with
        {
            AutoStart = true, QuickStart = true, DefaultArguments = ["/d", "/c", "args.cmd", "Player One"]
        });
        runtime.AutoStart(Manager.Items);
        Assert.Contains("[Player One]", await WaitForExit(runtime));
        runtime.QuickStart(Manager.Items);
        Assert.Contains("[Player One]", await WaitForExit(runtime));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailedProcessRetriesOnlyOnceUnlessStopped(bool stop)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var item = InstallCommand("1.0.0", "/d", "/c", "exit 7");
        InstallCommand("2.0.0", "/d", "/c", "exit 0");
        Manager.SetSettings(Id, Current.Settings with { AutoRetry = true });
        var runtime = new SoftwareRuntime(Root);
        runtime.Start(Current);
        runtime.Start(Current, Current.LatestInstallation.InstallationId);
        Assert.Equal(item, runtime.RunningInstallation(Id));
        Assert.Equal(1, runtime.RunningCount);
        if (stop)
            runtime.StopAll();
        var output = await WaitForExit(runtime);
        Assert.Equal(0, runtime.RunningCount);
        Assert.Equal(stop ? 1 : 2, output.Split("已启动").Length - 1);
        var lines = LogLines();
        Assert.Equal(stop ? 1 : 2, lines.Count(line => line.Contains("已启动 · PID")));
        Assert.Equal(stop ? 1 : 2, lines.Count(line => line.Contains("已结束 · PID")));
        Assert.Equal(!stop, lines.Any(line => line.Contains("异常退出后重试")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WindowsProcessCapturesUtf8OnlyWhenRedirected(bool redirectOutput)
    {
        if (!OperatingSystem.IsWindows())
            return;
        var item = InstallCommand("1.0.0", "/d", "/c", "type stdout.txt & type stderr.txt 1>&2");
        // 用无 BOM 的 UTF-8 文件提供原始字节，避免 echo 受系统代码页影响。
        File.WriteAllText(Path.Combine(item.InstallDirectory, "stdout.txt"), "标准输出 ✓");
        File.WriteAllText(Path.Combine(item.InstallDirectory, "stderr.txt"), "错误输出 ⚠");
        Manager.SetSettings(Id, Current.Settings with { RedirectOutput = redirectOutput });
        var runtime = new SoftwareRuntime(Root);
        runtime.Start(Current);
        string output = await WaitForExit(runtime);
        var lines = LogLines();
        var started = Assert.Single(lines, line => line.Contains("已启动 · PID"));
        var ended = Assert.Single(lines, line => line.Contains("已结束 · PID"));
        Assert.Contains("示例软件 v1.0.0", started);
        Assert.Contains("PID " + started.Split("PID ").Last() + " · 退出码 0", ended);
        Assert.DoesNotContain(lines, line => line.Contains("stdout.txt") || line.Contains("标准输出") || line.Contains("错误输出"));
        if (redirectOutput)
        {
            Assert.Contains("标准输出 ✓", output);
            Assert.Contains("错误输出 ⚠", output);
        }
        else
        {
            Assert.DoesNotContain("标准输出", output);
            Assert.DoesNotContain("错误输出", output);
        }
    }
}
