using WellLauncher.Core.Models;

namespace WellLauncher.Core.Interfaces;

/// <summary>由基础设施层按软件标识管理本次启动器会话中的进程。</summary>
public interface ISoftwareRuntime
{
    bool IsRunning(string softwareId);

    /// <summary>在指定安装目录下按清单中的入口和工作目录启动程序。</summary>
    void Start(SoftwareInstallation installation, IReadOnlyList<string> arguments, bool redirectOutput, bool autoRetry);

    void Stop(string softwareId);

    void StopAll();
}
