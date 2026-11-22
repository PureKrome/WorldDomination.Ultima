# Issue and PR workflow

- The [M1 tracker](https://github.com/PureKrome/WorldDomination.Ultima/issues/1) and native GitHub issue dependencies control the queue. Read the issue, confirm its blockers and asset needs, and claim a `status:ready` issue before editing. Replace `status:ready` with `status:in-progress` and record the session, branch and expected files. Use a separate branch/worktree per coding agent; never edit another agent's worktree.
- Submit a scoped PR with the linked issue, DOS evidence or accepted decision, tests, fixture provenance, and remaining uncertainties. Use `Closes #N` for completed implementation, not partial work or tracker issues. Close only when acceptance is met; clear stale status labels and re-evaluate dependents after merge.
- `review:technical`: a small evidence-backed port, test or docs PR can be independently verified by an agent; require a separate non-author reviewer, passing checks, and no unresolved findings. An authorized operator may merge only if account permissions and repository policies permit it. Do not self-approve, bypass rules, or elevate credentials. [PR automation](pr-automation.md) describes the checks, classification and merge gate that apply these rules.
- `review:human`: game design/balance, intentional DOS deviations, ambiguous behavior with player impact, UX design, and save safety decisions require explicit human approval. Mixed PRs use the stricter gate. Lack of evidence is a blocker, not permission to invent behavior.
- Follow `.claude/skills/code-review/SKILL.md` when available; otherwise use the review gates in this document.
- Squash-merge reviewed PRs into `main`. Apply the commit-message rules below to the final squash commit as well as to branch commits.
- Use the installed Git, .NET SDK, and `gh` where available. Follow [GitHub App identity](github-app.md) for all GitHub writes; if the wrapper is unavailable, stop rather than using another identity. Do not mount credentials or install folders into general-purpose tool containers. Ghidra uses the dedicated documented container with a read-only game mount.
- Parallel cloud assignments are opt-in after a default branch exists. Do not enable paid usage, launch unattended cloud jobs, or change repo protection or approval settings as part of issue triage.

## Commit messages

Use [Conventional Commits](https://www.conventionalcommits.org/) in the form
`<type>(<scope>): <summary>`, with an optional emoji before the summary.

- Types: `feat`, `fix`, `docs`, `chore`, `refactor`, `test`, `perf`, `build`, `ci`.
- Scope: the area touched, such as `gen`, `out`, `infra`, `docs`, or `agents`.
- Start the summary with an uppercase letter, use imperative mood, and omit
  the trailing period. Keep the whole subject at most 72 characters.
- Append the issue reference when there is one, for example
  `feat(gen): Port character creation (#2)`.
