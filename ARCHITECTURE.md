# Script Tray — Architecture

> **Last updated:** 2026-12-06

Script Tray puts Script Runner and Project Launcher in the Windows notification area. A manual launch opens Home (Scripts · Projects · Settings). The default source is a local catalog. An existing scripts repository can be connected in Settings. See [Releasing](RELEASING.md) for CI, installer packages and GitHub Releases.

- Language/runtime: C# 5 on .NET Framework 4.x (WinForms), compiled with the `csc.exe` that ships with Windows — nothing to install. C# 6+ syntax (`?.`, `$""`, `=>` members) is unavailable with this compiler.
- UI: Windows 11 (Fluent) look drawn by the app's own controls in `Ui/`, following the Windows light/dark setting and accent colour. The visual rules shared with the author's other apps are in [DESIGN.md](DESIGN.md).
- Output: one portable `ScriptTray.exe` (version, icon and manifest embedded) built into the repository root, wrapped by an Inno Setup installer (`dist\ScriptTray-Setup-<version>.exe`) that installs for all users into `C:\Program Files\Script Tray` by default.
- In repository mode, entries run through `node <scripts folder>\scripts\windows\launchers.js`, the same entry point as `script-runner.bat` and `project-launcher.bat`.

## Features and defaults

| Feature | Where it is implemented |
| --- | --- |
| Home → Scripts adds, edits and runs `.ps1`, `.cmd` and `.bat` files. **Run an example** shows the Windows version in a terminal. Home → Projects saves project folders and their Command Prompt commands. Deleting a project removes its saved commands. | `Home/LocalEntriesPage`, `Home/LocalEntryEditor`, `Common/LocalCatalog` and `Common/LocalRun` |
| Script Runner lists scripts. Project Launcher lists projects and loads their commands when opened. The left-click picker has a search box and can run multiple commands. The menu shows the first page of local entries and **See All…** when there are more. | `Tray/TrayApplicationContext`, `Tray/ChooseFromListDialog`, `Ui/ChoiceList` |
| In repository mode, the tray and Home use the existing launcher. Scripts, projects and project commands use `--list`, `--list-projects` and `--list-commands`, with `--run` or `--run-selection` for execution. Home searches the names returned by the launcher. | `Common/Launchers`, `Home/LauncherPage`, `Home/ScriptsPage`, `Home/ProjectsPage`, `Home/ProjectPage` |
| Home → Settings connects or disconnects an existing scripts repository, changes language, theme, startup, left-click action and tray icons. Existing nonempty `ScriptsFolder` values carry forward. | `Settings/*`, `Ui/LineIcons` |
| Home → Settings → Scripts folder guide opens the bundled guide offline with selectable examples. | `Settings/ScriptsGuideForm`, [guide source](docs/scripts-folder.md), `build.ps1` |
| **Check for Updates** asks GitHub for the latest version on request. Installed copies can download, verify and run the installer after confirmation. Portable copies can open the release page. | `Tray/UpdateChecker`, `Tray/UpdateInstaller` and the installer |

Scripts and project commands use **Settings → Command shell**, which defaults to Windows PowerShell. Batch files use Command Prompt to interpret their contents even when the console is hosted in PowerShell. PowerShell files run in PowerShell. Local runs use Windows Terminal through its app execution alias when available and keep the console open. For a connected repository Script Tray passes the shell choice to `launchers.js` as `SCRIPT_TRAY_PROJECT_SHELL`; the launcher still owns terminal and close rules. Older launchers keep their previous shell behavior.

Errors are shown where they happen: a list that can't be read becomes a greyed-out line in the menu (first line of the launcher's message) or red text on the Home page; a run that fails shows a balloon on the icon it came from. A scripts folder without `scripts\windows\launchers.js` is shown on its Settings card and not applied.

## Notification area

Two icons from one process: **Script Runner** and **Project Launcher**. Each has its own `ContextMenuStrip`; **Exit** in either closes both.

