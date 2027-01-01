# WorldDomination.Ultima

.NET 11 C# port of Ultima I (DOS, 1986/87), faithful to the original EXEs. Read this file first; open the linked
doc only when the task needs it. Do not copy their content here or into other instruction files.

## Non-negotiables

- M1 follows the Ultima I layout in the [coding standards](docs/coding-standards.md#2-folder-structure). Keep rules and data in the portable Domain project, independent of the windowing host.
- Never commit, bundle or upload original game assets, local Ghidra exports (`analysis/ghidra-out/`, `analysis/ultima2/ghidra-out/`) or live saves. Never write to an installed game's directory.
- Do not invent behavior. If DOS evidence is missing, record a blocker; design changes need human approval.
- Warnings are errors; follow [.editorconfig](.editorconfig) and [docs/coding-standards.md](docs/coding-standards.md).
- GitHub writes for this repository must use the app wrapper; see [docs/github-app.md](docs/github-app.md). Never fall back to the human account.

## Commands (from the repository root)

```powershell
dotnet build
dotnet test
```

The coverage gate that runs before landing is the [local gate](docs/workflow.md#final-checks).

Prefer PowerShell on Windows; do not require Python.

## Where to look

| Need | Read |
|---|---|
| C# style, tests, packages, folders, packaging | [docs/coding-standards.md](docs/coding-standards.md) |
| Why something is the way it is; accepted/open decisions | [docs/decisions.md](docs/decisions.md) |
| Issues, labels, branches, landing on `main`, review gates | [docs/workflow.md](docs/workflow.md) |
| Agent roles, model tiers, per-tool wrappers | [docs/agents/README.md](docs/agents/README.md) |
| Anything about one game: roadmap, decisions, EXE behavior by address (`exe/`, `symbols/`), ported functions (`port-ledger/`), formats, game files, bugs, enhancements | That game's folder, starting at its README: [docs/ultima1/](docs/ultima1/README.md), [docs/ultima2/](docs/ultima2/README.md), [docs/ultima3/](docs/ultima3/README.md), [docs/ultima4/](docs/ultima4/README.md) |
| Reading Ghidra output, naming symbols | [docs/how-the-docs-link.md](docs/how-the-docs-link.md), [docs/reading-decompiled-code.md](docs/reading-decompiled-code.md), [docs/ghidra-setup.md](docs/ghidra-setup.md), [docs/symbols.md](docs/symbols.md) |
| Port-ledger status values | [docs/port-ledger.md](docs/port-ledger.md) |
| Scope and milestones, every game in brief | [docs/roadmap.md](docs/roadmap.md) |
| Enhancement rules, the launcher, and the summary of every enhancement | [docs/enhancements.md](docs/enhancements.md) |

## Keeping this setup DRY

Each fact lives in exactly one file. Change the detailed doc, not this index. Tool-specific files
([CLAUDE.md](CLAUDE.md), `.github/agents/`, `.claude/agents/`) only point here or to [docs/agents/](docs/agents/).
