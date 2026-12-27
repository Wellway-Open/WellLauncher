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
; 安装程序要求管理员权限，必要时由 Windows 提示授权。
PrivilegesRequired=admin
; 默认使用运行安装程序的账户的个人程序目录。
DefaultDirName={userpf}\WellLauncher
; 首次安装时显示目录选择页，检测到已有安装目录时跳过此页。
DisableDirPage=auto
; 使用 Inno Setup 7 生成原生 x64 安装程序，默认采用 64 位安装模式。
SetupArchitecture=x64
; 使用 LZMA2 算法压缩安装文件。
Compression=lzma2
; 启用固实压缩，将多个文件一起压缩，安装时仍还原各个文件。
SolidCompression=yes
; 将生成的安装包保存到仓库根目录下的 artifacts\installer 文件夹。
OutputDir=..\artifacts\installer
; 用产品名、版本号和目标架构组成文件名，编译器自动添加 .exe 扩展名。
OutputBaseFilename=WellLauncher-{#AppVersion}-win-x64-Setup

; 安装和卸载向导仅使用简体中文。
[Languages]
; 使用 Inno Setup 自带的简体中文语言文件，缺少该文件时编译会报错。
Name: "zhCN"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

; 指定需要打包的文件及其安装位置。
[Files]
; 递归复制发布目录到用户选择的安装目录，覆盖同名程序文件时不比较版本。
; 排除 PDB 调试符号、启动器设置、安装记录、日志和已安装的软件，避免带入本机数据。
Source: "{#PublishDir}*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs; Excludes: "*.pdb,\settings.json,\software.json,\logs\*,\packages\*"

; 定义安装时可由用户选择的附加任务。
[Tasks]
; 首次安装时默认勾选“创建桌面快捷方式”，用户可以取消勾选。
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"

; 设置快捷方式的名称、位置和目标程序。
[Icons]
; 仅在运行安装程序的账户的开始菜单中创建“瓦维启动器”快捷方式。
Name: "{userprograms}\瓦维启动器"; Filename: "{app}\WellLauncher.exe"
; 勾选 desktopicon 时，仅在运行安装程序的账户桌面上创建快捷方式。
Name: "{userdesktop}\瓦维启动器"; Filename: "{app}\WellLauncher.exe"; Tasks: desktopicon

; 指定文件安装完成后可以执行的操作。
[Run]
; 在完成页提供“运行 瓦维启动器”选项，启动后无需等待程序退出，静默安装时跳过。
Filename: "{app}\WellLauncher.exe"; Description: "{cm:LaunchProgram,瓦维启动器}"; Flags: nowait postinstall skipifsilent
