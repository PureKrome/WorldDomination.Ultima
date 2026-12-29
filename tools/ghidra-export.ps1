<#
.SYNOPSIS
  Run headless Ghidra in Docker and export analysis of the Ultima I executables to analysis/ghidra-out.
  ULTIMAII.EXE is exported on its own (-Exe ULTIMAII.EXE) to analysis/ultima2/ghidra-out.
.EXAMPLE
  ./tools/ghidra-export.ps1                    # all five EXEs
  ./tools/ghidra-export.ps1 -Exe OUT.EXE       # just one
  ./tools/ghidra-export.ps1 -Rebuild           # rebuild the Docker image first
#>
param(
    [string[]]$Exe = @('ULTIMA.EXE', 'GEN.EXE', 'OUT.EXE', 'SPACE.EXE', 'MONDAIN.EXE'),
    [string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Ultima I',
    [switch]$Rebuild
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$image = 'u1-ghidra:12.1.4'
$out = Join-Path $root 'analysis\ghidra-out'
$symbols = Join-Path $root 'docs\ultima1\symbols'
if ($Exe -contains 'ULTIMAII.EXE') {
    if ($Exe.Count -gt 1) { throw 'Export ULTIMAII.EXE on its own: it has its own output folder and symbols.' }
    $out = Join-Path $root 'analysis\ultima2\ghidra-out'
    $symbols = Join-Path $root 'docs\ultima2\symbols'
}
New-Item -ItemType Directory -Force $out, $symbols | Out-Null

docker info *> $null
if ($LASTEXITCODE -ne 0) { throw 'Docker engine is not running. Start Docker Desktop first.' }

docker image inspect $image *> $null
if ($Rebuild -or $LASTEXITCODE -ne 0) {
    docker build -t $image (Join-Path $root 'docker\ghidra')
    if ($LASTEXITCODE -ne 0) { throw 'docker build failed' }
}

docker run --rm `
    -v "${GameDir}:/game:ro" `
    -v "${out}:/out" `
    -v "${symbols}:/symbols:ro" `
    -v "$(Join-Path $root 'docker\ghidra\scripts'):/scripts:ro" `
    $image @Exe
if ($LASTEXITCODE -ne 0) { throw 'Ghidra export failed' }
Write-Host "Output: $out"
