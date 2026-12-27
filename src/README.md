# Well Launcher 源码

`WellLauncher` 是 WPF 界面项目。`MainWindow.xaml.cs` 负责窗口生命周期和软件库显示。`MainWindow.*.cs` 分别处理对应模块的操作，弹窗放在 `Dialogs`。

`WellLauncher.Core` 包含四个模块。

| 模块 | 入口 | 职责 |
| --- | --- | --- |
| Settings | `SettingsStore` | 读写启动器全局设置 `settings.json` |
| Management | `SoftwareManager` | 校验安装包、管理安装版本，保存软件启动选项和安装记录 `software.json` |
| Runtime | `SoftwareRuntime` | 启停进程、处理重试、获取运行状态和输出 |
| Logging | `LauncherLog` | 将界面和运行时事件按本地日期写入 `logs` 目录 |

主窗口将选中的软件或软件列表交给运行时。运行时读取启动选项，复用安装包路径校验规则。只有软件管理模块修改安装记录和安装目录。

在仓库根目录运行 `dotnet build WellLauncher.slnx` 构建项目，运行 `dotnet test WellLauncher.slnx` 执行[测试](../test/README.md)。进程测试需要 Windows。

## 版本号

发布新版本时，在 [Directory.Build.props](Directory.Build.props) 中修改 `<Version>`，使用三段式版本号（如 `1.0.0`）。启动器和核心库共用此配置，产品版本为 `1.0.0`，文件版本和程序集版本为 `1.0.0.0`。

## 发布 Windows x64 版本

在 Visual Studio 中右键单击 `WellLauncher` 项目，选择“发布”，使用 [win-x64-self-contained](WellLauncher/Properties/PublishProfiles/win-x64-self-contained.pubxml) 配置。也可以在仓库根目录运行以下命令。

```powershell
dotnet publish src/WellLauncher/WellLauncher.csproj -c Release -p:PublishProfile=win-x64-self-contained
```

发布目录为 `src/WellLauncher/bin/Release/net10.0-windows/win-x64/publish/`。此版本随附 .NET 和 WPF 运行时。**每次发布会先清空该目录，包括其中的设置、安装记录、软件和日志。** 请将整个发布目录复制到其他位置后再日常使用，运行其中的 `WellLauncher.exe`。

## 制作 Windows 安装包

先按上一节发布 Windows x64 版本。打包阶段只需 Inno Setup 7，直接使用现有的发布目录，不调用 .NET SDK，也不会清空发布目录。修改源码后，请先重新发布，否则打包的仍是上一次发布的版本。

双击仓库根目录的 [build-installer.cmd](../build-installer.cmd)，或在仓库根目录运行以下命令。

```powershell
.\build-installer.cmd
```

脚本会在当前用户和系统的常用安装目录以及 `PATH` 中查找 `ISCC.exe`。如果 Inno Setup 安装在自定义路径，可以只在当前 PowerShell 窗口指定编译器。

```powershell
$env:ISCC_PATH = 'D:\Tools\Inno Setup 7\ISCC.exe'
.\build-installer.cmd
```

也可以直接用 Inno Setup 打开 [installer/WellLauncher.iss](../installer/WellLauncher.iss) 并编译。两种方式都会读取已发布的 `WellLauncher.exe` 的 `ProductVersion`，生成 `artifacts\installer\WellLauncher-<版本号>-win-x64-Setup.exe`。

安装程序要求管理员权限，默认使用运行安装程序的账户的个人程序目录，允许更改路径。启动器需要在安装目录内写入设置、日志和软件包。安装程序提供开始菜单快捷方式和可选的桌面快捷方式，包含运行时和两份许可证，排除调试符号、个人设置、安装记录、软件库和日志。
