using System.Text.Json.Serialization;

namespace WellLauncher.Core.Management.Models;

/// <summary>
/// 描述 ZIP 安装包根目录下 manifest.json 中的软件信息、运行要求和安装文件。
/// </summary>
public sealed class PackageManifest
{
    /// <summary>
    /// 供 JSON 反序列化器创建清单实例。
    /// </summary>
    [JsonConstructor]
    private PackageManifest() { }

    /// <summary>
    /// 清单格式的版本号，与软件版本号相互独立，须采用 X.Y.Z 格式，例如 1.0.0。
    /// X、Y、Z 分别为主版本号、次版本号和修订号，均为非负整数。
    /// </summary>
    public required string SchemaVersion { get; init; }

    /// <summary>
    /// 安装包的唯一标识，采用 GUID 的 N 格式，固定为 32 个小写十六进制字符（0–9、a–f），
    /// 不含连字符或括号。打包工具每次打包时生成新标识，即使软件版本未变。
    /// 仅重命名或复制同一个 ZIP 文件时沿用原标识。
    /// </summary>
    public required string PackageId { get; init; }

    /// <summary>
    /// 安装包的打包时间，包含相对于 UTC 的时区偏移量。
    /// 例如 2026-12-21T15:30:00+08:00，表示北京时间 2026 年 12 月 21 日 15 时 30 分。
    /// </summary>
    public required DateTimeOffset PackagedAt { get; init; }

    /// <summary>
    /// 软件的唯一标识，采用 GUID 的 N 格式，固定为 32 个小写十六进制字符（0–9、a–f），
    /// 不含连字符或括号，例如 6e4b19a5d8f24c3c8f7164a92b507ed1。
    /// 创建软件时仅生成一次，后续所有版本和安装包均沿用该标识，软件改名时也不变。
    /// </summary>
    public required string SoftwareId { get; init; }

    /// <summary>
    /// 启动器向用户展示的软件名称，最多 20 个字符，例如“瓦维启动器”。
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// 发布该软件的个人或组织名称，最多 20 个字符，例如“上海瓦维科技有限公司”。
    /// </summary>
    public required string Publisher { get; init; }

    /// <summary>
    /// 软件的用途及主要功能简介，最多 100 个字符。
    /// 例如“集中管理本地软件，支持从 ZIP 包安装、覆盖更新和启动指定版本。”
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// 安装包内软件自身的许可证名称或标识，最多 100 个字符。
    /// 有许可证信息时填写名称或标识，例如 "Well Attribution License 1.0" 或 "LicenseRef-WAL-1.0"。
    /// 无需展示许可证信息时显式填写空字符串 ""。不得省略字段、填写 null 或仅填写空白字符。
    /// </summary>
    public required string License { get; init; }

    /// <summary>
    /// 软件版本号，须采用 X.Y.Z 格式，例如 1.2.0。
    /// X、Y、Z 分别为主版本号、次版本号和修订号，均为非负整数。
    /// </summary>
    public required string Version { get; init; }

    /// <summary>
    /// 同一软件在同一目标平台上递增的构建编号，用于比较构建的先后顺序。
    /// 例如，版本 1.2.0 在 win-x64 平台上的两次连续构建，编号依次为 1001 和 1002。
    /// </summary>
    public required long BuildNumber { get; init; }

    /// <summary>
    /// 软件的发布阶段，仅可填写以下四个标识之一，区分大小写：
    /// Alpha（内测版）、Beta（公测版）、RC（发布候选版）、Stable（稳定版）。
    /// </summary>
    public required string Stage { get; init; }

    /// <summary>
    /// 当前版本的发布说明，最多 1000 个字符，允许换行。简述新增功能、问题修复或升级注意事项。
    /// 例如“新增快捷启动功能，修复安装路径含空格时无法启动的问题。升级前请关闭正在运行的软件。”
    /// </summary>
    public required string ReleaseNotes { get; init; }

    /// <summary>
    /// 安装包的目标运行时标识（RID），按包内程序的目标平台和架构填写。
    /// Windows 常用标识为 win-x64（64 位 Intel/AMD）、win-x86（32 位 x86）、
    /// win-arm64（64 位 ARM）。标识须与 RID 目录中的大小写一致。
    /// 例如，面向 x86 发布的程序即使安装在 x64 电脑上，仍填写 win-x86。
    /// </summary>
    public required string RuntimeIdentifier { get; init; }

