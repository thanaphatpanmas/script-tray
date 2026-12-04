using System.Windows.Forms;

// Home → Scripts: one tile per entry in script-runner\menu.txt that has a Windows script.
class ScriptsPage : LauncherPage
{
    const int TileMinimumWidth = 200;
    const int TileHeight = 96;

    readonly IHomeHost host;

    public ScriptsPage(IHomeHost host) : base(Loc.T("home.scripts"), Loc.T("home.scriptsHint"), Loc.T("home.searchScripts"), null)
    {
        this.host = host;
        Load(host.ListScripts);
    }

    protected override Control CreateResults(string[] labels)
    {
        var tiles = new TileGrid(TileMinimumWidth, TileHeight);
        foreach (string label in labels)
            tiles.Controls.Add(CreateActionTile(label, Glyphs.Play, delegate { host.RunScript(label); }));
        return tiles;
    }
}
