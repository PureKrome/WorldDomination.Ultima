# PR automation

**Mostly dormant:** work currently lands directly on `main` ([U1-17](decisions/epics.md#rules-for-every-epic)), so no pull
requests are open and the PR gate and gate signal take no action (a run of the gate starts after each
PR CI run and is skipped). They apply again if pull requests return. Only [PR CI](#asset-free-delivery-checks)
runs today: on each push to `main` (the owner pushes every 5 to 10 commits) and on demand. The
[Release](#release-workflow) workflow is not PR automation: it runs when a `v*` tag is pushed or is started manually.

How PRs to `main` are checked, classified and gated. The review rules themselves are in
[workflow](workflow.md); this page covers the automation that applies them. It is a
**read-only pilot**: nothing here labels, approves or merges from GitHub Actions.

## Flow

| Workflow | Trigger | Runs | Privilege |
|---|---|---|---|
| [PR CI](../.github/workflows/pr-ci.yml) | PR to `main`; push to `main`; manual run | One `Linux` job on the exact PR head, or on the pushed or dispatched commit | Read-only, PR code |
| [Release](../.github/workflows/release.yml) | Push of a `v*` tag; manual run | `Windows`, `Linux` and `macOS` jobs: build, test, publish | Read-only, except the tag-only `GitHub Release` job (`contents: write`, `GITHUB_TOKEN`); no secrets; not part of the PR gate |
| [PR gate signal](../.github/workflows/pr-gate-signal.yml) | Review submitted, edited or dismissed; `review:*` label added or removed | A no-op whose completion wakes the gate | No token permissions |
| [Technical PR gate](../.github/workflows/technical-pr-gate.yml) | A completed PR CI or gate signal run; optional hourly sweep; manual run | Classification and merge-gate preview | Read-only, default-branch code only |

The gate uses `workflow_run`, so GitHub runs it from `main`. It checks out `main`, reads the PR
only through the API, and never executes PR code or consumes PR artifacts.
[`resolve_pr_run.ps1`](../scripts/resolve_pr_run.ps1) binds each event to exactly one
same-repository PR to `main` and the head SHA that CI tested. Failed, cancelled, fork, ambiguous,
stale or unrecognized runs are skipped. The gate then re-reads the PR and skips it if the head has
moved. A push or manual PR CI run is not a PR, so the gate skips it at job level without starting a runner.

## Asset-free delivery checks

PR CI runs on Linux only (owner decision, [#6](https://github.com/PureKrome/WorldDomination.Ultima/issues/6)):
the game is cross-platform MonoGame, so one runner checks every PR and every push to `main`, and the other
operating systems are checked at release. Runs share one concurrency group per PR (or per ref for pushes and
manual runs) and a newer run cancels the older one, to save free-plan minutes.

- The `Linux` job builds the solution, then runs the Ultima I `DomainTests`, the launcher `DomainTests` and
  the Ultima I `PresentationTests`, then the Ultima II `DomainTests` and `PresentationTests`, then the shared
  `PresentationTests`, with synthetic fixtures. Tests tagged `RequiresAssets` skip themselves
  because no original files are present. Each project writes its own Cobertura report, and
  [`check_domain_coverage.ps1`](../scripts/check_domain_coverage.ps1) reports the line coverage in the job
  summary for `WorldDomination.Ultima.One.Domain`, `WorldDomination.Ultima.Launcher.Domain`,
  `WorldDomination.Ultima.One.Presentation`, `WorldDomination.Ultima.Two.Domain`, `WorldDomination.Ultima.Two.Presentation`
  and `WorldDomination.Ultima.Shared.Presentation`. A missing or invalid report or coverage below **90%** fails the
  job. The six reports upload as `domain-coverage-Linux`, kept for 1 day (`retention-days`, so artifact
  storage does not fill up; [#203](https://github.com/PureKrome/WorldDomination.Ultima/issues/203)). This is not a
  claim about the MonoGame or Avalonia host code.
- The job does not publish. Packaging is checked by the release workflow (below), or locally with
  `publish_game.ps1`.
- No original assets or live saves are needed or uploaded. These are PR build artifacts, not
  releases, and the trusted gate does not consume them.

## Release workflow

[Release](../.github/workflows/release.yml) runs when a `v*` tag is pushed, or manually (`workflow_dispatch`). After checkout, a tag push runs `scripts/get_release_version.ps1`, which fails the run unless the tag is `v` + MAJOR.MINOR.PATCH (optional `-prerelease`); the result (the tag without the v) goes to the publish scripts as `-Version` and so into every build (L-01). `Directory.Build.props` keeps the placeholder `0.0.0` and the build and test steps use it. A manual run has no tag and publishes `0.0.0-manual`.
It is the only place Windows and macOS run, so a platform may break here rather than on a PR; the owner accepts
that risk. A matrix runs `dotnet build` and `dotnet test` (asset-free) on each system, then publishes
single-file, self-contained builds with the scripts that verify the file set and header:

| Job | Publishes | Artifacts |
|---|---|---|
| `Windows` | `publish_game.ps1 -Runtime win-x64` (with and without `-Game Two`), `publish_launcher.ps1 -Runtime win-x64` | `ultima-one-win-x64`, `ultima-two-win-x64`, `ultima-launcher-win-x64` |
| `Linux` | `publish_game.ps1 -Runtime linux-x64` (with and without `-Game Two`), `publish_launcher.ps1 -Runtime linux-x64` | `ultima-one-linux-x64`, `ultima-two-linux-x64`, `ultima-launcher-linux-x64` |
| `macOS` | `publish_game.ps1 -Runtime osx-arm64` and `osx-x64` (with and without `-Game Two`) and `publish_launcher.ps1` for both, ad-hoc codesigned because the runner is a Mac | `ultima-one-osx-arm64`, `ultima-one-osx-x64`, `ultima-two-osx-arm64`, `ultima-two-osx-x64`, `ultima-launcher-osx-arm64`, `ultima-launcher-osx-x64` |

Each artifact holds one self-contained file; `LICENSE`, `NOTICE` and (Ultima I) `ultima1.options.json` are embedded in it.
Artifacts are zips that drop the execute bit, so Linux and macOS users restore it. Each artifact is kept for 1 day (`retention-days`, #203); the GitHub Release assets made from them do not expire.

On a `v*` tag (not a manual run), the `GitHub Release` job runs after all three platforms pass. It downloads the
artifacts and makes one zip per platform, `world-domination-ultima-<tag>-<runtime>.zip` (four in all), holding the
Launcher, Ultima I and Ultima II side by side with the execute bit restored on Linux and macOS; a missing build or two
builds with a file of the same name fails the job. It then creates the GitHub Release for the tag, with its notes from `docs/release-notes/<tag>.md` (generated notes when there is none). A tag with a
`-prerelease` suffix (`v0.1.0-beta`) is marked as a pre-release. GitHub Releases are the primary download (owner decision,
2026-11-28). The job has `contents: write` and uses only `GITHUB_TOKEN`; builds stay unsigned, as signing and
notarization are undecided ([#19](https://github.com/PureKrome/WorldDomination.Ultima/issues/19)). The first
release run was `v0.1.0-beta` (2027-01-01), with one zip per build; the one-zip-per-platform packaging has not run yet.

To reproduce a publish and shape check locally from the repository root:

```powershell
./scripts/publish_game.ps1 -Runtime win-x64 -OutputDirectory (Join-Path ([IO.Path]::GetTempPath()) "ultima-$([guid]::NewGuid())")
```

## Classification is not approval

[`process_pr_queue.ps1`](../scripts/process_pr_queue.ps1) picks one label per PR:

- `review:human` wins whenever it is present, and is required for any path under `.github/`,
  `.claude/`, `scripts/`, `docker/`, `docs/agents/`, the agent and policy docs, build and
  analyzer configuration, or any path that looks save-related. Such PRs are never merged by
  automation, even if labeled `review:technical`.
- Otherwise an existing `review:technical` label (set by GitHub Operations after inspecting the
  diff) stands.
- Unlabeled PRs that only modify `README.md`, `docs/ultimaN/exe/*.md`, `docs/formats.md` or `docs/ultimaN/formats.md`, within 200
  changed lines, are classified `review:technical`. Everything else defaults to `review:human`.

A label only selects the gate; it never counts as review. Player-facing design, intentional DOS
deviations, ambiguous behavior, save safety and automation policy belong to `review:human`; see
[workflow](workflow.md).

## Merge gate

A `review:technical` PR is eligible only when all of these hold on its current head:

1. An `APPROVED` GitHub review on that exact commit by a login in `TECHNICAL_PR_REVIEWERS` that
   is not the PR author, a commit author, or the writing App. Approvals are never generated by
   this automation, and the App can never attest to its own work.
2. No outstanding change requests from anyone and no unresolved review threads.
3. A clean merge state, a head that already contains `main` (so the squash result is the tree CI
   tested), exactly one passing result for each required check, and no failing or pending checks.
4. 30 minutes have passed since the later of the approval and the required checks. Gate signal
   runs do not restart this period.

An eligible PR is merged with a squash merge conditional on that head SHA.

### Enforcement on the private plan

This private repository's current plan cannot enforce required checks with branch protection or
rulesets. CI makes failures visible; it does not prevent someone with merge access from bypassing
them. Before any attended merge (including a `review:human` PR), verify that `PR CI` succeeded on
the current head SHA and that its `Linux` job passed. The technical gate helper requires that check
name by default; do not substitute results from another commit. If the plan later supports required
checks, configure `Linux` on `main` after verifying it in a hosted PR run. The Release workflow is
not a PR check.

## Re-evaluation without sleeping runners

A late review, a dismissal or a `review:*` label change runs the gate signal, which re-evaluates
the PR without rerunning CI. When the only blocker is the grace period, the preview prints its end
time. Re-evaluate after it by running the gate manually (`workflow_dispatch`) or by enabling the
hourly sweep. GitHub has no event for resolving a review thread, so resolutions are picked up by
the next signal, sweep or manual run.

## Write pilot status: blocked

Writes are made only through [the App wrapper](github-app.md). The App key must stay on the
operator's machine, so Actions on GitHub-hosted runners cannot write. Unattended merging would need
a self-hosted runner holding the key that only this workflow on `main` can use. Personal-account
repositories have no runner groups to enforce that, and this private repository's plan has no
branch protection or rulesets. A repository runner would therefore be reachable from any branch's
workflow. Keep the gate in preview until the repository moves to an organization with a restricted
runner group, or the human approves another trusted executor.

Until then, an attended operator may apply the gate locally after the preview reports eligibility:

```powershell
pwsh -NoProfile -File .\scripts\process_pr_queue.ps1 -Apply -Number 12 -ExpectedHead <sha> -TrustedReviewer reviewer-login
```

`-Apply` adds the classification label and stops (the label change raises a new signal), or
requests the exact-commit squash merge once the gate passes. Independent approval also needs a
reviewer identity that is neither the writing App nor the human whose Git identity authors the
commits, for example a separate reviewer App used only by an independent QA session.

## Settings

All are Actions repository variables; none is set by default.

| Variable | Effect |
|---|---|
| `TECHNICAL_PR_REVIEWERS` | Comma-separated trusted reviewer logins. Without it, the preview reports that the gate is unconfigured. |
| `ENABLE_TECHNICAL_PR_SWEEP` | `true` runs the preview for every open PR hourly. Each run uses Actions minutes, even with no open PRs. |

## Local preview

From the repository root, this reads GitHub with your `gh` login and writes nothing:

```powershell
pwsh -NoProfile -File .\scripts\process_pr_queue.ps1 -TrustedReviewer reviewer-login
```
