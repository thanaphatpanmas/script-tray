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

        new[] { "tray.scripts", "Script Runner", "Script Runner" },
        new[] { "tray.projects", "Project Launcher", "Project Launcher" },

        new[] { "menu.loading", "Loading…", "กำลังโหลด…" },
        new[] { "menu.empty", "Nothing to run", "ไม่มีรายการให้รัน" },
        new[] { "menu.open", "Open Script Tray", "เปิด Script Tray" },
        new[] { "menu.settings", "Settings…", "ตั้งค่า…" },
        new[] { "menu.exit", "Exit", "ออก" },

        new[] { "notify.error", "Something went wrong", "เกิดข้อผิดพลาด" },
        new[] { "notify.stillRunning", "Script Tray is still running. Click an icon in the notification area to run something; right-click it to open this window again.", "Script Tray ยังทำงานอยู่ คลิกไอคอนที่ทาสก์บาร์เพื่อรันสคริปต์ คลิกขวาเพื่อเปิดหน้าต่างนี้อีกครั้ง" },
        new[] { "crash.recovered", "Something unexpected went wrong: {0}\n\nScript Tray will keep running. Details were saved to:\n{1}", "เกิดข้อผิดพลาดที่ไม่คาดคิด: {0}\n\nScript Tray ยังทำงานต่อได้ รายละเอียดถูกบันทึกไว้ที่:\n{1}" },
        new[] { "crash.fatal", "Script Tray has to close: {0}\n\nDetails were saved to:\n{1}", "Script Tray ต้องปิดตัวลง: {0}\n\nรายละเอียดถูกบันทึกไว้ที่:\n{1}" },

        new[] { "launcher.notFound", "No scripts\\windows\\launchers.js in {0}. Choose your scripts folder in Settings.", "ไม่พบ scripts\\windows\\launchers.js ใน {0} เลือกโฟลเดอร์ scripts ได้ในหน้าตั้งค่า" },
        new[] { "launcher.noNode", "Node.js isn't installed, or node isn't on PATH.", "ยังไม่ได้ติดตั้ง Node.js หรือไม่มี node ใน PATH" },
        new[] { "launcher.failed", "The launcher stopped with an error.", "ตัวรันหยุดทำงานเพราะเกิดข้อผิดพลาด" },

        new[] { "home.scripts", "Scripts", "สคริปต์" },
        new[] { "home.scriptsHint", "The entries in script-runner\\menu.txt. Click one to run it in Windows Terminal.", "รายการใน script-runner\\menu.txt คลิกเพื่อรันใน Windows Terminal" },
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
        new[] { "settings.scriptsFolder", "Scripts folder", "โฟลเดอร์ scripts" },
        new[] { "settings.browse", "Browse…", "เลือก…" },
        new[] { "settings.browseDescription", "Choose the folder of your scripts repository", "เลือกโฟลเดอร์ของ repository scripts" },
        new[] { "settings.language", "Language", "ภาษา" },
        new[] { "settings.theme", "App theme", "ธีมของแอป" },
        new[] { "settings.themeHint", "Light or dark, or the same as Windows", "สว่างหรือมืด หรือตาม Windows" },
        new[] { "settings.themeSystem", "Use system setting", "ตามการตั้งค่าระบบ" },
        new[] { "settings.themeLight", "Light", "สว่าง" },
        new[] { "settings.themeDark", "Dark", "มืด" },
        new[] { "settings.startup", "Start when Windows starts", "เปิดพร้อม Windows" },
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
