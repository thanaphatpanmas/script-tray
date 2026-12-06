using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

sealed class LocalEntryEditor : ThemedForm
{
    readonly LocalCatalog catalog;
    readonly LocalEntry entry;
    readonly TextBox name = new TextBox { MaxLength = 160 };
    readonly TextBox target = new TextBox { MaxLength = 4096 };
    readonly TextBox arguments = new TextBox { MaxLength = 4096 };
    readonly TextBox directory = new TextBox { MaxLength = 4096 };
    readonly WrappingLabel status = new WrappingLabel { ForeColor = Theme.Danger, Font = Theme.Body };
    readonly ToggleSwitch adminSwitch = new ToggleSwitch();

    public LocalEntryEditor(LocalCatalog catalog, LocalEntry entry, bool appRunsAsAdministrator, string inheritedAdminHint = null)
    {
        this.catalog = catalog;
        this.entry = entry;
        Text = entry.Id == null ? LocalEntriesPage.AddLabel(entry.Kind) : Loc.T("local.edit");
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        ClientSize = new Size(DisplayScale.Scale(560), DisplayScale.Scale(entry.Kind == EntryKind.Script ? 456 : 420));
        MinimumSize = new Size(DisplayScale.Scale(500), DisplayScale.Scale(400));

        var fields = new StackPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(DisplayScale.Scale(24))
        };
        name.Text = entry.Name ?? "";
        target.Text = entry.Target ?? "";
        arguments.Text = entry.Arguments ?? "";
        directory.Text = entry.Directory ?? "";
        AddField(fields, Loc.T("local.name"), name, null);
        if (entry.Kind == EntryKind.Script)
        {
            AddField(fields, Loc.T("local.file"), target, BrowseScript);
            AddField(fields, Loc.T("local.arguments"), arguments, null);
            AddField(fields, Loc.T("local.workingFolder"), directory, BrowseFolder);
        }
        else if (entry.Kind == EntryKind.Project)
            AddField(fields, Loc.T("local.projectFolder"), directory, BrowseFolder);
        else
        {
            AddField(fields, Loc.T("local.command"), target, null);
            fields.Controls.Add(TextLabels.Note(Loc.T("local.commandHint")));
        }
        adminSwitch.AccessibleName = Loc.T("settings.runAsAdmin");
        adminSwitch.Checked = entry.RunAsAdministrator;
        adminSwitch.Enabled = !appRunsAsAdministrator && inheritedAdminHint == null;
        string hint = appRunsAsAdministrator ? "local.adminAppEnabled" : inheritedAdminHint;
        if (hint == null)
            hint = entry.Kind == EntryKind.Project ? "home.projectAdminHint" :
                entry.Kind == EntryKind.Command ? "local.adminCommandHint" : "local.adminHint";
        fields.Controls.Add(new SettingCard(Glyphs.Shield, Loc.T("settings.runAsAdmin"), Loc.T(hint), adminSwitch));
        fields.Controls.Add(status);

        var save = LocalEntriesPage.Button(Loc.T("local.save"), Save, ButtonLook.Accent);
        var cancel = LocalEntriesPage.Button(Loc.T("picker.cancel"), Close, ButtonLook.Standard);
        var actions = LocalEntriesPage.Buttons(save, cancel);
        if (entry.Id != null) actions.Controls.Add(LocalEntriesPage.Button(Loc.T("local.delete"), Delete, ButtonLook.Subtle));
        fields.Controls.Add(actions);
        AcceptButton = save;
        CancelButton = cancel;
        Controls.Add(fields);
    }

    static void AddField(StackPanel fields, string label, TextBox value, Action browse)
    {
        value.AccessibleName = label;
        var caption = TextLabels.Note(label);
        caption.Margin = new Padding(0, 0, 0, DisplayScale.Scale(4));
        fields.Controls.Add(caption);
        var frame = new InputFrame(value) { Dock = DockStyle.Fill };
        var row = new Panel
        {
            Height = DisplayScale.Scale(32),
            Margin = new Padding(0, 0, 0, DisplayScale.Scale(10))
        };
        row.Controls.Add(frame);
        if (browse != null)
        {
            var button = LocalEntriesPage.Button(Loc.T("settings.browse"), browse, ButtonLook.Standard);
            button.Dock = DockStyle.Right;
            row.Controls.Add(button);
        }
        fields.Controls.Add(row);
    }

    void BrowseScript()
    {
        using (var dialog = new OpenFileDialog { Filter = Loc.T("local.fileFilter"), FileName = target.Text })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            target.Text = dialog.FileName;
            if (name.Text.Trim().Length == 0) name.Text = Path.GetFileNameWithoutExtension(dialog.FileName);
        }
    }

    void BrowseFolder()
    {
        using (var dialog = new FolderBrowserDialog { SelectedPath = directory.Text, ShowNewFolderButton = false })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            directory.Text = dialog.SelectedPath;
            if (entry.Kind == EntryKind.Project && name.Text.Trim().Length == 0)
            {
                string folderName = Path.GetFileName(dialog.SelectedPath);
                name.Text = folderName.Length == 0 ? dialog.SelectedPath : folderName;
            }
        }
    }

    void Save()
    {
        entry.Name = name.Text.Trim();
        entry.Target = target.Text.Trim();
        entry.Arguments = arguments.Text.Trim();
        entry.Directory = directory.Text.Trim();
        entry.RunAsAdministrator = adminSwitch.Checked;
        try
        {
            catalog.Save(entry);
            DialogResult = DialogResult.OK;
        }
        catch (InvalidOperationException error) { status.Text = error.Message; }
        catch (ArgumentException) { status.Text = Loc.T("local.folderRequired"); }
    }

    void Delete()
    {
        string prompt = entry.Kind == EntryKind.Project ? Loc.T("local.deleteProject") : Loc.T("local.deleteEntry");
        if (MessageBox.Show(this, prompt, Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        try
        {
            catalog.Delete(entry.Id);
            DialogResult = DialogResult.OK;
        }
        catch (InvalidOperationException error) { status.Text = error.Message; }
    }
}
