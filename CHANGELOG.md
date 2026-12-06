# Changelog

All notable changes are listed here. Versions follow [Semantic Versioning](https://semver.org/).

## [2.1.0] - 2026-12-06

- Choose **Run as administrator** for the whole app, all scripts, an individual script, an entire project, or an individual project command.
- Match the background of shield switches to the card under the pointer.
- Choose Windows PowerShell or Command Prompt for scripts and project commands in Settings. Windows PowerShell is the default. Connected repositories need a launcher that supports the shell choice.
- Keep the tray menu responsive while a connected repository loads scripts or commands. Show the list limit when a repository response is too large.

## [2.0.3] - 2026-12-05

- Open the scripts folder guide from Settings and read it offline.
- Use one repository button that switches between **Browse…** and **Disconnect** and aligns with the other settings.
- Open drop-downs with a themed border, more room around options and enough width for the tray click options.
- Use square hover targets for the picker’s back and close buttons, with more space beside the title.

## [2.0.2] - 2026-12-04

- Match the repository button width to the settings drop-downs and switch from Browse to Disconnect after connecting.

## [2.0.1] - 2026-12-04

- Give open drop-downs a rounded, themed border and more space around each option.
- Keep dialog header buttons square on hover and add space between the title and controls.
- Align the existing scripts repository's Browse button with the other settings, with or without Disconnect.

## [2.0.0] - 2026-12-04

- Add, edit and run your own PowerShell and batch scripts and project commands from the tray without a scripts repository or Node.js.
- Try a built-in example on first launch. The Scripts and Projects lists search and page through entries saved on this PC.
- Connect an existing scripts repository in Settings to keep using its Script Runner and Project Launcher entries. Previously saved connections carry over.
- Download the installer or portable edition from GitHub Releases. **Check for Updates** can install a verified update for installed copies or open the download page for portable copies.

## [1.3.2] - 2026-12-04

- The tray menus (right-click, and left-click with **Menu where you click**) follow the display's scale: after you change the scale in Windows they open at the new size, without restarting Script Tray

## [1.3.1] - 2026-12-04

- The centred window shows the Script Tray icon in Alt+Tab instead of the default Windows Forms one
- A new rocket icon: a solid rocket flying up and to the right, which reads clearly at tray size

## [1.3.0] - 2026-12-04

- Left-clicking a tray icon opens a window in the centre of the screen with the steps of the Mac shortcuts: pick a script and it runs; pick a project, tick one or more commands and run them together. It has a search box and a close button at the top right
- Settings → When an icon is clicked: the centred window (default) or a menu where you click

## [1.2.0] - 2026-12-04

- Left-clicking a tray icon shows only the entries; right-clicking shows **Open Script Tray**, **Settings…** and **Exit**

## [1.1.0] - 2026-12-04

- Tray menus show only the entries and **Exit**; start `ScriptTray.exe` again to open the Home window
- Projects page lists the projects first; open one to see its commands, and **All projects** goes back
- Search box at the top of the Scripts, Projects and project pages
- Installer (`ScriptTray-Setup-1.1.0.exe`) that installs into `C:\Program Files\Script Tray` with a Start menu shortcut, an optional start-with-Windows entry and an uninstaller
- Choose the icon of each tray icon in Settings → Tray icons (prompt, rocket, folder, play, bolt or code); Project Launcher now uses the rocket by default

## [1.0.0] - 2026-12-04

- Two notification-area icons, Script Runner and Project Launcher, whose menus list the entries of `script-runner\menu.txt` and each project's `commands.txt` and run the one you click in Windows Terminal
- Home window with Scripts and Projects pages (a tile per entry) and Settings: scripts folder, language (English or Thai), App theme, Start when Windows starts
