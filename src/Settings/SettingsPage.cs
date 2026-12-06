using System;
using System.Windows.Forms;

// The Settings page of the Home window. Like Windows Settings, every change is applied as soon as it is valid; there is no OK button.
class SettingsPage : StackPanel
{
    const int NarrowEditor = 160;
    const int WideEditor = 260;

    readonly AppSettings working;
    readonly Action<AppSettings> apply;
    readonly Func<bool, bool> setRunAsAdministrator;
    bool isLoading;

    readonly ThemedButton folderButton = new ThemedButton();
    readonly ThemedComboBox languageBox = new ThemedComboBox();
    readonly ThemedComboBox themeBox = new ThemedComboBox();
    readonly ThemedComboBox leftClickBox = new ThemedComboBox { FitDropDownWidth = true };
    readonly ThemedComboBox shellBox = new ThemedComboBox { FitDropDownWidth = true };
    readonly ToggleSwitch startupSwitch = new ToggleSwitch();
    readonly ToggleSwitch adminSwitch = new ToggleSwitch();
    readonly IconPicker scriptsIconPicker = new IconPicker();
    readonly IconPicker projectsIconPicker = new IconPicker();
    SettingCard folderCard;

    public SettingsPage(AppSettings current, Action<AppSettings> apply, Func<bool, bool> setRunAsAdministrator, Action checkForUpdates)
    {
        working = current.Clone();
        this.apply = apply;
        this.setRunAsAdministrator = setRunAsAdministrator;
        Padding = new Padding(DisplayScale.Scale(32), DisplayScale.Scale(24), DisplayScale.Scale(32), DisplayScale.Scale(32));
        MaxContentWidth = 900;

        isLoading = true;
        Controls.Add(TextLabels.Title(Loc.T("settings.title")));
        AddGeneralSection();
        AddTrayIconsSection();
        AddAboutSection(checkForUpdates);
        LoadValues();
        isLoading = false;
    }

    void AddGeneralSection()
    {
        Controls.Add(TextLabels.Section(Loc.T("settings.tab.general")));

        folderButton.Click += delegate
        {
            if (working.ScriptsFolder.Length == 0)
            {
                BrowseForFolder();
                return;
            }
            working.ScriptsFolder = "";
            ShowScriptsFolder();
            Apply();
        };
        folderCard = AddCard(Glyphs.Folder, "settings.scriptsFolder", null, Sized(folderButton, NarrowEditor));
        folderCard.IsDescriptionPath = true;

        var guideButton = new ThemedButton { Text = Loc.T("settings.readScriptsGuide") };
        guideButton.Click += delegate
        {
            using (var guide = new ScriptsGuideForm())
                guide.ShowDialog(FindForm());
        };
        AddCard(Glyphs.Info, "settings.scriptsGuide", null, Sized(guideButton, NarrowEditor));

        languageBox.Items.AddRange(new object[] { "English", "ไทย" });
        AddCard(Glyphs.Globe, "settings.language", null, Sized(languageBox, NarrowEditor));
        languageBox.SelectedIndexChanged += delegate { Apply(); };

        themeBox.Items.AddRange(new object[] { Loc.T("settings.themeSystem"), Loc.T("settings.themeLight"), Loc.T("settings.themeDark") });
        AddCard(Glyphs.Palette, "settings.theme", Loc.T("settings.themeHint"), Sized(themeBox, NarrowEditor));
        themeBox.SelectedIndexChanged += delegate { Apply(); };

        shellBox.AccessibleName = Loc.T("settings.commandShell");
        shellBox.Items.AddRange(new object[] { Loc.T("settings.shellPowerShell"), Loc.T("settings.shellCommandPrompt") });
        AddCard(Glyphs.CommandPrompt, "settings.commandShell", Loc.T("settings.commandShellHint"), Sized(shellBox, WideEditor));
        shellBox.SelectedIndexChanged += delegate { Apply(); };

        AddCard(Glyphs.Power, "settings.startup", null, startupSwitch);
        startupSwitch.CheckedChanged += delegate { if (!isLoading) StartupRegistration.SetEnabled(startupSwitch.Checked); };

        adminSwitch.Checked = working.RunAsAdministrator;
        adminSwitch.AccessibleName = Loc.T("settings.runAsAdmin");
        AddCard(Glyphs.Shield, "settings.runAsAdmin", Loc.T("settings.runAsAdminHint"), adminSwitch);
        adminSwitch.CheckedChanged += delegate
        {
            if (isLoading) return;
            working.RunAsAdministrator = setRunAsAdministrator(adminSwitch.Checked);
            if (working.RunAsAdministrator == adminSwitch.Checked) return;
            isLoading = true;
            adminSwitch.Checked = working.RunAsAdministrator;
            isLoading = false;
        };
    }

