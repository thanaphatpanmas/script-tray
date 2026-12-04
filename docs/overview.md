# Overview

> **Last updated:** 2026-12-04

สรุปสั้นๆ สำหรับคนอ่านว่า [AGENTS.md](../AGENTS.md) และ [ARCHITECTURE.md](../ARCHITECTURE.md) ของ Script Tray เขียนเรื่องอะไรไว้บ้าง

ไฟล์นี้ไม่ใช่ source of truth และไม่ได้คัดลอกกฎมา ดูรายละเอียดที่เอกสารต้นทาง และถ้าขัดกันให้ยึดเอกสารต้นทาง

## [AGENTS.md](../AGENTS.md) — วิธีทำงานของ agent

- ภาพรวมแอป (WinForms, C# 5, คอมไพล์ด้วย `csc.exe` ของ Windows) ใช้เองไม่ได้เผยแพร่ และคัดลอก base มาจาก Snapshot โดยไม่ได้อยู่ใน shared-code check
- ตารางว่าเอกสารไหนเป็นเจ้าของหัวข้อไหน `DESIGN.md` คัดลอกมาจาก Snapshot และต้องแก้ที่ต้นทางก่อน
- วิธีแก้เอกสาร: เลือกเอกสารเจ้าของ, ถามก่อนเพิ่มหรือเปลี่ยนกฎ, วันที่ `Last updated`, อัปเดตไฟล์นี้และผังไฟล์ไปพร้อมกัน
- สิ่งที่ต้องอ่านก่อนแก้โค้ด: ไฟล์ `Ui/` ที่มาจาก Snapshot, UI ตาม `DESIGN.md`, เมนู tray, การอ่านและรันรายการผ่าน `launchers.js`, สิ่งที่แอปเขียนหรือเปิด และ `PRIVACY.md`
- คำสั่ง build, test (ต้องมี Node.js) และสร้าง installer รวมถึงสิ่งที่ต้องตรวจก่อนจบงาน

## [ARCHITECTURE.md](../ARCHITECTURE.md) — โครงสร้างของแอป

- [Features](../ARCHITECTURE.md#features-and-defaults): เมนู Script Runner และ Project Launcher, หน้า Scripts, หน้า Projects ที่แสดงรายชื่อก่อนแล้วคลิกเข้าไปดูคำสั่ง, ช่องค้นหา, หน้า Settings (รวมการเลือกไอคอน) และการแสดงข้อผิดพลาด
- [Notification area](../ARCHITECTURE.md#notification-area): ไอคอน 2 ตัวในโปรเซสเดียว คลิกซ้ายเปิดหน้าต่างเลือกรายการกลางจอตามขั้นตอน Shortcuts (ค่าเริ่มต้น) หรือเมนูรายการ ตามที่ตั้งค่า (Snapshot และ Display Control ใช้แบบเดียวกันกับเนื้อหาของตัวเอง) คลิกขวาเปิดเมนูแอป Open, Settings, Exit ตาม DESIGN.md เมนูทั้งสองสร้างรายการใหม่ตาม scale ของจอที่เมาส์อยู่เมื่อ scale เปลี่ยนไป (`ThemedMenu.FitToScale`)
- [Data flow](../ARCHITECTURE.md#data-flow): tray และ Home เรียก `Launchers` ซึ่งรัน `node launchers.js` เพื่ออ่านรายการหรือเปิด terminal
- [Directory placement patterns](../ARCHITECTURE.md#directory-placement-patterns): ผังไฟล์ ทิศทาง dependency ที่วางไฟล์ใหม่ และไฟล์ที่คัดลอกมาจาก Snapshot
- [Runtime footprint](../ARCHITECTURE.md#runtime-footprint): `settings.ini`, `crash.log`, ไฟล์ที่ installer ลงใน Program Files, ค่า Run และรายการ Installed apps ใน registry, mutex/event และโปรเซส node
- [Uninstall](../ARCHITECTURE.md#uninstall): ถอนผ่าน Installed apps หรือลบเองสำหรับตัว portable
- [Decisions and limits](../ARCHITECTURE.md#decisions-and-limits): ให้ Node.js อ่านไฟล์รายการ, การ quote argument, เลือกหลายคำสั่งได้เฉพาะในหน้าต่างเลือก, หน้าต่างเลือกแยกจากหน้า Home, ไม่แบ่งหน้าแต่ใช้รายชื่อโปรเจกต์กับช่องค้นหาแทน, ไอคอน 2 ตัว และไม่เผยแพร่ (มี installer ที่สร้างในเครื่องเอง แต่ไม่มี update check)
- [Testing](../ARCHITECTURE.md#testing) และ [Build](../ARCHITECTURE.md#build): self-test ครอบคลุมอะไร (รวม launchers.js ปลอม) อะไรต้องลองด้วยมือ และคำสั่ง build ทั้ง exe และ installer
