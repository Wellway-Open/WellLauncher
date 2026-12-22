using WellLauncher.Core.Interfaces;
using WellLauncher.Core.Models;

namespace WellLauncher.Core.Services;

/// <summary>管理并排安装、定向覆盖和单个版本的卸载。文件操作完成后再登记本机记录。</summary>
public sealed class PackageService(SoftwareCatalog catalog, IPackageFiles files)
{
    /// <summary>首次安装自动设为默认。并排安装保留原选择，重复导入同一个包时返回已有安装。</summary>
    public SoftwareInstallation Install(string zipPath, PackageManifest? manifest = null)
    {
        manifest ??= files.ReadManifest(zipPath);
        var software = catalog.Find(manifest.SoftwareId);
        var existing = software?.Installations.FirstOrDefault(item => item.Manifest.PackageId == manifest.PackageId);
        if (existing is not null)
            return existing;

        var installationId = Guid.NewGuid().ToString("N");
        using var change = files.Install(zipPath, installationId, manifest);
        var installation = new SoftwareInstallation
        {
            InstallationId = installationId,
            InstallDirectory = change.InstallDirectory,
            Manifest = manifest,
            InstalledAt = DateTimeOffset.Now
        };

        software ??= new InstalledSoftware
        {
            SoftwareId = manifest.SoftwareId,
            DefaultInstallationId = installationId,
            Installations = [],
            Settings = new LaunchSettings
            {
                DefaultArguments = [],
                AutoStart = false,
                QuickStart = false,
                AutoRetry = false,
                RedirectOutput = false
            }
        };

        catalog.Save(software with { Installations = [.. software.Installations, installation] });
        change.Commit();
        return installation;
    }

    /// <summary>只在新包所属的软件内查找目标，覆盖后保留安装标识、目录和默认选择。</summary>
    public SoftwareInstallation Update(string installationId, string zipPath, PackageManifest? manifest = null)
    {
        manifest ??= files.ReadManifest(zipPath);
        var software = catalog.Get(manifest.SoftwareId);
        var current = software.Installations.First(item => item.InstallationId == installationId);
        using var change = files.Update(zipPath, installationId, manifest);

        var updated = current with { Manifest = manifest, InstalledAt = DateTimeOffset.Now };
        catalog.Save(software with
        {
            Installations = software.Installations
                .Select(item => item.InstallationId == installationId ? updated : item).ToArray()
        });
        change.Commit();
        return updated;
    }

    /// <summary>卸载默认版本时改用剩余最高版本，卸载最后一份安装时移除软件记录。</summary>
    public void Uninstall(string softwareId, string installationId)
    {
        var software = catalog.Get(softwareId);
        var current = software.Installations.First(item => item.InstallationId == installationId);
        using var change = files.Uninstall(current.InstallationId);

        var remaining = software.Installations.Where(item => item.InstallationId != installationId).ToArray();
        if (remaining.Length == 0)
        {
            catalog.Remove(softwareId);
            change.Commit();
            return;
        }

        var updated = software with { Installations = remaining };
        if (software.DefaultInstallationId == installationId)
            updated = updated with { DefaultInstallationId = updated.LatestInstallation.InstallationId };

        catalog.Save(updated);
        change.Commit();
    }
}
