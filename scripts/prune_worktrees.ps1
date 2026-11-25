#Requires -Version 7.0
<#
.SYNOPSIS
Removes the worktrees, and their branches, whose work has already landed on main.

.DESCRIPTION
A worktree counts as landed when its HEAD is an ancestor of main, or when it holds a single
commit whose subject is already a commit subject on main (the squashed commit of
docs/workflow.md, landed again after a rebase). Worktrees with uncommitted changes or
unlanded commits, the main checkout and the current directory are skipped, as is a worktree
that has never been worked in (its HEAD reflog holds only its creation) and was created under
an hour ago: it may be new work that has not started editing. Use -WhatIf to list what would
be removed.
#>
[CmdletBinding(SupportsShouldProcess)]
param()

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$minimumAge = [TimeSpan]::FromHours(1)

function Invoke-Git {
    param([Parameter(Mandatory)][string]$Directory, [Parameter(Mandatory)][string[]]$Arguments)
    $output = & git -C $Directory @Arguments 2>&1
    [pscustomobject]@{ Code = $LASTEXITCODE; Output = @($output | ForEach-Object { "$_" }) }
}

$porcelain = Invoke-Git $PWD.Path @('worktree', 'list', '--porcelain')
if ($porcelain.Code -ne 0) {
    throw "git worktree list failed: $($porcelain.Output -join ' ')"
}

$worktrees = [System.Collections.Generic.List[hashtable]]::new()
$current = $null
foreach ($line in $porcelain.Output + '') {
    if ($line -like 'worktree *') {
        $current = @{ Path = [IO.Path]::GetFullPath($line.Substring(9)); Branch = $null; Head = $null }
    }
    elseif ($line -like 'HEAD *') { $current.Head = $line.Substring(5) }
    elseif ($line -like 'branch refs/heads/*') { $current.Branch = $line.Substring(18) }
    elseif ($line -eq '' -and $current) { $worktrees.Add($current); $current = $null }
}

# The first entry is the main checkout; every git call below runs there.
$main = $worktrees[0].Path
$mainSubjects = [System.Collections.Generic.HashSet[string]]::new(
    [string[]](Invoke-Git $main @('log', 'main', '--format=%s')).Output, [StringComparer]::Ordinal)
$here = [IO.Path]::GetFullPath($PWD.Path).TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar

$results = foreach ($worktree in $worktrees | Select-Object -Skip 1) {
    $path = $worktree.Path
    $name = $worktree.Branch ?? "(detached $($worktree.Head.Substring(0, 7)))"
    $reason = $null

    if (-not (Test-Path -LiteralPath $path)) {
        $reason = 'folder missing; git worktree prune clears it'
    }
    elseif ($here.StartsWith($path.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        $reason = 'current directory'
    }
    elseif ((Invoke-Git $path @('status', '--porcelain')).Output.Count -gt 0) {
        $reason = 'uncommitted changes'
    }
    else {
        $landed = (Invoke-Git $main @('merge-base', '--is-ancestor', $worktree.Head, 'main')).Code -eq 0
        if ($landed) {
            # A worktree just made from main looks landed too. Its HEAD reflog holds only the creation entry, while a
            # landed one also records its commits, rebase or reset; leave unused ones alone for their first hour.
            $reflog = (Invoke-Git $path @('reflog', '--format=%gs', 'HEAD')).Output | Where-Object { $_ }
            $gitDir = (Invoke-Git $path @('rev-parse', '--absolute-git-dir')).Output | Select-Object -First 1
            if (@($reflog).Count -le 1 -and (Get-Date) - (Get-Item -LiteralPath $gitDir).CreationTime -lt $minimumAge) {
                $reason = 'unused and created under an hour ago'
            }
        }
        else {
            $ahead = (Invoke-Git $main @('rev-list', "main..$($worktree.Head)")).Output
            $subject = (Invoke-Git $main @('log', '-1', '--format=%s', $worktree.Head)).Output | Select-Object -First 1
            $landed = $ahead.Count -eq 1 -and $mainSubjects.Contains($subject)
        }
        if (-not $landed) {
            $reason = 'not landed on main'
        }
        elseif ($reason) {
            $landed = $false
        }
    }

    if ($reason) {
        [pscustomobject]@{ Action = 'Skipped'; Worktree = $path; Branch = $name; Reason = $reason }
        continue
    }

    if (-not $PSCmdlet.ShouldProcess("$path ($name)", 'Remove landed worktree and branch')) {
        [pscustomobject]@{ Action = 'WouldRemove'; Worktree = $path; Branch = $name; Reason = 'landed' }
        continue
    }

    $removed = Invoke-Git $main @('worktree', 'remove', $path)
    if ($removed.Code -ne 0) {
        [pscustomobject]@{ Action = 'Failed'; Worktree = $path; Branch = $name; Reason = $removed.Output -join ' ' }
        continue
    }
    if ($worktree.Branch) {
        $null = Invoke-Git $main @('branch', '-D', $worktree.Branch)
    }
    [pscustomobject]@{ Action = 'Removed'; Worktree = $path; Branch = $name; Reason = 'landed' }
}

if (-not $WhatIfPreference) {
    $null = Invoke-Git $main @('worktree', 'prune')
}

$results | Format-Table -Property Action, Branch, Reason, Worktree -Wrap
