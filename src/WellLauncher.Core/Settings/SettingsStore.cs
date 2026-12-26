using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace WellLauncher.Core.Settings;

public sealed class SettingsStore(string root)
{
    private readonly string _path = Path.Combine(root, "settings.json");
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        RespectNullableAnnotations = true
    };

    public LauncherSettings Load()
    {
        if (!File.Exists(_path))
            return new LauncherSettings();

        using var input = File.OpenRead(_path);
        return JsonSerializer.Deserialize<LauncherSettings>(input, Options)
            ?? throw new InvalidDataException("启动器设置为空。");
    }

    public void Save(LauncherSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        string temp = _path + ".tmp";
        using (var output = File.Create(temp))
            JsonSerializer.Serialize(output, settings, Options);
        File.Move(temp, _path, overwrite: true);
    }
}
