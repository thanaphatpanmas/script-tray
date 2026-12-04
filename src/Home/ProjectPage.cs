using System;
using System.Drawing;
using System.Windows.Forms;

// Home → Projects → one project: a tile per command in its commands.txt, with a way back to the list.
class ProjectPage : LauncherPage
{
    const int TileMinimumWidth = 200;
    const int TileHeight = 96;

    readonly IHomeHost host;
    readonly string project;

    public ProjectPage(IHomeHost host, string project, Action back)
        : base(project, string.Format(Loc.T("home.projectHint"), project), Loc.T("home.searchCommands"), CreateBackBar(back))
    {
        this.host = host;
        this.project = project;
        Load(delegate { return host.ListCommands(project); });
    }

    public string Project { get { return project; } }

    protected override Control CreateResults(string[] keys)
    {
        var tiles = new TileGrid(TileMinimumWidth, TileHeight);
        foreach (string key in keys)
            tiles.Controls.Add(CreateActionTile(key, Glyphs.Play, delegate { host.RunCommand(project, key); }));
        return tiles;
    }

    // The page stretches its children to full width, so the button sits in a bar of its own.
    static Control CreateBackBar(Action back)
    {
        var button = new ThemedButton { Text = Loc.T("home.allProjects"), Glyph = Glyphs.Back, Look = ButtonLook.Subtle };
        button.Size = button.GetPreferredSize(Size.Empty);
        button.Click += delegate { back(); };
        var bar = new Panel { Height = button.Height, BackColor = Theme.Background, Margin = new Padding(0, 0, 0, DisplayScale.Scale(8)) };
        bar.Controls.Add(button);
        return bar;
    }
}
