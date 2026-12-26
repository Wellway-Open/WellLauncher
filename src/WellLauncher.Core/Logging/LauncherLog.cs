using System.Diagnostics;
using System.Globalization;

namespace WellLauncher.Core.Logging;

/// <summary>按本地日期追加 UTF-8 日志。每次写完即关闭文件，退出时无需额外刷新。</summary>
public sealed class LauncherLog(string root)
{
    private readonly string _folder = Path.Combine(root, "logs");
    private readonly Lock _gate = new();

    public void Write(string category, string message)
    {
        lock (_gate)
        {
            try
            {
                var now = DateTimeOffset.Now;
                string file = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".log";
                string time = now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture);
                string line = $"[{time}] [{category}] {message}".ReplaceLineEndings(" ");
                Directory.CreateDirectory(_folder);
                File.AppendAllText(Path.Combine(_folder, file), line + Environment.NewLine);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // 日志目录只读或文件被占用时，仍允许启动和停止软件。
                Trace.TraceWarning("无法写入启动器日志：{0}", ex.Message);
            }
        }
    }
}
