using System.Runtime.InteropServices;
using WellLauncher.Core.Management.Models;

namespace WellLauncher.Core.Management.Packages;

/// <summary>在确认安装前检查目标平台。第三方前置组件由用户在确认窗口中核对。</summary>
internal static class Compatibility
{
    public static void Check(PackageManifest manifest, Version launcherVersion)
    {
        if (!OperatingSystem.IsWindows() || Environment.OSVersion.Version < Version.Parse(manifest.MinimumOsVersion))
            throw new NotSupportedException($"需要 Windows {manifest.MinimumOsVersion} 或更高版本。");
        if (launcherVersion < Version.Parse(manifest.MinimumLauncherVersion))
            throw new NotSupportedException($"请先将 Well Launcher 升级至 {manifest.MinimumLauncherVersion} 或更高版本。");

        bool supported = manifest.RuntimeIdentifier switch
        {
            "win-x86" => true,
            "win-x64" => RuntimeInformation.OSArchitecture == Architecture.X64 ||
                         RuntimeInformation.OSArchitecture == Architecture.Arm64 && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000),
            "win-arm64" => RuntimeInformation.OSArchitecture == Architecture.Arm64,
            _ => false
        };
        if (!supported)
            throw new NotSupportedException($"当前设备不支持 {manifest.RuntimeIdentifier} 安装包。");
    }
}
