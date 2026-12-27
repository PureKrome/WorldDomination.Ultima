# Game files

Steam install: `C:\Program Files (x86)\Steam\steamapps\common\Ultima I`.
The `DOSBOX\` folder, `.conf` files and `steam_autocloud.vdf` are Steam packaging, not part of the game.

Status key: ✅ confirmed · 🔶 strong evidence · ❓ guess

## Executables

The game is split into five programs that run each other through DOS `EXEC`.
None of them are packed (normal MZ headers with relocation tables, no packer signatures).

| File | Size | Role | Status |
|---|---|---|---|
| `ULTIMA.EXE` | 36,880 | Launcher: detects the video adapter, plays the intro, runs `gen.exe` | ✅ [mapped](exe/ULTIMA.EXE.md) |
| `GEN.EXE` | 20,112 | Character generation/selection, runs `out` | ✅ [entry points](exe/GEN.EXE.md) |
| `OUT.EXE` | 69,858 | Main game: overworld, towns, castles, dungeons. Runs `space.exe` / `mondain.exe` from B)oard | ✅ [skeleton](exe/OUT.EXE.md) |
| `SPACE.EXE` | 39,824 | Space flight and combat; landing or death returns to `out.exe … S` | ✅ [handoff traced](exe/SPACE.EXE.md) |
| `MONDAIN.EXE` | 31,650 | Final encounter; death returns to `out.exe … M`, victory ends the run | ✅ [exits traced](exe/MONDAIN.EXE.md) |

How they hand off to each other: [program-flow.md](program-flow.md).

### Original DOS assets

The port never reads the executables: their text and data are ported into
source ([U1-16](decisions/epics.md#rules-for-every-epic)), and startup only checks that all five
are present. The rest of this section applies to the data files below.

Startup also inspects the 20 data files that CGA, EGA and Tandy need, whatever `--video` selects: the `.BIN`
files and `CASTLE.4` / `CASTLE.16` (`GameFileInspection` in the Domain project). The player files
(`PLAYER1.U1`–`PLAYER4.U1`, `inuse.u1`) are saves, not game data, and are not checked. Each file is ok, missing or too short, where too short means
under the largest minimum size any loader needs; trailing bytes are accepted. Any problem is shown in the
startup box and exits with code 1.

File names in the game folder are matched ignoring letter case, so `castle.16` and `Out.Exe` work on Linux. One injected resolver
(`GameFileResolver`) does this for the proof-of-purchase check, the file inspection, the castle picture and the `OUT` asset reads. When two files
differ only by case, startup stops with an "ambiguous file name" error (`AmbiguousGameFileException`, an `IOException`) rather than choosing one.

### Check mode (`--check`)

`--check` runs the same game-folder choice (see below) and save-folder choice as a normal start, then the proof-of-purchase and file checks above, and
prints the result. It opens no window, plays no intro and writes no file (not even the save folder). The separate launcher (U1-10) runs the game
exe this way and reads the result; it never references game code. It works from the MonoGame `WinExe` (no console window): the published exe prints the JSON to the redirected or inherited
standard output (`& exe --check | Out-String` works, and so does a parent console). Only `--game-dir` and `--save-dir` may be combined with it.

Exit code: `0` ready, `1` not ready (or a folder that cannot be read), `2` bad arguments (a message goes to stderr, nothing to stdout).

Stdout is one UTF-8 JSON object, `schemaVersion` 1. Names are camelCase. Later versions may add properties; read the ones you know.

| Property | Type | Meaning |
|---|---|---|
| `schemaVersion` | number | Always `1` for this shape. |
| `game` | string | `ultima1`. |
| `ready` | bool | True when no executable and no data file is missing or too short. |
| `gameDirectory` | string | The full path that was checked. |
| `gameDirectorySource` | string | `commandLine`, `settings` or `default`. |
| `saveDirectory` | string | The full save path (`--save-dir` or the [U1-07](decisions/u1.md#u1-07-m1-save-storage) default). Not checked or created. |
| `settingsPath` | string or null | Where `settings.json` is looked for (U1-09), or null when the OS gives no per-user folder. |
| `missingExecutables` | string list | The proof-of-purchase EXEs not found. |
| `files` | list | One entry per data file that is not ok: `name`, `state` (`missing` or `tooShort`), `size` (0 when missing) and `minimumSize`. |
| `error` | string, optional | Present only when the check could not finish, for example `OUT.EXE: ambiguous file name` when two files differ only by letter case. `ready` is then false and the lists are empty. The check still prints JSON and exits 1. |

```json
{
  "schemaVersion": 1,
  "game": "ultima1",
  "ready": false,
  "gameDirectory": "D:\\Games\\Ultima I",
  "gameDirectorySource": "settings",
  "saveDirectory": "C:\\Users\\Me\\Saved Games\\World-Domination\\Ultima1",
  "settingsPath": "C:\\Users\\Me\\Documents\\Games\\world-domination.ultima\\ultima1\\settings.json",
  "missingExecutables": ["MONDAIN.EXE"],
  "files": [
    { "name": "MAP.BIN", "state": "tooShort", "size": 3, "minimumSize": 13104 }
  ]
}
```

### Game settings (`settings.json`)

The game reads one optional file, `settings.json`, from the per-user data root
([U1-09](decisions/launcher.md)). The game may write it only through `SettingsWriter` (U1-11 auto-save; an auto-decision pending owner review, see
[decisions/launcher.md](decisions/launcher.md)): a temporary file in the same folder, then a replace; properties it does not know are kept (comments are not); a file that
exists but cannot be read or is not a JSON object is never overwritten. The in-game `~` overlay (#161) calls the writer on every change, writing a default as a missing value; the launcher writes the same file. The player can still create or edit it by hand.

| OS | Full path of the file |
|---|---|
| Windows | `Documents\Games\world-domination.ultima\ultima1\settings.json` |
| Linux | `$XDG_CONFIG_HOME/world-domination.ultima/ultima1/settings.json`, or `~/.config/world-domination.ultima/ultima1/settings.json` when `$XDG_CONFIG_HOME` is unset or not an absolute path |
| macOS | `~/Library/Application Support/world-domination.ultima/ultima1/settings.json` |

The file is UTF-8 JSON: one object. Every value is optional, and a missing value means the default. Unknown properties are ignored, so later options
(U1-14) can be added. Property names are not case-sensitive; `//` comments and trailing commas are accepted.

