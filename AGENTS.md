# WorldDomination.Ultima

.NET 11 C# port of Ultima I (DOS, 1986/87), faithful to the original EXEs. Read this file first; open the linked
doc only when the task needs it. Do not copy their content here or into other instruction files.

## Non-negotiables

- M1 keeps [original-attempt/Ultima.slnx](original-attempt/Ultima.slnx), its project names and the WinForms host. Rules and data stay in the portable core (`Ultima.Core`). The multi-game layout in the standards is future work.
- Never commit, bundle or upload original game assets, local Ghidra exports (`work/`) or live saves. Never write to an installed game's directory.
- Do not invent behavior. If DOS evidence is missing, record a blocker; design changes need human approval.
- Warnings are errors; follow [.editorconfig](.editorconfig) and [docs/coding-standards.md](docs/coding-standards.md).
- GitHub writes for this repository must use the app wrapper; see [docs/github-app.md](docs/github-app.md). Never fall back to the human account.

## Commands

```powershell
Set-Location .\original-attempt
dotnet build
dotnet test
dotnet test --coverage --coverage-output-format cobertura
```

Prefer PowerShell on Windows; do not require Python.

## Where to look

| Need | Read |
|---|---|
| C# style, tests, packages, folders, packaging | [docs/coding-standards.md](docs/coding-standards.md) |
| Why something is the way it is; accepted/open decisions | [docs/decisions.md](docs/decisions.md) |
| Issues, labels, branches, PRs, review gates | [docs/workflow.md](docs/workflow.md) |
| Agent roles, model tiers, per-tool wrappers | [docs/agents/README.md](docs/agents/README.md) |
| Original EXE behavior (by address) | [docs/exe/](docs/exe/), [docs/symbols/](docs/symbols/) |
| Reading Ghidra output, naming symbols | [docs/how-the-docs-link.md](docs/how-the-docs-link.md), [docs/reading-decompiled-code.md](docs/reading-decompiled-code.md), [docs/ghidra-setup.md](docs/ghidra-setup.md) |
| File/byte formats, game files, state, program flow | [docs/formats.md](docs/formats.md), [docs/game-files.md](docs/game-files.md), [docs/state-inventory.md](docs/state-inventory.md), [docs/program-flow.md](docs/program-flow.md) |
| Scope and milestones | [docs/roadmap.md](docs/roadmap.md) |

## Keeping this setup DRY

Each fact lives in exactly one file. Change the detailed doc, not this index. Tool-specific files
([CLAUDE.md](CLAUDE.md), `.github/agents/`, `.claude/agents/`) only point here or to [docs/agents/](docs/agents/).
