using System;
using System.IO;

static class AppInfo
{
    public const string Name = "Script Tray";

    // The one place to bump the version: the exe's file version follows it.
    public const string Version = "1.2.0";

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
}
