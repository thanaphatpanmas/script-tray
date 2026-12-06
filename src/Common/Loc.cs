using System.Collections.Generic;
using System.Linq;

// One row per string holding both languages, so a translation can never be missing for just one of them.
static class Loc
{
    static readonly string[][] Entries =
    {
        // key, English, Thai
        new[] { "common.on", "On", "เปิด" },
        new[] { "common.off", "Off", "ปิด" },

        new[] { "local.addScript", "Add script…", "เพิ่มสคริปต์…" },
        new[] { "local.addProject", "Add project…", "เพิ่มโปรเจกต์…" },
        new[] { "local.addCommand", "Add command…", "เพิ่มคำสั่ง…" },
        new[] { "local.demo", "Run an example", "ลองรันตัวอย่าง" },
        new[] { "local.search", "Search by the start of the name", "ค้นหาจากส่วนต้นของชื่อ" },
        new[] { "local.firstPage", "First page", "หน้าแรก" },
        new[] { "local.nextPage", "Next page", "หน้าถัดไป" },
        new[] { "local.seeAll", "See All…", "ดูทั้งหมด…" },
        new[] { "local.name", "Display name", "ชื่อที่แสดง" },
        new[] { "local.file", "Script file", "ไฟล์สคริปต์" },
        new[] { "local.fileFilter", "Scripts (*.ps1;*.cmd;*.bat)|*.ps1;*.cmd;*.bat", "สคริปต์ (*.ps1;*.cmd;*.bat)|*.ps1;*.cmd;*.bat" },
        new[] { "local.arguments", "Arguments (optional)", "อาร์กิวเมนต์ (ไม่บังคับ)" },
        new[] { "local.workingFolder", "Working folder (defaults to the script’s folder)", "โฟลเดอร์ทำงาน (ค่าเริ่มต้นคือโฟลเดอร์ของสคริปต์)" },
        new[] { "local.projectFolder", "Project folder", "โฟลเดอร์โปรเจกต์" },
        new[] { "local.command", "Command", "คำสั่ง" },
        new[] { "local.commandHint", "Enter a Command Prompt command, such as npm run dev.", "ป้อนคำสั่งสำหรับ Command Prompt เช่น npm run dev" },
        new[] { "local.save", "Save", "บันทึก" },
        new[] { "local.edit", "Edit", "แก้ไข" },
        new[] { "local.editEntry", "Edit {0}", "แก้ไข {0}" },
        new[] { "local.openProject", "Open", "เปิด" },
        new[] { "local.openEntry", "Open {0}", "เปิด {0}" },
        new[] { "local.runEntry", "Run {0}", "รัน {0}" },
        new[] { "local.delete", "Delete", "ลบ" },
        new[] { "local.deleteEntry", "Remove this entry from Script Tray?", "ลบรายการนี้ออกจาก Script Tray หรือไม่" },
        new[] { "local.deleteProject", "Remove this project and its saved commands from Script Tray?", "ลบโปรเจกต์นี้และคำสั่งที่บันทึกไว้ออกจาก Script Tray หรือไม่" },
        new[] { "local.nameRequired", "Enter a display name.", "ป้อนชื่อที่จะแสดง" },
        new[] { "local.commandRequired", "Enter a single-line command.", "ป้อนคำสั่งหนึ่งบรรทัด" },
        new[] { "local.invalidArguments", "Enter arguments on a single line.", "ป้อนอาร์กิวเมนต์ในบรรทัดเดียว" },
        new[] { "local.scriptRequired", "Choose an existing .ps1, .cmd or .bat file.", "เลือกไฟล์ .ps1, .cmd หรือ .bat ที่มีอยู่" },
        new[] { "local.folderRequired", "Choose an existing folder on a drive.", "เลือกโฟลเดอร์ที่มีอยู่บนไดรฟ์" },
        new[] { "local.entryMissing", "This entry no longer exists. Open the list again.", "รายการนี้ไม่มีอยู่แล้ว เปิดรายการอีกครั้ง" },
        new[] { "local.storeError", "Script Tray couldn’t open the folder for saved entries.", "Script Tray เปิดโฟลเดอร์เก็บรายการไม่ได้" },
        new[] { "local.databaseError", "Script Tray couldn’t access your saved entries (SQLite error {0}).", "Script Tray เข้าถึงรายการที่บันทึกไว้ไม่ได้ (ข้อผิดพลาด SQLite {0})" },
        new[] { "local.startError", "Script Tray couldn’t start the terminal.", "Script Tray เปิดเทอร์มินัลไม่ได้" },
        new[] { "local.usingLocal", "Using entries saved in Script Tray.", "กำลังใช้รายการที่บันทึกใน Script Tray" },
        new[] { "local.disconnect", "Disconnect", "ยกเลิกการเชื่อมต่อ" },

        new[] { "tray.scripts", "Script Runner", "Script Runner" },
        new[] { "tray.projects", "Project Launcher", "Project Launcher" },

        new[] { "menu.loading", "Loading…", "กำลังโหลด…" },
        new[] { "menu.empty", "Nothing to run", "ไม่มีรายการให้รัน" },
        new[] { "menu.open", "Open Script Tray", "เปิด Script Tray" },
        new[] { "menu.settings", "Settings…", "ตั้งค่า…" },
        new[] { "menu.checkUpdates", "Check for Updates", "ตรวจหาอัปเดต" },
        new[] { "menu.exit", "Exit", "ออก" },

        new[] { "update.failed", "Update failed", "อัปเดตไม่สำเร็จ" },
        new[] { "update.upToDate", "You have the latest version ({0}).", "คุณใช้เวอร์ชันล่าสุดอยู่แล้ว ({0})" },
        new[] { "update.unavailable", "The release is unavailable on GitHub.", "ยังเข้าถึงรุ่นเผยแพร่บน GitHub ไม่ได้" },
        new[] { "update.available", "Version {0} is available (you have {1}).\n\nOpen the download page?", "มีเวอร์ชัน {0} แล้ว (เครื่องนี้ใช้ {1})\n\nเปิดหน้าดาวน์โหลดหรือไม่?" },
        new[] { "update.availableInstall", "Version {0} is available (you have {1}).\n\nInstall it now? Script Tray will close, update and start again.", "มีเวอร์ชัน {0} แล้ว (เครื่องนี้ใช้ {1})\n\nติดตั้งเลยไหม? Script Tray จะปิด อัปเดต แล้วเปิดขึ้นมาใหม่" },
        new[] { "update.downloading", "Downloading version {0}…", "กำลังดาวน์โหลดเวอร์ชัน {0}…" },
        new[] { "update.cancelled", "The update was cancelled. Script Tray is still running.", "ยกเลิกการอัปเดตแล้ว Script Tray ยังทำงานอยู่" },
        new[] { "update.noChecksum", "The installer’s checksum is missing from the release.", "ไฟล์ release ไม่มีค่า checksum ของตัวติดตั้ง" },
        new[] { "update.badChecksum", "The installer didn’t match the release checksum.", "ตัวติดตั้งไม่ตรงกับค่า checksum ของรุ่นเผยแพร่" },
        new[] { "update.invalidDownload", "The installer download was invalid.", "ไฟล์ตัวติดตั้งที่ดาวน์โหลดไม่ถูกต้อง" },

        new[] { "notify.error", "Something went wrong", "เกิดข้อผิดพลาด" },
        new[] { "notify.stillRunning", "Script Tray is still running. Click an icon in the notification area to run something; right-click it to open this window again.", "Script Tray ยังทำงานอยู่ คลิกไอคอนที่ทาสก์บาร์เพื่อรันสคริปต์ คลิกขวาเพื่อเปิดหน้าต่างนี้อีกครั้ง" },
        new[] { "crash.recovered", "Something unexpected went wrong: {0}\n\nScript Tray will keep running. Details were saved to:\n{1}", "เกิดข้อผิดพลาดที่ไม่คาดคิด: {0}\n\nScript Tray ยังทำงานต่อได้ รายละเอียดถูกบันทึกไว้ที่:\n{1}" },
        new[] { "crash.fatal", "Script Tray has to close: {0}\n\nDetails were saved to:\n{1}", "Script Tray ต้องปิดตัวลง: {0}\n\nรายละเอียดถูกบันทึกไว้ที่:\n{1}" },

        new[] { "launcher.notFound", "No scripts\\windows\\launchers.js in {0}. Choose your scripts folder in Settings.", "ไม่พบ scripts\\windows\\launchers.js ใน {0} เลือกโฟลเดอร์ scripts ได้ในหน้าตั้งค่า" },
        new[] { "launcher.noNode", "Node.js isn't installed, or node isn't on PATH.", "ยังไม่ได้ติดตั้ง Node.js หรือไม่มี node ใน PATH" },
        new[] { "launcher.failed", "The launcher stopped with an error.", "ตัวรันหยุดทำงานเพราะเกิดข้อผิดพลาด" },
        new[] { "launcher.listTooLarge", "This repository list exceeds {0} entries or {1:N0} characters. Use saved entries for larger lists.", "รายการจากคลังเกิน {0} รายการหรือ {1:N0} อักขระ หากมีรายการมากกว่านี้ให้ใช้รายการที่บันทึกในแอป" },

        new[] { "home.scripts", "Scripts", "สคริปต์" },
        new[] { "home.scriptsHint", "Click a script to run it. Use its shield switch to require administrator approval.", "คลิกสคริปต์เพื่อรัน ใช้สวิตช์รูปโล่ของแต่ละสคริปต์เพื่อให้ Windows ขออนุมัติสิทธิ์ผู้ดูแลระบบ" },
        new[] { "home.scriptAdmin", "Run {0} as administrator", "เรียกใช้ {0} ในฐานะผู้ดูแลระบบ" },
        new[] { "home.allScriptsAdmin", "Run all scripts as administrator", "เรียกใช้สคริปต์ทั้งหมดในฐานะผู้ดูแลระบบ" },
        new[] { "home.allScriptsAdminHint", "Windows asks for approval before running any script.", "Windows จะขออนุมัติสิทธิ์ก่อนรันสคริปต์ทุกตัว" },
        new[] { "local.adminScriptsEnabled", "Administrator rights are enabled for all scripts.", "เปิดสิทธิ์ผู้ดูแลระบบสำหรับสคริปต์ทั้งหมดอยู่แล้ว" },
        new[] { "local.adminProjectEnabled", "Administrator rights are enabled for this project.", "เปิดสิทธิ์ผู้ดูแลระบบสำหรับโปรเจกต์นี้อยู่แล้ว" },
        new[] { "local.adminCommandHint", "Windows asks for approval before running this command.", "Windows จะขออนุมัติสิทธิ์ก่อนรันคำสั่งนี้" },
        new[] { "home.projectAdminHint", "Windows asks for approval before running commands in this project.", "Windows จะขออนุมัติสิทธิ์ผู้ดูแลระบบก่อนรันคำสั่งในโปรเจกต์นี้" },
        new[] { "home.projects", "Projects", "โปรเจกต์" },
        new[] { "home.projectsHint", "The folders in project-launcher that have a commands.txt. Open one to see its commands.", "โฟลเดอร์ใน project-launcher ที่มี commands.txt เปิดเพื่อดูคำสั่งของโปรเจกต์นั้น" },
        new[] { "home.projectHint", "The commands in project-launcher\\{0}\\commands.txt. Click one to run it in Windows Terminal.", "คำสั่งใน project-launcher\\{0}\\commands.txt คลิกเพื่อรันใน Windows Terminal" },
        new[] { "home.allProjects", "All projects", "โปรเจกต์ทั้งหมด" },
        new[] { "home.searchScripts", "Search scripts", "ค้นหาสคริปต์" },
        new[] { "home.searchProjects", "Search projects", "ค้นหาโปรเจกต์" },
        new[] { "home.searchCommands", "Search commands", "ค้นหาคำสั่ง" },
        new[] { "home.noMatches", "Nothing matches “{0}”.", "ไม่พบรายการที่ตรงกับ “{0}”" },
        new[] { "home.loading", "Loading…", "กำลังโหลด…" },
        new[] { "picker.selectScript", "Select a script to run", "เลือกสคริปต์ที่จะรัน" },
        new[] { "picker.selectProject", "Select a project", "เลือกโปรเจกต์" },
        new[] { "picker.selectCommands", "Select commands to run", "เลือกคำสั่งที่จะรัน" },
        new[] { "picker.search", "Search", "ค้นหา" },
        new[] { "picker.run", "Run", "รัน" },
        new[] { "picker.runCount", "Run {0}", "รัน {0} คำสั่ง" },
        new[] { "picker.cancel", "Cancel", "ยกเลิก" },
        new[] { "picker.back", "Back", "ย้อนกลับ" },
        new[] { "picker.close", "Close", "ปิด" },
        new[] { "home.empty", "Nothing to run yet.", "ยังไม่มีรายการให้รัน" },

        new[] { "settings.title", "Settings", "ตั้งค่า" },
        new[] { "settings.tab.general", "General", "ทั่วไป" },
        new[] { "settings.scriptsFolder", "Existing scripts repository", "Repository scripts เดิม" },
        new[] { "settings.scriptsGuide", "Scripts folder guide", "คู่มือโฟลเดอร์สคริปต์" },
        new[] { "settings.readScriptsGuide", "Read guide…", "เปิดอ่านคู่มือ…" },
        new[] { "settings.browse", "Browse…", "เลือก…" },
        new[] { "settings.browseDescription", "Choose the folder of your scripts repository", "เลือกโฟลเดอร์ของ repository scripts" },
        new[] { "settings.language", "Language", "ภาษา" },
        new[] { "settings.theme", "App theme", "ธีมของแอป" },
        new[] { "settings.themeHint", "Light or dark, or the same as Windows", "สว่างหรือมืด หรือตาม Windows" },
        new[] { "settings.themeSystem", "Use system setting", "ตามการตั้งค่าระบบ" },
        new[] { "settings.themeLight", "Light", "สว่าง" },
        new[] { "settings.themeDark", "Dark", "มืด" },
        new[] { "settings.startup", "Start when Windows starts", "เปิดพร้อม Windows" },
        new[] { "settings.runAsAdmin", "Run as administrator", "เรียกใช้ในฐานะผู้ดูแลระบบ" },
        new[] { "settings.runAsAdminHint", "Restart with administrator rights. Windows asks for approval.", "เริ่มแอปใหม่ด้วยสิทธิ์ผู้ดูแลระบบ โดย Windows จะขอการยืนยัน" },
        new[] { "settings.commandShell", "Command shell", "เชลล์สำหรับรันคำสั่ง" },
        new[] { "settings.commandShellHint", "Shell for scripts and project commands.", "เชลล์สำหรับเปิดสคริปต์และรันคำสั่งโปรเจกต์" },
        new[] { "settings.shellPowerShell", "Windows PowerShell", "Windows PowerShell" },
        new[] { "settings.shellCommandPrompt", "Command Prompt (CMD)", "Command Prompt (CMD)" },
        new[] { "local.adminHint", "Windows asks for approval before this script runs.", "Windows จะขอการยืนยันก่อนรันสคริปต์นี้" },
        new[] { "local.adminAppEnabled", "Administrator rights are already enabled for Script Tray.", "เปิดสิทธิ์ผู้ดูแลระบบให้ Script Tray ทั้งแอปอยู่แล้ว" },
        new[] { "notify.adminOffNextStart", "This setting takes effect the next time the app starts.", "การตั้งค่านี้จะมีผลเมื่อเปิดแอปครั้งถัดไป" },
        new[] { "settings.tab.trayIcons", "Tray icons", "ไอคอนที่ทาสก์บาร์" },
        new[] { "settings.leftClick", "When an icon is clicked", "เมื่อคลิกไอคอน" },
        new[] { "settings.leftClickHint", "Right-click always shows Open, Settings and Exit", "คลิกขวาจะแสดง เปิด, ตั้งค่า และออก เสมอ" },
        new[] { "settings.leftClickDialog", "Window in the centre of the screen", "หน้าต่างกลางหน้าจอ" },
        new[] { "settings.leftClickMenu", "Menu where you click", "เมนูตรงจุดที่คลิก" },
        new[] { "settings.scriptsIcon", "Script Runner icon", "ไอคอน Script Runner" },
        new[] { "settings.projectsIcon", "Project Launcher icon", "ไอคอน Project Launcher" },
        new[] { "settings.about", "About", "เกี่ยวกับ" },
        new[] { "settings.aboutDescription", "For personal use. Runs your scripts through Node.js; no network access, no telemetry.", "สำหรับใช้เอง รันสคริปต์ผ่าน Node.js ไม่ใช้อินเทอร์เน็ตและไม่เก็บข้อมูลการใช้งาน" }
    };

    static readonly Dictionary<string, string[]> EntriesByKey = Entries.ToDictionary(entry => entry[0]);

    public static string Language { get; set; }

    public static IEnumerable<string> Keys { get { return EntriesByKey.Keys; } }

    // An unknown key is returned as-is so a typo is visible on screen instead of crashing.
    public static string T(string key)
    {
        string[] entry;
        if (!EntriesByKey.TryGetValue(key, out entry)) return key;
        return Language == "th" ? entry[2] : entry[1];
    }
}
