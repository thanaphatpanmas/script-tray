# Overview

> **Last updated:** 2026-12-06

สรุปสั้นๆ สำหรับคนอ่านว่า [AGENTS.md](../AGENTS.md) และ [ARCHITECTURE.md](../ARCHITECTURE.md) ของ Script Tray เขียนเรื่องอะไรไว้บ้าง

ไฟล์นี้ไม่ใช่ source of truth และไม่ได้คัดลอกกฎมา ดูรายละเอียดที่เอกสารต้นทาง และถ้าขัดกันให้ยึดเอกสารต้นทาง

## [AGENTS.md](../AGENTS.md) — วิธีทำงานของ agent

- แอป WinForms ใช้ C# 5 และคอมไพล์ด้วย `csc.exe` ของ Windows แจกตัวติดตั้งและตัว portable ผ่าน GitHub Releases ใช้หน้าตาและตัวควบคุมจาก Snapshot โดยอยู่นอก shared-code check
- ตารางว่าเอกสารไหนเป็นเจ้าของหัวข้อไหน `DESIGN.md` คัดลอกมาจาก Snapshot และต้องแก้ที่ต้นทางก่อน
- วิธีแก้เอกสาร: เลือกเอกสารเจ้าของ, ถามก่อนเพิ่มหรือเปลี่ยนกฎ, วันที่ `Last updated`, อัปเดตไฟล์นี้และผังไฟล์ไปพร้อมกัน
- สิ่งที่ต้องอ่านก่อนแก้โค้ด: ไฟล์ `Ui/` ที่มาจาก Snapshot, UI ตาม `DESIGN.md`, เมนู tray, การอ่านและรันรายการผ่าน `launchers.js`, สิ่งที่แอปเขียนหรือเปิด และ `PRIVACY.md`
- คำสั่ง build, test (ต้องมี Node.js) และสร้าง installer รวมถึงสิ่งที่ต้องตรวจก่อนจบงาน
- เมื่อแก้เรื่องความเร็วหรือ RAM ให้วัดงานเดิมก่อนและหลัง และแยกผลตอนว่างจากตอนใช้งาน

## [ARCHITECTURE.md](../ARCHITECTURE.md) — โครงสร้างของแอป

- [Features](../ARCHITECTURE.md#features-and-defaults) หน้า Scripts และ Projects เพิ่ม แก้ และรันรายการที่บันทึกในแอปได้ หน้า Settings เชื่อม repository เดิมและตรวจหาอัปเดตได้
- [Notification area](../ARCHITECTURE.md#notification-area) คลิกซ้ายเปิดหน้าต่างเลือกหรือเมนูรายการ คลิกขวาเปิดเมนูแอปเพื่อเปิดหน้าหลัก ตั้งค่า ตรวจหาอัปเดต หรือออก
- [Data flow](../ARCHITECTURE.md#data-flow) Home กับถาดระบบอ่านรายการจาก SQLite และรันผ่าน PowerShell หรือ Command Prompt เมื่อเชื่อม repository เดิมจะใช้ `node launchers.js`
- [Directory placement patterns](../ARCHITECTURE.md#directory-placement-patterns): ผังไฟล์ ทิศทาง dependency ที่วางไฟล์ใหม่ และไฟล์ที่คัดลอกมาจาก Snapshot ([README preview](preview.png), [quick interaction](quick-use.png))
- [คู่มือสร้างโฟลเดอร์สคริปต์](scripts-folder.md) มีตัวอย่างทั้งการเพิ่มรายการผ่านหน้าแอปและการจัด repository เดิม เปิดอ่านจากหน้า Settings ได้แบบออฟไลน์
- [Runtime footprint](../ARCHITECTURE.md#runtime-footprint) ฐานข้อมูล `entries.db` อยู่กับ `settings.ini` ใน AppData การกดตรวจอัปเดตติดต่อ GitHub และการติดตั้งอัปเดตดาวน์โหลดตัวติดตั้งไว้ในโฟลเดอร์ชั่วคราว ตั้งสิทธิ์ผู้ดูแลระบบได้ทั้งแอป สคริปต์ทั้งหมด รายสคริปต์ รายโปรเจกต์ และรายคำสั่ง Settings เลือกเชลล์สำหรับสคริปต์และคำสั่งโปรเจกต์ได้ โดยมี Windows PowerShell เป็นค่าเริ่มต้น
- [Uninstall](../ARCHITECTURE.md#uninstall): ถอนผ่าน Installed apps หรือลบเองสำหรับตัว portable
- [Decisions and limits](../ARCHITECTURE.md#decisions-and-limits) รายการในแอปค้นหาจากต้นชื่อและแบ่งหน้าละ 20 รายการ หน้าต่างเลือกติ๊กหลายคำสั่งได้ รูปแบบไฟล์ของ repository เดิมยังอ่านผ่าน Node.js
- [Performance](../ARCHITECTURE.md#performance) เมนู repository แสดงสถานะโหลดทันทีระหว่างรอ Node.js รายการใน SQLite แบ่งหน้า ส่วนรายการจาก repository จำกัด 200 รายการและ 65,536 อักขระต่อครั้ง
- [Testing](../ARCHITECTURE.md#testing) และ [Build](../ARCHITECTURE.md#build) ครอบคลุมการรันคำสั่ง ภาพหน้าจอของ dialog และรายการ dropdown ที่เปิดอยู่ รวมถึงวิธี build exe กับ installer
