using WellLauncher.Core.Interfaces;

namespace WellLauncher.Infrastructure;

/// <summary>先将旧目录移到同级备份位置。目录切换或清单保存失败时撤销本次操作。</summary>
internal sealed class DirectoryChange : IInstallationChange
{
    public string InstallDirectory { get; }
    private readonly string? _backup;
    private readonly bool _hasNewFiles;
    private bool _committed;

    public DirectoryChange(string path, string? staging, bool backup)
    {
        InstallDirectory = path;
        if (backup)
        {
            _backup = path + ".old-" + Guid.NewGuid().ToString("N");
            Directory.Move(path, _backup);
        }
        if (staging is null)
            return;

        try
        {
            Directory.Move(staging, path);
            _hasNewFiles = true;
        }
        catch
        {
            if (_backup is not null)
                Directory.Move(_backup, path);
            throw;
        }
    }

    public void Commit() => _committed = true;

    public void Dispose()
    {
        if (!_committed)
        {
            if (_hasNewFiles)
                Directory.Delete(InstallDirectory, true);
            if (_backup is not null)
                Directory.Move(_backup, InstallDirectory);
        }
        else if (_backup is not null)
        {
            // 记录已保存。备份被占用时保留备份，不回退成功的安装。
            try { Directory.Delete(_backup, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
