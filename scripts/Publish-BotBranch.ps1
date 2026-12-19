#Requires -Version 7.0
<#
.SYNOPSIS
Publishes local commits to a remote branch as the GitHub App, through the Git Data API.

.DESCRIPTION
Workers must not push with the human's git credentials, and scripts/gh_bot.ps1 only gives `gh` an
installation token (it never reaches `git`). This script turns each local commit into one remote
commit made by the app: it uploads the changed files as blobs, builds a tree on the remote head,
creates the commit and moves the branch ref. Every GitHub call goes through scripts/gh_bot.ps1; it
never runs `git push` or `git fetch` and never uses human credentials.

Safety rules:
  * Fast-forward only. The ref is created, or updated with force=false; a moved branch fails.
  * The remote head must equal -ExpectedHead (default: the local parent of the first commit) or the
    script stops before writing anything.
  * -Commit must be a chain of single-parent commits, oldest first. Merge commits, root commits and
    submodule entries are refused.
  * One remote commit per local commit, with the same message. Author and committer are the app.
  * When the remote tree has the same hash as the local tree, the objects are known to agree; -UpdateLocalRef
    then rebuilds the exact remote commit objects locally and moves refs/remotes/origin/<Branch>
    (no network, no human credentials), so `git reset --keep <sha>` brings the local branch level.

A branch that does not exist yet is created from the head of -Base (default `main`), and the commits'
file changes are applied on top of it.

Limits: file changes are copied from the local commits as they are (renames become a delete plus an
add; files over the API's size limit are not supported). Changes under .github/workflows need the
app's Workflows permission, so the API call fails if the app does not have it. Nothing else is touched.

.EXAMPLE
./scripts/Publish-BotBranch.ps1 -Branch orchestrator/example/topic -Commit abc1234,def5678 -WhatIf

.EXAMPLE
./scripts/Publish-BotBranch.ps1 -Branch orchestrator/example/topic          # publishes HEAD
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    # Remote branch to publish to, without refs/heads/.
    [Parameter(Mandatory)][string]$Branch,

    # Local commits to publish, oldest first. Default: HEAD.
    [string[]]$Commit = @('HEAD'),

    # Branch the new remote branch starts from when -Branch does not exist yet.
    [string]$Base = 'main',

    # The remote head the first commit must build on. Default: the local parent of the first commit
    # (for an existing branch), or the current head of -Base (for a new branch).
    [string]$ExpectedHead,

    # Rebuild the published commit objects locally and move refs/remotes/origin/<Branch> to the new head.
    [switch]$UpdateLocalRef
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$bot = Join-Path $PSScriptRoot 'gh_bot.ps1'
$config = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\bot.config.json') -Raw | ConvertFrom-Json
$repo = $config.repo

function Invoke-Bot {
    param([string[]]$BotArgs, [object]$Body)
    $inputFile = $null
    try {
        $callArgs = $BotArgs
        if ($null -ne $Body) {
            $inputFile = Join-Path ([IO.Path]::GetTempPath()) "publish-bot-$([Guid]::NewGuid().ToString('N')).json"
            [IO.File]::WriteAllText($inputFile, ($Body | ConvertTo-Json -Depth 10 -Compress), [Text.UTF8Encoding]::new($false))
            $callArgs = $BotArgs + @('--input', $inputFile)
        }
        $output = & pwsh -NoProfile -File $bot @callArgs 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw "gh_bot.ps1 $($BotArgs -join ' ') failed: $($output -join ' ')"
        }
        $text = ($output -join "`n").Trim()
        if ($text) { return $text | ConvertFrom-Json }
    }
    finally {
        if ($inputFile -and (Test-Path -LiteralPath $inputFile)) { Remove-Item -LiteralPath $inputFile -Force }
    }
}