| Gesture | Result |
| --- | --- |
| Single left-click | With **When an icon is clicked → Window in the centre of the screen** (default): opens the Choose-from-List window for that icon, or brings it forward; a click on the other icon replaces it. With **Menu where you click**: opens the icon's entries menu through `NotifyIcon`'s own `ShowContextMenu` (called by reflection, with the entries menu set as `ContextMenuStrip` only for the call), the same path as a right-click. Snapshot and Display Control follow the same pattern with their own content: the common action is picking an entry, and DESIGN.md asks for it to take one click. |
| Right-click | WinForms opens the `NotifyIcon.ContextMenuStrip`: the app menu. |
| Escape or click outside the menu | Dismisses the menu. |

The left-click menu shows entries and links into Home when the list is empty or there is another page. The right-click app menu has **Open Script Tray**, **Settings…**, **Check for Updates** and **Exit**. Starting `ScriptTray.exe` again opens Home. Entries reload on every open. Connected repositories show a loading item while Node runs in the background. A project's commands are read when its submenu first opens. Menus are recreated after a theme or language change. They use the display scale at the pointer unless Home is open.

Closing Home leaves the icons running, and the first close shows a balloon saying so and how to open it again. Each icon's picture is chosen in Settings from `LineIcons` and redrawn at once when it changes.

The picker closes after it starts a run, and on Esc, **Cancel** or its close button; it is closed when the theme or language changes or it is moved to a display with another scale. Up/Down move the highlight from the search box, Enter chooses (or runs the ticked commands), Space ticks.

After tray changes, check both a pinned icon and one in the hidden-icons flyout, with both left-click settings: left-click opens the picker (or the entries menu) and right-click the app menu, Escape and an outside click dismiss them, a project sub-menu lists its commands, an entry opens Windows Terminal, and **Open Script Tray** brings Home forward.

## Data flow

```mermaid
flowchart TD
    Main["Program.Main<br/>single instance, show-Home signal, crash reporting"] --> Tray["TrayApplicationContext<br/>two tray icons and menus, settings owner"]
    Tray --> Home["HomeForm<br/>Scripts · Projects · Settings pages"]
    Home -- "IHomeHost" --> Tray
    Home --> Settings["SettingsPage → AppSettings → SettingsStore (settings.ini)"]
    Home --> Catalog["LocalCatalog → Windows SQLite (entries.db)"]
    Tray --> Catalog
    Tray --> Local["LocalRun → Windows PowerShell or Command Prompt"]
    Local --> Terminal["Windows Terminal tab or Windows console"]
    Tray -- "connected repository" --> Launchers["Launchers<br/>node launchers.js --list… / --run…"]
    Launchers --> Node["node scripts\windows\launchers.js<br/>(scripts repository)"]
    Node --> Terminal
```

Lists are read synchronously when a menu opens (WinForms needs the items before it shows the menu) and on a worker task for Home pages. Runs always start on a worker task; a failure is posted back to the UI thread as a balloon.

## Directory placement patterns

