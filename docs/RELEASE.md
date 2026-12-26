# 瓦维启动器新版发布清单

适用于 Windows x64 自包含、多文件版本。本文以 `1.0.0` 升级到 `1.1.0` 为例。请在仓库根目录打开 PowerShell，按顺序执行。任一步失败，先解决问题再继续。

**先用 .NET 发布，再用 Inno Setup 打包。** 打包只读取上次发布的文件。改过源码或版本号后，必须重新发布，才能把改动带进安装包。

## 1. 确定版本号

- [ ] 确认已安装 Git、支持 .NET 10 的 SDK 和 Inno Setup 7。
- [ ] 用 `git status -sb` 确认当前分支为 `main`，核对本次准备发布的改动。
- [ ] 修改 [src/Directory.Build.props](../src/Directory.Build.props) 中唯一的 `<Version>`，例如 `<Version>1.1.0</Version>`。

| 本次改动 | 从 `1.0.0` 升级到 |
| --- | --- |
| 修复问题 | `1.0.1` |
| 新增向后兼容的功能 | `1.1.0` |
| 引入不兼容的变更 | `2.0.0` |

读取刚设置的版本号。后续命令会复用这两个变量，换了 PowerShell 窗口请重新执行。

```powershell
$version = ([xml](Get-Content -Raw -Encoding UTF8 .\src\Directory.Build.props)).Project.PropertyGroup.Version
$tag = "v$version"
git tag --list $tag
```

如果输出了同名标签，先核对该版本是否已发布，避免覆盖已有标签。

## 2. 运行测试

```powershell
dotnet test WellLauncher.slnx -c Release
```

- [ ] 确认构建成功，测试全部通过。

## 3. 提交并推送源码

先将本次发布涉及的其他源码和文档加入暂存区，再核对版本文件及完整提交清单。

```powershell
git add src/Directory.Build.props
git diff --cached --stat
git diff --cached --check
```

- [ ] 确认没有混入本机设置、日志、软件库、密钥或编译产物。

```powershell
git commit -m "Release $tag"
git push origin main
git status --short
$releaseCommit = git rev-parse HEAD
$releaseCommit
```

- [ ] 确认推送成功、工作区干净，记下 `$releaseCommit` 输出的提交哈希。稍后给这个提交打标签。

## 4. 发布 Windows x64 程序

> **默认发布目录会被清空。** 关闭从该目录运行的启动器，将需要保留的 `settings.json`、`software.json`、`packages\` 和 `logs\` 备份到其他位置。

在 Visual Studio 中右键单击 `WellLauncher` 项目，选择「发布」→ [win-x64-self-contained](../src/WellLauncher/Properties/PublishProfiles/win-x64-self-contained.pubxml) →「发布」。也可以直接执行以下命令，二选一即可。

```powershell
dotnet publish src/WellLauncher/WellLauncher.csproj -c Release -p:PublishProfile=win-x64-self-contained
```

发布成功后检查主程序的产品版本和文件版本。

```powershell
$publishDir = '.\src\WellLauncher\bin\Release\net10.0-windows\win-x64\publish'
(Get-Item "$publishDir\WellLauncher.exe").VersionInfo | Format-List ProductVersion, FileVersion
```

- [ ] 示例版本的 `ProductVersion` 应为 `1.1.0`，`FileVersion` 应为 `1.1.0.0`。
- [ ] 确认目录中包含 `coreclr.dll`、`PresentationFramework.dll`、`LICENSE` 和 `LICENSE.en`。

## 5. 制作安装包

运行 [build-installer.cmd](../build-installer.cmd)，或用 Inno Setup 打开 [WellLauncher.iss](../installer/WellLauncher.iss) 并编译。

```powershell
.\build-installer.cmd
```

如果找不到编译器，按实际安装路径设置 `$env:ISCC_PATH`，例如 `$env:ISCC_PATH = 'D:\Tools\Inno Setup 7\ISCC.exe'`，然后重试。

- [ ] 确认编译成功。安装包名称取自已发布 EXE 的 `ProductVersion`。本例应生成 `artifacts\installer\WellLauncher-1.1.0-win-x64-Setup.exe`。
- [ ] 核对本次安装包的文件名和生成时间，防止选中目录里的旧版本。

```powershell
$installer = ".\artifacts\installer\WellLauncher-$version-win-x64-Setup.exe"
Get-Item $installer | Select-Object Name, LastWriteTime, Length
Get-FileHash $installer -Algorithm SHA256
```

## 6. 验证安装包

使用独立测试目录或虚拟机。覆盖安装和卸载测试使用可丢弃的测试数据。

- [ ] 在未预装 .NET 桌面运行时的 Windows x64 环境全新安装，确认可以启动。
- [ ] 检查安装版本、开始菜单快捷方式和可选的「瓦维启动器」桌面快捷方式。
- [ ] 测试软件安装、启动、停止、快捷启动和快捷关闭，检查验证码及日志。
- [ ] 在旧版上覆盖安装，确认原有设置、软件列表和已安装软件仍可用。
- [ ] 验证卸载流程。

如果需要修改代码，重新测试、提交并记下新的提交哈希，再重新发布、打包和验证。

## 7. 给已验证的提交打标签

先核对第 3 步记录的提交。若已更换 PowerShell 窗口，请重新读取版本变量，并用记录的哈希设置 `$releaseCommit`。

```powershell
git show -s --oneline $releaseCommit
git tag -a $tag $releaseCommit -m "Release $tag"
git push origin $tag
```

- [ ] 确认标签推送成功，示例标签为 `v1.1.0`。

## 8. 发布 GitHub Release

在 GitHub 仓库的 **Releases** 页面新建发布，填写以下内容。

| 字段 | 示例 |
| --- | --- |
| 标签 | 选择刚推送的 `v1.1.0` |
| 标题 | 瓦维启动器 v1.1.0 |
| 更新说明 | 列出新增功能、修复的问题和升级注意事项，可附上第 5 步的 SHA-256 |
| 附件 | 上传第 6 步验证过的 `WellLauncher-1.1.0-win-x64-Setup.exe` |

- [ ] 核对标签、标题和附件版本一致后，点击「Publish release」。
- [ ] 从发布页面下载安装包，核对 SHA-256 与第 5 步的结果一致。
