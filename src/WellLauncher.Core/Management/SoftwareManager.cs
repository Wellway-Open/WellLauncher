using WellLauncher.Core.Management.Models;
using WellLauncher.Core.Management.Packages;

namespace WellLauncher.Core.Management;

/// <summary>管理本机软件及其各个版本。先变更目录，保存记录成功后再提交目录变更。</summary>
public sealed class SoftwareManager
{
    private readonly SoftwareStore _store;
    private readonly PackageFiles _files;

    public SoftwareManager(string root)
    {
        _store = new SoftwareStore(root);
        _files = new PackageFiles(root);
        Items = _store.Load();
    }

    public IReadOnlyList<InstalledSoftware> Items { get; private set; }

    public InstalledSoftware? Find(string softwareId) =>
        Items.FirstOrDefault(item => item.SoftwareId == softwareId);

    public (PackageManifest Manifest, SoftwareInstallation? Existing) Preview(
        string zipPath, Version launcherVersion, SoftwareInstallation? target = null)
    {
        var manifest = PackageArchive.Read(zipPath);
        if (target != null && manifest.SoftwareId != target.Manifest.SoftwareId)
            throw new InvalidDataException("安装包和选中的软件标识不一致，请重新选择。");
        Compatibility.Check(manifest, launcherVersion);
        return (manifest, FindPackage(Find(manifest.SoftwareId), manifest));
    }

    private static SoftwareInstallation? FindPackage(InstalledSoftware? software, PackageManifest manifest) =>
        software?.Installations.FirstOrDefault(item => item.Manifest.PackageId == manifest.PackageId);

    /// <summary>首次安装自动设为默认。并排安装保留原选择，重复导入同一个包时返回已有安装。</summary>
    public SoftwareInstallation Install(string zipPath, PackageManifest? manifest = null)
    {
        manifest ??= PackageArchive.Read(zipPath);
        var software = Find(manifest.SoftwareId);
        var existing = FindPackage(software, manifest);
        if (existing is not null)
            return existing;

        var installationId = Guid.NewGuid().ToString("N");
        using var change = _files.Deploy(zipPath, installationId, manifest, update: false);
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

        Save(software with { Installations = [.. software.Installations, installation] });
        change.Commit();
        return installation;
    }

    /// <summary>只在新包所属的软件内查找目标，覆盖后保留安装标识、目录和默认选择。</summary>
    public SoftwareInstallation Update(string installationId, string zipPath, PackageManifest? manifest = null)
    {
        manifest ??= PackageArchive.Read(zipPath);
        var software = Get(manifest.SoftwareId);
        var current = software.Installations.First(item => item.InstallationId == installationId);
        using var change = _files.Deploy(zipPath, installationId, manifest, update: true);

        var updated = current with { Manifest = manifest, InstalledAt = DateTimeOffset.Now };
        Save(software with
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
        var software = Get(softwareId);
        var current = software.Installations.First(item => item.InstallationId == installationId);
        using var change = _files.Uninstall(current.InstallationId);

        var remaining = software.Installations.Where(item => item.InstallationId != installationId).ToArray();
        if (remaining.Length == 0)
        {
            Commit(Items.Where(item => item.SoftwareId != softwareId).ToArray());
            change.Commit();
            return;
        }

        var updated = software with { Installations = remaining };
        if (software.DefaultInstallationId == installationId)
            updated = updated with { DefaultInstallationId = updated.LatestInstallation.InstallationId };

        Save(updated);
        change.Commit();
    }

    /// <summary>使用当前列表中的记录，避免用旧的界面数据覆盖新安装的版本。</summary>
    public void SetDefault(string softwareId, string installationId)
    {
        var software = Get(softwareId);
        var selected = software.Installations.First(item => item.InstallationId == installationId);
        Save(software with { DefaultInstallationId = selected.InstallationId });
    }

    public void SetSettings(string softwareId, LaunchSettings settings) =>
        Save(Get(softwareId) with { Settings = settings });

    private InstalledSoftware Get(string softwareId) =>
        Items.First(item => item.SoftwareId == softwareId);

    private void Save(InstalledSoftware software)
    {
        var items = Items.ToList();
        int index = items.FindIndex(item => item.SoftwareId == software.SoftwareId);
        if (index < 0)
            items.Add(software);
        else
            items[index] = software;

        Commit(items);
    }

    private void Commit(IReadOnlyList<InstalledSoftware> items)
    {
        _store.Save(items);
        Items = items;
    }
}
