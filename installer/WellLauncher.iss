; 指定相对于本脚本的 Windows x64 发布目录。打包前须先发布，脚本只读取该目录。
#define PublishDir "..\src\WellLauncher\bin\Release\net10.0-windows\win-x64\publish\"
; 从已发布的 WellLauncher.exe 读取三段式产品版本号，供安装向导和安装包文件名使用。
#define AppVersion GetStringFileInfo(AddBackslash(SourcePath) + PublishDir + "WellLauncher.exe", "ProductVersion")

; 设置安装程序的产品信息、安装方式和输出位置。
[Setup]
; 用固定标识识别同一款软件的不同版本，升级时应保持不变。
AppId=Wellway.WellLauncher
; 在安装向导和系统应用列表中显示产品名称 Well Launcher。
AppName=Well Launcher
; 将主程序的版本号作为安装向导和系统应用列表中的产品版本。
AppVersion={#AppVersion}
; 为安装包 EXE 的四段式文件版本号补上末尾的 0。
VersionInfoVersion={#AppVersion}.0
; 在系统应用列表中显示软件发布者。
AppPublisher=上海瓦维科技有限公司
; 检查启动器在当前会话中创建的同名互斥体，提示用户先关闭正在运行的启动器。
AppMutex=Local\Wellway.WellLauncher
; 使用现代风格的安装向导。
WizardStyle=modern
; 使用仓库中的 ICO 文件作为安装包 EXE 的图标。
SetupIconFile=..\src\WellLauncher\Assets\WellLauncher.ico
; 在系统卸载列表中显示已安装的 WellLauncher.exe 的图标。
UninstallDisplayIcon={app}\WellLauncher.exe
; 以当前用户的权限安装，安装程序不主动请求管理员权限。
PrivilegesRequired=lowest
; 默认安装到当前用户的程序目录下，方便启动器在 EXE 旁保存设置、日志和软件包。
DefaultDirName={userpf}\WellLauncher
; 显示安装目录选择页，允许用户更改默认位置。
DisableDirPage=no
; 判断编译器是否为 Inno Setup 7.0 或更高版本。
#if Ver >= EncodeVer(7, 0, 0)
; 生成原生 x64 安装程序，默认在兼容 x64 的系统上使用 64 位安装模式。
SetupArchitecture=x64
; 较早版本的编译器使用下方两项配置限制目标系统并指定安装模式。
#else
; 仅允许在支持 x64 应用的 Windows 系统上运行安装程序。
ArchitecturesAllowed=x64compatible
; 使用 64 位安装模式，按 64 位规则解析系统目录和注册表视图。
ArchitecturesInstallIn64BitMode=x64compatible
; 结束编译器版本判断，以下设置在两个分支中都生效。
#endif
; 使用 LZMA2 算法压缩安装文件。
Compression=lzma2
; 启用固实压缩，将多个文件一起压缩，安装时仍还原各个文件。
SolidCompression=yes
; 将生成的安装包保存到仓库根目录下的 artifacts\installer 文件夹。
OutputDir=..\artifacts\installer
; 用产品名、版本号和目标架构组成文件名，编译器自动添加 .exe 扩展名。
OutputBaseFilename=WellLauncher-{#AppVersion}-win-x64-Setup

; 指定安装向导支持的界面语言。
[Languages]
; 检查本机 Inno Setup 是否提供简体中文语言文件。
#if FileExists(CompilerPath + "Languages\ChineseSimplified.isl")
; 找到语言文件时，将简体中文加入安装向导的语言列表。
Name: "zhCN"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
; 结束语言文件检查，缺少简体中文时仍可使用英文。
#endif
; 始终加载 Inno Setup 自带的英文界面。
Name: "en"; MessagesFile: "compiler:Default.isl"

; 指定需要打包的文件及其安装位置。
[Files]
; 递归复制发布目录到用户选择的安装目录，覆盖同名程序文件时不比较版本。
; 排除 PDB 调试符号、启动器设置、安装记录、日志和已安装的软件，避免带入本机数据。
Source: "{#PublishDir}*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs; Excludes: "*.pdb,\settings.json,\software.json,\logs\*,\packages\*"

; 定义安装时可由用户选择的附加任务。
[Tasks]
; 添加默认不勾选的“创建桌面快捷方式”选项，供下方 desktopicon 任务引用。
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

; 设置快捷方式的名称、位置和目标程序。
[Icons]
; 在当前用户的开始菜单中创建“瓦维启动器”，指向安装目录中的主程序。
Name: "{autoprograms}\瓦维启动器"; Filename: "{app}\WellLauncher.exe"
; 仅当用户勾选 desktopicon 选项时，在桌面创建同名快捷方式。
Name: "{autodesktop}\瓦维启动器"; Filename: "{app}\WellLauncher.exe"; Tasks: desktopicon

; 指定文件安装完成后可以执行的操作。
[Run]
; 在完成页提供启动 Well Launcher 的选项，启动后无需等待程序退出，静默安装时跳过。
Filename: "{app}\WellLauncher.exe"; Description: "{cm:LaunchProgram,Well Launcher}"; Flags: nowait postinstall skipifsilent
