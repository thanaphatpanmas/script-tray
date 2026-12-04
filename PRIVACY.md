# Privacy

Script Tray runs entirely on your computer.

- **No telemetry, analytics, accounts or network access.**
- **What it runs:** `node` with `scripts\windows\launchers.js` from the scripts folder you choose, to list the entries and to run the one you click. What those scripts do is up to them.
- **Files Script Tray keeps:** `%APPDATA%\Script Tray\settings.ini` (your settings) and `%APPDATA%\Script Tray\crash.log` (written only after an unexpected error, kept under 256 KB, never sent anywhere; it contains file paths from your PC).
- **Registry:** a `Script Tray` value under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`, only while **Start when Windows starts** is on. The installer also adds the app's **Installed apps** entry under `HKEY_LOCAL_MACHINE`, removed when you uninstall.
- **Installed files:** `C:\Program Files\Script Tray` (the app and its uninstaller) and a Start menu shortcut, only if you use the installer.