```text
# Depth ladder — start flat, escalate one level only when a real sibling appears.
# Files are grouped by responsibility only once two or more of them share one;
# a folder with a single real file should not exist. One top-level type per file,
# named after the file.
#
# Dependency flow is one-way:
#   Program → Tray → Home → Settings → Ui → Common

[Project Root]/
├── src/
│   ├── Program.cs                      # Entry point: single-instance mutex, "show Home" signal from a second launch, --startup flag, unhandled-error log + message
│   ├── AssemblyInfo.cs                 # Exe version/product details shown in Explorer; version comes from AppInfo.Version
│   │
│   ├── Common/                         # Shared building blocks with no feature logic of their own
│   │   ├── AppInfo.cs                  # App name (mutex, registry value, AppData folder), version, settings and crash-log paths — the one place to rename or version the app
│   │   ├── NativeMethods.cs            # All user32/shcore/dwmapi/uxtheme P/Invoke declarations
│   │   ├── DisplayScale.cs             # Live DPI factor of the display windows open on, for sizes written in pixels (copied from Snapshot)
│   │   ├── Elevation.cs                # Windows consent, restart flag and single-instance permissions (from Snapshot)
│   │   ├── Loc.cs                      # English/Thai strings, one row per key so a translation can't be half-missing
│   │   ├── Launchers.cs                # Lists and runs entries through Node and launchers.js
│   │   ├── LocalEntry.cs               # Saved script, project or command with a stable ID
│   │   ├── LocalCatalog.cs             # Entry writes and indexed, paged reads
│   │   ├── CatalogDatabase.cs          # Parameter binding and statement lifetime through Windows SQLite
│   │   └── LocalRun.cs                 # Windows terminal and console execution for saved entries
│   │
│   ├── Ui/                             # Fluent-style building blocks; copied from Snapshot, no feature logic
│   │   ├── Theme.cs                    # Light/dark (App theme setting or Windows) + accent, palette, Windows 11 type ramp, DWM title bar/corners, rounded drawing
│   │   ├── Glyphs.cs                   # Segoe Fluent Icons / MDL2 code points by name (only the ones this app uses)
│   │   ├── LineIcons.cs                # The choosable tray icons (prompt, rocket, folder, play, bolt, code): white glyphs on the dark app-icon tile, lines except the solid rocket
│   │   ├── ThemedForm.cs               # Base window: theme colours, Fluent title bar, the exe's icon, reports a move to a display with another scale
│   │   ├── ThemedButton.cs             # Standard / accent / subtle button with optional icon and selected state (also nav items)
│   │   ├── CardButton.cs               # Clickable card for tiles
│   │   ├── TileGrid.cs                 # Equal-width tile columns that wrap
│   │   ├── ToggleSwitch.cs             # On/off switch (a CheckBox underneath)
│   │   ├── ThemedComboBox.cs           # Drop-down list painted in the theme; the wheel scrolls the page unless it is open
│   │   ├── ThemedMenu.cs               # Context-menu factory and renderer (both tray menus)
│   │   ├── InputFrame.cs               # Themed border around a TextBox (the search boxes)
│   │   ├── ChoiceList.cs               # Owner-drawn list of text rows with hover highlight and optional check boxes
│   │   ├── StackPanel.cs               # Scrolling column for pages
│   │   ├── SettingCard.cs              # One settings row: icon, title, description, editor on the right
│   │   ├── WrappingLabel.cs            # Label that grows to fit wrapped text inside a StackPanel
│   │   └── TextLabels.cs               # Page title, section header and note labels
│   │
│   ├── Home/                           # The main window
│   │   ├── HomeForm.cs                 # Navigation pane + one page at a time; rebuilds on language change; closing leaves the app in the tray
│   │   ├── IHomeHost.cs                # What Home needs from the running app (implemented by TrayApplicationContext)
│   │   ├── LauncherPage.cs             # Base of the list pages: title, hint, search box, background read, status/error line, tiles
│   │   ├── ScriptsPage.cs              # A tile per Script Runner entry
│   │   ├── ProjectsPage.cs             # A compact tile per project; opening one hands over to ProjectPage
│   │   ├── ProjectPage.cs              # Connected project's commands as tiles
│   │   ├── LocalEntriesPage.cs         # Saved scripts, projects and commands with paged search and actions
│   │   └── LocalEntryEditor.cs         # Add, edit and delete saved entries
│   │
│   ├── Settings/                       # Everything the user can configure
│   │   ├── AppSettings.cs              # AppSettings and SettingsStore, the INI reader/writer that repairs bad values
│   │   ├── LeftClickAction.cs          # What a left click on a tray icon shows: the centred window or a menu
│   │   ├── IconPicker.cs               # A row of LineIcons to choose a tray icon from (mouse or arrow keys)
│   │   ├── SettingsPage.cs             # Home → Settings: cards per setting, applied as soon as valid (no OK button); errors shown on the card
│   │   ├── ScriptsGuideForm.cs         # Read-only window for the embedded scripts folder guide
│   │   └── StartupRegistration.cs      # "Start with Windows" via the HKCU Run key with --startup (registry is the single source of truth)
│   │
│   └── Tray/                           # The always-running shell of the app
│       ├── ChooseFromListDialog.cs     # Left-click picker: the Choose-from-List steps of the Mac shortcuts in a centred frameless window
│       ├── TrayApplicationContext.cs   # Both tray icons and their menus, owns settings and the Home window, runs entries, applies and saves changes
│       ├── TrayIcons.cs                # Draws the chosen LineIcon at the exact tray size
│       ├── UpdateChecker.cs            # Reads latest release metadata from GitHub on request
│       └── UpdateInstaller.cs          # Downloads, verifies and hands over to the installer
│
├── tests/
│   └── SelfTests.cs                    # Console harness: asserts logic, runs a fake launchers.js through Node, renders forms to tests/out/*.png; run with `build.ps1 -Test`
│
├── assets/
│   ├── ScriptTray.ico                  # Exe and window icon (16–256 px), committed
│   ├── make-icon.ps1                   # Regenerates ScriptTray.ico; run only when the design changes
│   └── ScriptTray.manifest             # Embedded app manifest: per-monitor-v2 DPI, asInvoker, Windows 10/11
│
├── installer/
│   └── ScriptTray.iss                  # Inno Setup script: all-users install (Program Files by default, asks for admin), Start menu, optional desktop icon and startup, uninstaller; version read from the exe
│
├── build.ps1                           # Compiles src/**/*.cs → ScriptTray.exe (or tests → SelfTests.exe with -Test; -Output to build elsewhere)
├── docs/
│   ├── preview.png                     # App screenshot shown in the README
│   ├── quick-use.png                   # Quick interaction illustrated in the README
│   ├── overview.md                     # Thai summary of AGENTS.md and ARCHITECTURE.md; not a source of truth
│   └── scripts-folder.md               # User guide for adding local scripts and connecting a scripts repository
│
├── .github/workflows/
│   ├── ci.yml                          # Windows tests, build and render artifacts
│   └── release.yml                     # Tagged Windows packages and GitHub release
├── README.md · CHANGELOG.md · PRIVACY.md · RELEASING.md · LICENSE
├── AGENTS.md                           # Agent workflow, required reads and verification; CLAUDE.md imports it
├── CLAUDE.md                           # @AGENTS.md
├── ARCHITECTURE.md                     # Authoritative file-placement and data-footprint rules
├── DESIGN.md                           # Visual design rules shared with the author's other Windows/macOS apps (copied from Snapshot)
└── .gitignore                          # Ignores build outputs: ScriptTray.exe, dist/, tests/out, the test executable
```

