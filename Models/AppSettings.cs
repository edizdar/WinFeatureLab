using System.IO;
using System.Text.Json;

namespace WinFeatureLab.Models;

public class AppSettings
{
    public const string DefaultViVeToolDir = @"D:\Belgeler\İndirilen\ViVeTool-v0.3.4-IntelAmd";

    public string ViVeToolDirectory { get; set; } = DefaultViVeToolDir;
    public bool IsDarkTheme { get; set; } = true;
    public string Language { get; set; } = "TR";

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "WinFeatureLab",
        "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                if (settings != null)
                {
                    if (string.IsNullOrWhiteSpace(settings.ViVeToolDirectory))
                        settings.ViVeToolDirectory = DefaultViVeToolDir;
                    if (settings.Language != "TR" && settings.Language != "EN")
                        settings.Language = "TR";
                    return settings;
                }
            }
        }
        catch
        {
            // Fall back to defaults
        }

        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // Ignore save failures
        }
    }
}
