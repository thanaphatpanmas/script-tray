// What the Home window needs from the running app (implemented by the tray context, which owns the settings and the tray icons).
interface IHomeHost
{
    AppSettings Settings { get; }
    LocalCatalog LocalCatalog { get; }
    void RunLocal(string[] ids, bool isProject);
    void RunDemo();
    string[] ListScripts();
    string[] ListProjects();
    string[] ListCommands(string project);
    void RunScript(string label);
    void RunCommand(string project, string key);
    void RunCommands(string project, string[] keys);
    void ApplySettings(AppSettings settings);
    void CheckForUpdates();
}