**Adding a feature:** put it in the folder that owns its responsibility; create a new folder only when two or more files would share a responsibility no existing folder owns. Anything used by two or more feature folders moves to `Common/`. Every user-visible string goes through `Loc.T` and must exist in both languages (the self-test scans the source and fails otherwise).

**Files copied from Snapshot:** most of `Ui/`, `Common/DisplayScale.cs`, `Common/Elevation.cs` and `DESIGN.md` come from Snapshot. `ChoiceList.cs` handles this app's picker. Script Tray is outside the shared-code check between Snapshot and Display Control.

## Runtime footprint

Where the tool reads, writes or registers anything once it is running. This is the complete list.

```text
# Files on disk

%APPDATA%\
└── Script Tray\
    ├── settings.ini                    # Key=Value lines: ScriptsFolder, Language, Theme, ScriptsIcon, ProjectsIcon, LeftClick, RunAsAdministrator, AllScriptsAsAdministrator, ProjectShell. Created the first time a setting changes;
    │                                   # unreadable lines fall back to defaults
    ├── entries.db                      # Local entries and administrator choices for scripts, projects, and commands. SQLite can create entries.db-journal while writing
    └── crash.log                       # Written only after an unexpected error (time, version, Windows version, stack trace);
                                        # started afresh once it passes 256 KB; never sent anywhere

<scripts folder>\                       # Read only, through node: scripts\windows\launchers.js, script-runner\menu.txt,
                                        # project-launcher\<project>\commands.txt. What a run does is up to the script

C:\Program Files\Script Tray\          # Installer (the folder can be changed on the first install); asks for admin
├── ScriptTray.exe                      # Reads no sidecar files. A build in the repository root runs the same way, portable
└── unins000.exe / .dat                 # The uninstaller

%ProgramData%\Microsoft\Windows\Start Menu\Programs\Script Tray.lnk  # Installer: Start menu shortcut (plus a desktop one if chosen)
%TEMP%\Script Tray-Update\<id>\ScriptTray-Setup-<version>.exe         # Installer downloaded for an in-app update
```

