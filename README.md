# LangIndicator (TH / EN)

โปรแกรมขนาดจิ๋วสำหรับ Windows (~25 KB, ไฟล์ `.exe` เดี่ยวๆ ไม่ต้องติดตั้ง) ช่วยแก้ปัญหา **พิมพ์ผิดภาษาไทย/อังกฤษ** โดยจะเด้ง **ป้ายวงกลมโปร่งแสง** พร้อม **เสียงแยกภาษา** ทันทีเมื่อกดสลับภาษา หรือเมื่อกลับมากดคีย์บอร์ดหลังทิ้งเครื่องไว้เกิน 5 นาที

![LangIndicator Preview](screenshot.png)

---

## Visual & Sound เมื่อสลับภาษา ไทย ↔ อังกฤษ

| ภาษา | Visual (ภาพที่ขึ้นบนจอ) | Sound (เสียงแจ้งเตือน) | System Tray Icon |
| :--- | :--- | :--- | :--- |
| **English (`En`)** | วงกลม **สีน้ำเงิน** (`#186CFF`) ไม่มีเส้นขอบ ข้อความ **`En`** สีขาว ความทึบเริ่มต้น **42%** (Click-through ไม่บังงาน ไม่แย่งโฟกัส) | **Right Answer** — เสียงกระดิ่งใสๆ ไล่ขึ้นสูง 2 โน้ต (**E5 → B5**, พร้อมฮาร์โมนิก E6 เบาๆ) | วงกลมสีน้ำเงิน **`En`** |
| **ไทย (`Th`)** | วงกลม **สีเหลือง** (`#FFCC14`) ไม่มีเส้นขอบ ข้อความ **`Th`** สีเข้ม (`#201A00`) ความทึบเริ่มต้น **42%** (Click-through ไม่บังงาน ไม่แย่งโฟกัส) | **Wrong Answer** — เสียงทุ้มไล่ลงแบบบัซเซอร์เบาๆ 2 โน้ต (**A3 → E3**) | วงกลมสีเหลือง **`Th`** |

> **Animation:** เมื่อแสดงผล ป้ายจะค้างที่ความทึบที่เลือกไว้ประมาณ **0.95 วินาที** แล้วค่อยๆ Fade Out หายไปอย่างนุ่มนวลใน **0.55 วินาที**

> **Sound synthesis:** เสียงทั้งหมดถูกสังเคราะห์เป็น PCM WAV (44.1 kHz, 16-bit) ในหน่วยความจำขณะรัน จึง **ไม่ต้องมีไฟล์เสียง `.wav` แยก** ข้างโปรแกรม

---

## ฟีเจอร์หลัก

- **Idle Wake Alert (ค่าเริ่มต้น 5 นาที):** ทิ้งคีย์บอร์ด/เมาส์ไว้เกิน 5 นาที พอแตะคีย์บอร์ดครั้งแรก จะเด้งป้าย + เล่นเสียงบอกภาษาปัจจุบันทันที
- **Language Switch Alert:** เด้งป้าย + เล่นเสียงทุกครั้งที่กดสลับภาษา (`~`, `Alt+Shift`, `Win+Space`)
- **Click-Through & Non-Focus-Stealing:** เมาส์คลิกทะลุได้ และไม่ดึงโฟกัสออกจากโปรแกรมที่กำลังพิมพ์อยู่
- **Soft Click Sound When Typing En (ทางเลือก):** เปิด/ปิดโหมดเสียงติ๊กเบาๆ เฉพาะตอนพิมพ์ภาษาอังกฤษได้
- **ตั้งค่าผ่านคลิกขวาที่ System Tray ได้ครบ:**
  - `Show Label (En / Th)` — เปิด/ปิดป้าย
  - `Play Sound (En=Right, Th=Wrong)` — เปิด/ปิดเสียง
  - `Alert on Language Switch` / `Alert After Idle`
  - `Soft Click Sound When Typing En`
  - `Idle Time Threshold` — `10s (Test)`, `1`, `3`, `5`, `10`, `15` นาที
  - `Label Position` — `Bottom Center`, `Screen Center`, `Near Mouse Cursor`
  - `Label Opacity` — `25%`, `42% (Default)`, `60%`, `85%`
  - `Test Alert` — กดลองดู/ฟัง `En` และ `Th` ได้ทันที
  - `Start with Windows` — เปิดอัตโนมัติพร้อม Windows
- **ดับเบิลคลิกไอคอน Tray** เพื่อเช็กภาษาปัจจุบันได้ทุกเมื่อ
- **บันทึกการตั้งค่าอัตโนมัติ** ที่ `%AppData%\LangIndicator\config.ini`

---

## วิธีใช้งาน (Download & Run)

1. ดาวน์โหลด `LangIndicator.exe` จากหน้า [Releases](../../releases) หรือใช้ไฟล์ใน repo นี้
2. ดับเบิลคลิกเพื่อเปิดใช้งาน (จะไปอยู่ที่ System Tray มุมล่างขวา)
3. *(ถ้าขึ้นหน้าจอสีฟ้า Windows SmartScreen)* เนื่องจากเป็นโปรแกรมทำใช้เองไม่ได้ซื้อ Code Signing Certificate ให้กด **More info → Run anyway**

> **ระบบที่รองรับ:** Windows 10 / 11 (ใช้ .NET Framework 4.x ที่มีมากับ Windows อยู่แล้ว ไม่ต้องติดตั้งอะไรเพิ่ม)

---

## วิธีคอมไพล์เองจากซอร์สโค้ด

ไม่ต้องติดตั้ง Visual Studio หรือ .NET SDK — แค่ดับเบิลคลิก **`build.bat`** หรือรันคำสั่ง:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ /out:LangIndicator.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll Program.cs
```

---

## English Summary

**LangIndicator** is a tiny (~25 KB), zero-dependency Windows utility that helps prevent typing in the wrong Thai/English keyboard layout.

- **English (`En`)**: Translucent borderless **blue circle (`#186CFF`)** at 42% default opacity + bright ascending **"Right Answer" chime (`E5 → B5`)**.
- **Thai (`Th`)**: Translucent borderless **yellow circle (`#FFCC14`)** at 42% default opacity + soft descending **"Wrong Answer" buzzer (`A3 → E3`)**.
- Triggers on **keyboard layout switch** and on the **first keypress after idle** (default: **5 minutes**, configurable).
- All sounds are synthesized in memory — no external audio files required.
- Fully customizable via the **System Tray** right-click menu (opacity, position, idle threshold, optional English typing click sound, Windows startup).

---

## License

[MIT License](LICENSE)
