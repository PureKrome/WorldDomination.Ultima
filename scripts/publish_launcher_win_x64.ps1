#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    # The release version (from the tag, see get_release_version.ps1); empty keeps the placeholder in Directory.Build.props.
    [ValidatePattern('^[0-9A-Za-z.-]*$')][string]$Version = '')

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
if (!$IsWindows) {
    throw 'Publish the launcher on Windows.'
}
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$exeName = 'WorldDomination.Ultima.Launcher.Application.exe'
# GPL-3.0: LICENSE and NOTICE ship beside the exe (see the project file).
$published = @($exeName, 'LICENSE', 'NOTICE')
if (Test-Path -LiteralPath $output) {
    # A previous publish of this script (an empty folder, or one holding only files it publishes) is replaced. Anything else is refused, never deleted.
    $item = Get-Item -LiteralPath $output -Force
    $existing = if ($item.PSIsContainer) { @(Get-ChildItem -LiteralPath $output -Force) } else { $null }
    $isPreviousPublish = $item.PSIsContainer -and !($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -and
        @($existing | Where-Object { $_.PSIsContainer -or $published -cnotcontains $_.Name }).Count -eq 0
    if (!$isPreviousPublish) {
        throw "Publish output must be a new directory or a previous publish (an empty folder or one holding only $($published -join ', ')): $output"
    }
    Remove-Item -LiteralPath $output -Recurse -Force
}

# Trimmed, compressed, self-contained single file. Trim warnings are errors (Directory.Build.props), so a dirty trim fails here.
$project = Join-Path (Split-Path $PSScriptRoot -Parent) 'src/WorldDomination.Ultima.Launcher/Application/WorldDomination.Ultima.Launcher.Application.csproj'
[string[]]$versionArgument = if ($Version) { @("-p:Version=$Version") } else { @() }
dotnet publish $project --configuration Release --runtime win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:PublishTrimmed=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None -p:DebugSymbols=false @versionArgument --output $output

$entries = @(Get-ChildItem -LiteralPath $output -Force)
$unexpected = @($entries | Where-Object {
    $_.PSIsContainer -or ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $published -cnotcontains $_.Name })
if ($entries.Count -ne $published.Count -or $unexpected.Count -ne 0) {
    throw "Expected only $($published -join ', ') in publish output; found: $($entries.Name -join ', ')"
}
$exe = $entries | Where-Object Name -ceq $exeName

$stream = $exe.OpenRead()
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
Write-Output "Verified win-x64 publish: $exeName ($($exe.Length) bytes) with LICENSE and NOTICE."
