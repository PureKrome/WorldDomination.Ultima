# ULTIMAII.EXE: the tower and dungeon first-person renderer (U2-E2, #219)

Status: **ported** in `WorldDomination.Ultima.Two.Domain.Dungeon` (cell rules, sight line, flags) and `WorldDomination.Ultima.Two.Presentation.Dungeon` (`DungeonRenderer`), tested
without the game files. Movement, traps, the monster turn, `D`/`K`, `I`, `X`, the attack and the spells are ported ([engine](ULTIMAII-dungeon-engine.md)). This page records the interface the engine uses. Code addresses
are `1000:xxxx`, variables `DS:xxxx` (`[xx]`). Companion to [ULTIMAII-dungeon-engine.md](ULTIMAII-dungeon-engine.md) and
[ULTIMAII-data.md](ULTIMAII-data.md). Read from the local Ghidra listing (`1000:6000-6998`) and the tables from the player's restored `ULTIMAII.EXE` (read only).
The 18 routines were read in full; the 12 shape routines `6291-66cb` were turned into C# **mechanically from the listing** (each `MOV AL,CS:[DI+t]`, `MOV [479..47c],AL` pair and each
`CALL 67b3`; 44 line calls and 100 assignments, checked against the listing counts), then reviewed. The generator skipped the two nested `CALL 6684` at `6600` (end of `6594`) and `6678` (end of `660c`; bytes `e8 81 00` and `e8 09 00`, checked in the EXE); a reviewer found them and they were added by hand, so the floor and ceiling ladders also draw the rungs (x `0x7f` and `0x80`, from the top row to the floor trapezoid).

## Interface for the engine

`DungeonRenderer.Render(DungeonMap map, DungeonViewpoint view, bool lit, ReadOnlySpan<byte> monsters, CgaVideo video)` is `6000`; it returns `DungeonFlags`.

| Input | Original | Meaning |
|---|---|---|
| `map` | `DS:1800`, 16 levels x 256 cells (`MAPX##`, 0x1000 bytes) | `DungeonMap` |
| `view.Level` | `[25]` | level 0 to 15 (16 and up is refused, see below) |
| `view.X`, `view.Y` | `[0]`, `[1]` | position bytes |
| `view.FacingX`, `view.FacingY` | `[2]`, `[3]` | the facing step, signed bytes (1, 0, -1) |
| `lit` | `[26] != 0` | when 0 the scene is not drawn and the screen is left as it is (the flags are still written) |
| `monsters` | `DS:2900-30ff` (`MONSTERS`, 0x800 bytes, `07f6`) | sprite streams; read by the host from the player's files, never committed |
| `video` | `B800`/`BA00` | the CGA memory |

| Output | Original | Meaning |
|---|---|---|
| `DungeonFlags.Here` | `[14]` | the whole byte of the player's cell (`6029-6038`) |
| `DungeonFlags.Ahead` | `[15]` | the cell at position + facing (`603b-6054`) |
| `DungeonFlags.Behind` | `[16]` | the cell at position - facing (`6057-6074`) |
| the frame | CGA rows 0 to 159 | cleared, then drawn (only when lit) |

