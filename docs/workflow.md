# Issue workflow

Each issue is built in its own Git worktree and lands on `main` as one squashed commit, without a
pull request. The gates below run locally;
nothing else checks a commit before it reaches `main`. The [PR automation](pr-automation.md) stays in
the repository, dormant, for a possible return to pull requests.

## Claiming work

- The [M1 tracker](https://github.com/PureKrome/WorldDomination.Ultima/issues/1) and native GitHub issue dependencies control the queue. Read the issue, confirm its blockers and asset needs, and claim a `status:ready` issue before editing. Replace `status:ready` with `status:in-progress` and record the session, branch and expected files.
- Every code or docs change is made in a new Git worktree created from `main`, one per issue: `git worktree add .claude/worktrees/<name> -b <branch> main`. Never commit in the main checkout, never switch its branch, and never edit another agent's worktree.

## Review gates

- Technical changes (an evidence-backed port, test or docs slice) need no human review. The author still verifies the work against the issue's acceptance checks, and the [local gate](#landing-on-main) must pass.
- `review:human`: game design/balance, intentional DOS deviations, ambiguous behavior with player impact, UX design, save safety decisions, and changes to this workflow, agent roles or build configuration require explicit human approval **before** landing. Stop and ask; do not land and ask afterwards. Mixed changes use the stricter gate. Lack of evidence is a blocker, not permission to invent behavior.
- Follow `.claude/skills/code-review/SKILL.md` when available; otherwise use the gates in this document.

## Landing on main

Run these steps from the issue's worktree once its acceptance checks are met. Commits inside the
worktree can be as rough as needed; only the squashed commit reaches `main`.

1. Rebase onto the local `main`: `git rebase main`. Do this first; squashing without it would undo
   other work that landed on `main` meanwhile.
2. Squash the branch into one commit on top of `main`:
   `git reset --soft main`, then `git commit` with a message that follows the
   [commit-message rules](#commit-messages).
3. Run the local gate on the squashed commit, from the worktree root:

   ```powershell
   dotnet build
   dotnet test --coverage --coverage-output-format cobertura
   ```

   Both must pass with no warnings. Check Domain line coverage (minimum 90%) with
   `./scripts/check_domain_coverage.ps1 -ReportPath <domain cobertura report>`. When the change
   touches packaging or the host project, also run
   `./scripts/publish_win_x64.ps1 -OutputDirectory <new temp directory>`.
4. Move `main` to the squashed commit. Never create a merge commit; if this fails because `main` moved, go back to step 1.
   - If `main` is not checked out anywhere: `git fetch . <branch>:main` (it refuses anything but a fast-forward).
   - If it is checked out in a clean main checkout: `git merge --ff-only <branch>` there.
5. Update the issue through [the App wrapper](github-app.md): summarize what landed, the checks run and any remaining uncertainty, and clear stale status labels. Re-evaluate dependents.
6. Delete the worktree and its branch, from the main checkout:
   `git worktree remove .claude/worktrees/<name>`, then `git branch -D <branch>`.

Use `Closes #N` in the commit message for completed implementation, not partial work or tracker issues; GitHub closes the issue when `main` is pushed. Close only when acceptance is met.

The gate runs on Windows only. Linux and macOS are not checked until a release check runs there.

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
