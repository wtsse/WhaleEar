using System.Text.Json;
using System.Text.Json.Serialization;

namespace WhaleEar;

public sealed class AppSettings
{
    public string Theme { get; set; } = "light";      // "light" | "dark"
    public string Language { get; set; } = "zh-CN";  // "zh-CN" | "zh-TW" | "en" | "ja"
    public string? BackgroundImage { get; set; }       // absolute path to a local image
    public int HotkeyMods { get; set; } = 0x2 | 0x1;   // MOD_CONTROL | MOD_ALT
    public int HotkeyVk { get; set; } = 0x4B;          // K
    public int Source { get; set; } = 2;               // 0 电脑声音, 1 麦克风, 2 两边都听

    [JsonIgnore]
    public static string Dir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WhaleEar");

    private static string FilePath => Path.Combine(Dir, "settings.json");

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath));
                if (s != null) return s;
            }
        }
        catch { }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Options));
        }
        catch { }
    }
}
