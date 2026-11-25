#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
if (!$IsWindows) {
    throw 'Publish the launcher on Windows.'
}
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$exeName = 'WorldDomination.Ultima.Launcher.Application.exe'
if (Test-Path -LiteralPath $output) {
    # A previous publish of this script (an empty folder, or one holding just this exe) is replaced. Anything else is refused, never deleted.
    $item = Get-Item -LiteralPath $output -Force
    $existing = if ($item.PSIsContainer) { @(Get-ChildItem -LiteralPath $output -Force) } else { $null }
    $isPreviousPublish = $item.PSIsContainer -and !($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -and
        ($existing.Count -eq 0 -or ($existing.Count -eq 1 -and $existing[0].Name -ceq $exeName -and !$existing[0].PSIsContainer))
    if (!$isPreviousPublish) {
        throw "Publish output must be a new directory or a previous publish (an empty folder or one holding just $exeName): $output"
    }
    Remove-Item -LiteralPath $output -Recurse -Force
}

# Trimmed, compressed, self-contained single file. Trim warnings are errors (Directory.Build.props), so a dirty trim fails here.
$project = Join-Path (Split-Path $PSScriptRoot -Parent) 'src/WorldDomination.Ultima.Launcher/Application/WorldDomination.Ultima.Launcher.Application.csproj'
dotnet publish $project --configuration Release --runtime win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:PublishTrimmed=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None -p:DebugSymbols=false --output $output

$entries = @(Get-ChildItem -LiteralPath $output -Force)
if ($entries.Count -ne 1 -or $entries[0].Name -cne $exeName -or $entries[0].PSIsContainer -or
    ($entries[0].Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    throw "Expected only $exeName in publish output; found: $($entries.Name -join ', ')"
}

$stream = $entries[0].OpenRead()
try {
    $pe = [System.Reflection.PortableExecutable.PEReader]::new($stream)
    try {
        if ($pe.PEHeaders.CoffHeader.Machine -ne [System.Reflection.PortableExecutable.Machine]::Amd64) {
            throw "Expected an x64 Windows executable: $exeName"
        }
    } finally {
        $pe.Dispose()
    }
} finally {
    $stream.Dispose()
}
Write-Output "Verified win-x64 publish: $exeName ($($entries[0].Length) bytes)."
