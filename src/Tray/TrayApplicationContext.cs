using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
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
    readonly LocalCatalog catalog = new LocalCatalog(AppInfo.CatalogPath);
    readonly Dictionary<NotifyIcon, ContextMenuStrip> entryMenus = new Dictionary<NotifyIcon, ContextMenuStrip>();
    AppSettings settings;
    HomeForm home;
    ChooseFromListDialog picker;
    bool hasExplainedTray;
    bool checkingForUpdates;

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
    public LocalCatalog LocalCatalog { get { return settings.ScriptsFolder.Length == 0 ? catalog : null; } }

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
        var localPage = old.CurrentView as LocalEntriesPage;
        if (localPage != null && localPage.Project != null) form.ShowLocalProject(localPage.Project);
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
        ReplaceMenu(scriptsIcon, EntryKind.Script);
        ReplaceMenu(projectsIcon, EntryKind.Project);
    }

    // Left click: the entries only. Right click: the app menu (Open, Settings, Exit).
    void ReplaceMenu(NotifyIcon icon, EntryKind kind)
    {
        ContextMenuStrip entries = ThemedMenu.Create();
        Task<string[]> pendingList = null;
        entries.Opening += async (sender, e) =>
        {
            // Read the lists on every open so edits to menu.txt and commands.txt show up without a restart, at the scale
            // of the tray's display.
            UseTrayDisplayScale();
            e.Cancel = false; // WinForms cancels opening a menu that was empty when it started to open
            string folder = settings.ScriptsFolder;
            if (folder.Length == 0)
            {
                ThemedMenu.Refill(entries, items => FillLocalMenu(items, kind, null));
                return;
            }

            ThemedMenu.Refill(entries, delegate { });
            if (pendingList == null || pendingList.IsCompleted)
                pendingList = Task.Run(() => kind == EntryKind.Script ? Launchers.ListScripts(folder) : Launchers.ListProjects(folder));
            Task<string[]> read = pendingList;
            try
            {
                await PopulateConnectedMenu(entries, read, (items, names) =>
                {
                    if (kind == EntryKind.Script) FillScriptsMenu(items, names);
                    else FillProjectsMenu(items, folder, names);
                });
            }
            finally
            {
                if (pendingList == read) pendingList = null;
            }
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
        ThemedMenu.AddItem(items, Loc.T("menu.checkUpdates"), Glyphs.Info, delegate { CheckForUpdates(); });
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
        var dialog = new ChooseFromListDialog(this, isProjects, delegate
        {
            ClosePicker();
            ShowHome(isProjects ? HomePage.Projects : HomePage.Scripts);
        });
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

    void FillScriptsMenu(ToolStripItemCollection items, string[] labels)
    {
        foreach (string label in labels)
            ThemedMenu.AddItem(items, MenuText(label), Glyphs.Play, delegate { RunScript(label); });
    }

    void FillProjectsMenu(ToolStripItemCollection items, string folder, string[] projects)
    {
        foreach (string project in projects)
        {
            ToolStripMenuItem projectItem = ThemedMenu.AddItem(items, MenuText(project), Glyphs.Folder, null);
            // The placeholder shows the sub-menu arrow; the commands are read only when the sub-menu opens.
            AddNote(projectItem.DropDownItems, Loc.T("menu.loading"));
            bool isFilled = false;
            projectItem.DropDownOpening += async delegate
            {
                if (isFilled) return;
                isFilled = true;
                ClearItems(projectItem.DropDownItems);
                await PopulateConnectedMenu(projectItem.DropDown, Task.Run(() => Launchers.ListCommands(folder, project)), (commands, keys) =>
                {
                    foreach (string key in keys)
                        ThemedMenu.AddItem(commands, MenuText(key), Glyphs.Play, delegate { RunCommand(project, key); });
                });
            };
        }
    }

    void FillLocalMenu(ToolStripItemCollection items, EntryKind kind, LocalEntry parent)
    {
        LocalEntry[] page;
        try
        {
            page = catalog.List(kind, parent == null ? null : parent.Id, "", null);
        }
        catch (InvalidOperationException error)
        {
            AddNote(items, error.Message);
            return;
        }
        foreach (LocalEntry entry in page.Take(LocalCatalog.PageSize))
        {
            if (kind != EntryKind.Project)
            {
                ThemedMenu.AddItem(items, MenuText(entry.Name), Glyphs.Play, delegate { RunLocal(new[] { entry.Id }, kind == EntryKind.Command); });
                continue;
            }
            var item = ThemedMenu.AddItem(items, MenuText(entry.Name), Glyphs.Folder, null);
            AddNote(item.DropDownItems, Loc.T("menu.loading"));
            bool filled = false;
            item.DropDownOpening += delegate
            {
                if (filled) return;
                filled = true;
                ClearItems(item.DropDownItems);
                FillLocalMenu(item.DropDownItems, EntryKind.Command, entry);
            };
        }
        if (page.Length == 0 || page.Length > LocalCatalog.PageSize)
        {
            bool empty = page.Length == 0;
            string label = empty ? LocalEntriesPage.AddLabel(kind) : Loc.T("local.seeAll");
            ThemedMenu.AddItem(items, MenuText(label), null, delegate
            {
                ShowHome(null);
                if (parent != null) home.ShowLocalProject(parent);
                else home.ShowPage(kind == EntryKind.Script ? HomePage.Scripts : HomePage.Projects);
                if (empty) home.BeginInvoke(new Action(((LocalEntriesPage)home.CurrentView).AddEntry));
            });
        }
    }

    internal static async Task PopulateConnectedMenu(ToolStripDropDown menu, Task<string[]> read, Action<ToolStripItemCollection, string[]> fill)
    {
        float scale = DisplayScale.Factor;
        AddNote(menu.Items, Loc.T("menu.loading"));
        ToolStripItem loading = menu.Items[0];
        string[] entries = null;
        string note = null;
        try
        {
            entries = await read;
            if (entries.Length == 0) note = Loc.T("menu.empty");
        }
        catch (InvalidOperationException error)
        {
            note = error.Message.Split('\n')[0].Trim();
        }

        // The menu may have opened again or been replaced while Node was running.
        if (menu.IsDisposed || loading.Owner != menu) return;
        float previousScale = DisplayScale.Factor;
        DisplayScale.UseDpi((uint)Math.Round(scale * 96));
        menu.SuspendLayout();
        try
        {
            if (note != null) AddNote(menu.Items, note);
            else fill(menu.Items, entries);
            loading.Dispose();
        }
        finally
        {
            DisplayScale.UseDpi((uint)Math.Round(previousScale * 96));
            menu.ResumeLayout(true);
        }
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
        string folder = settings.ScriptsFolder;
        ProjectShell shell = settings.ProjectShell;
        bool allScripts = settings.AllScriptsAsAdministrator;
        ReportFailure(scriptsIcon, Task.Run(async delegate
        {
            bool elevate = !Elevation.IsElevated && (allScripts ||
                catalog.RepositoryEntriesAsAdministrator(folder, EntryKind.Script, new[] { label }).Contains(label));
            await Launchers.RunScript(folder, label, elevate, shell);
        }));
    }

    public HashSet<string> RepositoryEntriesAsAdministrator(string folder, EntryKind kind, string[] labels, string project = null)
    {
        return catalog.RepositoryEntriesAsAdministrator(folder, kind, labels, project);
    }

    public void SetRepositoryEntryAdministrator(string folder, EntryKind kind, string label, bool enabled, string project = null)
    {
        catalog.SetRepositoryEntryAdministrator(folder, kind, label, enabled, project);
    }

    public bool SetAllScriptsAsAdministrator(bool enabled)
    {
        bool previous = settings.AllScriptsAsAdministrator;
        settings.AllScriptsAsAdministrator = enabled;
        if (!SaveSettings()) settings.AllScriptsAsAdministrator = previous;
        return settings.AllScriptsAsAdministrator;
    }

    public void RunCommand(string project, string key)
    {
        RunCommands(project, new[] { key });
    }

    public void RunCommands(string project, string[] keys)
    {
        string folder = settings.ScriptsFolder;
        ProjectShell shell = settings.ProjectShell;
        ReportFailure(projectsIcon, Task.Run(async delegate
        {
            if (Elevation.IsElevated)
            {
                await Launchers.RunCommands(folder, project, keys, false, shell);
                return;
            }
            if (catalog.RepositoryEntriesAsAdministrator(folder, EntryKind.Project, new[] { project }).Contains(project))
            {
                await Launchers.RunCommands(folder, project, keys, true, shell);
                return;
            }
            var administrators = catalog.RepositoryEntriesAsAdministrator(folder, EntryKind.Command, keys, project);
            await Task.WhenAll(keys.GroupBy(administrators.Contains).Select(group =>
                Launchers.RunCommands(folder, project, group.ToArray(), group.Key, shell)));
        }));
    }

    public void RunLocal(string[] ids, bool isProject)
    {
        ProjectShell shell = settings.ProjectShell;
        bool allScripts = settings.AllScriptsAsAdministrator;
        ReportFailure(isProject ? projectsIcon : scriptsIcon, Task.Factory.StartNew(delegate
        {
            var actions = ids.Select(catalog.Get).Select(entry =>
            {
                LocalEntry project = entry.Kind == EntryKind.Command ? catalog.Get(entry.ParentId) : null;
                return new
                {
                    Console = LocalRun.Prepare(entry, project, true, shell),
                    RequestAdministrator = entry.RunAsAdministrator || (project != null && project.RunAsAdministrator) ||
                        (entry.Kind == EntryKind.Script && allScripts)
                };
            }).ToArray();
            bool declined = false;
            foreach (var action in actions)
            {
                if (declined && action.RequestAdministrator) continue;
                if (!LocalRun.Start(action.Console, action.RequestAdministrator)) declined = true;
            }
        }));
    }

    public void RunDemo()
    {
        ReportFailure(scriptsIcon, Task.Factory.StartNew(LocalRun.Demo));
    }

    public void CheckForUpdates()
    {
        if (checkingForUpdates) return;
        checkingForUpdates = true;
        Task.Factory.StartNew(() => UpdateChecker.FetchLatest()).ContinueWith(task =>
        {
            checkingForUpdates = false;
            if (task.IsFaulted)
            {
                ShowNotification(scriptsIcon, Loc.T("update.failed"), task.Exception.GetBaseException().Message);
                return;
            }
            var release = task.Result;
            if (release == null || !UpdateChecker.IsNewerThanCurrent(release))
            {
                string message = release == null ? Loc.T("update.unavailable") : string.Format(Loc.T("update.upToDate"), AppInfo.Version);
                ShowNotification(scriptsIcon, AppInfo.Name, message);
                return;
            }
            bool canInstall = UpdateInstaller.CanInstall && release.InstallerUrl != null;
            string question = string.Format(Loc.T(canInstall ? "update.availableInstall" : "update.available"), release.Version, AppInfo.Version);
            if (MessageBox.Show(home, question, AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes) return;
            if (!canInstall)
            {
                ReportFailure(scriptsIcon, Task.Factory.StartNew(delegate
                {
                    using (Process.Start(new ProcessStartInfo(release.PageUrl) { UseShellExecute = true })) { }
                }));
                return;
            }
            checkingForUpdates = true;
            ShowNotification(scriptsIcon, AppInfo.Name, string.Format(Loc.T("update.downloading"), release.Version));
            Task.Factory.StartNew(() => UpdateInstaller.Launch(UpdateInstaller.Download(release))).ContinueWith(update =>
            {
                checkingForUpdates = false;
                if (update.IsFaulted) ShowNotification(scriptsIcon, Loc.T("update.failed"), update.Exception.GetBaseException().Message);
                else if (update.Result) ExitThread();
                else ShowNotification(scriptsIcon, AppInfo.Name, Loc.T("update.cancelled"));
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }, TaskScheduler.FromCurrentSynchronizationContext());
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

        if (previous.ScriptsFolder != changed.ScriptsFolder)
            SynchronizationContext.Current.Post(delegate { ClosePicker(); RebuildMenus(); if (home != null) home.RefreshPage(); }, null);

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

    public bool SetRunAsAdministrator(bool enabled)
    {
        bool previous = settings.RunAsAdministrator;
        settings.RunAsAdministrator = enabled;
        if (!SaveSettings())
        {
            settings.RunAsAdministrator = previous;
            return previous;
        }

        if (!enabled)
        {
            if (Elevation.IsElevated) ShowNotification(scriptsIcon, AppInfo.Name, Loc.T("notify.adminOffNextStart"));
            return false;
        }
        if (Elevation.IsElevated) return true;

        try
        {
            if (Elevation.TryStartElevated(Elevation.RestartArgument))
            {
                SynchronizationContext.Current.Post(delegate { ExitThread(); }, null);
                return true;
            }
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            ShowNotification(scriptsIcon, Loc.T("notify.error"), error.Message);
        }
        settings.RunAsAdministrator = false;
        SaveSettings();
        return false;
    }

    bool SaveSettings()
    {
        try
        {
            SettingsStore.Save(settings);
            return true;
        }
        catch (IOException error)
        {
            ShowNotification(scriptsIcon, Loc.T("notify.error"), error.Message);
        }
        catch (UnauthorizedAccessException error)
        {
            ShowNotification(scriptsIcon, Loc.T("notify.error"), error.Message);
        }
        return false;
    }
}
