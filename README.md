# CorrectLang

แอป Windows สำหรับแก้ข้อความที่พิมพ์ผิดภาษาแป้นพิมพ์ เช่น พิมพ์ `ฉสฟีกำ` แล้วเปลี่ยนเป็น `Claude`
สลับระหว่างแป้นไทยเกษมณีกับอังกฤษ US

*A Windows tray app that fixes text typed with the wrong keyboard layout (Thai Kedmanee and US QWERTY).*

![แอปแปลง ฉสฟีกำ เป็น Claude และ l;ylfu เป็น สวัสดี ระหว่างพิมพ์](docs/screenshots/demo.gif)

**[ดาวน์โหลดรุ่นล่าสุด](https://github.com/Krungsri/CorrectLang/releases/latest)**

## เริ่มใช้งาน

ต้องใช้ Windows 10/11 64 บิต และเพิ่มแป้นพิมพ์ทั้งไทยเกษมณีและอังกฤษ US ไว้ใน Windows

1. ดาวน์โหลดจาก[หน้ารุ่นล่าสุด](https://github.com/Krungsri/CorrectLang/releases/latest)
   - `CorrectLang-Setup.exe` สำหรับติดตั้ง (ชื่อไฟล์ต้องมีคำว่า `Setup`)
   - `CorrectLang.exe` เปิดใช้ได้เลยโดยไม่ติดตั้ง
2. เปิดโปรแกรม ไอคอนจะอยู่ที่ถาดระบบ
3. ลองพิมพ์ `l;ylfu` โดยตั้งแป้นเป็นอังกฤษ จะได้ `สวัสดี`

ไฟล์ยังไม่ได้เซ็นลายเซ็นดิจิทัล ถ้า SmartScreen เตือน ให้กด "More info" แล้ว "Run anyway" และ antivirus บางตัวอาจเตือน เพราะแอปต้องดักแป้นพิมพ์

## ปุ่มลัด

| ปุ่ม (ค่าเริ่มต้น) | ทำอะไร |
|---|---|
| `Shift+Backspace` | สลับภาษาคำล่าสุดที่พิมพ์ |
| `Shift+CapsLock` | สลับภาษาข้อความที่เลือก |
| ยังไม่ได้ตั้ง | เปิด/ปิดการทำงาน |

เปลี่ยนหรือตั้งปุ่มได้ที่หน้าตั้งค่า แท็บ "ปุ่มลัด"

## ความสามารถ

- แปลงอัตโนมัติระหว่างพิมพ์หรือเมื่อกด Space/Enter แล้วสลับภาษาของ Windows ให้
- จำคำที่ผู้ใช้สลับเอง พร้อมรายการคำยกเว้น ส่งออกและนำเข้าได้
- ไม่แปลงอัตโนมัติในช่องรหัสผ่าน เทอร์มินัล รีโมตเดสก์ท็อป เกมเต็มจอ และโปรแกรมที่ยกเว้น
- พักการทำงานและยกเว้นโปรแกรมได้จากเมนูคลิกขวา
- หน้าตั้งค่าแบบ Windows 11 ภาษาไทยและอังกฤษ

## ใช้ในเทอร์มินัล (คุยกับ AI agent)

ปกติโปรแกรมไม่แปลงอัตโนมัติในเทอร์มินัล ถ้าต้องการให้แปลง ให้เปิด **ตั้งค่า → ทั่วไป → แปลงในเทอร์มินัล** (ค่าเริ่มต้นปิด)

> [!WARNING]
> โปรแกรมไม่รู้ว่าเทอร์มินัลกำลังถามรหัสผ่าน (เช่น `sudo`, `ssh`) จึงอาจแปลงรหัสผ่านหรือคำสั่งที่พิมพ์
> ให้ปิดการทำงานก่อนพิมพ์รหัสผ่าน

`Shift+CapsLock` ใช้ในเทอร์มินัลไม่ได้ เพราะต้องส่ง `Ctrl+C` ซึ่งจะยกเลิกคำสั่ง

## แก้ปัญหา

| อาการ | วิธีแก้ |
|---|---|
| ใช้ไม่ได้ในบางโปรแกรม รวมถึง `Shift+Backspace` | โปรแกรมนั้นอาจรันแบบ Administrator ให้เปิด "รันแบบ Administrator" ในหน้าตั้งค่า |
| zsh ใน WSL แสดงสระเป็น `<0e31>` | เพิ่ม `setopt COMBINING_CHARS` ใน `~/.zshrc` |

## ภาพหน้าจอ

| ตั้งค่าทั่วไป | ปุ่มลัด |
|---|---|
| ![หน้าตั้งค่าทั่วไป](docs/screenshots/settings-general.png) | ![หน้าตั้งค่าปุ่มลัด](docs/screenshots/settings-shortcuts.png) |

| คำที่จำไว้และคำยกเว้น | เมนูคลิกขวา |
|---|---|
| <img src="docs/screenshots/settings-words.png" width="500" alt="หน้าคำที่จำไว้และคำยกเว้น"> | <img src="docs/screenshots/tray-menu.png" width="200" alt="เมนูคลิกขวาที่ถาดระบบ"> |

การแจ้งเตือนเมื่อจำคำใหม่

<img src="docs/screenshots/new-word-toast.png" width="340" alt="การแจ้งเตือนจำคำใหม่">

## การทำงาน

```mermaid
%%{init: {"sequence": {"diagramMarginY": 48}}}%%
sequenceDiagram
    actor U as ผู้ใช้
    participant C as CorrectLang
    participant P as โปรแกรมที่พิมพ์
    U->>P: พิมพ์ l#59;yl (แป้นอังกฤษ)
    C->>C: ตรวจพบว่าพิมพ์ผิดภาษา
    C->>P: ลบ แล้วพิมพ์ สวัส
    C->>P: สลับแป้นพิมพ์เป็นไทย
    U->>P: พิมพ์ต่อ จนได้ สวัสดี
```

ไม่แปลงอัตโนมัติในช่องที่ห้ามแปลง เช่น ช่องรหัสผ่านหรือโปรแกรมที่ยกเว้น และถ้าไม่แน่ใจว่าพิมพ์ผิดภาษาก็จะไม่แปลง

## ความเป็นส่วนตัว

แอปดักแป้นพิมพ์ทั้งระบบเพื่อทำงานนี้ ทุกอย่างประมวลผลในเครื่อง ไม่มีการส่งข้อมูลออกเครือข่าย
และไม่บันทึกข้อความที่พิมพ์ลงดิสก์ ยกเว้นคำที่จำไว้และคำยกเว้นใน `%APPDATA%\CorrectLang`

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
| `design` | สคริปต์สร้างไอคอนของแอป |

## พจนานุกรม

ดูที่มาและเงื่อนไขใน [NOTICE.md](src/CorrectLang.Core/Data/NOTICE.md)

## สัญญาอนุญาต

โค้ดใช้สัญญาอนุญาต [MIT](LICENSE) ส่วนพจนานุกรมใน `src/CorrectLang.Core/Data` ใช้เงื่อนไขของแต่ละแหล่งตาม `NOTICE.md`
