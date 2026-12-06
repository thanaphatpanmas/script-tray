using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// Home → Projects → one project: a tile per command in its commands.txt, with a way back to the list.
class ProjectPage : LauncherPage
{
    const int TileMinimumWidth = 200;
    const int TileHeight = 96;

    readonly IHomeHost host;
    readonly string project;
    readonly string folder;
    HashSet<string> administrators;
    bool projectAsAdministrator;

    public ProjectPage(IHomeHost host, string project, Action back)
        : this(host, project, back, new ToggleSwitch { Enabled = false, AccessibleName = Loc.T("settings.runAsAdmin") })
    {
    }

    ProjectPage(IHomeHost host, string project, Action back, ToggleSwitch adminSwitch)
        : base(project, string.Format(Loc.T("home.projectHint"), project), Loc.T("home.searchCommands"), CreateBackBar(back),
            new SettingCard(Glyphs.Shield, Loc.T("settings.runAsAdmin"),
                Loc.T(host.Settings.RunAsAdministrator ? "local.adminAppEnabled" : "home.projectAdminHint"), adminSwitch))
    {
        this.host = host;
        this.project = project;
        folder = host.Settings.ScriptsFolder;
        Load(delegate
        {
            projectAsAdministrator = host.RepositoryEntriesAsAdministrator(folder, EntryKind.Project, new[] { project }).Contains(project);
            string[] keys = host.ListCommands(project);
            administrators = host.RepositoryEntriesAsAdministrator(folder, EntryKind.Command, keys, project);
            return keys;
        }, delegate
        {
            adminSwitch.Checked = projectAsAdministrator;
            adminSwitch.Enabled = !host.Settings.RunAsAdministrator;
            adminSwitch.CheckedChanged += delegate
            {
                if (adminSwitch.Checked == projectAsAdministrator) return;
                try
                {
                    host.SetRepositoryEntryAdministrator(folder, EntryKind.Project, project, adminSwitch.Checked);
                    projectAsAdministrator = adminSwitch.Checked;
                    ShowResults();
                }
                catch (InvalidOperationException error)
                {
                    adminSwitch.Checked = projectAsAdministrator;
                    ShowStatus(error.Message, Theme.Danger);
                }
            };
        });
    }

    public string Project { get { return project; } }

    protected override Control CreateResults(string[] keys)
    {
        var tiles = new TileGrid(TileMinimumWidth, TileHeight);
        foreach (string key in keys)
        {
            tiles.Controls.Add(CreateAdminTile(key, delegate { host.RunCommand(project, key); }, administrators.Contains(key),
                !host.Settings.RunAsAdministrator && !projectAsAdministrator, enabled =>
                {
                    host.SetRepositoryEntryAdministrator(folder, EntryKind.Command, key, enabled, project);
                    if (enabled) administrators.Add(key);
                    else administrators.Remove(key);
                }));
        }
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
