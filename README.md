# CorrectLang

แอป Windows สำหรับแก้ข้อความที่พิมพ์ผิดภาษาแป้นพิมพ์ เช่น พิมพ์ `ฉสฟีกำ` แล้วเปลี่ยนเป็น `Claude`
สลับระหว่างแป้นไทยเกษมณีกับอังกฤษ US

*A Windows tray app that fixes text typed with the wrong keyboard layout (Thai Kedmanee and US QWERTY).*

![แอปแปลง ฉสฟีกำ เป็น Claude และ l;ylfu เป็น สวัสดี ระหว่างพิมพ์](docs/screenshots/demo.gif)

**[ดาวน์โหลดรุ่นล่าสุด](https://github.com/Krungsri/CorrectLang/releases/latest)**

## ภาพหน้าจอ

| ตั้งค่าทั่วไป | ปุ่มลัด |
|---|---|
| ![หน้าตั้งค่าทั่วไป](docs/screenshots/settings-general.png) | ![หน้าตั้งค่าปุ่มลัด](docs/screenshots/settings-shortcuts.png) |

| คำที่จำไว้และคำยกเว้น | เมนูคลิกขวา |
|---|---|
| <img src="docs/screenshots/settings-words.png" width="500" alt="หน้าคำที่จำไว้และคำยกเว้น"> | <img src="docs/screenshots/tray-menu.png" width="200" alt="เมนูคลิกขวาที่ถาดระบบ"> |

การแจ้งเตือนเมื่อจำคำใหม่

<img src="docs/screenshots/new-word-toast.png" width="340" alt="การแจ้งเตือนจำคำใหม่">

## ความสามารถ

- แปลงอัตโนมัติระหว่างพิมพ์หรือเมื่อกด Space/Enter แล้วสลับภาษาของ Windows ให้
- `Shift+Backspace` สลับคำล่าสุด และ `Shift+CapsLock` สลับข้อความที่เลือก (เปลี่ยนปุ่มได้)
- จำคำที่ผู้ใช้สลับเอง พร้อมรายการคำยกเว้น ส่งออกและนำเข้าได้
- ไม่แปลงอัตโนมัติในช่องรหัสผ่าน เทอร์มินัล รีโมตเดสก์ท็อป เกมเต็มจอ และโปรแกรมที่ยกเว้น
  (เปิดตัวเลือกให้แปลงในเทอร์มินัลได้ สำหรับคุยกับ AI agent)
- พักการทำงาน ยกเว้นโปรแกรมจากเมนูคลิกขวา หน้าตั้งค่าแบบ Windows 11 ภาษาไทยและอังกฤษ

## ความเป็นส่วนตัว

แอปดักแป้นพิมพ์ทั้งระบบเพื่อทำงานนี้ ทุกอย่างประมวลผลในเครื่อง ไม่มีการส่งข้อมูลออกเครือข่าย
และไม่บันทึกข้อความที่พิมพ์ลงดิสก์ ยกเว้นคำที่จำไว้และคำยกเว้นใน `%APPDATA%\CorrectLang`

## การใช้งาน

ต้องใช้ Windows 10/11 64 บิต และเพิ่มแป้นพิมพ์ทั้งสองภาษาไว้ใน Windows

- `CorrectLang-Setup.exe` ติดตั้ง (ชื่อไฟล์ต้องมีคำว่า `Setup`)
- `CorrectLang.exe` เปิดใช้ได้เลยโดยไม่ติดตั้ง

ไฟล์ยังไม่ได้เซ็นลายเซ็นดิจิทัล SmartScreen หรือ antivirus อาจเตือน

## พัฒนา

ต้องมี .NET 10 SDK

```powershell
dotnet test
dotnet publish src/CorrectLang -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o dist
Copy-Item dist/CorrectLang.exe dist/CorrectLang-Setup.exe
```

| โฟลเดอร์ | เนื้อหา |
|---|---|
| `src/CorrectLang.Core` | การแปลงแป้น การตัดสินใจ และคำที่จำไว้ |
| `src/CorrectLang` | ดักแป้นพิมพ์ ถาดระบบ หน้าตั้งค่า และตัวติดตั้ง |
| `tests/CorrectLang.Tests` | ชุดทดสอบ |
| `design` | ไอคอนและแบบหน้าจอ |

## พจนานุกรม

ดูที่มาและเงื่อนไขใน [NOTICE.md](src/CorrectLang.Core/Data/NOTICE.md)

## สัญญาอนุญาต

โค้ดใช้สัญญาอนุญาต [MIT](LICENSE) ส่วนพจนานุกรมใน `src/CorrectLang.Core/Data` ใช้เงื่อนไขของแต่ละแหล่งตาม `NOTICE.md`
