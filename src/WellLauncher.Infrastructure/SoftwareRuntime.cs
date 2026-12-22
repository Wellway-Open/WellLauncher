using System.Diagnostics;
using System.Text;
using WellLauncher.Core.Interfaces;
using WellLauncher.Core.Models;

namespace WellLauncher.Infrastructure;

/// <summary>每款软件只保留最近一次启动的进程与输出。调用方在同一线程发起启动和停止。</summary>
public sealed class SoftwareRuntime(string root) : ISoftwareRuntime
{
    private readonly Dictionary<string, Run> _runs = [];

    public bool IsRunning(string softwareId) => _runs.GetValueOrDefault(softwareId)?.Running == true;

    public SoftwareInstallation? LastInstallation(string softwareId) =>
        _runs.GetValueOrDefault(softwareId)?.Installation;

    public string GetOutput(string softwareId) => _runs.GetValueOrDefault(softwareId)?.Output ?? "";

    public void Start(SoftwareInstallation installation, IReadOnlyList<string> arguments,
        bool redirectOutput, bool autoRetry)
    {
        var manifest = installation.Manifest;
        string directory = PackagePaths.DirectoryFor(root, installation.InstallationId);
        var info = new ProcessStartInfo
        {
            FileName = Path.Combine(directory, PackagePaths.Relative(manifest.EntryPoint)),
            WorkingDirectory = PackagePaths.WorkingDirectory(directory, manifest.WorkingDirectory),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = redirectOutput,
            RedirectStandardError = redirectOutput
        };
        foreach (string argument in arguments)
            info.ArgumentList.Add(argument);

        var run = new Run(installation);
        run.Start(info, autoRetry);
        _runs[manifest.SoftwareId] = run;
    }

    public void Stop(string softwareId) => _runs.GetValueOrDefault(softwareId)?.Stop();

    public void StopAll()
    {
        foreach (var run in _runs.Values)
            run.Stop();
    }

    private sealed class Run(SoftwareInstallation installation)
    {
        private readonly StringBuilder _output = new();
        private readonly object _gate = new();
        private Process? _process;
        private bool _stopped;

        public SoftwareInstallation Installation => installation;
        public bool Running { get { lock (_gate) return _process != null; } }
        public string Output { get { lock (_output) return _output.ToString(); } }

        public void Start(ProcessStartInfo info, bool retry)
        {
            var process = Process.Start(info) ?? throw new InvalidOperationException("未能创建进程。");
            _process = process;
            Write($"已启动 {installation.Manifest.Name}  {installation.Manifest.Version}   ·   PID {process.Id}");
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
                if (_process is null || _process.HasExited)
                    return;
                try
                {
                    if (!_process.CloseMainWindow() || !_process.WaitForExit(1000))
                        _process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException) { } // 已自行退出
            }
        }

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
}