`[14]`, `[15]` and `[16]` are the whole cell bytes, read with `68c0` and the coordinates unmasked (a byte add or subtract). In the dungeon `6000` is their only writer (the overworld
writes them at `5b74-5b80`, `5c4c-5c58`). The engine's readers: `D` tests `[14] and 0x20` (`3370`), `K` tests `[14] and 0x10` (`3812`), the forward step refuses when
`[15] and 0xf` is non-zero or `[15] = 0x80` exactly (`286d-2889`), the step back when `[16] and 0x8f` is non-zero (`2983-2988`). `DungeonFlags` has `ForwardBlocked`, `BackwardBlocked`,
`HereHasLadderUp` and `HereHasLadderDown` for these. Side effects of the original that the port does not reproduce: the scratch bytes `[479-484]`, `[487-48a]` and `[4]`, `[5]` (the last
sprite block) are left changed; nothing is known to read them afterwards (see [Unverified](#unverified)).

## The cell byte (rules decoded from `6144`)

The high nibble is terrain, the low nibble the monster number (`and 7` for the picture). Terrain bits are read by the renderer as follows (`DungeonCell`):

| Cell (high nibble) | Seen as the centre cell at depth d | Seen as a left or right cell |
|---|---|---|
| bit 7 clear | an open cell: bit 5 draws a floor hatch (`6594`, **ladder down**, `D`), then bit 4 draws a ceiling hatch (`660c`, **ladder up**, `K`) or, if bit 4 is clear and bit 6 is set, a floor marker (`66cb`) | an open recess (`6291`, `6304`) |
| bit 7 set, bit 6 clear | a wall: its near plane is drawn (`6425`), the view stops | a wall (`6377`, `63ce`) |
| bit 7 and 6 set, bit 5 clear | a door: `648d` is drawn on the near plane; the view goes on **only if d = 0** (the player stands in the door cell), otherwise it stops | a wall plus a door on it (`64e2`, `653f`) |
| bits 7, 6 and 5 set | a **hidden door**: drawn exactly as a wall | a wall only |

The monster number of the centre cell is sampled for each depth (`6109`: `and 7`).

## Sight line (`6078`)

For depth i = 0 to 7 (0 is the player's own cell) three cells are read: ahead `(x + i fx, y + i fy)`, left `(x + fy + i fx, y - fx + i fy)` and right `(x - fy + i fx, y + fx + i fy)`.
Each sample position is masked with `0x3f` and then the step is added, in bytes; the cell is read with `68c0`; left, ahead and right keep the high nibble (`DS:048f`, `0497`, `049f`) and the
ahead cell's `and 7` goes to `DS:04af`. `68c0` is `level * 256 + low byte of (y * 16 + x + bit 4 of y)` (the fourth doubling's carry is added into the sum, `68d1-68d9`), so x or y above 15
alias other cells of the level; reads never leave the 256-byte page.

## Drawing (`6144`)

The playfield is cleared (`4b4e`: 0x1900 bytes of each CGA bank, rows 0 to 159; the text rows below stay). The viewport origin is (16, 16) (`DS:04bf`, `04c1`, constant). `6425` first draws plane 0 once (`614c`); the loop then jumps back to `614f`, after that call, so an open depth draws no plane of its own. Depth d = 0 to 6: the centre cell decides as in the table (a wall or a door draws its own plane d with `6425`, `615f`); then the left cell (wall: `6377` slant lines, plus `64e2` for a door; open: `6291` recess) and the
right cell likewise. The view ends at a wall or at the end of depth 6. The planes are 8-bit coordinates from the tables below; plane 0 is the whole 256 x 128 view, plane 1 is x 0x40-0xbf, y 0x20-0x5f,
plane 2 x 0x60-0x9f, y 0x30-0x4f and so on, converging on (0x80, 0x40).

Tables (`CS:620d-6290`, 0x84 bytes, `t_patterns_620d`, ported as `DungeonPatterns.Table`; the meaning of the first four is established by `6425`, the others are named by address): `Left` 620d (10), `Right`
6217 (10), `Top` 6221 (8), `Bottom` 6229 (8), then twelve 8-byte tables `6231` to `6289` used by the door, ladder and marker shapes. Reads are `[DI + base]` with DI the depth, so `Top + 1 + 7` is
the first byte of `Bottom`; the contiguous table is kept because the original reads it that way.

The line routine `67b3` takes the end points `[479]`, `[47a]` to `[47b]`, `[47c]`: zero length draws nothing; the start point is not plotted, the end point is; X-major when |dx| >= |dy|, else Y-major; the
error starts at half the length; the error sum is a byte; the routine leaves `[479]`, `[47a]` at the last point, which the shape routines rely on to chain lines. A pixel is plotted by `4b76`: colour 3 ORed in.

## Monsters (`68ed`)

Only the **nearest** monster is drawn: from depth 1 to the last depth the walls reached, the first depth with a non-zero monster number draws one sprite and the routine returns. At depth 1 the stream
is `MONSTERS[kind * 0x100]`; at depth 2 to 7 it is `MONSTERS[0x80, 0xc0, 0xe0, 0xf0, 0xf8, 0xfc]` for any kind (`CS:697e`; the kind is ignored). A stream is pairs of bytes ending at an x of 0: the first
is the block column x, the second holds the block row in bits 0-4 and the colour index in bits 5-7. `68a3` draws a block with `4be0`: byte column `x + 4`, pixel rows `row * 4 + 16` to `+3`, the
byte `CS:48d4[colour]` = `ff 11 88 cc 33 00 00 00` stored in all four rows (so colour 0 is solid colour 3, 1 to 4 are stipples, 5 to 7 clear the block).

## Port decisions and refused reads (see [bugs and differences](../bugs_and_differences.md), D26 to D28)

- A level of 16 or more would read the buffers behind the map (`68c0`); refused (`ArgumentOutOfRangeException`, a programmer error: the engine keeps the level in 0 to 15).
- A sprite stream without a terminator would run on past `DS:30ff` into other buffers; the port stops at the end of the 0x800-byte file.
- A sprite block whose byte column `x + 4` is 80 or more (x of 76 or more) would write into the next row or past video memory (`4be0`). **Refused (owner decision 2026-12-21, option B, D28):** `CgaVideo.FillBlock` throws `ArgumentOutOfRangeException`; the renderer skips the block and goes on with the stream. Checked on the installed `MONSTERS` (read only): the largest x of all seven kind streams and the six far streams is 45 (column 49), so nothing a real file draws is changed. Rows never exceed 143.

## Unverified

- Names of the door, ladder and marker shapes are from their geometry (what the lines look like in the tables), not from game text; they are not verified against a DOS screenshot.
- Whether any later code reads the scratch bytes `[4]`, `[5]` or `[482]` left by the renderer is not checked.
- The pixel output is tested against figures derived by hand from the tables and the line algorithm, not against a DOS capture (no DOSBox run).
- `MONSTERS` page 0 below `0x80` and the use of kind 0 are not known.
- The installed `MONSTERS` file is 0x880 (2176) bytes but the game reads only the first 0x800 (`MOV CX,0x800` at `07f3`, `07fc`), so the renderer never sees the last 0x80 bytes; what they hold is not known and the port does not use them (the host passes the first 0x800 bytes).