| Property | Type | Meaning | Default |
|---|---|---|---|
| `gameDirectory` | string | The folder of the player's Ultima I install. On Windows write `\` as `\\` in JSON, or use `/`. | The Steam path for the OS (see below) |
| `video` | string | `cga`, `ega` or `tandy`. Part of the options descriptor (below). The game reads it at start; `--video` wins for that run. The overlay saves a change at once and it applies on the next start. | `ega` |
| `windowSize` | string | `2x`, `3x` or `4x`: the window is 320 x 240 times that (640 x 480, 960 x 720, 1280 x 960). Applies live. | `2x` |
| `fullscreen` | bool | Borderless full screen at the desktop size. Applies live. | `false` |
| `scaling` | string | `fit` (largest frame that fits) or `integer` (whole-number multiples, falling back to fit when 1x does not fit). Applies live. | `fit` |
| `aspect` | string | `4:3` (the DOS shape, 1.2 times taller pixels) or `square` (8:5 frame). Applies live. | `4:3` |
| `volume` | int | 0 to 100; scales the played samples. Applies live. | `100` |
| `mute` | bool | Silences all sound; `cmd_noise` (the in-game sound toggle) stays independent. Applies live. | `false` |
| `dungeonMap` | bool | Shows the dungeon map in the side panel while in a dungeon (#164, #186). The map is recorded in the slot sidecar whatever this says. Applies live. | `false` |
| `mapReveals` | bool | The dungeon map also shows unfound secret doors and the monsters on explored cells (#178). Applies live. | `false` |
| `freeTurning` | bool | Turning in a dungeon leaves the monsters waiting; a gameplay change (#179). Applies live. | `false` |
| `keepLevelChanges` | bool | While the player stays in one dungeon, a level keeps its destroyed force fields and found secret doors between ladders; leaving the dungeon or dying resets them. A gameplay change (#187). Applies live. | `false` |
| `questLog` | bool | Shows the quest log in the side panel (#164, #186). Applies live. | `false` |
| `turnCount` | bool | Shows the game's turn counter in the side panel while OUT runs (#185). Applies live. | `false` |
| `coordinates` | bool | Shows the overworld x/y in the side panel while on the overworld (#185). Applies live. | `false` |
| `creationInfo` | bool | Adds the "Creation info" page to the overlay while GEN creates a character (#175). Applies live. | `false` |

```json
{
  "gameDirectory": "D:\\Games\\Ultima I"
}
```

The game folder is chosen in this order: the `--game-dir` command-line flag (for that run only), then `gameDirectory` in `settings.json`, then the
Steam default for the OS (`SteamDefaults`): Windows `<ProgramFilesX86>\Steam\steamapps\common\Ultima I`; Linux `~/.steam/steam/steamapps/common/Ultima I`,
else `~/.local/share/Steam/steamapps/common/Ultima I` (whichever exists first); macOS `~/Library/Application Support/Steam/steamapps/common/Ultima I`.
The launcher uses the same Steam roots when there is no registry. The chosen folder always goes through the same startup checks above. A missing file, an unreadable file, invalid JSON or a `gameDirectory` that is not a full path gives the
defaults, silently, and the file is left as it is. `--game-dir` never changes the file; only the player (by hand), the [launcher](enhancements.md#launcher-finding-games) or the game's `SettingsWriter` (auto-save) writes it. The launcher
compiles the game's `SettingsLocation`, `GameSettings` and `GameSettingsJsonContext` source files instead of re-declaring the path and schema, so they cannot drift.
The game never reads the launcher's own `settings.json` (which port program to run); see the [launcher section](enhancements.md#launcher-finding-games).
Saves are not affected: they stay at the [U1-07](decisions/u1.md#u1-07-m1-save-storage) default or `--save-dir`.

#### Options descriptor (`ultima1.options.json`)

[U1-14](decisions/launcher.md): a read-only JSON that says which options exist. It is embedded in the game exe and in the launcher (the launcher reads its copy before the game has ever run). A file of the same name left beside the exe takes precedence over the embedded copy. Source: `src\WorldDomination.Ultima.One\Domain\Options\`, compiled into the launcher like `GameSettings`. UTF-8 JSON, camelCase, comments and trailing commas
accepted, unknown properties ignored.

| Property | Meaning |
|---|---|
| `schemaVersion` | `1`. |
| `game` | `ultima1`. |
| `options[]` | `id` (unique, not case-sensitive; also the `settings.json` property name), `label`, `kind`, `scope`, `default` and the kind's extras. |
| `kind` (required) | `bool` (true/false), `choice` (`choices[]` of `value` and `label`), `int` (`min` and `max`), `folder` (a full path; `default` null means the game picks its own). |
| `scope` (required) | `live`, `liveWithReload` or `launcherOnly`. |

A descriptor with a duplicate id, a missing label, kind or scope, a default that is not legal for its option, a choice list with no or repeated values, or a bad int range is rejected. The effective value of an option is
the command-line value (this run only), else the `settings.json` value, else the descriptor's faithful default; a value that is not legal for its option is skipped. Shipped options: `gameDirectory`
(`folder`, `launcherOnly`), `video` (`choice`, `liveWithReload`, default `ega`), and the live display and audio options `windowSize`, `fullscreen`, `scaling`, `aspect`, `volume` and `mute` (#162), and the live side panel switches `dungeonMap` and `questLog` (#164, #186), the live `mapReveals` (#178), `freeTurning` (#179) and `keepLevelChanges` (#187), the live `creationInfo` (#175), and the live `turnCount` and `coordinates` (#185).

The launcher writes this file only through `SettingsWriter` too (the game folder and every menu option), so keys it does not know are kept and an unreadable file is never overwritten. It reads the descriptor from beside the port program, else the copy embedded in the launcher, so a missing or invalid descriptor disables the launcher's options menu with a reason.

The listed sizes describe the original files, not exact-size checks for
the port's read-only assets. The port consumes only the required data in known
DOS layouts. Trailing bytes are tolerated if the required data still passes
the applicable layout and parsing checks. Missing files and short required
reads still fail. This does not change the exact 820-byte requirement for
player saves. The retained checks are listed as a [deliberate port difference](bugs_and_differences.md#deliberate-port-differences).

`GEN`, `OUT`, `SPACE` and `MONDAIN` have byte-identical startup code
(`mov ax,<DGROUP>; mov ds,ax; mov sp,07FEh; cli; mov ss,ax; ...`), so they share a
compiler and runtime library. `ULTIMA.EXE` adds a small stack-setup stub in front, but its
real code at `0x200` begins with the same startup sequence (see [exe/ULTIMA.EXE.md](exe/ULTIMA.EXE.md)).
So all five share a runtime, and runtime functions identified in one apply to all of them.

## Data files

| File | Size | Referenced by | Notes | Status |
|---|---|---|---|---|
| `MAP.BIN` | 13,104 | OUT | Overworld: 168 × 156, 4 bits per tile, four 84 × 78 continents | ✅ [format](formats.md#overworld-mapbin-13104-bytes) |
| `TCD.BIN` | 6,840 | OUT | 10 town/castle layouts of 38 × 18 town tiles, column-major | ✅ [format](formats.md#town-and-castle-layouts-tcdbin-6840-bytes) |
| `NIF.BIN` | 6,720 | MONDAIN only | Packed 320×168 1-bpp ending image | ✅ [format](exe/MONDAIN.EXE.md#victory-and-loss) |
| `CASTLE.4` | 16,384 | ULTIMA | Castle picture: raw CGA screen dump, copied straight to `B800:0000` (row interleave baked in), 2 bpp | ✅ |
| `CASTLE.16` | 32,000 | ULTIMA | Castle picture: 320×200, 4 bpp, 2 px/byte (high nibble = left), 160 bytes/row, linear rows | ✅ |
| `CGATILES.BIN` / `EGATILES.BIN` / `T1KTILES.BIN` | 3,328 / 6,656 / 6,656 | OUT, MONDAIN | 52 map tiles, 16×16 (CGA 2 bpp / EGA planar / Tandy 4 bpp) | ✅ [format](formats.md#map-tiles-cgatilesbin--egatilesbin--t1ktilesbin) |
| `*TOWN.BIN` | 816 / 1,632 / 1,632 | OUT, SPACE, MONDAIN | 51 town tiles, 8×8, same encodings (includes a sign font) | ✅ [format](formats.md#town-tiles-cgatownbin--egatownbin--t1ktownbin) |
| `*FIGHT.BIN` | 3,192 each | SPACE | Pre-shifted CGA, EGA, and Tandy combat sprite banks | ✅ [renderer trace](exe/SPACE.EXE.md#front-view-and-combat-layer-16) |
| `*SPACE.BIN` | 7,296 each | SPACE | Pre-shifted CGA, EGA, and Tandy flight sprite banks | ✅ [renderer trace](exe/SPACE.EXE.md#entry-and-data) |
| `*MOND.BIN` | 1,216 / 2,432 / 2,432 | MONDAIN | Arena tile bank: all 19 tiles fill slots 1–19, over the first 11 `*TILES.BIN` tiles read into slots 10–20 | ✅ [read order](exe/MONDAIN.EXE.md#entry-and-arena) |
| `PLAYER1.U1`–`PLAYER4.U1` | 820 each | GEN, OUT | GEN reads roster names (`1000:13b2`) and writes the initialized record (`1000:12d2`); OUT loads the selected slot from GEN (`1000:03e9`) and Q writes it outdoors (`1000:5b0e`). Layout: [formats.md](formats.md#player-record-player1-4u1-inuseu1-820-bytes); tool: `U1Save` | ✅ |
| `inuse.u1` | 820 (runtime) | OUT, SPACE, MONDAIN | DOS transfer record, not a roster slot. OUT writes it before launching SPACE or MONDAIN (`1000:1135`) and reads it on an alternate load (`1000:03e9`). SPACE reads it on entry and writes it on landing or death; MONDAIN reads it on entry and writes it on death, not victory. See [handoff call sites](program-flow.md#call-sites-evidence). The port carries this payload in memory. | ✅ |
| `PLAYER1.U1.json`-`PLAYER4.U1.json` (and `.bak`) | port only | OUT Q, GEN create and replace | Slot sidecar beside the record ([U1-15](decisions/u1.md)): schema version, identity (name and seed word `0x32`) and feature sections: quest history and the dungeon maps (#164). Optional; a missing, foreign or unreadable one loads as empty. Written with the record on Q and at character creation (empty), always overwriting an existing one (#160), same staging and `.bak` rules. Not a DOS file: [format](formats.md#slot-sidecar-playernu1json-port-only) | ✅ |

The launcher's "Edit character..." action (U1-18, #165) rewrites a slot record in place through the same staged write and `.bak` rules as OUT `Q`, keeping the slot sidecar; it never writes the name or seed word, and only the fields in [formats.md](formats.md#editable-fields-and-their-bounds-port-only). The save and game folders come from the port's `--check` report.

## Running the published game on Linux and macOS

`./scripts/publish_game.ps1 -Runtime <rid> -OutputDirectory <dir>` publishes one self-contained single file for
`win-x64`, `linux-x64`, `osx-arm64` or `osx-x64` (cross-publishing from Windows works; the script checks the file
header and refuses a foreign output folder). On Linux and macOS the file has no extension. It is the only file in the output: `LICENSE`, `NOTICE` and
`ultima1.options.json` are embedded in it. The first run extracts the native SDL2 and OpenAL libraries to a
temporary folder (`DOTNET_BUNDLE_EXTRACT_BASE_DIR` overrides it). The file is trimmed and compressed (about 15 MB for Ultima I and 14 MB for Ultima II), with invariant globalization (no libicu needed on Linux).

**Linux (x86-64).** `chmod +x WorldDomination.Ultima.One.Application` if the copy lost the executable bit. The
target needs glibc, an X11 or Wayland session, and OpenGL drivers (Mesa on most distributions); the bundled
natives cover SDL2 and OpenAL. Error boxes use SDL, which falls back to `zenity` or `kdialog` or stderr.

**macOS (Apple Silicon `osx-arm64`, Intel `osx-x64`).** The binary is signed ad hoc only (`codesign --force --sign -`,
done by the publish script when it runs on a Mac; a Windows cross-publish skips it, so run that command once on a
Mac before use). It is not notarised, so Gatekeeper blocks a downloaded copy. Either remove the quarantine flag:

```sh
xattr -d com.apple.quarantine WorldDomination.Ultima.One.Application
chmod +x WorldDomination.Ultima.One.Application
```

or right-click the file in Finder, choose Open, then confirm Open in the dialog (on recent macOS: System Settings,
Privacy and Security, "Open Anyway"). An `.app` bundle and notarisation are a later step after release signing
(#19), per [auto-decision M2-Q7](auto-decisions.md#m2-and-m3-design-questions).

Neither OS has been run yet; the checklist is in [m2-spike.md](m2-spike.md#left-for-the-owner-to-test-manually).

## Ultima II (U2-B)

`WorldDomination.Ultima.Two.Application` opens the game window ([u2-host.md](u2-host.md)) and offers `--check`, `--game-dir` and `--save-dir`. Evidence for
every name and size below is in [exe/ULTIMAII.EXE.md](exe/ULTIMAII.EXE.md#files-dos-fcb-calls).

- **Game folder:** the player's Ultima II install, default `<ProgramFilesX86>\Steam\steamapps\common\Ultima II` (Linux and macOS as for Ultima I). It is never written to.
- **Proof of purchase:** `ULTIMAII.EXE` must exist (presence only).
- **Checked files** (too short when under the byte count the game reads; the shipped extra tail is accepted): `PICDRA`, `PICOUT`, `PICTWN`, `PICDNG`, `PICSPA`, `PICMIN` (0x4000 each),
  `PLAYER` (0x100; 0x180 on disk) and `MONSTERS` (0x800).
- **Not checked by `--check`:** the `MAPX##`, `MAPG##`, `MONX##`, `MONG##`, `TLKX##` and `TLKG##` families. The EXE builds those names from digits at run time (the pattern is in
  [formats.md](formats.md#map-files-mapx-monx-tlkx-and-the-g-planet-family)) and the game loads them as needed, but the evidence does not list which names must exist, so no list is guessed.
- **`--check`** prints the same JSON shape as Ultima I with `"game": "ultima2"` (exit 0 ready, 1 not ready, 2 bad arguments).
- **Settings:** `<root>/world-domination.ultima/ultima2/settings.json` with `gameDirectory` and `video` (only `cga` is accepted; see the open adapter question in the U2 tracker), the fix switches and optional extras, and the window and display choices `windowSize`, `fullscreen`, `scaling` and `aspect` (see [u2-host.md](u2-host.md#window-and-display-u2-h6-292)).
- **Saves:** the Windows `Saved Games` known folder under `World-Domination\Ultima2` (elsewhere the per-user local data folder under `WorldDomination.Ultima/Two/Saves`; `SaveLocation`, [U1-20](decisions/epics.md#rules-for-every-epic); the sidecar `PLAYER.json` beside `PLAYER`, [formats.md](formats.md#sidecar-playerjson-port-only); U2-02). The record is one `PLAYER`: the first 0x100 bytes are read and written whole, and the 0x80-byte file tail is left untouched. The previous version is `PLAYER.bak`, and every saved file is replaced through a temporary file ([U2-G11](decisions/u2.md), proposed).
