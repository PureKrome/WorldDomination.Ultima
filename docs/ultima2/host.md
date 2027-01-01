# Ultima II host (U2-I, #211)

The window, keyboard, clock and settings screen of the Ultima II port, on top of `WorldDomination.Ultima.Two.Domain`. Evidence for every number is in
[exe/ULTIMAII-boot.md](exe/ULTIMAII-boot.md), [exe/ULTIMAII-data.md](exe/ULTIMAII-data.md) and [exe/ULTIMAII-overworld.md](exe/ULTIMAII-overworld.md); this note says what was
reused, what is new and how it was checked.

## Layout

| Project | What |
|---|---|
| `Two/Domain` (existing) | Rules and data. Gains the fix switches in `settings.json` (eleven bug switches, from `GameSettings.FixRaceShift`, `FixNameFirstByte`, `FixShopCounterWrap` and `FixClericSisterTitle` to the dungeon ones, plus the `scrollHelmMap` extra; four at first), `GameSettingsService.Bugs`/`TrySaveBugs`, `ISettingsWriter`, and a settable `BootSession.Bugs`. |
| `Two/Presentation` (new, portable, tested) | Everything the window needs that is not a window: `CgaVideo` (mode 4 memory), `TileSet`, `ScreenComposer` (40 x 25 text and CGA frame), `KeyReader` (`get_key`), `GameSession` (flow, pace, overworld), `SettingsScreen`, `SaveFolderPlayerFile`, `SaveOverlayStore`. |
| `Two/Application` (now a MonoGame `WinExe`) | `Program` (arguments, `--check` unchanged), `GameStart`, `UltimaTwoGame` (window, key mapping, frame placement). Only this project references MonoGame. The frame placement rule is `FrameFit` in `Shared/Presentation`, shared with Ultima I (U2-H6). |
| `Launcher` | `UltimaTwoGame` (check and start), the catalog entry is playable, `UltimaTwoRow` shows it. |

## Reused and new

