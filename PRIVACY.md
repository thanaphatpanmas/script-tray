# Privacy

Script Tray keeps your entries on your computer.

- **Network.** Script Tray has no telemetry, analytics or accounts. It contacts GitHub when you click **Check for Updates**. If you choose to install an update, it downloads the installer and its SHA-256 file, then runs the verified installer. A portable copy opens the download page in your browser on request.
- **What it runs.** A local run starts Command Prompt or Windows PowerShell, with Windows Terminal when available. A connected scripts repository runs `node` with its `scripts\windows\launchers.js` to read and run entries. Scripts and commands can do whatever their own code permits.
- **Saved entries and settings.** `%APPDATA%\Script Tray\entries.db` holds the names, paths, arguments and commands you save. SQLite can write an `entries.db-journal` there during a change. The same folder contains `settings.ini` and, after an unexpected error, `crash.log`. The log can contain local file paths and is never sent anywhere.
- **Update files.** A downloaded installer is saved under `%TEMP%\Script Tray-Update\` in a folder specific to the download. An update also uses a temporary named Windows mutex while Setup starts.
- **Registry:** a `Script Tray` value under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`, only while **Start when Windows starts** is on. The installer also adds the app's **Installed apps** entry under `HKEY_LOCAL_MACHINE`, removed when you uninstall.
- **Installed files:** `C:\Program Files\Script Tray` (the app and its uninstaller) and a Start menu shortcut, only if you use the installer.
