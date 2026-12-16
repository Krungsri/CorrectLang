# วาดตัวเลือกไอคอนและภาพตัวอย่าง: powershell -ExecutionPolicy Bypass -File design\icons.ps1
Add-Type -AssemblyName System.Drawing
$out = $PSScriptRoot

function Color($hex) { [Drawing.ColorTranslator]::FromHtml($hex) }
function Brush($hex) { New-Object Drawing.SolidBrush (Color $hex) }

# พิกัดทั้งหมดอิงผืนผ้าใบ 256x256
function RoundRect($x, $y, $w, $h, $r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); $p
}

# จัดตัวอักษรให้อยู่กลางจุดตามขอบจริงของรูปอักษร ไม่ใช่ตามกล่องฟอนต์
function Glyph($g, $text, $size, $cx, $cy, $hex) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $font = New-Object Drawing.FontFamily 'Leelawadee UI'
    $p.AddString($text, $font, [int][Drawing.FontStyle]::Bold, $size, (New-Object Drawing.PointF 0, 0), [Drawing.StringFormat]::GenericTypographic)
    $b = $p.GetBounds()
    $m = New-Object Drawing.Drawing2D.Matrix
    $m.Translate($cx - $b.X - $b.Width / 2, $cy - $b.Y - $b.Height / 2)
    $p.Transform($m)
    $g.FillPath((Brush $hex), $p)
}

function Arrow($g, $x1, $x2, $y, $hex, $width) {
    $dir = [Math]::Sign($x2 - $x1)
    $head = $width * 1.6
    $pen = New-Object Drawing.Pen (Color $hex), $width
    $pen.StartCap = 'Round'
    $g.DrawLine($pen, [single]$x1, [single]$y, [single]($x2 - $dir * $head * 0.6), [single]$y)
    [Drawing.PointF[]]$tip = @(
        (New-Object Drawing.PointF $x2, $y),
        (New-Object Drawing.PointF ($x2 - $dir * $head), ($y - $head * 0.85)),
        (New-Object Drawing.PointF ($x2 - $dir * $head), ($y + $head * 0.85)))
    $g.FillPolygon((Brush $hex), $tip)
}

$designs = [ordered]@{
    # A: การ์ดสองใบซ้อนกัน
    A = {
        param($g)
        $g.FillPath((Brush '#2563EB'), (RoundRect 8 8 168 168 36))
        Glyph $g 'ก' 150 80 88 '#FFFFFF'
        $g.FillPath((Brush '#FFFFFF'), (RoundRect 90 90 158 158 36))
        $g.FillPath((Brush '#F59E0B'), (RoundRect 100 100 148 148 30))
        Glyph $g 'A' 130 174 174 '#FFFFFF'
    }
    # B: สี่เหลี่ยมแบ่งทแยง
    B = {
        param($g)
        $shape = RoundRect 8 8 240 240 52
        $g.FillPath((Brush '#0F766E'), $shape)
        $g.SetClip($shape)
        [Drawing.PointF[]]$half = @((New-Object Drawing.PointF 256, 0), (New-Object Drawing.PointF 256, 256), (New-Object Drawing.PointF 0, 256))
        $g.FillPolygon((Brush '#F8FAFC'), $half)
        $g.ResetClip()
        Glyph $g 'ก' 140 86 86 '#FFFFFF'
        Glyph $g 'A' 130 172 172 '#0F766E'
    }
    # C: ปุ่มคีย์บอร์ดมีลูกศรสลับ
    C = {
        param($g)
        $g.FillPath((Brush '#111827'), (RoundRect 8 8 240 240 52))
        $g.FillPath((Brush '#374151'), (RoundRect 34 30 188 188 30))
        Arrow $g 62 196 92 '#34D399' 24
        Arrow $g 194 60 156 '#60A5FA' 24
    }
    # D: ก กับ A และลูกศรสลับ
    D = {
        param($g)
        $g.FillPath((Brush '#7C3AED'), (RoundRect 8 8 240 240 120))
        Glyph $g 'ก' 100 90 90 '#FFFFFF'
        Glyph $g 'A' 96 168 172 '#FDE047'
        $pen = New-Object Drawing.Pen (Color '#FFFFFF'), 14
        $pen.StartCap = 'Round'
        $pen.CustomEndCap = New-Object Drawing.Drawing2D.AdjustableArrowCap 3, 2.6
        $g.DrawArc($pen, 52, 52, 152, 152, 290, 50)
        $g.DrawArc($pen, 52, 52, 152, 152, 110, 50)
    }
}

