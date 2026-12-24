# Agent roles

One role doc per agent in this folder is the **only** place its behavior is defined. Tool wrappers
(`.github/agents/*.agent.md` for GitHub Copilot, `.claude/agents/*.md` for Claude Code) contain just
frontmatter plus a one-line pointer to the role doc. To change behavior, edit the role doc.
To change tools or model, edit the wrappers (keep both tools in step).

| Role | Doc | Tier | Tools needed |
|---|---|---|---|
| Delivery Orchestrator | [delivery-orchestrator.md](delivery-orchestrator.md) | standard | read, search |
| Epic Orchestrator (main chat, `/orchestrate`) | [epic-orchestrator.md](epic-orchestrator.md) | standard | read, search, execute, agents; GitHub only through the bot wrapper |
| Port Engineer | [port-engineer.md](port-engineer.md) | standard | read, search, edit, execute |
| QA and Parity | [qa.md](qa.md) | standard | read, search, edit, execute |
| Documentation | [documentation.md](documentation.md) | light | read, search, edit |
| GitHub Operations | [github-operations.md](github-operations.md) | light | read, search, execute |
| Security Review | [security.md](security.md) | standard | read, search, execute |
| Performance Review | [performance.md](performance.md) | standard | read, search, execute |

## Model tiers

Tiers are the shared vocabulary; wrappers map them to a concrete model. Use the lowest-cost
available model that can reliably complete the task. Prefer a light model such as Haiku or Luna
for routine Git, GitHub operations, and documentation when the client offers it. Escalate when
the task requires deeper reasoning or the light model cannot reliably verify its work.

| Tier | Claude Code (`model:`) | GitHub Copilot (`model:`) |
|---|---|---|
| light | `haiku` | omitted (uses the picker; choose a small model) |
| standard | `sonnet` | omitted (uses the picker) |

Pin a Copilot model by adding `model:` to a wrapper only when you want to override the picker.

## Adding a role

1. Create `docs/agents/<role>.md` (body only, no frontmatter).
2. Add the row above.
3. Add wrappers in `.github/agents/<role>.agent.md` and `.claude/agents/<role>.md`.
