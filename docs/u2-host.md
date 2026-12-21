# Ultima II host (U2-I, #211)

The window, keyboard, clock and settings screen of the Ultima II port, on top of `WorldDomination.Ultima.Two.Domain`. Evidence for every number is in
[exe/ULTIMAII-boot.md](exe/ULTIMAII-boot.md), [exe/ULTIMAII-data.md](exe/ULTIMAII-data.md) and [exe/ULTIMAII-overworld.md](exe/ULTIMAII-overworld.md); this note says what was
reused, what is new and how it was checked.

## Layout

| Project | What |
|---|---|
| `Two/Domain` (existing) | Rules and data. Gains the four fix switches in `settings.json` (`GameSettings.FixRaceShift`, `FixNameFirstByte`, `FixShopCounterWrap`, `FixClericSisterTitle`), `GameSettingsService.Bugs`/`TrySaveBugs`, `ISettingsWriter`, and a settable `BootSession.Bugs`. |
| `Two/Presentation` (new, portable, tested) | Everything the window needs that is not a window: `CgaVideo` (mode 4 memory), `TileSet`, `ScreenComposer` (40 x 25 text and CGA frame), `KeyReader` (`get_key`), `GameSession` (flow, pace, overworld), `SettingsScreen`, `SaveFolderPlayerFile`, `SaveOverlayStore`. |
| `Two/Application` (now a MonoGame `WinExe`) | `Program` (arguments, `--check` unchanged), `GameStart`, `UltimaTwoGame` (window, key mapping, 4:3 letterbox). Only this project references MonoGame. |
| `Launcher` | `UltimaTwoGame` (check and start), the catalog entry is playable, `UltimaTwoRow` shows it. |

## Reused and new

