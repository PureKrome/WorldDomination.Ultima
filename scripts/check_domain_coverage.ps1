#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ReportPath,
    [string]$AssemblyName = 'WorldDomination.Ultima.One.Domain')

$ErrorActionPreference = 'Stop'
$minimumPercent = 90
[xml]$report = Get-Content -LiteralPath $ReportPath -Raw
$domain = $AssemblyName
$packages = @($report.SelectNodes('/coverage/packages/package'))
if ($packages.Count -ne 1 -or $packages[0].GetAttribute('name') -cne $domain) {
    throw "Expected a Cobertura report for $domain alone."
}

# Use exact counts, not the rounded display percentage, for the gate.
[long]$covered = 0
[long]$valid = 0
if (![long]::TryParse($report.coverage.GetAttribute('lines-covered'), [ref]$covered) -or
    ![long]::TryParse($report.coverage.GetAttribute('lines-valid'), [ref]$valid) -or
    $valid -le 0 -or $covered -lt 0 -or $covered -gt $valid) {
    throw 'The Domain coverage report has missing or invalid line counts.'
}

$percent = 100d * $covered / $valid
$message = 'Domain line coverage: {0:F2}% ({1}/{2} lines); minimum {3}%.' -f $percent, $covered, $valid, $minimumPercent
Write-Output $message
if ($env:GITHUB_STEP_SUMMARY) {
    Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Value $message -Encoding utf8
}
if ($percent -lt $minimumPercent) {
    throw 'Domain line coverage is below the minimum.'
}
