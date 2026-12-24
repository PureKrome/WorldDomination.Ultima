# ULTIMAII.EXE: the overworld core (U2-D, #193)

Status: **ported in `WorldDomination.Ultima.Two.Domain.Overworld`** (this slice), tested without the game files. Companion to
[ULTIMAII-state.md](ULTIMAII-state.md) (variables), [ULTIMAII-data.md](ULTIMAII-data.md) (tables) and [ULTIMAII-commands.md](ULTIMAII-commands.md).
Code addresses are `1000:xxxx`; variables are `DS:xxxx` (`[xx]`). Every rule below was read from the local Ghidra listing and cites its address;
the function-by-function status is in the [port ledger](../port-ledger/ULTIMAII.EXE.csv).

## What is ported

| Rule | Where in the EXE | Port |
|---|---|---|
| Map file names: `MAP` + letter + `'0'+[49]` + `'0'+[4a]` (and `MON`, `TLK`); the letter is `X`, or `G` after `set_file_letter` (`720b`, `722b`) | `2290`, `22d5`, `22fd`, `720b` | `MapFileNames`, `MapFileFamily` |
| Load: `MAP` first 0x1000 bytes to the map buffer, `MON` first 0x100 bytes to `DS:0137`; `TLK` first 0x100 bytes only when entering a village, town or castle | `2290`, `22d5`, `3439`-`343c` | `OverworldState.TryLoad`, `TryLoadTalk` |
| Save: `[5a]`/`[5b]` = position, then `MAPX##` (0x1000), `MONX##` (0x100), `PLAYER` (0x100), all at offset 0 keeping the file tail; skipped while `[6d]` is not 0. The save names always use the `X` letter | `22fd`-`2361` | `OverworldState.SaveWorld` |
| Tile at (x, y) = map byte `y * 64 + x` | `50b3`-`50d7` | `WorldMap.TileAt` |
| View value of a tile = `(tile >> 1) and 0xfe`; the view is 20 x 10 cells around (x-9, y-5); on the world map (`[12]` = 0xff) it wraps with `and 0x3f`, elsewhere a cell outside 0-63 shows `[12]`. `[14]` (terrain under the player), `[15]` N, `[16]` S, `[17]` E, `[18]` W are cells (9,5), (9,4), (9,6), (10,5), (8,5) | `5ab1`-`5c6d` | `OverworldState.RefreshView` |
| Start: map load, avatar `0x78 + 2 * class`, the four timers cleared, position from `[5a]`/`[5b]`, parked rocket (`[69]` set) stamped as `0x50` at `[6a]`,`[6b]`, first view built with `[12]` still 0 (the data bytes `DS:0000-0035` are all zero in the file, see [the data doc](ULTIMAII-data.md)), then `[12]` = 0xff | `0807`-`0869` | `OverworldState.TryStart` |
| Step: `[1]--` (N), `[1]++` (S), `[0]++` (E), `[0]--` (W), then the neighbour view value is checked; a non-zero result undoes the step; an accepted step flips `[26]` | `094f`-`09f1` | `OverworldState.Step` |
| Check order: (1) in a sub-map (`[4a]` not 0) a position of 0x40 or more leaves it; (2) view 2 costs 5 hit points; (3) view `0x2e` is free with the RING (`[d6]`), without it costs 0x10 on the high hit-point byte; (4) a running `[26b]` countdown refuses; (5) the avatar rules | `2423`-`2538` | `StepRules.Check` |
| Avatar rules (`[13]`): `0x28` rocket never moves; `0x24` ship moves only onto view 0 (or `0x80`), no food; `0x26` plane and `0x22` spend food twice and use the foot rules, then refuse view 2 (both) and view 6 (plane); anything else is the foot rules | `2553`-`2626` | `StepRules.ResolvePassage` |
| Foot rules: food `-0x19` on the third byte (death on a borrow out of `[53]`), then view `0x60` is the era gate, 0 and 8 refuse, `0x22 0x24 0x26 0x28 0x2a 0x2c 0x2e 0x38` pass, anything below `0x16` passes, anything else refuses. An accepted step masks x and y with 0x3f | `2575`-`2604`, `2664` | `StepRules.FootPassage`, `Open` |
| Leaving a sub-map: position = `[5a]`/`[5b]`, `[4a]` = 0, world map reloaded; with `[6d]` not 0 the rocket is stamped at `[6a]`,`[6b]` and nothing is written, otherwise `PLAYER` alone is written | `243e`-`2488` | `StepRules.LeaveSubMap` |
| `E`nter: nothing inside a sub-map; nothing when the avatar is below `0x78`; `[14] >> 1` of 5 village, 6 town, 7 tower, 8 castle, 9 dungeon, 10 sign. Village, town, castle: save, position (31, 62), `[4a]` = 1, 2, 3, load map and talk, `[12]` = 4. Tower, dungeon: save, `[25]` = 0, `[3]` = 0, `[2]` = 1, position (5, 5), `[4a]` = 4, 5, load map. A sign changes nothing and shows the text for `min([49], 4)` | `3389`-`35be` | `MapEntry.Enter` |
| Era gate: `[6f]` counts down once per world-map turn (`[6d]` = 0); at 0 the tile under the gate `[70]` is restored if `0xc0` is still there, `[6f]` = 8, `[6e]` = `([6e] + 2) and 7`, and `0xc0` is stamped at the table cell when the tile is below `0x14` | `26f9`-`2797`, `0c30` | `EraGate.Tick`, `OverworldState.EndTurn` |
| Stepping onto the gate: put the tile back, redraw, save, then era = `[6e] >> 1`, plus 1 when that is not below the current era; load the era's world map; arrive at table cell `[49] * 8 + [6e]` | `2677`-`26f6` | `EraGate.Step` |
| Death: `[51]`-`[59]` (hit points, food, experience, gold) are zeroed | `0c62`-`0c7c` | `OverworldState.Die` |
| Turn tail: `[12]` = 4, or 0xff and the gate tick on the world map; then `[26b]`, `[26c]`, `[26d]`, `[26a]` each lose 1 while above 0 | `0c1c`-`0c5f` | `OverworldState.EndTurn` |
| BCD subtraction is `SBB` then `DAS` per byte with the borrow carried up (also for invalid BCD bytes) | many | `Bcd` |
| The 40-byte gate table (checked against the EXE bytes) | `CS:2798` | `EraGateTable` |

