# Script Tray

The Windows counterpart of the Script Runner and Project Launcher shortcuts on macOS: two icons in the notification area. Click one, pick an entry, and it runs in Windows Terminal. For personal use; it is not published. [ภาษาไทย](#ภาษาไทย)

- **Script Runner** (`>_` icon by default): the entries in `script-runner\menu.txt` of the [scripts](../scripts) repository
- **Project Launcher** (rocket icon by default): one sub-menu per project folder in `project-launcher\`, with that project's commands from `commands.txt`

The menus are read each time they open, so edits to `menu.txt` or `commands.txt` show up without a restart. Entries run through `scripts\windows\launchers.js`, the same entry point as `script-runner.bat` and `project-launcher.bat`, with the same close rules.

Right-click either icon and choose **Open Script Tray** (or start `ScriptTray.exe` again) for the Home window: your scripts, your projects (open one to see its commands), each with a search box, and Settings. It follows your Windows light/dark mode and accent colour. Closing it keeps the icons in the notification area.

| Where | How |
| --- | --- |
| Tray icon, left click | Opens a window in the centre of the screen with the same steps as the Mac shortcuts: **Script Runner** asks for a script and runs it; **Project Launcher** asks for a project, then for one or more commands (tick them, then **Run**). Type to search, ↑/↓ and Enter work too, and the × at the top right, **Cancel** or `Esc` closes it. Settings can switch it to a menu at the pointer |
| Tray icon, right click | **Open Script Tray**, **Settings…**, **Exit** |
| Project Launcher menu | Point at a project to see its commands; click one to run it |
| Home window | **Scripts**: a tile per script. **Projects**: a list of projects; click one for a tile per command, **All projects** goes back. Type in the search box at the top to filter. **Settings** |

**Settings:** scripts folder (default `%USERPROFILE%\Development\Projects\scripts`), language (English or Thai), App theme, Start when Windows starts, what a left click shows (the centred window or a menu), and the icon of each tray icon (prompt, rocket, folder, play, bolt or code).

If something can't be listed or run (no Node.js, the scripts folder moved, the launcher reported an error), the menu shows the reason greyed out, the Home page shows it in red, and a failed run shows a notification.

## Requirements

- Windows 10 version 1703 or later, or Windows 11 (64-bit)
- [Node.js](https://nodejs.org/) on `PATH`
- A checkout of the scripts repository

## Build and run

No SDK needed: the C# compiler that ships with Windows is enough.

```powershell
.\build.ps1          # builds ScriptTray.exe
.\build.ps1 -Test    # runs the self-tests
.\ScriptTray.exe     # runs it from here (portable)
```

To install it into `C:\Program Files\Script Tray` with a Start menu shortcut, build the installer with [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup`) and run it; it asks for administrator rights:

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\ScriptTray.iss
.\dist\ScriptTray-Setup-1.2.0.exe
```

The installer's **Automatically start Script Tray** option (or **Settings → Start when Windows starts**) brings the icons back after every sign-in. Windows 11 puts new icons in the hidden-icons flyout (`^`): drag them onto the taskbar, or turn them on under **Settings → Personalization → Taskbar → Other system tray icons**.

To remove it: **Settings → Apps → Installed apps → Script Tray → Uninstall**. For a portable copy, untick **Start when Windows starts**, choose **Exit** in a tray menu and delete `ScriptTray.exe`. Your settings stay in `%APPDATA%\Script Tray` until you delete it.

How the code is organised: [ARCHITECTURE.md](ARCHITECTURE.md). What it stores: [PRIVACY.md](PRIVACY.md).

---

## ภาษาไทย

Script Tray คือ Script Runner กับ Project Launcher ของ Shortcuts บน macOS ในเวอร์ชัน Windows เป็นไอคอน 2 ตัวที่มุมขวาล่างของทาสก์บาร์ คลิกไอคอนแล้วเลือกรายการ คำสั่งจะรันใน Windows Terminal โปรแกรมนี้ทำไว้ใช้เอง ไม่ได้เผยแพร่

- **Script Runner** (ไอคอน `>_` เป็นค่าเริ่มต้น): รายการใน `script-runner\menu.txt` ของ repository scripts
- **Project Launcher** (ไอคอนจรวดเป็นค่าเริ่มต้น): เมนูย่อยของแต่ละโปรเจกต์ในโฟลเดอร์ `project-launcher\` แสดงคำสั่งจาก `commands.txt` ของโปรเจกต์นั้น

เมนูอ่านไฟล์ใหม่ทุกครั้งที่เปิด แก้ `menu.txt` หรือ `commands.txt` แล้วไม่ต้องเปิดโปรแกรมใหม่ เมนูมีแค่รายการกับ **ออก** ถ้าจะเปิดหน้าต่างหลักให้เปิด `ScriptTray.exe` ซ้ำอีกครั้ง หน้าต่างหลักมีหน้าสคริปต์, หน้าโปรเจกต์ (แสดงรายชื่อโปรเจกต์ก่อน คลิกเข้าไปจึงเห็นคำสั่ง) ทั้งสองหน้ามีช่องค้นหาด้านบน และหน้าตั้งค่า (โฟลเดอร์ scripts, ภาษา, ธีม, เปิดพร้อม Windows, เลือกไอคอนของแต่ละตัวที่ทาสก์บาร์)

คลิกซ้ายที่ไอคอนจะเปิดหน้าต่างกลางหน้าจอ ขั้นตอนเหมือน Shortcuts บน Mac: Script Runner ให้เลือกสคริปต์แล้วรัน, Project Launcher ให้เลือกโปรเจกต์ แล้วติ๊กคำสั่งได้หลายอัน กด **รัน** ทุกขั้นตอนมีช่องค้นหา และปุ่ม × มุมขวาบนสำหรับปิด เปลี่ยนเป็นเมนูตรงจุดที่คลิกได้ใน **ตั้งค่า → เมื่อคลิกไอคอน** คลิกขวาเพื่อ **เปิด Script Tray**, **ตั้งค่า…** หรือ **ออก**

ต้องมี Node.js ใน `PATH` สร้างไฟล์ด้วย `.\build.ps1` แล้วเปิด `ScriptTray.exe` ได้เลย หรือสร้างตัวติดตั้งด้วย Inno Setup 6 (`ISCC installer\ScriptTray.iss`) แล้วเปิด `dist\ScriptTray-Setup-<เวอร์ชัน>.exe` เพื่อติดตั้งลง `C:\Program Files\Script Tray` พร้อมทางลัดใน Start menu ถ้าอยากให้เปิดเองทุกครั้งที่เข้าเครื่อง ให้ติ๊กตัวเลือกตอนติดตั้ง หรือเปิด **ตั้งค่า → เปิดพร้อม Windows** ถอนการติดตั้งได้ที่ **Settings → Apps → Installed apps**