function Get-GitBytes {
    param([string[]]$GitArgs)
    $info = [Diagnostics.ProcessStartInfo]::new('git')
    foreach ($a in $GitArgs) { $info.ArgumentList.Add($a) }
    $info.RedirectStandardOutput = $true
    $info.UseShellExecute = $false
    $process = [Diagnostics.Process]::Start($info)
    $buffer = [IO.MemoryStream]::new()
    $process.StandardOutput.BaseStream.CopyTo($buffer)
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "git $($GitArgs -join ' ') failed." }
    return , $buffer.ToArray()
}

function Get-Git {
    $output = & git @args
    if ($LASTEXITCODE -ne 0) { throw "git $($args -join ' ') failed." }
    return $output
}

# --- Local checks (no network) ---------------------------------------------------------------------------------
$commits = @($Commit | ForEach-Object { (Get-Git rev-parse --verify "$_^{commit}").Trim() })
$changes = @{}
$previous = $null
foreach ($sha in $commits) {
    $parents = @((Get-Git rev-list --parents -n 1 $sha) -split ' ')
    if ($parents.Count -ne 2) { throw "Commit $sha is a merge or root commit; only single-parent commits can be published." }
    if ($previous -and $parents[1] -ne $previous) { throw "Commit $sha is not a child of $previous; pass an ordered chain, oldest first." }
    $raw = [Text.Encoding]::UTF8.GetString((Get-GitBytes @('diff-tree', '-r', '-z', '--no-renames', '--raw', '--no-commit-id', $parents[1], $sha)))
    $tokens = @($raw -split "`0" | Where-Object { $_ -ne '' })
    $list = [Collections.Generic.List[object]]::new()
    for ($i = 0; $i -lt $tokens.Count; $i += 2) {
        $fields = $tokens[$i].TrimStart(':') -split ' '
        $entry = [pscustomobject]@{ OldMode = $fields[0]; Mode = $fields[1]; Sha = $fields[3]; Status = $fields[4]; Path = $tokens[$i + 1] }
        if ($entry.Mode -eq '160000' -or $entry.OldMode -eq '160000') { throw "Submodule entry '$($entry.Path)' in $sha is not supported." }
        $list.Add($entry)
    }
    $changes[$sha] = $list
    $previous = $sha
}
$firstParent = (Get-Git rev-parse "$($commits[0])^").Trim()

# --- Remote head (read-only) -----------------------------------------------------------------------------------
$refs = @(Invoke-Bot -BotArgs @('api', "repos/$repo/git/matching-refs/heads/$Branch") | Where-Object { $_.ref -eq "refs/heads/$Branch" })
$exists = $refs.Count -gt 0
if ($exists) {
    $head = $refs[0].object.sha
    $expected = if ($ExpectedHead) { $ExpectedHead } else { $firstParent }
    if ($head -ne $expected) {
        throw "Remote head of '$Branch' is $head but the first commit builds on $expected. Nothing was written."
    }
}
else {
    $head = (Invoke-Bot -BotArgs @('api', "repos/$repo/git/ref/heads/$Base")).object.sha
    if ($ExpectedHead -and $head -ne $ExpectedHead) { throw "Head of '$Base' is $head, not $ExpectedHead. Nothing was written." }
    if ($head -ne $firstParent) {
        Write-Warning "'$Branch' is new. It starts from $Base at $head, not the local parent $firstParent; the changed files are applied on top of it."
    }
}

if (-not $PSCmdlet.ShouldProcess("$repo $Branch", "publish $($commits.Count) commit(s) from $head")) {
    foreach ($sha in $commits) {
        Write-Output "$sha would change: $(($changes[$sha] | ForEach-Object { "$($_.Status) $($_.Path)" }) -join '; ')"
    }
    return
}

