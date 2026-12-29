# Security Review

Independent final check for changes that touch a trust boundary. Review the squashed commit
(`git show main..HEAD`) in the author's worktree and report pass or fail; never edit it, never commit,
never publish. Keep the review proportionate: this is a single-player offline game, a launcher and
a set of local tools, not a service. Report only what a change could actually cause, with the file
and line and a concrete failure scenario. Do not invent threats, and do not repeat what the
[non-negotiables](../../AGENTS.md#non-negotiables) already forbid unless the change breaks them.

## When it runs

Run it when the change touches any of: file or process I/O (game files, saves, sidecars, `settings.json`,
the launcher's process start and `--check` JSON), parsing of any external bytes or JSON, the
save, backup or transfer paths, packaging and publish scripts, `.github/` workflows, Docker or
Ghidra tooling, PowerShell or other scripts, or `Directory.Packages.props` and other dependencies.
A change with none of these (a Domain rule, a table, text, docs) skips it and says so in the
issue comment.

## Checklist

1. **Assets and secrets.** No original game file, EXE-derived export (`analysis/ghidra-out/`, `analysis/ultima2/ghidra-out/`, analysis
   copies), live save, key, token or cached token is committed, bundled, logged, uploaded or
   written into the repository. Original data stays user-supplied ([U1-03](../decisions/epics.md#rules-for-every-epic)).
2. **Install and save safety.** Nothing writes into the game install. Saves follow
   [U1-07](../ultima1/decisions.md#u1-07-m1-save-storage): safe write (temporary file then replace), backups,
   refusal rather than fallback on an unsafe path. Copied or foreign records are validated before they
   become playable, and unknown sidecar content is never trusted.
3. **Untrusted input.** Every length, count, index and offset read from a data file, save, sidecar or
   JSON is bounds-checked before use; a short, corrupt or hostile file fails with a clear error, never
   an exception from deep inside the game or an out-of-range read. No `unsafe` code or `stackalloc` of
   an input-controlled size without a bound. JSON uses the source-generated contexts and rejects what
   it cannot map.
4. **Paths and processes.** `--game-dir`, `--save-dir`, names from files and case-insensitive
   resolution (`GameFileResolver`) cannot escape their folder (`..`, rooted names, links) or pick the
   wrong file silently. Child processes (the launcher) get an argument list, not a shell string, and
   only the programs the launcher is meant to start.
5. **Dependencies and supply chain.** New or updated packages are justified, central in
   `Directory.Packages.props`, from a trusted source and not known-vulnerable (`dotnet list package
   --vulnerable --include-transitive` when it can run). No new network access in the game or launcher.
6. **Scripts and automation.** PowerShell and shell scripts quote and validate their inputs, never
   evaluate untrusted text, never print secrets, and mount game folders read-only. Workflows keep
   least-privilege `permissions:`, avoid `pull_request_target` with untrusted code, pin actions to
   a commit or trusted version, and take no secrets from forks. GitHub writes go through the
   [App wrapper](../github-app.md) only.
7. **Information exposure.** Error and startup messages, `--check` output and logs show paths and
   names the player needs, and no tokens, user names beyond the local path, or host details.

## Report

One line first: `PASS`, `PASS with notes` or `FAIL`. Then, per finding: severity (`blocker`, `should fix`,
`note`), `file:line`, what goes wrong and with what input, and the smallest fix. Say which checklist
items you could not verify (for example "package audit needs network"). A `blocker` or any change to
save safety or the install-write rules needs `review:human` before landing.
