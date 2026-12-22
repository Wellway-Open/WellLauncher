using WellLauncher.Core.Interfaces;
using WellLauncher.Core.Models;

namespace WellLauncher.Core.Services;

/// <summary>维护本机软件列表，按首次安装顺序保存。</summary>
public sealed class SoftwareCatalog(ISoftwareStore store)
{
    public IReadOnlyList<InstalledSoftware> Items { get; private set; } = store.Load();

    public InstalledSoftware? Find(string softwareId) =>
        Items.FirstOrDefault(item => item.SoftwareId == softwareId);

    /// <summary>使用当前列表中的记录，避免用旧的界面数据覆盖新安装的版本。</summary>
    public void SetDefault(string softwareId, string installationId)
    {
        var software = Get(softwareId);
        var selected = software.Installations.First(item => item.InstallationId == installationId);
        Save(software with { DefaultInstallationId = selected.InstallationId });
    }

    public void SetSettings(string softwareId, LaunchSettings settings) =>
        Save(Get(softwareId) with { Settings = settings });

    internal InstalledSoftware Get(string softwareId) =>
        Items.First(item => item.SoftwareId == softwareId);

    internal void Save(InstalledSoftware software)
    {
        var items = Items.ToList();
        int index = items.FindIndex(item => item.SoftwareId == software.SoftwareId);
        if (index < 0)
            items.Add(software);
        else
            items[index] = software;

        Commit(items);
    }

    internal void Remove(string softwareId) =>
        Commit(Items.Where(item => item.SoftwareId != softwareId).ToArray());

    private void Commit(IReadOnlyList<InstalledSoftware> items)
    {
        store.Save(items);
        Items = items;
    }
}