# --- Publish, one remote commit per local commit ---------------------------------------------------------------
$published = [Collections.Generic.List[object]]::new()
$branchExists = $exists
foreach ($sha in $commits) {
    $baseTree = (Invoke-Bot -BotArgs @('api', "repos/$repo/git/commits/$head")).tree.sha
    $entries = foreach ($change in $changes[$sha]) {
        if ($change.Status -eq 'D') {
            @{ path = $change.Path; mode = $change.OldMode; type = 'blob'; sha = $null }
        }
        else {
            $bytes = Get-GitBytes @('cat-file', 'blob', $change.Sha)
            $blob = Invoke-Bot -BotArgs @('api', '-X', 'POST', "repos/$repo/git/blobs") -Body @{ content = [Convert]::ToBase64String($bytes); encoding = 'base64' }
            @{ path = $change.Path; mode = $change.Mode; type = 'blob'; sha = $blob.sha }
        }
    }
    $tree = Invoke-Bot -BotArgs @('api', '-X', 'POST', "repos/$repo/git/trees") -Body @{ base_tree = $baseTree; tree = @($entries) }
    $message = ((Get-Git log -1 --format=%B $sha) -join "`n").TrimEnd() + "`n"
    $created = Invoke-Bot -BotArgs @('api', '-X', 'POST', "repos/$repo/git/commits") -Body @{ message = $message; tree = $tree.sha; parents = @($head) }
    if ($branchExists) {
        $null = Invoke-Bot -BotArgs @('api', '-X', 'PATCH', "repos/$repo/git/refs/heads/$Branch") -Body @{ sha = $created.sha; force = $false }
    }
    else {
        $null = Invoke-Bot -BotArgs @('api', '-X', 'POST', "repos/$repo/git/refs") -Body @{ ref = "refs/heads/$Branch"; sha = $created.sha }
        $branchExists = $true
    }
    $localTree = (Get-Git rev-parse "$sha^{tree}").Trim()
    $published.Add([pscustomobject]@{ Local = $sha; Remote = $created.sha; Tree = $tree.sha; SameTree = ($tree.sha -eq $localTree) })
    $head = $created.sha
}

# --- Optional: bring the local object database and remote-tracking ref level ------------------------------------
if ($UpdateLocalRef) {
    foreach ($item in $published) {
        if (-not $item.SameTree) {
            Write-Warning "Remote tree of $($item.Remote) differs from the local tree of $($item.Local) (new branch on a newer base); local objects not rebuilt."
            break
        }
        $remote = Invoke-Bot -BotArgs @('api', "repos/$repo/git/commits/$($item.Remote)")
        $payload = $remote.verification.payload
        if (-not $payload) { Write-Warning "No payload for $($item.Remote); local objects not rebuilt."; break }
        $rawCommit = $payload
        if ($remote.verification.signature) {
            $signature = @($remote.verification.signature.TrimEnd("`n") -split "`n" | ForEach-Object { " $_" })
            $split = $payload.IndexOf("`n`n")
            $rawCommit = $payload.Substring(0, $split) + "`ngpgsig" + $signature[0] + "`n" + ($signature[1..($signature.Count - 1)] -join "`n") + "`n " + $payload.Substring($split)
        }
        $file = Join-Path ([IO.Path]::GetTempPath()) "publish-bot-commit-$([Guid]::NewGuid().ToString('N')).txt"
        try {
            [IO.File]::WriteAllText($file, $rawCommit, [Text.UTF8Encoding]::new($false))
            $hash = (Get-Git hash-object -t commit -w $file).Trim()
        }
        finally { Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue }
        if ($hash -ne $item.Remote) { Write-Warning "Rebuilt commit hash $hash does not match $($item.Remote); local ref not moved."; break }
        Get-Git update-ref "refs/remotes/origin/$Branch" $item.Remote | Out-Null
    }
}

foreach ($item in $published) {
    Write-Output "$($item.Local) -> $($item.Remote) (tree $($item.Tree)$(if ($item.SameTree) { ', same as local' } else { ', differs from local' }))"
}
if ($UpdateLocalRef) {
    Write-Output "If the local branch should follow the remote, run: git reset --keep $head"
}