```text
# Registered with Windows

HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run
└── Script Tray = "<path>\ScriptTray.exe" --startup  # --startup keeps the Home window closed at sign-in. Written only while "Start when Windows starts" is on (or the installer's startup task); the uninstaller removes it

HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Uninstall\{48171063-9917-456E-BE30-5E4437D02C87}_is1
                                        # Installer only: the "Installed apps" entry, removed by the uninstaller

# Process-scoped — released on exit

Windows session/
├── Two notification-area icons         # Script Runner and Project Launcher, each with its menu
├── Named mutex "Script Tray.SingleInstance" # A second launch sets the event below and exits
├── Named event "Script Tray.ShowHome"  # Set by a second launch; the running copy opens its Home window
├── Named mutex "Script Tray.Updating" # Held by Setup while handing off an in-app update
└── Child processes                     # wt.exe, cmd.exe or powershell.exe for local runs; node.exe in repository mode;
                                        # ShellExecute runas restarts the app or opens a PowerShell wrapper for a saved script;
                                        # Setup for an installed update, default browser for a requested release page
```

Update requests and downloads go to GitHub after a user action. The app has no telemetry and does not use the clipboard.

## Uninstall

Installed with the installer: **Settings → Apps → Installed apps → Script Tray → Uninstall** (removes the exe, shortcuts and the Run value). Portable copy: untick **Start when Windows starts**, choose **Exit** in a tray menu, and delete `ScriptTray.exe`. Either way, optionally delete `%APPDATA%\Script Tray`.

## Decisions and limits

