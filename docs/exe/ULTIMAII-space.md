# ULTIMAII.EXE: space flight (U2-F)

Status: **ported** (`Two.Domain/Space`), checked against the EXE disassembly only; nothing was compared with a DOSBox run (see [Unverified](#unverified)).
Addresses are `1000:xxxx`; variables are `DS:xxxx`; `cs:xxxx` is the code segment, used by this code as data. Names are in
[symbols/ULTIMAII.EXE.csv](../symbols/ULTIMAII.EXE.csv) (rows marked U2-F), per-function status in the [port ledger](../port-ledger/ULTIMAII.EXE.csv).
Related: [the final fight](ULTIMAII-finalfight.md), [time doors and negate time](ULTIMAII-timedoors.md), the command table in [ULTIMAII-commands.md](ULTIMAII-commands.md).

## Entry: the rocket launch (`cmd_L_launch`, `38b0`)

| Step | Evidence | Port |
|---|---|---|
| `[13]` = `0x26` jumps to [the plane half](#the-plane-39fa-3b8f) (`39fa`); anything but `0x28` prints `LAUNCH WHAT?` | `38b0-38cf` | `RocketLaunch.Launch` (plane: `LaunchOutcome.InPlane`) |
| Print `LAUNCH--ROCKET`; fuel `[e5]` (TRI-LITHIUM, item 15, packed BCD) = 0 prints `A METALLIC VOICE SAYS:` / `SHIP INCAPABLE OF LAUNCH!` and returns | `38d2-3920` | `LaunchOutcome.NoFuel` |
| Print `PREPARE FOR LAUNCH!`. On the world map of Earth (`[6d] = 0`, `[4a] = 0`) the launch cell goes to `[6a]`/`[6b]`, `[69] = 1`, and `22fd` saves the world; anywhere else nothing is saved | `3923-395a` | `RocketLaunch` (the save is `OverworldState.SaveWorld`; a save error is a returned fault) |
| `call 6999`: the flight, which returns when a landing was granted | `395e` | `SpaceFlight` |
| Load the map of `[49]`, `[4a]` (`2290`), clear the two 256-byte view caches, `[0]` = `[1]` = 0, `[12]` = `0xff`, print `(PRESS ANY KEY)`, drift the view until a key (below), then test the tile | `3961-39d4` | `LandingWalk` |

The launch saves the record **before** the fuel is used (the flight takes one unit in memory only), so a reset after a crash or an explosion returns to Earth with the old fuel and the rocket parked.

## The flight (`6999-7289`)

State, all runtime only (never saved):

| Variable | Role | Evidence |
|---|---|---|
| `[4ca]`, `[4cb]`, `[4cc]` | The ship's position **XENO, YAKO, ZABO**, each 0-9 (0-7 after an off-course draw). Set at the start from the destination tables (`69ad-69ca`), by the typed digits (`6f0c`, `6f1c`, `6f2c`) or by the off-course draws (`6ea8-6ebd`) | resolves the former blocker |
| `[4cd + i]`, `[50d + i]`, i = 0-63 | Star x, star y (`& 0x7f`) | `6b47`, `6ba0` |
| `[47b]`, `[47c]` | Vanishing point of the stars: centre `0x80`, `0x40`; LEFT `0x20`, `0x40`; RIGHT `0xdf`, `0x40`; CLIMB `0x80`, `0x10`; DIVE `0x80`, `0x6f` | `69a3-69aa`, `6ad8-6b3a` |
| `[4c7]` | Pass mode: 0, 1 (the first two hyperwarp phases), 2-`0x7e` even (third phase), `0x80` idle; 0 skips erasing the old star | `6e1b`, `6e49`, `6e68`, `6e7c` |
| `cs:6990`, `6992` | Sweep tone divisor and step (`0x2200`, `0xffff`, then step 1); advanced once per star in modes 0-1 | `6e24-6e29`, `6c3a-6c4c` |
| `cs:6994` | Blip counter: 1 at the start of mode 2, then `0x18` after a blip and `0xe0` after the silence | `6e6c`, `7242-726e` |
| `cs:6996`, `6997` | The **star generator** state, reset to `0x3b`, `0x67` by `6d5b` | `6d5b-6d82` |
| `cs:6998` | Speaker flag: `0xff` off, 0 on; set to `0xff` at the start | `699d`, `7276`, `7289` |

**Start** (`699a-6a86`): CGA mode, speaker flag `0xff`, vanishing point centred, position = table entry `[6d]` (`CS:7012`, `701c`, `7026`), fuel `[e5]` minus 1 (SBB + DAS, no zero test: the launch tested it), stars placed (`6d3e`), the hyperwarp-in (below), then the **armour test**: `[62] < 5` prints `YOU HAVE EXPLODED!` and the code waits in a jump to itself (`6a77`). The manual says *"It takes proper armour to launch one and survive"*; REFLECT (5) and POWER (6) pass.

**Destinations** (the three tables, index = `[6d]`):

| `[6d]` | Place | XENO | YAKO | ZABO |
|---|---|---|---|---|
| 0 | EARTH | 6 | 6 | 6 |
| 1 | MERCURY | 5 | 4 | 5 |
| 2 | VENUS | 3 | 3 | 4 |
| 3 | MARS | 6 | 2 | 3 |
| 4 | JUPITER | 1 | 3 | 4 |
| 5 | SATURN | 2 | 8 | 5 |
| 6 | URANUS | 9 | 4 | 6 |
| 7 | NEPTUNE | 4 | 0 | 5 |
| 8 | PLUTO | 0 | 1 | 4 |
| 9 | `X.` (printed as `YOU ARE ORBITING X.`; the quest castle, [talk notes](ULTIMAII-talk.md)) | 9 | 9 | 9 |

`7030` first tests the **sun** (4, 4, 4: `YOU HIT THE SUN!`, clear the screen, wait in a jump to itself), then searches index 9 down to 0 for an exact match (`7064-708b`); no match prints `YOU ARE IN DEEP SPACE.` and stores `0x0a` in `[6d]`; a match stores the index and prints `YOU ARE ORBITING ` and the name (`70cb-7181`). The names for 0-8 are `70f5-7177`; every other value, so 9, prints `X.` (`717a`).

**Commands** (the keys come from `get_key`, so arrows arrive as the codes in `[26e]`-`[271]`):

| Key | Text | Effect |
|---|---|---|
| West / East / North / South | `LEFT` / `RIGHT` / `CLIMB` / `DIVE` | Moves the vanishing point (above), then `CMD: ` again |
| `H` | `NO FUEL!` at fuel 0; else `HYPERWARP TO:` `XENO=` *d* ` YAKO=` *d* ` ZABO=` *d* `PREPARE FOR HYPERWARP!` | Fuel minus 1, digits `0`-`9` only (others ignored), then 126 warp-out passes (modes `0x80` down to 3), 64 more at mode 2, then the hyperwarp-in; the typed digits are the new position |
| `L` | `LANDING REQUESTED!`, then the location text | Deep space: `REQUEST DENIED!` and `CMD: `. Otherwise the landing below |
| anything else | none | Heading centred only |

**Hyperwarp-in** (`6dfd-6ec4`): `HYPERWARP ENGAGED!`; mode 0 for `0x80` passes with the sweep falling (`0xffff` step), mode 1 for `0x80` passes, then modes 2, 4 ... `0x7e` (63 passes); then, when the fuel byte ends in binary `11` (`[e5] & 3 = 3`, tested **after** the use of fuel), `SHIP OFF COURSE!` and three draws of the star generator masked to 7 replace the position; then the location test. Because the star generator is shared with the star placement and respawns (`6c8c-6ca9`), the off-course position depends on the exact star motion; the port runs the same passes.

**The move tables.** Bytes read from the EXE image (file offset 0x200 + address): `CS:6cac` holds the 16 bytes `01 02 03 04 05 06 07 08 09 0a 0b 0c 0d 0e 0f 10`; `CS:6cbc` holds `01 02 03 04 05 06 07 08`, and the bytes after it (`a0 7b 04 ...`) are the first instruction of the code at `6cc4` (`mov al,[47b]`), so the table has 8 entries and `distance >> 4` is at most 7 (y stays 0-0x7f, the vanishing y is 0x10-0x6f). The tables really are linear (distance / 16 + 1); the evidence is the raw bytes, not a listing.

**Star pass** (`6b3e-6c8b`): for each of the 64 stars, x moves away from `[47b]` by `CS:6cac[distance >> 4]` (1-16) and y away from `[47c]` by `CS:6cbc[distance >> 4]` (1-8); a star whose x leaves 0-255 or whose y leaves 0-0x7f is placed again with two star-generator draws (x, then y `& 0x7f`). The pixel plots (`4b76` sets, `4baa` clears), the cross (`6d83`, `6cc4`) and the end-of-pass delay (`[4c7]` times a 16-iteration loop) are drawing and timing, the host's. In the first two modes each star advances the sweep tone; in the others it counts the blip counter down, and at 0 `7242` either draws one byte of the **game** random generator for a blip (pitch `((draw & 0x1f) + 1) << 8`) and sets the counter to `0x18`, or turns the speaker off and sets `0xe0`.

**Landing** (`71cb-723e`): `[6d] = 0` (Earth): file letter `X`, `[4a] = 0`, `[49] = 4`; any other destination: letter `G`, `[4a] = 0`, `[49] = [6d]`; then `7289`. Two `(INSERT PLAYER DISK)` texts at `71d1` and `7209` are jumped over (Apple II leftovers, never printed). So Earth is always entered in era 4, whatever era the player left.

**Touchdown** (`3961-39f7`, `LandingWalk`): the view starts at (0, 0) of the destination's map; each step adds 2 to y and, when y is then a multiple of 8, 1 to x (both mod 64), until a key. The tile at that cell, with bit 7 removed, must be `8` or the game jumps to `player_dies` (`39d4`; the death trigger "rocket landing on the wrong tile"). On Earth `[69]` is cleared (the rocket is gone); elsewhere the rocket is parked at the cell (`[6a]`, `[6b]`, `[69] = 1`). Nothing is saved here (`[6d]` is non-zero on a planet; on Earth the next save does it).

## The plane (`39fa-3b8f`)

Ported as `PlaneFlight` (Domain) and `PlaneFlightTiming` (Presentation); **not on its key yet**, see [the wiring](#wiring-the-plane). The original jumps here from `38b7` when `[13]` = `0x26`.

| Step | Evidence | Port |
|---|---|---|
| Print `LAUNCH--PLANE`. BRASS BUTTON `[e1]` = 0: `\rFUNNY THIS PLANE IS\rMISSING A BRASS BUTTON!` and the end through `0a30` (beep). The button is only tested, never used up | `39fa-3a42` | `PlaneFlight.Launch`, `Flight` = null |
| Heading north (`[21]` = 0, `[22]` = `0xff`), print `\rCMD: `, `[54e]` = `0xff` | `3a45-3a5a` | `PlaneFlight.Launch` |
| Each round: the sound `5ec7`, `delay_loop` at byte offset 2, one `get_key` | `3a5f-3a6e` | host |
| North, south, east, west key: set the heading, print `NORTH\rCMD: ` (`SOUTH`, `EAST`, `WEST`) | `3a70-3a91`, `3adb-3b44` | `PlaneFlight.Step` |
| `L`: the tile under the plane must be exactly `8`. Yes: `LAND PLANE.`, `[54e]` = 0, the end through `0a33`. No: `LAND--NOT HERE!!!!!\rCMD: ` and the plane flies on | `3b47-3b8f` | `PlaneFlight.Step` |
| No key, any other key, and after every key but a landing: move one cell on the heading, x and y `& 0x3f` | `3a9b-3ab2` | `PlaneFlight.Step` |
| On a map other than 0, x = 0 **or** y = 0 after the move: `[54e]` = 0 and `243e`, the same code as walking off the map (saved position, world map, `PLAYER` written on Earth or the rocket stamped on a planet, `0a33`) | `3ab5-3ad2` | `StepRules.TryReturnToWorld` |
| Else draw the map (`5ab1`) and start the next round | `3ad5-3ad9` | `PlaneFlight.Step` (`RefreshView`) |

What follows from the code:

- The loop calls only `5ec7`, `0711`, `4f4d`, `4fdf`, `50b3` and `5ab1`. So no terrain, monster, era gate or paralysis (`[26b]`) stops the plane, no food is used, and monsters, countdowns and the era gate stand still until the flight ends. The whole flight is one turn. `[5d]` keeps the `L` of the command.
- `[13]` stays `0x26` after a landing: the player is still in the plane and leaves it with `X`.
- The landing test compares the whole tile byte (`3b56`); the rocket's (`39ce`) drops bit 7 first. A tile `0x88` lands a rocket and not a plane.
- Inside a map a plane that passes 63 wraps to 0 and so leaves; column 63 and row 63 themselves are inside.
- `[54e]` has one reader, the map scan (`5b3d`, `5c15`): `0xff` makes it skip unchanged water cells, which it otherwise draws every pass for the water animation. The flight does not rotate the tiles, but the prompt before it did, after its last redraw (`08ea-08f6`, or `0887-0893`): water drawn new in flight is 4 rows or more on from the water that is skipped, so the flag changes the speed and slightly the picture ([idle loop](ULTIMAII-idle.md#which-cells-are-drawn-5b33-5b4d-5c0b-5c25-4aad)). `PlaneFlight.DrawnCells` counts the cells drawn.

### Wiring the plane

For the later change to `GameSession` (no key does this yet; `GameSession.Launch` returns early when the avatar is `0x26`):

1. **Key `L`** (`38b0`), avatar `0x26`: replace the early return by `PlaneFlight.Launch(world)` and `_window.Print(result.Text)`. `result.Flight` null (`3a42`): `Refuse()` (`0a30`: beep, then the turn). Otherwise keep the flight, start its stage with an empty time budget, and do not clear the screen: the map view, the text window and the status panel stay.
2. **Each round** (`3a5f-3ad9`), in this order:
   1. play `5ec7` (`3a5f`): `SpeakerSoundPlayer.Play(SpeakerRoutines.Play(SpeakerSound.Sequence5ec7, SpeakerConditions.From(_speed, _keys.SoundOff)))`, one action a round;
   2. wait `PlaneFlightTiming.RoundMicroseconds(_speed, _keys.SoundOff, drawnCells)`, with `flight.DrawnCells` of the round before (0 before the first): the sound, `delay_loop` at offset 2 (`3a62`) and the draw;
   3. `_keys.Read()` **once** (`3a68`), then `world.RecordSpeed(_speed.Value)` as `RunWorld` does;
   4. map the key: `KeyReader.North`, `South`, `East`, `West` and `L` to their `PlaneKey`; null and everything else to `PlaneKey.None`. Do not call `RecordKey`;
   5. `flight.Step(key)` and `_window.Print(step.Text)`.
3. **The outcome:** `Flying`: draw the map view, next round. `Landed` (`3b6e`) and `LeftSubMap` (`2471`, `2488`): back to the world stage and `EndCommand()` (`0a33`, no beep), which runs the turn and redraws. `Faulted`: `ShowFault(step.Fault!)`.
4. There is no idle `PASS` and no time-out in flight.
5. Outside the flight, the main loop also plays `5ec7` on each of the 64 animation passes of the idle wait (256 polls each) while the avatar is `0x26` (`08dc-08e3`), not once per `PASS`.

**The length of a round** is an estimate at `cycles=500` (proposed, U2-F3 in [decisions](../decisions.md)): about 11,500 instructions for the scan, the draw loop and the view copy, 180 for each cell drawn (`4a74`: 16 rows of 10), 6,463 for the sound (3 when it is off) and `delay_loop` at offset 2 (0 rounds at the start speed). That is 36 ms over even terrain and 108 ms when all 200 cells change. Drawn cells are counted here, unlike in the other waits, because flying changes many cells every round.

## Port notes

- `SpaceFlight` runs each phase to its end and reports the passes through a callback (`Frames`, mode), so a host can draw and wait in step; without a callback the flight is instant.
- **Explosion and sun**: the original waits in `6a77` / `6a74` for ever. The port ends the flight (`SpaceEnd.Exploded`, `SpaceEnd.HitTheSun`) and does not touch the record: the file holds what the launch saved. The host returns to the title (accepted decision U2-F2, [decisions](../decisions.md)). It is a hang, so it is always fixed ([bugs](../bugs_and_differences.md)).
- A `[6d]` above 9 at the start would index the three tables past their ends and fly from EXE bytes; the port refuses it (it cannot occur: a flight returns only through a landing, which stores 0-9).
- Sound is U2-G: the port keeps the speaker flag and counters (they decide when the game random generator is drawn) and exposes `LastBlipDivisor` and `SweepDivisor`.

## Host

`GameSession.Space` puts `L` on its key. `SpaceFlight` runs each hyperwarp at once and reports every star pass; the host keeps the passes and shows them one by one.

| Part | Port | Addresses |
|---|---|---|
| Plots: a colour 3 pixel at (x + 16, y + 16); `4b76` sets, `4baa` clears | `CgaVideo.OrPixel`, `AndNotPixel` | `4b76-4bdf`, `[4bf]`, `[4c1]` |
| Cross: three pixels each way from the vanishing point; drawn at the start of every pass, erased when a command key is taken | `GameSession.DrawCross` | `6d83`, `6cc4` |
| Stars: mode 0 does not erase the old pixel, which leaves the streaks | `GameSession.Show` | `6bfc-6c11` |
| Panel `FUEL=`, `XENO=`, `YAKO=`, `ZABO=` at column 30: before the first pass, after the mode 0 passes and before each `CMD: `; the window is 31 wide | `CommandWindow.DrawFlightStatus` | `69d9-6a4b`, `6e4c`, `6a7a`, `6fa3-7011` |
| `YOU HIT THE SUN!` clears the playfield, both ends then wait for a key and go back to the title (U2-F2) | `GameSession.EndFlightForGood` | `705d`, `6a74`, `6a77` |
| Touchdown: `(PRESS ANY KEY)`, one step, draw and `delay_loop` per round, then the key | `GameSession.RunLanding` | `3961-39f7` |

Waits, estimates at `cycles=500` (accepted, U2-G5 in [decisions](../decisions.md)) like those of [the command loop](ULTIMAII-textwindow.md#waits): a star pass is about 8,000 instructions (64 stars of about 125) plus `[4c7]` x 32, plus the `delay_loop` of its loop, by table byte offset: `0x16` after the passes of modes 0 and 1 (`6e36`, `6e5c`), `0x18` after modes 2 to `0x7e` (`6e76`), `0x1a` in both hyperwarp loops (`6f51`, `6f6d`) and `0x14` before each key poll (`6a89`, `6f82`). These are 0 rounds at the start speed and grow after Ctrl+Left; a touchdown step is the map draw (about 11,000 instructions) plus `delay_loop` at offset `0x1c`. The launch lines are not seen, because the flight's mode change clears the screen (`699a`).

**Not done:** the speaker (the tones and blips; U2-G2) and the plane on its key ([wiring](#wiring-the-plane)), where `L` does nothing yet.

## Unverified

- The pace of the star passes and of the touchdown walk, and the look of the flight screen, were not compared with a DOSBox run.
- The star motion, the order of generator draws and so the off-course positions were read from the disassembly only; no DOSBox trace was compared.
- The meaning of tile `8` (why that tile and not another is a landing place) is not named in the EXE; it is the value the original compares.
- The plane was read from the disassembly and the EXE's text bytes only. No recording shows it, and the length of its rounds was not compared with a DOSBox run (U2-F3).
- `YOU FEEL ...` and the other text lengths were not checked against the 40-column wrap.
