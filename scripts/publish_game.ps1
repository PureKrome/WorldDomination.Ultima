#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('win-x64', 'linux-x64', 'osx-arm64', 'osx-x64')][string]$Runtime,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [ValidateSet('One', 'Two')][string]$Game = 'One',
    # The release version (from the tag, see get_release_version.ps1); empty keeps the placeholder in Directory.Build.props.
    [ValidatePattern('^[0-9A-Za-z.-]*$')][string]$Version = ''
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$baseName = "WorldDomination.Ultima.$Game.Application"
$exeName = if ($Runtime -eq 'win-x64') { "$baseName.exe" } else { $baseName }
# GPL-3.0: LICENSE and NOTICE ship beside the exe; Ultima I also ships its options descriptor (see the project files).
$published = @($exeName, 'LICENSE', 'NOTICE')
if ($Game -eq 'One') {
    $published += 'ultima1.options.json'
}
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

$project = Join-Path (Split-Path $PSScriptRoot -Parent) "src/WorldDomination.Ultima.$Game/Application/$baseName.csproj"
[string[]]$versionArgument = if ($Version) { @("-p:Version=$Version") } else { @() }
dotnet publish $project --configuration Release --runtime $Runtime --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None -p:DebugSymbols=false @versionArgument --output $output

$entries = @(Get-ChildItem -LiteralPath $output -Force)
$unexpected = @($entries | Where-Object {
    $_.PSIsContainer -or ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $published -cnotcontains $_.Name })
if ($entries.Count -ne $published.Count -or $unexpected.Count -ne 0) {
    throw "Expected only $($published -join ', ') in publish output; found: $($entries.Name -join ', ')"
}
$exe = $entries | Where-Object Name -ceq $exeName

# Header check from the magic bytes: PE amd64, ELF x86-64, Mach-O arm64 or x86_64.
$head = [byte[]]::new(4096)
$stream = $exe.OpenRead()
try {
    $read = $stream.Read($head, 0, $head.Length)
} finally {
    $stream.Dispose()
}
$header = switch -Wildcard ($Runtime) {
    'win-x64' {
        $pe = [BitConverter]::ToInt32($head, 0x3C)
        if ($read -lt 0x40 -or $pe -lt 0 -or $pe + 6 -gt $read -or [BitConverter]::ToUInt32($head, $pe) -ne 0x00004550 -or
            [BitConverter]::ToUInt16($head, $pe + 4) -ne 0x8664) {
            throw "Expected a PE amd64 (x64 Windows) executable: $exeName"
        }
        'PE amd64'
    }
    'linux-x64' {
        # 0x7F 'ELF', class 2 (64-bit), little-endian, e_machine (offset 18) 0x3E.
        if ($read -lt 20 -or [BitConverter]::ToUInt32($head, 0) -ne 0x464C457F -or $head[4] -ne 2 -or $head[5] -ne 1 -or
            [BitConverter]::ToUInt16($head, 18) -ne 0x3E) {
            throw "Expected an ELF x86-64 executable: $exeName"
        }
        'ELF x86-64'
    }
    'osx-*' {
        # 64-bit little-endian Mach-O (bytes CF FA ED FE), cputype at offset 4: 0x0100000C arm64, 0x01000007 x86_64.
        $arch = if ($Runtime -eq 'osx-arm64') { 'arm64' } else { 'x86_64' }
        $expected = if ($arch -eq 'arm64') { 0x0100000C } else { 0x01000007 }
        if ($read -lt 8 -or [BitConverter]::ToUInt32($head, 0) -ne 4277009103 -or [BitConverter]::ToUInt32($head, 4) -ne $expected) {
            throw "Expected a Mach-O $arch executable: $exeName"
        }
        "Mach-O $arch"
    }
}

# macOS only runs a binary whose pages are signed, and the linker's signature is lost once a bundle is rewritten:
# sign ad hoc. Nothing outside macOS can do it.
$signed = 'not signed (codesign exists only on macOS)'
if ($Runtime -like 'osx-*') {
    if ($IsMacOS) {
        codesign --force --sign - $exe.FullName
        codesign --verify --verbose $exe.FullName
        $signed = 'ad-hoc signed'
    } else {
        Write-Output "Skipping ad-hoc codesign: not running on macOS. Run 'codesign --force --sign - $exeName' on a Mac before use."
    }
}
Write-Output "Verified $Runtime publish: $exeName ($($exe.Length) bytes, $header, $signed) with $($published[1..($published.Count - 1)] -join ', ')."
