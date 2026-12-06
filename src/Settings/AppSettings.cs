using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

enum ProjectShell
{
    PowerShell,
    CommandPrompt
}

class AppSettings
{
    public string ScriptsFolder { get; set; }
    public string Language { get; set; }
    public ThemeChoice Theme { get; set; }
    public LineIcon ScriptsIcon { get; set; }
    public LineIcon ProjectsIcon { get; set; }
    public LeftClickAction LeftClick { get; set; }
    public bool RunAsAdministrator { get; set; }
    public bool AllScriptsAsAdministrator { get; set; }
    public ProjectShell ProjectShell { get; set; }

    public static AppSettings CreateDefault()
    {
        return new AppSettings
        {
            ScriptsFolder = "",
            Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "th" ? "th" : "en",
            ScriptsIcon = LineIcon.Prompt,
            ProjectsIcon = LineIcon.Rocket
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
            "Theme=" + settings.Theme,
            "ScriptsIcon=" + settings.ScriptsIcon,
            "ProjectsIcon=" + settings.ProjectsIcon,
            "RunAsAdministrator=" + settings.RunAsAdministrator,
            "AllScriptsAsAdministrator=" + settings.AllScriptsAsAdministrator,
            "ProjectShell=" + settings.ProjectShell,
            "LeftClick=" + settings.LeftClick
        };
        File.WriteAllLines(filePath, lines.ToArray());
    }

    static void Apply(AppSettings settings, string key, string value)
    {
        switch (key)
        {
            case "ScriptsFolder": if (value.Length > 0) settings.ScriptsFolder = value; break;
            case "Language": if (value == "en" || value == "th") settings.Language = value; break;
            case "Theme": settings.Theme = ParseEnum(value, settings.Theme); break;
            case "ScriptsIcon": settings.ScriptsIcon = ParseEnum(value, settings.ScriptsIcon); break;
            case "ProjectsIcon": settings.ProjectsIcon = ParseEnum(value, settings.ProjectsIcon); break;
            case "RunAsAdministrator": bool admin; if (bool.TryParse(value, out admin)) settings.RunAsAdministrator = admin; break;
            case "AllScriptsAsAdministrator": bool allScripts; if (bool.TryParse(value, out allScripts)) settings.AllScriptsAsAdministrator = allScripts; break;
            case "ProjectShell": settings.ProjectShell = ParseEnum(value, settings.ProjectShell); break;
            case "LeftClick": settings.LeftClick = ParseEnum(value, settings.LeftClick); break;
        }
    }

    // Only a named choice is accepted: Enum.TryParse would also take any number.
    static T ParseEnum<T>(string value, T fallback) where T : struct
    {
        T parsed;
        bool isName = Enum.GetNames(typeof(T)).Contains(value, StringComparer.OrdinalIgnoreCase);
        return isName && Enum.TryParse(value, true, out parsed) ? parsed : fallback;
    }
}