| Piece | Decision |
|---|---|
| Other games' rules and code | **Not used.** Ultima II references no other game. |
| `ConsolasGlyphSource` (the 8 x 14 glyph masks of the project-wide Consolas look, accepted decision U1-19) | **Own copy in Two** (`Presentation/ConsolasGlyphSource.Masks.cs`, namespace `WorldDomination.Ultima.Two.Presentation`). Owner rule (PR #215, 2026-12-20): Ultima II references nothing from another game, and the same holds for Ultima III and IV. The masks are generated once from Consolas (recipe in the file header); no font file or font library ships. |
| Frame canvas, pixel buffer, glyph interface and frame layout of other games | **Not reused.** The Ultima II frame is a single 320 x 200 buffer; rewritten small (`ScreenComposer`, 110 lines). |
| Speaker timelines and sink port | **Model and port built, no backend.** `Two.Domain/Sound` turns each speaker routine into a timeline and defines `ISpeakerSink` ([exe/ULTIMAII-sound.md](exe/ULTIMAII-sound.md)); nothing implements it or calls it from `GameSession`, so the game is silent. `KeyReader.SoundOff` keeps `[54d]` for the later wiring. Proposed U2-G2. |
| Clock, native dialogs and key mapping of other games | **Not reused.** Ultima II uses BIOS keys, an in-window message screen and a frame time. |
| `GameCatalog` (launcher) | **Reused**: Ultima II flips `IsPlayable`. |
| MonoGame package, the `Application` project shape, `--check` and `AttachConsole` handling | Written for Two on its own. |

Ultima II references no other game: no project reference, link, shared namespace or copied rules (a search of Two for another game's namespace finds nothing).

## How the original's behaviour maps to the host

| Original | Host |
|---|---|
| `cga_graphics_mode` (`4a3e`): mode 4, background 0, palette 1 | `CgaColors.Palette1` (black, cyan, magenta, white), `CgaVideo`, `ScreenComposer` |
| `text_mode` (`4a1c`): mode 1, 40 x 25 | `ScreenComposer` text mode; attribute low nibble is the colour, bits 4-6 the background |
| `put_char` in mode 4 (INT 10h `AH=9`) | glyph ink only, colour `attribute and 3`, over the picture |
| `get_key` (`4f4d`) | `KeyReader`: one key per call, then the buffer is thrown away; Ctrl+S, Ctrl+Left/Right, Ctrl+E/N/W and the arrow remap as at `4f56-4fcc` |
| `wait_or_escape` rounds | `GameSession.Advance` runs `BootSession.Step` once per round for `BootSession.RoundMicroseconds` (`BootTiming`, `cycles=500`); rounds that only poll the keyboard run once per frame; one `Advance` catches up at most 250 ms |
| Picture files read into `B800:0` | `CgaVideo.LoadPicture`: 0x4000 bytes, even rows first |
| `4aad`/`4a74` map view: 20 x 10 tiles of 16 x 16 | `GameSession.DrawView`; bitmap number = view value >> 1 |
| Tile bitmaps `DS:0630-16af` | `TileSet.TryRead` from the installed `ULTIMAII.EXE` (see decision U2-02) |

## Host policies

- `WRONG DISK`, `NOT A BLANK PLAYER DISK` and `NO CHARACTER ON DISK` return to the title on any key (decided on #207, always fixed).
- Save folder (D19, U2-02): `<local application data>/WorldDomination.Ultima/Two/Saves` (.NET's local data folder: `%LOCALAPPDATA%` on Windows, `~/.local/share` on Linux and macOS; `SaveLocation`, one folder per user, tested with temp folders only); `--save-dir` overrides it for one run and a folder inside the game folder is refused. `settings.json` lives apart, in the per-user data root (Windows `Documents\Games`, Linux `$XDG_CONFIG_HOME`, macOS Application Support) under `world-domination.ultima/ultima2/` (`SettingsLocation`); saves are not moved there yet (the owner accepted on 2026-12-21 that they move there when the per-user data root move is made). A later sidecar is `PLAYER.json` beside `PLAYER` (`SaveLocation.SidecarFileName`, not written yet). The installed game's `PLAYER` is never imported.
- `PLAYER` lives in the save folder only. A save folder without one is answered with a blank record so `C` can create a character (`SaveFolderPlayerFile`); the shipped `PLAYER` is never taken for the player's.
- The game folder is read only. A map or monster file the game saves back is copied to the save folder on its first write and read from there afterwards (`SaveOverlayStore`).
- F1 opens the settings screen (a pause); Ctrl+S, Ctrl+Left and Ctrl+Right are the original's.
- Fix switches (one per `OriginalBugs` property, a test keeps them in step): `fixRaceShift`, `fixNameFirstByte`, `fixShopCounterWrap` and `fixClericSisterTitle` in `settings.json`; all four default to off, which is the faithful original behaviour (the fix is off). Crash and hang bugs have no switch. Saving a switch rewrites the settings file without its comments; an unreadable file is never replaced.

## The ending (U2-G part 1)

When `A)ttack` kills Minax (`PlayerAttack` reports `MinaxKilled`), `GameSession` runs `MinaxDeath.Run` and plays it back: the death text, 64 stamping passes (one view snapshot per pass, shown one pass per step), `YOU FEEL A STRANGE FORCE!` and the closing text, then the scroll until a key (decision U2-F1) and the title. Pace: the `delay_loop` waits of the code (`EndingTiming`, offsets `0xe` and `6`) with a floor of one 60 Hz frame per step (see [difference D25](bugs_and_differences.md)). A missing `MAPX30` shows `WRONG DISK` and a key returns to the title. Nothing is saved. Evidence and the host work still open (tones, cursor, real pass time): [exe/ULTIMAII-finalfight.md](exe/ULTIMAII-finalfight.md).

## Speaker sink options (Proposed)

**Not decided.** The Domain only produces `SpeakerTimeline`s and defines `ISpeakerSink.Play(SpeakerNote)` ([exe/ULTIMAII-sound.md](exe/ULTIMAII-sound.md), proposed decision U2-G2); nothing implements it. The owner picks a backend and the wiring. What any backend has to cope with, from the model:

- Notes can be very short: the ending's pass tone `5ed7` is 3,584 notes of 70 µs in 0.251 s (once per pass, 64 passes), `5e3b` is 4,096 notes of 670 µs, and `5e83` runs up to 18.6 kHz. Only a backend that renders samples can follow them; a "play frequency F for N ms" call cannot.
- Tones are square waves (PIT mode 3) at `1,193,182 / divisor` Hz.
- The original is frozen while a sound plays (the busy loops, [D29](bugs_and_differences.md)); the longest are 1.3 to 2.7 s (`5fc3`, `5e3b`).
- Ctrl+S already toggles `[54d]` (`KeyReader.SoundOff`).

| Option | For | Against |
|---|---|---|
| **Render to PCM and play it with MonoGame** (`SoundEffect` from a rendered buffer, or a `DynamicSoundEffectInstance` fed from the notes) | No new package (the Application already uses MonoGame); the same code on Windows, Linux and macOS; sub-millisecond notes are just samples; the renderer is pure and can be tested with golden sample counts; a sound can be cached per (sound, speed word). | A square wave above about 10 kHz is only a few samples per period at 44.1 kHz (the 18.6 kHz end of `5e83` would be coarse; a higher sample rate helps); needs a small streaming or buffering layer and a latency choice. |
| **NAudio with WASAPI** | Low latency and fine control of the buffer. | A new package; Windows only, so Linux and macOS would still need another backend; a second route to maintain. |
| **Windows `Console.Beep`** | Almost no code. | Windows only (`PlatformNotSupportedException` elsewhere); one blocking call per tone with whole-millisecond durations, so the 70 µs and 670 µs notes cannot be played and a sweep of thousands of calls would run far too slow; behaviour from a window-only process is not verified. |
| **Generate a WAV** (in memory or a temp file) and hand it to a player | The simplest to build and to test: the bytes are deterministic; works as the one-shot variant of the first option (`SoundEffect.FromStream`). | A player is still needed per platform (the Windows `SoundPlayer` is Windows only); one buffer per sound, so no live mix; the same sample-rate limit as the first option. |

**Lean, not a decision:** render the timeline to PCM (the first and last rows are the same renderer) and play it through the audio MonoGame already provides. Open questions for the owner: the backend; whether the host blocks for `TotalMicroseconds` as the original does or plays in the background (with sounds queued or replaced); the sample rate and volume; and whether `5e3b`-length sounds (2.7 s) should really freeze play at `cycles=500`.
## What is not done (stated, not hidden)

- The four step commands and `A`ttack (with its direction key) work in the world, villages, towns and castles, and monsters act after every command (`GameSession`, U2-E); the other 21 commands, the `CMD:` text, the status text, monsters and the step sounds are later milestones (U2-D rest, U2-E, U2-G). The world is not saved (the `Q`uit command is not ported).
- The animated tiles 0 and 23 (`4afc`) do not rotate yet. `4ae6` (four calls) and `4af1` are called at `0887-0893` and `08ea-08f6` in the overworld idle loop, around `delay_loop` `0711` and the `get_key` poll `08c8-08d4`; the animation is ported with that loop (U2-D rest).
- The text under the map view (rows 20-24) is empty except for the death text ` IS DEAD!`, printed as the original does (`0c82`-`0c8c`): from column 0, row 23, three CRs scroll the text window, then the name and the text on row 23, then a CR scrolls once more, so it ends on row 22 (D20).
- Release packaging (`publish_game.ps1`, `release.yml`) does not yet include the Ultima II exe.

## Checked by tests (asset-free) and checked by eye

Tests (`Two/PresentationTests`, `Two/DomainTests`, `Launcher/DomainTests`): CGA memory layout and tile placement, the frame composer (colours, ink over a picture, BEL bullet,
descenders), `TileSet` against a synthetic image laid out like the EXE, `get_key` rules, the settings screen and the one-switch-per-bug guard, the save-folder files,
the session flow (intro, ESC, title, `C`, `P`, `NO CHARACTER`, `WRONG DISK`, the world start and a step, the death text, settings pause and save, the cannot-start screen),
settings persistence, and the launcher check and start.

By eye only (a frame was rendered to a PNG by a throwaway harness against the installed files, never the original EXE; the real window was not driven): the look of the intro
picture and text on CGA, the title, the character form and the overworld view, the colours (the RGB of the four palette entries is a host choice), the 4:3 letterbox, the intro's
real-time pace, and the F1 screen.

## Running it

```powershell
dotnet run --project src/WorldDomination.Ultima.Two/Application -- --game-dir "C:\Program Files (x86)\Steam\steamapps\common\Ultima II"
```

Without `--game-dir` the game folder in `settings.json`, then the Steam default, is used. Saves go to `%LOCALAPPDATA%\WorldDomination.Ultima\Two\Saves` unless `--save-dir` says otherwise.
Keys: Esc skips the intro; D, P, C at the title; arrows move; F1 settings; Ctrl+S sound flag; Ctrl+Left/Right game speed.
The launcher starts the exe beside it, or the path set under `games.ultima2.executablePath` in the launcher's `settings.json`.

**Unverified:** the Linux and macOS save and settings paths follow .NET and the settings rule but have not been run on those systems.
