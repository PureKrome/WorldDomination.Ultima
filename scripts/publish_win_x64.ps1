#Requires -Version 7.0
# Kept for existing callers; the work is in publish_game.ps1.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$OutputDirectory)

& (Join-Path $PSScriptRoot 'publish_game.ps1') -Runtime win-x64 -OutputDirectory $OutputDirectory
