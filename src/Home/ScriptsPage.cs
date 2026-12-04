// Home → Scripts: one tile per entry in script-runner\menu.txt that has a Windows script.
class ScriptsPage : LauncherPage
{
    readonly IHomeHost host;

    public ScriptsPage(IHomeHost host) : base("home.scripts", "home.scriptsHint")
    {
        this.host = host;
        Load(host.ListScripts, Show);
    }

    void Show(string[] labels)
    {
        if (labels.Length == 0)
        {
            ShowEmpty();
            return;
        }
        TileGrid tiles = AddTiles();
        foreach (string label in labels)
            tiles.Controls.Add(CreateTile(label, delegate { host.RunScript(label); }));
    }
}
