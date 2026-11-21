# Coding Standards — WorldDomination.Ultima

These rules are **strict**. Deviations require an explicit note in the PR.

**Ultima I M1:** Use the layout in section 2 and keep the WinForms host. The M1
release is a Windows x64 single file; cross-platform verification applies to
Domain and its tests, not the WinForms executable. The multi-game launcher and
portable packaging rules describe future work. See the [decision register](decisions.md).

## 1. Workspace and naming

- Workspace / solution: `WorldDomination.Ultima`.
- Each game is a port with its own namespace root: `WorldDomination.Ultima.One`, later `.Two`, `.Three`, ...
- When a second consumer needs shared code (engine, rendering, asset readers, launcher contracts), it belongs in `WorldDomination.Ultima.Shared`. Game assemblies may depend on Shared; **Shared never depends on a game**; games never depend on each other.
- A future launcher (`WorldDomination.Ultima.Launcher`) shows a game-selection menu (1, 2, 3 ...) and loads games through a Shared `IGame` contract.

## 2. Folder structure

Short folder names; **full names on csproj files**. Tests sit beside the code they test.

```
global.json
Directory.Build.props
Directory.Packages.props
WorldDomination.Ultima.slnx
src\
  WorldDomination.Ultima.One\
    Application\       WorldDomination.Ultima.One.Application.csproj
    Domain\            WorldDomination.Ultima.One.Domain.csproj
    DomainTests\       WorldDomination.Ultima.One.DomainTests.csproj
```

- Application is the host; Domain is the portable core and does not reference Application.
- Add a sibling `ApplicationTests` project only when there are Application tests.
- Test project folder = `<Folder>Tests`; csproj/assembly = `<Assembly>Tests`.
- Use the SDK defaults for `AssemblyName` and `RootNamespace`, derived from the csproj file name. Do not set either explicitly.
- The project root namespace matches the full project name. Append any subfolders within the project as namespace segments (e.g. `WorldDomination.Ultima.One.Domain.Gen`).

## 3. Toolchain

- **.NET 11** (released) pinned in `global.json` (`rollForward: latestFeature`, no prerelease SDKs).
- `Directory.Build.props` sets for every project: `TargetFramework`, `Nullable=enable`, `ImplicitUsings=enable`, `LangVersion=latest`, `TreatWarningsAsErrors=true`, `AnalysisMode=All`, `EnforceCodeStyleInBuild=true`, `Deterministic=true`, `ContinuousIntegrationBuild` on CI.
- **Central Package Management**: `Directory.Packages.props` with `ManagePackageVersionsCentrally=true`. csproj files contain `PackageReference` **without** `Version`. No `VersionOverride`.
- `.editorconfig` at the root is the single source of style truth; build fails on violations.

## 4. Language style

- File-scoped namespaces. One top-level type per file; file name = type name.
- Nullable reference types on; no `!` (null-forgiving) without a comment explaining why.
- Prefer `record` / `readonly struct` for immutable data; `sealed` by default; `internal` by default.
- `async` methods end in `Async`, take a `CancellationToken`, never `.Result` / `.Wait()`.
- No `static` mutable state. Inject time (`TimeProvider`), randomness (`Random` abstraction seeded for determinism), and file access.
- Always brace control-flow bodies: every `if` / `else` / `for` / `foreach` / `while` body uses `{ }`, even for a single statement (enforced by `csharp_prefer_braces` in `.editorconfig`).

```csharp
// bad
if (problem is not null)
    something;

// good
if (problem is not null)
{
    something;
}
```

- Original-game faithfulness: byte layouts, tables and magic numbers get named constants with a doc reference to the relevant file in `docs\` (e.g. `docs\formats.md`).

## 5. Testing

- **xunit v3** (`xunit.v3` package, 4.x) on **Microsoft.Testing.Platform v2** (`OutputType=Exe`, MTP runner; no VSTest adapter).
- Test project naming and placement per section 2.
- Test names: `Method_Scenario_ExpectedResult`.
- Every test body has `// Arrange.`, `// Act.` and `// Assert.` comments marking the three sections.
- Assert with **Shouldly** (`actual.ShouldBe(expected)`, `Should.Throw<T>(...)`), not `Xunit.Assert`. Use `Record.Exception` when the Act step must capture an exception.
- No test may depend on OS, culture, time zone, file-system case sensitivity, path separators or real clock. Use `Path.Combine`, invariant culture, fake `TimeProvider`.
- Tests must **not** need the copyrighted original game files. Use tiny synthetic fixtures; anything needing real assets is tagged `[Trait("Category","RequiresAssets")]` and skipped when absent.
- **Code coverage for all projects** via `Microsoft.Testing.Extensions.CodeCoverage` (Cobertura output). Minimum **90%** line coverage per project, enforced in CI.
- CI runs the full suite on Windows, Linux and macOS; all three must be green and produce identical results.

## 6. Packaging and publishing

- Goal: **a single published asset that runs on Windows, Linux and macOS** (portable, RID-agnostic, framework-dependent). No per-OS builds unless a dependency makes it impossible; if so, record that in a PR.
- Native/UI dependencies must be cross-platform.
- All games ship in the same published artifact (Launcher + Shared + each game assembly). Games are separate assemblies so any can be dropped from the build later.
- **Original game assets are never committed or bundled** (copyright). Users supply their own game files; the launcher configures the location per game (see `docs\game-files.md`).

## 7. Process

- Small, focused PRs. Build, tests and coverage must pass before merge.
- Public behavior changes update the relevant doc in `docs\`.
