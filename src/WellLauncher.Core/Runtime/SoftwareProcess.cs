using System.Diagnostics;
using System.Text;
using WellLauncher.Core.Logging;
using WellLauncher.Core.Management.Models;
using WellLauncher.Core.Management.Packages;

namespace WellLauncher.Core.Runtime;

/// <summary>管理一次启动的进程、输出与异常重试。手动停止后不再重试。</summary>
internal sealed class SoftwareProcess
{
    private readonly StringBuilder _output = new();
    private readonly object _gate = new();
    private readonly LauncherLog _log;
    private Process? _process;
    private bool _stopped;
    private bool _exitLogged;

    public SoftwareInstallation Installation { get; }
    public bool Running { get { lock (_gate) return _process != null; } }
    public string Output { get { lock (_output) return _output.ToString(); } }

    public SoftwareProcess(string root, SoftwareInstallation installation, LaunchSettings settings, LauncherLog log)
    {
        _log = log;
        Installation = installation;
        bool redirectOutput = settings.RedirectOutput;
        var manifest = installation.Manifest;
        string directory = PackagePaths.DirectoryFor(root, installation.InstallationId);
        var info = new ProcessStartInfo
        {
            FileName = Path.Combine(directory, PackagePaths.Relative(manifest.EntryPoint)),
            WorkingDirectory = PackagePaths.WorkingDirectory(directory, manifest.WorkingDirectory),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = redirectOutput,
            RedirectStandardError = redirectOutput,
            StandardOutputEncoding = redirectOutput ? Encoding.UTF8 : null,
            StandardErrorEncoding = redirectOutput ? Encoding.UTF8 : null
        };
        var arguments = settings.DefaultArguments.Length == 0 ? manifest.Arguments : settings.DefaultArguments;
        foreach (string argument in arguments)
            info.ArgumentList.Add(argument);

        Start(info, settings.AutoRetry);
    }

    private void Start(ProcessStartInfo info, bool retry)
    {
        Process process;
        try { process = Process.Start(info) ?? throw new InvalidOperationException("未能创建进程。"); }
        catch (Exception ex)
        {
            Log($"启动失败 · {ex.GetType().Name}");
            throw;
        }
        _process = process;
        _exitLogged = false;
        Log($"已启动 · PID {process.Id}");
        Write($"已启动 {Installation.Manifest.Name}  {Installation.Manifest.Version}   ·   PID {process.Id}");
        _ = ObserveAsync(process, info, retry);
    }

    private async Task ObserveAsync(Process process, ProcessStartInfo info, bool retry)
    {
        try
        {
            Task output = info.RedirectStandardOutput
                ? Task.WhenAll(ReadAsync(process.StandardOutput), ReadAsync(process.StandardError))
                : Task.CompletedTask;
            await process.WaitForExitAsync().ConfigureAwait(false);
            LogExit(process);
            await Task.WhenAny(output, Task.Delay(1000)).ConfigureAwait(false);
            int code = process.ExitCode;
            Write($"进程已结束   ·   退出码 {code}");
            if (retry && code != 0)
            {
                await Task.Delay(1500).ConfigureAwait(false);
                lock (_gate)
                {
                    if (!_stopped)
                    {
                        Log($"异常退出后重试 · 原 PID {process.Id}");
                        Write("正在重试启动…");
                        Start(info, false);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Write(ex.Message);
        }
        finally
        {
            lock (_gate)
            {
                if (_process == process)
                    _process = null;
                process.Dispose();
            }
        }
    }

    public void Stop()
    {
        lock (_gate)
        {
            _stopped = true;
            if (_process is null)
                return;
            Log($"请求停止 · PID {_process.Id}");
            try
            {
                if (!_process.HasExited && (!_process.CloseMainWindow() || !_process.WaitForExit(1000)))
                {
                    _process.Kill(entireProcessTree: true);
                    _process.WaitForExit(1000);
                }
            }
            catch (InvalidOperationException) { } // 已自行退出
            if (_process.HasExited)
                LogExit(_process);
            else
                Log($"等待停止超时 · PID {_process.Id}");
        }
    }

    // 退出启动器时不能依赖后台任务完成记录。停止和自然退出共用同一条结束记录。
    private void LogExit(Process process)
    {
        lock (_gate)
        {
            if (_exitLogged)
                return;
            Log($"已结束 · PID {process.Id} · 退出码 {process.ExitCode}");
            _exitLogged = true;
        }
    }

    private void Log(string message) =>
        _log.Write("进程", $"{Installation.Manifest.Name} v{Installation.Manifest.Version} · {message}");

    private async Task ReadAsync(StreamReader reader)
    {
        var buffer = new char[2048];
        try
        {
            int count;
            while ((count = await reader.ReadAsync(buffer).ConfigureAwait(false)) > 0)
                Append(new string(buffer, 0, count));
        }
        catch (ObjectDisposedException) { }
        catch (IOException ex) { Write(ex.Message); }
    }

    private void Write(string message) => Append($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");

    private void Append(string text)
    {
        lock (_output)
        {
            _output.Append(text);
            if (_output.Length > 65536)
                _output.Remove(0, _output.Length - 65536);
        }
    }
}
