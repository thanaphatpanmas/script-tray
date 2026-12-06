using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

enum HomePage
{
    Scripts,
    Projects,
    Settings
}

// The main window: a navigation pane on the left and one page at a time on the right. Closing it leaves the app running in the tray.
class HomeForm : ThemedForm
{
    const int PaneWidth = 232;

    readonly IHomeHost host;
    readonly Panel pane = new Panel { Dock = DockStyle.Left };
    readonly Panel content = new Panel { Dock = DockStyle.Fill };
    readonly Dictionary<HomePage, ThemedButton> navButtons = new Dictionary<HomePage, ThemedButton>();
    HomePage currentPage;
    Control currentView;
    string projectsSearch = string.Empty;

    public HomeForm(IHomeHost host)
    {
        this.host = host;
        Text = AppInfo.Name;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(DisplayScale.Scale(1000), DisplayScale.Scale(680));
        MinimumSize = new Size(DisplayScale.Scale(760), DisplayScale.Scale(520));

        pane.Width = DisplayScale.Scale(PaneWidth);
        pane.BackColor = Theme.Background;
        pane.Padding = new Padding(DisplayScale.Scale(8), DisplayScale.Scale(12), DisplayScale.Scale(8), DisplayScale.Scale(12));
        content.BackColor = Theme.Background;
        Controls.Add(content);
        Controls.Add(pane);
        BuildPane();
        ShowPage(HomePage.Scripts);
    }

    public HomePage CurrentPage { get { return currentPage; } }

    public Control CurrentView { get { return currentView; } }

    public void ShowPage(HomePage page)
    {
        currentPage = page;
        foreach (KeyValuePair<HomePage, ThemedButton> entry in navButtons)
            entry.Value.IsSelected = entry.Key == page;
        projectsSearch = string.Empty;
        ReplaceView(CreatePage(page));
    }

    // Opens one project's commands in place of the project list; the list's search is kept for the way back.
    public void ShowProject(string project)
    {
        var list = currentView as ProjectsPage;
        if (list != null) projectsSearch = list.SearchText;
        ReplaceView(new ProjectPage(host, project, Later(new Action(BackToProjects))));
    }

    public void ShowLocalProject(LocalEntry project)
    {
        currentPage = HomePage.Projects;
        foreach (KeyValuePair<HomePage, ThemedButton> entry in navButtons)
            entry.Value.IsSelected = entry.Key == currentPage;
        ReplaceView(new LocalEntriesPage(host, EntryKind.Command, project,
            Later(new Action(delegate { ShowPage(HomePage.Projects); })), null));
    }

    void BackToProjects()
    {
        ReplaceView(new ProjectsPage(host, Later(new Action<string>(ShowProject))) { SearchText = projectsSearch });
    }

    // Pages are swapped from a click on one of their own tiles, so the swap waits until that click has been handled.
    Action Later(Action action)
    {
        return delegate { BeginInvoke(action); };
    }

    Action<string> Later(Action<string> action)
    {
        return value => BeginInvoke(new Action(delegate { action(value); }));
    }

    void ReplaceView(Control view)
    {
        Control previous = currentView;
        currentView = view;
        currentView.Dock = DockStyle.Fill;
        content.Controls.Add(currentView);
        if (previous != null)
        {
            content.Controls.Remove(previous);
            previous.Dispose();
        }
        var launcherPage = currentView as LauncherPage;
        if (launcherPage != null && Visible) launcherPage.FocusSearch();
        var localPage = currentView as LocalEntriesPage;
        if (localPage != null && Visible) localPage.FocusSearch();
    }

    // Rebuilds the visible page from the current settings (after a change made elsewhere, e.g. a new scripts folder).
    public void RefreshPage()
    {
        if (IsDisposed) return;
        if (currentPage == HomePage.Settings && currentView != null && currentView.ContainsFocus) return; // don't yank the page the user is editing
        ShowPage(currentPage);
    }

    // Texts change with the language, so the whole window is rebuilt.
    public void RebuildForLanguage()
    {
        pane.Controls.Clear();
        navButtons.Clear();
        BuildPane();
        ShowPage(currentPage);
    }

    Control CreatePage(HomePage page)
    {
        switch (page)
        {
            case HomePage.Projects:
                if (host.LocalCatalog != null)
                    return new LocalEntriesPage(host, EntryKind.Project, null, null,
                        project => BeginInvoke(new Action(delegate { ShowLocalProject(project); })));
                return new ProjectsPage(host, Later(new Action<string>(ShowProject)));
            case HomePage.Settings:
                return new SettingsPage(host.Settings, host.ApplySettings, host.SetRunAsAdministrator, host.CheckForUpdates);
            default:
                if (host.LocalCatalog != null)
                    return new LocalEntriesPage(host, EntryKind.Script, null, null, null);
                return new ScriptsPage(host);
        }
    }

    void BuildPane()
    {
        // Docking runs from the last-added control, so whatever is added last sits nearest its edge.
        AddNavButton(HomePage.Settings, Glyphs.Settings, "settings.title", DockStyle.Bottom);
        var version = new Label
        {
            Text = AppInfo.Name + " " + AppInfo.Version,
            Font = Theme.Caption,
            ForeColor = Theme.SecondaryText,
            Dock = DockStyle.Bottom,
            Height = DisplayScale.Scale(24),
            Padding = new Padding(DisplayScale.Scale(12), 0, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft
        };
        pane.Controls.Add(version);

        AddNavButton(HomePage.Projects, Glyphs.Folder, "home.projects", DockStyle.Top);
        AddNavButton(HomePage.Scripts, Glyphs.CommandPrompt, "home.scripts", DockStyle.Top);

        var brand = new Label
        {
            Text = AppInfo.Name,
            Font = Theme.Subtitle,
            ForeColor = Theme.Text,
            Dock = DockStyle.Top,
            Height = DisplayScale.Scale(52),
            Padding = new Padding(DisplayScale.Scale(12), 0, 0, DisplayScale.Scale(8)),
            TextAlign = ContentAlignment.MiddleLeft
        };
        pane.Controls.Add(brand);
    }

    void AddNavButton(HomePage page, string glyph, string textKey, DockStyle dock)
    {
        var button = new ThemedButton
        {
            Text = Loc.T(textKey),
            Glyph = glyph,
            Look = ButtonLook.Subtle,
            ShowsSelectionBar = true,
            Dock = dock,
            Height = DisplayScale.Scale(40),
            IsSelected = page == currentPage
        };
        button.Click += delegate { ShowPage(page); };
        navButtons[page] = button;
        pane.Controls.Add(button);
        // A thin spacer keeps the buttons from touching.
        pane.Controls.Add(new Panel { Dock = dock, Height = DisplayScale.Scale(2), BackColor = Theme.Background });
    }
}
