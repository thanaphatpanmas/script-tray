using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

// The left-click picker (Settings → "When an icon is clicked" → window), in the steps of the Mac shortcuts' "Choose from
// List": Script Runner asks for a script and runs it; Project Launcher asks for a project, then for one or more of its
// commands, and runs them together. Centred on the display with the pointer; the close button, Cancel or Esc closes it.
class ChooseFromListDialog : ThemedForm
{
    const int EdgeMargin = 16;
    const int ControlHeight = 32;
    const int DialogWidth = 440;
    const int DialogHeight = 520;

    readonly IHomeHost host;
    readonly bool isProjects;
    readonly ThemedButton backButton = new ThemedButton { Glyph = Glyphs.Back, Look = ButtonLook.Subtle, IsIconOnly = true };
    readonly ThemedButton closeButton = new ThemedButton { Glyph = Glyphs.Close, Look = ButtonLook.Subtle, IsIconOnly = true };
    readonly Label prompt = new Label();
    readonly Label caption = new Label();
    readonly TextBox searchBox = new TextBox();
    readonly ChoiceList list = new ChoiceList();
    readonly Label status = new Label();
    readonly Panel footer = new Panel();
    readonly ThemedButton runButton = new ThemedButton { Look = ButtonLook.Accent };
    readonly ThemedButton cancelButton = new ThemedButton();
    readonly LocalCatalog catalog;
    readonly ThemedButton firstPage;
    readonly ThemedButton nextPage;
    readonly Timer searchTimer = new Timer { Interval = 150 };
    readonly Dictionary<string, LocalEntry> selectedLocal = new Dictionary<string, LocalEntry>();
    LocalEntry localProject;
    string nextKey;
    bool resettingSearch;

    string[] entries = new string[0];
    Action<string[]> chosen;
    int step;

    public ChooseFromListDialog(IHomeHost host, bool isProjects, Action openHome = null)
    {
        this.host = host;
        this.isProjects = isProjects;
        catalog = host.LocalCatalog;
        Text = Loc.T(isProjects ? "tray.projects" : "tray.scripts");
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        KeyPreview = true;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(DisplayScale.Scale(DialogWidth), DisplayScale.Scale(DialogHeight));
        Padding = new Padding(DisplayScale.Scale(EdgeMargin));
        BuildLayout();
        if (catalog != null)
        {
            list.KeyForItem = item => ((LocalEntry)item).Id;
            searchBox.MaxLength = 160;
            firstPage = LocalEntriesPage.Button(Loc.T("local.firstPage"), delegate { LoadLocalPage(null); }, ButtonLook.Subtle);
            nextPage = LocalEntriesPage.Button(Loc.T("local.nextPage"), delegate { LoadLocalPage(nextKey); }, ButtonLook.Subtle);
            var navigation = LocalEntriesPage.Buttons(firstPage, nextPage);
            if (openHome != null) navigation.Controls.Add(LocalEntriesPage.Button(Loc.T("menu.open"), openHome, ButtonLook.Subtle));
            navigation.Dock = DockStyle.Bottom;
            Controls.Add(navigation);
            searchTimer.Tick += delegate { LoadLocalPage(null); };
            ShowLocalStep(null);
        }
        else if (isProjects) ShowProjects();
        else ShowStep(Loc.T("picker.selectScript"), Text, host.ListScripts, false, labels => Finish(delegate { host.RunScript(labels[0]); }), null);
    }

    public bool IsProjects { get { return isProjects; } }

    public bool IsLoading { get; private set; }

    public string Prompt { get { return prompt.Text; } }

    public string SearchText
    {
        get { return searchBox.Text; }
        set { searchBox.Text = value; }
    }

    public ChoiceList List { get { return list; } }

