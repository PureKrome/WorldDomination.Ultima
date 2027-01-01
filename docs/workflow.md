# Issue workflow

Each issue is built in its own Git worktree and lands on `main` as one squashed commit, without a
pull request. The gates below run locally;
nothing else checks a commit before it reaches `main`. The [PR automation](pr-automation.md) stays in
the repository, dormant, for a possible return to pull requests.

## Claiming work

- The [M1 tracker](https://github.com/PureKrome/WorldDomination.Ultima/issues/1) and native GitHub issue dependencies control the queue. Read the issue, confirm its blockers and asset needs, and claim a `status:ready` issue before editing. Replace `status:ready` with `status:in-progress` and record the session, branch and expected files.
- An issue waiting on the owner lists each open question under `## Questions needing a decision` (numbered Q1, Q2, ..., each with context, options and an `Answer` line) and carries the `question` label as well as `status:blocked`. Do not start work on it until every answer is recorded. Then remove `question` and record each answer on the issue or in [decisions.md](decisions.md).
- New issues come from the issue forms in `.github/ISSUE_TEMPLATE` (an Ultima I, Ultima II or launcher bug form, and an enhancement form), which set `bug` or `enhancement` and the game label when the issue is created. Nothing in GitHub Actions labels issues (the automation is read-only, see [PR automation](pr-automation.md)); the epic orchestrator adds any missing label when it triages, and never replies or closes without the human.
- Every code or docs change is made in a new Git worktree created from `main`, one per issue: `git worktree add .claude/worktrees/<name> -b <branch> main`. Never commit in the main checkout, never switch its branch, and never edit another agent's worktree.
- Before creating a worktree, run `./scripts/prune_worktrees.ps1` from the main checkout. It removes every clean worktree, and its branch, that has already landed on `main`, including other agents' landed worktrees. It skips anything with uncommitted or unlanded work, the current directory, and any worktree that has never been worked in and is under an hour old (`-WhatIf` lists without removing).

## Review gates

- Technical changes (an evidence-backed port, test or docs slice) need no human review. The author still verifies the work against the issue's acceptance checks, and the [final checks](#final-checks) must pass.
- `review:human`: game design/balance, intentional DOS deviations, ambiguous behavior with player impact, UX design, save safety decisions, and changes to this workflow, agent roles or build configuration require explicit human approval **before** landing. Stop and ask; do not land and ask afterwards. Mixed changes use the stricter gate. Lack of evidence is a blocker, not permission to invent behavior.

## Landing on main

Run these steps from the issue's worktree once its acceptance checks are met. Commits inside the
worktree can be as rough as needed; only the squashed commit reaches `main`.

1. Rebase onto the local `main`: `git rebase main`. Do this first; squashing without it would undo
   other work that landed on `main` meanwhile.
2. Squash the branch into one commit on top of `main`:
   `git reset --soft main`, then `git commit` with a message that follows the
   [commit-message rules](#commit-messages).
3. Run the [final checks](#final-checks) on the squashed commit. Every check must pass. To fix a
   finding, amend the squashed commit in the worktree and run the failed checks again.
4. Move `main` to the squashed commit. Never create a merge commit; if this fails because `main` moved, go back to step 1.
   - If `main` is not checked out anywhere: `git fetch . <branch>:main` (it refuses anything but a fast-forward).
   - If it is checked out in a clean main checkout: `git merge --ff-only <branch>` there.
5. Close out the issue (a GitHub Operations subagent): through [the App wrapper](github-app.md),
   comment on each issue the commit resolves with the commit SHA, what changed or was fixed, the
   final-check results and any remaining uncertainty. Then clear its status labels and close it,
   and re-evaluate its dependents. Close only issues whose acceptance is met; partial work and
   tracker issues get the comment but stay open. The subagent reports each issue's final state.
6. Delete the worktree and its branch, from the main checkout:
   `git worktree remove .claude/worktrees/<name>`, then `git branch -D <branch>`. Landing is not
   finished until this is done. Run it from outside the worktree: a process whose working directory is
   the worktree keeps it locked. So when a subagent lands from its own worktree, the session that
   started it runs this step once the subagent reports, or runs `./scripts/prune_worktrees.ps1`.

Put the issue number in the commit subject, as the [commit-message rules](#commit-messages) say.
The issue is closed in step 5, so it does not wait for `main` to be pushed.

### Final checks

Run these as parallel subagents, each in its role and each independent of the author. They read
the worktree and report pass or fail with findings; they do not edit it. Give each one the issue,
the worktree path and the squashed commit (`git show main..HEAD`). Run every final check at the
[standard tier](agents/README.md#model-tiers) (Sonnet in Claude Code), even for a role whose
default is light.

| Check | Role | Passes when |
|---|---|---|
| Faithful port | [QA](agents/qa.md) | The changed behavior matches the original EXE 1:1: every rule, value, text, input and timing is traced to an address in the game's `docs/ultimaN/exe/` notes or the local Ghidra export. Nothing is invented. Any deviation is recorded in [bugs and differences](bugs_and_differences.md) and approved by the human. |
| Documentation | [Documentation](agents/documentation.md) | Docs reflect the change: the [roadmap](roadmap.md), the game's EXE notes and symbols (`docs/ultimaN/exe/`, `docs/ultimaN/symbols/`), and, where touched, [formats](formats.md), [state inventory](ultima1/state-inventory.md), [program flow](ultima1/program-flow.md) and [bugs and differences](bugs_and_differences.md). |
| Port ledger | [Documentation](agents/documentation.md) | Every function the change ports or touches has the right `status`, `port` and `note` in the game's ledger (`docs/ultimaN/port-ledger/`, [status values](port-ledger.md)), and each `port` names a member that exists. |
| Tests | [QA](agents/qa.md) | The local gate passes, run from the worktree root (below). |
| Coding standards | [QA](agents/qa.md) | The changed code follows the [language style](coding-standards.md#4-language-style) and the changed tests follow the [testing rules](coding-standards.md#5-testing). |
| Security | [Security Review](agents/security.md) | No finding that is a `blocker`; run only when the change touches a trust boundary (file or process I/O, parsing, saves, scripts, workflows, dependencies, packaging). |
| Performance | [Performance Review](agents/performance.md) | No measured regression and no change to faithful timing; run only when the change touches the per-frame path, a Domain hot path, file loading, startup or audio. |

The local gate:

```powershell
dotnet build
dotnet test --coverage --coverage-output-format cobertura --parallel collections --filter-not-trait "Speed=Heavy"
dotnet test --no-build --filter-trait "Speed=Heavy" --ignore-exit-code 8
```

All three must pass with no warnings. Coverage runs keep class-level parallelism and leave out the tests tagged
`Speed=Heavy`: under coverage, tests running at once slow each other down, and the slowest tests suffer most. The third command still runs the heavy tests, without coverage; exit code 8 (no test ran) is ignored, because there may be none.

Check line coverage of every gated assembly, not only the ones the change touches: CI gates them all on Linux, and its figure can sit a little below the Windows one (Launcher Domain once failed at 89.93% on Linux), so treat anything under 90.5% as at risk. Check Domain line coverage (minimum 90%) with
`./scripts/check_domain_coverage.ps1 -ReportPath <domain cobertura report>` (add `-AssemblyName WorldDomination.Ultima.Launcher.Domain` with the
launcher test project's report; PR CI gates all six Cobertura reports on Linux, including the two Ultima II ones and the Shared project's, `-AssemblyName WorldDomination.Ultima.Shared.Presentation`). Check Presentation the same way with `-AssemblyName WorldDomination.Ultima.One.Presentation`
and the report from `dotnet test --project src/WorldDomination.Ultima.One/PresentationTests/WorldDomination.Ultima.One.PresentationTests.csproj --coverage --coverage-output-format cobertura --parallel collections --filter-not-trait "Speed=Heavy"`
(its `coverage.settings.xml` leaves Domain and the Shared project out of that report, so each report holds one assembly). When the change
touches packaging or the host project, also run
`./scripts/publish_game.ps1 -Runtime win-x64 -OutputDirectory <directory>` (the launcher: `./scripts/publish_launcher.ps1 -Runtime win-x64 -OutputDirectory <directory>`; `publish_launcher.ps1` also cross-publishes `linux-x64`, `osx-arm64` and `osx-x64`, which the gate checks for file set and header only), then run the published game exe for a few seconds with `--game-dir` pointing at an empty folder (expect the SDL "startup error" box, then close it). Both replace a
previous publish (a folder holding only that exe, or an empty one) and refuse any other existing folder.

**Ultima II ([U2-P5](ultima2/decisions.md)):** Security runs whenever a change touches files or paths (`PLAYER`, `PLAYER.json` or any other file the port creates, parsing, finding or choosing game, save and settings folders, the launcher's pickers). Performance runs whenever a change touches graphics, UX or UI (drawing, screens, overlays, input, audio, startup). Anything else skips them, and the issue comment says so.

A change that has no EXE behavior (docs only, tooling) skips the faithful-port and ledger checks, and one with no code or tests also skips the coding-standards check,
and says so in the issue comment. The security and performance checks are conditional (see their rows): a change that
does not trigger one says so in the issue comment too, and a `blocker` from either needs `review:human` before landing.

The local gate runs on Windows only. After you push `main`, [PR CI](pr-automation.md) runs one hosted Linux job on that push (it runs after landing, not before, so it never blocks a landing), and it gives each pull request the same job if pull requests return ([U1-17](decisions/epics.md#rules-for-every-epic)). The [Release workflow](pr-automation.md#release-workflow) runs the Windows, Linux and macOS build, test and single-file publish when a `v*` tag is pushed ([#6](https://github.com/PureKrome/WorldDomination.Ultima/issues/6)). Until a tag is pushed, macOS is not checked on hosted runners and Linux is checked only by PR CI.

## Pushing

The human pushes `main` to `origin`. An agent that lands a commit leaving local `main` **10 or more commits ahead** of `origin/main` pushes it: `git push origin main`. Pushes keep the human's Git identity ([GitHub App identity](github-app.md)). Never force-push `main` or rewrite commits already on `origin/main`.

## Tools and limits

- Use the installed Git, .NET SDK, and `gh` where available. Follow [GitHub App identity](github-app.md) for all GitHub writes; if the wrapper is unavailable, stop rather than using another identity. Do not mount credentials or install folders into general-purpose tool containers. Ghidra uses the dedicated documented container with a read-only game mount.
- Parallel cloud assignments are opt-in. Do not enable paid usage, launch unattended cloud jobs, or change repository settings as part of issue triage.

## Commit messages

Use [Conventional Commits](https://www.conventionalcommits.org/) in the form
`<type>(<scope>): <summary>`, with an optional emoji before the summary.

- Types: `feat`, `fix`, `docs`, `chore`, `refactor`, `test`, `perf`, `build`, `ci`.
- Scope: the area touched, such as `gen`, `out`, `infra`, `docs`, or `agents`.
- Start the summary with an uppercase letter, use imperative mood, and omit
  the trailing period. Keep the whole subject at most 72 characters.
- Append the issue reference when there is one, for example
  `feat(gen): Port character creation (#2)`.
- Use the body for what a PR description used to carry: DOS evidence or the accepted decision,
  fixture provenance, deliberate deviations and remaining uncertainties.

Release notes are one file per tag, `docs/release-notes/<tag>.md`, written from these Conventional Commits groups;
see the [release notes guide](release-notes/README.md). The release workflow uses it as the GitHub Release body.