| Piece | Decision |
|---|---|
| Other games' rules and code | **Not used.** Ultima II references no other game. |
| `ConsolasGlyphSource` (the 8 x 14 glyph masks of the project-wide Consolas look, accepted decision U1-19) | **Shared table, looked up in Two.** The masks live in `WorldDomination.Ultima.Shared` (`Presentation/ConsolasMasks.cs` and `ConsolasMasks.Table.cs`); Two's `Presentation/Video/ConsolasGlyphSource.cs` (namespace `WorldDomination.Ultima.Two.Presentation.Video`) only looks glyphs up in that table. Owner rule (PR #215, 2026-12-20): Ultima II references nothing from another game, and the same holds for Ultima III and IV. The masks are generated once from Consolas (recipe in the header comment of `ConsolasMasks.Table.cs`); no font file or font library ships. |
| `FrameFit` (where a 320 x 200 frame goes in a window: fit or whole-number scaling, 4:3 or square pixels; Ultima I's rule, moved to `WorldDomination.Ultima.Shared` for U2-H6) | **Shared** (the owner allows shared code in that project; Ultima II still references no game) |
| Frame canvas, pixel buffer and glyph interface of other games | **Not reused.** The Ultima II frame is a single 320 x 200 buffer; rewritten small (`ScreenComposer`, 110 lines). |
| Speaker timelines and sink port | **Model, renderer, queue, MonoGame device and the calls from `GameSession` built.** `Two.Domain/Sound` turns each speaker routine into a timeline and defines `ISpeakerSink` ([exe/ULTIMAII-sound.md](exe/ULTIMAII-sound.md)); `Two.Presentation/Sound` renders, queues and plays the timelines ([below](#speaker-sink-accepted-u2-g2)). `GameSession` asks for them at the call sites and gives them to the player; `KeyReader.SoundOff` is `[54d]`. Accepted U2-G2. |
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
- Save folder (D19, U2-02, [U1-20](../decisions/epics.md#rules-for-every-epic)): `<Saved Games>\World-Domination\Ultima2` on Windows (the `Saved Games` known folder, asked of the shell), else `<local application data>/WorldDomination.Ultima/Two/Saves` (.NET's local data folder: `~/.local/share` on Linux and macOS; `SaveLocation`, one folder per user, tested with temp folders only); `--save-dir` overrides it for one run and a folder inside the game folder is refused, by where the paths really lead (junctions and links followed; proposed, [U2-G11](decisions.md)). `settings.json` lives apart, in the per-user data root (Windows `Documents\Games`, Linux `$XDG_CONFIG_HOME`, macOS Application Support) under `world-domination.ultima/ultima2/` (`SettingsLocation`); saves are not moved there yet (the owner accepted on 2026-12-21 that they move there when the per-user data root move is made). The sidecar `PLAYER.json` sits beside `PLAYER` ([below](#sidecar-playerjson-u2-h1-266)). The installed game's `PLAYER` is never imported.
- `PLAYER` lives in the save folder only. A save folder without one is answered with a blank record so `C` can create a character (`SaveFolderPlayerFile`); the shipped `PLAYER` is never taken for the player's.
- The game folder is read only. The first time the game saves back a map or monster file, the changed copy is created in the save folder and read from there afterwards (`SaveOverlayStore`).
- Saves are crash safe (accepted, [U2-G11](decisions.md)): each file is written to a temporary file and renamed over the old one, and `PLAYER` keeps the one before it as `PLAYER.bak` (copy it over `PLAYER` with the game closed to go back; maps and monsters are not rolled back).
- F1 opens the settings screen (a pause); Ctrl+S, Ctrl+Left and Ctrl+Right are the original's.
- Fix switches (one per `OriginalBugs` property, a test keeps them in step): `fixRaceShift`, `fixNameFirstByte`, `fixShopCounterWrap`, `fixClericSisterTitle`, `fixPubBuyGossipRoll`, `fixDungeonDamageSum`, `fixDungeonSpawnOnPlayer`, `fixDungeonFrozenTimers`, `fixDungeonLadderSpell`, `fixDungeonOfferLevel` and `fixAttackSlotZero` in `settings.json`; all default to off, which is the faithful original behaviour (the fix is off). Crash and hang bugs have no switch. Saving a switch rewrites the settings file without its comments; an unreadable file is never replaced.
- Optional extras (one per `GameEnhancements` property, a test keeps them in step): `scrollHelmMap`, `showTimePeriod`, `showMaps`, `conversationLog`, `showSpeed` and `steadySound` in `settings.json`, all off by default except `steadySound`, which is on by default (U2-H8: every speaker length is timed as at the fastest speed; `"steadySound": false` restores the original lengths). With `scrollHelmMap` on, the up and down arrows scroll the `V` map 4 rows a press and every other key closes it (U2-G4). With `showTimePeriod` on, row 24 (past the scrolled window, so printing there never scrolls it) shows the era's symbol and name at columns 30 to 39, or `?` until a sign has been read in that era; `E` on a sign marks the current era known in the sidecar's `knownPeriods` section even while the option is off, and nothing is shown while `[6d]` is not 0 (a planet) or outside the world (`GameSession.Period.cs`, [enhancements section 12](enhancements.md#12-ultima-ii-time-period-indicator)). The five 8 x 8 symbols are the port's own, in the embedded `TimePeriodSymbols.txt` and printed as text codes 1 to 5 (`ScreenFont`). With `showMaps` on, F2 opens the world map of the era and F3 the tower or dungeon level (U2-H3, `GameSession.Maps.cs`, [enhancements section 13](enhancements.md#13-ultima-ii-world-and-dungeon-maps)); both are 40 x 25 screens drawn into their own video memory and text, so the game screen, its state and the clock are untouched, the game is paused while one is open, and any key closes it (F3: Page Up and Page Down change level, 0 to 15, a tower counting up from the ground and a dungeon down; F1 closes it and opens settings). F2 shows only the cells that have been inside the 20 x 10 map view on the world map (`WorldViewport`), drawn with the helm map's cells (`HelmMap.DrawExplored`, 3 pixel rows to a cell so all 64 rows fit) and a solid block at the player; a legend sits in the four-column margins (`YOU` and the block on the left; `DARK=SEA OR NOT SEEN` on the right, as the helm draws water blank); `L` opens a key page that draws each pattern beside its name (blank, marsh, grass, woods, mountains, and the one pattern shared by village, town, tower, castle, dungeon and sign), from the game's own place list taken in tile-byte order (grass and mountains confirmed by the monster rules; marsh and woods by the order, [overworld names](exe/ULTIMAII-overworld.md)), and any key goes back to the map; the `V` helm on the world map marks the whole era and writes the sidecar at once. F3 draws the cells the first-person view just showed (`DungeonSeen`, the renderer's own sight rules) in Ultima I's map art (`DungeonMapArt` in the Shared project, true colour painted over the composed frame in 10 pixel cells from (80, 8), 17 columns wide (the 17th is the east wall, which the game reads as the cell at column 0 of the next row, x = 16 aliasing it), remembered apart from that west wall in the sidecar's `eastWalls` section: grey wall or hidden door, brown door, a known secret door (a white S with a line through it, drawn once the Avatar has stood in it or a monster has been seen in it; kept in the sidecar's `doorCells` section), blue floor, green ladder with an up or down triangle or both, a magenta square on floor for a marker, a yellow arrow for the player), with a legend of 8 pixel swatches and names under the grid (from row 21) laid out as Ultima I's map legend ([enhancements section 13](enhancements.md#13-ultima-ii-world-and-dungeon-maps)); the cell content is read from the live map when the overlay opens, so a changed cell shows as it is now. The memory is kept once for each distinct layout, not for each era (#304, `DungeonLayout`): the map file of the map in each of the eras 0 to 4 is read from disk and hashed over its walls (the solid, door and hidden bits of the solid cells of the first 0x1000 bytes; what play rewrites, such as monsters and chests taken, is left out, so playing never moves a map to another memory), never by file name, and the era uses the key `lowest era with an equal hash * 8 + map`. The dungeon (map 5) is the exception: it is one memory for every era, the key being that of the lowest era with a readable map file (in the shipped game era 1, key 13), whatever the hashes, because the dungeons of eras 2, 3 and 4 have the same walls and era 1 (MAPX15) differs from them in two level 15 wall cells (offsets 0xf2f and 0xf6f, 0x80 against 0), which the owner accepted as an authoring slip (2026-12-27, #305). The towers differ per era (the shipped MAPX24 and MAPX34 files differ in their walls) and stay apart by the hash. Only the walls are compared, not the whole files. An older sidecar with one memory per era, or the #304 one for eras 2 to 4 under era 2 (key 21), is united additively into the canonical key (key 13 for the dungeon) the first time the map is used (the old entries stay in the file, so an older build still reads them). Cells are marked, and secret doors the Avatar stands in or a monster is seen in are recorded, while the switch is off too, only in an era on Earth (not on other planets); the sidecar is written when the Avatar leaves a tower or dungeon (any way out: a ladder, X, death, or leaving for another screen), when the window closes, and with the next `PLAYER` save, the first two only if cells changed since the last write (#303, `GameSession.SaveExplored`); the helm saves at once, and the world map is recorded on map 0 only (a village, town or castle view is a different map and is not recorded on it). With `conversationLog` on, F4 opens the conversation log (U2-H4, `GameSession.Conversations.cs`, [enhancements section 14](enhancements.md#14-ultima-ii-conversation-log)): a 40 x 25 text overlay in the F1 screen's font and palette, drawn into the same overlay text as the maps, so the game is paused and untouched while it is open. It opens only on Earth on the world screen (not on the title, the settings, another planet or while a map is open); the up and down arrows scroll the lines that do not fit (`ConversationLog.Lines`: one line per entry, `PERSON: WHAT WAS SAID`, the lead line ending in a colon left out, long text word-wrapped with the next lines indented two columns, no blank line between entries), and any other key closes it. Entries are ordered by person (roles in letter order, then `PERSON n` by number) and then by text. `T`alk gives its conversation in `TalkSession.Heard`: a person on the map by the tile of its monster slot (`TalkPeople.Role`: `60` guard, `64` jester, `68` merchant, `f0` fighter, `f4` cleric, `f8` wizard, `fc` thief; the roles of `cmd_T_transact`, `4050-42f1`), the hit-point priest (`6c`) with everything it printed (the welcome with the character's name, the tribute and the raise, or `YOU DONT HAVE THAT MUCH!`), and a person of the talk file as `PERSON n` with n the string number (object byte minus `0x80`). The text is the printed text without the `TRANSACT-` line. Shops, the pub, the hint seller and the answer `FUNNY, NO RESPONSE!` are not conversations. It is recorded while the switch is off too, the sidecar written at once when an entry is new. With `showSpeed` on (U2-H7, #300) the speed and sound text is described in [enhancements section 16](enhancements.md#16-ultima-ii-speed-text); `GameSession.Period.cs` draws it with the time period. They follow the fix switches on the settings screen and are saved by the same rules.
- Settings screen (F1): row 0 is the title, row 1 the port's `VERSION <release version>` line (L-01; for example `VERSION 0.1.0` for the v0.1.0 release, `VERSION 0.0.0` in a dev build); three rows per switch, extra or display choice (title, description, blank), five items per page (rows 7 to 21); Up and Down move across pages, Page Up and Page Down change page, and a `PAGE n/m` indicator shows when there is more than one page. A switch that could not be saved shows the two-line message `COULD NOT KEEP THE CHOICE:` and the problem (cut to 40 columns) at rows 22 and 23; the footer is row 24.

## Window and display (U2-H6, #292)

Owner-approved 2026-12-25 ([U2-H6](decisions.md), [enhancements section 15](enhancements.md#15-ultima-ii-window-and-display-settings)). The port has Ultima I's four display choices; the defaults are the faithful look it had before.

| Choice | `settings.json` key and values | Default |
|---|---|---|
| Window size | `windowSize`: `2x` (640 x 480), `3x` (960 x 720), `4x` (1280 x 960), times 320 x 240 | `3x` (what the port always opened with; Ultima I's default is `2x`) |
| Full screen | `fullscreen`: `true` or `false`; borderless at the desktop size, the window size comes back when it is left | `false` |
| Scaling | `scaling`: `fit` (the largest frame that fits, any size) or `integer` (the largest whole multiple of the base size that fits (320 x 240 with 4:3 pixels, 320 x 200 with square pixels); fit when not even one step fits) | `fit` |
| Pixel shape | `aspect`: `4:3` (the 320 x 200 frame shown as 4:3, as on DOS) or `square` (shown as 8:5) | `4:3` |

- **Code:** `DisplaySettings` (Domain, no windowing types: the choices, their saved texts and `FromText`; a missing or unknown text is the default and never makes the file unreadable); `GameSettingsService.Display` and `TrySaveDisplay` (same rules as the switches: an unreadable file is never replaced); `SettingsScreen.DisplayRows`; `FrameFit` in `WorldDomination.Ultima.Shared` (the frame rectangle rule, moved out of Ultima I's `FrameLayout`, which keeps its side panel and now calls it); `UltimaTwoGame` (applies the window size and full screen when they change, and places the frame with `FrameFit` every frame).
- **F1 screen:** after the extras, one row each, drawn as `WINDOW SIZE: 960 X 720`, `FULL SCREEN: OFF`, `SCALING: FIT WINDOW` (or `WHOLE STEPS`) and `PIXEL SHAPE: 4:3 (DOS)` (or `SQUARE`); Space or Enter changes the value (the window size goes 960, 1280, 640, 960, ...). The choice is saved and applied to the window at once; if it cannot be saved the old value stays and the usual two-line message is shown. The intro line ("SELECT NON-CRASHING BUGS OR NEW OPTIONAL ENHANCEMENTS.") shows on the first page only. With these rows (11 fix switches, 6 extras and 4 display rows, 21 items) the screen has five pages.
- **Launcher:** the Ultima II Options window lists them after the extras (a list for window size, scaling and pixel shape and a check box for full screen), saved at once to the same file; the game reads them at its next start. A test keeps the launcher's list, its values and its defaults in step with `DisplaySettings` and `GameSettings`.
- **Not done:** volume and mute (the port has no volume setting). The window can still be resized by hand; a hand resize is not saved.

## Sidecar `PLAYER.json` (U2-H1, #266)

Format: [formats.md](formats.md#sidecar-playerjson-port-only). Code: `PlayerSidecar` (Domain, data and JSON, no windowing types) and `SidecarPlayerFile` (Presentation, wraps `SaveFolderPlayerFile`; `GameStart` uses it). The time period (#267), the explored maps (#268) and the conversation log (#269) use it. The explored maps keep three sections: `mapCells` (cells seen), `doorCells` (secret doors known) and `eastWalls` (the wall past the east edge, seen); the last two were added with `schemaVersion` still 1, so an older file loads with none known.

- **When:** every `PLAYER` save writes `PLAYER` (and `PLAYER.bak`) first, then `PLAYER.json`, with the U2-G11 temporary file and rename. A `PLAYER` that fails to save stops there and no sidecar is written.
- **Also written (#303):** when the Avatar leaves a tower or dungeon (any way out: a ladder, X, death, or leaving for another screen) and when the game closes, if tower or dungeon cells were marked since the last write, so exploring and closing the game keeps the F3 map. A failed write is left in `SidecarProblem`.
- **Identity:** the `PLAYER` name; there is no seed word. A new character, or a changed name, starts from an empty sidecar in memory, and its first save replaces the old character's file. A blank `PLAYER` (no name) is the empty name: it starts empty too, and saving one writes an empty sidecar under that name.
- **Bad files:** a missing file loads empty. A file whose content is not a valid sidecar (see the format) is renamed to `PLAYER.json.bad`, a new empty one is written and `SidecarPlayerFile.TakeRecreatedNotice` gives the three-line note that `GameSession.EnterWorld` prints once above the first prompt (U2-H5). A file that cannot be opened or renamed gives an empty in-memory sidecar for the whole run, is never overwritten, and `SidecarPlayerFile.SidecarProblem` says so; the game goes on. A failure to write the sidecar after `PLAYER` was saved is reported the same way and never thrown.
- **Launcher:** "Edit character..." writes through `SaveFolderPlayerFile` only, so it never reads, writes or deletes `PLAYER.json` (a test checks it). An edit that renames the character leaves the old file in place; the game replaces it at the next save as above.

## The ending (U2-G part 1)

When `A)ttack` kills Minax (`PlayerAttack` reports `MinaxKilled`), `GameSession` runs `MinaxDeath.Run` and plays it back: the death text, 64 stamping passes (one view snapshot per pass, shown one pass per step), `YOU FEEL A STRANGE FORCE!` and the closing text, then the scroll until a key (decision U2-F1) and the title. Pace: the `delay_loop` waits of the code (`EndingTiming`, offsets `0xe` and `6`) with a floor of one 60 Hz frame per step (see [difference D25](bugs_and_differences.md)). A missing `MAPX30` shows `WRONG DISK` and a key returns to the title. Nothing is saved. Evidence and the host work still open (tones, cursor, real pass time): [exe/ULTIMAII-finalfight.md](exe/ULTIMAII-finalfight.md).

## Speaker sink (accepted, U2-G2)

Decided by the owner on 2026-12-22 (decision U2-G2): the backend is **PCM through MonoGame**. The Domain produces `SpeakerTimeline`s and defines `ISpeakerSink.Play(SpeakerNote)` ([exe/ULTIMAII-sound.md](exe/ULTIMAII-sound.md)); the host renders the notes to square-wave samples (`1,193,182 / divisor` Hz) and plays them. Notes can be very short (the ending's pass tone `5ed7` is 3,584 notes of 70 µs in 0.251 s; `5e83` reaches 18.6 kHz), which is why samples are rendered instead of asking a device to play a frequency for a length.

Policy (a recorded difference from the original, which freezes for the length of every tone, [D29](bugs_and_differences.md)):

- Sounds play in the **background**; the game is not frozen.
- Each sound plays to its end before the next starts.
- The sounds of one action always play whole: they are one entry of the queue (accepted, [U2-G8](decisions.md)).
- At most **2 entries wait** behind the playing one; when the queue is full the oldest waiting entry is dropped.
- Ctrl+S already toggles `[54d]` (`KeyReader.SoundOff`), which makes every routine silent.

**Built** (`Two.Presentation/Sound`, tested with a fake device; the device in `Two.Application`):

- `SpeakerSampleRenderer` (an `ISpeakerSink`) turns notes into 16-bit mono samples at 44,100 a second. Sample `n` is the level at time `n / 44,100`; the note boundaries are exact integers from the start of the
  sound, so 3,584 notes of 70 µs do not drift. The phase carries over a change of divisor and starts high again after a silence. A divisor of 0 is 65,536.
- `SpeakerSoundQueue` is the policy above. The first entry starts at once and does not count as waiting.
- `SpeakerSoundPlayer` renders the `SpeakerTimeline`s of one action into one queue entry and tops the device up with 10 ms chunks (40 ms ahead, silence included).
- `MonoGameSpeakerDevice` is one running `DynamicSoundEffectInstance` (an `ISpeakerStream`; any backend failure leaves it as a `SpeakerDeviceException`). `RecoveringSpeakerDevice` wraps it (#302): a failure to start or later is written as one line (UTC time, phase, exception type and message) to `audio.log` beside `settings.json` in the settings folder (`SettingsLocation.ResolveAudioLog`, never the game folder), once per distinct failure; the game goes on silent, and the stream is opened again when a sound is queued (`ISpeakerDevice.SoundQueued`) and 5 seconds have passed since the failure. The session shows the failure (`ISpeakerOutput.IsWorking`, #302, U2-H9): `NO SOUND DEVICE` on row 24 for 3 seconds the first frame past the title screen on which it finds the device failed, and `AUDIO: OK` or `AUDIO: FAILED (SEE AUDIO.LOG)` on row 5 of the F1 screen ([enhancements section 18](enhancements.md#18-ultima-ii-no-sound-notice)). `UltimaTwoGame` creates it at load (about 0.9 s on the test machine) and feeds it on every update.

**Calls:** `GameSession` asks for the sounds at [the call sites of the sound notes](exe/ULTIMAII-sound.md#call-sites); the plane, the idle loop and the space flight sound too ([space flight](exe/ULTIMAII-sound.md#space-flight): each star pass is one timeline, as long as the pass). Ctrl+S stops new sounds only: a sound already queued plays to its end.
Accepted in [U2-G8](decisions.md): the sample rate, the fixed level of 8,000 of 32,767, and one queue entry per action.

Rejected alternatives, for the record: NAudio with WASAPI (a new package, Windows only), Windows `Console.Beep` (Windows only, whole-millisecond blocking calls cannot play the short notes) and a generated WAV played by an OS player (a player per platform, no live mix).

## What is not done (stated, not hidden)

- The four step commands, the space bar, `A`ttack, `F`ire and `T`ransact (with their direction key and, for `T`, the shop and pub questions), `E`nter, `L`aunch (the rocket, with the flight and touchdown screens, and the [plane](exe/ULTIMAII-space.md#the-plane-on-the-host)), `N`egate time, `M`agic (with its digit) and `C`ast work in the world, villages, towns and castles, with the command text window, the status panel and the texts of the monsters' turn ([exe/ULTIMAII-textwindow.md](exe/ULTIMAII-textwindow.md)). The twelve track B commands (`B`, `G`, `H`, `J`, `O`, `P`, `R`, `S`, `U`, `V`, `W`, `Y`; [exe/ULTIMAII-commands.md](exe/ULTIMAII-commands.md)) are on their keys on the maps 0-3; `Q`uit and save works on the world map of Earth on foot ([exe/ULTIMAII-commands.md](exe/ULTIMAII-commands.md#quit-and-save-3dc7)) and the game goes on; `Z`tatus shows the status screen until a key ([exe/ULTIMAII-commands.md](exe/ULTIMAII-commands.md#status-screen-4568)). In a tower or dungeon the arrows move and turn, space passes, every letter works and the first-person view is drawn; `D`, `I`, `K` and `X` work on the maps 0-3 too ([exe/ULTIMAII-dungeon-engine.md](exe/ULTIMAII-dungeon-engine.md#level-changes-i-and-x)). The sounds play, space flight included, and the flashes are drawn ([exe/ULTIMAII-combat.md](exe/ULTIMAII-combat.md#flashes), U2-G12 accepted).
- Row 24 stays empty unless the time period is switched on (U2-H2) or the speed text is on (U2-H7), which draw their lines there, or the sound device fails (the `NO SOUND DEVICE` notice, U2-H9), or it is the title screen, where the port's version footer sits. The one exception is the port's version footer on the title screen (`VERSION <release version>`, for example `VERSION 0.1.0` for v0.1.0, row 24, column 13; [L-01](../decisions/launcher.md), #307); the F1 screen shows the same version on row 1. The death text ` IS DEAD!` is printed as the original does (`0c82`-`0c8c`): from column 0, row 23, three CRs scroll the text window, then the name and the text on row 23, then a CR scrolls once more, so it ends on row 22 (D20).

## Checked by tests (asset-free) and checked by eye

Tests (`Two/PresentationTests`, `Two/DomainTests`, `Launcher/DomainTests`): CGA memory layout and tile placement, the frame composer (colours, ink over a picture, BEL bullet,
descenders), `TileSet` against a synthetic image laid out like the EXE, `get_key` rules, the settings screen and the one-switch-per-bug guard, the save-folder files,
the session flow (intro, ESC, title, `C`, `P`, `NO CHARACTER`, `WRONG DISK`, the world start and a step, the death text, settings pause and save, the cannot-start screen), the command window and status panel texts,
settings persistence, and the launcher check and start.

By eye only (a frame was rendered to a PNG by a throwaway harness against the installed files, never the original EXE; the real window was not driven): the look of the intro
picture and text on CGA, the title, the character form and the overworld view, the colours (the RGB of the four palette entries is a host choice), the 4:3 letterbox (and the display choices: whole-number steps, square pixels, full screen, the window sizes; the frame rule itself is tested), the intro's
real-time pace, and the F1 screen.

## Running it

```powershell
dotnet run --project src/WorldDomination.Ultima.Two/Application -- --game-dir "C:\Program Files (x86)\Steam\steamapps\common\Ultima II"
```

Without `--game-dir` the game folder in `settings.json`, then the Steam default, is used. Saves go to `<Saved Games>\World-Domination\Ultima2` on Windows (usually `%USERPROFILE%\Saved Games\World-Domination\Ultima2`) unless `--save-dir` says otherwise.
Keys: Esc skips the intro; D, P, C at the title; arrows move; F1 settings; Ctrl+S sound flag; Ctrl+Left/Right game speed.
The launcher starts the exe beside it, or the path set under `games.ultima2.executablePath` in the launcher's `settings.json`. The row's Options button opens the fix switches, optional extras and window and display choices (saved at once to the port's `settings.json`, read at the game's next start; no volume, the port has none) and "Edit character..." ([U2-L1](decisions.md), [formats.md](formats.md#editable-fields-ultima-ii-port-only)).

**Unverified:** the Linux and macOS save and settings paths follow .NET and the settings rule but have not been run on those systems.

## Published exe (#259)

```powershell
./scripts/publish_game.ps1 -Game Two -Runtime win-x64 -OutputDirectory .\work\ultima-two
```

The folder holds `WorldDomination.Ultima.Two.Application.exe` (self-contained single file, no game assets; `LICENSE` and `NOTICE` are embedded in it). `linux-x64`, `osx-arm64` and `osx-x64` publish
`WorldDomination.Ultima.Two.Application`. The [Release workflow](../pr-automation.md#release-workflow) publishes all four. A launcher starts it with the game folder as an argument:

```text
WorldDomination.Ultima.Two.Application.exe --game-dir "<Ultima II folder>" [--save-dir "<save folder>"]
WorldDomination.Ultima.Two.Application.exe --check --game-dir "<Ultima II folder>" [--save-dir "<save folder>"]
```

- The folder is the value of `--game-dir`; a bare path is a bad argument. Do not end a quoted Windows path with `\`, which would escape the closing quote. A relative path is taken from the working directory.
- The game folder is only read. Saves go where [the host policies](#host-policies) say, never into the game folder.
- `--check` opens no window and prints one JSON object ([game-files.md](game-files.md)). Redirect or pipe its output to read it: the exe is a Windows GUI program, so a shell does not wait for it by itself.
- `--check` does not judge `--save-dir`: a save folder inside the game folder still reports ready, and a normal start then refuses it.

| Exit code | Normal start | `--check` |
|---|---|---|
| 0 | The window was closed after a normal run | Ready |
| 1 | The window showed why the game cannot start (missing or unreadable files, or a save folder inside the game folder) and was closed; or a file error printed to stderr | Not ready, or a file error |
| 2 | Bad arguments (message and usage on stderr) | Bad arguments |

Any other code is a crash. A single-file publish extracts SDL2 and OpenAL outside the exe's folder, so the host loads them itself before MonoGame starts (`NativeLibraries`); without that the published exe cannot open its window.
Checked on Windows: the published `win-x64` exe opens its window and `--check` answers. The other three runtimes are checked by the publish script for file set and header only.

**Manual check after a packaging or host change** (`--check` never loads MonoGame, and `dotnet run` or a folder publish does not extract natives, so neither catches a single-file crash):

1. Publish `win-x64` with the command above.
2. Run the published exe with `--game-dir` pointing at an empty folder. The window must open and list the missing files; close it (exit 1).
3. Run it with `--game-dir` pointing at the Ultima II install. The title must appear; close it (exit 0).

**Icon (#290):** the exe icon is `src/WorldDomination.Ultima.Two/Application/Media/icon.ico` and the window and taskbar icon is the embedded `Media/icon.bmp` beside it. The project picks each up only if the file exists, so Ultima II builds without them. The icon is the creature's face cropped from the Ultima II Steam library art (public media art, which `NOTICE` credits; chosen by the owner, 2026-12-26), the same pattern as Ultima I's icon (#181 in `docs/ultima1/auto-decisions.md`). The source crop is `Media/icon.png`. Make the BMP and ICO from it with `scripts/New-WindowIcon.ps1` (`-Source <png> -Target src/WorldDomination.Ultima.Two/Application/Media/icon.bmp -IconTarget src/WorldDomination.Ultima.Two/Application/Media/icon.ico`).
