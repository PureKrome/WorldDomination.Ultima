# GitHub App identity for agent access

For `PureKrome/WorldDomination.Ultima`, agents must make GitHub API writes as the
`purekrome-agent` GitHub App. The human's `gh` login is for the human only: agents, bots and
subagents never use it, for reads or writes. Use PowerShell 7 and GitHub CLI through the wrapper:

```powershell
pwsh -NoProfile -File .\scripts\gh_bot.ps1 issue create --repo PureKrome/WorldDomination.Ultima --title "Title" --body "Description"
```

Use the wrapper for all GitHub access, reads and writes, including `gh api`, issue and PR changes,
comments, reviews, labels, Actions operations, and merges. A bare `gh` command is the human's;
agents never run one. Git commits and pushes retain the human's Git identity.
If the wrapper or app permissions fail, stop and report the failure; never
retry a write as the human or use another tool with human credentials.

The wrapper loads the non-secret app ID, slug, and repository from
[`bot.config.json`](../bot.config.json). It signs an app JWT with the local
private key and requests an installation token limited to this repository. On
Windows, it encrypts the cached token using the current user's Windows account
and reuses it for at most 50 minutes, stopping at least five minutes before
GitHub's expiry. GitHub's token remains valid until its own expiry or revocation,
even after the local reuse period. On macOS and Linux, it requests a fresh token
for each invocation. It runs `gh` with an isolated configuration directory so
it cannot fall back to the stored `gh` login.

## Local setup

Install the app on the repository and grant only the permissions needed for the
requested work. Save its private key outside the repository in a location
restricted to your account. Do not share the key, JWT, or installation token
in chat, logs, or repository files.

Set `PUREKROME_AGENT_KEY` to the private key's absolute path, or create
`~/.purekrome-agent/config.json` with the following content, replacing the
example path with your local path:

```json
{ "keyPath": "C:\\secure\\purekrome-agent.pem" }
```

On macOS and Linux, use the corresponding absolute local path. This local
configuration file contains a path, not the key itself, and must stay outside
the repository. The Windows token cache is stored alongside it as `token.cache`;
other processes running as your Windows user can decrypt it. Move keys out of
Downloads and restrict their file permissions.

To check installation access without making a write:

```powershell
pwsh -NoProfile -File .\scripts\gh_bot.ps1 api /installation/repositories --jq '.repositories[].full_name'
```

## Publishing a branch as the app

`gh_bot.ps1` gives only `gh` the installation token, so `git push` cannot run as the app. When a worker must not push
with the human's git credentials, publish local commits through the Git Data API (the app needs Contents read/write):

```powershell
# Dry run: shows the files each commit would change and checks the remote head. Nothing is written.
./scripts/Publish-BotBranch.ps1 -Branch orchestrator/example/topic -Commit abc1234,def5678 -WhatIf

# Publish (omit -Commit to publish HEAD). Add -UpdateLocalRef to rebuild the commits locally and move
# refs/remotes/origin/<branch>; then `git reset --keep <sha>` brings the local branch level.
./scripts/Publish-BotBranch.ps1 -Branch orchestrator/example/topic -Commit abc1234,def5678 -UpdateLocalRef
```

[`Publish-BotBranch.ps1`](../scripts/Publish-BotBranch.ps1) makes one remote commit per local commit (same message,
author and committer are the app), fast-forward only. It stops before writing if the remote head is not the local parent
of the first commit (or `-ExpectedHead`), and it refuses merge and root commits. A branch that does not exist yet is
created from `-Base` (default `main`). It never runs `git push` or `git fetch`. Changes under `.github/workflows` also
need the app's Workflows permission. Open the pull request afterwards with `gh_bot.ps1 pr create`.

Repository instructions are behavioral guardrails, not a security boundary.
Other tools, direct shell commands, or Git credentials may still use the
human's identity. Configure host-level tool permissions and review approvals
separately; do not assume the wrapper prevents bypasses or prevents a process
running as your account from accessing the key.