- **Run as administrator** is off by default. Turning it on asks for Windows consent and restarts Script Tray when approved. Declining from Settings turns the switch off. Turning the setting off takes effect the next time the app starts. Providing credentials for another account uses that account’s profile. Saved entries have the option in their editor. Connected scripts and commands have a shield switch on each tile. Each project has a setting that covers its commands, and the Scripts page has a setting that covers every script. A broader setting leaves individual switches visible and disabled and preserves their saved choices. Script Tray stores repository choices by folder and entry name, with the project name included for commands. The effective choice applies from Home, the picker, and the tray menu. Mixed selections from a connected project use separate standard and elevated batches. Declining consent cancels the elevated run. Saved project commands start individually.
- **Node.js does the parsing.** `menu.txt` and `commands.txt` are read by `launchers.js`, not by C#, so the format has one implementation for macOS, Linux and Windows. Each list read starts Node.js, which must be on `PATH`.
- **Arguments are quoted for `CommandLineToArgvW`** (`Launchers.QuoteArgument`), since .NET Framework has no argument list; the self-test sends a label with quotes, backslashes, `& ^ %` and Thai through Node and checks it arrives unchanged.
- **Several commands at once in the picker.** Checked local commands are opened as tabs when the Windows Terminal alias is available, or as console windows. Home and the menus run one command per click.
- **Saved lists and searches are paged.** SQLite seeks by project, type and name prefix. Home, the picker and the menu read up to 20 entries plus one look-ahead row. The picker keeps up to 20 checked commands across pages. For connected repositories, see [Performance](#performance) for the list limits.
- **The picker follows the Shortcuts steps.** Choose a script or choose a project before its commands load. A local command runs in its saved drive-backed project folder. The local editor accepts a drive-backed working folder and leaves PowerShell execution policy in force.
- **Project command syntax follows the selected shell.** Commands containing CMD syntax, including `&&` on the built-in Windows PowerShell, need **Command Prompt (CMD)**.
- **Two tray icons** instead of one: the macOS setup has one shortcut per tool, and each icon's menu stays one level deep for scripts.
- Releases use the same tagged build and SHA-256 assets as Snapshot and Display Control. See [Releasing](RELEASING.md).
- Requires Windows 10 1703 or later (per-monitor v2 DPI awareness, declared in `assets/ScriptTray.manifest`).
- **Unhandled errors** on the UI thread are logged and shown, and the app keeps running; errors on other threads are logged and shown before the process ends.

## Performance

Connected repository lists run on a background thread in Home, the picker, and the tray menus. A menu shows a loading item immediately, shares an in-flight read if reopened, and discards results from an earlier opening. A project's commands load only when that submenu opens.

Saved lists use SQLite cursor paging. The repository CLI has no paging. Each response is limited to 200 entries and 65,536 characters, including line breaks. Oversized responses produce an error with the limits. The saved catalog supports larger lists. Connected switches query only the names in the current response or selection, and single-entry updates use the indexed repository, project and name. The all-scripts switch stores one setting.

Measure the standalone picker and the connected-repository tray menu separately. For the latter, record time to show the loading item and time to show results. Time the Node command separately when the list itself is slow.

## Testing

```powershell
.\build.ps1 -Test
```

Runs `tests/SelfTests.cs` without touching the mouse or keyboard and without opening visible windows: settings round-trip and repair, language-key coverage (every key used has a translation and every translation is used), the launcher calls against a fake `launchers.js` run by the real Node.js (listing, prefix stripping, argument quoting end to end, the launcher's error text on failure, a missing scripts folder), search filtering, the picker's steps (script → run; project → commands → the ticked ones run together, in list order) and its renders, the Projects list reading no commands until a project is opened, theme/accent parsing, and rendering of every Home page and a project page (English and Thai, light and dark, plus the error and no-match states), both entries menus, the app menu and every choosable tray icon to `tests/out/*.png` for visual inspection. Forms are shown far off-screen without activation; the frame comes from `PrintWindow` and the client area from `DrawToBitmap`, because off-screen DWM leaves some child windows unpainted. In the renders, drop-downs show the native square frame; on screen they are rounded.

Standalone tests cover SQLite round trips, cursor paging, Unicode search, a real batch run and project command through Command Prompt, and English/Thai and light/dark renders of the editor and Home. The tests also open and capture the native drop-down list at 100% and 150% and check the picker header's hover target. Update tests use sample release metadata and hashes. Manual checks cover the system tray and its menus, Windows Terminal tabs, the Start-with-Windows registry value, file and folder pickers, installing and the in-app update handoff.

## Build

```powershell
.\build.ps1                       # ScriptTray.exe in the repository root
.\build.ps1 -Output dist\x.exe    # elsewhere, e.g. while ScriptTray.exe is running
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\ScriptTray.iss   # installer → dist\ (needs Inno Setup 6)
```

To install or upgrade, run `dist\ScriptTray-Setup-<version>.exe`; it asks to close a running Script Tray first. Bump `AppInfo.Version` for each new installer: the installer takes its version from the exe.
