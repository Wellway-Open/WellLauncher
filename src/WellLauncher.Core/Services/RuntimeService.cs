using WellLauncher.Core.Interfaces;
using WellLauncher.Core.Models;

namespace WellLauncher.Core.Services;

/// <summary>手动、自动和快捷启动共用同一套版本及参数选择规则。</summary>
public sealed class RuntimeService(SoftwareCatalog catalog, ISoftwareRuntime runtime)
{
    /// <summary>未指定安装时启动默认版本，临时指定版本不会改变默认选择。</summary>
    public void Start(string softwareId, string? installationId = null)
    {
        var software = catalog.Get(softwareId);
        var installation = installationId is null
            ? software.DefaultInstallation
            : software.Installations.First(item => item.InstallationId == installationId);
        Start(software, installation);
    }

    /// <summary>启动器打开时，按安装顺序启动已启用自动启动的软件。</summary>
    public void AutoStart() => StartSelected(settings => settings.AutoStart);

    /// <summary>用户点击快捷启动时，按安装顺序启动已选软件。</summary>
    public void QuickStart() => StartSelected(settings => settings.QuickStart);

    public bool IsRunning(string softwareId) => runtime.IsRunning(softwareId);

    public void Stop(string softwareId) => runtime.Stop(softwareId);

    public void StopAll() => runtime.StopAll();

    private void StartSelected(Func<LaunchSettings, bool> selected)
    {
        foreach (var software in catalog.Items)
        {
            if (selected(software.Settings))
                Start(software, software.DefaultInstallation);
        }
    }

    private void Start(InstalledSoftware software, SoftwareInstallation installation)
    {
        if (runtime.IsRunning(software.SoftwareId))
            return;

        var settings = software.Settings;
        var arguments = settings.DefaultArguments.Length == 0
            ? installation.Manifest.Arguments
            : settings.DefaultArguments;
        runtime.Start(installation, arguments, settings.RedirectOutput, settings.AutoRetry);
    }
}