    void AddTrayIconsSection()
    {
        Controls.Add(TextLabels.Section(Loc.T("settings.tab.trayIcons")));
        // Same order as LeftClickAction.
        leftClickBox.Items.AddRange(new object[] { Loc.T("settings.leftClickDialog"), Loc.T("settings.leftClickMenu") });
        AddCard(Glyphs.Mouse, "settings.leftClick", Loc.T("settings.leftClickHint"), Sized(leftClickBox, WideEditor));
        leftClickBox.SelectedIndexChanged += delegate { Apply(); };
        AddCard(Glyphs.CommandPrompt, "settings.scriptsIcon", null, scriptsIconPicker);
        scriptsIconPicker.SelectionChanged += Apply;
        AddCard(Glyphs.Folder, "settings.projectsIcon", null, projectsIconPicker);
        projectsIconPicker.SelectionChanged += Apply;
    }

    void AddAboutSection(Action checkForUpdates)
    {
        Controls.Add(TextLabels.Section(Loc.T("settings.about")));
        var update = new ThemedButton { Text = Loc.T("menu.checkUpdates") };
        update.Size = update.GetPreferredSize(System.Drawing.Size.Empty);
        update.Click += delegate { checkForUpdates(); };
        Controls.Add(new SettingCard(Glyphs.Info, AppInfo.Name + " " + AppInfo.Version, Loc.T("settings.aboutDescription"), update));
    }

    SettingCard AddCard(string glyph, string titleKey, string description, Control editor)
    {
        var card = new SettingCard(glyph, Loc.T(titleKey), description, editor);
        Controls.Add(card);
        return card;
    }

    static Control Sized(Control control, int width)
    {
        control.Width = DisplayScale.Scale(width);
        return control;
    }

    void LoadValues()
    {
        languageBox.SelectedIndex = working.Language == "th" ? 1 : 0;
        themeBox.SelectedIndex = (int)working.Theme;
        shellBox.SelectedIndex = (int)working.ProjectShell;
        startupSwitch.Checked = StartupRegistration.IsEnabled;
        leftClickBox.SelectedIndex = (int)working.LeftClick;
        scriptsIconPicker.Selected = working.ScriptsIcon;
        projectsIconPicker.Selected = working.ProjectsIcon;
        ShowScriptsFolder();
    }

    void ShowScriptsFolder()
    {
        bool connected = working.ScriptsFolder.Length > 0;
        folderButton.Text = Loc.T(connected ? "local.disconnect" : "settings.browse");
        folderCard.Description = connected ? working.ScriptsFolder : Loc.T("local.usingLocal");
        folderCard.IsDescriptionPath = connected;
        if (connected)
        {
            string problem = Launchers.FolderProblem(working.ScriptsFolder);
            if (problem != null) folderCard.ShowError(problem);
        }
    }

    // A folder without the launcher is shown on the card and not applied.
    void BrowseForFolder()
    {
        string suggestion = working.ScriptsFolder;
        if (suggestion.Length == 0)
        {
            string oldDefault = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Development", "Projects", "scripts");
            if (System.IO.Directory.Exists(oldDefault)) suggestion = oldDefault;
        }
        using (var dialog = new FolderBrowserDialog { Description = Loc.T("settings.browseDescription"), SelectedPath = suggestion })
        {
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
            string problem = Launchers.FolderProblem(dialog.SelectedPath);
            if (problem != null)
            {
                folderCard.ShowError(problem);
                return;
            }
            working.ScriptsFolder = dialog.SelectedPath;
            ShowScriptsFolder();
            Apply();
        }
    }

    // Copies the controls into the settings and hands a copy to the app.
    void Apply()
    {
        if (isLoading) return;
        working.Language = languageBox.SelectedIndex == 1 ? "th" : "en";
        working.Theme = (ThemeChoice)themeBox.SelectedIndex;
        working.ProjectShell = (ProjectShell)shellBox.SelectedIndex;
        working.LeftClick = (LeftClickAction)leftClickBox.SelectedIndex;
        working.ScriptsIcon = scriptsIconPicker.Selected;
        working.ProjectsIcon = projectsIconPicker.Selected;
        apply(working.Clone());
    }
}
