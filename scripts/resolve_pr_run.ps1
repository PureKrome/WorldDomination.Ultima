#Requires -Version 7.0
<#
.SYNOPSIS
Binds a GitHub Actions event to at most one same-repository PR and its exact tested head commit.
.DESCRIPTION
Prints `key=value` lines for $GITHUB_OUTPUT: mode (single, sweep or skip), source, number, head
and reason. Run it from trusted default-branch code; the event payload is read only as data.
Failed, cancelled, fork, ambiguous, stale or unrecognized runs resolve to `skip`.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$EventName,
    [Parameter(Mandatory)][string]$EventPath,
    [Parameter(Mandatory)][string]$Repository
)

$ErrorActionPreference = 'Stop'

# Workflows allowed to start the follow-up, keyed by path. The name must match too, so a renamed
# or added workflow cannot impersonate one of them.
$sources = @{
    '.github/workflows/pr-ci.yml'          = @{ Name = 'PR CI'; Source = 'ci'; Events = @('pull_request') }
    '.github/workflows/pr-gate-signal.yml' = @{
        Name = 'PR gate signal'; Source = 'signal'; Events = @('pull_request', 'pull_request_review')
    }
}

function Write-Result([string]$Mode, [string]$Reason, [string]$Source = '', [string]$Number = '', [string]$Head = '') {
    "mode=$Mode"
    "source=$Source"
    "number=$Number"
    "head=$Head"
    "reason=$Reason"
}

if ($EventName -in 'schedule', 'workflow_dispatch') {
    Write-Result 'sweep' "Evaluate every open PR ($EventName)."
    return
}
if ($EventName -cne 'workflow_run') {
    Write-Result 'skip' "Unsupported event: $EventName."
    return
}

$run = (Get-Content -LiteralPath $EventPath -Raw | ConvertFrom-Json).workflow_run
$definition = if ($run.path) { $sources[[string]$run.path] }
if (!$definition -or $run.name -cne $definition.Name -or $definition.Events -cnotcontains $run.event) {
    Write-Result 'skip' 'The triggering run is not a recognized PR CI or gate signal run.'
    return
}
if ($run.conclusion -cne 'success') {
    Write-Result 'skip' "The triggering run did not succeed ($($run.conclusion))."
    return
}

$prs = @($run.pull_requests | Where-Object { $_ })
if ($run.repository.full_name -cne $Repository -or $run.head_repository.full_name -cne $Repository) {
    Write-Result 'skip' 'The run is not from a same-repository branch.'
    return
}
if ($prs.Count -ne 1) {
    Write-Result 'skip' "The run is bound to $($prs.Count) PRs; exactly one is required."
    return
}

$pr = $prs[0]
if ($pr.base.ref -cne 'main' -or $pr.base.repo.id -ne $run.repository.id -or $pr.head.repo.id -ne $run.repository.id) {
    Write-Result 'skip' 'The PR is not a same-repository PR to main.'
    return
}
if ([string]$pr.head.sha -cnotmatch '^[0-9a-f]{40}$' -or $pr.head.sha -cne $run.head_sha) {
    Write-Result 'skip' 'The run did not test the PR head commit.'
    return
}
if (($pr.number -isnot [long] -and $pr.number -isnot [int]) -or $pr.number -lt 1) {
    Write-Result 'skip' 'The PR number is invalid.'
    return
}

Write-Result 'single' "Bound to #$($pr.number) at $($pr.head.sha)." $definition.Source "$($pr.number)" $pr.head.sha
