using System.Collections.Generic;

// What the Home window needs from the running app (implemented by the tray context, which owns the settings and the tray icons).
interface IHomeHost
{
    AppSettings Settings { get; }
    LocalCatalog LocalCatalog { get; }
    void RunLocal(string[] ids, bool isProject);
    void RunDemo();
    string[] ListScripts();
    HashSet<string> RepositoryEntriesAsAdministrator(string folder, EntryKind kind, string[] labels, string project = null);
    void SetRepositoryEntryAdministrator(string folder, EntryKind kind, string label, bool enabled, string project = null);
    string[] ListProjects();
    string[] ListCommands(string project);
    void RunScript(string label);
    void RunCommand(string project, string key);
    void RunCommands(string project, string[] keys);
    void ApplySettings(AppSettings settings);
    bool SetRunAsAdministrator(bool enabled);
    bool SetAllScriptsAsAdministrator(bool enabled);
    void CheckForUpdates();
}
