# Ultima I MVP decision register

Keep accepted decisions in version control, so they can be reviewed in the same
PR as the code they affect. Use [GitHub Issues](https://github.com/PureKrome/WorldDomination.Ultima/issues)
for discussion, ownership, dependencies and acceptance checks. Update this page
when an issue changes a decision; split out longer records only when needed.

| ID | Status | Decision | Why / follow-up |
|---|---|---|---|
| U1-01 | Accepted | Faithful DOS behavior in **one application**, with a module per original executable and typed handoffs. | Fidelity is about behavior and data, not spawning one process per DOS EXE. Separate binaries would be a different flavor, not the MVP. |
| U1-02 | Accepted for M1 | Adopt the [Ultima I project layout](coding-standards.md#2-folder-structure). Keep WinForms, target .NET 11 and publish a Windows x64 single file. | Retains the working launcher while keeping Domain host-independent. MonoGame or another portable host is an open decision, not a rewrite of the rules. |
| U1-03 | Accepted | Ship no original assets. Load them from a user's own install; `--game-dir` overrides the Steam default. | No writes to the install in this slice. Decide save destination and import behavior before enabling writes. |
| U1-04 | Proposed | A portable JSON sidecar next to the app, with CLI overrides; consider a user-scoped fallback when the app folder is read-only. | Compared with plain text, JSON can represent separate asset/save paths and multiple games. Decide precedence and relative path semantics before implementing. No settings UI in this slice. |
| U1-05 | Accepted / open | Keep the DOS intro as Ultima I's launcher. Defer a separate multi-game selector. | Decide whether the selector is optional and how each game can start directly once there is a second port. |
| U1-06 | Deferred | Alternate flavors, authoritative multiplayer, and audio. | No server or networking abstractions in the MVP slice. Share rules and formats when there is a concrete second consumer. |

## Issue workflow

[M1: Playable Ultima I](https://github.com/PureKrome/WorldDomination.Ultima/milestone/1)
tracks the full campaign and the end-to-end Windows release check. Its
[tracker (#1)](https://github.com/PureKrome/WorldDomination.Ultima/issues/1) links
each gameplay slice. The safe-save decision belongs in M1; persistent settings
and onboarding belong to
[M2: Loader and UX](https://github.com/PureKrome/WorldDomination.Ultima/milestone/2).
Use GitHub's `Blocked by` relationships to route ready work. See the
[agent workflow](workflow.md)
and [role docs](agents/README.md) for ownership and review gates.

Domain coverage can be collected with `dotnet test --coverage --coverage-output-format cobertura`
from the solution folder (`src`). Windows host coverage, the per-project CI coverage gate, and
the repository-wide analyzer rollout are not established by this slice.
