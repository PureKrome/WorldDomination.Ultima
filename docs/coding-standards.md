# Coding Standards — WorldDomination.Ultima

These rules are **strict**. Deviations require an explicit note in the commit message.

**Ultima I:** Use the layout in section 2. M2 replaced the WinForms host with MonoGame DesktopGL (#155). The M1
release is a self-contained single file per RID (win-x64, linux-x64, osx-arm64 and osx-x64, for the games and the launcher); cross-platform verification applies to
Domain, Presentation and their tests, not the MonoGame executable. The launcher is built and published for all four RIDs. See the [decision register](decisions.md).

## 1. Workspace and naming

- Workspace / solution: `WorldDomination.Ultima`.
- Each game is a port with its own namespace root: `WorldDomination.Ultima.One`, later `.Two`, `.Three`, ...
- When a second consumer needs shared code (engine, rendering, asset readers, launcher contracts), it belongs in `WorldDomination.Ultima.Shared`. Game assemblies may depend on Shared; **Shared never depends on a game**; games never depend on each other.
- The launcher (`WorldDomination.Ultima.Launcher`) lists games from a plain `GameCatalog` and starts each game as a separate exe ([U1-10](decisions/launcher.md)). It has no game assembly reference and there is no `IGame` contract.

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
    Presentation\      WorldDomination.Ultima.One.Presentation.csproj       (portable: frame composition, input, game clocks, speaker queue)
    PresentationTests\ WorldDomination.Ultima.One.PresentationTests.csproj
  WorldDomination.Ultima.Two\
    Application\       WorldDomination.Ultima.Two.Application.csproj
    Domain\            WorldDomination.Ultima.Two.Domain.csproj
    DomainTests\       WorldDomination.Ultima.Two.DomainTests.csproj
    Presentation\      WorldDomination.Ultima.Two.Presentation.csproj       (portable: frame composition, input, game clocks, speaker queue)
    PresentationTests\ WorldDomination.Ultima.Two.PresentationTests.csproj
  WorldDomination.Ultima.Shared\
    Presentation\      WorldDomination.Ultima.Shared.Presentation.csproj    (neutral: the Consolas glyph masks, frame fit and dungeon map art both games draw)
    PresentationTests\ WorldDomination.Ultima.Shared.PresentationTests.csproj
  WorldDomination.Ultima.Launcher\
    Application\       WorldDomination.Ultima.Launcher.Application.csproj   (Avalonia, code-only UI, thin)
    Domain\            WorldDomination.Ultima.Launcher.Domain.csproj        (UI-free launcher logic)
    DomainTests\       WorldDomination.Ultima.Launcher.DomainTests.csproj
```

The launcher never references a game assembly. Where it must share one fact with a game (the `settings.json` path and schema, the slot storage and character editor of [U1-18](decisions/launcher.md), and the `PLAYER` editor and writer of [U2-L1](decisions.md)), it compiles that
game's source files into `Launcher.Domain` (`Compile Include` with `Link`); see [game files](ultima1/game-files.md#game-settings-settingsjson).

- Application is the host and the exe (its name is stable); Domain is the portable core and does not reference Application or
  Presentation. Presentation is the portable host-neutral layer: it references Domain only (no System.Drawing, WinForms, MonoGame or
  other windowing library) and turns session state into a 320 x 200 pixel buffer. It also routes input: `HostKey` (values equal to the
  Win32 virtual-key codes), `HostModifiers` and `HostKeyEvent` are the host-neutral key events, and `InputRouter` maps them to
  the DOS key reads of each program (launcher, GEN, OUT with its type-ahead, SPACE, MONDAIN), including the CP437 encoding of
  typed text. A host only translates its own events into these and implements `IInputHost` (the sessions and the redraw, clock and
  dialog effects). `GameRunner` drives the launcher, OUT, SPACE and MONDAIN clocks over an injected `TimeProvider` (pausable through
  `GameClock`) and plays into the `PcSpeakerQueue`; `GameOverlay` is the in-game options menu (it pauses the runner; `FrameComposer.ComposeOverlay` draws it into a 640 x 400 `OverlayBuffer`; `InputRouter.PressOverlayKey` toggles it); `SidePanel` is the live map and quest log beside the frame (`FrameComposer.ComposeSidePanel` into a `SidePanelBuffer`, placed by `FrameLayout.WithPanel`; see [auto-decisions](ultima1/auto-decisions.md#side-panel-beside-the-game-frame-owner-request-2026-11-26)); `IGameHost` and `IHostDialogs` are the host callbacks. Application references both.
- `IGlyphSource.GetMask(char, out int top)` is not a strict 8 x 8 mask: it returns one byte per pixel row starting at cell row
  `top`. `ConsolasGlyphSource` (a fixed table of Consolas bitmaps) returns 14 rows from `top` = -3, because Consolas
  descenders and accents (`g j p q y _ ( ) , ;` and others) ink the rows above and below the cell.
- Add a sibling `ApplicationTests` project only when there are Application tests.
- Test project folder = `<Folder>Tests`; csproj/assembly = `<Assembly>Tests`.
- Use the SDK defaults for `AssemblyName` and `RootNamespace`, derived from the csproj file name. Do not set either explicitly.
- The project root namespace matches the full project name. Append any subfolders within the project as namespace segments (e.g. `WorldDomination.Ultima.One.Domain.Gen`).
- Group the types of a Domain or Presentation project into area folders by subject (for example `Out/Dungeons`, `Session`, `Video`).
  The namespace follows the folder. A small project, such as an Application host or Shared, may stay flat.
- Tests mirror the code. The tests of `<Type>` in `<Project>/<folders>/` live in `<Project>Tests/<folders>/<Type>Tests/`, one file and
  class per member under test: `<Member>Tests.cs`, class `<Member>Tests`, namespace `<Project>Tests.<folders>.<Type>Tests`. For example,
  the tests of `OutSession.Move` are in `DomainTests/Out/OutSessionTests/MoveTests.cs`; constructor tests are `ConstructorTests`. Tests of a type
  from another project start with that project's folder (`PresentationTests/Domain/Out/...`; the launcher uses `UltimaOne/Domain/...`).
- Helpers shared by the tests of one type sit in the same folder: an `internal static <Name>Fixture` for stateless helpers, imported
  with `using static`, or an `abstract <Type>TestsBase` that the test classes inherit when they share state (a scratch folder, a
  session under test). Helpers used by the tests of several types sit at the test project root, in an area folder
  (`Overworld/WorldFixture.cs`, an instance helper) or in a folder of their own (`SyntheticParity`).
- A project whose files share common namespaces has a `GlobalUsings.cs` with `global using` directives for them. Leave out the
  project's own root namespace (always in scope) and test-class namespaces. Files that another project compiles by link (see above)
  keep their own `using` directives, because that project's global usings differ.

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
- Write comments in English and end them with a period. Add XML documentation
  comments to public APIs.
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
- Name variables, parameters and members in full, human-readable words, never abbreviations: `avatar`, not `a`;
  `cancellationToken`, not `ct`. This holds in ported code too: a name says what the value means, not which DOS register or
  variable held it (`dx` becomes `directionXAxis`). Renaming never changes the original logic.
- Performance matters: keep the hot paths (per frame, per turn, file loading, startup) free of waste; the
  [performance review](agents/performance.md) checks them. Do not trade readable code for a micro-optimization, or add a lot
  of code for a tiny gain; measure first.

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
- Test names: `Method_Given<Condition>_Should<Result>`, where `Method` is the member under test (for example `Move_GivenAnInvalidDirection_ShouldNotAdvanceTheTurn`).
- Every test runs in parallel with every other: the root `xunit.runner.json` sets `parallelMode` to `all` for all test projects. Tests share no state: no static mutable fields or shared mutable arrays (use `ImmutableArray<T>` or a `ReadOnlySpan<byte>` property), and each test writes only to its own scratch folder.
- Tag a test that takes over 1 s (Debug, no coverage) with `[Trait("Speed", "Heavy")]`. Coverage runs leave heavy tests out and a separate run covers them ([local gate](workflow.md#final-checks)), so code that only a heavy test reaches also needs a light test. To reach a later point of the game quickly, advance in long steps (`GameSession.MaximumCatchUpMicroseconds`, 250 ms) rather than 16 ms frames: each `Advance` call costs more than the game time it runs. The Ultima II session helpers `Wait` and `Run` do so; `PressAndAdvance` keeps three 16 ms frames, because some outcomes depend on the frames a key takes (two S and sleep tests fail with one 48 ms step).
- Every test body has `// Arrange.`, `// Act.` and `// Assert.` comments marking the three sections.
- Assert with **Shouldly** (`actual.ShouldBe(expected)`, `Should.Throw<T>(...)`), not `Xunit.Assert`. Use `Record.Exception` when the Act step must capture an exception.
- No test may depend on OS, culture, time zone, file-system case sensitivity, path separators or real clock. Use `Path.Combine`, invariant culture, fake `TimeProvider`.
- Tests must **not** need the copyrighted original game files. EXE text and data are ported into source ([U1-16](decisions/epics.md#rules-for-every-epic)), so tests use those values directly. For the `.BIN` data files, use tiny synthetic fixtures; anything needing real assets is tagged `[Trait("Category","RequiresAssets")]` and skipped when absent.
- Domain line coverage is measured with `Microsoft.Testing.Extensions.CodeCoverage` (Cobertura output)
  and gated locally before landing; see [final checks](workflow.md#final-checks) for the threshold
  and packaging check.
- One goal per test. The `Should<Result>` part of the name states the business or domain rule the test proves, and its
  assertions check that rule (one or more), not incidental details.
- Prefer `[Theory]` to `[Fact]` when several inputs exercise the same rule: it takes fewer lines of test code. A theory does
  one logical Act, on one member, with differing inputs and expected results. A different domain rule is a different test,
  never another row of the same theory.
- No static values shared by tests. A field such as `internal static int playerCount = 0;` that two or more tests read or
  change breaks when they run at the same time. Static methods, and static properties that return a new instance on every
  call (such as a `TheoryData` fixture), are fine, as is shared fixture code that the tests call (section 2).
- These rules apply to new and changed tests; existing tests are not rewritten only to meet them.

## 6. Packaging and publishing

- Goal: **a single published asset that runs on Windows, Linux and macOS** (one self-contained single file per RID). No per-OS builds unless a dependency makes it impossible; if so, record that in the commit message.
- Native/UI dependencies must be cross-platform.
- The launcher (Avalonia) is published for `win-x64`, `linux-x64`, `osx-arm64` and `osx-x64` as a trimmed, compressed, self-contained single file
  (`scripts/publish_launcher.ps1 -Runtime <rid>`). Both games publish the same way (`scripts/publish_game.ps1`, #309: `PublishTrimmed` with `TrimMode=full`,
  `EnableCompressionInSingleFile`, `InvariantGlobalization`; about 15 MB each instead of 85 MB). Trim warnings are errors, so all three must stay
  trim-clean: code-only UI, source-generated JSON (including the `--check` report), no reflection bindings. `InvariantGlobalization` is safe because
  no code formats or compares culture-sensitively (always invariant or ordinal); keep it that way. `UseSystemResourceKeys` is not used: it would
  turn the exception text in the startup error box into resource keys.
- **Version.** The real version is the tag of a release (`v0.1.0` gives `0.1.0`), set by release CI and never committed (L-01, owner 2026-12-27). `<Version>0.0.0</Version>` in `Directory.Build.props` is only the placeholder, so a dev build shows `Version 0.0.0`. `release.yml` turns the pushed tag into the version with `scripts/get_release_version.ps1` (shape `v` + MAJOR.MINOR.PATCH, optional `-prerelease`, else the run fails) and passes it to `publish_game.ps1` and `publish_launcher.ps1` as `-Version`, which adds `-p:Version=`; a manual run without a tag publishes `0.0.0-manual`. At run time `ProductVersion` in `Shared/Presentation` reads the assembly informational version (the `+commit` suffix is dropped) and the launcher, Ultima I and Ultima II show it.
- Games and the launcher are separate exes published into one folder; by default the launcher finds a game's exe beside itself (the player can choose another in its settings). Any game can be dropped from the folder later.
- The project is GPL-3.0, so every published app carries `LICENSE` and `NOTICE` inside its exe as embedded resources, so each of the launcher, Ultima I and Ultima II is one file with nothing beside it. Each app project embeds them, and the publish scripts fail on any other file in the output.
- **Original game assets are never committed or bundled** (copyright). Users supply their own game files; the `.BIN` data is read from them, while EXE text and data are ported into source ([U1-16](decisions/epics.md#rules-for-every-epic)); the launcher configures the location per game (see `docs\game-files.md`). The launcher's banner art (`src/WorldDomination.Ultima.Launcher/Application/Media/<Game>`) is the one exception: it is the game's Steam Library artwork, which the owner chose to commit and bundle (2026-11-28), credited in `NOTICE` as not GPL-licensed ([launcher](enhancements.md#launcher-finding-games)).

## 7. Process

- One focused issue per worktree and squashed commit. Build, tests and coverage must pass before landing on `main`. Follow
  the [issue workflow](workflow.md), including its review and commit-message rules.
- Public behavior changes update the relevant doc in `docs\`.
