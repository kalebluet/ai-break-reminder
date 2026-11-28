using System.Text.Json;

namespace ShaoXi;

public sealed class Settings
{
    public Dictionary<string, string> Apps { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ChatGPT"] = "ChatGPT", ["Codex"] = "Codex", ["Claude"] = "Claude",
        ["Cursor"] = "Cursor", ["Windsurf"] = "Windsurf", ["Perplexity"] = "Perplexity",
        ["Antigravity"] = "Antigravity", ["Code"] = "Visual Studio Code"
    };
    public HashSet<string> Enabled { get; set; } = new(StringComparer.OrdinalIgnoreCase)
        { "ChatGPT", "Codex", "Claude", "Cursor", "Windsurf", "Perplexity", "Antigravity" };
    public bool BrowserEnabled { get; set; }
    public static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ShaoXi", "settings.json");

    public static Settings Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new();
            var value = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new();
            value.Apps = new(value.Apps, StringComparer.OrdinalIgnoreCase);
            value.Enabled = new(value.Enabled, StringComparer.OrdinalIgnoreCase);
            return value;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            MessageBox.Show("设置文件无法读取，将使用默认设置。\n" + ex.Message, "稍息");
            return new();
        }
    }

    public bool Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(FilePath + ".tmp", FilePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show("本次设置已生效，但无法保存到磁盘。\n" + ex.Message, "稍息");
            return false;
        }
    }
}
