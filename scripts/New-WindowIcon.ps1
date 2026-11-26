<#
.SYNOPSIS
    Writes assets/branding/icon.bmp, the game window's icon, from assets/branding/icon-256.png.

.DESCRIPTION
    MonoGame DesktopGL takes the window and taskbar icon only from an embedded BMP resource named Icon.bmp (the exe's
    ApplicationIcon is used by Explorer alone). SDL reads the alpha channel of a 32-bit BMP with a BITMAPV4HEADER and
    BI_BITFIELDS masks, so the icon keeps its rounded, transparent corners. Run it again after the branding changes.
    Windows only (System.Drawing reads and scales the PNG).

.PARAMETER Size
    The square size in pixels (default 128).
#>
[CmdletBinding()]
param([int]$Size = 128)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'assets/branding/icon-256.png'
$target = Join-Path $root 'assets/branding/icon.bmp'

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
}
finally {
    $bitmap.Dispose()
    $original.Dispose()
}