    // A click on a row, or Enter on the highlighted one: chooses it, or with check boxes ticks it.
    public void ActivateItem(int index)
    {
        if (index < 0 || index >= list.Items.Count) return;
        if (catalog != null)
        {
            var entry = (LocalEntry)list.Items[index];
            if (entry.Kind == EntryKind.Project)
                BeginInvoke(new Action(delegate { ShowLocalStep(entry); }));
            else if (entry.Kind == EntryKind.Script)
                RunLocal(new[] { entry.Id });
            else if (selectedLocal.Remove(entry.Id) || selectedLocal.Count < LocalCatalog.PageSize)
            {
                if (!list.CheckedItems.Contains(entry.Id)) selectedLocal.Add(entry.Id, entry);
                list.ToggleChecked(index);
                UpdateRunButton();
            }
            return;
        }
        if (list.ShowsChecks)
        {
            list.ToggleChecked(index);
            UpdateRunButton();
            return;
        }
        chosen(new[] { (string)list.Items[index] });
    }

    // Runs the ticked commands, in the order of the list.
    public void RunChecked()
    {
        if (catalog != null)
        {
            if (selectedLocal.Count > 0) RunLocal(selectedLocal.Values.OrderBy(entry => entry.SortKey, StringComparer.Ordinal).Select(entry => entry.Id).ToArray());
            return;
        }
        string[] picked = entries.Where(list.CheckedItems.Contains).ToArray();
        if (picked.Length > 0) chosen(picked);
    }

    void RunLocal(string[] ids)
    {
        Finish(delegate { host.RunLocal(ids, isProjects); });
    }

    void ShowLocalStep(LocalEntry project)
    {
        localProject = project;
        list.ShowsChecks = project != null;
        list.CheckedItems.Clear();
        selectedLocal.Clear();
        SetBackAction(project == null ? null : new Action(delegate { ShowLocalStep(null); }));
        footer.Visible = project != null;
        prompt.Text = project != null ? Loc.T("picker.selectCommands")
            : isProjects ? Loc.T("picker.selectProject") : Loc.T("picker.selectScript");
        caption.Text = project == null ? Text : project.Name;
        resettingSearch = true;
        searchBox.Text = "";
        resettingSearch = false;
        UpdateRunButton();
        LoadLocalPage(null);
        if (Visible) searchBox.Focus();
    }

