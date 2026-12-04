using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

// Owns everything that lives for the whole session: the two tray icons and their menus, settings, and the Home window.
class TrayApplicationContext : ApplicationContext, IHomeHost
{
    const int NotificationMilliseconds = 5000;

    // NotifyIcon opens its menu only on a right click; this is the method it uses, so a left click goes the same way
    // (foreground handling, dismiss on an outside click) with the entries menu swapped in for the call.
    static readonly MethodInfo ShowContextMenu = typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic);

    readonly NotifyIcon scriptsIcon = new NotifyIcon();
    readonly NotifyIcon projectsIcon = new NotifyIcon();
    readonly Dictionary<NotifyIcon, ContextMenuStrip> entryMenus = new Dictionary<NotifyIcon, ContextMenuStrip>();
    AppSettings settings;
    HomeForm home;
    ChooseFromListDialog picker;
    bool hasExplainedTray;

    public TrayApplicationContext(bool showHome)
    {
        settings = SettingsStore.Load();
        Loc.Language = settings.Language;
        Theme.Choice = settings.Theme;
        Theme.Refresh();

        SetUpIcon(scriptsIcon);
        SetUpIcon(projectsIcon);
        UpdateIcons();
        RebuildMenus();
        scriptsIcon.Visible = true;
        projectsIcon.Visible = true;
        if (showHome) ShowHome(null);
    }

    public AppSettings Settings { get { return settings; } }

    protected override void ExitThreadCore()
    {
        if (home != null) home.Dispose();
        if (picker != null) picker.Dispose();
        foreach (NotifyIcon icon in new[] { scriptsIcon, projectsIcon })
        {
            icon.Visible = false;
            if (icon.ContextMenuStrip != null) icon.ContextMenuStrip.Dispose();
            if (entryMenus.ContainsKey(icon)) entryMenus[icon].Dispose();
            if (icon.Icon != null) icon.Icon.Dispose();
            icon.Dispose();
        }
        base.ExitThreadCore();
    }

    // Opens (or brings back) the Home window, optionally on a given page.
    public void ShowHome(HomePage? page)
    {
        if (home == null || home.IsDisposed)
        {
            DisplayScale.UseDisplayAt(Cursor.Position); // it opens centred on the display with the pointer
            CreateHome();
        }
        if (page.HasValue && home.CurrentPage != page.Value) home.ShowPage(page.Value);
        if (home.WindowState == FormWindowState.Minimized) home.WindowState = FormWindowState.Normal;
        home.Show();
        home.Activate();
    }

    HomeForm CreateHome()
    {
        var form = new HomeForm(this);
        home = form;
        form.FormClosed += delegate { if (home == form) OnHomeClosed(); };
        form.ScaleChanged += ReplaceHome;
        return form;
    }

    // Sizes and colours are fixed when a window is built, so a new theme or a display with another scale gets a new
    // Home window in the same place, on the same page.
    void ReplaceHome()
    {
        HomeForm old = home;
        if (old == null || old.IsDisposed) return;
        DisplayScale.UseDpi(NativeMethods.GetDpiForWindow(old.Handle));
        float ratio = DisplayScale.Factor / old.LayoutFactor;
        Rectangle bounds = old.WindowState == FormWindowState.Normal ? old.Bounds : old.RestoreBounds;

        HomeForm form = CreateHome();
        form.StartPosition = FormStartPosition.Manual;
        form.Bounds = new Rectangle(bounds.Location, new Size((int)(bounds.Width * ratio), (int)(bounds.Height * ratio)));
        if (old.WindowState == FormWindowState.Maximized) form.WindowState = FormWindowState.Maximized;
        form.ShowPage(old.CurrentPage);
        form.Show();
        old.Close();
        form.Activate();
    }

    void OnHomeClosed()
    {
        home = null;
        if (hasExplainedTray) return;
        hasExplainedTray = true;
        ShowNotification(scriptsIcon, AppInfo.Name, Loc.T("notify.stillRunning"));
    }

    void SetUpIcon(NotifyIcon icon)
    {
        icon.MouseClick += (sender, e) => { if (e.Button == MouseButtons.Left) OnLeftClick(icon); };
    }

    void UpdateIcons()
    {
        ReplaceIcon(scriptsIcon, TrayIcons.Create(settings.ScriptsIcon));
        ReplaceIcon(projectsIcon, TrayIcons.Create(settings.ProjectsIcon));
    }

    static void ReplaceIcon(NotifyIcon notifyIcon, Icon icon)
    {
        Icon previous = notifyIcon.Icon;
        notifyIcon.Icon = icon;
        if (previous != null) previous.Dispose();
    }

    // Menus are built with the theme's colours, so a theme change gets new ones; their entries are read on every open.
    void RebuildMenus()
    {
        scriptsIcon.Text = Loc.T("tray.scripts");
        projectsIcon.Text = Loc.T("tray.projects");
        ReplaceMenu(scriptsIcon, FillScriptsMenu);
        ReplaceMenu(projectsIcon, FillProjectsMenu);
    }

    // Left click: the entries only. Right click: the app menu (Open, Settings, Exit).
    void ReplaceMenu(NotifyIcon icon, Action<ToolStripItemCollection> fill)
    {
        ContextMenuStrip entries = ThemedMenu.Create();
        entries.Opening += (sender, e) =>
        {
            // Read the lists on every open so edits to menu.txt and commands.txt show up without a restart, at the scale
            // of the tray's display.
            UseTrayDisplayScale();
            ThemedMenu.Refill(entries, fill);
            e.Cancel = false; // WinForms cancels opening a menu that was empty when it started to open
        };
        ContextMenuStrip previousEntries;
        if (entryMenus.TryGetValue(icon, out previousEntries)) previousEntries.Dispose();
        entryMenus[icon] = entries;

        ContextMenuStrip previous = icon.ContextMenuStrip;
        icon.ContextMenuStrip = CreateAppMenu();
        if (previous != null) previous.Dispose();
    }

    ContextMenuStrip CreateAppMenu()
    {
        ContextMenuStrip menu = ThemedMenu.Create();
        ThemedMenu.FitToScale(menu, FillAppMenu);
        menu.Opening += delegate
        {
            UseTrayDisplayScale();
            ThemedMenu.FitToScale(menu, FillAppMenu);
        };
        return menu;
    }

    void FillAppMenu(ToolStripItemCollection items)
    {
        ThemedMenu.AddItem(items, Loc.T("menu.open"), Glyphs.CommandPrompt, delegate { ShowHome(null); }).Font = Theme.BodyStrong;
        items.Add(new ToolStripSeparator());
        ThemedMenu.AddItem(items, Loc.T("menu.settings"), Glyphs.Settings, delegate { ShowHome(HomePage.Settings); });
        items.Add(new ToolStripSeparator());
        ThemedMenu.AddItem(items, Loc.T("menu.exit"), Glyphs.Close, delegate { ExitThread(); });
    }

    // With Home open everything keeps its scale, as its pages are rebuilt with it; otherwise the menus follow the tray's display.
    void UseTrayDisplayScale()
    {
        if (home == null) DisplayScale.UseDisplayAt(Cursor.Position);
    }

    void OnLeftClick(NotifyIcon icon)
    {
        if (settings.LeftClick == LeftClickAction.Menu) ShowEntries(icon);
        else ShowPicker(icon == projectsIcon);
    }

    // One picker at a time: a click on the same icon brings it forward, a click on the other one replaces it.
    void ShowPicker(bool isProjects)
    {
        if (picker != null && !picker.IsDisposed)
        {
            if (picker.IsProjects == isProjects)
            {
                picker.Activate();
                return;
            }
            picker.Close();
        }
        DisplayScale.UseDisplayAt(Cursor.Position); // centred on the display with the pointer
        var dialog = new ChooseFromListDialog(this, isProjects);
        picker = dialog;
        dialog.FormClosed += delegate { if (picker == dialog) picker = null; };
        dialog.ScaleChanged += delegate { dialog.Close(); };
        dialog.Show();
        dialog.Activate();
    }

    void ClosePicker()
    {
        if (picker != null && !picker.IsDisposed) picker.Close();
    }

    // ShowContextMenu shows whatever ContextMenuStrip is set and returns once it is open, so the app menu goes back at once.
    void ShowEntries(NotifyIcon icon)
    {
        ContextMenuStrip appMenu = icon.ContextMenuStrip;
        icon.ContextMenuStrip = entryMenus[icon];
        try
        {
            ShowContextMenu.Invoke(icon, null);
        }
        finally
        {
            icon.ContextMenuStrip = appMenu;
        }
    }

    void FillScriptsMenu(ToolStripItemCollection items)
    {
        foreach (string label in ReadList(items, delegate { return ListScripts(); }))
            ThemedMenu.AddItem(items, MenuText(label), Glyphs.Play, delegate { RunScript(label); });
    }

    void FillProjectsMenu(ToolStripItemCollection items)
    {
        foreach (string project in ReadList(items, delegate { return ListProjects(); }))
        {
            ToolStripMenuItem projectItem = ThemedMenu.AddItem(items, MenuText(project), Glyphs.Folder, null);
            // The placeholder shows the sub-menu arrow; the commands are read only when the sub-menu opens.
            AddNote(projectItem.DropDownItems, Loc.T("menu.loading"));
            bool isFilled = false;
            projectItem.DropDownOpening += delegate
            {
                if (isFilled) return;
                isFilled = true;
                ClearItems(projectItem.DropDownItems);
                foreach (string key in ReadList(projectItem.DropDownItems, delegate { return ListCommands(project); }))
                    ThemedMenu.AddItem(projectItem.DropDownItems, MenuText(key), Glyphs.Play, delegate { RunCommand(project, key); });
            };
        }
    }

    // A failed or empty read becomes a greyed-out line in the menu instead of an error dialog.
    static string[] ReadList(ToolStripItemCollection items, Func<string[]> read)
    {
        string[] entries;
        try
        {
            entries = read();
        }
        catch (InvalidOperationException error)
        {
            AddNote(items, error.Message.Split('\n')[0].Trim());
            return new string[0];
        }
        if (entries.Length == 0) AddNote(items, Loc.T("menu.empty"));
        return entries;
    }

    static void AddNote(ToolStripItemCollection items, string text)
    {
        ThemedMenu.AddItem(items, MenuText(text), null, null).Enabled = false;
    }

    static void ClearItems(ToolStripItemCollection items)
    {
        while (items.Count > 0) items[0].Dispose(); // disposing an item also removes it
    }

    // "&" would underline the next letter instead of showing.
    static string MenuText(string text)
    {
        return text.Replace("&", "&&");
    }

    public string[] ListScripts()
    {
        return Launchers.ListScripts(settings.ScriptsFolder);
    }

    public string[] ListProjects()
    {
        return Launchers.ListProjects(settings.ScriptsFolder);
    }

    public string[] ListCommands(string project)
    {
        return Launchers.ListCommands(settings.ScriptsFolder, project);
    }

    public void RunScript(string label)
    {
        ReportFailure(scriptsIcon, Launchers.RunScript(settings.ScriptsFolder, label));
    }

    public void RunCommand(string project, string key)
    {
        ReportFailure(projectsIcon, Launchers.RunCommand(settings.ScriptsFolder, project, key));
    }

    public void RunCommands(string project, string[] keys)
    {
        ReportFailure(projectsIcon, Launchers.RunCommands(settings.ScriptsFolder, project, keys));
    }

    void ReportFailure(NotifyIcon icon, Task run)
    {
        run.ContinueWith(task =>
        {
            if (task.IsFaulted) ShowNotification(icon, Loc.T("notify.error"), task.Exception.GetBaseException().Message);
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    void ShowNotification(NotifyIcon icon, string title, string message)
    {
        icon.ShowBalloonTip(NotificationMilliseconds, title, message, ToolTipIcon.Info);
    }

    public void ApplySettings(AppSettings changed)
    {
        AppSettings previous = settings;
        settings = changed;
        SaveSettings();

        if (previous.ScriptsIcon != changed.ScriptsIcon || previous.ProjectsIcon != changed.ProjectsIcon) UpdateIcons();
        if (previous.Theme != changed.Theme)
        {
            Theme.Choice = changed.Theme;
            Theme.Refresh();
            // Called from a control on the Home window, which is replaced; wait until its handler has returned.
            SynchronizationContext.Current.Post(delegate { ClosePicker(); RebuildMenus(); if (home != null) ReplaceHome(); }, null);
        }
        if (previous.Language != changed.Language)
        {
            Loc.Language = changed.Language;
            SynchronizationContext.Current.Post(delegate { ClosePicker(); RebuildMenus(); if (home != null) home.RebuildForLanguage(); }, null);
        }
    }

    void SaveSettings()
    {
        try
        {
            SettingsStore.Save(settings);
        }
        catch (IOException error)
        {
            ShowNotification(scriptsIcon, Loc.T("notify.error"), error.Message);
        }
        catch (UnauthorizedAccessException error)
        {
            ShowNotification(scriptsIcon, Loc.T("notify.error"), error.Message);
        }
    }
}
