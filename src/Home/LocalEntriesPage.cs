using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed class LocalEntriesPage : StackPanel
{
    readonly IHomeHost host;
    readonly LocalCatalog catalog;
    readonly EntryKind kind;
    readonly LocalEntry project;
    readonly Action<LocalEntry> openProject;
    readonly TextBox search = new TextBox { MaxLength = 160 };
    readonly WrappingLabel status = new WrappingLabel { Font = Theme.Body, ForeColor = Theme.SecondaryText };
    readonly StackPanel results = new StackPanel { AutoScroll = false };
    readonly ThemedButton first;
    readonly ThemedButton next;
    readonly System.Windows.Forms.Timer searchTimer = new System.Windows.Forms.Timer { Interval = 150 };
    string nextKey;
    int generation;

    public LocalEntriesPage(IHomeHost host, EntryKind kind, LocalEntry project, Action back, Action<LocalEntry> openProject)
    {
        this.host = host;
        this.catalog = host.LocalCatalog;
        this.kind = kind;
        this.project = project;
        this.openProject = openProject;
        Padding = new Padding(DisplayScale.Scale(32), DisplayScale.Scale(24), DisplayScale.Scale(32), DisplayScale.Scale(32));
        MaxContentWidth = 900;

        if (back != null) Controls.Add(Buttons(Button(Loc.T("home.allProjects"), back, ButtonLook.Subtle)));
        Controls.Add(TextLabels.Title(project != null ? project.Name : kind == EntryKind.Script ? Loc.T("home.scripts") : Loc.T("home.projects")));
        var add = Button(AddLabel(kind), AddEntry, ButtonLook.Accent);
        var actions = Buttons(add);
        if (kind == EntryKind.Script)
        {
            actions.Controls.Add(Button(Loc.T("local.demo"), host.RunDemo, ButtonLook.Standard));
            Controls.Add(LauncherPage.CreateAllScriptsAdminCard(host, new ToggleSwitch()));
        }
        Controls.Add(actions);

        search.AccessibleName = Loc.T("local.search");
        search.HandleCreated += delegate { NativeMethods.SendMessage(search.Handle, NativeMethods.EmSetCueBanner, (IntPtr)1, Loc.T("local.search")); };
        search.TextChanged += delegate { generation++; searchTimer.Stop(); searchTimer.Start(); };
        searchTimer.Tick += delegate { LoadPage(null); };
        Controls.Add(new InputFrame(search) { Margin = new Padding(0, 0, 0, DisplayScale.Scale(12)) });
        Controls.Add(status);
        first = Button(Loc.T("local.firstPage"), delegate { LoadPage(null); }, ButtonLook.Subtle);
        next = Button(Loc.T("local.nextPage"), delegate { LoadPage(nextKey); }, ButtonLook.Subtle);
        Controls.Add(Buttons(first, next));
        Controls.Add(results);
        LoadPage(null);
    }

    public LocalEntry Project { get { return project; } }
    public bool IsLoading { get; private set; }
    public void FocusSearch() { search.Focus(); }
    public void AddEntry() { Edit(new LocalEntry { Kind = kind, ParentId = project == null ? null : project.Id }); }

    public static string AddLabel(EntryKind kind)
    {
        if (kind == EntryKind.Script) return Loc.T("local.addScript");
        return kind == EntryKind.Project ? Loc.T("local.addProject") : Loc.T("local.addCommand");
    }

    public static ThemedButton Button(string text, Action click, ButtonLook look)
    {
        var button = new ThemedButton { Text = text, Look = look };
        button.Size = button.GetPreferredSize(Size.Empty);
        button.Click += delegate { click(); };
        return button;
    }

    public static FlowLayoutPanel Buttons(params Control[] buttons)
    {
        var panel = new FlowLayoutPanel { Height = DisplayScale.Scale(42), WrapContents = false };
        panel.Controls.AddRange(buttons);
        return panel;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) searchTimer.Dispose();
        base.Dispose(disposing);
    }

    void Edit(LocalEntry entry)
    {
        // Edit a fresh copy in case the previous page read predates an edit.
        try
        {
            if (entry.Id != null) entry = catalog.Get(entry.Id);
            string inheritedAdmin = null;
            if (kind == EntryKind.Script && host.Settings.AllScriptsAsAdministrator) inheritedAdmin = "local.adminScriptsEnabled";
            if (kind == EntryKind.Command && project.RunAsAdministrator) inheritedAdmin = "local.adminProjectEnabled";
            using (var editor = new LocalEntryEditor(catalog, entry, host.Settings.RunAsAdministrator, inheritedAdmin))
                if (editor.ShowDialog(FindForm()) == DialogResult.OK) LoadPage(null);
        }
        catch (InvalidOperationException error)
        {
            status.ForeColor = Theme.Danger;
            status.Text = error.Message;
        }
    }

    void LoadPage(string after)
    {
        searchTimer.Stop();
        IsLoading = true;
        int request = ++generation;
        string query = search.Text;
        string parent = project == null ? null : project.Id;
        first.Visible = after != null;
        next.Visible = false;
        next.Parent.Visible = after != null;
        status.ForeColor = Theme.SecondaryText;
        status.Text = Loc.T("home.loading");
        status.Visible = true;
        while (results.Controls.Count > 0) results.Controls[0].Dispose();
        results.Height = 0;
        Task.Factory.StartNew(() => catalog.List(kind, parent, query, after)).ContinueWith(task =>
        {
            if (IsDisposed || request != generation) return;
            IsLoading = false;
            if (task.IsFaulted)
            {
                status.ForeColor = Theme.Danger;
                status.Text = task.Exception.GetBaseException().Message;
                return;
            }
            LocalEntry[] page = task.Result;
            LocalEntry[] visible = page.Take(LocalCatalog.PageSize).ToArray();
            status.Visible = visible.Length == 0;
            status.Text = visible.Length == 0
                ? (query.Trim().Length == 0 ? Loc.T("home.empty") : string.Format(Loc.T("home.noMatches"), query.Trim()))
                : "";
            foreach (LocalEntry entry in visible) AddRow(entry);
            results.Height = results.Controls.Cast<Control>().Sum(row => row.Height + row.Margin.Vertical);
            nextKey = page.Length > LocalCatalog.PageSize ? visible[visible.Length - 1].SortKey : null;
            next.Visible = nextKey != null;
            next.Parent.Visible = after != null || nextKey != null;
            PerformLayout();
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    void AddRow(LocalEntry entry)
    {
        var edit = Button(Loc.T("local.edit"), delegate { Edit(entry); }, ButtonLook.Subtle);
        edit.AccessibleName = string.Format(Loc.T("local.editEntry"), entry.Name);
        var isProject = kind == EntryKind.Project;
        var action = Button(isProject ? Loc.T("local.openProject") : Loc.T("picker.run"),
            delegate
            {
                if (isProject) openProject(entry);
                else host.RunLocal(new[] { entry.Id }, kind == EntryKind.Command);
            }, ButtonLook.Standard);
        action.AccessibleName = string.Format(isProject ? Loc.T("local.openEntry") : Loc.T("local.runEntry"), entry.Name);
        var buttons = Buttons(action, edit);
        buttons.Width = action.Width + edit.Width + action.Margin.Horizontal + edit.Margin.Horizontal;
        var row = new SettingCard(isProject ? Glyphs.Folder : Glyphs.Play, entry.Name,
            isProject ? entry.Directory : entry.Target, buttons) { IsDescriptionPath = kind != EntryKind.Command };
        results.Controls.Add(row);
    }
}