## Not ported here (open for later slices)

- **Talk, shops, pubs and clues are ported in U2-D2** (`Domain.Talk`, [ULTIMAII-talk.md](ULTIMAII-talk.md)). Before that slice: the `TLKX##`/`TLKG##` block is loaded and kept (`OverworldState.Talk`), but the dialogue,
  the pub gossip (`155d`, `16bc`), the hint seller (`1b3c`, `1b6a`) and the town and castle command code are not decoded or ported.
  Villages, towns and castles can be entered and left; walking about in them uses the same step rules, but the people are not there yet.
- **Monsters and combat** (the monster move code, `spawn_monster`, `0bd1`-`0c1a` hit part of the turn, `[19]`/`[1a]` scratch): U2-E. The monster
  block is loaded, saved and exposed by array and slot only.
- **Start in a tower or dungeon.** At start `[4a]` of 4 or more goes to the dungeon loop (`0873-087a`, `27c0`); no file the game writes has such a value ([saving](ULTIMAII-dungeon-engine.md#saving)), so `TryStart` does not model that start.
- **Towers and dungeons**: entered and the variables set (`[25]`, `[2]`, `[3]`); movement and the monster turn are [the dungeon engine](ULTIMAII-dungeon-engine.md).
- **Drawing, sound and delays.** The tile bitmaps, the CGA output, the footstep and gate sounds (`5ec7`, `5ef2`, `5fa6`; the speaker timelines are in [ULTIMAII-sound.md](ULTIMAII-sound.md)) and the delay loops are the host's.
  The port reports them as `StepEffects`, and the texts the commands print as `StepOutcome`/`EnterOutcome`.
- **Screen skip flags.** `5ab1` marks cells that did not change since the last frame with bit 7 so they are not redrawn; `2423` masks it
  (`and 0x7f`) and the ship rule accepts 0 and `0x80`, so it is only a cache. `RefreshView` does not model it; `MapViewCells` does, for the drawing ([idle loop](ULTIMAII-idle.md)). One consequence is kept in mind: the
  `E` command shifts `[14]` right without masking, so the flag would change the result if the terrain value equalled the avatar tile (the previous
  frame's value at the player cell); nothing in the evidence makes that happen.
- **Planets (`G` family) screens.** The file naming and the `[49]` = `[6d]` rule are ported; the orbit screens `6b3d`/`7289` are U2-F.
- **Names.** Terrain names are only used where the EXE proves them: `E` ties 5, 6, 7, 8, 9, 10 to village, town, tower, castle, dungeon and sign, and the master text
  list order suggests water 0, marsh 1 (the 5-hit-point tile), grass 2, woods 3, mountains 4. The code names the rules by number and says so.

## Deliberate differences

The `WRONG DISK` wait is always fixed (a returned fault, D14); the reads past the gate table or map buffer are permanent port decisions (D15, D16); D17 is a hang (the self-jump after death, always fixed); the harmless marsh-compare quirk is bug 14. Classes are in [bugs and differences](../bugs_and_differences.md#deliberate-port-differences).

## Blockers recorded

1. **Resolved (owner decision 2026-12-22):** avatar `0x22` is the horse, a boardable object; the horse sprite then represents the avatar. The step rules call it `Horse`. It was known only by its rules (food twice, refuses view 2, plays the walking sound twice) and the `B` text.
2. **Resolved (U2-E):** `[2]`, `[3]` are the facing step in x and y in a tower or dungeon (1 and 0 on entry: east), added to the position by the forward step ([dungeon engine](ULTIMAII-dungeon-engine.md#map-position-and-facing)).
3. The gate tile `0xc0` and the entry test `0x60` agree (`0xc0 >> 1`: map byte versus view value; resolved in U2-F, [time doors](ULTIMAII-timedoors.md)); the name "gate" is the behaviour's.
