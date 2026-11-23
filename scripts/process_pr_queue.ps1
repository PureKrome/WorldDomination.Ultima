#Requires -Version 7.0
<#
.SYNOPSIS
Classifies open PRs to main and evaluates the technical squash-merge gate.
.DESCRIPTION
Preview (the default) only reads GitHub. -Apply adds the review label and requests an exact-commit
squash merge through scripts/gh_bot.ps1; it is for an attended operator session. Tagging never
implies approval. See docs/pr-automation.md.
#>
[CmdletBinding()]
param(
    [string[]]$TrustedReviewer = @(),
    [string[]]$RequiredCheck = @('Windows baseline', 'Linux Domain', 'macOS Domain'),
    [int]$Number,
    [string]$ExpectedHead,
    [switch]$Apply
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path $PSScriptRoot -Parent
$config = Get-Content -LiteralPath (Join-Path $root 'bot.config.json') -Raw | ConvertFrom-Json
$repo = $config.repo
$owner, $repository = $repo -split '/', 2
$botLogin = "$($config.bot.slug)[bot]"
$wrapper = Join-Path $PSScriptRoot 'gh_bot.ps1'
$fields = 'number,state,isDraft,isCrossRepository,baseRefName,baseRefOid,headRefOid,author,labels,mergeStateStatus,reviewDecision,commits'
$grace = [TimeSpan]::FromMinutes(30)
$autoTechnicalLineLimit = 200

# Paths that always need human review, even when labeled review:technical: automation and agent
# policy, build and analyzer policy, asset handling, and anything that looks save-related.
$humanPathPattern = '^(?:\.github/|\.claude/|scripts/|docker/|AGENTS\.md$|CLAUDE\.md$|bot\.config\.json$|' +
    'global\.json$|Directory\.(?:Build|Packages)\.[^/]+$|\.editorconfig$|\.git(?:ignore|attributes)$|' +
    'docs/(?:workflow|github-app|decisions|coding-standards|pr-automation)\.md$|docs/agents/)|(?i:save|persist)'
# Existing files that may be tagged review:technical without an agent's classification.
$autoTechnicalPattern = '^(?:README\.md|docs/exe/[^/]+\.md|docs/formats\.md)$'

$TrustedReviewer = @($TrustedReviewer | Where-Object { ![string]::IsNullOrWhiteSpace($_) })
$RequiredCheck = @($RequiredCheck | Where-Object { ![string]::IsNullOrWhiteSpace($_) })
if ($TrustedReviewer -contains $botLogin) {
    throw "The writing App ($botLogin) cannot be a trusted reviewer."
}
if ($Apply -and (!$TrustedReviewer.Count -or !$RequiredCheck.Count)) {
    throw 'Apply mode requires an explicit list of trusted reviewers and required checks.'
}
if (($Number -gt 0) -ne (![string]::IsNullOrWhiteSpace($ExpectedHead)) -or
    ($ExpectedHead -and $ExpectedHead -cnotmatch '^[a-f0-9]{40}$')) {
    throw 'Supply both a positive PR number and its full expected head SHA, or neither.'
}

function Read-Pr([int]$Number) {
    gh pr view $Number --repo $repo --json $fields | ConvertFrom-Json
}

function Read-Pages([string]$Endpoint) {
    $pages = gh api --paginate --slurp $Endpoint | ConvertFrom-Json -NoEnumerate
    foreach ($page in $pages) {
        $page
    }
}

function Test-ReadyPr($Pr) {
    $Pr.state -eq 'OPEN' -and !$Pr.isDraft -and !$Pr.isCrossRepository -and $Pr.baseRefName -eq 'main'
}

function Test-SamePr($Before, $After) {
    $After.headRefOid -ceq $Before.headRefOid -and $After.baseRefOid -ceq $Before.baseRefOid -and (Test-ReadyPr $After)
}

function Get-ReviewLabel($Pr, $Files) {
    if ($Pr.labels.name -contains 'review:human') {
        return 'review:human'
    }
    foreach ($file in $Files) {
        foreach ($path in @($file.filename, $file.previous_filename)) {
            if ($path -and $path -cmatch $humanPathPattern) {
                return 'review:human'
            }
        }
    }
    if ($Pr.labels.name -contains 'review:technical') {
        return 'review:technical'
    }
    $otherFiles = $Files | Where-Object { $_.status -ne 'modified' -or $_.filename -cnotmatch $autoTechnicalPattern }
    $changedLines = 0
    foreach ($file in $Files) {
        $changedLines += [int]$file.changes
    }
    if ($Files.Count -and !$otherFiles -and $changedLines -le $autoTechnicalLineLimit) {
        return 'review:technical'
    }
    return 'review:human'
}

function Read-Checks([int]$Number) {
    # gh pr checks returns 1 for failed checks and 8 for pending checks even with JSON.
    $PSNativeCommandUseErrorActionPreference = $false
    $raw = gh pr checks $Number --repo $repo --json name,bucket,completedAt
    $code = $LASTEXITCODE
    if ($code -notin 0, 1, 8 -or !$raw) {
        throw "Could not read checks for #${Number} (gh exit $code)."
    }
    $raw | ConvertFrom-Json
}

function Test-UnresolvedThreads([int]$Number) {
    $query = @'
query($owner:String!,$repo:String!,$number:Int!,$endCursor:String) {
  repository(owner:$owner,name:$repo) {
    pullRequest(number:$number) {
      reviewThreads(first:100,after:$endCursor) {
        nodes { isResolved }
        pageInfo { hasNextPage endCursor }
      }
    }
  }
}
'@
    $pages = gh api graphql --paginate --slurp -f "query=$query" -f "owner=$owner" `
        -f "repo=$repository" -F "number=$Number" | ConvertFrom-Json -NoEnumerate
    foreach ($page in $pages) {
        if ($page.errors -or !$page.data.repository.pullRequest.reviewThreads) {
            throw "Could not verify review threads for #$Number."
        }
        if ($page.data.repository.pullRequest.reviewThreads.nodes.isResolved -contains $false) {
            return $true
        }
    }
    return $false
}

function Get-MergeBlocker($Pr) {
    if (!$TrustedReviewer.Count -or !$RequiredCheck.Count) {
        return 'Configure trusted reviewers and required checks to evaluate merge eligibility.'
    }
    if (!(Test-ReadyPr $Pr) -or $Pr.mergeStateStatus -ne 'CLEAN' -or
        $Pr.reviewDecision -in 'CHANGES_REQUESTED', 'REVIEW_REQUIRED') {
        return 'Not an open, ready, clean PR to main with review requirements satisfied.'
    }
    # CI tests the head commit itself, so the squash result only matches it when the head already
    # contains main.
    $compare = gh api "repos/$repo/compare/$($Pr.baseRefName)...$($Pr.headRefOid)?per_page=1" | ConvertFrom-Json
    if ($compare.behind_by -ne 0) {
        return 'The head is behind main; update the branch so CI tests what would be merged.'
    }

    $reviews = @(Read-Pages "repos/$repo/pulls/$($Pr.number)/reviews?per_page=100")
    $latest = @{}
    foreach ($review in $reviews | Sort-Object -Property id) {
        if ($review.user.login -and $review.state -in 'APPROVED', 'CHANGES_REQUESTED', 'DISMISSED') {
            $latest[$review.user.login] = $review
        }
    }
    if ($latest.Values.state -contains 'CHANGES_REQUESTED' -or (Test-UnresolvedThreads $Pr.number)) {
        return 'There are unresolved review findings.'
    }
    $authors = @($Pr.author.login) + @($Pr.commits | ForEach-Object { $_.authors.login }) + @($botLogin)
    $approval = $latest.Values | Where-Object {
        $_.state -eq 'APPROVED' -and $_.commit_id -ceq $Pr.headRefOid -and
        $TrustedReviewer -contains $_.user.login -and $authors -notcontains $_.user.login
    } | Sort-Object -Property submitted_at | Select-Object -Last 1
    if (!$approval.submitted_at) {
        return 'Waiting for a trusted independent approval on the current head.'
    }

    $checks = @(Read-Checks $Pr.number)
    if (!$checks.Count -or ($checks | Where-Object { $_.bucket -notin 'pass', 'skipping' })) {
        return 'Waiting for passing checks.'
    }
    $required = [System.Collections.Generic.List[object]]::new()
    foreach ($name in $RequiredCheck) {
        $matchesForName = @($checks | Where-Object { $_.name -ceq $name })
        if ($matchesForName.Count -ne 1 -or $matchesForName[0].bucket -ne 'pass') {
            return "Required check must have exactly one passing result: $name"
        }
        $required.Add($matchesForName[0])
    }
    if ($required | Where-Object { !$_.completedAt -or [DateTimeOffset]$_.completedAt -eq [DateTimeOffset]::MinValue }) {
        return 'Waiting for required checks with recorded completion times.'
    }
    # Only the approval and the required checks start the grace period; gate signal runs do not.
    $gateTime = @([DateTimeOffset]$approval.submitted_at) + @($required | ForEach-Object { [DateTimeOffset]$_.completedAt })
    $readyAt = ($gateTime | Sort-Object | Select-Object -Last 1) + $grace
    if ([DateTimeOffset]::UtcNow -lt $readyAt) {
        return "Grace period ends at $($readyAt.ToUniversalTime().ToString('u'))."
    }
}

function Invoke-PrGate([int]$Number) {
    $pr = Read-Pr $Number
    if ($ExpectedHead -and $pr.headRefOid -cne $ExpectedHead) {
        return "#${Number}: CI is for a stale head; skipping."
    }
    if (!(Test-ReadyPr $pr)) {
        return "#${Number}: Skipped (not a ready same-repository PR to main)."
    }
    $files = @(Read-Pages "repos/$repo/pulls/$Number/files?per_page=100")
    $current = Read-Pr $Number
    if (!$files.Count -or $files.Count -ge 3000 -or !(Test-SamePr $pr $current)) {
        return "#${Number}: Skipped (empty, oversized, or changed during inspection)."
    }

    $label = Get-ReviewLabel $current $files
    $tagged = $current.labels.name -contains $label
    if (!$tagged) {
        "#${Number}: Tag $label."
        if ($Apply) {
            & $wrapper pr edit $Number --repo $repo --add-label $label | Out-Null
            if ($LASTEXITCODE -ne 0) {
                throw "GitHub did not tag #$Number."
            }
            # The label change raises a gate signal; merging waits for that separate evaluation.
            return
        }
    }
    if ($label -eq 'review:human') {
        return "#${Number}: Human review required; never auto-merged."
    }

    $blocker = Get-MergeBlocker $current
    if ($blocker) {
        return "#${Number}: $blocker"
    }
    if (!$tagged) {
        return "#${Number}: Gate passes, but review:technical must be applied before a merge."
    }
    $final = Read-Pr $Number
    if (!(Test-SamePr $current $final) -or $final.mergeStateStatus -ne 'CLEAN' -or
        $final.reviewDecision -ne $current.reviewDecision -or (Get-ReviewLabel $final $files) -ne 'review:technical' -or
        $final.labels.name -notcontains 'review:technical') {
        return "#${Number}: Gate changed; skipping."
    }

    "#${Number}: Eligible for squash merge ($($final.headRefOid))."
    if ($Apply) {
        $result = & $wrapper api "repos/$repo/pulls/$Number/merge" -X PUT `
            -f merge_method=squash -f "sha=$($final.headRefOid)" | ConvertFrom-Json
        if (!$result.merged) {
            throw "GitHub did not merge #${Number}: $($result.message)"
        }
        "#${Number}: Squash-merged as $($result.sha)."
    }
}

$numbers = if ($Number -gt 0) {
    $Number
} else {
    gh pr list --repo $repo --base main --state open --limit 100 --json number --jq '.[].number'
}
foreach ($item in $numbers) {
    Invoke-PrGate ([int]$item)
}
