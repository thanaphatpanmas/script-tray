using System.Collections.Generic;
using System.Windows.Forms;

// Home → Scripts: one tile per entry in script-runner\menu.txt that has a Windows script.
class ScriptsPage : LauncherPage
{
    const int TileMinimumWidth = 200;
    const int TileHeight = 96;

    readonly IHomeHost host;
    readonly string folder;
    HashSet<string> administrators;

    public ScriptsPage(IHomeHost host) : this(host, new ToggleSwitch())
    {
    }

    ScriptsPage(IHomeHost host, ToggleSwitch allScripts)
        : base(Loc.T("home.scripts"), Loc.T("home.scriptsHint"), Loc.T("home.searchScripts"), null, CreateAllScriptsAdminCard(host, allScripts))
    {
        this.host = host;
        folder = host.Settings.ScriptsFolder;
        allScripts.CheckedChanged += delegate { if (administrators != null) ShowResults(); };
        Load(delegate
        {
            string[] scripts = host.ListScripts();
            administrators = host.RepositoryEntriesAsAdministrator(folder, EntryKind.Script, scripts);
            return scripts;
        });
    }

    protected override Control CreateResults(string[] labels)
    {
        var tiles = new TileGrid(TileMinimumWidth, TileHeight);
        foreach (string label in labels)
        {
            tiles.Controls.Add(CreateAdminTile(label, delegate { host.RunScript(label); }, administrators.Contains(label),
                !host.Settings.RunAsAdministrator && !host.Settings.AllScriptsAsAdministrator, enabled =>
                {
                    host.SetRepositoryEntryAdministrator(folder, EntryKind.Script, label, enabled);
                    if (enabled) administrators.Add(label);
                    else administrators.Remove(label);
                }));
        }
        return tiles;
    }
}
