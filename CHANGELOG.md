# Changelog

All notable changes are listed here. Versions follow [Semantic Versioning](https://semver.org/).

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