function Render($draw, $size) {
    $big = New-Object Drawing.Bitmap 256, 256
    $g = [Drawing.Graphics]::FromImage($big)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    & $draw $g
    $g.Dispose()
    if ($size -eq 256) { return $big }
    $small = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($small)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.DrawImage($big, 0, 0, $size, $size)
    $g.Dispose(); $big.Dispose()
    $small
}

$sheet = New-Object Drawing.Bitmap 1200, 520
$s = [Drawing.Graphics]::FromImage($sheet)
$s.SmoothingMode = 'AntiAlias'; $s.TextRenderingHint = 'AntiAliasGridFit'
$s.Clear((Color '#FFFFFF'))
$label = New-Object Drawing.Font 'Leelawadee UI', 20, ([Drawing.FontStyle]::Bold)
$x = 0
foreach ($name in $designs.Keys) {
    $draw = $designs[$name]
    (Render $draw 256).Save("$out\icon-$name.png")
    $s.DrawString("แบบ $name", $label, (Brush '#111827'), ($x + 100), 16)
    $s.DrawImage((Render $draw 256), $x + 22, 70, 256, 256)
    # แถบ taskbar สว่างและมืด ไอคอนแสดงขนาดจริง
    $y = 355
    foreach ($bar in '#EEF2F7', '#1F1F1F') {
        $s.FillRectangle((Brush $bar), $x + 60, $y, 180, 60)
        $s.DrawImageUnscaled((Render $draw 32), $x + 100, $y + 14)
        $s.DrawImageUnscaled((Render $draw 16), $x + 180, $y + 22)
        $y += 72
    }
    $x += 300
}
$s.Dispose()
$sheet.Save("$out\preview.png")
"saved $out\preview.png"

# ---- แบบ A ที่เลือกใช้: สร้างไฟล์ .ico ให้แอป ----
function Gray($source) {
    $result = New-Object Drawing.Bitmap $source.Width, $source.Height
    for ($y = 0; $y -lt $source.Height; $y++) {
        for ($x = 0; $x -lt $source.Width; $x++) {
            $c = $source.GetPixel($x, $y)
            $v = [int](70 + 0.6 * (0.299 * $c.R + 0.587 * $c.G + 0.114 * $c.B))
            $result.SetPixel($x, $y, [Drawing.Color]::FromArgb($c.A, $v, $v, $v))
        }
    }
    $result
}

# ขนาดต่ำกว่า 256 เก็บเป็น bitmap 32 บิตแบบดั้งเดิม ซึ่งทุกส่วนของ Windows อ่านได้ ส่วน 256 เก็บเป็น PNG
function IconFrame($bmp) {
    $stream = New-Object IO.MemoryStream
    if ($bmp.Width -ge 256) { $bmp.Save($stream, [Drawing.Imaging.ImageFormat]::Png); return , $stream.ToArray() }
    $w = New-Object IO.BinaryWriter $stream
    $size = $bmp.Width
    $w.Write([int]40); $w.Write([int]$size); $w.Write([int]($size * 2)); $w.Write([int16]1); $w.Write([int16]32)
    foreach ($i in 1..6) { $w.Write([int]0) }
    for ($y = $size - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $size; $x++) { $w.Write([int]$bmp.GetPixel($x, $y).ToArgb()) }
    }
    $w.Write((New-Object byte[] ([Math]::Floor(($size + 31) / 32) * 4 * $size)))
    , $stream.ToArray()
}

function Save-Icon($path, [switch]$Disabled) {
    $sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
    $frames = foreach ($size in $sizes) {
        $bmp = Render $designs['A'] $size
        if ($Disabled) { $bmp = Gray $bmp }
        , (IconFrame $bmp)
    }
    $w = New-Object IO.BinaryWriter ([IO.File]::Create($path))
    $w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $side = [byte]($sizes[$i] % 256)
        $w.Write($side); $w.Write($side); $w.Write([byte]0); $w.Write([byte]0)
        $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$frames[$i].Length); $w.Write([int]$offset)
        $offset += $frames[$i].Length
    }
    foreach ($frame in $frames) { $w.Write([byte[]]$frame) }
    $w.Close()
    "saved $path"
}

$assets = Join-Path $out '..\src\CorrectLang\Assets'
New-Item -ItemType Directory -Force $assets | Out-Null
Save-Icon (Join-Path $assets 'app.ico')
Save-Icon (Join-Path $assets 'disabled.ico') -Disabled
