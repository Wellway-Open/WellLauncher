using WellLauncher.Core.Logging;
using WellLauncher.Core.Management.Models;

namespace WellLauncher.Core.Runtime;

/// <summary>在启动器线程管理每款软件最近一次启动的进程。手动、自动和快捷启动共用相同规则。</summary>
public sealed class SoftwareRuntime(string root, LauncherLog? log = null)
{
    private readonly LauncherLog _log = log ?? new LauncherLog(root);
    private readonly Dictionary<string, SoftwareProcess> _runs = [];

    public int RunningCount => _runs.Values.Count(run => run.Running);

    public SoftwareInstallation? RunningInstallation(string softwareId) =>
        _runs.GetValueOrDefault(softwareId) is { Running: true } run ? run.Installation : null;

    public bool IsRunning(string softwareId) => RunningInstallation(softwareId) != null;

    public string GetOutput(string softwareId) => _runs.GetValueOrDefault(softwareId)?.Output ?? "";

    public void Start(InstalledSoftware software, string? installationId = null)
    {
        if (IsRunning(software.SoftwareId))
            return;

        var installation = installationId == null
            ? software.DefaultInstallation
            : software.Installations.First(item => item.InstallationId == installationId);
        _runs[software.SoftwareId] = new SoftwareProcess(root, installation, software.Settings, _log);
    }

    public void AutoStart(IEnumerable<InstalledSoftware> items)
    {
        foreach (var software in items.Where(item => item.Settings.AutoStart))
            Start(software);
    }

    public void QuickStart(IEnumerable<InstalledSoftware> items)
    {
        foreach (var software in items.Where(item => item.Settings.QuickStart))
            Start(software);
    }

    public void Stop(string softwareId) => _runs.GetValueOrDefault(softwareId)?.Stop();

    public void StopAll()
    {
        foreach (var run in _runs.Values)
            run.Stop();
    }
}