    void LoadLocalPage(string after)
    {
        searchTimer.Stop();
        int request = ++step;
        string search = searchBox.Text;
        string parent = localProject == null ? null : localProject.Id;
        EntryKind kind = parent != null ? EntryKind.Command : isProjects ? EntryKind.Project : EntryKind.Script;
        firstPage.Visible = after != null;
        nextPage.Visible = false;
        IsLoading = true;
        ShowStatus(Loc.T("home.loading"), Theme.SecondaryText);
        Task.Factory.StartNew(() => catalog.List(kind, parent, search, after)).ContinueWith(task =>
        {
            if (IsDisposed || request != step) return;
            IsLoading = false;
            if (task.IsFaulted)
            {
                ShowStatus(task.Exception.GetBaseException().Message, Theme.Danger);
                return;
            }
            LocalEntry[] page = task.Result;
            if (page.Length == 0)
            {
                ShowStatus(search.Trim().Length == 0 ? Loc.T("home.empty") : string.Format(Loc.T("home.noMatches"), search.Trim()), Theme.SecondaryText);
                return;
            }
            SetItems(page.Take(LocalCatalog.PageSize).ToArray());
            nextKey = page.Length > LocalCatalog.PageSize ? page[LocalCatalog.PageSize - 1].SortKey : null;
            nextPage.Visible = nextKey != null;
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    public void ShowCommands(string project)
    {
        ShowStep(Loc.T("picker.selectCommands"), Text + " · " + project, delegate { return host.ListCommands(project); }, true,
            keys => Finish(delegate { host.RunCommands(project, keys); }), ShowProjects);
    }

    void ShowProjects()
    {
        ShowStep(Loc.T("picker.selectProject"), Text, host.ListProjects, false, projects => BeginInvoke(new Action(delegate { ShowCommands(projects[0]); })), null);
    }

    // Starts the run and closes, after the click that chose it has been handled.
    void Finish(Action run)
    {
        run();
        BeginInvoke(new Action(Close));
    }

    void ShowStep(string promptText, string captionText, Func<string[]> read, bool showsChecks, Action<string[]> onChosen, Action back)
    {
        int thisStep = ++step;
        prompt.Text = promptText;
        caption.Text = captionText;
        SetBackAction(back);
        footer.Visible = showsChecks;
        list.ShowsChecks = showsChecks;
        list.CheckedItems.Clear();
        chosen = onChosen;
        entries = new string[0];
        IsLoading = true;
        searchBox.Text = string.Empty;
        ShowStatus(Loc.T("home.loading"), Theme.SecondaryText);
        UpdateRunButton();
        if (Visible) searchBox.Focus();

        Task.Factory.StartNew(read).ContinueWith(task =>
        {
            if (IsDisposed || thisStep != step) return; // the user has moved on
            IsLoading = false;
            if (task.IsFaulted)
            {
                ShowStatus(task.Exception.GetBaseException().Message, Theme.Danger);
                return;
            }
            entries = task.Result;
            ShowMatches();
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    void SetBackAction(Action back)
    {
        backButton.Visible = back != null;
        backButton.Tag = back;
        prompt.Padding = new Padding(back == null ? 0 : DisplayScale.Scale(8), 0, 0, 0);
    }

    void ShowMatches()
    {
        if (IsLoading) return;
        string[] matches = LauncherPage.Filter(entries, searchBox.Text);
        if (entries.Length == 0)
        {
            ShowStatus(Loc.T("home.empty"), Theme.SecondaryText);
            return;
        }
        if (matches.Length == 0)
        {
            ShowStatus(string.Format(Loc.T("home.noMatches"), searchBox.Text.Trim()), Theme.SecondaryText);
            return;
        }
        SetItems(matches);
    }

    void SetItems(object[] matches)
    {
        list.BeginUpdate();
        list.Items.Clear();
        list.Items.AddRange(matches);
        list.SelectedIndex = 0; // Enter picks the best match, as in Shortcuts
        list.EndUpdate();
        status.Visible = false;
        list.Visible = true;
    }

    void ShowStatus(string text, Color color)
    {
        status.Text = text;
        status.ForeColor = color;
        status.Visible = true;
        list.Visible = false;
    }

    void UpdateRunButton()
    {
        int count = list.CheckedItems.Count;
        runButton.Enabled = count > 0;
        runButton.Text = count > 1 ? string.Format(Loc.T("picker.runCount"), count) : Loc.T("picker.run");
        runButton.Size = new Size(Math.Max(DisplayScale.Scale(96), runButton.GetPreferredSize(Size.Empty).Width), DisplayScale.Scale(ControlHeight));
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        searchBox.Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) searchTimer.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (ActiveControl is ThemedButton && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)) return;
        switch (e.KeyCode)
        {
            case Keys.Escape:
                Close();
                break;
            case Keys.Up:
            case Keys.Down:
                if (!list.Visible || list.Items.Count == 0) return;
                int index = list.SelectedIndex + (e.KeyCode == Keys.Down ? 1 : -1);
                list.SelectedIndex = Math.Max(0, Math.Min(list.Items.Count - 1, index));
                break;
            case Keys.Enter:
                if (list.ShowsChecks && list.CheckedItems.Count > 0) RunChecked();
                else if (list.ShowsChecks && list.Visible && list.SelectedIndex >= 0)
                {
                    if (catalog == null) chosen(new[] { (string)list.SelectedItem });
                    else RunLocal(new[] { ((LocalEntry)list.SelectedItem).Id });
                }
                else if (list.Visible) ActivateItem(list.SelectedIndex);
                break;
            case Keys.Space:
                if (!list.ShowsChecks || searchBox.Focused || !list.Visible) return;
                ActivateItem(list.SelectedIndex);
                break;
            default:
                return;
        }
        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    // A thin outline, since the window has no frame (Windows 11 adds its own rounded border and shadow on top).
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using (var pen = new Pen(Theme.ControlBorder))
            e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.RoundCorners(Handle);
    }

    void BuildLayout()
    {
        int controlHeight = DisplayScale.Scale(ControlHeight);
        int gap = DisplayScale.Scale(8);

        list.Dock = DockStyle.Fill;
        list.MouseClick += (sender, e) => { if (e.Button == MouseButtons.Left) ActivateItem(list.IndexFromPoint(e.Location)); };
        Controls.Add(list);

        status.Dock = DockStyle.Fill;
        status.Font = Theme.Body;
        status.Padding = new Padding(0, gap, 0, 0);
        Controls.Add(status);

        cancelButton.Text = Loc.T("picker.cancel");
        cancelButton.Size = new Size(Math.Max(DisplayScale.Scale(96), cancelButton.GetPreferredSize(Size.Empty).Width), controlHeight);
        cancelButton.Click += delegate { Close(); };
        runButton.Click += delegate { RunChecked(); };
        footer.Dock = DockStyle.Bottom;
        footer.Height = controlHeight + DisplayScale.Scale(12);
        footer.Layout += delegate
        {
            runButton.Location = new Point(footer.Width - runButton.Width, footer.Height - controlHeight);
            cancelButton.Location = new Point(runButton.Left - gap - cancelButton.Width, runButton.Top);
        };
        footer.Controls.Add(runButton);
        footer.Controls.Add(cancelButton);
        Controls.Add(footer);

        // Docked to the top in reverse: the last one added sits highest.
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = gap });
        var searchFrame = new InputFrame(searchBox) { Dock = DockStyle.Top };
        searchBox.HandleCreated += delegate { NativeMethods.SendMessage(searchBox.Handle, NativeMethods.EmSetCueBanner, (IntPtr)1, Loc.T("picker.search")); };
        searchBox.TextChanged += delegate
        {
            if (catalog == null) ShowMatches();
            else if (!resettingSearch)
            {
                step++;
                IsLoading = true;
                nextPage.Visible = false;
                firstPage.Visible = false;
                ShowStatus(Loc.T("home.loading"), Theme.SecondaryText);
                searchTimer.Stop();
                searchTimer.Start();
            }
        };
        Controls.Add(searchFrame);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = DisplayScale.Scale(12) });

        caption.Dock = DockStyle.Top;
        caption.Font = Theme.Caption;
        caption.ForeColor = Theme.SecondaryText;
        caption.Height = DisplayScale.Scale(20);
        caption.AutoEllipsis = true;
        caption.UseMnemonic = false;
        Controls.Add(caption);

        int gapBelow = DisplayScale.Scale(4);
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = controlHeight + gapBelow,
            Padding = new Padding(0, 0, 0, gapBelow)
        };
        closeButton.Size = new Size(controlHeight, controlHeight);
        closeButton.Dock = DockStyle.Right;
        closeButton.AccessibleName = Loc.T("picker.close");
        closeButton.Click += delegate { Close(); };
        backButton.Size = new Size(controlHeight, controlHeight);
        backButton.Dock = DockStyle.Left;
        backButton.AccessibleName = Loc.T("picker.back");
        backButton.Click += delegate { var back = backButton.Tag as Action; if (back != null) back(); };
        prompt.Dock = DockStyle.Fill;
        prompt.Font = Theme.Subtitle;
        prompt.ForeColor = Theme.Text;
        prompt.TextAlign = ContentAlignment.MiddleLeft;
        prompt.AutoEllipsis = true;
        prompt.UseMnemonic = false;
        header.Controls.Add(prompt);
        header.Controls.Add(backButton);
        header.Controls.Add(closeButton);
        Controls.Add(header);
    }
}
