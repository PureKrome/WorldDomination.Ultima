# Epics

Each game is an epic: planning, execution, then validation. This file holds the rules that apply to
every epic and one short card per game. A game's decisions are in its own file. Counts below are
taken from the register tables when this file was written; the orchestrator refreshes them.

## Rules for every epic

These decisions apply to all games. Read them before the game file.

| ID | Status | Decision | Why / follow-up |
|---|---|---|---|
| U1-01 | Accepted | Faithful DOS behavior in **one application**, with a module per original executable and typed handoffs. | Fidelity is about behavior and data, not spawning one process per DOS EXE. Separate binaries would be a different flavor, not the MVP. |
| U1-02 | Superseded by U1-08 (#155) | Adopt the [Ultima I project layout](../coding-standards.md#2-folder-structure). Targeted .NET 11 and a Windows x64 single file, with a WinForms host (replaced by the MonoGame DesktopGL host in #155; `Application` now targets plain `net11.0`). | The layout kept Domain host-independent, which is why only the host changed. U1-08 replaced the host and extends the RIDs. |
| U1-03 | Accepted | Ship no original assets. Load them from a user's own install; `--game-dir` overrides the Steam default. | The assets are the `.BIN` data files. Text and data embedded in the EXEs are ported into source instead ([U1-16](#rules-for-every-epic)); the EXEs are only checked for presence. Never write to the install. See [U1-07](../ultima1/decisions.md#u1-07-m1-save-storage) for the separate save directory and import policy. |
| U1-08 | Accepted for M2 | **MonoGame DesktopGL replaces WinForms.** Publish single files for `win-x64`, `linux-x64`, `osx-arm64` and `osx-x64`. | Runs on Windows, Linux and macOS. Only the host changes; Domain does not reference WinForms. **Implemented for win-x64 in #155:** `Application` targets `net11.0` with `UseWindowsForms` and the `-windows` TFM removed, publishes single-file with `IncludeNativeLibrariesForSelfExtract` and trimming off, and the exe name is unchanged; `linux-x64`, `osx-arm64` and `osx-x64` followed in #157 (`scripts/publish_game.ps1 -Runtime <rid>`; the macOS files are ad-hoc signed only when published on a Mac, see [game-files.md](../ultima1/game-files.md#running-the-published-game-on-linux-and-macos)); none of the three has been run yet. The 4:3 rule is whole-pixel fit, not integer scaling ([FrameLayout](../../src/WorldDomination.Ultima.One/Presentation/Frames/FrameLayout.cs)); key repeats pass through as WinForms did. macOS 26 is the last Intel release, so revisit `osx-x64` when .NET drops it. Raylib-cs is the fallback if a MonoGame spike is blocked. |
| U1-12 | Accepted for M3 | **Enhancements are opt-in; defaults are the faithful DOS settings.** Each is a game setting, including the dungeon map. Options that change gameplay, such as a wider overworld view (several sizes), are separate, clearly labelled toggles, off by default. | Faithful play stays the baseline and remains testable. Each gameplay-changing toggle is an accepted, intentional deviation. |
| U1-13 | Accepted for M3 | **Faithful audio:** reproduce the same sound as the original, with its original on/off toggle (`cmd_noise`). | Routines decoded in [OUT notes](../ultima1/exe/OUT.EXE.md#sound-play_sound-10000476-and-cmd_noise-100058bd). Played through the host audio as square waves. Pitch is calibrated to the Steam DOSBox setting (4 µs per delay loop) sounds play in the background, and a full queue drops its oldest waiting sound (approved on #81, 2026-11-24); all three are recorded in [known bugs and port differences](../bugs_and_differences.md) as different from the original (owner-approved). Sound packs are not decided. |
| U1-16 | Accepted for M1 | **The EXEs are ported, never read.** Everything they hold (text, tables, bitmaps, palettes) is ported verbatim into C# source, like their code. At startup the app only checks that the five EXEs are present in the game directory, as proof of purchase. Game text is the verbatim DOS string at its DOS call point, with the original line breaks, padding and number widths; no paraphrases or invented messages. | Owner decision on #81 (2026-11-24); migration tracked in #120. The `.BIN` data files stay user-supplied (U1-03). Glyphs DOS asks the BIOS to draw (such as ► and ◄) come from no game file, so their IBM PC font bitmaps are hard-coded. Tests use the ported values. Host-only text with no DOS counterpart (window titles, save safety, missing files, hints, refusals) is kept; the approved list is D3 under [deliberate port differences](../bugs_and_differences.md#deliberate-port-differences). |
| U1-17 | Accepted | **Land work directly on `main`**: each issue is built in its own Git worktree and lands as one squashed commit, with parallel subagent final checks (faithful port, docs, ledger, tests); no pull requests ([workflow](../workflow.md#landing-on-main)). Human-review topics still need approval before landing. | Owner decision (2026-11-24): the PR review step was the bottleneck and merge commits are noise. Squashing per issue keeps one meaningful commit per issue on `main`. Trade-off: no hosted Linux and macOS test run until a release tag runs the [Release workflow](../pr-automation.md#release-workflow) (#6). Possible later return: work on a `dev` branch and land it on `main` with rebase-and-merge; GitHub rewrites the commits, so reset `dev` to `main` after each landing. The PR automation from #24 is kept but dormant: its workflows only run on pull requests. |
| U1-20 | Accepted (owner, 2026-12-25) | **Every game keeps its saves in Windows' designated saves location: the `Saved Games` known folder (`FOLDERID_SavedGames`, by default `%USERPROFILE%\Saved Games`), in `World-Domination\<game name>`.** U1 uses `World-Domination\Ultima1`, U2 uses `World-Domination\Ultima2`, and every later game follows the same pattern (`Ultima3`, `Ultima4`; the game name has no space, owner, 2026-12-25). The folder holds the game's save files directly, with no extra `Saves` subfolder, and the sidecars sit beside them. The path is asked of the shell (`SHGetKnownFolderPath`), never built from `%USERPROFILE%`, because the user can move the folder. `--save-dir` still overrides it for one run. Hosts without a Saved Games folder (Linux, macOS) keep their per-user data directory, `WorldDomination.Ultima/<One or Two>/Saves` under .NET's local data folder, until a decision says otherwise. | Microsoft names this folder for game saves and recommends `<Developer Name>\<Game Name>` under it ([KNOWNFOLDERID](https://learn.microsoft.com/en-us/windows/win32/shell/knownfolderid), [GDK PC developer FAQ](https://learn.microsoft.com/en-us/gaming/gdk/docs/gdk-dev/pc-dev/gr-pc-faq?view=gdk-2610)). Unlike Documents it is not synced by OneDrive by default. Settings stay under [U1-09](launcher.md); only saves move. Supersedes the `%LOCALAPPDATA%` save default of [U1-07](../ultima1/decisions.md#u1-07-m1-save-storage) and [U2-02](../ultima2/decisions.md); every other U1-07 rule (one active directory, manual copy, safe writes, never the install) stands. Existing saves were moved by hand on 2026-12-25; the game does not import them. If the user has redirected Saved Games to a network share or through a link, the U1-07 guard refuses it (no fallback); `--save-dir` is the way round. |

These take effect **after M1** (the faithful port) is complete; until then the M1 rows above apply.
**M2** switches the host to MonoGame and cross-platform; **M3** adds the launcher, settings and enhancements.
Owner decisions recorded in [PR #42](https://github.com/PureKrome/WorldDomination.Ultima/pull/42);
the design detail and remaining open questions are in [enhancements.md](../enhancements.md).

## Issue workflow

[M1: Playable Ultima I](https://github.com/PureKrome/WorldDomination.Ultima/milestone/1)
tracks the full campaign and the end-to-end Windows release check. Its
[tracker (#1)](https://github.com/PureKrome/WorldDomination.Ultima/issues/1) links
each gameplay slice. The safe-save decision belongs in M1. M2 switches the host to MonoGame and
cross-platform; persistent settings, the launcher, onboarding and enhancements belong to M3
([milestones](https://github.com/PureKrome/WorldDomination.Ultima/milestones)).
Use GitHub's `Blocked by` relationships to route ready work. See the
[agent workflow](../workflow.md)
and [role docs](../agents/README.md) for ownership and review gates.

Domain coverage can be collected with `dotnet test --coverage --coverage-output-format cobertura`
from the repository root on Windows. The [local gate](../workflow.md#final-checks) checks
Domain line coverage, and PR CI also gates the launcher and both Presentation projects on Linux; Windows host coverage and the repository-wide analyzer rollout are not established.

## Game cards

The launcher is shared by all games, not an epic; see [launcher.md](launcher.md).

### U1: Ultima I

- **Goal:** faithful port of Ultima I (DOS, 1986/87) as one application, with the original data loaded from the player's own install.
- **Out of scope:** alternate flavors and authoritative multiplayer ([U1-06](../ultima1/decisions.md), Deferred). Multiplayer is an external dependency in another repo, see below.
- **Phase 1 Planning.** Status: the ledger had no `unreviewed` rows when this card was written. Exit: no `unreviewed` ledger rows and the register complete.
- **Phase 2 Execution.** Status: in progress ([roadmap](../ultima1/roadmap.md)). Exit: every decision Accepted and every issue closed.
- **Phase 3 Validation.** Status: not defined; the checklist is a TODO in [ultima1/decisions.md](../ultima1/decisions.md). Exit: checklist in the game file passed and human playthrough sign-off.
- **Decision counts** (refresh by the orchestrator): Accepted 16, Superseded 2, Deferred 1, Open 0, Blocked (human) 0.
- **Files:** [ultima1/decisions.md](../ultima1/decisions.md), [port ledger](../port-ledger.md), [roadmap](../ultima1/roadmap.md).

### U2: Ultima II

- **Goal:** faithful port of Ultima II (Steam `ULTIMAII.EXE`), following the same milestones as U1 ([roadmap](../ultima2/roadmap.md)).
- **Out of scope:** not recorded beyond the roadmap milestones. U2-H enhancements are opt-in, as U1-12, except `steadySound` (U2-H8), which is on by default.
- **Phase 1 Planning.** Status: complete (owner, 2026-12-25); 0 `unreviewed` rows in `ULTIMAII.EXE.csv` (the 37 `blk_` blocks left were reviewed 2026-12-25; the earlier count of 165 was stale), and the roadmap's six open questions are all in the register (U2-P1 to U2-P6). The U2-H enhancement rows (U2-H1 to U2-H6 were decided 2026-12-25: the sidecar, time period, maps, conversation log, the notice for an unusable sidecar, and #292 window and display settings; U2-H7, #300: speed text, U2-H8, #301: steady sound and U2-H9, #302: no-sound notice were decided 2026-12-27); the owner declared the register complete on 2026-12-25 (Phase 1 done). Exit: no `unreviewed` ledger rows and the register complete.
- **Phase 2 Execution.** Status: in progress; the U2-H slices (U2-H1 to U2-H9) are built, and the death screen (U2-P6) already behaves as decided. U2-A to U2-G and U2-I are done (U2-E #194 and U2-F #195 closed 2026-12-24, U2-G #196 closed 2026-12-27); still open: release packaging (#306) and the U2 tracker (#189). Exit: every decision Accepted and every issue closed.
- **Phase 3 Validation.** Status: in progress; the owner passed checklist items 1 to 12 on 2026-12-27 (the DOS runtime comparison, #196, is done; item 11, the release, was signed off the same day on the published builds). Exit: checklist in the game file passed and human playthrough sign-off.
- **Decision counts** (refresh by the orchestrator): Accepted 37, Accepted in part 1, Proposed 0, Superseded 0, Deferred 0, Open 0, Blocked (human) 0.
- **Files:** [ultima2/decisions.md](../ultima2/decisions.md), [port ledger](../port-ledger.md), [roadmap](../ultima2/roadmap.md).

### U3: Ultima III

- **Goal:** Not started.
- **Out of scope:** Not started.
- **Phases:** Planning, Execution and Validation: Not started.
- **Decision counts** (refresh by the orchestrator): 0 in all statuses.
- **Files:** [ultima3/decisions.md](../ultima3/decisions.md), [roadmap](../ultima3/roadmap.md).

### U4: Ultima IV

- **Goal:** Not started.
- **Out of scope:** Not started.
- **Phases:** Planning, Execution and Validation: Not started.
- **Decision counts** (refresh by the orchestrator): 0 in all statuses.
- **Files:** [ultima4/decisions.md](../ultima4/decisions.md), [roadmap](../ultima4/roadmap.md).

## External dependency

Ultima I multiplayer is a separate codebase in another repo, outside this register. [U1-06](../ultima1/decisions.md) (Deferred) stays in the U1 file as a stub that points there.
