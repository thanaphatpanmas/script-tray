using System;
using System.Windows.Forms;

// Home → Projects: the project folders only, as compact tiles; a project's commands are read when it is opened.
class ProjectsPage : LauncherPage
{
    const int TileMinimumWidth = 260;
    const int TileHeight = 56;

    readonly Action<string> openProject;

    public ProjectsPage(IHomeHost host, Action<string> openProject) : base(Loc.T("home.projects"), Loc.T("home.projectsHint"), Loc.T("home.searchProjects"), null)
    {
        this.openProject = openProject;
        Load(host.ListProjects);
    }

    protected override Control CreateResults(string[] projects)
    {
        var tiles = new TileGrid(TileMinimumWidth, TileHeight);
        foreach (string project in projects)
            tiles.Controls.Add(CreateOpenTile(project, Glyphs.Folder, delegate { openProject(project); }));
        return tiles;
    }
}
