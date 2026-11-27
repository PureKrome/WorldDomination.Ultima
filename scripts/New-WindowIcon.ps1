<#
.SYNOPSIS
    Writes a game window's icon BMP (and optionally an exe .ico) from a source image.

.DESCRIPTION
    MonoGame DesktopGL takes the window and taskbar icon only from an embedded BMP resource named Icon.bmp (the exe's
    ApplicationIcon is used by Explorer alone). SDL reads the alpha channel of a 32-bit BMP with a BITMAPV4HEADER and
    BI_BITFIELDS masks, so the icon keeps its rounded, transparent corners. Run it again after the icon changes.
    Windows only (System.Drawing reads and scales the image).

    Ultima I's icon:
    ./scripts/New-WindowIcon.ps1 -Source src/WorldDomination.Ultima.One/Application/Media/icon.png `
        -Target src/WorldDomination.Ultima.One/Application/Media/icon.bmp `
        -IconTarget src/WorldDomination.Ultima.One/Application/Media/icon.ico

.PARAMETER Size
    The BMP's square size in pixels (default 128).

.PARAMETER Source
    The source image, relative to the repository root (default assets/branding/icon-256.png).

.PARAMETER Target
    The BMP to write, relative to the repository root (default assets/branding/icon.bmp).

.PARAMETER IconTarget
    If given, also writes a .ico there with 16, 32, 48 and 256 pixel PNG entries, for the exe's ApplicationIcon.
#>
[CmdletBinding()]
param(
    [int]$Size = 128,
    [string]$Source = 'assets/branding/icon-256.png',
    [string]$Target = 'assets/branding/icon.bmp',
    [string]$IconTarget = ''
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root $Source
$target = Join-Path $root $Target

function New-ScaledBitmap([System.Drawing.Image]$image, [int]$side) {
    $scaled = New-Object System.Drawing.Bitmap $side, $side, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($scaled)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
    $g.DrawImage($image, 0, 0, $side, $side)
    $g.Dispose()
    return $scaled
}

function Write-IconFile([System.Drawing.Image]$image, [string]$path) {
    # ICONDIR followed by one ICONDIRENTRY per size; each image is stored as a PNG (Vista and later).
    $sizes = 16, 32, 48, 256
    $pngs = foreach ($side in $sizes) {
        $scaled = New-ScaledBitmap $image $side
        $png = New-Object System.IO.MemoryStream
        $scaled.Save($png, [System.Drawing.Imaging.ImageFormat]::Png)
        $scaled.Dispose()
        , $png.ToArray()
    }

    $stream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter $stream
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $side = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] } # 0 means 256.
        $writer.Write([byte]$side)
        $writer.Write([byte]$side)
        $writer.Write([byte]0)
        $writer.Write([byte]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$pngs[$i].Length)
        $writer.Write([uint32]$offset)
        $offset += $pngs[$i].Length
    }

    foreach ($png in $pngs) {
        $writer.Write([byte[]]$png)
    }

    $writer.Flush()
    [System.IO.File]::WriteAllBytes($path, $stream.ToArray())
    Write-Host "Wrote $path ($($sizes -join ', ') px, $($stream.Length) bytes)"
}

$original = [System.Drawing.Image]::FromFile($source)
$bitmap = New-Object System.Drawing.Bitmap $Size, $Size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
try {
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
    $graphics.DrawImage($original, 0, 0, $Size, $Size)
    $graphics.Dispose()

    $pixelBytes = $Size * $Size * 4
    $headerSize = 14 + 108
    $stream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter $stream
    # BITMAPFILEHEADER.
    $writer.Write([byte[]][char[]]'BM')
    $writer.Write([uint32]($headerSize + $pixelBytes))
    $writer.Write([uint32]0)
    $writer.Write([uint32]$headerSize)
    # BITMAPV4HEADER: bottom-up, 32 bits per pixel, BI_BITFIELDS with an alpha mask.
    $writer.Write([uint32]108)
    $writer.Write([int32]$Size)
    $writer.Write([int32]$Size)
    $writer.Write([uint16]1)
    $writer.Write([uint16]32)
    $writer.Write([uint32]3)
    $writer.Write([uint32]$pixelBytes)
    $writer.Write([int32]2835)
    $writer.Write([int32]2835)
    $writer.Write([uint32]0)
    $writer.Write([uint32]0)
    $writer.Write([uint32]0x00FF0000)
    $writer.Write([uint32]0x0000FF00)
    $writer.Write([uint32]0x000000FF)
    $writer.Write([uint32]4278190080) # 0xFF000000.
    $writer.Write([uint32]0x73524742) # LCS_sRGB.
    $writer.Write((New-Object byte[] 48)) # Colour space endpoints and gamma, unused for sRGB.
    for ($y = $Size - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $Size; $x++) {
            $writer.Write([int32]$bitmap.GetPixel($x, $y).ToArgb()) # Bytes B, G, R, A.
        }
    }

    $writer.Flush()
    [System.IO.File]::WriteAllBytes($target, $stream.ToArray())
    Write-Host "Wrote $target ($Size x $Size, $($stream.Length) bytes)"

    if ($IconTarget) {
        Write-IconFile $original (Join-Path $root $IconTarget)
    }
}
finally {
    $bitmap.Dispose()
    $original.Dispose()
}
