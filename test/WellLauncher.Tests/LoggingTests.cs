using WellLauncher.Core.Logging;
using Xunit;

namespace WellLauncher.Tests;

public sealed class LoggingTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("WellLauncher.Logs-").FullName;

    [Fact]
    public void ConcurrentWritesAndRestartAppendOneLinePerEvent()
    {
        var log = new LauncherLog(_root);
        Parallel.For(0, 50, i => log.Write("进程", $"事件 {i}\r\n第二行"));
        new LauncherLog(_root).Write("启动器", "重新启动");

        var files = Directory.GetFiles(Path.Combine(_root, "logs"), "*.log");
        Assert.All(files, path => Assert.Matches(@"^\d{4}-\d{2}-\d{2}\.log$", Path.GetFileName(path)));
        var lines = files.SelectMany(File.ReadAllLines).ToArray();
        Assert.Equal(51, lines.Distinct().Count());
        Assert.Equal(50, lines.Count(line => line.EndsWith(" 第二行")));
        Assert.Single(lines, line => line.Contains("[启动器] 重新启动"));
    }

    [Fact]
    public void UnwritableFolderDoesNotBlockActionsOrLaterWrites()
    {
        var log = new LauncherLog(_root);
        var path = Path.Combine(_root, "logs");
        File.WriteAllText(path, "已有文件");
        log.Write("操作", "保存设置");
        Assert.Equal("已有文件", File.ReadAllText(path));
        File.Delete(path);
        log.Write("操作", "恢复写入");
        Assert.Contains("恢复写入", File.ReadAllText(Assert.Single(Directory.GetFiles(path))));
    }

    public void Dispose() => Directory.Delete(_root, true);
}
