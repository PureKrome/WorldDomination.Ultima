# GitHub App identity for agent writes

For `PureKrome/WorldDomination.Ultima`, agents must make GitHub API writes as the
`purekrome-agent` GitHub App, not as the human's `gh` login. Use PowerShell 7
and GitHub CLI:

```powershell
pwsh -NoProfile -File .\scripts\gh_bot.ps1 issue create --repo PureKrome/WorldDomination.Ultima --title "Title" --body "Description"
```

Use the wrapper for all GitHub writes, including `gh api`, issue and PR changes,
comments, reviews, labels, Actions operations, and merges. Normal `gh` reads
may use the human login. Git commits and pushes retain the human's Git identity.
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

Repository instructions are behavioral guardrails, not a security boundary.
Other tools, direct shell commands, or Git credentials may still use the
human's identity. Configure host-level tool permissions and review approvals
separately; do not assume the wrapper prevents bypasses or prevents a process
running as your account from accessing the key.