    /// <summary>
    /// 运行该软件所需的最低操作系统版本。Windows 按“主版本号.次版本号.系统构建号”填写，
    /// 不含补丁修订号。例如，最低要求为 Windows 10 22H2 时填写 "10.0.19045"，
    /// 最低要求为 Windows 11 24H2 时填写 "10.0.26100"。
    /// </summary>
    public required string MinimumOsVersion { get; init; }

    /// <summary>
    /// 处理该安装包所需的最低 Well Launcher 版本，须采用 X.Y.Z 格式（主版本号.次版本号.修订号）。
    /// 例如，填写 "1.2.0" 表示启动器版本须为 1.2.0 或更高。
    /// </summary>
    public required string MinimumLauncherVersion { get; init; }

    /// <summary>
    /// 运行软件前需具备的外部组件及其版本要求。无前置依赖时显式提供空数组。
    /// 例如，Web 服务可填写 ["ASP.NET Core Runtime 10.0 (x64)"]，
    /// WPF 桌面应用可填写 [".NET Desktop Runtime 10.0 (x64)"]。
    /// 同时依赖两者时填写 ["ASP.NET Core Runtime 10.0 (x64)", ".NET Desktop Runtime 10.0 (x64)"]。
    /// </summary>
    public required string[] Prerequisites { get; init; }

    /// <summary>
    /// 启动入口，须指定包内一个 .exe 文件相对于安装根目录的路径，
    /// 例如 "App.exe" 或 "bin/App.exe"。目录分隔符统一使用正斜杠（/）。
    /// 不允许绝对路径、盘符、上级目录段（..）或通配符。启动参数单独填写在 Arguments 中。
    /// </summary>
    public required string EntryPoint { get; init; }

    /// <summary>
    /// 启动进程的工作目录，须为启动时已存在的安装根目录或其子目录。
    /// 根目录填写 "."，子目录填写相对路径，例如 "bin" 或 "app/bin"，目录分隔符统一使用正斜杠（/）。
    /// 不允许空字符串、纯空白、绝对路径、盘符、上级目录段（..）、通配符或文件路径。
    /// </summary>
    public required string WorkingDirectory { get; init; }

    /// <summary>
    /// 按传递顺序排列的启动参数，每个元素表示一个参数。无参数时显式提供空数组。
    /// 例如 ["--profile", "Player One", "--fullscreen"]，其中 "Player One" 含空格，仍是一个参数。
    /// 不要把启动入口作为首个参数。不得将多个参数拼成一个字符串，含空格的值无需额外加引号。
    /// </summary>
    public required string[] Arguments { get; init; }

    /// <summary>
    /// 安装包解压后所有安装文件的总大小，单位为字节，须为正整数。
    /// 将各安装文件解压后的字节数相加，不计入清单文件 manifest.json，也不使用 ZIP 压缩包的大小。
    /// 例如，安装文件合计 100 MiB 时填写 104857600，不附加单位。
    /// </summary>
    public required long UnpackedSizeBytes { get; init; }

    /// <summary>
    /// 覆盖更新时需保留的文件或目录，每项填写相对于安装根目录的路径，目录分隔符统一使用正斜杠（/）。
    /// 例如 ["config/settings.json", "saves"] 表示保留已有的配置文件和存档目录下的全部已有内容。
    /// 受保护的文件不得覆盖或删除。若本地缺少某个文件，仍可从安装包中补充。
    /// 不允许空路径、纯空白、绝对路径、盘符、安装根目录（.）、上级目录段（..）或通配符。
    /// 无需保留任何路径时显式提供空数组 []。
    /// </summary>
    public required string[] PreservePaths { get; init; }

    /// <summary>
    /// 安装文件的 SHA-256 摘要表。包内每个安装文件都必须列出且不得重复，不含目录和清单文件 manifest.json。
    /// 键为文件相对于安装根目录的路径，使用正斜杠（/）分隔，禁止绝对路径、盘符、上级目录段（..）和通配符。
    /// 值按包内文件解压后的原始字节计算，固定为 64 个小写十六进制字符（0–9、a–f）。
    /// 例如，若 "docs/example.txt" 的内容仅为 UTF-8 文本 abc（无 BOM、无换行），则对应的条目为：
    /// "docs/example.txt": "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"
    /// </summary>
    public required Dictionary<string, string> FileSha256 { get; init; }
}
