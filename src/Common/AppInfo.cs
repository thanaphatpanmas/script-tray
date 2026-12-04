using System;
using System.IO;

static class AppInfo
{
    public const string Name = "Script Tray";

    // The one place to bump the version: the exe's file version follows it.
    public const string Version = "2.0.0";
    public const string RepositoryOwner = "thanaphatpanmas";
    public const string RepositoryName = "script-tray";
    public const string RepositoryUrl = "https://github.com/" + RepositoryOwner + "/" + RepositoryName;
    public const string InstallerPrefix = "ScriptTray-Setup-";

    public static string SettingsFolder
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Name); }
    }

    public static string SettingsFilePath
    {
        get { return Path.Combine(SettingsFolder, "settings.ini"); }
    }

    public static string CrashLogPath
    {
        get { return Path.Combine(SettingsFolder, "crash.log"); }
    }

    public static string CatalogPath
    {
        get { return Path.Combine(SettingsFolder, "entries.db"); }
    }
}
