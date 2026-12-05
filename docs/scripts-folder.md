# สร้างโฟลเดอร์สคริปต์สำหรับ Script Tray

> **Last updated:** 2026-12-05

## ใช้โฟลเดอร์ของตัวเองผ่านหน้าแอป

1. สร้างโฟลเดอร์ที่เก็บสคริปต์ได้ตามสะดวก เช่น `C:\Work\My Scripts`
2. ใน Notepad สร้างไฟล์ `hello.cmd` ด้วยเนื้อหาด้านล่าง ตอนบันทึกเลือก **All files** เพื่อให้ไฟล์ลงท้ายด้วย `.cmd`
3. เปิด Script Tray → **Scripts → Add script…** เลือกไฟล์ ตั้งชื่อที่จะแสดง แล้วกด **Save** ลองกด **Run** หรือเลือกรายการจากไอคอน Script Runner
4. สำหรับคำสั่งประจำโปรเจกต์ ไปที่ **Projects → Add project…** เลือกโฟลเดอร์งานจริง เปิดโปรเจกต์ แล้วใช้ **Add command…** ลองใส่ `dir /b` คำสั่งจะเริ่มในโฟลเดอร์ที่เลือก

```bat
@echo off
echo Script Tray is ready.
ver
```

ใช้ไฟล์ `.ps1`, `.cmd` หรือ `.bat` ได้ตามถนัด โหมดนี้ใช้โฟลเดอร์ชื่ออะไรก็ได้ และจัดการรายการจากหน้าแอปได้โดยไม่ต้องติดตั้ง Node.js

## ใช้โหมด Existing scripts repository

โหมดนี้เหมาะกับคนที่ต้องการเก็บรายการเป็นไฟล์ข้อความใน repository ต้องมี Node.js บน `PATH` และไฟล์ `launchers.js` กับ `terminal-result.js` จากชุด Windows ของ repository `scripts` เดิม ตัวติดตั้ง Script Tray มีโหมดเพิ่มรายการผ่านหน้าแอปให้ใช้ทันที ถ้ามีไฟล์ launcher ทั้งคู่แล้ว ให้จัดโฟลเดอร์ใหม่แบบนี้

```text
My Scripts/
├── script-runner/
│   └── menu.txt
├── project-launcher/
│   └── example/
│       └── commands.txt
└── scripts/
    └── windows/
        ├── launchers.js
        ├── terminal-result.js
        └── hello.bat
```

### เพิ่มสคริปต์ใน Script Runner

วางตัวอย่าง `hello.cmd` จากด้านบนใน `scripts\windows\hello.bat` แล้วบันทึก `script-runner\menu.txt` เป็น UTF-8 แบบไม่มี BOM

```ini
# ชื่อที่แสดง=ชื่อไฟล์ .bat โดยไม่ใส่นามสกุล
Hello Windows=hello
Hello and close=hello;close-on-success
```

ชื่อไฟล์ใช้ตัวพิมพ์เล็กภาษาอังกฤษ ตัวเลข และขีดกลาง โดยขึ้นต้นด้วยตัวอักษรหรือตัวเลข ตัว launcher จะแสดงรายการเมื่อเจอไฟล์ `.bat` ที่ชื่อสอดคล้องกัน ค่าเริ่มต้นรอให้กด Enter เพื่อปิด ส่วน `;close-on-success` ปิดเมื่อรันสำเร็จ

### เพิ่มโปรเจกต์และคำสั่ง

สร้าง `project-launcher\example\commands.txt` เป็น UTF-8 แบบไม่มี BOM โฟลเดอร์ `example` เป็นชื่อโปรเจกต์ที่แสดงในแอป เขียนหนึ่งคำสั่งต่อบรรทัดในรูป `ชื่อคำสั่ง=คำสั่ง Command Prompt`

```ini
# คำสั่งเริ่มจากโฟลเดอร์ My Scripts
Show Windows version=ver
List example files=cd /d "project-launcher\example" && dir /b
```

โหมด repository เริ่มคำสั่งจากราก `My Scripts` ใช้ `cd /d "C:\Work\Example Project" && คำสั่งของคุณ` เมื่อต้องการรันจากโฟลเดอร์โปรเจกต์จริง ใช้ชื่อรายการไม่ซ้ำในไฟล์เดียวกัน และเขียน `=` ติดกับชื่อและค่าเพื่อป้องกันช่องว่างกลายเป็นส่วนหนึ่งของชื่อหรือไฟล์

### ทดสอบและเชื่อมกับแอป

เปิด PowerShell ที่โฟลเดอร์ `My Scripts` แล้วลองอ่านรายการก่อน

```powershell
node --version
node .\scripts\windows\launchers.js script-runner --list
node .\scripts\windows\launchers.js project-launcher --list-projects
node .\scripts\windows\launchers.js project-launcher --list-commands example
```

จากนั้นเปิด **Settings → Existing scripts repository → Browse…** แล้วเลือก **My Scripts** ซึ่งเป็นรากของโฟลเดอร์ในตัวอย่าง พอเชื่อมแล้วปุ่มจะเป็น **Disconnect** สำหรับกลับไปใช้รายการที่บันทึกในตัวแอป

## English quick reference

For the default mode, save a `.ps1`, `.cmd` or `.bat` in any folder, then choose **Scripts → Add script…**. Add a project folder and its Command Prompt commands under **Projects**. The batch example and directory tree above work with English labels.

To use **Existing scripts repository**, first obtain both Windows launcher files from a compatible `scripts` checkout. Set up the tree above and save both list files as UTF-8 without a BOM. Script Runner uses `label=batch-id`. Project Launcher uses `label=command` in each project's `commands.txt`. Commands in repository mode start at the repository root. Run the four PowerShell checks above, then choose the root folder in Settings.
