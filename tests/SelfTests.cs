using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

// Runs without touching the mouse or keyboard: pure logic is asserted, UI is rendered to PNG files in tests\out for inspection.
static class SelfTests
{
    const int OffScreenCoordinate = -20000;
    const int ShowNoActivate = 4;
    const int HideWindow = 0;
    const int LoadTimeoutMilliseconds = 10000;

    static readonly string OutputFolder = Path.Combine("tests", "out");
    static readonly List<string> Failures = new List<string>();
    static int checkCount;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr windowHandle, int command);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool PrintWindow(IntPtr windowHandle, IntPtr deviceContext, int flags);

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmFlush();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern int GetWindowRgn(IntPtr windowHandle, IntPtr region);

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    static extern bool PtInRegion(IntPtr region, int x, int y);

    const int PrintWindowRenderFullContent = 2;

    // Stands in for scripts\windows\launchers.js: lists fixed entries, and for a run writes the arguments it got to
    // last-run.json (or fails when the entry is "fail"), so quoting can be checked end to end through Node.
    const string FakeLauncher = @"
const { writeFileSync } = require('node:fs');
const [launcher, action, ...rest] = process.argv.slice(2);
if (action === '--list') console.log('clean docker\r\nsync & push');
else if (action === '--list-projects') console.log('alpha\nbeta');
else if (action === '--list-commands') console.log(rest[0] + '/dev\n' + rest[0] + '/verify\nother/x');
else if (rest[0] === 'fail' || rest[0] === 'alpha/fail') { console.error('No runnable script for fail.\nsecond line'); process.exitCode = 1; }
else {
  writeFileSync('last-run.json', JSON.stringify([launcher, action, ...rest]));
  writeFileSync('last-shell.txt', process.env.SCRIPT_TRAY_PROJECT_SHELL ?? '');
}
";

    [STAThread]
    static int Main()
    {
        NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4));
        Application.EnableVisualStyles();
        Directory.CreateDirectory(OutputFolder);

        Run("Settings file", TestSettingsStore);
        Run("Localisation", TestLocalisation);
        Run("Launchers", TestLaunchers);
        Run("Local entries", TestLocalEntries);
        Run("Repository administrator settings", TestRepositoryAdministrator);
        Run("Update check", TestUpdateCheck);
        Run("Search", TestSearch);
        Run("Theme", TestTheme);
        Run("Tile hover background", TestTileHoverBackground);
        Run("Menu scale", TestMenuScale);
        Run("Connected menu loading", TestConnectedMenuLoading);
        Run("Dialog controls", TestDialogControls);
        Run("Repository settings layout", TestRepositorySettingsLayout);
        Run("Built-in scripts guide", TestScriptsGuide);
        Run("Rendered forms", TestRenderedForms);

        Console.WriteLine();
        Console.WriteLine("{0} checks, {1} failed", checkCount, Failures.Count);
        foreach (string failure in Failures) Console.WriteLine("  FAILED: " + failure);
        return Failures.Count == 0 ? 0 : 1;
    }

    static void Run(string name, Action test)
    {
        Console.WriteLine("== " + name);
        try
        {
            test();
        }
        catch (Exception error)
        {
            Check(false, name + " threw " + error.GetType().Name + ": " + error.Message);
        }
    }

    static void Check(bool condition, string description)
    {
        checkCount++;
        if (!condition) Failures.Add(description);
        Console.WriteLine("  {0} {1}", condition ? "ok  " : "FAIL", description);
    }

    // A tray menu lives as long as the app, so it is filled again when it opens at another display scale.
    static void TestMenuScale()
    {
        float original = DisplayScale.Factor;
        Action<ToolStripItemCollection> fill = items => ThemedMenu.AddItem(items, "Item", Glyphs.Settings, null);
        try
        {
            using (ContextMenuStrip menu = ThemedMenu.Create())
            {
                DisplayScale.UseDpi(96);
                ThemedMenu.FitToScale(menu, fill);
                ToolStripItem first = menu.Items[0];
                ThemedMenu.FitToScale(menu, fill);
                Check(menu.Items.Count == 1 && menu.Items[0] == first, "a menu opened again at the same scale keeps its items");

                DisplayScale.UseDpi(144);
                ThemedMenu.FitToScale(menu, fill);
                var item = (ToolStripMenuItem)menu.Items[0];
                Check(menu.Items.Count == 1 && item != first && first.IsDisposed, "a menu opened at another scale is filled again, without the old items");
                Check(item.Image.Width == 42 && item.Padding.Top == 9 && Math.Abs(menu.Font.Size - 21f) < 0.01f,
                    "a menu opened at 150% has its icon slot, item padding and font at 150%");
            }
        }
        finally
        {
            DisplayScale.UseDpi((uint)Math.Round(original * 96));
        }
    }

    static void TestDialogControls()
    {
        float startingScale = DisplayScale.Factor;
        try
        {
            foreach (uint dpi in new uint[] { 96, 144 })
            {
                DisplayScale.UseDpi(dpi);
                foreach (bool isDark in new[] { false, true })
                {
                    Theme.Override(isDark);
                    foreach (string language in new[] { "en", "th" })
                    {
                        Loc.Language = language;
                        string suffix = language + (isDark ? "-dark-" : "-light-") + dpi;
                        RenderDropDown(suffix);
                        if (dpi == 144)
                            RenderPickerHeader(suffix);
                    }
                }
            }
        }
        finally
        {
            Loc.Language = "en";
            Theme.Override(false);
            DisplayScale.UseDpi((uint)Math.Round(startingScale * 96));
        }
    }

    static void TestTileHoverBackground()
    {
        try
        {
            foreach (bool dark in new[] { false, true })
            {
                Theme.Override(dark);
                using (var tile = new CardButton { Size = new Size(300, 100) })
                {
                    var toggle = new ToggleSwitch { Location = new Point(150, 15) };
                    tile.Controls.Add(toggle);
                    typeof(CardButton).GetMethod("OnMouseEnter", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(tile, new object[] { EventArgs.Empty });
                    using (var bitmap = new Bitmap(tile.Width, tile.Height))
                    {
                        tile.DrawToBitmap(bitmap, tile.ClientRectangle);
                        int expected = Theme.CardHover.ToArgb();
                        Check(bitmap.GetPixel(toggle.Left + 1, toggle.Top + 1).ToArgb() == expected &&
                            bitmap.GetPixel(toggle.Left - 2, toggle.Top + 1).ToArgb() == expected,
                            "the switch background matches the hovered tile (" + (dark ? "dark" : "light") + ")");
                        bitmap.Save(Path.Combine(OutputFolder, "admin-tile-hover-" + (dark ? "dark" : "light") + ".png"));
                    }
                    toggle.Enabled = false;
                    int activations = 0;
                    tile.Activated += delegate { activations++; };
                    var down = typeof(CardButton).GetMethod("OnMouseDown", BindingFlags.Instance | BindingFlags.NonPublic);
                    var up = typeof(CardButton).GetMethod("OnMouseUp", BindingFlags.Instance | BindingFlags.NonPublic);
                    var onSwitch = new MouseEventArgs(MouseButtons.Left, 1, toggle.Left + 5, toggle.Top + 5, 0);
                    down.Invoke(tile, new object[] { onSwitch });
                    up.Invoke(tile, new object[] { onSwitch });
                    Check(activations == 0, "clicking the disabled switch does not run the item");
                    var onTile = new MouseEventArgs(MouseButtons.Left, 1, 30, 30, 0);
                    down.Invoke(tile, new object[] { onTile });
                    up.Invoke(tile, new object[] { onTile });
                    Check(activations == 1, "clicking the card outside the switch still runs the item");
                }
            }
        }
        finally { Theme.Override(false); }
    }

    static void TestRepositorySettingsLayout()
    {
        foreach (bool connected in new[] { false, true })
        {
            var settings = AppSettings.CreateDefault();
            if (connected) settings.ScriptsFolder = @"C:\missing\scripts";
            using (var form = new Form
            {
                StartPosition = FormStartPosition.Manual, Location = new Point(OffScreenCoordinate, OffScreenCoordinate),
                ClientSize = new Size(DisplayScale.Scale(720), DisplayScale.Scale(550))
            })
            {
                AppSettings applied = null;
                using (var page = new SettingsPage(settings, value => applied = value, enabled => enabled, delegate { }) { Dock = DockStyle.Fill })
                {
                    form.Controls.Add(page);
                    ShowWindow(form.Handle, ShowNoActivate);
                    var card = page.Controls.OfType<SettingCard>().First();
                    var button = card.Controls.OfType<ThemedButton>().Single();
                    var dropdowns = page.Controls.OfType<SettingCard>().SelectMany(row => row.Controls.OfType<ThemedComboBox>()).Take(2).ToArray();
                    var language = dropdowns[0];
                    var theme = dropdowns[1];
                    var shell = page.Controls.OfType<SettingCard>().SelectMany(row => row.Controls.OfType<ThemedComboBox>())
                        .Single(box => box.AccessibleName == Loc.T("settings.commandShell"));
                    Check(shell.SelectedIndex == 0 && (string)shell.SelectedItem == Loc.T("settings.shellPowerShell"),
                        "Settings defaults its command shell selector to PowerShell");
                    shell.SelectedIndex = 1;
                    Check(applied != null && applied.ProjectShell == ProjectShell.CommandPrompt, "choosing CMD applies the setting immediately");
                    Check(button.Width == language.Width && button.Right == language.Right &&
                        button.Width == theme.Width && button.Right == theme.Right &&
                        button.Top == (card.Height - button.Height) / 2,
                        "the repository button aligns with both dropdowns and is vertically centered");
                    Check(button.Text == Loc.T(connected ? "local.disconnect" : "settings.browse"),
                        "the repository card shows one button for its current connection state");
                    if (connected)
                    {
                        button.PerformClick();
                        Check(button.Text == Loc.T("settings.browse") && button.Width == language.Width &&
                            applied != null && applied.ScriptsFolder == "",
                            "Disconnect clears the folder and switches the same button back to Browse");
                    }
                }
            }
        }
    }

    static void TestScriptsGuide()
    {
        string source = File.ReadAllText(Path.Combine("docs", "scripts-folder.md"));
        foreach (bool dark in new[] { false, true })
        {
            Theme.Override(dark);
            foreach (string language in new[] { "en", "th" })
            {
                Loc.Language = language;
                using (var guide = new ScriptsGuideForm())
                {
                    var article = guide.Controls.OfType<StackPanel>().Single();
                    Check(guide.Text == Loc.T("settings.scriptsGuide") && article.BackColor == Theme.Background,
                        "the guide has a localized title and follows the active theme");
                    string code = source.Split(new[] { "```bat" }, StringSplitOptions.None)[1]
                        .Split(new[] { "```" }, StringSplitOptions.None)[0].Trim().Replace("\r\n", "\n");
                    var examples = article.Controls.OfType<TextBox>().ToArray();
                    var paragraphs = article.Controls.OfType<WrappingLabel>().Select(label => label.Text).ToArray();
                    Check(examples.All(example => example.ReadOnly) && examples.Any(example => example.Text.Replace("\r\n", "\n") == code) &&
                        paragraphs.Contains("English quick reference") && paragraphs.Contains("ทดสอบและเชื่อมกับแอป"),
                        "the embedded guide shows both languages and preserves copyable examples");
                    RenderForm(guide, "scripts-guide-" + language + (dark ? "-dark" : "-light"));
                }
            }
        }
        Loc.Language = "en";
        Theme.Override(false);
    }

    static void RenderDropDown(string suffix)
    {
        using (var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(OffScreenCoordinate, OffScreenCoordinate) })
        using (var combo = new ThemedComboBox { Width = DisplayScale.Scale(220), FitDropDownWidth = true })
        {
            combo.Items.AddRange(new object[] { Loc.T("settings.leftClickDialog"), Loc.T("settings.leftClickMenu") });
            combo.SelectedIndex = 1;
            form.Controls.Add(combo);
            ShowWindow(form.Handle, ShowNoActivate);
            combo.DroppedDown = true;

            var info = new NativeMethods.ComboBoxInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.ComboBoxInfo)) };
            NativeMethods.NativeRect bounds;
            if (!NativeMethods.GetComboBoxInfo(combo.Handle, ref info) || !NativeMethods.GetWindowRect(info.ListHandle, out bounds))
                throw new InvalidOperationException("The native drop-down did not open");
            int width = bounds.Right - bounds.Left, height = bounds.Bottom - bounds.Top;
            int labelWidth = TextRenderer.MeasureText(combo.GetItemText(combo.Items[0]), combo.Font, Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
            Check(width >= Math.Max(combo.Width, labelWidth + DisplayScale.Scale(12) * 2 + 2),
                "the open list is wide enough to show the full option");
            IntPtr region = NativeMethods.CreateRoundRectRgn(0, 0, 1, 1, 1, 1);
            try
            {
                Check(GetWindowRgn(info.ListHandle, region) != 0 && !PtInRegion(region, 0, 0) && PtInRegion(region, width / 2, 0),
                    "the list clips its outer corners and keeps its full middle edge");
            }
            finally { NativeMethods.DeleteObject(region); }

            using (var bitmap = new Bitmap(width, height))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                IntPtr hdc = graphics.GetHdc();
                try { PrintWindow(info.ListHandle, hdc, 0); }
                finally { graphics.ReleaseHdc(hdc); }
                Check(bitmap.GetPixel(width / 2, 0).ToArgb() == Theme.ControlBorder.ToArgb(),
                    "the open list uses the themed control border");
                bitmap.Save(Path.Combine(OutputFolder, "dropdown-" + suffix + ".png"));
            }
            combo.DroppedDown = false;
            Check(combo.SelectedIndex == 1, "opening and closing the list preserves the selection");
        }
    }

    static void RenderPickerHeader(string suffix)
    {
        using (var picker = new ChooseFromListDialog(new FakeHomeHost(AppSettings.CreateDefault(), false), true))
        {
            picker.ShowCommands("vscu");
            WaitUntilLoaded(picker);
            var header = picker.Controls.OfType<Panel>().Single(panel => panel.Controls.OfType<ThemedButton>().Any(button => button.AccessibleName == Loc.T("picker.back")));
            var back = header.Controls.OfType<ThemedButton>().Single(button => button.AccessibleName == Loc.T("picker.back"));
            var close = header.Controls.OfType<ThemedButton>().Single(button => button.AccessibleName == Loc.T("picker.close"));
            var title = header.Controls.OfType<Label>().Single();
            Check(back.Size == new Size(DisplayScale.Scale(32), DisplayScale.Scale(32)) && close.Size == back.Size &&
                back.IsIconOnly && close.IsIconOnly && title.Padding.Left == DisplayScale.Scale(8),
                "back and close are square and the title has room beside the back button");
            typeof(ThemedButton).GetMethod("OnMouseEnter", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(back, new object[] { EventArgs.Empty });
            RenderForm(picker, "picker-header-hover-" + suffix);
        }
    }

    static void TestSettingsStore()
    {
        string path = Path.Combine(Path.GetTempPath(), "script-tray-test-" + Guid.NewGuid() + ".ini");
        try
        {
            AppSettings defaults = AppSettings.CreateDefault();
            Check(defaults.ProjectShell == ProjectShell.PowerShell, "an existing profile with no command shell setting uses PowerShell");
            Check(!defaults.RunAsAdministrator, "a fresh profile requests no administrator rights");
            Check(defaults.ScriptsFolder == "" && defaults.Theme == ThemeChoice.System, "a fresh profile uses local entries and the Windows theme");
            Check(defaults.ScriptsIcon == LineIcon.Prompt && defaults.ProjectsIcon == LineIcon.Rocket, "defaults to the prompt icon for scripts and the rocket for projects");
            Check(defaults.LeftClick == LeftClickAction.Dialog, "a left click opens the centred window by default");

            AppSettings settings = AppSettings.CreateDefault();
            settings.ScriptsFolder = @"D:\Code\scripts=1";
            settings.Language = "th";
            settings.Theme = ThemeChoice.Dark;
            settings.ScriptsIcon = LineIcon.Bolt;
            settings.ProjectsIcon = LineIcon.Folder;
            settings.LeftClick = LeftClickAction.Menu;
            settings.RunAsAdministrator = true;
            settings.ProjectShell = ProjectShell.CommandPrompt;
            settings.AllScriptsAsAdministrator = true;
            SettingsStore.Save(settings, path);
            AppSettings loaded = SettingsStore.Load(path);
            Check(loaded.ScriptsFolder == settings.ScriptsFolder, "keeps a path containing '='");
            Check(loaded.Language == "th" && loaded.Theme == ThemeChoice.Dark, "round-trips language and theme");
            Check(loaded.ScriptsIcon == LineIcon.Bolt && loaded.ProjectsIcon == LineIcon.Folder, "round-trips the tray icons");
            Check(loaded.LeftClick == LeftClickAction.Menu, "round-trips the left-click choice");
            Check(loaded.RunAsAdministrator && !SettingsStore.Load(path + ".missing").RunAsAdministrator,
                "round-trips app elevation and defaults it off for an older profile");
            Check(loaded.ProjectShell == ProjectShell.CommandPrompt, "remembers the selected shell across app launches");
            Check(loaded.AllScriptsAsAdministrator && !defaults.AllScriptsAsAdministrator,
                "the all-scripts administrator setting persists and defaults off");

            File.WriteAllLines(path, new[] { "ScriptsFolder=", "Language=fr", "Theme=5", "ScriptsIcon=7", "ProjectsIcon=Banana", "LeftClick=1", "garbage line", "Unknown=1" });
            AppSettings repaired = SettingsStore.Load(path);
            Check(repaired.ScriptsFolder == defaults.ScriptsFolder, "an empty scripts folder falls back to the default");
            Check(repaired.Language == defaults.Language && repaired.Theme == defaults.Theme && repaired.ScriptsIcon == defaults.ScriptsIcon && repaired.ProjectsIcon == defaults.ProjectsIcon && repaired.LeftClick == defaults.LeftClick, "ignores values that aren't one of the choices");
            Check(SettingsStore.Load(path + ".missing").ScriptsFolder == defaults.ScriptsFolder, "a missing file yields defaults");

            AppSettings copy = settings.Clone();
            copy.ScriptsFolder = "elsewhere";
            Check(settings.ScriptsFolder == @"D:\Code\scripts=1", "Clone is a separate copy");
        }
        finally
        {
            File.Delete(path);
        }
    }

    static void TestLocalEntries()
    {
        string folder = Path.Combine(Path.GetTempPath(), "script-tray-test-" + Guid.NewGuid());
        Directory.CreateDirectory(folder);
        try
        {
            string database = Path.Combine(folder, "entries.db");
            var catalog = new LocalCatalog(database);
            Check(catalog.List(EntryKind.Script, null, "", null).Length == 0 && !File.Exists(database), "a clean profile reads as empty without creating a database");
            string path = Path.Combine(folder, "script & %PATH% ไทย.cmd");
            File.WriteAllText(path, "@echo off\r\n> script-output.txt echo %~1\r\n");
            string legacy = Path.Combine(folder, "legacy.db");
            using (var db = new CatalogDatabase(legacy))
            {
                using (var statement = db.Prepare("DROP TABLE entries")) statement.Read();
                using (var statement = db.Prepare("CREATE TABLE entries (id TEXT PRIMARY KEY, kind INTEGER, parent TEXT, name TEXT, target TEXT, args TEXT, folder TEXT, sort_key TEXT)")) statement.Read();
                using (var statement = db.Prepare("INSERT INTO entries VALUES ('old', 0, NULL, 'Old script', ?, '', '', 'OLD SCRIPT')"))
                {
                    statement.Bind(1, path);
                    statement.Read();
                }
            }
            var oldCatalog = new LocalCatalog(legacy);
            Check(oldCatalog.Get("old").Target == path && !oldCatalog.Get("old").RunAsAdministrator &&
                oldCatalog.List(EntryKind.Script, null, "", null).Single().Id == "old",
                "existing SQLite entries migrate in place with per-script elevation off");
            var script = new LocalEntry { Kind = EntryKind.Script, Name = "ไทย & script", Target = path, Arguments = "\"argument with spaces\"" };
            catalog.Save(script);
            var reopened = new LocalCatalog(database);
            Check(reopened.Get(script.Id).Target == path && reopened.List(EntryKind.Script, null, "ไทย", null).Single().Id == script.Id,
                "the catalog round-trips Thai and shell characters and searches Unicode prefixes");
            var process = LocalRun.Prepare(reopened.Get(script.Id), null, false, ProjectShell.CommandPrompt);
            Check(RunLocalForTest(process) && File.ReadAllText(Path.Combine(folder, "script-output.txt")).Trim() == "argument with spaces",
                "cmd runs a script with spaces, percent signs, ampersands and Thai in its path and uses the script folder");

            File.Delete(Path.Combine(folder, "script-output.txt"));
            var wrapper = LocalRun.PrepareElevation(process);
            wrapper.UseShellExecute = false; // exercise the same payload without triggering the secure desktop
            Check(RunLocalForTest(wrapper) && File.ReadAllText(Path.Combine(folder, "script-output.txt")).Trim() == "argument with spaces",
                "the elevation wrapper preserves batch arguments, literal percent signs and the working folder");
            File.Delete(Path.Combine(folder, "script-output.txt"));
            var powerShellHost = LocalRun.Prepare(reopened.Get(script.Id), null, false);
            Check(Path.GetFileName(powerShellHost.FileName).Equals("powershell.exe", StringComparison.OrdinalIgnoreCase) &&
                RunLocalForTest(powerShellHost) && File.ReadAllText(Path.Combine(folder, "script-output.txt")).Trim() == "argument with spaces",
                "the default PowerShell host preserves a batch file's arguments and working folder");

            script.Name = "Renamed script";
            script.RunAsAdministrator = true;
            catalog.Save(script);
            Check(reopened.Get(script.Id).Name == script.Name, "editing preserves the entry ID");
            Check(reopened.Get(script.Id).RunAsAdministrator &&
                reopened.List(EntryKind.Script, null, "renamed", null).Single().RunAsAdministrator,
                "the script's elevation choice persists for both a single read and a paged read");
            var project = new LocalEntry { Kind = EntryKind.Project, Name = "Project", Directory = folder, RunAsAdministrator = true };
            catalog.Save(project);
            Check(reopened.Get(project.Id).RunAsAdministrator &&
                reopened.List(EntryKind.Project, null, "", null).Single().RunAsAdministrator,
                "a locally added project's administrator setting round-trips");
            var command = new LocalEntry { Kind = EntryKind.Command, Name = "Run", ParentId = project.Id, Target = "echo project>project-output.txt" };
            command.RunAsAdministrator = true;
            catalog.Save(command);
            Check(reopened.Get(command.Id).RunAsAdministrator &&
                reopened.List(EntryKind.Command, project.Id, "", null).Single().RunAsAdministrator,
                "a saved command has an independent administrator setting");
            Check(RunLocalForTest(LocalRun.Prepare(command, project, false, ProjectShell.CommandPrompt)) && File.Exists(Path.Combine(folder, "project-output.txt")),
                "a saved command runs inside its project folder");
            command.Target = "Set-Content -LiteralPath 'project-ps.txt' -Value 'PowerShell'";
            Check(RunLocalForTest(LocalRun.Prepare(command, project, false)) &&
                File.ReadAllText(Path.Combine(folder, "project-ps.txt")).Trim() == "PowerShell",
                "saved project commands use PowerShell syntax and the project directory by default");
            Check(catalog.List(EntryKind.Command, script.Id, "", null).Length == 0,
                "commands are scoped to their project");

            for (int i = 0; i < LocalCatalog.PageSize + 2; i++)
                catalog.Save(new LocalEntry { Kind = EntryKind.Script, Name = "Paged " + i.ToString("D2"), Target = path });
            LocalEntry[] page = catalog.List(EntryKind.Script, null, "pAgEd", null);
            LocalEntry[] next = catalog.List(EntryKind.Script, null, "paged", page[LocalCatalog.PageSize - 1].SortKey);
            Check(page.Length == LocalCatalog.PageSize + 1 && next.Length == 2 && page[LocalCatalog.PageSize].Id == next[0].Id,
                "prefix search pages by a stable cursor with only one look-ahead row");
            Check(catalog.List(EntryKind.Script, null, "age", null).Length == 0, "local search matches the start of the name");

            TestLocalForms(catalog, script, project, command);
            catalog.Delete(project.Id);
            Check(catalog.List(EntryKind.Command, project.Id, "", null).Length == 0 && File.Exists(path),
                "deleting a project removes its saved commands and leaves script files on disk");
        }
        finally
        {
            // This test creates only files in its unique folder.
            foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
            Directory.Delete(folder);
        }
    }

    static void TestRepositoryAdministrator()
    {
        string path = Path.Combine(Path.GetTempPath(), "script-tray-repo-admin-" + Guid.NewGuid() + ".db");
        try
        {
            var catalog = new LocalCatalog(path);
            const string folder = @"C:\scripts-one";
            const string other = @"C:\scripts-two";
            string[] visible = { "clean docker", "sync repos" };
            Check(catalog.RepositoryEntriesAsAdministrator(folder, EntryKind.Script, visible).Count == 0 && !File.Exists(path),
                "repository script elevation defaults off without creating a database");
            catalog.SetRepositoryEntryAdministrator(folder, EntryKind.Script, "clean docker", true);
            catalog.SetRepositoryEntryAdministrator(other, EntryKind.Script, "sync repos", true);
            catalog.SetRepositoryEntryAdministrator(folder, EntryKind.Script, "unlisted", true);
            var reopened = new LocalCatalog(path);
            Check(reopened.RepositoryEntriesAsAdministrator(@"c:\scripts-one\", EntryKind.Script, visible).SetEquals(new[] { "clean docker" }),
                "saved choices are scoped to the repository and matched to the listed scripts");
            Check(reopened.RepositoryEntriesAsAdministrator(other, EntryKind.Script, visible).SetEquals(new[] { "sync repos" }),
                "a second repository keeps independent script choices");
            catalog.SetRepositoryEntryAdministrator(folder, EntryKind.Project, "clean docker", true);
            catalog.SetRepositoryEntryAdministrator(folder, EntryKind.Project, "a newly added project", true);
            Check(reopened.RepositoryEntriesAsAdministrator(folder, EntryKind.Project,
                new[] { "clean docker", "a newly added project", "another new project" }).SetEquals(new[] { "clean docker", "a newly added project" }),
                "any repository project can opt in and the setting is independent for each project");
            catalog.SetRepositoryEntryAdministrator(folder, EntryKind.Script, "clean docker", false);
            Check(reopened.RepositoryEntriesAsAdministrator(folder, EntryKind.Script, visible).Count == 0, "turning off a script removes its opt-in");
            Check(reopened.RepositoryEntriesAsAdministrator(folder, EntryKind.Project, new[] { "clean docker" }).Contains("clean docker"),
                "projects and scripts with the same name keep separate choices");
            Check(reopened.RepositoryEntriesAsAdministrator(other, EntryKind.Project, new[] { "clean docker" }).Count == 0,
                "a project of the same name in another repository starts with elevation off");
            catalog.SetRepositoryEntryAdministrator(folder, EntryKind.Command, "verify", true, "first");
            string[] keys = { "verify", "dev" };
            Check(reopened.RepositoryEntriesAsAdministrator(folder, EntryKind.Command, keys, "first").SetEquals(new[] { "verify" }),
                "one command can request elevation while another in the same project stays off");
            Check(reopened.RepositoryEntriesAsAdministrator(folder, EntryKind.Command, keys, "second").Count == 0,
                "a command with the same name in another project stays off");
            catalog.SetRepositoryEntryAdministrator(folder, EntryKind.Command, "verify", false, "first");
            Check(reopened.RepositoryEntriesAsAdministrator(folder, EntryKind.Command, keys, "first").Count == 0,
                "turning off a command removes only its preference");
        }
        finally { File.Delete(path); }
    }

    static bool RunLocalForTest(ProcessStartInfo info)
    {
        info.CreateNoWindow = true;
        using (Process process = Process.Start(info))
        {
            if (process.WaitForExit(5000)) return process.ExitCode == 0;
            process.Kill();
            process.WaitForExit();
            return false;
        }
    }

    static void TestLocalForms(LocalCatalog catalog, LocalEntry script, LocalEntry project, LocalEntry command)
    {
        var host = new FakeHomeHost(AppSettings.CreateDefault(), false) { LocalCatalog = catalog };
        foreach (bool dark in new[] { false, true })
        {
            Theme.Override(dark);
            foreach (var language in new[] { "en", "th" })
            {
                Loc.Language = language;
                string suffix = "-" + language + (dark ? "-dark" : "-light");
                using (var home = new HomeForm(host))
                {
                    WaitForLocalPage(home);
                    RenderForm(home, "local-scripts" + suffix);
                    home.ShowPage(HomePage.Projects);
                    WaitForLocalPage(home);
                    RenderForm(home, "local-projects" + suffix);
                    home.ShowLocalProject(project);
                    WaitForLocalPage(home);
                    RenderForm(home, "local-commands" + suffix);
                }
                using (var editor = new LocalEntryEditor(catalog, script, false))
                    RenderForm(editor, "local-editor" + suffix);
                using (var editor = new LocalEntryEditor(catalog, script, true))
                {
                    RenderForm(editor, "local-editor-app-admin" + suffix);
                    var toggle = (ToggleSwitch)typeof(LocalEntryEditor).GetField("adminSwitch", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(editor);
                    Check(!toggle.Enabled && toggle.Checked && toggle.Bounds.Width > 0 && toggle.Parent != null,
                        "app elevation disables the visible script switch and preserves its checked value");
                }
                using (var editor = new LocalEntryEditor(catalog, project, false))
                {
                    RenderForm(editor, "local-project-editor" + suffix);
                    var toggle = (ToggleSwitch)typeof(LocalEntryEditor).GetField("adminSwitch", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(editor);
                    Check(toggle.Enabled && toggle.Checked && toggle.Parent != null, "a saved project has an editable administrator switch");
                }
                using (var editor = new LocalEntryEditor(catalog, command, false, "local.adminProjectEnabled"))
                {
                    RenderForm(editor, "local-command-editor" + suffix);
                    var toggle = (ToggleSwitch)typeof(LocalEntryEditor).GetField("adminSwitch", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(editor);
                    Check(!toggle.Enabled && toggle.Checked && toggle.Parent != null, "a saved command keeps its preference under project-wide elevation");
                }
                using (var picker = new ChooseFromListDialog(host, true, delegate { }))
                {
                    WaitUntilLoaded(picker);
                    RenderForm(picker, "local-picker-projects" + suffix);
                    picker.ActivateItem(0);
                    Application.DoEvents();
                    WaitUntilLoaded(picker);
                    Check(picker.List.Items.Count == 1 && ((LocalEntry)picker.List.Items[0]).Id == command.Id,
                        "the standalone picker opens a project's saved commands");
                    picker.ActivateItem(0);
                    picker.RunChecked();
                    Application.DoEvents();
                    Check(host.LastRun == command.Id, "the standalone picker runs the saved ID");
                }
            }
        }
        Theme.Override(false);
        Loc.Language = "en";
    }

    static void WaitForLocalPage(HomeForm home)
    {
        var page = (LocalEntriesPage)home.CurrentView;
        var clock = Stopwatch.StartNew();
        while (page.IsLoading && clock.ElapsedMilliseconds < LoadTimeoutMilliseconds)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        Check(!page.IsLoading, "the standalone page finished loading");
    }

    static void TestUpdateCheck()
    {
        string page = AppInfo.RepositoryUrl + "/releases/tag/v99.0.0";
        string download = UpdateChecker.DownloadUrlPrefix + "v99.0.0/";
        string installer = AppInfo.InstallerPrefix + "99.0.0.exe";
        string assets = "[{\"name\":\"" + installer + "\",\"browser_download_url\":\"" + download + installer +
            "\"},{\"name\":\"SHA256SUMS.txt\",\"browser_download_url\":\"" + download + "SHA256SUMS.txt\"}]";
        string release = "{\"tag_name\":\"v99.0.0\",\"html_url\":\"" + page + "\",\"assets\":" + assets + "}";
        var parsed = UpdateChecker.ParseRelease(release);
        Check(UpdateChecker.IsNewerThanCurrent(parsed) && parsed.InstallerName == installer && parsed.ChecksumsUrl != null,
            "a newer Script Tray release recognizes the installer and its checksums");
        Check(UpdateChecker.ParseRelease(release.Replace(download, "https://example.com/")).InstallerUrl == null,
            "the updater ignores assets outside this repository");
        string hash = new string('a', 64);
        Check(UpdateInstaller.ExpectedHash(hash + "  " + installer, installer) == hash &&
            UpdateInstaller.ExpectedHash("xyz  " + installer, installer) == null, "the updater accepts only a full SHA-256");
    }

    static void TestLocalisation()
    {
        // Keys go to Loc.T directly or to a helper that calls it (setting cards), so any key-shaped literal counts as a use.
        var usedKeys = new HashSet<string>();
        var literals = new HashSet<string>();
        foreach (string file in Directory.GetFiles("src", "*.cs", SearchOption.AllDirectories))
        {
            string source = File.ReadAllText(file);
            foreach (Match match in Regex.Matches(source, "Loc\\.T\\(\"([^\"]+)\"\\)"))
                usedKeys.Add(match.Groups[1].Value);
            foreach (Match match in Regex.Matches(source, "\"([a-z]+\\.[A-Za-z.]+)\""))
                literals.Add(match.Groups[1].Value);
        }
        var known = new HashSet<string>(Loc.Keys);
        string[] missing = usedKeys.Where(key => !known.Contains(key)).ToArray();
        Check(missing.Length == 0, "every key used in code has a translation" + (missing.Length == 0 ? "" : ": " + string.Join(", ", missing)));
        string[] unused = known.Where(key => !literals.Contains(key)).ToArray();
        Check(unused.Length == 0, "every translation is used" + (unused.Length == 0 ? "" : ": " + string.Join(", ", unused)));

        Loc.Language = "th";
        Check(Loc.T("common.on") == "เปิด", "Thai text comes through the compiler intact");
        Loc.Language = "en";
        Check(Loc.T("common.on") == "On" && Loc.T("no.such.key") == "no.such.key", "English text, unknown keys echo back");
    }

    static void TestLaunchers()
    {
        string folder = Path.Combine(Path.GetTempPath(), "script-tray-test-" + Guid.NewGuid());
        try
        {
            Check(Launchers.FolderProblem(folder) != null && Launchers.FolderProblem(null) != null, "a folder without the launcher is reported");
            Directory.CreateDirectory(Path.GetDirectoryName(Launchers.ScriptPath(folder)));
            File.WriteAllText(Launchers.ScriptPath(folder), FakeLauncher);
            Check(Launchers.FolderProblem(folder) == null, "a folder with scripts\\windows\\launchers.js is accepted");

            Check(Launchers.ListScripts(folder).SequenceEqual(new[] { "clean docker", "sync & push" }), "lists scripts, one per line, with CRLF or LF");
            Check(Launchers.ListProjects(folder).SequenceEqual(new[] { "alpha", "beta" }), "lists projects");
            Check(Launchers.ListCommands(folder, "alpha").SequenceEqual(new[] { "dev", "verify" }), "lists a project's command keys without the project prefix, skipping other projects");

            string label = "say \"hi\" \\ end\\ & ^ %PATH% ไทย";
            Launchers.RunScript(folder, label).Wait();
            string lastRun = File.ReadAllText(Path.Combine(folder, "last-run.json"));
            Check(lastRun == "[\"script-runner\",\"--run\",\"say \\\"hi\\\" \\\\ end\\\\ & ^ %PATH% ไทย\"]", "a label with quotes, backslashes, shell characters and Thai reaches Node unchanged: " + lastRun);
            Check(File.ReadAllText(Path.Combine(folder, "last-shell.txt")) == "powershell", "Script Runner receives the default PowerShell selection");
            Launchers.RunScript(folder, label, false, ProjectShell.CommandPrompt).Wait();
            Check(File.ReadAllText(Path.Combine(folder, "last-shell.txt")) == "cmd", "Script Runner receives an explicit CMD selection");
            File.Delete(Path.Combine(folder, "last-run.json"));
            ProcessStartInfo elevated = Launchers.PrepareElevatedLauncher(folder, new[] { "script-runner", "--run", label }, ProjectShell.PowerShell);
            elevated.UseShellExecute = false;
            Check(Path.IsPathRooted(elevated.FileName) && RunLocalForTest(elevated) &&
                File.ReadAllText(Path.Combine(folder, "last-run.json")) == lastRun &&
                File.ReadAllText(Path.Combine(folder, "last-shell.txt")) == "powershell",
                "the elevation path keeps the script's exact label and the selected shell");
            Launchers.RunCommand(folder, "alpha", "cln:dev").Wait();
            Check(File.ReadAllText(Path.Combine(folder, "last-run.json")) == "[\"project-launcher\",\"--run-selection\",\"alpha/cln:dev\"]", "a command runs as project/key with --run-selection");
            Check(File.ReadAllText(Path.Combine(folder, "last-shell.txt")) == "powershell", "the connected launcher receives PowerShell by default");
            Launchers.RunCommands(folder, "alpha", new[] { "cln:dev", "srv:dev" }).Wait();
            Check(File.ReadAllText(Path.Combine(folder, "last-run.json")) == "[\"project-launcher\",\"--run-selection\",\"alpha/cln:dev\",\"alpha/srv:dev\"]", "several commands run together in one --run-selection");
            File.Delete(Path.Combine(folder, "last-run.json"));
            ProcessStartInfo elevatedProject = Launchers.PrepareElevatedLauncher(folder,
                Launchers.ProjectSelection("a different project", new[] { "cln:dev", "srv:dev" }), ProjectShell.CommandPrompt);
            elevatedProject.UseShellExecute = false;
            Check(RunLocalForTest(elevatedProject) && File.ReadAllText(Path.Combine(folder, "last-run.json")) ==
                "[\"project-launcher\",\"--run-selection\",\"a different project/cln:dev\",\"a different project/srv:dev\"]" &&
                File.ReadAllText(Path.Combine(folder, "last-shell.txt")) == "cmd",
                "the elevation path passes all selected commands and the chosen shell to one launcher");

            try
            {
                Launchers.RunScript(folder, "fail").Wait();
                Check(false, "a failing run faults its task");
            }
            catch (AggregateException error)
            {
                Exception inner = error.GetBaseException();
                Check(inner is InvalidOperationException && inner.Message.StartsWith("No runnable script for fail."), "a failing run carries the launcher's error text: " + inner.Message);
            }

            string missingFolder = folder + "-missing";
            try
            {
                Launchers.ListScripts(missingFolder);
                Check(false, "listing from a folder without the launcher throws");
            }
            catch (InvalidOperationException error)
            {
                Check(error.Message.Contains(missingFolder), "listing from a folder without the launcher names the folder");
            }

            Check(Launchers.QuoteArgument("plain") == "\"plain\"" && Launchers.QuoteArgument("") == "\"\"" && Launchers.QuoteArgument("a\\") == "\"a\\\\\"", "quotes plain, empty and trailing-backslash arguments");

            File.WriteAllText(Launchers.ScriptPath(folder), "console.log('entry\\n'.repeat(200));");
            Check(Launchers.ListScripts(folder).Length == 200, "a connected repository can return up to 200 entries");
            foreach (string launcher in new[] { "console.log('entry\\n'.repeat(201));", "console.log('x'.repeat(70000));" })
            {
                File.WriteAllText(Launchers.ScriptPath(folder), launcher);
                try
                {
                    Launchers.ListScripts(folder);
                    Check(false, "an oversized list reports the limit instead of showing a partial list");
                }
                catch (InvalidOperationException error)
                {
                    Check(error.Message.Contains("200"), "an oversized list reports the limit instead of showing a partial list");
                }
            }
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    static void TestConnectedMenuLoading()
    {
        using (var menu = ThemedMenu.Create())
        {
            var first = new TaskCompletionSource<string[]>();
            var second = new TaskCompletionSource<string[]>();
            Action<ToolStripItemCollection, string[]> fill = (items, names) =>
                ThemedMenu.AddItem(items, names[0], Glyphs.Play, null);
            Task oldLoad = TrayApplicationContext.PopulateConnectedMenu(menu, first.Task, fill);
            Check(!oldLoad.IsCompleted && menu.Items.Count == 1 && !menu.Items[0].Enabled &&
                menu.Items[0].Text == Loc.T("menu.loading"), "the menu opens with a loading item while the launcher is still running");

            ThemedMenu.Refill(menu, delegate { });
            Task newLoad = TrayApplicationContext.PopulateConnectedMenu(menu, second.Task, fill);
            first.SetResult(new[] { "Old result" });
            WaitForMenuLoad(oldLoad);
            Check(menu.Items.Count == 1 && menu.Items[0].Text == Loc.T("menu.loading"), "an earlier read cannot change a reopened menu");
            second.SetResult(new[] { "Current result" });
            WaitForMenuLoad(newLoad);
            Check(menu.Items.Count == 1 && menu.Items[0].Enabled && menu.Items[0].Text == "Current result", "the current read replaces the loading item with the command");

            ThemedMenu.Refill(menu, delegate { });
            var failure = new TaskCompletionSource<string[]>();
            Task failedLoad = TrayApplicationContext.PopulateConnectedMenu(menu, failure.Task, fill);
            failure.SetException(new InvalidOperationException("Node failed\nadditional details"));
            WaitForMenuLoad(failedLoad);
            Check(menu.Items.Count == 1 && !menu.Items[0].Enabled && menu.Items[0].Text == "Node failed", "a failed read shows its first line in the menu");
        }
    }

    static void WaitForMenuLoad(Task load)
    {
        Stopwatch clock = Stopwatch.StartNew();
        while (!load.IsCompleted && clock.ElapsedMilliseconds < LoadTimeoutMilliseconds)
        {
            Application.DoEvents();
            Thread.Sleep(1);
        }
        if (!load.IsCompleted) throw new TimeoutException("The connected menu did not finish loading.");
        load.GetAwaiter().GetResult();
    }

    static void TestSearch()
    {
        string[] entries = { "clean docker", "sync repos", "Docker prune", "upgrade-tools" };
        Check(LauncherPage.Filter(entries, "  ").SequenceEqual(entries), "a blank search shows everything");
        Check(LauncherPage.Filter(entries, "DOCKER").SequenceEqual(new[] { "clean docker", "Docker prune" }), "search ignores case and matches anywhere, keeping the order");
        Check(LauncherPage.Filter(entries, " repos ").SequenceEqual(new[] { "sync repos" }), "search ignores surrounding spaces");
        Check(LauncherPage.Filter(entries, "zzz").Length == 0, "a search with no match returns nothing");
    }

    static void TestTheme()
    {
        byte[] palette = new byte[32];
        for (int index = 0; index < 8; index++) { palette[index * 4] = (byte)(index * 10); palette[index * 4 + 1] = 1; palette[index * 4 + 2] = 2; }
        Check(Theme.AccentFromPalette(palette, true).R == 10 && Theme.AccentFromPalette(palette, false).R == 40, "dark uses a light accent shade, light uses a dark one");
        Check(Theme.AccentFromPalette(null, false).ToArgb() != 0, "falls back to a default accent");
        string[] glyphs = typeof(Glyphs).GetFields(BindingFlags.Public | BindingFlags.Static).Where(field => field.IsLiteral).Select(field => (string)field.GetValue(null)).ToArray();
        Check(glyphs.All(glyph => glyph.Length == 1 && glyph[0] >= '\uE000' && glyph[0] <= '\uF8FF'), "every glyph is a single icon-font code point");
        using (var button = new ThemedButton())
            Check(Theme.HandCursor.Handle == NativeMethods.LoadCursor(IntPtr.Zero, (IntPtr)NativeMethods.IdcHand) && Theme.HandCursor.Handle != Cursors.Hand.Handle && button.Cursor == Theme.HandCursor,
                "controls point with Windows' own hand, which follows the display scale, not WinForms' 32 px one");
    }

    static void TestRenderedForms()
    {
        AppSettings settings = AppSettings.CreateDefault();
        foreach (bool isDark in new[] { false, true })
        {
            Theme.Override(isDark);
            string theme = isDark ? "dark" : "light";
            foreach (string language in new[] { "en", "th" })
            {
                Loc.Language = language;
                using (var home = new HomeForm(new FakeHomeHost(settings, false)))
                {
                    foreach (HomePage page in Enum.GetValues(typeof(HomePage)))
                    {
                        home.ShowPage(page);
                        WaitUntilLoaded(home);
                        RenderForm(home, "home-" + page.ToString().ToLowerInvariant() + "-" + language + "-" + theme);
                    }
                    home.ShowProject("vscu");
                    WaitUntilLoaded(home);
                    RenderForm(home, "home-project-" + language + "-" + theme);
                }
                var appAdmin = settings.Clone();
                appAdmin.RunAsAdministrator = true;
                var adminHost = new FakeHomeHost(appAdmin, false);
                adminHost.SetRepositoryEntryAdministrator(appAdmin.ScriptsFolder, EntryKind.Script, "clean docker", true);
                adminHost.SetRepositoryEntryAdministrator(appAdmin.ScriptsFolder, EntryKind.Project, "vscu", true);
                using (var adminHome = new HomeForm(adminHost))
                {
                    WaitUntilLoaded(adminHome);
                    RenderForm(adminHome, "home-scripts-app-admin-" + language + "-" + theme);
                    var toggles = ScriptToggles((LauncherPage)adminHome.CurrentView);
                    Check(toggles.Length == 3 && toggles.All(toggle => !toggle.Enabled) && toggles[0].Checked,
                        "app elevation dims the repository switches and keeps previously saved states");
                    adminHome.ShowProject("vscu");
                    WaitUntilLoaded(adminHome);
                    RenderForm(adminHome, "home-project-app-admin-" + language + "-" + theme);
                    var projectToggle = ProjectAdminToggle((ProjectPage)adminHome.CurrentView);
                    Check(!projectToggle.Enabled && projectToggle.Checked, "app elevation keeps the project switch visible and disabled");
                    Check(ScriptToggles((ProjectPage)adminHome.CurrentView).All(toggle => !toggle.Enabled),
                        "app elevation disables individual command switches too");
                }
                using (var picker = new ChooseFromListDialog(new FakeHomeHost(settings, false), false))
                {
                    WaitUntilLoaded(picker);
                    RenderForm(picker, "picker-scripts-" + language + "-" + theme);
                }
                using (var picker = new ChooseFromListDialog(new FakeHomeHost(settings, false), true))
                {
                    WaitUntilLoaded(picker);
                    RenderForm(picker, "picker-projects-" + language + "-" + theme);
                }
                // A window hidden again after a render doesn't repaint a new step, so each step is rendered from a fresh one.
                using (var picker = new ChooseFromListDialog(new FakeHomeHost(settings, false), true))
                {
                    picker.ShowCommands("vscu");
                    WaitUntilLoaded(picker);
                    picker.ActivateItem(0);
                    picker.ActivateItem(2);
                    RenderForm(picker, "picker-commands-" + language + "-" + theme);
                }
                using (ContextMenuStrip scriptsMenu = BuildEntriesMenu(new[] { "clean docker", "sync repos", "upgrade-tools" }, Glyphs.Play))
                    RenderMenu(scriptsMenu, "menu-scripts-" + language + "-" + theme);
                using (ContextMenuStrip projectsMenu = BuildEntriesMenu(new[] { "boilerplates", "vscu" }, Glyphs.Folder))
                    RenderMenu(projectsMenu, "menu-projects-" + language + "-" + theme);
                using (ContextMenuStrip connectedMenu = ThemedMenu.Create())
                {
                    var list = new TaskCompletionSource<string[]>();
                    Task loading = TrayApplicationContext.PopulateConnectedMenu(connectedMenu, list.Task, (items, names) =>
                    {
                        foreach (string name in names) ThemedMenu.AddItem(items, name, Glyphs.Play, null);
                    });
                    RenderMenu(connectedMenu, "menu-connected-loading-" + language + "-" + theme);
                    list.SetResult(new[] { "clean docker", "sync repos" });
                    WaitForMenuLoad(loading);
                }
                using (ContextMenuStrip appMenu = BuildAppMenu())
                    RenderMenu(appMenu, "menu-app-" + language + "-" + theme);
            }
        }
        Theme.Override(false);
        Loc.Language = "en";

        using (var home = new HomeForm(new FakeHomeHost(settings, true)))
        {
            WaitUntilLoaded(home);
            var page = (LauncherPage)home.CurrentView;
            Check(!page.IsLoading && !page.Controls.OfType<TileGrid>().Any(), "a failed read shows the error instead of tiles (see home-scripts-error.png)");
            RenderForm(home, "home-scripts-error");
            home.ShowPage(HomePage.Projects);
            WaitUntilLoaded(home);
            RenderForm(home, "home-projects-error");
        }
        using (var home = new HomeForm(new FakeHomeHost(settings, false)))
        {
            WaitUntilLoaded(home);
            var scripts = (LauncherPage)home.CurrentView;
            Check(TileCount(scripts) == 3, "the Scripts page has a tile per script");
            var toggles = ScriptToggles(scripts);
            Check(toggles.Length == 3 && toggles.All(toggle => toggle.Enabled && !toggle.Checked), "every connected script has its own switch");
            toggles[1].Checked = true;
            var allScripts = scripts.Controls.OfType<SettingCard>().Single().Controls.OfType<ToggleSwitch>().Single();
            allScripts.Checked = true;
            Check(ScriptToggles(scripts).All(toggle => !toggle.Enabled), "all-scripts elevation disables the individual switches");
            allScripts.Checked = false;
            Check(ScriptToggles(scripts).All(toggle => toggle.Enabled) && ScriptToggles(scripts)[1].Checked,
                "turning off all-scripts elevation restores the saved individual choice");
            scripts.SearchText = "SYNC";
            Check(TileCount(scripts) == 1, "typing in the search box filters the tiles");
            Check(ScriptToggles(scripts).Single().Checked, "the choice is preserved when the tile is rebuilt");
            scripts.SearchText = "nothing like it";
            Check(TileCount(scripts) == 0 && scripts.Controls.OfType<Label>().Any(label => label.Text.Contains("nothing like it")), "a search with no match says so");
            RenderForm(home, "home-scripts-no-matches");

            var host = new FakeHomeHost(settings, false);
            using (var projectsHome = new HomeForm(host))
            {
                projectsHome.ShowPage(HomePage.Projects);
                WaitUntilLoaded(projectsHome);
                var projects = (LauncherPage)projectsHome.CurrentView;
                Check(TileCount(projects) == 2 && host.CommandListCount == 0, "the Projects page lists the projects only, without reading their commands");
                projects.SearchText = "vs";
                projectsHome.ShowProject("vscu");
                WaitUntilLoaded(projectsHome);
                var project = projectsHome.CurrentView as ProjectPage;
                Check(project != null && project.Project == "vscu" && TileCount(project) == 4 && host.CommandListCount == 1, "opening a project shows a tile per command");
                var adminSwitch = ProjectAdminToggle(project);
                Check(adminSwitch.Enabled && !adminSwitch.Checked, "a connected project has its own editable switch");
                Check(ScriptToggles(project).Length == 4 && ScriptToggles(project).All(toggle => toggle.Enabled && !toggle.Checked),
                    "each command has its own switch on the project page");
                ScriptToggles(project)[2].Checked = true;
                adminSwitch.Checked = true;
                Check(ScriptToggles(project).All(toggle => !toggle.Enabled) && ScriptToggles(project)[2].Checked,
                    "project-wide elevation disables the individual command switches and retains their saved choices");
                projectsHome.ShowProject("boilerplates");
                WaitUntilLoaded(projectsHome);
                Check(!ProjectAdminToggle((ProjectPage)projectsHome.CurrentView).Checked, "another project starts with a separate setting");
                projectsHome.ShowProject("vscu");
                WaitUntilLoaded(projectsHome);
                project = (ProjectPage)projectsHome.CurrentView;
                Check(ProjectAdminToggle(project).Checked, "reopening a connected project shows its saved administrator setting");
                ProjectAdminToggle(project).Checked = false;
                Check(ScriptToggles(project).All(toggle => toggle.Enabled) && ScriptToggles(project)[2].Checked,
                    "turning off project-wide elevation restores the individual command choice");
                project.SearchText = "dev";
                Check(TileCount(project) == 2, "a project's search filters its commands");
                Application.DoEvents();
                projectsHome.ShowPage(HomePage.Projects);
                Check(((LauncherPage)projectsHome.CurrentView).SearchText == "", "going to Projects from the pane starts a fresh search");
            }
        }

        TestPickerSteps(settings);

        foreach (LineIcon icon in LineIcons.All)
            using (Icon trayIcon = TrayIcons.Create(icon))
                SaveEnlarged(trayIcon.ToBitmap(), "tray-" + icon.ToString().ToLowerInvariant());
        Check(true, "forms rendered to " + OutputFolder);
    }

    // The steps of the Mac shortcuts: script → run; project → commands (several can be ticked) → run them together.
    static void TestPickerSteps(AppSettings settings)
    {
        var host = new FakeHomeHost(settings, false);
        using (var picker = new ChooseFromListDialog(host, false))
        {
            RenderForm(picker, "picker-scratch");
            WaitUntilLoaded(picker);
            Check(picker.Prompt == Loc.T("picker.selectScript") && picker.List.Items.Count == 3, "Script Runner asks for a script from the list");
            picker.SearchText = "REPOS";
            Check(picker.List.Items.Count == 1 && picker.List.SelectedIndex == 0, "search filters the list and highlights the first match");
            picker.ActivateItem(0);
            Application.DoEvents();
            Check(host.LastRun == "script:sync repos" && picker.IsDisposed, "choosing a script runs it and closes the window");
        }
        host = new FakeHomeHost(settings, false);
        using (var picker = new ChooseFromListDialog(host, true))
        {
            RenderForm(picker, "picker-scratch");
            WaitUntilLoaded(picker);
            Check(picker.Prompt == Loc.T("picker.selectProject") && picker.List.Items.Count == 2 && host.CommandListCount == 0, "Project Launcher asks for a project first, without reading commands");
            picker.ActivateItem(1);
            Application.DoEvents();
            WaitUntilLoaded(picker);
            Check(picker.Prompt == Loc.T("picker.selectCommands") && picker.List.ShowsChecks && picker.List.Items.Count == 4, "then asks for the project's commands, with check boxes");
            picker.ActivateItem(2);
            picker.ActivateItem(0);
            Check(!picker.IsDisposed && host.LastRun == null, "ticking commands doesn't run them yet");
            picker.RunChecked();
            Application.DoEvents();
            Check(host.LastRun == "commands:vscu/cln:dev,verify" && picker.IsDisposed, "Run starts the ticked commands together, in list order, and closes the window");
        }
        File.Delete(Path.Combine(OutputFolder, "picker-scratch.png"));
    }

    static void WaitUntilLoaded(ChooseFromListDialog picker)
    {
        var clock = Stopwatch.StartNew();
        while (picker.IsLoading && clock.ElapsedMilliseconds < LoadTimeoutMilliseconds)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        Check(!picker.IsLoading, "picker step finished loading");
    }

    static ToggleSwitch[] ScriptToggles(LauncherPage page)
    {
        return page.Controls.OfType<TileGrid>().Single().Controls.Cast<Control>()
            .SelectMany(tile => tile.Controls.OfType<ToggleSwitch>()).ToArray();
    }

    static ToggleSwitch ProjectAdminToggle(ProjectPage page)
    {
        return page.Controls.OfType<SettingCard>().Single().Controls.OfType<ToggleSwitch>().Single();
    }

    static int TileCount(LauncherPage page)
    {
        TileGrid tiles = page.Controls.OfType<TileGrid>().SingleOrDefault();
        return tiles == null ? 0 : tiles.Controls.Count;
    }

    // The Scripts and Projects pages read their lists in the background; pump messages until the result is shown.
    static void WaitUntilLoaded(HomeForm home)
    {
        var page = home.CurrentView as LauncherPage;
        if (page == null) return;
        var clock = Stopwatch.StartNew();
        while (page.IsLoading && clock.ElapsedMilliseconds < LoadTimeoutMilliseconds)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        Check(!page.IsLoading, home.CurrentPage + " page finished loading");
    }

    static void RenderMenu(ContextMenuStrip menu, string name)
    {
        menu.Show(new Point(OffScreenCoordinate, OffScreenCoordinate));
        Application.DoEvents();
        using (var bitmap = new Bitmap(menu.Width, menu.Height))
        {
            menu.DrawToBitmap(bitmap, new Rectangle(0, 0, menu.Width, menu.Height));
            bitmap.Save(Path.Combine(OutputFolder, name + ".png"));
        }
        menu.Close();
    }

    // Same items and styling as the tray menus (left click: entries; right click: the app menu), without starting the tray context.
    static ContextMenuStrip BuildEntriesMenu(string[] entries, string glyph)
    {
        ContextMenuStrip menu = ThemedMenu.Create();
        foreach (string entry in entries)
            ThemedMenu.AddItem(menu.Items, entry, glyph, null);
        return menu;
    }

    static ContextMenuStrip BuildAppMenu()
    {
        ContextMenuStrip menu = ThemedMenu.Create();
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.open"), Glyphs.CommandPrompt, null).Font = Theme.BodyStrong;
        menu.Items.Add(new ToolStripSeparator());
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.settings"), Glyphs.Settings, null);
        menu.Items.Add(new ToolStripSeparator());
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.exit"), Glyphs.Close, null);
        return menu;
    }

    class FakeHomeHost : IHomeHost
    {
        readonly HashSet<Tuple<EntryKind, string, string>> administrators = new HashSet<Tuple<EntryKind, string, string>>();
        readonly AppSettings settings;
        readonly bool fails;
        public FakeHomeHost(AppSettings settings, bool fails) { this.settings = settings; this.fails = fails; }
        public AppSettings Settings { get { return settings; } }
        public LocalCatalog LocalCatalog { get; set; }
        public void RunLocal(string[] ids, bool isProject) { LastRun = string.Join(",", ids); }
        public void RunDemo() { LastRun = "demo"; }
        public string[] ListScripts() { ThrowIfFailing(); return new[] { "clean docker", "sync repos", "upgrade-tools" }; }
        public HashSet<string> RepositoryEntriesAsAdministrator(string folder, EntryKind kind, string[] labels, string project = null)
        {
            return new HashSet<string>(labels.Where(label => administrators.Contains(Tuple.Create(kind, project, label))), StringComparer.Ordinal);
        }
        public void SetRepositoryEntryAdministrator(string folder, EntryKind kind, string label, bool enabled, string project = null)
        {
            var key = Tuple.Create(kind, project, label);
            if (enabled) administrators.Add(key);
            else administrators.Remove(key);
        }
        public string[] ListProjects() { ThrowIfFailing(); return new[] { "boilerplates", "vscu" }; }
        public int CommandListCount { get; private set; }
        public string[] ListCommands(string project) { CommandListCount++; return project == "vscu" ? new[] { "cln:dev", "srv:dev", "verify", "fix" } : new[] { "bmk:cln:dev", "bmk:srv:dev" }; }
        public string LastRun { get; private set; }
        public void RunScript(string label) { LastRun = "script:" + label; }
        public void RunCommand(string project, string key) { LastRun = "command:" + project + "/" + key; }
        public void RunCommands(string project, string[] keys) { LastRun = "commands:" + project + "/" + string.Join(",", keys); }
        public void ApplySettings(AppSettings changed) { }
        public bool SetRunAsAdministrator(bool enabled) { Settings.RunAsAdministrator = enabled; return enabled; }
        public bool SetAllScriptsAsAdministrator(bool enabled) { Settings.AllScriptsAsAdministrator = enabled; return enabled; }
        public void CheckForUpdates() { }

        void ThrowIfFailing()
        {
            if (fails) throw new InvalidOperationException(string.Format(Loc.T("launcher.notFound"), @"C:\missing\scripts"));
        }
    }

    static void RenderForm(Form form, string name)
    {
        // Child controls only paint once the window is shown, so it is shown far off-screen without activation.
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(OffScreenCoordinate, OffScreenCoordinate);
        form.CreateControl();
        ShowWindow(form.Handle, ShowNoActivate);
        Application.DoEvents();
        form.PerformLayout();
        form.Refresh();
        // PrintWindow reads what DWM has composed, so wait for it to catch up with the paint.
        DwmFlush();
        DwmFlush();
        using (var bitmap = new Bitmap(form.Width, form.Height))
        {
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                IntPtr deviceContext = graphics.GetHdc();
                PrintWindow(form.Handle, deviceContext, PrintWindowRenderFullContent);
                graphics.ReleaseHdc(deviceContext);

                // Off-screen, DWM leaves some child windows unpainted (white) in what PrintWindow returns, while
                // DrawToBitmap paints every control but draws a classic frame; the client area comes from DrawToBitmap.
                using (var controls = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(controls, new Rectangle(0, 0, form.Width, form.Height));
                    Point screenClient = form.PointToScreen(Point.Empty);
                    var client = new Rectangle(screenClient.X - form.Left, screenClient.Y - form.Top, form.ClientSize.Width, form.ClientSize.Height);
                    graphics.DrawImage(controls, client, client, GraphicsUnit.Pixel);
                }
            }
            bitmap.Save(Path.Combine(OutputFolder, name + ".png"));
        }
        ShowWindow(form.Handle, HideWindow);
    }

    static void SaveEnlarged(Bitmap icon, string name)
    {
        using (var enlarged = new Bitmap(icon.Width * 8, icon.Height * 8))
        using (Graphics graphics = Graphics.FromImage(enlarged))
        {
            graphics.Clear(Color.DimGray);
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.DrawImage(icon, 0, 0, enlarged.Width, enlarged.Height);
            enlarged.Save(Path.Combine(OutputFolder, name + ".png"));
        }
    }
}
