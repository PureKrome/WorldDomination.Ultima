#Requires -Version 7.0
<#
.SYNOPSIS
Refreshes the port ledger for one executable from the local Ghidra export.

.DESCRIPTION
Reads analysis/ghidra-out/<Exe>/functions.csv (ULTIMAII.EXE: analysis/ultima2/ghidra-out/<Exe>/functions.csv;
local only, never committed) and the names in
docs/<game>/symbols/<Exe>.csv, then rewrites docs/<game>/port-ledger/<Exe>.csv with one row per function
(<game> is ultima2 for ULTIMAII.EXE, else ultima1).
Reviewed columns (status, port, note) are kept for addresses already in the ledger; new
functions are added as 'unreviewed'. Rows whose address is no longer a function are kept
and reported, so a reviewer can move or delete them.

It also writes work/port-ledger/<Exe>.evidence.csv (gitignored): for each function, the C# and
docs lines that cite an address inside it. Citations are hints for the reviewer, not proof
that a function is ported.

See docs/port-ledger.md for the status values.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('GEN.EXE', 'OUT.EXE', 'SPACE.EXE', 'MONDAIN.EXE', 'ULTIMA.EXE', 'ULTIMAII.EXE')]
    [string]$Exe,

    # Review results to apply: CSV files with columns address,status,port,note.
    [string[]]$Review = @()
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$prefix = $Exe -replace '\.EXE$', ''
$statuses = 'unreviewed', 'ported', 'partial', 'host', 'runtime', 'unused', 'todo', 'blocked'

$exportRoot = if ($Exe -eq 'ULTIMAII.EXE') { 'analysis/ultima2/ghidra-out' } else { 'analysis/ghidra-out' }
$gameDocs = if ($Exe -eq 'ULTIMAII.EXE') { 'docs/ultima2' } else { 'docs/ultima1' }
$functionsPath = Join-Path $root "$exportRoot/$Exe/functions.csv"
if (-not (Test-Path -LiteralPath $functionsPath)) {
    throw "Missing $functionsPath. Run tools/ghidra-export.ps1 first (see docs/ghidra-setup.md)."
}

# --- functions and names -------------------------------------------------------------------
$functions = Import-Csv -LiteralPath $functionsPath | ForEach-Object {
    [pscustomobject]@{
        Address = $_.entry.ToLowerInvariant()
        Offset  = [Convert]::ToInt32(($_.entry -split ':')[1], 16)
        Segment = ($_.entry -split ':')[0].ToLowerInvariant()
        Size    = [int]$_.size
        Name    = $_.name
    }
} | Sort-Object Segment, Offset

$symbolsPath = Join-Path $root "$gameDocs/symbols/$Exe.csv"
$symbolNames = @{}
if (Test-Path -LiteralPath $symbolsPath) {
    foreach ($line in Get-Content -LiteralPath $symbolsPath) {
        if ($line -match '^\s*(#|$)') { continue }
        # Comments may contain commas and quotes, so split on the first two commas only.
        $parts = $line -split ',', 3
        if ($parts.Count -lt 2 -or $parts[1] -like 'label:*') { continue }
        $symbolNames[$parts[0].Trim().ToLowerInvariant()] = $parts[1].Trim() -replace '^function:', ''
    }
}

# --- citations -----------------------------------------------------------------------------
# A citation is a 4-digit hex offset, optionally 'seg:'-prefixed or a range 'aaaa-bbbb', in a
# context that names this executable. The context starts from the file (Domain/<Prefix>/,
# docs/<game>/exe/<Prefix>*) and switches whenever a line names an executable (GEN, OUT, ...).
$exeWord = '\b(GEN|OUT|SPACE|MONDAIN|ULTIMAII|ULTIMA)(\.EXE)?\b'   # ULTIMAII before ULTIMA: \bULTIMA\b does not match inside ULTIMAII
$addressPattern = "(?<![0-9A-Za-z:\[])(?:(?<seg>[0-9a-f]{4}):)?(?<from>[0-9a-f]{4})(?:\s*[-\u2013]\s*(?<to>[0-9a-f]{4}))?(?![0-9A-Za-z])"
$tokenPattern = [regex]"$exeWord|(?<!0x|DS:|CS:|SS:|ES:)$addressPattern"

$evidence = [System.Collections.Generic.List[object]]::new()
function Add-Citations([string]$path, [string]$defaultContext, [string[]]$lines, [bool]$commentsOnly) {
    $relative = [IO.Path]::GetRelativePath($root, $path) -replace '\\', '/'
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $text = $lines[$i]
        if ($commentsOnly) {
            $at = $text.IndexOf('//')
            if ($at -lt 0) { continue }
            $text = $text.Substring($at)
        }
        $context = $defaultContext
        foreach ($m in $tokenPattern.Matches($text)) {
            if ($m.Groups[1].Success) { $context = $m.Groups[1].Value; continue }
            if ($context -ne $prefix) { continue }
            if ($m.Groups['seg'].Success -and $m.Groups['seg'].Value -ne '1000') { continue }
            $from = [Convert]::ToInt32($m.Groups['from'].Value, 16)
            $to = if ($m.Groups['to'].Success) { [Convert]::ToInt32($m.Groups['to'].Value, 16) } else { $from }
            if ($to -lt $from -or $to - $from -gt 0x400) { $to = $from }
            $seen = @{}
            foreach ($f in $functions) {
                if ($f.Segment -ne '1000') { continue }
                $end = $f.Offset + [Math]::Max($f.Size, 1) - 1
                if ($f.Offset -le $to -and $end -ge $from -and -not $seen.ContainsKey($f.Address)) {
                    $seen[$f.Address] = $true
                    $evidence.Add([pscustomobject]@{
                            Address = $f.Address
                            Kind    = if ($commentsOnly) { 'code' } else { 'doc' }
                            Source  = "${relative}:$($i + 1)"
                            Text    = $lines[$i].Trim()
                        })
                }
            }
        }
    }
}

