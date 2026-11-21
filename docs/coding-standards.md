# Coding Standards — WorldDomination.Ultima

These rules are **strict**. Deviations require an explicit note in the PR.

**Ultima I M1 exception:** Keep the copied solution, project names, test
placement, and WinForms host. The M1 release is a Windows x64 single file;
cross-platform verification applies to the core, not the WinForms executable.
The multi-game layout, portable host and packaging rules below describe future
work, not prerequisites for the playable campaign. See the
[decision register](decisions.md).

## 1. Workspace and naming

- Workspace / solution: `WorldDomination.Ultima`.
- Each game is a port with its own namespace root: `WorldDomination.Ultima.One`, later `.Two`, `.Three`, ...
- Shared code (engine, rendering, asset readers, launcher contracts) lives in `WorldDomination.Ultima.Shared`. Game assemblies may depend on Shared; **Shared never depends on a game**; games never depend on each other.
- A future launcher (`WorldDomination.Ultima.Launcher`) shows a game-selection menu (1, 2, 3 ...) and loads games through a Shared `IGame` contract.

## 2. Folder structure

Short folder names; **full names on csproj files**. Tests sit beside the code they test.

```
global.json
Directory.Build.props
Directory.Packages.props
WorldDomination.Ultima.slnx
src\
  WorldDomination.Ultima.Shared\
    Core\        WorldDomination.Ultima.Shared.Core.csproj
    CoreTests\   WorldDomination.Ultima.Shared.CoreTests.csproj
  WorldDomination.Ultima.One\
    Application\       WorldDomination.Ultima.One.Application.csproj
    ApplicationTests\  WorldDomination.Ultima.One.ApplicationTests.csproj
    Domain\            WorldDomination.Ultima.One.Domain.csproj
    DomainTests\       WorldDomination.Ultima.One.DomainTests.csproj
  WorldDomination.Ultima.Two\   (later)
```

- Test project folder = `<Folder>Tests`; csproj/assembly = `<Assembly>Tests`.
- `AssemblyName` and `RootNamespace` default to the csproj file name (set once in `Directory.Build.props`). Never hand-set them per project.
- Namespace matches folder path under the game root, prefixed by the full assembly name.

### File naming

Use `all_lowercase.ext` for new files: lowercase every character and replace
spaces and dashes with underscores (`migration_plan.md`, `export_commits.ps1`).
Keep existing paths unless renaming them is part of the issue.

- Keep conventional names: `README.md`, `AGENTS.md`, `CLAUDE.md`, `SKILL.md`,
  `CODEOWNERS`, and `LICENSE`.
- Preserve dotfile and tool configuration names, including `.editorconfig`,
  `.gitignore`, `global.json`, `nuget.config`, `settings.json`,
  `Directory.Build.props`, `Directory.Packages.props`, `docker-compose.yml`,
  `nginx.conf`, `config.yml`, and `pull_request_template.md`. This rule does
  not apply under `.github/workflows/`. Keep solution and project filenames
  as specified above and tool-discovered filenames as expected by the tool.
- Keep `.claude/skills/<name>/` folder names lowercase with dashes; the
  folder name is the invocation name.
- C# types use `PascalCase.cs`. Generated files retain their generator's names.

## 3. Toolchain

- **.NET 11** (released) pinned in `global.json` (`rollForward: latestFeature`, no prerelease SDKs).
- `Directory.Build.props` sets for every project: `TargetFramework`, `Nullable=enable`, `ImplicitUsings=enable`, `LangVersion=latest`, `TreatWarningsAsErrors=true`, `AnalysisMode=All`, `EnforceCodeStyleInBuild=true`, `Deterministic=true`, `ContinuousIntegrationBuild` on CI.
- **Central Package Management**: `Directory.Packages.props` with `ManagePackageVersionsCentrally=true`. csproj files contain `PackageReference` **without** `Version`. No `VersionOverride`.
- `.editorconfig` at the root is the single source of style truth; build fails on violations.

## 4. Language style

Follow [`.editorconfig`](../.editorconfig) and the configured analyzers. The
repository-specific rules are:

- File-scoped namespaces. One top-level type per file; file name = type name.
- Nullable reference types on; no `!` (null-forgiving) without a comment explaining why.
- Write comments in English and end them with a period. Add XML documentation
  comments to public APIs.
- Always use braces, including single-line `if` and `else` bodies.
- Put each argument or parameter on its own line when there are three or more,
  or when the argument or parameter list spans multiple lines.
- Use records for DTOs and immutable data; `sealed` by default; `internal` by default.
- `async` methods end in `Async`, take a `CancellationToken`, never `.Result` / `.Wait()`.
- Return expected failures, such as an invalid save or a missing asset, as
  explicit values. Use C# 15 `union` types with one record per case where
  supported by the pinned toolchain; use typed record cases otherwise. Do not
  enable preview features solely for this rule. Reserve exceptions for
  unexpected failures and throw from guard clauses only for programmer errors.
- Where logging is needed, use structured `ILogger` templates with named
  properties and relevant context, not string interpolation.
- No `static` mutable state. Inject time (`TimeProvider`), randomness (`Random` abstraction seeded for determinism), and file access.
- Use named constants for magic numbers and strings. Cite the original-game
  evidence for record layouts, tables, and other DOS constants in the relevant
  documentation (for example [formats.md](formats.md)).

### Avoid

- Do not suppress CA warnings without a justification.
- Do not commit commented-out code, use regions or `dynamic`, or use static
  classes for stateful operations.
- Do not catch generic exceptions unless rethrowing.
- Keep methods to roughly 50 lines or fewer. Prefer clarity over cleverness.
- Do not introduce AutoMapper or MediatR.

## 5. Testing

- **xunit v3** (`xunit.v3` package, 4.x) on **Microsoft.Testing.Platform v2** (`OutputType=Exe`, MTP runner; no VSTest adapter).
- Test project naming and placement per section 2.
- Test names: `Method_Scenario_ExpectedResult`. Arrange / Act / Assert, one logical assertion per test.
- No test may depend on OS, culture, time zone, file-system case sensitivity, path separators or real clock. Use `Path.Combine`, invariant culture, fake `TimeProvider`.
- Tests must **not** need the copyrighted original game files. Use tiny synthetic fixtures; anything needing real assets is tagged `[Trait("Category","RequiresAssets")]` and skipped when absent.
- **Code coverage for all projects** via `Microsoft.Testing.Extensions.CodeCoverage` (Cobertura output). Minimum **90%** line coverage per project, enforced in CI.
- CI runs the full suite on Windows, Linux and macOS; all three must be green and produce identical results.
- Follow `.claude/skills/testing/SKILL.md` when available; otherwise use this section.

## 6. Packaging and publishing

- Goal: **a single published asset that runs on Windows, Linux and macOS** (portable, RID-agnostic, framework-dependent). No per-OS builds unless a dependency makes it impossible; if so, record that in a PR.
- Native/UI dependencies must be cross-platform.
- All games ship in the same published artifact (Launcher + Shared + each game assembly). Games are separate assemblies so any can be dropped from the build later.
- **Original game assets are never committed or bundled** (copyright). Users supply their own game files; the launcher configures the location per game (see `docs\game-files.md`).

## 7. Process

- Small, focused PRs. Build, tests and coverage must pass before merge. Follow
  the [PR workflow](workflow.md), including its review and commit-message rules.
- Public behavior changes update the relevant doc in `docs\`.
