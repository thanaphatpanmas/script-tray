# Script Tray

Run your scripts and project commands from the Windows notification area.

**[⬇ Download the latest release](https://github.com/thanaphatpanmas/script-tray/releases/latest)** · [Get started](#get-started) · [Connect a scripts repo](#connect-an-existing-scripts-repository) · [ภาษาไทย](#ภาษาไทย)

![Script Tray saved scripts and the command picker with two project commands selected to run together.](docs/preview.png)

![The terminal and rocket icons in the Windows notification area open Script Tray's script and project pickers.](docs/quick-use.png)

| Tray menu | Use it to |
| --- | --- |
| **Scripts** | Run saved PowerShell (`.ps1`) and batch (`.cmd`, `.bat`) scripts. |
| **Projects** | Run saved Command Prompt commands in a project folder and pick several commands to run together. |

## Get started

1. Download the **installer** (`ScriptTray-Setup-<version>.exe`) for a Start menu shortcut and in-app upgrades, or run the **portable** `ScriptTray.exe` directly.
2. In **Scripts**, choose **Run an example** to see the Windows version in a terminal. Choose **Add script…** to save a script you already have.
3. In **Projects**, choose **Add project…**, select a folder and open the new project. Add the commands you use in that folder, such as `npm run dev` or `dotnet test`.
4. Click a tray icon to pick what to run. Right-click either icon to reopen Script Tray, check for updates or exit.

The app requires 64-bit Windows 10 version 1703 or later, or Windows 11. Saved entries run in Windows Terminal when its app execution alias is available, or in a Windows console. Each command needs whatever tools it calls. The app and the example run without Node.js.

The installer is unsigned. You can compare its SHA-256 with `SHA256SUMS.txt` on the release page.

```powershell
Get-FileHash .\ScriptTray-Setup-2.0.0.exe -Algorithm SHA256
```

### Connect an existing scripts repository

In **Settings → Existing scripts repository**, select a checkout containing `scripts\windows\launchers.js`. With Node.js on `PATH`, the tray and Home read `script-runner\menu.txt` and the projects' `commands.txt` through that launcher. A previously saved connection carries over. Choose **Disconnect** to return to the entries saved in Script Tray.

Open **Settings → Scripts folder guide → Read guide…** for offline instructions. The [scripts folder guide](docs/scripts-folder.md) is also available here with examples of both list formats.

## Build and test

```powershell
.\build.ps1          # build the portable exe with the C# compiler included in Windows
.\build.ps1 -Test    # run the self-tests (requires Node.js on PATH)
```

See [Releasing](RELEASING.md) for the installer build and release process, [Architecture](ARCHITECTURE.md) for the app structure and [Privacy](PRIVACY.md) for what it stores. Released under the [MIT License](LICENSE).

## ภาษาไทย

Script Tray ใช้รันสคริปต์และคำสั่งโปรเจกต์จากไอคอนสองตัวในถาดระบบ Windows

**[ดาวน์โหลดรุ่นล่าสุด](https://github.com/thanaphatpanmas/script-tray/releases/latest)**

1. เปิดตัวติดตั้ง `ScriptTray-Setup-<version>.exe` หรือเปิด `ScriptTray.exe` แบบ portable ได้เลย
2. หน้า **สคริปต์** กด **ลองรันตัวอย่าง** เพื่อดูเวอร์ชัน Windows ในเทอร์มินัล หรือกด **เพิ่มสคริปต์…** เพื่อเลือกไฟล์ `.ps1`, `.cmd` หรือ `.bat`
3. หน้า **โปรเจกต์** กด **เพิ่มโปรเจกต์…** เลือกโฟลเดอร์ แล้วเปิดโปรเจกต์เพื่อเพิ่มคำสั่ง Command Prompt ที่ใช้ประจำ
4. คลิกไอคอนถาดระบบเพื่อเลือกรายการที่จะรัน คลิกขวาเพื่อเปิดหน้าหลัก ตรวจหาอัปเดต หรือออกจากแอป

ใช้ได้บน Windows 10 เวอร์ชัน 1703 ขึ้นไป หรือ Windows 11 แบบ 64 บิต ตัวแอปและตัวอย่างใช้ได้โดยไม่ต้องติดตั้ง Node.js หากเคยใช้ repository `scripts` ให้เชื่อมโฟลเดอร์ได้ใน **ตั้งค่า → Repository scripts เดิม** โหมดนี้ใช้ Node.js บน `PATH` และสลับกลับมาที่รายการของแอปได้ด้วย **ยกเลิกการเชื่อมต่อ**

อ่าน [คู่มือสร้างโฟลเดอร์สคริปต์](docs/scripts-folder.md) ได้ที่นี่ หรือเปิดในแอปแบบออฟไลน์จาก **ตั้งค่า → คู่มือโฟลเดอร์สคริปต์ → เปิดอ่านคู่มือ…**

ตัวติดตั้งยังไม่มีลายเซ็นดิจิทัล ค่า SHA-256 สำหรับตรวจไฟล์อยู่ใน `SHA256SUMS.txt` ที่หน้าดาวน์โหลด