$sourceRoot = Join-Path $root 'src'
Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter *.cs -File |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj|DomainTests)[\\/]' } |
    ForEach-Object {
        # Domain/Launcher holds the ULTIMA.EXE port.
        $folder = [regex]::Match($_.FullName, '[\\/]Domain[\\/](Gen|Out|Space|Mondain|Launcher)[\\/]')
        $context = if (-not $folder.Success) { '' }
        elseif ($folder.Groups[1].Value -eq 'Launcher') { 'ULTIMA' }
        else { $folder.Groups[1].Value.ToUpperInvariant() }
        Add-Citations $_.FullName $context (Get-Content -LiteralPath $_.FullName) $true
    }

Get-ChildItem -LiteralPath (Join-Path $root 'docs') -Recurse -Filter *.md -File |
    Where-Object { $_.FullName -notmatch '[\\/]port-ledger([\\/]|\.md$)' } |
    ForEach-Object {
        $named = [regex]::Match($_.Name, '^(GEN|OUT|SPACE|MONDAIN|ULTIMAII|ULTIMA)\b')
        $context = if ($named.Success) { $named.Groups[1].Value } else { '' }
        Add-Citations $_.FullName $context (Get-Content -LiteralPath $_.FullName) $false
    }

# --- merge with the existing ledger --------------------------------------------------------
$ledgerDir = Join-Path $root "$gameDocs/port-ledger"
$ledgerPath = Join-Path $ledgerDir "$Exe.csv"
$existing = @{}
if (Test-Path -LiteralPath $ledgerPath) {
    foreach ($row in Import-Csv -LiteralPath $ledgerPath) {
        if ($row.status -notin $statuses) { throw "Invalid status '$($row.status)' for $($row.address) in $ledgerPath." }
        $existing[$row.address.ToLowerInvariant()] = $row
    }
}

$known = @{}
foreach ($f in $functions) { $known[$f.Address] = $true }
foreach ($path in $Review) {
    foreach ($row in Import-Csv -LiteralPath $path) {
        $address = $row.address.Trim().ToLowerInvariant()
        if (-not $known.ContainsKey($address)) { throw "$path names $address, which is not a function in the export." }
        if ($row.status -notin $statuses) { throw "Invalid status '$($row.status)' for $address in $path." }
        $existing[$address] = [pscustomobject]@{ status = $row.status; port = $row.port; note = $row.note }
    }
}

$byAddress = @($evidence).Count -gt 0 ? ($evidence | Group-Object Address -AsHashTable -AsString) : @{}
$rows = foreach ($f in $functions) {
    $old = $existing[$f.Address]
    $existing.Remove($f.Address)
    $name = if ($symbolNames.ContainsKey($f.Address)) { $symbolNames[$f.Address] } else { $f.Name }
    [pscustomobject][ordered]@{
        address = $f.Address
        size    = $f.Size
        name    = $name
        status  = if ($old) { $old.status } else { 'unreviewed' }
        port    = if ($old) { $old.port } else { '' }
        note    = if ($old) { $old.note } else { '' }
    }
}
$orphans = @($existing.Values)
$rows = @($rows) + $orphans

New-Item -ItemType Directory -Force -Path $ledgerDir | Out-Null
$rows | ConvertTo-Csv -UseQuotes AsNeeded | Set-Content -LiteralPath $ledgerPath -Encoding utf8NoBOM

$workDir = Join-Path $root 'work/port-ledger'
New-Item -ItemType Directory -Force -Path $workDir | Out-Null
$evidencePath = Join-Path $workDir "$Exe.evidence.csv"
$evidence | Sort-Object Address, Kind, Source -Unique |
    ConvertTo-Csv -UseQuotes AsNeeded | Set-Content -LiteralPath $evidencePath -Encoding utf8NoBOM

# --- summary -------------------------------------------------------------------------------
$total = @($rows).Count - $orphans.Count
Write-Output "${Exe}: $total functions -> $([IO.Path]::GetRelativePath($root, $ledgerPath))"
$rows | Group-Object status | Sort-Object Name | ForEach-Object { Write-Output ('  {0,-10} {1}' -f $_.Name, $_.Count) }
$uncited = @($rows | Where-Object { $_.status -eq 'unreviewed' -and -not $byAddress.ContainsKey($_.address) }).Count
Write-Output "  unreviewed with no code or doc citation: $uncited"
Write-Output "Evidence: $([IO.Path]::GetRelativePath($root, $evidencePath))"
foreach ($o in $orphans) { Write-Warning "Ledger row $($o.address) ($($o.name)) is no longer a function in the export." }
