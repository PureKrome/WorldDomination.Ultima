# Ultima I MVP decision register

Keep accepted decisions in version control, so they land in the same
commit as the code they affect. Use [GitHub Issues](https://github.com/PureKrome/WorldDomination.Ultima/issues)
for discussion, ownership, dependencies and acceptance checks. Update this page
when an issue changes a decision; split out longer records only when needed.

| ID | Status | Decision | Why / follow-up |
|---|---|---|---|
| U1-01 | Accepted | Faithful DOS behavior in **one application**, with a module per original executable and typed handoffs. | Fidelity is about behavior and data, not spawning one process per DOS EXE. Separate binaries would be a different flavor, not the MVP. |
| U1-02 | Superseded by U1-08 (#155) | Adopt the [Ultima I project layout](coding-standards.md#2-folder-structure). Targeted .NET 11 and a Windows x64 single file, with a WinForms host (replaced by the MonoGame DesktopGL host in #155; `Application` now targets plain `net11.0`). | The layout kept Domain host-independent, which is why only the host changed. [U1-08](#decisions-for-m2-and-m3) replaced the host and extends the RIDs. |
| U1-03 | Accepted | Ship no original assets. Load them from a user's own install; `--game-dir` overrides the Steam default. | The assets are the `.BIN` data files. Text and data embedded in the EXEs are ported into source instead ([U1-16](#ultima-i-mvp-decision-register)); the EXEs are only checked for presence. Never write to the install. See [U1-07](#u1-07-m1-save-storage) for the separate save directory and import policy. |
| U1-04 | Superseded | A portable JSON sidecar next to the app, with CLI overrides; consider a user-scoped fallback when the app folder is read-only. | Replaced by [U1-09](#decisions-for-m2-and-m3): the app folder is treated as read-only, so settings live in the per-user data root. |
| U1-05 | Accepted for M1 | Keep the DOS intro as Ultima I's launcher. Defer a separate multi-game selector. | In M3, [U1-10](#decisions-for-m2-and-m3) adds a shared launcher before the intro; the intro itself is unchanged. |
| U1-06 | Deferred | Alternate flavors and authoritative multiplayer. | No server or networking abstractions in the MVP slice. Share rules and formats when there is a concrete second consumer. Audio moved to [U1-13](#decisions-for-m2-and-m3). |
| U1-07 | Accepted for M1 | Keep saves in one active port directory; bring existing saves over by manual copy only. | [Save storage and recovery policy](#u1-07-m1-save-storage); implementation follows in #2 and #8. In M3, [U1-09](#decisions-for-m2-and-m3) moves the default directory; every other rule stands. |
| U1-16 | Accepted for M1 | **The EXEs are ported, never read.** Everything they hold (text, tables, bitmaps, palettes) is ported verbatim into C# source, like their code. At startup the app only checks that the five EXEs are present in the game directory, as proof of purchase. Game text is the verbatim DOS string at its DOS call point, with the original line breaks, padding and number widths; no paraphrases or invented messages. | Owner decision on #81 (2026-11-24); migration tracked in #120. The `.BIN` data files stay user-supplied ([U1-03](#ultima-i-mvp-decision-register)). Glyphs DOS asks the BIOS to draw (such as ► and ◄) come from no game file, so their IBM PC font bitmaps are hard-coded. Tests use the ported values. Host-only text with no DOS counterpart (window titles, save safety, missing files, hints, refusals) is kept; the approved list is D3 under [deliberate port differences](bugs_and_differences.md#deliberate-port-differences). |
| U1-17 | Accepted | **Land work directly on `main`**: each issue is built in its own Git worktree and lands as one squashed commit, with parallel subagent final checks (faithful port, docs, ledger, tests); no pull requests ([workflow](workflow.md#landing-on-main)). Human-review topics still need approval before landing. | Owner decision (2026-11-24): the PR review step was the bottleneck and merge commits are noise. Squashing per issue keeps one meaningful commit per issue on `main`. Trade-off: no hosted Linux and macOS test run until a release tag runs the [Release workflow](pr-automation.md#release-workflow) (#6). Possible later return: work on a `dev` branch and land it on `main` with rebase-and-merge; GitHub rewrites the commits, so reset `dev` to `main` after each landing. The PR automation from #24 is kept but dormant: its workflows only run on pull requests. |
| U1-19 | Accepted (owner, 2026-11-25; M2-Q2 overruled 2026-11-27) | **Draw ordinary text in the Consolas look, from a fixed bitmap table.** Ordinary game text is drawn per glyph into each 8×8 cell, not from the BIOS bitmaps. The glyphs are `ConsolasGlyphSource`: 1-bit 8×14 masks (3 rows above and below the cell for descenders and accents) rendered once from Consolas at 10 px with GDI grid-fit hinting, the exact pixels the WinForms host drew. The recipe is in `ConsolasGlyphSource.Masks.cs`. No font file, font library or OS font is used, so every OS draws identical pixels. See [auto-decisions M2-Q2](auto-decisions.md#m2-and-m3-design-questions). | Original owner decision (2026-11-25) on the manual runthrough: the port looks slightly lighter than Steam, and the owner accepts that. Owner, 2026-11-27: the #154 Cascadia Mono look was ugly; of embedded Cascadia, Inconsolata, DejaVu Sans Mono, Hack, Terminus and Spleen candidates, Consolas looked best. The owner accepts shipping bitmaps rendered from Consolas (no font file). No OS-specific packages or code. The IBM PC bitmaps stay limited to the glyphs listed under U1-16 (► and ◄). Revisit only if the owner asks. |

## Decisions for M2 and M3

These take effect **after M1** (the faithful port) is complete; until then the M1 rows above apply.
**M2** switches the host to MonoGame and cross-platform; **M3** adds the launcher, settings and enhancements.
Owner decisions recorded in [PR #42](https://github.com/PureKrome/WorldDomination.Ultima/pull/42);
the design detail and remaining open questions are in [enhancements.md](enhancements.md).

| ID | Status | Decision | Why / follow-up |
|---|---|---|---|
| U1-08 | Accepted for M2 | **MonoGame DesktopGL replaces WinForms.** Publish single files for `win-x64`, `linux-x64`, `osx-arm64` and `osx-x64`. | Runs on Windows, Linux and macOS. Only the host changes; Domain does not reference WinForms. **Implemented for win-x64 in #155:** `Application` targets `net11.0` with `UseWindowsForms` and the `-windows` TFM removed, publishes single-file with `IncludeNativeLibrariesForSelfExtract` and trimming off, and the exe name is unchanged; `linux-x64`, `osx-arm64` and `osx-x64` followed in #157 (`scripts/publish_game.ps1 -Runtime <rid>`; the macOS files are ad-hoc signed only when published on a Mac, see [game-files.md](game-files.md#running-the-published-game-on-linux-and-macos)); none of the three has been run yet. The 4:3 rule is whole-pixel fit, not integer scaling ([FrameLayout](../src/WorldDomination.Ultima.One/Presentation/FrameLayout.cs)); key repeats pass through as WinForms did. macOS 26 is the last Intel release, so revisit `osx-x64` when .NET drops it. Raylib-cs is the fallback if a MonoGame spike is blocked. |
| U1-09 | Accepted for M3 | **Per-user data root, following each OS's convention**, holding `world-domination.ultima/settings.json` (launcher) and one folder per game (`ultima1/`) with that game's `settings.json`, saves and sidecars. Windows: `Documents\Games\`. Linux: settings under `$XDG_CONFIG_HOME`, saves under `$XDG_DATA_HOME`. macOS: `~/Library/Application Support/`. Nothing is written beside the app. | The app folder is treated as read-only. CLI flags override for one run without rewriting saved settings. OneDrive syncing Documents is an accepted risk. Saves in the M1 default directory move by manual copy only, per [U1-07](#u1-07-m1-save-storage). The game's own `settings.json` part was brought forward from M3 on owner approval in [#20](https://github.com/PureKrome/WorldDomination.Ultima/issues/20) (2026-11-25); the launcher's file now exists for the port program setting ([launcher](enhancements.md#launcher-finding-games)); the rest stays M3. The game app only read its `settings.json` at first (owner decision on #20, 2026-11-25). **Revised for [U1-11](#decisions-for-m2-and-m3) auto-save (#158): the game may write it, only through `SettingsWriter`** (temp file then replace, unknown keys kept, an unreadable file never overwritten). This is an auto-decision pending owner review, see [auto-decisions.md](auto-decisions.md#158-the-game-writes-settingsjson-revises-the-20-rule). Saves are not moved yet. See [game-files.md](game-files.md#game-settings-settingsjson). |
| U1-10 | Accepted for M3 | **A shared launcher app starts separate game apps.** It finds each original install (Steam, then GOG, then player-chosen folders, which always win), validates the files, and disables unavailable games with the reason. Choosing a game shows that game's options menu unless the player has set "skip this menu" for it, then starts the game with `--game-dir`. An "Options" action on the highlighted game always reopens a skipped menu. | Keeps games isolated and separately releasable, and suits multiplayer being a separate codebase. Each game's DOS intro is unchanged and still runs first inside the game. "Skip this menu" is stored in the launcher's settings. The launcher learns a game's state by running the game exe with `--check`, which prints a JSON result ([game-files.md](game-files.md#check-mode---check); owner decision on #22, 2026-11-25). The first version (Avalonia, #22) is described in [enhancements.md](enhancements.md#launcher-finding-games); the options menu and "Skip this menu" (#159) are described there too. |
| U1-11 | Accepted for M3 | **In-game options overlay** on the physical key left of `1` (`~`). Changes apply live and auto-save; play pauses while it is open, including the 1,500-poll idle "Pass" counter. Free-text fields receive the key instead. | No inter-process communication: the running game owns its overlay. **Implemented in #161:** the key is polled by SDL scancode (GRAVE) and caught before the router in every mode, GEN name entry excepted (it types the character); the overlay opens in SPACE and MONDAIN too and pauses their clocks (auto-decision, see [auto-decisions.md](auto-decisions.md#161-overlay-in-space-and-mondain)); the video adapter is saved at once and applies on the next start ([auto-decisions.md](auto-decisions.md#161-video-adapter-in-the-overlay-applies-on-restart)). |
| U1-12 | Accepted for M3 | **Enhancements are opt-in; defaults are the faithful DOS settings.** Each is a game setting, including the dungeon map. Options that change gameplay, such as a wider overworld view (several sizes), are separate, clearly labelled toggles, off by default. | Faithful play stays the baseline and remains testable. Each gameplay-changing toggle is an accepted, intentional deviation. |
| U1-13 | Accepted for M3 | **Faithful audio:** reproduce the same sound as the original, with its original on/off toggle (`cmd_noise`). | Routines decoded in [OUT notes](exe/OUT.EXE.md#sound-play_sound-10000476-and-cmd_noise-100058bd). Played through the host audio as square waves. Pitch is calibrated to the Steam DOSBox setting (4 µs per delay loop) sounds play in the background, and a full queue drops its oldest waiting sound (approved on #81, 2026-11-24); all three are recorded in [known bugs and port differences](bugs_and_differences.md) as different from the original (owner-approved). Sound packs are not decided. |
| U1-14 | Accepted for M3 | **Options use two JSON files:** a read-only options descriptor beside each game's executable (which options exist, their choices and faithful defaults), and the player's values in `settings.json` in that game's [U1-09](#decisions-for-m2-and-m3) folder. The launcher's options menu and the in-game overlay are both drawn from the descriptor. | The launcher needs the descriptor before the game has ever run, so it ships with the game. A file rather than shared code keeps the launcher independent of games in other codebases. A missing value means the faithful default. |
| U1-15 | Accepted for M3 | **Per-slot sidecar files** hold data the 820-byte record cannot: `PLAYER1.U1.json` beside `PLAYER1.U1`, JSON with a `schemaVersion` and one section per feature (dungeon maps, quest history); unknown sections are kept on rewrite. Identity is the character name plus the record's seed word (`0x32`); on mismatch the sidecar is ignored when read. Written with the record on OUT `Q`, **always overwriting** an existing sidecar whatever its state (foreign, corrupt, unknown or newer schema; owner, 2026-11-26, [#160](auto-decisions.md#160-slot-sidecar-save-rules)), using the [U1-07](#u1-07-m1-save-storage) staging and backup rules; creating a character (new slot or replacement) writes an empty sidecar with the record, overwriting any existing one. Optional: a slot without one loads with empty features. **The dungeon map and quest history are recorded even while their settings are off.** | Keeps the original record byte-compatible. Verified: nothing writes the seed word after creation ([evidence](formats.md#the-seed-word-is-written-only-at-creation-trace)). Manual copy means copying both files. Detail: [enhancements.md](enhancements.md#slot-sidecar-files). |
| U1-18 | Accepted for M3 ([#143](https://github.com/PureKrome/WorldDomination.Ultima/issues/143)) | **Character editing in the launcher and the in-game overlay, applied live.** Players can change a saved character's values from the launcher's options menu (between sessions) and from the `~` overlay (during play, applied to the running game at once, like other live options). It is opt-in: nothing changes until the player edits, and the defaults are the faithful character. Edits stay inside the values the original game can hold, so the original 820-byte record stays valid and the DOS game still loads it. The identity (name and seed word, [U1-15](#decisions-for-m2-and-m3)) is not changed by an edit. | Editing is an intentional deviation, recorded like [U1-12](#decisions-for-m2-and-m3). **Owner answers on #143 (2026-11-25):** (Q1) editable fields are stats, race, class and sex, gold, food, and inventory (armour, weapons and spells owned, plus the readied items), each at its [formats.md](formats.md) offset; (Q2) overlay edits stay in memory and are written on the next OUT `Q`, as [U1-07](#u1-07-m1-save-storage) requires; (Q3) the name is fixed, so the sidecar identity never changes. **Legal ranges (auto-decision [#143](auto-decisions.md#143-character-editing-legal-ranges), traced in [#165](auto-decisions.md#165-character-editing-the-traced-bounds-and-the-page)):** a field is offered only with a bound the EXEs enforce, each cited by address in the [bounds table](formats.md#editable-fields-and-their-bounds-port-only); fields with no traced bound are not offered. Built in #165: the overlay "Edit character" page and the launcher "Edit character" action share one apply function. |

## U1-07: M1 save storage

[Maintainer approval on #7](https://github.com/PureKrome/WorldDomination.Ultima/issues/7#issuecomment-7064032452)
selects a per-user default, manual copy, and the safety rules below. The Windows
default is `%LOCALAPPDATA%\WorldDomination.Ultima\One\Saves`; other hosts use
their OS-appropriate per-user data directory. An explicit `--save-dir` overrides
the default. The game does not show the resolved path (owner, 2026-11-27, #182: the strip under the frame was removed); `--check` still reports it (`saveDirectory`).

**One active directory.** GEN Continue, character creation and OUT saves use only the
exact resolved save directory. The roster starts empty unless that directory
already contains port slots or the player has copied saves into it. To bring a
save from another machine or folder, manually copy it directly into that
exact directory using an empty slot named `PLAYER1.U1` through `PLAYER4.U1`.
Do not scan other folders or use `--game-dir` for saves; it is for assets only.
No automatic import, sync, live link, or silent overwrite. Validate copied
records before making them playable; `inuse.u1` is DOS handoff state, never a
roster slot or import candidate; the port has an [in-process transfer seam](program-flow.md#files-used-as-state).
Preserve the 820-byte slot format and opaque bytes on round-trip.

**Safe writes and recovery.** Refuse unsafe or unwritable destinations with a
clear error and no fallback. Never write into the original install, including
through aliases such as symlinks or junctions. Manual copy is into an empty
slot only; prompt before any in-game replacement of an occupied slot. Write the
complete record to a temporary file in the destination directory, then replace
or move it into place within that directory. On failure, preserve the existing
slot and explicitly report failure, not success. On successful replacement,
retain one previous version.

**Saving the current character.** [OUT Q](exe/OUT.EXE.md#saving-cmd_quit-10005b54) is the
explicit request to save to the slot already being played; it does not prompt for character
replacement or exit to GEN. The write uses the same staging and backup policy. It refuses
a missing slot or changed occupant (directory, filename or record bytes) rather than
overwriting it or creating another slot. Do not externally edit or reconfigure the save
directory while playing. Reload by starting the port and selecting the slot through GEN Continue.

**DOS evidence and intentional deviations.** The [GEN roster trace](exe/GEN.EXE.md#main-menu-and-continue-assembly-verified)
shows `1000:13b2` scanning four numbered slots and marking a slot occupied if the
file opens, without record-length or name validation. The port refreshes the
roster on Continue and rejects unreadable, wrong-size, and malformed-name slots
without treating an all-unusable roster as empty. The [GEN creation trace](exe/GEN.EXE.md#creation-and-replacement)
shows first-unused-slot selection at `1000:1423` and a replacement choice when
full at `1000:14bb`, followed by a direct `wb` write of the 820-byte record at
`12d2..131c`. Keep the fixed slot numbers and explicit replacement choice.
Active-directory isolation, manual copy, validation, and the replace/recovery
policy are deliberate deviations from DOS.

**Implementation follow-up.** [#2](https://github.com/PureKrome/WorldDomination.Ultima/issues/2)
and [#8](https://github.com/PureKrome/WorldDomination.Ultima/issues/8) must cover
these cases with synthetic records and disposable directories, without original
assets or live saves:

- Per-user default and `--save-dir`: initially empty roster; Continue ignores
  valid slots outside the active directory and creation ignores their occupancy.
- A valid manual copy appears in its chosen numbered slot without changing the
  source or other slots; malformed records and `inuse.u1` are not selectable.
- An occupied target is not silently overwritten; declining replacement leaves
  it intact. A successful replacement retains one previous version; a failed
  replacement reports failure and leaves the old record intact. Verify 820-byte
  round-trips preserve opaque bytes.
- Refuse writes to the install, including link or junction aliases, and refuse
  unwritable destinations without falling back to another directory.

## Issue workflow

[M1: Playable Ultima I](https://github.com/PureKrome/WorldDomination.Ultima/milestone/1)
tracks the full campaign and the end-to-end Windows release check. Its
[tracker (#1)](https://github.com/PureKrome/WorldDomination.Ultima/issues/1) links
each gameplay slice. The safe-save decision belongs in M1. M2 switches the host to MonoGame and
cross-platform; persistent settings, the launcher, onboarding and enhancements belong to M3
([milestones](https://github.com/PureKrome/WorldDomination.Ultima/milestones)).
Use GitHub's `Blocked by` relationships to route ready work. See the
[agent workflow](workflow.md)
and [role docs](agents/README.md) for ownership and review gates.

Domain coverage can be collected with `dotnet test --coverage --coverage-output-format cobertura`
from the repository root on Windows. The [local gate](workflow.md#final-checks) checks
Domain line coverage only; Windows host coverage and the repository-wide analyzer rollout are not established.

## Ultima II decision register

| ID | Status | Decision | Why / follow-up |
|---|---|---|---|
| U2-01 | Accepted (owner, 2026-12-19) | **Original bugs in the Ultima II port.** (1) Every original bug is ported faithfully by default, with one switch per bug (`OriginalBugs` in the portable Domain project, default = faithful); the settings UI comes later in a U2 host project. (2) Bugs that crash or hang the game (divide errors, infinite hangs, `WRONG DISK` and `NOT A BLANK PLAYER DISK` waits) are always fixed, with no faithful option. (3) Out-of-range reads that would expose original EXE code bytes or other buffers are refused permanently, with no faithful switch. | Each case is recorded with its class (bug with fix setting, crash/hang bug always fixed, port decision) in [bugs and differences](bugs_and_differences.md). First cases: rows 8 and 9 (switches), 10 and 12 (always fixed), 11 (port decision). Raised on PR #207 (#192). |
| U2-02 | Accepted (owner, 2026-12-21; U2-I, #211) | **Ultima II host choices.** (1) The tile bitmaps (`DS:0630-16af`, 4,224 bytes) are read from the player's installed `ULTIMAII.EXE` at start, after a check that the pointer table and every bitmap header match, and are not copied into the repository. This differs from [U1-16](#ultima-i-mvp-decision-register) ("ported, never read") for Ultima I; porting the table as C# source is the alternative. (2) `PLAYER` lives in the save folder only and a save folder without one is answered with a blank record; the game folder is never written (map and monster files are copied to the save folder on their first write). **Revised by the owner, 2026-12-21: the save location follows the rule [U1-07](#u1-07-m1-save-storage) and [U1-09](#decisions-for-m2-and-m3) have in effect today.** There is one player, so the port CREATES the single `PLAYER` file (the saved character, 0x180 bytes: the record, `0x1a` at 0x100, zeros); later extras (overhead-map show/hide and the like) go in a JSON sidecar `PLAYER.json` beside it, named as [U1-15](#decisions-for-m2-and-m3) names a slot sidecar (the file name plus `.json`, with a `schemaVersion`). In effect now: the save folder is `<local application data>/WorldDomination.Ultima/Two/Saves` (.NET's local data folder: `%LOCALAPPDATA%` on Windows, `~/.local/share` on Linux and macOS, not Application Support; U1-07 pattern; `--save-dir` overrides; refused when inside the game folder) and `settings.json` is in a different place, the per-user data root `<Documents>\Games` (Linux `$XDG_CONFIG_HOME`, macOS Application Support) under `world-domination.ultima/ultima2/` (U1-09 pattern). **Owner answer, 2026-12-21: saves move to the per-user data root together with the other game when U1-09's M3 move is made (accepted);** nothing is written beside the app or into the install. The sidecar is not written yet. The owner's Steam `PLAYER` is not imported (manual copy only, as U1-07). (3) The settings screen is a host-only 40 x 25 screen opened with F1; its four switches (`fixRaceShift`, `fixNameFirstByte`, `fixShopCounterWrap`, `fixClericSisterTitle`) are in `settings.json` and all default to off, which is the faithful behaviour (the fix is off). (4) Window: 4:3 letterbox of the 320 x 200 frame, palette 1 at normal intensity with the IBM CGA RGB values. | See [u2-host.md](u2-host.md). Each part is reversible without touching the Domain. |
| U2-03 | **Accepted** (owner, 2026-12-21; U2-E, #194) | **Combat model and scope.** (1) `MonsterTurn` and `PlayerAttack` return `CombatEvent`s and counters; the texts, flashes and tones are the host's, as for the overworld. (2) The pub BUY gossip fix is a switch using the roll the EXE computes (`FixPubBuyGossipRoll`, row 15). (3) Gold and experience carry loss at 9999 (row 18) is kept without a switch until the owner picks what a full counter does. (4) Spells, ship fire, the tower and dungeon engine, the Minax-kill sequence `72a0` and the host wiring are **not** part of this PR and stay open on #194. (5) Proposed safeguard: `tools/Find-U2InlineStrings.ps1` refuses an output path equal to the input EXE or inside the game directory (added in this PR; no test, per policy), after the installed `ULTIMAII.EXE` was overwritten by mistake with `-ListText`. | See [ULTIMAII-combat.md](exe/ULTIMAII-combat.md). Each part is reversible. |
