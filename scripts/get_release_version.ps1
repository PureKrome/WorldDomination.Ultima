<#
.SYNOPSIS
Turns a release tag into the version string the release builds carry: validates the shape and drops the leading v.
.DESCRIPTION
The tag must be v + MAJOR.MINOR.PATCH with an optional -prerelease (v0.1.0, v1.2.3-rc.1). The version is not committed
anywhere: Directory.Build.props holds the placeholder 0.0.0 and release CI passes this result as -Version to the publish scripts.
.PARAMETER Tag
The pushed tag, such as v0.1.0.
#>
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Tag)

$ErrorActionPreference = 'Stop'
if ($Tag -cnotmatch '^v(?<version>(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-[0-9A-Za-z][0-9A-Za-z.-]*)?)$') {
    throw "The tag '$Tag' is not a release version tag: expected v<MAJOR>.<MINOR>.<PATCH> with an optional -<prerelease>, such as v0.1.0."
}

$Matches['version']
