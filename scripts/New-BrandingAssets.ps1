# Recreates the Origin Systems grid-and-arrows emblem from the logo bitmap in a local ULTIMA.EXE
# (ASCII-art tables at DS:3262 / DS:4320, see docs/ultima1/exe/ULTIMA.EXE.md) and writes assets/branding/:
# icon.svg, icon-512.png, icon-256.png, icon.ico, banner.png.
# Only the generated recreation is committed; the EXE is read locally and never copied.
param(
    [string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Ultima I',
    [string]$OutDir = (Join-Path $PSScriptRoot '..\assets\branding')
)
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$OutDir = (Resolve-Path $OutDir).Path

# --- 1. Read the emblem pixels (rows 1-61, left of the slanted right edge) ---
$exe = [IO.File]::ReadAllBytes((Join-Path $GameDir 'ULTIMA.EXE'))
$ds = 0x200 + [BitConverter]::ToUInt16($exe, 0x201) * 16
$W = 104; $H = 61
$px = New-Object 'bool[,]' $H, $W
for ($y = 0; $y -lt $H; $y++) {
    $row = $y + 1
    $edge = [int][math]::Floor(103 - 0.44 * ($row - 2))   # right slant of the grid parallelogram
    $base = [BitConverter]::ToUInt16($exe, $ds + 0x3262 + 2 * $row)
    for ($x = 0; $x -lt $W -and $x -le $edge; $x++) { $px[$y, $x] = ($exe[$ds + $base + $x] -eq 42) }
}

$blue = [System.Drawing.Color]::FromArgb(85, 85, 255)   # EGA light blue, as the original logo on EGA
$PxW = 5; $PxH = 6                                      # original pixels are 1:1.2 (320x200 shown 4:3)
$srcW = $W * $PxW; $srcH = $H * $PxH

# --- 2. SVG master (merged horizontal runs, pixel-exact) ---
$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256" width="256" height="256">')
[void]$sb.AppendLine('  <title>WorldDomination.Ultima icon</title>')
[void]$sb.AppendLine('  <rect width="256" height="256" rx="48" fill="#000000"/>')
$k = 216 / $srcW; $offX = 20; $offY = (256 - $srcH * $k) / 2
[void]$sb.AppendLine(('  <g fill="#5555FF" transform="translate({0} {1:0.##}) scale({2:0.####})" shape-rendering="crispEdges">' -f $offX, $offY, ($k * $PxW)))
for ($y = 0; $y -lt $H; $y++) {
    $x = 0
    while ($x -lt $W) {
        if ($px[$y, $x]) {
            $s = $x; while ($x -lt $W -and $px[$y, $x]) { $x++ }
            [void]$sb.AppendLine(('    <rect x="{0}" y="{1:0.##}" width="{2}" height="{3}"/>' -f $s, ($y * $PxH / $PxW), ($x - $s), ($PxH / $PxW)))
        } else { $x++ }
    }
}
[void]$sb.AppendLine('  </g>'); [void]$sb.AppendLine('</svg>')
[IO.File]::WriteAllText((Join-Path $OutDir 'icon.svg'), $sb.ToString())

# --- 3. Raster source at integer scale ---
$src = New-Object System.Drawing.Bitmap $srcW, $srcH, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$sg = [System.Drawing.Graphics]::FromImage($src); $sg.Clear([System.Drawing.Color]::Transparent)
$br = New-Object System.Drawing.SolidBrush $blue
for ($y = 0; $y -lt $H; $y++) { for ($x = 0; $x -lt $W; $x++) { if ($px[$y, $x]) { $sg.FillRectangle($br, $x * $PxW, $y * $PxH, $PxW, $PxH) } } }
$sg.Dispose()

function Draw-Emblem([System.Drawing.Graphics]$g, [float]$x, [float]$y, [float]$width) {
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.DrawImage($src, $x, $y, $width, $width * $srcH / $srcW)
}
function Draw-Icon([System.Drawing.Graphics]$g, [float]$x, [float]$y, [float]$size) {
    $g.SmoothingMode = 'AntiAlias'
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $size * 96 / 256
    $path.AddArc($x, $y, $d, $d, 180, 90); $path.AddArc($x + $size - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $size - $d, $y + $size - $d, $d, $d, 0, 90); $path.AddArc($x, $y + $size - $d, $d, $d, 90, 90)
    $path.CloseFigure(); $g.FillPath([System.Drawing.Brushes]::Black, $path)
    $ew = $size * 216 / 256
    Draw-Emblem $g ($x + $size * 20 / 256) ($y + ($size - $ew * $srcH / $srcW) / 2) $ew
}
function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp); $g.Clear([System.Drawing.Color]::Transparent)
    Draw-Icon $g 0 0 $size; $g.Dispose(); $bmp
}
function Get-PngBytes($bmp) { $ms = New-Object System.IO.MemoryStream; $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $ms.ToArray() }

foreach ($n in 512, 256) { $b = New-IconBitmap $n; $b.Save((Join-Path $OutDir "icon-$n.png"), [System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose() }

# --- 4. ICO (PNG-compressed entries) ---
$sizes = 16, 24, 32, 48, 64, 128, 256
$images = New-Object System.Collections.Generic.List[byte[]]
foreach ($n in $sizes) { $b = New-IconBitmap $n; $images.Add((Get-PngBytes $b)); $b.Dispose() }
$ms = New-Object System.IO.MemoryStream; $w = New-Object System.IO.BinaryWriter $ms
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $w.Write($img) }
$w.Flush(); [IO.File]::WriteAllBytes((Join-Path $OutDir 'icon.ico'), $ms.ToArray())

# --- 5. README banner 1280x320 ---
$bmp = New-Object System.Drawing.Bitmap 1280, 320
$g = [System.Drawing.Graphics]::FromImage($bmp); $g.Clear([System.Drawing.Color]::Black)
$g.TextRenderingHint = 'AntiAliasGridFit'; $g.SmoothingMode = 'AntiAlias'
$g.DrawRectangle((New-Object System.Drawing.Pen $blue, 4), 8, 8, 1263, 303)
Draw-Emblem $g 40 (160 - 0.5 * 300 * $srcH / $srcW) 300
$f1 = New-Object System.Drawing.Font 'Consolas', 56, ([System.Drawing.FontStyle]::Bold), 'Pixel'
$f2 = New-Object System.Drawing.Font 'Consolas', 28, ([System.Drawing.FontStyle]::Regular), 'Pixel'
$tf = [System.Drawing.StringFormat]::GenericTypographic
$g.DrawString('WorldDomination', $f1, (New-Object System.Drawing.SolidBrush $blue), 384, 100, $tf)
$titleWidth = $g.MeasureString('WorldDomination', $f1, [System.Drawing.PointF]::Empty, $tf).Width
$g.DrawString('.Ultima', $f1, [System.Drawing.Brushes]::White, 384 + $titleWidth, 100, $tf)
$g.DrawString('A faithful .NET port of Ultima I, II, III and IV', $f2, [System.Drawing.Brushes]::LightGray, 386, 190, $tf)
$bmp.Save((Join-Path $OutDir 'banner.png'), [System.Drawing.Imaging.ImageFormat]::Png)
