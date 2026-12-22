using WellLauncher.Core.Models;

namespace WellLauncher.Core.Interfaces;

/// <summary>由基础设施层负责读取安装包、处理磁盘文件和保留用户数据。</summary>
public interface IPackageFiles
{
    /// <summary>读取 ZIP 根目录的清单。</summary>
    PackageManifest ReadManifest(string zipPath);

    /// <summary>将已确认的安装包解压到独立目录。</summary>
    IInstallationChange Install(string zipPath, string installationId, PackageManifest manifest);

    /// <summary>覆盖指定安装目录，跳过保留路径下已有的文件。</summary>
    IInstallationChange Update(string zipPath, string installationId, PackageManifest manifest);

    /// <summary>仅移除指定的安装目录。</summary>
    IInstallationChange Uninstall(string installationId);
}

/// <summary>目录切换后才保存本机清单。若清单未保存，释放时恢复原目录。</summary>
public interface IInstallationChange : IDisposable
{
    string InstallDirectory { get; }
    void Commit();
}
