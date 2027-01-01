# Enhancements after M1

This file holds the rules, the summary and the enhancements every game shares. Each game's own enhancements are in its folder: [Ultima I](ultima1/enhancements.md) (sections 3 to 9) and [Ultima II](ultima2/enhancements.md) (sections 10 to 18).

**Status:** plans, some already built; each section says what is. M1 (the faithful port) is complete; M2 began with the MonoGame host (#155).
**M2** switches the host to MonoGame and runs on Windows, Linux and macOS (#1). **M3** adds the
launcher, settings and every other enhancement (#2–#8). Every item
is a deliberate deviation from DOS behaviour, so each one needs `review:human` approval and an
entry in [decisions.md](decisions.md) before implementation (see [workflow.md](workflow.md)).

## Ground rules

These apply to every enhancement below.

1. **Faithful by default.** The game starts as a 1:1 port. Each enhancement is an opt-in setting
   (the one exception is `steadySound`, [section 17](ultima2/enhancements.md#17-ultima-ii-steady-sound), on by default),
   so faithful play stays available and testable.
2. **Domain rules stay untouched.** Enhancements read Domain state; they do not change game rules,
   formulas, RNG use or timing (the one exception is `steadySound`, which times the sound as at the fastest speed). A feature that would change gameplay, such as a wider view, is
   called out as such.
3. **The 820-byte save record stays byte-compatible.** Any extra data (dungeon maps, quest history)
   goes in a per-slot sidecar file next to the slot in the game's data folder
   ([data layout](#data-folder-layout), [sidecar files](ultima1/enhancements.md#slot-sidecar-files)). The sidecar follows the
   same copy, replace and overwrite rules as its slot ([U1-07](ultima1/decisions.md#u1-07-m1-save-storage)).
   A slot without a sidecar still loads.
4. **No invented content.** Help text, stat explanations and quest descriptions come from documented
   EXE behaviour (each game's `exe/` notes, for example [Ultima I](ultima1/exe/)). Where the evidence is missing, the text is missing too.
5. **No shipped assets.** Higher-resolution art, sound packs and similar are user-supplied or
   generated at runtime from the user's own install ([U1-03](decisions/epics.md#rules-for-every-epic)).

## Deviations already in the port

| Area | DOS behaviour | Port behaviour |
|---|---|---|
| Save location | Saves next to the game files | Per-user data directory, overridable with `--save-dir`. On Windows this is the `Saved Games` known folder, `World-Domination\Ultima1` under it ([U1-20](decisions/epics.md#rules-for-every-epic), which replaced the `%LOCALAPPDATA%` default of [U1-07](ultima1/decisions.md#u1-07-m1-save-storage)). |

## Summary

| # | Enhancement | Changes gameplay? | Depends on | Milestone and order |
|---|---|---|---|---|
| 1 | [Cross-platform](#1-cross-platform) | No | MonoGame (chosen) | **M2**: everything else is drawn by the host |
| 2 | [Launcher and settings](#2-launcher-and-settings) | No | 1, [data layout](#data-folder-layout) | **M3**, first: holds the toggles for the rest |
| 3 | [Higher resolution](ultima1/enhancements.md#3-higher-resolution) | Stages 1–3 no; stage 4 yes | 1 | **M3**: stage 1 first; later stages as wanted |
| 4 | [Character creation info](ultima1/enhancements.md#4-character-creation-info) | No | GEN creation rules fully mapped | **M3**, after #2; built (#175) |
| 5 | [Save slot details](ultima1/enhancements.md#5-save-slot-details) | No | Record layout (done) | **M3**, after #2; built (#163) |
| 6 | [Dungeon map](ultima1/enhancements.md#6-dungeon-map) | Mildly (it is an aid) | Sidecar format | **M3**, after #5 |
| 7 | [Sound](ultima1/enhancements.md#7-sound) | No | Sound routine reverse-engineered | **M3** (U1-13) |
| 8 | [Quest log](ultima1/enhancements.md#8-quest-log) | No | Sidecar format | **M3**, after #6 (same sidecar) |
| 9 | [Multiplayer](ultima1/enhancements.md#9-multiplayer) | Entirely | — | Separate codebase, separate plan |
| 10 | [Ultima II EGA](ultima2/enhancements.md#10-ultima-ii-ega) | No | EGA art or a recorded analysis of the patch | Later; open (U2-H) |
| 11 | [Ultima II scrolling helm map](ultima2/enhancements.md#11-ultima-ii-scrolling-helm-map) | Mildly (it shows more of the map) | The `V` map (done) | Built (U2-G4) |
| 12 | [Ultima II time period indicator](ultima2/enhancements.md#12-ultima-ii-time-period-indicator) | No | `PLAYER.json` (U2-H1) | Built (U2-H2) |
| 13 | [Ultima II world and dungeon maps](ultima2/enhancements.md#13-ultima-ii-world-and-dungeon-maps) | Mildly (it remembers what was seen) | `PLAYER.json` (U2-H1) | Built (U2-H3) |
| 14 | [Ultima II conversation log](ultima2/enhancements.md#14-ultima-ii-conversation-log) | No | `PLAYER.json` (U2-H1) | Built (U2-H4) |
| 15 | [Ultima II window and display settings](ultima2/enhancements.md#15-ultima-ii-window-and-display-settings) | No (defaults are the faithful look) | Ultima I options (shared `FrameFit`) | Built (U2-H6) |
| 16 | [Ultima II speed text](ultima2/enhancements.md#16-ultima-ii-speed-text) | No | Game speed `[74]` (done) | Built (U2-H7) |
| 17 | [Ultima II steady sound](ultima2/enhancements.md#17-ultima-ii-steady-sound) | Sound timing only (on by default; untick for the original) | Speaker model (done) | Built (U2-H8) |
| 18 | [Ultima II no-sound notice](ultima2/enhancements.md#18-ultima-ii-no-sound-notice) | No (shown only on a failure) | Speaker sink (done) | Built (U2-H9); the switch is proposed, not built |
| 19 | [Release version](#19-release-version) | No | None | Built (L-01) |

---

## 1. Cross-platform

**Goal:** run on Windows, Linux and macOS. Spike findings for MonoGame DesktopGL on .NET 11 and
single-file publish: [m2-spike.md](ultima1/m2-spike.md).

**Today (#155):** `Application` is a MonoGame DesktopGL `WinExe` targeting `net11.0`. `UltimaGame` uploads the
320×200 frame that the portable `Presentation` library composes (#151) to a texture and draws it at 4:3 (`FrameLayout`) with
point sampling (no save path strip since #182). Keyboard input is routed by the portable `InputRouter` (#152); each MonoGame update only
calls `GameRunner.Advance()` (#153), which runs the launcher, OUT, SPACE and MONDAIN clocks on an injected `TimeProvider`
(with `Pause()`/`Resume()` for [U1-11](decisions/launcher.md)) and feeds the portable `PcSpeakerQueue`; errors go through
`IHostDialogs`. `Domain` and `Presentation` are host-independent, so only the host was replaced ([U1-08](decisions/epics.md#rules-for-every-epic), implemented in #155).
The scaling rule is `FrameFit` (shared by both games; `FrameLayout` only adds the side panel): the largest whole-pixel 4:3 rectangle that fits the window, centred, point-sampled, not forced to integer multiples (the rule the WinForms host used).

**What the host has to do** is small: open a window, show a 320×200 indexed framebuffer scaled to
the screen, read the keyboard, run a timer, and (for #7) play generated audio. It does not need a
scene graph, physics or an editor. That favours a thin library over a full engine.

### Options

| Option | What it is | Pros | Cons |
|---|---|---|---|
| **MonoGame (DesktopGL)** | XNA-style framework on SDL + OpenGL | Mature, used by many shipped games on all three OSes. Built-in texture blit, keyboard, and `DynamicSoundEffectInstance` for generated PC-speaker audio. NuGet only; the content pipeline is not needed because we load the original files at runtime. Already named in U1-02. | OpenGL is deprecated on macOS (still works; a Vulkan/Metal backend is in progress). Fixed-function game-loop style. No UI widgets, so the launcher is drawn by hand. |
| **FNA** | Exact XNA 4 reimplementation, now on SDL3 | Very stable, excellent Linux/macOS record, SDL3 GPU backends (Metal/Vulkan/D3D). | Usually consumed as source/submodule plus native libs (fnalibs) rather than a single NuGet; more build setup. No UI widgets. |
| **Raylib-cs** | C# bindings for raylib | Smallest API: window, texture, input and audio in a few calls. Native libs come in the NuGet. Quick to learn. | Thinner ecosystem in .NET; immediate-mode only; bindings lag raylib releases. No UI widgets beyond raygui. |
| **SDL3 bindings (SDL3-CS / Silk.NET)** | Direct access to SDL3 | The cross-platform standard underneath most options; full control; GPU API on Metal/Vulkan/D3D12. | We write the plumbing (texture upload, audio stream, loop) ourselves. More code to own. |
| **Avalonia UI** | Cross-platform XAML UI toolkit | Real widgets, so a rich launcher and settings screens are easy. `WriteableBitmap` can show the framebuffer. Closest to the old WinForms model. | Not a game framework: no audio, frame pacing is less precise, and fullscreen/game input needs care. Audio would need a second library (e.g. OpenAL/SDL). |
| **Godot (.NET)** | Full game engine with editor | Strong export pipeline for all OSes, audio, shaders. | Heavy for a 320×200 framebuffer. Editor/scene workflow fights the code-first, test-first layout. .NET export to macOS/Linux has rough edges. |
| **.NET MAUI** | Microsoft's cross-platform UI | First-party. | No Linux desktop support. Ruled out. |

### Choice

**MonoGame DesktopGL** (owner's choice, 2026-11-22). It covers window, input, scaling and audio in
one dependency. The launcher, settings and in-game overlay (#2) are drawn with the same renderer
rather than a second UI toolkit. Raylib-cs remains the fallback if the MonoGame spike hits a
blocker on any target OS.

Shape the host so the choice is swappable:

```text
Domain           rules, state, formats (unchanged)
Presentation     portable library: frame composition into a 320×200 RGB buffer through software primitives and
                 glyph masks (IGlyphSource, with a `top` row offset for fonts that draw outside the cell;
                 ConsolasGlyphSource, see U1-19); input routing (HostKey, HostKeyEvent, InputRouter,
                 IInputHost); the `GameRunner` clocks over an injected `TimeProvider` (`GameClock`: pausable, with the BIOS tick count);
                 the `PcSpeakerQueue` (PCM pulled by `ReadSamples` in any chunk size, phase carried across reads); `IHostDialogs`
Application      the exe, whose name stays stable for the launcher and `executablePath`: window, texture upload,
                 scaling, keyboard events, the timer or frame loop that calls `GameRunner.Advance()`, an audio sink that pulls
                 `PcSpeakerQueue` (a MonoGame `DynamicSoundEffectInstance` feeds it 5 to 10 ms chunks), dialogs (SDL message box), packaging. MonoGame since #155
                 (auto-decision M2-Q1 b: no separate Host project)
```

### Cross-platform details to settle

- **Per-OS defaults (done, #156).** `--game-dir` defaults per OS (`SteamDefaults`; see [game-files](ultima1/game-files.md#game-settings-settingsjson)). Usage and error text are OS-neutral.
  Save default on non-Windows hosts: `Environment.SpecialFolder.LocalApplicationData`. Per the .NET runtime source (`Environment.GetFolderPathCore.Unix`; not re-read here, to be verified on a Mac with .NET 11), the Unix implementation, macOS included, follows the XDG rule: `$XDG_DATA_HOME` or
  `~/.local/share`, not `~/Library/Application Support`. U1-09 (and the table below) promise `~/Library/Application Support/` for macOS, so the port must
  compute that path itself (as `SettingsLocation` already does for `settings.json`) rather than rely on `LocalApplicationData`. The decision is unchanged; this is a flag.
- **File names (done, #156).** DOS names are case-insensitive (`CASTLE.16`, `inuse.u1`). Asset lookup goes through one case-insensitive `GameFileResolver`;
  case-only duplicates are an explicit error.
- **Packaging.** Single-file publish for each of the four shipped RIDs, with native libraries
  included. macOS needs an `.app` bundle, code signing and notarisation to avoid
  Gatekeeper warnings; Linux could ship as a tarball or AppImage.
- **CI.** Build and test on all three OSes (test only the application, not the CI itself).

### Decided (owner, 2026-11-22)

Recorded as [U1-08](decisions/epics.md#rules-for-every-epic), which supersedes [U1-02](decisions/epics.md#rules-for-every-epic); the host is implemented in #155 (all four RIDs since #157):

- **MonoGame replaces WinForms.** MonoGame supplies the window, input, rendering and audio, so the
  WinForms host is removed rather than kept alongside. The swap touches only the host; Domain does
  not reference WinForms.
- **All four RIDs ship:** `win-x64`, `linux-x64`, `osx-arm64` (Apple Silicon) and `osx-x64` (Intel).
  Apple has said macOS 26 is the last release for Intel Macs, so revisit `osx-x64` once .NET drops it.

---

## 2. Launcher and settings

**Goal:** one place to configure and start the game.

**Today:** the DOS intro runs inside the game ([U1-05](decisions/launcher.md)). The game reads an optional
`settings.json` ([game-files.md](ultima1/game-files.md#game-settings-settingsjson)), which the
[launcher](#launcher-finding-games) edits (the game folder and every option of the descriptor, #159) and the in-game `~` overlay edits and saves live (#161, [built](#overlay-key)).
`--save-dir` stays CLI-only; `--game-dir` and `--video cga|ega|tandy` override the file for one run.

### Flow (owner's direction, 2026-11-22)

```text
 Launcher app (shared)                                     Game app (e.g. Ultima I)
┌───────────────────────────────────────────────┐  starts ┌──────────────────────────────────────┐
│ 1. choose a game ──► 2. game options menu ────┼───────► │ DOS intro (unchanged) ──► play       │
│    (finds installs)   (skipped if "skip this  │ --game- │                 ▲            │       │
│          │             menu" is set)          │   dir   │                 └ `~` overlay┘       │
│          └──── skip set ──────────────────────┼───────► │                                      │
└───────────────────────────────────────────────┘         └──────────────────────────────────────┘
                 both read/write  <data root>/…/ultima1/settings.json  (never at the same time)
```

1. **Launcher: game selection.** A **separate, shared app** shown before any game. It does not
   replace a game's intro. It lists every game in `GameCatalog`, each its own app: Ultima I and II
   are playable, Ultima I Multiplayer links to its website, and III and IV are Coming Soon. U4 Multiplayer may follow. See [launcher](#launcher-finding-games).
2. **Launcher: game options menu.** A second menu shown after choosing a game, with the same options
   as the in-game overlay. Defaults are the faithful 1:1 DOS settings, so starting without changing
   anything gives the original game. The menu includes a launcher-only **"Skip this menu"** setting:
   when on, choosing that game starts it straight away next time.
3. **In-game overlay.** The same game-specific options, opened with the **`~` (tilde)** key. Changes
   apply **live**: changing the display size resizes the window immediately, and toggling an
   enhancement takes effect immediately.
4. **Auto-save.** Every settings change is saved straight away to the
   [data folder](#data-folder-layout). There is no separate "save settings" step.

Splitting launcher and games keeps each game isolated (a crash or update in one does not affect
the others), lets games ship separately, and suits multiplayer being a separate codebase. Memory
savings are minor; each game is small.

### How the launcher and the game share options

The launcher and game are separate processes, so something has to carry live changes into the
running game. Options considered:

| Option | How | Pros | Cons |
|---|---|---|---|
| **A. Hand over through the settings file** (chosen) | The launcher's options menu writes the game's `settings.json`, then starts the game. The running game owns the overlay and writes the same file. They never edit it at the same time. | No inter-process communication; live changes are in-process calls. A game can also start without the launcher. | The launcher has to know each game's options (see below). |
| B. Launcher stays running and pushes changes | Local socket or named pipe | Options code in one place | Two windows competing for focus; a protocol to design and version; a socket can trigger firewall prompts |
| C. Game watches its settings file | Launcher edits, game reloads on change | Simple | Same two-window problem; races on half-written files |

**Chosen: A** (owner, 2026-11-22). The launcher passes the chosen game's location on the command
line (`--game-dir`), which the game already accepts.

**How the launcher learns a game's options** (owner, 2026-11-22; [U1-14](decisions/launcher.md)):
two JSON files with different jobs.

| File | Holds | Where | Written by |
|---|---|---|---|
| Options descriptor | Which options exist: id, label, type, choices, faithful default, live or launcher-only | Beside the game's executable; read-only, ships with the game | Nobody at runtime |
| `settings.json` | The player's chosen values | The game's folder in the [data root](#data-folder-layout) (U1-09) | Launcher options menu and in-game overlay, through `SettingsWriter` (#158) |

The descriptor ships with the game because the launcher needs it before the game has ever run. The
launcher's options menu and the game's overlay are both drawn from the same descriptor, so they
cannot drift apart. A file, rather than a shared code library, keeps the launcher decoupled from
games built in other codebases (such as multiplayer). A missing value in `settings.json` means the
descriptor's faithful default.

**"Skip this menu"** is stored in the launcher's own `settings.json`, per game, because it controls
the launcher, not the game. To get back to a skipped menu, the highlighted game always offers an
"Options" action in the launcher (for example a dedicated key); the in-game overlay also has every
game option.

**Pausing:** the game freezes while the overlay is open, and keystrokes go to the overlay. The
original **does** advance time when the player is idle: OUT, SPACE and MONDAIN each substitute Space
("Pass") after 1,500 polls with no key ([OUT.EXE.md](ultima1/exe/OUT.EXE.md), [SPACE.EXE.md](ultima1/exe/SPACE.EXE.md),
[MONDAIN.EXE.md](ultima1/exe/MONDAIN.EXE.md)). The pause must freeze that poll counter and any idle animation,
then resume exactly where it stopped, so opening the overlay never costs the player a turn.

### Overlay key

**Built (#161).** `UltimaGame` reads the SDL keyboard state (`SDL_GetKeyboardState`, scancode 53 = GRAVE) once per update and edge-detects it, so a held key does not flicker the overlay;
if SDL cannot be asked it falls back to `Keys.OemTilde` (auto-decision M2-Q5). The key-down is reported to `InputRouter` as `HostKey.Oem3` whatever the layout types, and the router handles it (so the
host drops its character) except in GEN name entry (`GenSession` on the Creation screen at the Name step, with no OUT running), where the poll declines and the character is typed. `GameOverlay`
(Presentation) is the menu: Up and Down select, Left and Right (or Enter) change, Esc or the key closes. Opening calls `GameRunner.Pause` and closing `Resume`, so the 1,500-poll idle Pass count
and every clock stand still. It is drawn by `FrameComposer.ComposeOverlay` into a separate 640 x 400 `OverlayBuffer` (the dimmed frame at twice its size plus the panel, same glyph renderer) that the host scales through
`FrameLayout` like the frame. Each change is saved at once through `SettingsWriter`, a default as a missing value; a failed save is shown and the value is kept. A live-apply registry (`OverlayApplier`) maps option ids to
handlers; an option with none shows "applies on restart" until it matches what is running. The video adapter is registered that way ([auto-decisions.md](ultima1/auto-decisions.md#161-video-adapter-in-the-overlay-applies-on-restart)).
Launcher-only and folder options are greyed with "change from the launcher".

The overlay opens with the **`~` key**, bound to the physical key left of `1` (MonoGame
`Keys.OemTilde`) rather than the `~` character. On US layouts the character needs Shift, and on many
European layouts it is an AltGr or dead-key combination.

Checked against the original key handling:

| Where | Does the original use `~`? | Port behaviour |
|---|---|---|
| OUT commands | No. The 30-entry command table (`CS:8f13`) uses letters, arrows, `8` `2` `6` `4`, Space and Esc. Unlisted keys reach the unknown-command handler. | Intercept the key before the command loop, so it never reaches the unknown-command handler |
| GEN name entry (`0c2c`) | Probably: names accept up to 14 printable bytes, and `~` is printable | While a free-text field has focus, the key types into the field; the overlay opens everywhere else |
| SPACE, MONDAIN | Neither reads `~` or any free text | The overlay opens there too and pauses their clocks (auto-decision, [auto-decisions.md](ultima1/auto-decisions.md#161-overlay-in-space-and-mondain)) |

**What needs a restart:** with option A, nearly nothing.

| Kind | Examples | In the overlay |
|---|---|---|
| Live | Window size, fullscreen, filters, volume, enhancement toggles | Applies immediately |
| Live with reload | Video adapter (CGA/EGA/Tandy): reload tile, town and castle graphics | Applies immediately, after a brief reload |
| Launcher only | Game directory, save directory | Shown greyed out with "change from the launcher" |

### Launcher: finding games

The launcher has its own settings file (see the first version below). Chiefly **where each original game is installed** (today that choice is kept in each game's `settings.json`) and **which port program to run**.

- **Auto-detect** in order: Steam (library folders), then GOG (Galaxy/installer locations), per OS.
- **Custom folders:** the player can point any game at any folder; a custom choice always wins over
  auto-detection and is remembered.
- **Validate** each location by checking for the files that game needs.
- **Disabled entries with a reason**, for example: "Original game files not found. Set the folder
  in Settings.", "Folder is missing CASTLE.16", or "Not yet available" for unported games.
- Starts the chosen game's app with its location. The game apps ship beside the launcher by default (the port program setting can point elsewhere).

**First version (#22, Avalonia; historical, Ultima II has since become playable).** `src/WorldDomination.Ultima.Launcher/` (owner answers on #22):

- A list of games from `GameCatalog` (plain data, not a plugin framework). Ultima I is playable; II, III and IV show
  "Coming Soon" with no settings and no start. Ultima I Multiplayer has no local game: its row shows a "Play online" button that opens
  [its website](ultima1/enhancements.md#9-multiplayer) in the default browser (owner request, 2027-01-02); if the browser does not open, the row shows "Could not open the browser" with the address in its tooltip. A banner sits above the list (see below).
- Row buttons run in this order: settings cog, then Options (both games), then Start. Ultima I's Options window also has "Edit character..." and Ultima II's holds the fix switches, the optional extras, the window and display choices (window size, full screen, scaling, pixel shape; #292) and "Edit character..." (#285). Both windows scroll and stay inside the screen (#284). Each Options window is a short menu, not one long list: "Edit character...", "Main game settings..." (game folder, video, window, volume) and "In-game settings..." (fixes and extras), with a Back button on each page; `OptionGroups` says which page an option is on, and an option it does not list goes to In-game settings. Ultima II's pages are two columns wide (its in-game page has 17 options: 11 fix switches and 6 extras); Ultima I's are one.
- Each game has two locations: the **original game install** (the folder below) and the **port program** (the exe the launcher checks and starts).
  The port program defaults to the game exe beside the launcher; the player can choose another full path in Settings (blank means the default).
- Ultima I's status comes from running the port program with `--check` (plus `--game-dir` when the launcher has a folder) and
  reading the JSON ([check mode](ultima1/game-files.md#check-mode---check)): "Ready", "Not Found" (the game ran but the original files are missing) or
  "Cannot check"; "Port not found" when there is no exe at the resolved path (nothing is run and Start stays off). The (i) tooltip lists the port
  program and where it came from ("chosen in Settings" or "beside the launcher"), the game
  folder and where it came from, the save folder, the settings file, and the missing programs and files.
- The cog opens a settings dialog with a folder picker ("Game folder", with "Use automatic detection") and a file picker ("Port program", `.exe`
  filter on Windows, with "Use the default"); no typed paths. Saving writes the game folder to the game's `settings.json` and the port program to the
  launcher's own `settings.json` (temp file, then replace; folders are created), then refreshes the status. Both files are read and the port path
  checked before either is written. A `settings.json` that exists but cannot be read is never overwritten: the dialog says so instead and stays open,
  as it does for any write failure. The launcher never writes into a game install.
- The launcher's own `settings.json` is `<data root>/world-domination.ultima/settings.json` (same root as the game's, [U1-09](decisions/launcher.md);
  the launcher reuses `SettingsLocation.ResolveRoot`). The game never reads it. Per game, keyed by game id; unknown keys are kept on save, property names are
  not case-sensitive but game ids are (lowercase, e.g. `ultima1`), comments and trailing commas are accepted:

  ```json
  { "games": { "ultima1": { "executablePath": "D:\\Games\\WDU\\WorldDomination.Ultima.One.Application.exe" } } }
  ```

  `executablePath` must be a full path. A stored path that is not (or is blank) is not used: the default applies and the tooltip says so.
- Port program precedence: the path chosen in Settings, else the game exe beside the launcher (`.exe` on Windows).
- Ultima II has a cog too (U2-L3, U2-L4). Its dialog has the same two blocks as Ultima I: "Game folder" (Choose game folder..., Use automatic detection) and "Port program" (Choose port program..., Use the default). The folder is saved in the Ultima II port's own `settings.json` (`<Documents>\Games\world-domination.ultima\ultima2\settings.json`, key `gameDirectory`; other keys are kept and an unreadable file is never overwritten, as for Ultima I), the port program in the launcher's `settings.json` under `ultima2`; both files are read and checked before either is written. The folder precedence is the same (chosen, then Steam, then GOG): Steam reads `appmanifest_3067490.acf` (the app id of "Ultima II: The Revenge of the Enchantress"), GOG matches the registered name ("Ultima 2" or "Ultima II"). `--check` and Start pass `--game-dir <folder>` when a folder is known and no argument when none is, and the status tooltip shows the folder and where it came from. The Ultima II port accepts only `--game-dir <folder>`, so a folder is never passed bare.
- Folder precedence (U1-10): the folder chosen in Settings, then Steam, then GOG. Steam: registry `SteamPath` (falling back to the machine-wide `InstallPath` when it is missing or blank), `libraryfolders.vdf`, then
  `appmanifest_3067480.acf` (the app id of "Ultima I: The First Age of Darkness", read from a local Steam install) and its `installdir`. GOG:
  the registry `GOG.com\Games` entries, matched by the registered game name (no GOG id was available to verify, so none is hard-coded).
- Start runs the port program with `--game-dir <folder>` and leaves it running.
- A banner above the list (`GameBanner`, rotation in `BannerRotation`): each game with art embedded in the launcher exe gets a slide, the
  hero image (`Media/<Game>/library_hero.jpg`, resource `Banner.<id>.hero`) with an optional logo (`logo.png`, `Banner.<id>.logo`) over its left side.
  With more than one slide they cross-fade every 6 seconds; with one it stays still; with none there is no banner. Ultima I and Ultima II have art. A round button over the top right corner pauses and resumes the rotation (⏸ while it runs, ▶ while paused; `BannerRotation.TogglePause`); it starts running, and the choice is not saved.
  The art is the game's Steam Library artwork; the owner chose to ship it as an exception to the asset rule (2026-11-28, credited in `NOTICE`), which settles the copyright point on #22. The Ultima II art follows the same rule (U2-L3).
- Linux and macOS use the default Steam folders; GOG is not detected there.

**Options menu and "Skip this menu" (#159, [U1-10](decisions/launcher.md)).** `LauncherFlow` (Launcher.Domain) is the flow: the Start button chooses the
game; when "Skip this menu" is on for it the game starts straight away (with `--game-dir`), otherwise its options menu opens first, and Start in that menu starts
the game. An **Options** button on the game's row always opens the menu, skipped or not (it works even when the game is not ready, so the folder can be fixed).

- The menu is a dialog with one control per option of the game's descriptor (`ultima1.options.json`, read from beside the port program, else the copy embedded in the launcher; see
  [game-files.md](ultima1/game-files.md#options-descriptor-ultima1optionsjson)): a check box for `bool`, a drop-down for `choice`, a number box for `int`, and for
  `folder` the current path, a folder picker and "Use automatic detection". `launcherOnly` options (the game folder) are editable here; the overlay will grey them out.
- There is no Save button: every change is written at once to the game's `settings.json` through `SettingsWriter` (unknown keys kept, an unreadable file never
  overwritten; a failure is shown in the dialog and nothing changes). Choosing an option's default removes its value from the file, since a missing value means the default.
- A missing or invalid descriptor shows the reason in place of the options ("Options are not available: ultima1.options.json was not found beside the port program.");
  "Skip this menu" and Start still work.
- Below the options, a **Skip this menu** check box is saved at once to the launcher's own `settings.json` as `games.ultima1.skipOptionsMenu` (`true`; off removes the key; unknown keys kept).
  A note says to use Options on the game list to see the menu again. Start in the menu is off when the game is not ready.
- Ultima II works the same way: its Options window has the **Skip this menu** check box (saved as `games.ultima2.skipOptionsMenu`) and Start and Close buttons, and Start on the game list opens that window first unless it is skipped.
- The cog's Settings dialog stays (game folder and port program); its game-folder save now also goes through `SettingsWriter`.
- Published as a trimmed, compressed, self-contained single file with `scripts/publish_launcher.ps1 -Runtime <rid>` (win-x64, linux-x64, osx-arm64, osx-x64). It expects the game exe
  (`WorldDomination.Ultima.One.Application.exe` on Windows) in the same folder.

### Data folder layout

The app folder is treated as **read-only** (Program Files, a macOS `.app` bundle, `/usr/...`), so
nothing is written next to the executable. Instead, one per-user data root holds launcher settings
and a folder per game:

```text
<data root>/world-domination.ultima/
    settings.json          launcher: port program per game; later last game chosen, preferences
    ultima1/
        settings.json      Ultima I options (faithful defaults)
        PLAYER1.U1 …       save slots, plus their sidecar files (#6, #8); not on Windows, where saves live in Saved Games (U1-20)
    ultima2/ …             future games
```

**Data root per OS** (each follows its platform's convention):

| OS | Root | Notes |
|---|---|---|
| Windows | `Documents\Games\` | Owner's choice. Common in practice (`Documents\My Games\…`). Settings only. Saves are not here: they go to Microsoft's designated `%USERPROFILE%\Saved Games` folder ([U1-20](decisions/epics.md#rules-for-every-epic)). OneDrive may sync Documents; that risk is accepted. |
| Linux | Saves: `$XDG_DATA_HOME` (default `~/.local/share/`). Settings: `$XDG_CONFIG_HOME` (default `~/.config/`). | Strict XDG convention, so the tree is split: the same `world-domination.ultima/…` layout appears under both roots, holding `settings.json` files under config and saves and sidecars under data. |
| macOS | `~/Library/Application Support/` | Platform convention (owner, 2026-11-22). |

- **One settings file per game** keeps each game folder self-contained when copied.
- `--save-dir` overrides the game's folder for that run.

This replaces [U1-04](ultima1/decisions.md)'s proposal of a JSON file next to the app, and changes
[U1-07](ultima1/decisions.md#u1-07-m1-save-storage)'s default save directory
(`%LOCALAPPDATA%\WorldDomination.Ultima\One\Saves`, since moved to Saved Games by [U1-20](decisions/epics.md#rules-for-every-epic)).

### Open questions

- Recheck the overlay key against SPACE and MONDAIN key handling once they are fully mapped.

---

## 19. Release version

Built (owner, 2026-12-27; [L-01](decisions/launcher.md), #307). A port addition: neither original shows a version. The version is the tag of the release (`v0.1.0` gives `0.1.0`, the first release), set by release CI and never committed (owner change, 2026-12-27): `Directory.Build.props` holds the placeholder `<Version>0.0.0</Version>`, so a dev build shows `Version 0.0.0`. `release.yml` runs `scripts/get_release_version.ps1` on a tag push (after checkout and setup-dotnet), which fails the run unless the tag is `v` + MAJOR.MINOR.PATCH with an optional `-prerelease`, and passes the result to the publish scripts as `-Version` (`-p:Version=`); a manual run without a tag publishes `0.0.0-manual`. Every assembly carries it as its informational version and `ProductVersion` (`Shared/Presentation`) reads it, dropping any `+commit` suffix. Where it shows: the launcher (grey `Version 0.1.0`, right-aligned under the game list); Ultima I (the options overlay, which is its settings screen: `Version 0.1.0` at the right of the `OPTIONS` title line, and on both title screens, the loading screen and the credits screen, as a centred footer on text row 24 in the screen's text colour); Ultima II (F1 settings screen row 1, column 9, `VERSION 0.1.0`, under the title; the title screen row 24, centred at column 13). Nothing else on any screen changes and no timing changes.

---

## Decisions

Recorded in [epics.md](decisions/epics.md#rules-for-every-epic) (U1-08, U1-12, U1-13), [launcher.md](decisions/launcher.md) (U1-09, U1-10, U1-11, U1-14, U1-18, L-01) and [ultima1/decisions.md](ultima1/decisions.md) (U1-15). U1-08 is M2; the rest are M3.

| ID | Topic |
|---|---|
| U1-08 | MonoGame replaces WinForms; ship `win-x64`, `linux-x64`, `osx-arm64`, `osx-x64` (**M2**; revises U1-02) |
| U1-09 | Per-user data root per OS convention (replaces U1-04; moves U1-07's default directory; saves then moved again, U1-20) |
| U1-10 | Shared launcher, per-game options menu with "skip this menu" and an "Options" action, separate game apps (revises U1-05) |
| U1-11 | Live `~` overlay owned by the game; pauses play and the idle-pass counter |
| U1-12 | Enhancements opt-in with faithful defaults, including the dungeon map; gameplay-changing toggles (wider view) off by default |
| U1-13 | Faithful audio: the same sound as the original (takes audio out of U1-06's deferral) |
| U1-14 | JSON options descriptor beside the game (now also embedded, see game-files.md); JSON `settings.json` in the U1-09 data root |
| U1-15 | Slot sidecar files (`PLAYER1.U1.json`): format, identity check, lifecycle; dungeon map and quest history recorded even while their settings are off |
