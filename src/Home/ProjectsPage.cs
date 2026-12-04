using System.Collections.Generic;
using System.Linq;

// Home → Projects: a section per project folder with a tile per command in its commands.txt.
class ProjectsPage : LauncherPage
{
    readonly IHomeHost host;

    public ProjectsPage(IHomeHost host) : base("home.projects", "home.projectsHint")
    {
        this.host = host;
        Load(ReadAll, Show);
    }

    List<KeyValuePair<string, string[]>> ReadAll()
    {
        return host.ListProjects().Select(project => new KeyValuePair<string, string[]>(project, host.ListCommands(project))).ToList();
    }

    void Show(List<KeyValuePair<string, string[]>> projects)
    {
        if (projects.Count == 0)
        {
            ShowEmpty();
            return;
        }
        foreach (KeyValuePair<string, string[]> project in projects)
        {
            string name = project.Key;
            Controls.Add(TextLabels.Section(name));
            TileGrid tiles = AddTiles();
            tiles.Margin = new System.Windows.Forms.Padding(0);
            foreach (string key in project.Value)
                tiles.Controls.Add(CreateTile(key, delegate { host.RunCommand(name, key); }));
        }
    }
}
