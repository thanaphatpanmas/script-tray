using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

class AppSettings
{
    public string ScriptsFolder { get; set; }
    public string Language { get; set; }
    public ThemeChoice Theme { get; set; }

    public static AppSettings CreateDefault()
    {
        return new AppSettings
        {
            // The same checkout the Mac shortcuts point at.
            ScriptsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Development", "Projects", "scripts"),
            Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "th" ? "th" : "en"
        };
    }

    public AppSettings Clone()
    {
        return (AppSettings)MemberwiseClone();
    }
}

// Plain "Key=Value" lines: unknown or invalid entries fall back to defaults so a hand-edited file can't break startup.
static class SettingsStore
{
    public static AppSettings Load()
    {
        return Load(AppInfo.SettingsFilePath);
    }

    public static AppSettings Load(string filePath)
    {
        AppSettings settings = AppSettings.CreateDefault();
        if (!File.Exists(filePath)) return settings;

        foreach (string line in File.ReadAllLines(filePath))
        {
            int separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0) continue;
            Apply(settings, line.Substring(0, separatorIndex).Trim(), line.Substring(separatorIndex + 1).Trim());
        }
        return settings;
    }

    public static void Save(AppSettings settings)
    {
        Save(settings, AppInfo.SettingsFilePath);
    }

    public static void Save(AppSettings settings, string filePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath));
        var lines = new List<string>
        {
            "ScriptsFolder=" + settings.ScriptsFolder,
            "Language=" + settings.Language,
            "Theme=" + settings.Theme
        };
        File.WriteAllLines(filePath, lines.ToArray());
    }

    static void Apply(AppSettings settings, string key, string value)
    {
        switch (key)
        {
            case "ScriptsFolder": if (value.Length > 0) settings.ScriptsFolder = value; break;
            case "Language": if (value == "en" || value == "th") settings.Language = value; break;
            case "Theme": ThemeChoice theme; if (Enum.TryParse(value, true, out theme) && Enum.IsDefined(typeof(ThemeChoice), theme)) settings.Theme = theme; break;
        }
    }
}
