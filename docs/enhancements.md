# Enhancements after M1

**Status:** plans, some already built; each section says what is. M1 (the faithful port) is complete; M2 began with the MonoGame host (#155).
**M2** switches the host to MonoGame and runs on Windows, Linux and macOS (#1). **M3** adds the
launcher, settings and every other enhancement (#2–#8). Every item
is a deliberate deviation from DOS behaviour, so each one needs `review:human` approval and an
entry in [decisions.md](decisions.md) before implementation (see [workflow.md](workflow.md)).

## Ground rules

These apply to every enhancement below.

1. **Faithful by default.** The game starts as a 1:1 port. Each enhancement is an opt-in setting
   (the one exception is `steadySound`, [section 17](#17-ultima-ii-steady-sound), on by default),
   so faithful play stays available and testable.
2. **Domain rules stay untouched.** Enhancements read Domain state; they do not change game rules,
   formulas, RNG use or timing (the one exception is `steadySound`, which times the sound as at the fastest speed). A feature that would change gameplay, such as a wider view, is
   called out as such.
3. **The 820-byte save record stays byte-compatible.** Any extra data (dungeon maps, quest history)
   goes in a per-slot sidecar file next to the slot in the game's data folder
   ([data layout](#data-folder-layout), [sidecar files](#slot-sidecar-files)). The sidecar follows the
   same copy, replace and overwrite rules as its slot ([U1-07](decisions/u1.md#u1-07-m1-save-storage)).
   A slot without a sidecar still loads.
4. **No invented content.** Help text, stat explanations and quest descriptions come from documented
   EXE behaviour ([docs/exe/](exe/)). Where the evidence is missing, the text is missing too.
5. **No shipped assets.** Higher-resolution art, sound packs and similar are user-supplied or
   generated at runtime from the user's own install ([U1-03](decisions/epics.md#rules-for-every-epic)).

## Deviations already in the port

| Area | DOS behaviour | Port behaviour |
|---|---|---|
| Save location | Saves next to the game files | Per-user data directory, overridable with `--save-dir`. On Windows this is the `Saved Games` known folder, `World-Domination\Ultima1` under it ([U1-20](decisions/epics.md#rules-for-every-epic), which replaced the `%LOCALAPPDATA%` default of [U1-07](decisions/u1.md#u1-07-m1-save-storage)). |

## Summary

| # | Enhancement | Changes gameplay? | Depends on | Milestone and order |
|---|---|---|---|---|
| 1 | [Cross-platform](#1-cross-platform) | No | MonoGame (chosen) | **M2**: everything else is drawn by the host |
| 2 | [Launcher and settings](#2-launcher-and-settings) | No | 1, [data layout](#data-folder-layout) | **M3**, first: holds the toggles for the rest |
| 3 | [Higher resolution](#3-higher-resolution) | Stages 1–3 no; stage 4 yes | 1 | **M3**: stage 1 first; later stages as wanted |
| 4 | [Character creation info](#4-character-creation-info) | No | GEN creation rules fully mapped | **M3**, after #2; built (#175) |
| 5 | [Save slot details](#5-save-slot-details) | No | Record layout (done) | **M3**, after #2; built (#163) |
| 6 | [Dungeon map](#6-dungeon-map) | Mildly (it is an aid) | Sidecar format | **M3**, after #5 |
| 7 | [Sound](#7-sound) | No | Sound routine reverse-engineered | **M3** (U1-13) |
| 8 | [Quest log](#8-quest-log) | No | Sidecar format | **M3**, after #6 (same sidecar) |
| 9 | [Multiplayer](#9-multiplayer) | Entirely | — | Separate codebase, separate plan |
| 10 | [Ultima II EGA](#10-ultima-ii-ega) | No | EGA art or a recorded analysis of the patch | Later; open (U2-H) |
| 11 | [Ultima II scrolling helm map](#11-ultima-ii-scrolling-helm-map) | Mildly (it shows more of the map) | The `V` map (done) | Built (U2-G4) |
| 12 | [Ultima II time period indicator](#12-ultima-ii-time-period-indicator) | No | `PLAYER.json` (U2-H1) | Built (U2-H2) |
| 13 | [Ultima II world and dungeon maps](#13-ultima-ii-world-and-dungeon-maps) | Mildly (it remembers what was seen) | `PLAYER.json` (U2-H1) | Built (U2-H3) |
| 14 | [Ultima II conversation log](#14-ultima-ii-conversation-log) | No | `PLAYER.json` (U2-H1) | Built (U2-H4) |
| 15 | [Ultima II window and display settings](#15-ultima-ii-window-and-display-settings) | No (defaults are the faithful look) | Ultima I options (shared `FrameFit`) | Built (U2-H6) |
| 16 | [Ultima II speed text](#16-ultima-ii-speed-text) | No | Game speed `[74]` (done) | Built (U2-H7) |
| 17 | [Ultima II steady sound](#17-ultima-ii-steady-sound) | Sound timing only (on by default; untick for the original) | Speaker model (done) | Built (U2-H8) |
| 18 | [Ultima II no-sound notice](#18-ultima-ii-no-sound-notice) | No (shown only on a failure) | Speaker sink (done) | Built (U2-H9); the switch is proposed, not built |
| 19 | [Release version](#19-release-version) | No | None | Built (L-01) |

---

## 1. Cross-platform

**Goal:** run on Windows, Linux and macOS. Spike findings for MonoGame DesktopGL on .NET 11 and
single-file publish: [m2-spike.md](m2-spike.md).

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

- **Per-OS defaults (done, #156).** `--game-dir` defaults per OS (`SteamDefaults`; see [game-files](game-files.md#game-settings-settingsjson)). Usage and error text are OS-neutral.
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
`settings.json` ([game-files.md](game-files.md#game-settings-settingsjson)), which the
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
   replace a game's intro. Today it lists only Ultima I; later entries may include U1 Multiplayer,
   U2, U3, U4 and U4 Multiplayer, each its own app. See [launcher](#launcher-finding-games).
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
("Pass") after 1,500 polls with no key ([OUT.EXE.md](exe/OUT.EXE.md), [SPACE.EXE.md](exe/SPACE.EXE.md),
[MONDAIN.EXE.md](exe/MONDAIN.EXE.md)). The pause must freeze that poll counter and any idle animation,
then resume exactly where it stopped, so opening the overlay never costs the player a turn.

### Overlay key

**Built (#161).** `UltimaGame` reads the SDL keyboard state (`SDL_GetKeyboardState`, scancode 53 = GRAVE) once per update and edge-detects it, so a held key does not flicker the overlay;
if SDL cannot be asked it falls back to `Keys.OemTilde` (auto-decision M2-Q5). The key-down is reported to `InputRouter` as `HostKey.Oem3` whatever the layout types, and the router handles it (so the
host drops its character) except in GEN name entry (`GenSession` on the Creation screen at the Name step, with no OUT running), where the poll declines and the character is typed. `GameOverlay`
(Presentation) is the menu: Up and Down select, Left and Right (or Enter) change, Esc or the key closes. Opening calls `GameRunner.Pause` and closing `Resume`, so the 1,500-poll idle Pass count
and every clock stand still. It is drawn by `FrameComposer.ComposeOverlay` into a separate 640 x 400 `OverlayBuffer` (the dimmed frame at twice its size plus the panel, same glyph renderer) that the host scales through
`FrameLayout` like the frame. Each change is saved at once through `SettingsWriter`, a default as a missing value; a failed save is shown and the value is kept. A live-apply registry (`OverlayApplier`) maps option ids to
handlers; an option with none shows "applies on restart" until it matches what is running. The video adapter is registered that way ([auto-decisions.md](auto-decisions.md#161-video-adapter-in-the-overlay-applies-on-restart)).
Launcher-only and folder options are greyed with "change from the launcher".

The overlay opens with the **`~` key**, bound to the physical key left of `1` (MonoGame
`Keys.OemTilde`) rather than the `~` character. On US layouts the character needs Shift, and on many
European layouts it is an AltGr or dead-key combination.

Checked against the original key handling:

| Where | Does the original use `~`? | Port behaviour |
|---|---|---|
| OUT commands | No. The 30-entry command table (`CS:8f13`) uses letters, arrows, `8` `2` `6` `4`, Space and Esc. Unlisted keys reach the unknown-command handler. | Intercept the key before the command loop, so it never reaches the unknown-command handler |
| GEN name entry (`0c2c`) | Probably: names accept up to 14 printable bytes, and `~` is printable | While a free-text field has focus, the key types into the field; the overlay opens everywhere else |
| SPACE, MONDAIN | Neither reads `~` or any free text | The overlay opens there too and pauses their clocks (auto-decision, [auto-decisions.md](auto-decisions.md#161-overlay-in-space-and-mondain)) |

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

- A list of games from `GameCatalog` (plain data, not a plugin framework). Ultima I is playable; Ultima I Multiplayer, II, III and IV show
  "Coming Soon" with no settings and no start. A banner sits above the list (see below).
- Row buttons run in this order: settings cog, then Options (both games), then Start. Ultima I's Options window also has "Edit character..." and Ultima II's holds the fix switches, the optional extras, the window and display choices (window size, full screen, scaling, pixel shape; #292) and "Edit character..." (#285). Both windows scroll and stay inside the screen (#284). Each Options window is a short menu, not one long list: "Edit character...", "Main game settings..." (game folder, video, window, volume) and "In-game settings..." (fixes and extras), with a Back button on each page; `OptionGroups` says which page an option is on, and an option it does not list goes to In-game settings. Ultima II's pages are two columns wide (its in-game page has 17 options: 11 fix switches and 6 extras); Ultima I's are one.
- Each game has two locations: the **original game install** (the folder below) and the **port program** (the exe the launcher checks and starts).
  The port program defaults to the game exe beside the launcher; the player can choose another full path in Settings (blank means the default).
- Ultima I's status comes from running the port program with `--check` (plus `--game-dir` when the launcher has a folder) and
  reading the JSON ([check mode](game-files.md#check-mode---check)): "Ready", "Not Found" (the game ran but the original files are missing) or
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
  [game-files.md](game-files.md#options-descriptor-ultima1optionsjson)): a check box for `bool`, a drop-down for `choice`, a number box for `int`, and for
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

### Game-specific options (Ultima I)

| Option | Launcher | Overlay (live) | Notes |
|---|---|---|---|
| Game directory | Yes | No | Validates that the expected files exist; assets cannot be swapped mid-game |
| Video adapter: CGA, EGA, Tandy | Yes | Saved at once, applies on restart (#161) | The original loads its tile set once at startup; switching live means rebuilding every session, a Domain change, so the overlay saves it and the next start uses it |
| Display: window size (2x, 3x, 4x of 320 x 240), full screen, fit or whole-number scaling, 4:3 or square pixels (#162, stage 1 of #3) | Yes | Yes (live) | Window resizes immediately; defaults are the M2 look. Filters (stage 2) are not built |
| Dungeon map and quest log (#164, #186) | Yes | Yes (live) | `dungeonMap` and `questLog`, off by default. Each adds a part of the side panel beside the frame (no overlay page since [#186](auto-decisions.md#186-map-and-quest-log-only-in-the-side-panel-owner-request-2026-11-27)) (the map only in a dungeon; F11 and F12 hide or show each part, [auto-decision](auto-decisions.md#side-panel-beside-the-game-frame-owner-request-2026-11-26)); the map is recorded either way |
| Map reveals | Yes | Yes (live) | `mapReveals`, off by default. The dungeon map also shows unfound secret doors (grey `S`) and live monsters on explored cells as letters ([auto-decision](auto-decisions.md#dungeon-map-reveals-owner-request-2026-11-26)) |
| Keep level changes | Yes | Yes (live) | `keepLevelChanges`, off by default. A gameplay change: while the player stays in one dungeon, a level keeps its destroyed force fields and found secret doors between ladders; leaving the dungeon or dying resets them ([auto-decision](auto-decisions.md#187-force-fields-on-the-map-and-keep-level-changes-owner-request-2026-11-27)) |
| Free turning | Yes | Yes (live) | `freeTurning`, off by default. A gameplay change: turning in a dungeon still counts as a turn, but the monsters neither move nor attack after it ([auto-decision](auto-decisions.md#free-turning-owner-request-2026-11-26)) |
| Turn count and coordinates | Yes | Yes (live) | `turnCount` and `coordinates`, off by default. Lines at the foot of the side panel: the game's turn counter whenever OUT runs, and the overworld x/y while on the overworld ([auto-decision](auto-decisions.md#turn-count-and-coordinates-owner-request-2026-11-27)) |
| Character creation info page (#175) | Yes | Yes (live) | `creationInfo`, off by default. Adds the "Creation info" page to the overlay while GEN creates a character |
| Enhancement toggles (#3–#8) | Yes | Yes | All off by default |
| Audio volume (0 to 100) and mute (#162, stage 2 of #7) | Yes | Yes (live) | Scale the sink's samples; mute gives zeros. `cmd_noise` keeps its own in-game toggle, independent of mute (U1-13) |
| Custom fixes (each opt-in, off by default) | Yes | Yes, if feasible | Each one is a deliberate deviation from DOS and needs `review:human` approval. First candidate: at 9,999 coins DOS prints `Thou dost find:` and nothing after it (see [OUT notes, capped coins](exe/OUT.EXE.md)); a fix would complete that line. Add a row per fix as it is approved. |
| Character editing (U1-18, [#143](https://github.com/PureKrome/WorldDomination.Ultima/issues/143), built in #165) | "Edit character..." in the options menu: pick a slot, change values, Save (staged write, sidecar kept) | "Edit character" page (Tab, only while OUT runs with a character): changes the running session in memory, written on the next OUT `Q` | Opt-in; nothing changes until the player edits. Fields and bounds: [formats.md](formats.md#editable-fields-and-their-bounds-port-only). Name and seed word are never edited. One apply function (`CharacterEditor`) serves both. Close the game before using the launcher: a running game's next `Q` is refused (the slot changed), so the edit stays on disk. No quit warning, because the original has no quit command. |
| Character editing, Ultima II ([U2-L1](decisions.md)) | "Edit character..." in the Ultima II Options window (#285): the one `PLAYER` character, its name, values and items, Save (staged write, `PLAYER.bak` kept) | None | Opt-in; launcher only. Fields and bounds: [formats.md](formats.md#editable-fields-ultima-ii-port-only). A save is refused when `PLAYER` changed since it was loaded; close the game first. |

CLI flags (`--game-dir`, `--save-dir`, `--video`) keep working for scripted starts and override the
saved settings for that run without overwriting them.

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

This replaces [U1-04](decisions/u1.md)'s proposal of a JSON file next to the app, and changes
[U1-07](decisions/u1.md#u1-07-m1-save-storage)'s default save directory
(`%LOCALAPPDATA%\WorldDomination.Ultima\One\Saves`, since moved to Saved Games by [U1-20](decisions/epics.md#rules-for-every-epic)).

### Slot sidecar files

The original save is a fixed 820-byte record with no spare room, so new per-character data (the
dungeon map in #6, quest history in #8) goes in a companion file beside each slot (owner, 2026-11-22; [U1-15](decisions/u1.md)):

- **Name:** the slot name plus `.json`, for example `PLAYER1.U1.json` beside `PLAYER1.U1`.
- **Content:** JSON with a `schemaVersion`, a character identity, and one section per feature
  (`dungeonMaps`, `questHistory`). Unknown sections in a usable file are kept on rewrite.
- **Identity check:** the character's name and the record's seed word (offset `0x32`), which is set
  at creation and differs between characters ([formats.md](formats.md)). Nothing writes
  the seed after creation (traced in OUT, GEN, SPACE and MONDAIN: [formats.md](formats.md#the-seed-word-is-written-only-at-creation-trace)). If the identity does not match the slot, the sidecar is ignored when
  read, so a slot copied in without its sidecar, or with someone else's, never shows the wrong map; the next Q
  overwrites it.
- **Lifecycle:** follows [U1-07](decisions/u1.md#u1-07-m1-save-storage). Written with the same
  temporary-file-then-replace method, alongside the record on OUT `Q`. Creating a character (in an
  empty slot or as a replacement) writes an empty sidecar with the record, overwriting any existing file and keeping
  it as the `.bak` (#160). Manual copy means copying both files.
- **Optional:** a slot without a sidecar loads normally; the features start empty.
- **Status (#160):** the file, identity check, staged write with `.bak` and the empty sidecar written at creation are in the Domain
  (`SlotSidecar`, `PlayerSlotStorage`), format in [formats.md](formats.md#slot-sidecar-playernu1json-port-only). The
  `questHistory` (#160) and `dungeonMaps` (#164) sections are written. Decisions the issue left open: Q always overwrites an
  existing sidecar, whatever its state (foreign, corrupt, unknown or newer schema), keeping the old file as the `.bak`
  (owner, 2026-11-26); Q always writes the sidecar, even with no history, so the identity is on file.

### Open questions

- Recheck the overlay key against SPACE and MONDAIN key handling once they are fully mapped.

---

## 3. Higher resolution

**Goal:** a sharper, larger picture on modern screens.

**Why this is not one setting:** the original renders everything into a **320×200** frame with
16-colour palettes. The pieces are built differently, so "higher resolution" means different things
for each:

| Piece | How it is made | What higher resolution can mean |
|---|---|---|
| Overworld | 16×16 tile bitmaps (`*TILES.BIN`), 19×9 view (304×144) | Scaling and filtering; optional user tile packs; a wider view changes gameplay |
| Towns and castles | 8×8 tile bitmaps (`*TOWN.BIN`), 38×18 maps | Same as overworld |
| Title picture | `CASTLE.16` / `CASTLE.4`: a fixed 320×200 bitmap | Scaling and filtering only; there are no more pixels to show |
| Ending | `NIF.BIN`: a 320×168 1-bpp bitmap | Scaling and filtering only |
| Dungeons | Wireframe **drawn from line coordinates** at runtime | Can be redrawn natively at any resolution with crisp lines |
| Text | 8×8 bitmap font | Scaling, or an optional modern font |
| Space (SPACE.EXE) | Not yet reverse-engineered | Decide once the renderer is understood |

Also note that 320×200 on a 4:3 display uses **non-square pixels** (each pixel is 1.2 times taller
than it is wide); the current host already corrects for this. Exact integer scaling needs different
horizontal and vertical factors (for example 5×6 gives 1600×1200).

### Stages

1. **Scaling and fullscreen** (no fidelity risk): resizable window, fullscreen, integer or
   fit-to-screen scaling, correct 4:3 or square-pixel modes. **Built (#162)** as live options (`windowSize`, `fullscreen`, `scaling`, `aspect`); `FrameFit` (Shared) holds the rectangle maths, and the defaults (640 x 480 window, fit, 4:3) are the M2 behaviour. Fullscreen is borderless at the desktop size. Whole-number scaling uses 320 x 240 steps at 4:3 and 320 x 200 steps with square pixels, and falls back to fit when not even 1x fits.
2. **Filters** (no fidelity risk): pixel-art upscalers (Scale2x/EPX, hqx, xBRZ) and an optional CRT
   shader. Applied to the final frame, so every screen benefits, including `CASTLE.16`.
3. **Native vector dungeons** (no gameplay change): render the dungeon wireframe at output resolution
   from the same line geometry. Depends on the
   [pixel-exact wireframe work](roadmap.md#4-dungeons-provisional-see-exeout-dungeonsmd) being documented.
   Check whether dungeon monsters are line-drawn too.
4. **Wider view / widescreen** (**changes gameplay**, accepted deviation, U1-12): showing more than
   19×9 tiles reveals monsters and terrain the original hides. A **separate toggle, off by default**,
   offering several view sizes and clearly labelled as different from the original.
5. **User tile packs** (optional): load replacement high-resolution tiles from a user folder, falling
   back to the originals. We never ship art.

**Open question:** how far past stage 2 to go. Stages 1–2 deliver most of the visible gain.

---

## 4. Character creation info

**Goal:** explain choices while creating a character in GEN.

**Ideas:**

- What each stat (Strength, Agility, Stamina, Charisma, Wisdom, Intelligence) affects in play, for
  example hit chance, damage, prices or spell success.
- What each race, class and sex changes (stat bonuses, allowed weapons and spells).
- Remaining points and a live preview of the resulting stats.

**Constraint:** every explanation must trace to a documented formula. The
[roadmap](roadmap.md#other-programs) still lists finishing GEN's creation rules, and combat, shop
and spell formulas in OUT. Items without evidence show nothing rather than a guess.

**Built (#175).** The `creationInfo` setting (off by default, live; U1-12) adds a "Creation info" page to the `~` overlay while GEN is on a creation screen, as picked in [auto-decisions.md](auto-decisions.md#175-character-creation-info-page). The page shows the points left, the attributes as they are, what the selected attribute does in play, and for the race and class still to be chosen the attributes each would give, with GEN's own bonuses. Race, sex and class effects are listed once chosen. Every line ends in its listing address; the catalog is `CreationInfo` (Domain), which `GenCreation` also takes its bonus tables from. The GEN frames are not changed by the setting. Not shown, for lack of evidence: allowed weapons and spells per class (OUT has no such check), any race effect beyond GEN's bonus, and any stat effect that is not traced and ported. Open: a live side panel next to the GEN screen instead of a paused page (the frame has no room for it).

---

## 5. Save slot details

**Goal:** show what is in each of the four slots before choosing Continue.

**Shown from the 820-byte record** ([formats.md](formats.md)): name, race, class, sex, hit points,
food, experience, coins, the six stats, equipment and spells owned, quests completed, gems, and
whether the character is alive. The file's modified time can stand in for "last played"; the original
does not record play time.

**Notes:** this is the cheapest enhancement because the record layout is already documented and
`tools/U1Save.cs` already decodes it. Derived values such as "level" must use the game's own formula.
Pure read: selecting a slot must not write anything.

**Built (#163).** A "Save slots" page in the `~` overlay, reached with Tab (or Page Up or Page Down) from the options and shown on every screen the overlay opens on, GEN's Continue screen included
([auto-decisions.md](auto-decisions.md#163-save-slots-page-in-the-overlay)). It lists the four slots and shows the selected slot's details: name, level, race, class, sex, hit points, food, experience, coins,
the six stats, weapons, armour and spells owned, gems, quests done and in progress, alive or dead, and the file's modified time. Level is `experience / 1000 + 1`, traced to OUT `player_level` (`1000:b941`).
`SlotCharacter` and `SlotSummary` (Domain, `PlayerSlotStorage.ReadSummary`) decode the record read-only; a slot is empty, usable or unusable by exactly the GEN roster rules, and an unusable one shows the roster's problem text.
Opening or browsing the page writes nothing (tests assert bytes, write time and folder listing are unchanged). Item names and the Z)tats/status words are the verbatim OUT strings; the few host-only labels are listed as pending approval in D3 of [bugs and differences](bugs_and_differences.md#deliberate-port-differences).

---

## 6. Dungeon map

**Goal:** an automap that only shows what the player has actually seen, remembered between visits.

**Why it works cleanly:** a dungeon's **walls are fixed** for a given character. The layout seed is
`entranceX*5 + entranceY*3 + level*17 + record.seed`; only chests, coffins and monsters are re-rolled
from the clock on each visit ([OUT-dungeons.md](exe/OUT-dungeons.md)). So a remembered map stays
correct across visits.

**Design:**

- Record cells as they appear in the first-person view (within its visible depth), not the whole
  level. A cell is "seen" once drawn.
- Store walls, doors, ladders, force fields (#187) and similar features only. Do not store chests, coffins or
  monsters, because they change every visit. Secret doors appear only once discovered, and only for that visit: they are hidden again when the level is left or generated again (#183), unless the Map reveals option is on.
- Key the map by character, dungeon (entrance position) and level.
- Persist in the [slot sidecar](#slot-sidecar-files). A new character in that slot starts
  with no map.
- Show as a toggled overlay, or a side panel if #3 provides extra screen space.
- **Availability is a game setting** in `settings.json`, off by default like every enhancement
  (owner, 2026-11-22; [U1-12](decisions/epics.md#rules-for-every-epic)). **Seen cells are recorded even while
  the setting is off**, so turning it on later shows everything already explored ([U1-15](decisions/u1.md)).

**Status (#164): built.** `DungeonSight` (an observer of the drawn view, run after every dungeon command) marks the cells the view reaches into the sidecar `dungeonMaps` section whatever the setting; the side panel (setting `dungeonMap`, off by default) draws the current level with the player's arrow while the player is in a dungeon (the overlay page of #164 was removed in #186). A secret door stays a wall until found (and is hidden again when the level is left, #183); force fields are stored and drawn as a red `=` (#187, #188), and when a level is generated again its seen cells are reset to the new level. The open questions (facing, ladders) were picked in [auto-decisions](auto-decisions.md#164-dungeon-map-and-quest-log-pages): a yellow arrow and the game's facing name; a green ladder icon with a small triangle for up or down.

---

## 7. Sound

**Goal:** sound on all platforms, faithful first.

**Today:** the [roadmap](roadmap.md#5-other-outexe-pieces) lists sound as **not yet looked at**:
how `cmd_noise` toggles it and how it is produced (PC speaker through ports 42h/43h/61h, or BIOS).
Tandy machines may also use their three-voice sound chip; this is unverified.

**Stages:**

1. **Faithful sound** (owner, 2026-11-22; [U1-13](decisions/epics.md#rules-for-every-epic)): the same audio
   as the original. Reverse-engineer the sound routines and synthesise the same tones (square waves
   at the programmed frequencies and durations) through the host's audio stream. `cmd_noise` keeps its
   original toggle.
2. **Volume and mute: built (#162)** as live options (default 100 and off). They scale the samples the host plays; `cmd_noise` is unaffected.
3. **Ideas, not decided:** optional user-supplied sound or music packs mapped to
   game events. Nothing is shipped.

---

## 8. Quest log

**Goal:** list quests when given and cross them off when done.

**What the save already holds:** one quest slot per castle (8 kings) at record offset `0x3a`:
`-1` = on a quest, `1` = done and awaiting the reward, `0` = none
([OUT.EXE.md](exe/OUT.EXE.md#castles-king-quests)). Active and completed quests can be shown straight
from the record.

**What needs the sidecar:** once a reward is collected the slot returns to `0`, so the record forgets
the quest ever happened. Keeping a "crossed off" history requires recording it in the slot sidecar
when the reward is given. **History is recorded even while the quest log setting is off**, so turning
it on later shows every quest already completed ([U1-15](decisions/u1.md)). Recording is done (#160): each reward appends a `questHistory` entry (castle, strength or gem, amount or gem index, turn) to the slot sidecar on the next Q; **Status (#164): built.** The side panel's quest log (setting `questLog`, off by default; the overlay page of #164 was removed in #186) lists the record's in-progress and done quests, then the rewards already given, worded only with ported strings (see [auto-decisions](auto-decisions.md#164-dungeon-map-and-quest-log-pages)).

**Content:** the quest wording must come from the game's own strings (which king, what was asked).
Other long-term goals (gems, the princess, space) could be added only where the save tracks them.

---

## 9. Multiplayer

**Out of scope for this codebase.** Multiplayer will be a separate project built from what this port
learns, and needs its own plan and decisions. [U1-06](decisions/u1.md) already defers it. The plan and the
decisions so far live in that project's repository, `WorldDomination.Ultima.Multiplayer`, in `docs/multiplayer.md`.

What this port can do now to help later: keep Domain free of host and I/O concerns, and keep the
documented formats and rules accurate so they can be reused.

## 10. Ultima II EGA

Decided (owner, 2026-12-19, on PR #199): the faithful Ultima II port is CGA only, because `ULTIMAII.EXE` has no EGA path (only text mode 1 and CGA mode 4). EGA comes later as an opt-in enhancement.

The owner's stated wish for that work is a CGA/EGA display option, set in the game settings and the overlay, with EGA as the default. That default needs reconciling with U1-12 (faithful defaults) when it is built.

Open: the EGA asset source. A community patch exists ("Ultima2 Upgrade", which produces a different program), but it is third-party, not original and has no recorded evidence, so new art or a recorded analysis of the patch is needed first. The `DisplayAdapter` seam in `WorldDomination.Ultima.Two.Domain` is where a second adapter plugs in. Tracked under U2-H.

## 11. Ultima II scrolling helm map

Built (owner, 2026-12-24, [U2-G4](decisions/u2.md)): the `scrollHelmMap` option, off by default, on the F1 settings screen. The map of the `V` command shows 36 of the 64 map rows; with the option on, the up and down arrows scroll to the rest. Players see more of the world than in the original, which never shows map rows 36-63.

## 12. Ultima II time period indicator

Built (owner, 2026-12-25, [U2-H2](decisions/u2.md), #267). Switch `showTimePeriod`, off by default. Row 24, under GOLD, shows the period's symbol and name (LEGENDS, PANGEA, B.C., A.D., AFTERMATH for eras 0 to 4), or `?` until the player has read a sign; a period once learned stays known between sessions (`PLAYER.json`, [U2-H1](decisions/u2.md)). Nothing shows on other planets or in space. The symbols are our own 8 x 8 stand-ins, embedded in the exe. Changes no rule: it only reads the era byte. The five flags are recorded while the switch is off too; the symbols are in `Presentation/TimePeriodSymbols.txt`.

## 13. Ultima II world and dungeon maps

Built (owner, 2026-12-25, [U2-H3](decisions/u2.md), #268). Switch `showMaps`, off by default. F2 shows the world map of the current era, **explored cells only** (a cell counts once it has been in the map view); using a helm (`V`) on the world map reveals the whole map of that era and that is remembered. F3 shows the tower or dungeon level seen so far (the cells that were lit and in sight), and Page Up and Page Down change the level; any other key closes it. Both have a legend (the world map in its side margins and, with `L`, a key page of the terrain patterns; the level under the grid, laid out as Ultima I's map legend: one swatch and name for each kind of cell the level shows, packed in rows, the player's arrow last; #289). The F3 grid is drawn with Ultima I's dungeon map art (#297): grey wall (a secret door looks the same until it is known), brown door, a known secret door (a white S with a line through it, once the Avatar has stood in it or a monster has been seen in it; remembered in `PLAYER.json`), blue floor, green ladder with up and down triangles, yellow arrow for the player, scaled to 10 pixel cells to fit the 320 x 200 frame. The grid is 17 columns wide: the last is the east wall, which the game reads as the cell at column 0 of the next row (x = 16 aliases it). The east wall has its own memory (`eastWalls`): the same cell seen from the west is a different sighting, so seeing one does not draw the other. Ultima I has no marker or both-way ladder: the marker is a magenta square on floor and a both-way ladder has both triangles (port choices). Both are read only and take no turn. Memory is kept in `PLAYER.json` and recorded while the switch is off. Mildly changes play: a player can see what they have already seen. The explored tower and dungeon cells are written to `PLAYER.json` when the Avatar leaves the tower or dungeon (every way out, death included) and when the game closes, as well as with the `PLAYER` save, so exploring and then closing the game keeps them (#303). The memory is kept once for each distinct dungeon, not for each era (#304): eras whose map files have the same walls share it (the towers of MAPX24 and MAPX34 differ in their walls, so they stay apart), except the dungeon, which is one memory for every era (#305, owner ruling 2026-12-27: the dungeon of era 1 differs from eras 2 to 4 in two level 15 wall cells, accepted as an authoring slip). An older `PLAYER.json` with one memory per era (or #304's shared one under era 2) is united into it without losing anything.

## 14. Ultima II conversation log

Built (owner, 2026-12-25, [U2-H4](decisions/u2.md), #269). Switch `conversationLog`, off by default. F4 opens a scrolling overlay of what the people of the game have said: one entry per person and text, ordered by person then text, with no period or place, each on one line as `GUARD: PAY YOUR TAXES!` (the lead line such as "A guard says:" is left out; the screen font is capitals only). The same person saying new text is a new row, so the hit-point priest saying the same thing with a different raise number is two rows. The up and down arrows scroll, any other key closes it, and the game is paused while it is open. The person is the game's role (GUARD, JESTER, MERCHANT, FIGHTER, CLERIC, WIZARD, THIEF, HIT-POINT PRIEST) or `PERSON n` for a person of the map's talk file; pubs and shops are menus and are not listed, but the clue seller (the oracle, `ORACLE`) is: the clue he gives once the price is paid is an entry (owner request, 2026-12-26). What was said is kept in `PLAYER.json` and recorded while the switch is off. Changes no rule: it only reads the text `T`alk printed.

## 15. Ultima II window and display settings

Built (owner-approved 2026-12-25, [U2-H6](decisions/u2.md), #292). The same four display options Ultima I has, for Ultima II: window size (640 x 480, 960 x 720, 1280 x 960), full screen, scaling (fit window or whole-number steps) and pixel shape (4:3 as on DOS or square pixels). The defaults are the faithful look the port always had (960 x 720 window, windowed, fit, 4:3), so nothing changes until a player chooses. They are `windowSize`, `fullscreen`, `scaling` and `aspect` in `settings.json`, on the F1 settings screen (after the extras, applied to the window at once) and in the launcher's Ultima II Options window (read at the game's next start). The frame rule is Ultima I's, moved to the shared project (`FrameFit`). Volume and mute are not part of it: the port has no volume setting. Changes no rule.

## 16. Ultima II speed text

Built (owner, 2026-12-27; U2-H7, #300). Switch `showSpeed`, off by default, on the F1 settings screen and in the launcher's Ultima II Options window. It shows the game speed as `  SPEED n` (two leading spaces, lining up with the panel labels) on row 24 from column 30, where the original draws nothing, wherever Ctrl+Left and Ctrl+Right work: in the rocket flight it stays on all the time and follows each press; on every other screen (the world, towns, castles, towers, dungeons, the plane, the touchdown) a press shows it for 3 seconds of game time and then row 24 goes back to what it showed before (the time period when `showTimePeriod` is on, else empty). While it shows it takes priority over the time period. A press the game refuses (Ctrl+Right at the fastest) still shows the current speed. `n` runs from 1 (the slowest speed Ctrl+Left allows) to 27 (the fastest: the delay table is all zero, as at the start speed `0xff`); each press that changes the speed moves it one level, and the first Ctrl+Left presses from the start leave it at 27 until the speed word passes `0x068a`. The same switch also shows the sound state: Ctrl+S (the original's sound on and off key, which shows nothing) puts ` SOUND ON` or ` SOUND OFF` on row 24 the same way, for 3 seconds, on every screen the key works on, a later message replacing an earlier one (in the rocket flight the speed comes back after it). It only reads the speed word: the pace, the panel and every original text are untouched. With the switch off nothing changes. A persistent mark while the sound is off is not built: row 24 is already shared by the time period and the speed text, so it would need its own cell (for example a one-character mark at column 39 of row 24, which the 10-character texts reach); proposed for the owner to decide. The name `showSpeed` is now too narrow; renaming it to a neutral `showStatus` is proposed for the owner and not done.

## 17. Ultima II steady sound

Built (owner, 2026-12-27; U2-H8, #301). Switch `steadySound`, **on by default** (the one extra that is: a deliberate deviation from the original), on the F1 settings screen and in the launcher's Ultima II Options window; unticking it restores the original timing. The original's speaker routines are busy loops whose length grows with the game-speed word through `[58c]` (entry 6 of the delay table, 0 up to level 27, the fastest, and about 7 times longer at level 10), so at a slow speed every tone is long. The port plays tones in the background through a short queue ([U2-G2](decisions/u2.md)), so at a slow speed repeated sounds (bumping into a wall) queue up and play late. With the switch on every tone, and the flash that follows a combat tone ([U2-G12](decisions/u2.md)), is timed as at the fastest speed, whatever the game speed, and so are the silent waits the walking sound adds between its tones (they are in the same timeline and delay the next sound in the queue). Game pace is not changed: the walk, the idle poll, the plane's round (which keeps the sound's original length, U2-F3) and the flight's star passes (whose tone is tied to the pass) still follow the speed. With the switch off every timeline is byte-identical to the faithful one at every speed level. See [ULTIMAII-sound.md](exe/ULTIMAII-sound.md#the-walking-sound).

## 18. Ultima II no-sound notice

Built (owner approved the two displays, 2026-12-27; U2-H9, #302). When the sound device cannot start or fails later, row 24 shows `NO SOUND DEVICE` for 3 seconds (a start-up failure waits until the first frame past the title screen) (columns 25 to 39, over the period or speed text) and the F1 screen shows a constant line, `AUDIO: OK` or `AUDIO: FAILED (SEE AUDIO.LOG)`, on row 5. There is no switch: both appear only on a failure (proposed; the owner decides whether to put them behind one). The device failure itself is written to `audio.log` and retried ([u2-host.md](u2-host.md#speaker-sink-accepted-u2-g2)).

## 19. Release version

Built (owner, 2026-12-27; [L-01](decisions/launcher.md), #307). A port addition: neither original shows a version. The version is the tag of the release (`v0.1.0` gives `0.1.0`, the first release), set by release CI and never committed (owner change, 2026-12-27): `Directory.Build.props` holds the placeholder `<Version>0.0.0</Version>`, so a dev build shows `Version 0.0.0`. `release.yml` runs `scripts/get_release_version.ps1` on a tag push (after checkout and setup-dotnet), which fails the run unless the tag is `v` + MAJOR.MINOR.PATCH with an optional `-prerelease`, and passes the result to the publish scripts as `-Version` (`-p:Version=`); a manual run without a tag publishes `0.0.0-manual`. Every assembly carries it as its informational version and `ProductVersion` (`Shared/Presentation`) reads it, dropping any `+commit` suffix. Where it shows: the launcher (grey `Version 0.1.0`, right-aligned under the game list); Ultima I (the options overlay, which is its settings screen: `Version 0.1.0` at the right of the `OPTIONS` title line, and on both title screens, the loading screen and the credits screen, as a centred footer on text row 24 in the screen's text colour); Ultima II (F1 settings screen row 1, column 9, `VERSION 0.1.0`, under the title; the title screen row 24, centred at column 13). Nothing else on any screen changes and no timing changes.

---

## Decisions

Recorded in [epics.md](decisions/epics.md#rules-for-every-epic) (U1-08, U1-12, U1-13), [launcher.md](decisions/launcher.md) (U1-09, U1-10, U1-11, U1-14, U1-18, L-01) and [u1.md](decisions/u1.md) (U1-15). U1-08 is M2; the rest are M3.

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
