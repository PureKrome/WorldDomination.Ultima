<#
.SYNOPSIS
  Find the inline-string calls in ULTIMAII.EXE, optionally writing a Ghidra-friendly analysis copy.
.DESCRIPTION
  ULTIMAII.EXE prints text with `CALL 4fdf` followed by the zero-terminated string; the routine pops its return
  address, prints the string and returns just past the zero. Ghidra cannot see that, so it decodes the text as
  instructions and the real code after each string is lost.

  -Report          lists each call (address, string start, length, next code address). Prints no text.
  -AnalysisCopy    writes a copy of the EXE to <dir>\ULTIMAII.EXE with every inline string (and its zero) overwritten
                   by NOP (0x90), so the text is never decoded as instructions and every address stays the same. Use it together
                   with the -SymbolRows rows. The copy is an analysis aid only: never commit it, never run it.
                   <dir> must be a new or empty folder outside the repository and outside the game install.
  -SymbolRows      prints one symbols-CSV row per call for the code after the text (`blk_<addr>`). Ghidra treats the printer as
                   non-returning, so each continuation must be declared; put the rows in the ULTIMAII.EXE symbols file under docs/ultima2/symbols/ (added with the U2-A notes).
  -ListText        writes the inline text to a file (for the analyst; never commit its output).

  The script only reads the original EXE.
.EXAMPLE
  ./tools/Find-U2InlineStrings.ps1 -Report   # add -GameDir <folder> if the game is not in the default Steam path
  ./tools/Find-U2InlineStrings.ps1 -AnalysisCopy "$env:TEMP\u2-analysis"
  ./tools/ghidra-export.ps1 -Exe ULTIMAII.EXE -GameDir "$env:TEMP\u2-analysis"
#>
[CmdletBinding()]
param(
    # The Ultima II install folder: -GameDir, else $env:ULTIMA2_GAME_DIR, else the default Steam path.
    [string]$GameDir = $(if ($env:ULTIMA2_GAME_DIR) { $env:ULTIMA2_GAME_DIR } else { 'C:\Program Files (x86)\Steam\steamapps\common\Ultima II' }),
    [int]$Routine = 0x4fdf,
    [switch]$Report,
    [string]$AnalysisCopy,
    [string]$ListText,
    [switch]$SymbolRows
)
$ErrorActionPreference = 'Stop'
$Exe = Join-Path $GameDir 'ULTIMAII.EXE'
if (-not (Test-Path -LiteralPath $Exe)) { throw "$Exe not found. Pass -GameDir or set ULTIMA2_GAME_DIR." }
$b = [IO.File]::ReadAllBytes($Exe)
$base = 0x200                      # MZ header size; module offset == Ghidra 1000:offset
$limit = 0x7410                    # end of the code segment in Ghidra's layout
if ($b.Length -lt $base + $limit) { throw "$Exe is too short ($($b.Length) bytes) to be ULTIMAII.EXE." }

# Safeguard: never write over the input EXE or anywhere inside the game directory (the install is read only).
# Paths are compared as given and with junctions and symbolic links in their existing folders resolved to the real location.
function Get-RealPath([string]$Path) {
    $full = [IO.Path]::GetFullPath($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path))
    $root = [IO.Path]::GetPathRoot($full)
    $current = $root
    $parts = $full.Substring($root.Length).Split([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) | Where-Object { $_ }
    $missing = $false
    foreach ($part in $parts) {
        $current = [IO.Path]::Combine($current, $part)
        if ($missing -or -not (Test-Path -LiteralPath $current)) { $missing = $true; continue }
        # Resolve every existing component, so a link in the middle of the path is followed too.
        $target = (Get-Item -LiteralPath $current -Force).ResolveLinkTarget($true)
        if ($target) { $current = $target.FullName }
    }
    return $current
}
$sep = [IO.Path]::DirectorySeparatorChar
$gameRoots = @([IO.Path]::GetFullPath($GameDir), (Get-RealPath $GameDir)) | ForEach-Object { $_.TrimEnd($sep, [IO.Path]::AltDirectorySeparatorChar) } | Select-Object -Unique
$exePaths = @([IO.Path]::GetFullPath($Exe), (Get-RealPath $Exe))
$cmp = [StringComparison]::OrdinalIgnoreCase
foreach ($out in @($AnalysisCopy, $ListText)) {
    if (-not $out) { continue }
    foreach ($candidate in @((Get-RealPath $out), [IO.Path]::GetFullPath($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($out))) | Select-Object -Unique) {
        $inside = $false
        foreach ($root in $gameRoots) {
            if ($candidate.Equals($root, $cmp) -or $candidate.StartsWith($root + $sep, $cmp)) { $inside = $true }
        }
        if ($inside -or ($exePaths | Where-Object { $candidate.Equals($_, $cmp) })) {
            throw "Refusing to write to ${candidate}: it is the input EXE or inside the game directory. Choose a path outside the install."
        }
    }
}
$found = New-Object System.Collections.Generic.List[object]
$i = 0x100
while ($i -lt $limit - 3) {
    if ($b[$base + $i] -eq 0xE8) {
        $rel = $b[$base + $i + 1] + 256 * $b[$base + $i + 2]   # unsigned; the sum wraps at 64 KB below
        $target = ($i + 3 + $rel) -band 0xFFFF
        if ($target -eq $Routine) {
            $s = $i + 3
            $e = $s
            while ($e -lt $limit -and $b[$base + $e] -ne 0) { $e++ }
            if ($e -ge $limit) { Write-Warning ('Unterminated text after the call at {0:x4}; stopped scanning.' -f $i); break }
            $found.Add([pscustomobject]@{ Call = $i; Start = $s; Length = $e - $s; Next = $e + 1 })
            $i = $e + 1            # skip the string so text is never mis-read as code
            continue
        }
    }
    $i++
}

if ($AnalysisCopy) {
    New-Item -ItemType Directory -Force $AnalysisCopy | Out-Null
    if ((Get-ChildItem -Force $AnalysisCopy | Where-Object Name -ne 'ULTIMAII.EXE').Count -gt 0) { throw "$AnalysisCopy holds other files; use a new or empty folder." }
    $copy = [byte[]]$b.Clone()
    foreach ($f in $found) { for ($k = $f.Start; $k -lt $f.Next; $k++) { $copy[$base + $k] = 0x90 } }
    [IO.File]::WriteAllBytes((Join-Path $AnalysisCopy 'ULTIMAII.EXE'), $copy)
    Write-Output ("Wrote {0} with {1} inline strings replaced by NOPs." -f (Join-Path $AnalysisCopy 'ULTIMAII.EXE'), $found.Count)
}
if ($ListText) {
    $found | ForEach-Object { '{0:x4}  {1}' -f $_.Start, ([Text.Encoding]::Latin1.GetString($b[($base + $_.Start)..($base + $_.Next - 2)]) -replace '\r', '\r') } |
        Set-Content -LiteralPath $ListText -Encoding utf8NoBOM
    Write-Output "Wrote $ListText"
}
if ($SymbolRows) {
    foreach ($f in $found) { '1000:{0:x4},blk_{0:x4},Code after the inline text printed by the call at {1:x4}' -f $f.Next, $f.Call }
}
if ($Report -or (-not $AnalysisCopy -and -not $ListText -and -not $SymbolRows)) {
    $found | ForEach-Object { '{0:x4} str@{1:x4} len={2,3} next={3:x4}' -f $_.Call, $_.Start, $_.Length, $_.Next }
    "{0} inline strings" -f $found.Count
}
