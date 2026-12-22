using WellLauncher.Core.Models;

namespace WellLauncher.Core.Interfaces;

/// <summary>读写本机软件列表。首次使用时返回空列表。</summary>
public interface ISoftwareStore
{
    IReadOnlyList<InstalledSoftware> Load();

    void Save(IReadOnlyList<InstalledSoftware> software);
}
