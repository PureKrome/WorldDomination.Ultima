# ULTIMAII.EXE: the PLAYER record and game state

Status: **U2-A slice 2, verified against a real save (slice 2b)**. Decodes the 0x100-byte `PLAYER` record and the game-state variables of
[ULTIMAII.EXE](ULTIMAII.EXE.md). Everything comes from the local Ghidra export (`listing.asm`, `outside-functions.asm`) plus the
inline text and the string table read from the EXE, and was then checked field by field against one real `PLAYER` file written by the
game (see [Verification against a real save](#verification-against-a-real-save)); nothing is ported yet. Code addresses are `1000:xxxx`; variables are `DS:xxxx` with
`DS` = `1741` (written `[xx]` below, a byte unless said otherwise). Names for the routines used here are in
[symbols/ULTIMAII.EXE.csv](../symbols/ULTIMAII.EXE.csv) (the `slice 2` block).

**Confidence column:** *confirmed* = read and write sites agree and a printed text or a bounded table names the field;
*inferred* = behaviour is clear but the name is my reading; *unknown* = referenced but the purpose is not established (listed so the
port keeps the byte). Slice 2b added a second check against a real save written by the game: **confirmed (save)** = the code agrees and a
non-zero byte of the real file is consistent with it; **confirmed (code)** = the code agrees but the real file holds 0 there, so the
save neither supports nor contradicts it. The real save is not committed and none of its values are quoted here.

## Record layout

`PLAYER` is read to and written from `DS:0x36`, `0x100` bytes (`079f`, `5444` read; `2356`, `247d`, `38a2`, `59ff` write; `CX=0x100`).
The offset column is the **file offset** (`DS` address minus `0x36`). The record is one block, so every byte in `0x00-0xff` is
saved, including the ones the code uses only as scratch. The file on disk is **0x180 bytes**; the last 0x80 are not part of the record
(see [File size](#file-size-0x180-on-disk-0x100-in-memory)).

| File offset | `DS` | Size | Field | Evidence | Confidence |
|---|---|---|---|---|---|
| `0x00`-`0x0b` | `0x36`-`0x41` | 12 + NUL | Name, ASCII, NUL-terminated, at most 12 characters (input loop ends at `DI=0xc`; the field is cleared first) | `5995`-`59b7`; `print_player_name` (`507a`) prints until NUL; `[0x36]==0` means no character (`07aa`, `544f`) | confirmed (save) |
| `0x0c`-`0x0f` | `0x42`-`0x45` | 4 | Never referenced | no read or write found | unknown |
| `0x10` | `0x46` | 1 | Sex: ASCII `'M'` (`0x4d`) or `'F'` (`0x46`); anything else prints the female text | `5751`, `5754`, `505f` (`MALE`/`FEMALE`) | confirmed (save) |
| `0x11` | `0x47` | 1 | Class: 0 FIGHTER, 1 CLERIC, 2 WIZARD, 3 THIEF (name = string `[47]+0x48`); also picks the avatar tile `0x78 + 2*class` at `0810` | `5894`-`5959` (stored as the typed `'1'`-`'4'`, then `5959` writes the 0-3 value), `45b1`, `080d`-`0815` | confirmed (save) |
| `0x12` | `0x48` | 1 | Race: 0 HUMAN, 1 ELF, 2 DWARF, 3 HOBBIT (name = string `[48]+0x44`) | `57bf`, `587a`-`587f` (`'1'`-`'4'` minus `0x31`), `45a3` | confirmed (save) |
| `0x13` | `0x49` | 1 | **Era number** used as the first digit of the `MAPX##`, `MONX##`, `TLKX##` names; a new character starts at 2. The era gate only produces 0-4 (`26b7`-`26c6`; the gate table at `CS:0x2798` has 5 eras x 4 positions x (x, y) = 40 bytes); `71f1`-`7200` forces 4 when returning from orbit; with `[6d]!=0` the value is the destination number and the file family is `G` (`7222`-`723b`) | `2291`, `22d6`, `2306`, `59e8` (`[49]=2`), `7200` (`4`), `723b` | confirmed (save) |
| `0x14` | `0x4a` | 1 | **Map within the era**: 0 = the era's world map; non-zero = a town, castle or dungeon map (≥4 takes a different path at `0876` and `2b9e`). Leaving the 64x64 area of a non-zero map restores the saved position `[5a]`/`[5b]` and sets it to 0 | `0873`-`087a`, `2423`-`244d`, `3866`, `71fb`, `7235`, `0a43`-`0a5f` | confirmed (save); numbering resolved, see [Sub-map numbering](#sub-map-numbering-4a) |
| `0x15` | `0x4b` | 1 BCD | **Strength** (printed with string 62) | `4698`, `5760`, `58a6` | confirmed (save) |
| `0x16` | `0x4c` | 1 BCD | **Agility** (string 63) | `46b7`, `57fb`, `5935` | confirmed (save) |
| `0x17` | `0x4d` | 1 BCD | **Stamina** (string 64) | `46d6`, `56f1` | confirmed (save) |
| `0x18` | `0x4e` | 1 BCD | **Charisma** (string 65) | `46f5`, `5792` | confirmed (save) |
| `0x19` | `0x4f` | 1 BCD | **Wisdom** (string 66) | `4714`, `585e`, `58d8` | confirmed (save) |
| `0x1a` | `0x50` | 1 BCD | **Intelligence** (`INTELL.`, string 67) | `4733`, `57d2`, `5907` | confirmed (save) |
| `0x1b`-`0x1c` | `0x51`-`0x52` | 2 BCD, big-endian | **Hit points** (`H.P.=`), high byte first. A new character has `[51]=4` (`04xx`; the low byte keeps its loaded value, 0 in an empty record). Damage subtracts with `DAS`; a borrow out of `[51]` ends in `0c62` (death) | `0be8`-`0bfd`, `0c0d`-`0c17`, `24a1`, `5113`, `59ed` | confirmed (save) |
| `0x1d`-`0x1f` | `0x53`-`0x55` | 3 BCD, big-endian | **Food** (`FOOD=`). Only the first two bytes are printed; the third byte is a finer step: each turn subtracts `0x0a` from `[55]` with borrow into `[54]`, `[53]`; at 12db the amount in `AL` is subtracted; a borrow out of `[53]` is death. A new character has `04 00 00` (`[53]=4`) | `090c`-`0933`, `12db`-`1304`, `513e`, `59f0` | confirmed (save); the third byte's meaning (a finer step, never printed) is inferred from the code, and the real file holds a valid non-zero BCD there |
| `0x20`-`0x21` | `0x56`-`0x57` | 2 BCD, big-endian | **Experience** (`EXP.=`). The status screen (`458d`) prints the high byte `[56]` after `A LEVEL`, so the displayed level is the hundreds of experience, not a separate field | `2def`-`2e00`, `4590`, `5167` | confirmed (code; level = `[56]` as printed, not derived from a formula) |
| `0x22`-`0x23` | `0x58`-`0x59` | 2 BCD, big-endian | **Gold** (`GOLD=`); a new character has `0400` (`[58]=4`) | `2dc2`-`2dd3`, `3732`, `5188`, `59f3` | confirmed (save) |
| `0x24` | `0x5a` | 1 | **Saved position x** on the current map (0-63). Copied from the runtime `[0]` at save; loaded into `[0]` when a map starts. A new character starts at `0x14` (20) | `2323`, `26ab`, `0826`, `59de` | confirmed (save; binary, not BCD) |
| `0x25` | `0x5b` | 1 | **Saved position y** (0-63); new character `0x14` | `2329`, `26b1`, `082c`, `59e3` | confirmed (save; binary, not BCD) |
| `0x26` | `0x5c` | 1 | Never referenced | | unknown |
| `0x27` | `0x5d` | 1 | **Last key read** by the main command loop (`0936` stores every key that `get_key` reports as ready; `0939`-`093c` tests it for `0x20` = `PASS`). It is saved but is only scratch. After `Q` (`3dc7`, the only command that saves from the world map) it holds the `Q` key code | `0936`, `0939`-`093c`, `3dc7` | confirmed (save) |
| `0x28`-`0x29` | `0x5e`-`0x5f` | 2 | Never referenced | | unknown |
| `0x2a` | `0x60` | 1 | **Monster-spawn kind counter**. `0c9c` (`spawn_monster`) picks a free monster slot (`[DI+0x197]==0`), places it at a random (x, y) on the map, then `INC`s `[60]` (`0cfa`) and branches on the lowest set bit of the new value to one of up to 8 kinds (`0d44`, `0d64`, `0d84`, `0da4`, `0dd4`, `0dcb`-`0dd1`; each wants a particular terrain value in the slot's `0x1b7` byte and stamps a monster tile and a value into `0x177`). When the terrain does not fit, `0dc4` `DEC`s it back. A new character starts at 0 | `0c9c`, `0cfa`-`0d41`, `0d44`-`0dd4`, `0dc4` | confirmed (save; the name is inferred) |
| `0x2b` | `0x61` | 1 | **Readied weapon**, index 0-9 (string `[61]+0x13`: 0 HANDS ... 9 QUICK SWORD); set by the ready command at `3f1f` | `45d1`, `3f1f`, `2bfb`, `2e9f` | confirmed (code) |
| `0x2c` | `0x62` | 1 | **Worn armour**, index 0-6 (string `[62]+0x1d`: 0 SKIN ... 6 POWER); `[62]` is also compared with `AND 7` at `0b73` and `135e` (hit test) and set by `44ce` | `4617`, `44ce`, `0b73`, `135e` | confirmed (code) |
| `0x2d` | `0x63` | 1 | **Readied spell**, index 0-9 (string `[63]+0x24`: 0 NONE, 1 LIGHT ... 9 KILL); set by `M` (`3bac`) and read by `cmd_C` at `3154`-`31e3` | `3bac`, `3bc2`, `4657` | confirmed (code) |
| `0x2e` | `0x64` | 1 BCD | **Torches** (`TORCHES-`) | `45f5`, `2d4d`, `37c9`-`37d1` | confirmed (code) |
| `0x2f` | `0x65` | 1 BCD | **Keys** (`KEYS-`) | `4638`, `2cd9`, `4367` | confirmed (code) |
| `0x30` | `0x66` | 1 BCD | **Tools** (`TOOLS-`) | `4679`, `2904`, `2cf7` | confirmed (code) |
| `0x31`-`0x32` | `0x67`-`0x68` | 2 | Never referenced | | unknown |
| `0x33` | `0x69` | 1 | **Parked-rocket flag**: set to 1 by `L` (`3955`-`3957`) when the rocket is launched from the world map of Earth (`[6d]==0` and `[4a]==0`), together with the launch position in `[6a]`,`[6b]` and an immediate save (`395a`); cleared at `39e0` when the player lands back on Earth. While set, map byte `0x50` (twice the rocket avatar value `0x28`, see `[13]`) is stamped at `[6a]`,`[6b]` every time a map loads (`0832`-`084a`, `2453`-`246f`, `3878`-`3894`) | `0832`, `3955`-`395a`, `39e0`, `39f4` | confirmed (code) |
| `0x34`-`0x35` | `0x6a`-`0x6b` | 2 | **Parked-rocket x, y** (binary map coordinates) | `0839`-`0842`, `394c`, `3952` | confirmed (code) |
| `0x36` | `0x6c` | 1 | Quest flag: set to 1 by `T` talk (`4243`, inside `cmd_T`; `U` starts at `42f1`) only when `[6d]==9` (the ninth destination) **and** `[4a]==3` (a castle) **and** the object byte at `[DI+0x1d7]` is `0x81` (`422b`-`423f`); read at `3d17` (the `EARN THE RING` check: with the flag clear the player is told `EARN THE RING!`, with it set `THE RING IS YOURS!`) | `3d17`, `422b`-`4243` | confirmed (code); the quest name is the text's |
| `0x37` | `0x6d` | 1 | **Destination number**, 0 = `EARTH`. Chosen on the orbit screen (`70b3`: the index 0-9 of the entry of the 10 x 3-byte table at `CS:0x7012`/`0x701c`/`0x7026` that equals the three flight-position bytes `[4ca]`-`[4cc]` (how those are produced was not traced); `70ab` stores `0xa` when nothing matches = `YOU ARE IN DEEP SPACE`). Copied to `[49]` at `723b` for the `G` file family (`MAPG##`, `MONG##`, `TLKG##`, letter patched by `720b`). Every writer of `PLAYER` is skipped while it is non-zero (`22fd`, `2453`, `3878`), so **a non-zero value is never saved**; `Q` refuses with `ONLY ON EARTH!` (`3dfa`) | `22fd`, `2453`, `3878`, `3dfa`, `70b3`, `7235`-`723b` | confirmed (code) |
| `0x38` | `0x6e` | 1 | Position index of the **moving era gate**: `0, 2, 4, 6` (advanced by 2 and masked with 7 at `2749`-`2756`). `/2` is also the destination era after stepping on it (`26b7`-`26c6`: if it is `>=` the current era `[49]` it is incremented, so the gate never leads to the current era) | `26b7`-`26c6`, `2749`-`2756`, `26d6` | confirmed (code) |
| `0x39` | `0x6f` | 1 | Turns until the gate moves: decremented by `26f9` once per turn on the world map (`[4a]==0`, `[6d]==0`, called from `0c30`); the gate moves when it reaches 0 and the counter is reloaded with 8 (`2744`-`2746`). A fresh record holds 0, which wraps to `0xff` on the first decrement, so the first move comes after 255 turns | `0c30`, `2701`-`2708`, `2744`-`2746` | confirmed (save) |
| `0x3a` | `0x70` | 1 | Tile that was under the gate before it was stamped with `0xc0` (restored when it moves, `2731`-`273e`, `277b`) | `268c`, `273b`, `277b` | confirmed (code) |
| `0x3b`-`0x3d` | `0x71`-`0x73` | 3 | Never referenced | | unknown |
| `0x3e`-`0x3f` | `0x74`-`0x75` | word, LE | **Game speed**. `reset_timer` (`06ac`) sets `0x00ff` when the loaded value is 0 (`07e6`); Ctrl-Left/Ctrl-Right (`AX=0x7300` / `0x7400`, `4f8e`-`4fb0`) add or subtract `0x200`, limited to `[554]`..`0x3a00`; `06ed` rebuilds the delay table at `[580]` from it | `06ac`, `06ed`-`0710`, `07e6`, `4f8e`-`4fb3` | confirmed (save; the real file holds the reset value, little-endian) |
| `0x40` | `0x76` | 1 | Weapon slot 0 (HANDS) count: not counted or printed (the status loop starts at 1) | `4755` | confirmed (code) |
| `0x41`-`0x49` | `0x77`-`0x7f` | 9 x 1 BCD | **Weapons owned**, index 1-9: DAGGER, MACE, AXE, BOW, SWORD, GREAT SWORD, LIGHT SWORD, PHASER, QUICK SWORD (string `0x13+n`). Found weapons add 1 with `DAA` (`3d5d`); the quest sets slot 9 to 1 (`3d0a`, `ENILNO IS YOURS!`) | `4755`-`4791`, `3d52`-`3d64`, `3d0a` | confirmed (save) |
| `0x4a`-`0x5f` | `0x80`-`0x95` | 22 | Never referenced (the arrays are spaced `0x20` apart, so only the first 10 bytes of each hold data) | | unknown |
| `0x60` | `0x96` | 1 | Armour slot 0 (SKIN): not counted (loop starts at 1) | `47b4` | confirmed (code) |
| `0x61`-`0x66` | `0x97`-`0x9c` | 6 x 1 BCD | **Armour owned**, index 1-6: CLOTH, LEATHER, CHAIN, PLATE, REFLECT, POWER (string `0x1d+n`) | `47a5`-`47e9` | confirmed (code) |
| `0x67`-`0x7f` | `0x9d`-`0xb5` | 25 | Never referenced | | unknown |
| `0x80` | `0xb6` | 1 | Spell slot 0 (NONE) | `4806` | confirmed (code) |
| `0x81`-`0x89` | `0xb7`-`0xbf` | 9 x 1 BCD | **Spell charges**, index 1-9: LIGHT, DOWN LADDER, UP LADDER, PASSWALL, SURFACE, PRAYER, MAGIC MISSILE, BLINK, KILL (string `0x24+n`) | `47f7`-`4842` | confirmed (code) |
| `0x8a`-`0x9f` | `0xc0`-`0xd5` | 22 | Never referenced | | unknown |
| `0xa0`-`0xaf` | `0xd6`-`0xe5` | 16 x 1 | **Items**, index 0-15: RING, WAND, STAFF, BOOTS, CLOAK, HELM, GEM, ANKH, RED GEM, SKULL KEY, GREEN GEM, BRASS BUTTON, BLUE TASSLE, STRANGE COIN, GREEN IDOL, TRI-LITHIUM (string `0x2e+n`). Shown as a count (`[DI+0xd6]`); `[d6]` (RING) is set to 1 at `3d4c`; `[e3]` (STRANGE COIN) is used up by `N` (`NEGATE TIME`, `3bdd`-`3c0d`); `[e5]` (TRI-LITHIUM) gates the rocket launch (`38e4`) | `4864`-`48a5`, `3bdd`, `38e4` | confirmed (code) |
| `0xb0`-`0xff` | `0xe6`-`0x135` | 80 | Never referenced by any literal or indexed address in the export | | unknown (keep as padding) |

Strings quoted above are entries of the **table at `CS:0x4c60`** (1-based, zero-terminated; `508c` prints entry `AL`): 1-18 terrain
and place texts (`IN THE WATER.` ... `ON COBBLE.`), 19-28 weapons (`HANDS` ... `QUICK SWORD`), 29-35 armour (`SKIN` ... `POWER`), 36-45
spells (`NONE`, `LIGHT` ... `KILL`), 46-61 items (`RING` ... `TRI-LITHIUM`), 62-67 the six attributes, 68-71 races, 72-75 classes.

### BCD

Every counter is **packed BCD**, high digit in bits 7-4. They are printed two digits at a time by `53b5` (`print_bcd_byte`;
`51a5` prints a byte then `DI`) and changed with `DAA`/`DAS` (for example `0bf0`, `2dc9`). A byte above `0x99` or with a digit above 9 is
not valid. The port should keep them as BCD or convert on load and save; numbers above 99 per byte are held as several bytes
(HP, EXP, GOLD: 4 digits; FOOD: 6 digits, 4 shown).

### New character

`5744`-`59ff` (the `PLAYER GENERATION :` screen) builds a record in the buffer and writes it:

1. Sex `M` or `F` (`574e`-`5785`): male adds 5 to Strength, female adds `0x10` (10) to Charisma.
2. Six attributes, each read as two decimal digits by `51b0` and checked by `5a66` against a pool that starts at `[29]=0x90` (90
   points) and shrinks by each value; a value below 10 or above the pool is refused. Order: Strength, Agility, Stamina, Charisma,
   Wisdom, Intelligence (`56be`-`573c`).
3. Race `1`-`4`: HUMAN +5 Intelligence, ELF +5 Agility, DWARF +5 Strength, HOBBIT +10 Wisdom (`57cf`, `57fb`, `5829`, `585b`).
4. Class `1`-`4`: FIGHTER +15 Strength, CLERIC +10 Wisdom, WIZARD +10 Intelligence, THIEF +10 Agility (`58a6`, `58d5`, `5904`, `5935`).
5. Fixed values (`59dc`-`59f3`): position `[5a]=[5b]=0x14`, `[49]=2`, `[51]=[53]=[58]=4` (HP 0400, FOOD 0400, GOLD 0400).
6. The 0x100 bytes are written with `AH=0x28`.

Name entry (`595c`-`59bc`): up to 12 characters, backspace (`0x08`) handled, `Enter` ends it.

## Death

`0c62` (`player_dies`) zeroes `[51]`-`[59]` (HP, FOOD, EXP, GOLD), prints the name and ` IS DEAD!` (`0c82`-`0c8c`); the code after
the message appears to be a `JMP` to itself (`0c9a`, bytes `EB FE`), so the game waits for a reset. It is reached by 11 jumps in the listing: from hit-point underflow (`0c00`, `0c1a`, `24ae`),
food underflow (`1304`, inside `consume_food` `12db`) and a rocket landing on the wrong tile (`39d4`); the other sites (`0fc9`, `13a4`, `140d`, `228d`, `251d`, `28e3`)
are plain `JMP`s whose triggers are not traced yet. Nothing writes the cleared record to disk on that path.

## Game state outside the record

Variables below `DS:0x36` and after the record are **runtime only** (not saved). Everything here is *inferred* from read/write
patterns unless stated; the purpose of each is given by the caller named.

| `DS` | Size | Name (suggested) | Role | Evidence |
|---|---|---|---|---|
| `[0]`, `[1]` | byte | `player_x`, `player_y` | Position on the current 64x64 map (0-63). North: `[1]--`, South `[1]++`, West `[0]--`, East `[0]++`; masked with `0x3f` at `2664`; saved to `[5a]`/`[5b]` | `0955`-`09df`, `2664`-`2671`, `26a8`-`26b1` |
| `[2]`, `[3]` | byte | | Added into positions at `288f`-`29af` and `2e1e`-`2e29`; purpose unknown | `288f`-`29af` |
| `[4]`, `[5]`, `[7]` | byte | | Rendering working values of the map redraw `5ab1`-`5c3f` | `5ad3`-`5c3f` |
| `[6]` | word | `tile_ptr` | Pointer into the map buffer set by `50b3` (`[472] + [24]*64 + [23]`) | `50b3`-`50ca` |
| `[8]` | word | | Pointer used by the monster-move code (`1257`-`1525`, `146d`) | `1257`, `146d` |
| `[12]` | byte | | `0xff` or `4`: a mode flag set around map (re)loads (`0869`, `0c21`-`0c2d`); the redraw `5ab1` tests it for `0xff` | `0869`, `5ab1` |
| `[13]` | byte | `avatar_tile` | The tile the player is drawn as and the vehicle: starts as `0x78 + 2*class` (`0810`); `0x26` is the plane, `0x28` the rocket (`L` command, `38b0`-`38bd`) | `080d`-`0815`, `38b0`-`38bf` |
| `[14]` | byte | | Set by `5ab1` from the cell copy `[2df]` (`5b71`-`5b74`); compared with 6 at `0b96` and tested by several commands (`2fad`, `3370`); purpose unknown | `0b8e`, `5b74` |
| `[15]`-`[18]` | byte | | Tile bytes of the four neighbours read by `5ab1`: N `[15]`, S `[16]`, E `[17]`, W `[18]`; each is passed to `2423` before a step is accepted | `5b7a`-`5b8c`, `0962`-`09d5` |
| `[19]`, `[1a]` | byte | `delta_x`, `delta_y` | Player minus monster x, y (`monster_offset`, `4f36`) | `4f36`-`4f49` |
| `[1f]`-`[22]`, `[25]`, `[27]`-`[2a]` | byte | | Loop counters and temporaries (`[1f]` is the index saved by the status loops; `[27]` the high digit of `51b0`; `[29]` the pool in character creation and the tile in `2423`) | various |
| `[23]`, `[24]` | byte | `query_x`, `query_y` | Coordinates handed to `50b3`, which leaves the tile byte in `AL` | `50b3` |
| `[26]` | byte | | Toggle: XOR `0xff` after a successful step, cleared by any other command (`09e9`, `09f7`) | `09e9`, `09f7` |
| `[2b]` | word | | Pointer into the inline text being printed (`4fdf`) | `4fe3`-`4ff0` |
| `[2e]`, `[2f]`, `[31]` | byte | | Cursor column, row and line width (see the exe doc) | |
| `[49]`-`[70]` | | | In the record (above) | |
| `[137]`-`[236]` | 8 x 32 | `monster arrays` | Loaded from `MONX##` (0x100 bytes): 32 slots; `[DI+0x137]` x and `[DI+0x157]` y are confirmed (`4f15`, `4f27`); `0x177`, `0x197`, `0x1b7`, `0x1d7`, `0x1f7`, `0x217` are the other six per-slot bytes (`0x1d7` is the object byte tested at `4239`; `0x1f7`/`0x217` change with a pair at `10b2`/`10c7`) | monster slice |
| `[23e]` | byte | `text_colour` | Colour attribute; `0x0f` white by default (data), `0x02` or `0x70` set by `53df` | `53d9`, `53df` |
| `[23f]`-`[244]` | 6 bytes | `random_state` | Seeded from the BIOS tick at `0112`-`0125`; `5217` (`random_byte`) first computes `[240]+[243]+[244]+1` (carry in), stores it in `[23f]`, then moves every byte up one address (`[23f]`->`[240]`, ..., `[243]`->`[244]`; the old `[244]` is dropped) and returns `[23f]` in `AL` | `0116`-`012c`, `5217`-`523b` |
| `[245]`... | | FCB | The FCB used by `52ca` (see the exe doc) | |
| `[26a]` | byte | `negate_time_timer` | Set to 20 by `N` (`3c26`-`3c28`), decremented once per turn at `0c54`-`0c5b` | `3c26`, `0c54` |
| `[26b]`, `[26c]`, `[26d]` | byte | | Three more countdown timers decremented at `0c33`-`0c50`; `[26c]` blocks attacks with `PARALIZED!` (`2ba6`) | `0c33`-`0c50`, `2ba6` |
| `[26e]`-`[271]` | byte | `key_north`...`key_west` | Initial data `0e 19 05 17`: the codes the direction check compares with: N `[26e]`, S `[26f]`, E `[270]`, W `[271]`. The key reader maps the arrow scan codes `48 50 4d 4b` to those codes with the table at `CS:0x4f09` | `094f`-`09c7`, `4fbb`-`4fcc` |
| `[472]`, `[474]`, `[476]` | word | `map_buffer`, `monster_buffer`, `talk_buffer` | Data: `0x1800`, `0x2900`, `0x2800`. The map is 64 x 64 bytes (`row << 6`); `[474]` receives `MONSTERS` (0x800), `[476]` `TLKX##` | `50b3`, `07f3`-`07fc`, `22f1` |
| `[479]`-`[484]`, `[487]`-`[489]` | byte | | Working values of the screen-scaling and tile-drawing code (`2b67`, `4b79`-`4bf5`, `6004`-`6869`); outside this slice | |
| `[4bf]`, `[4c1]` | word | | Added to the screen row/column offsets in `4b7c`-`4bf5` (data `0x0010` = 16 each, read from the load module) | `4b7c`, `4bb0` |
| `[4c3]`-`[4cc]` | byte | | Working values of the picture-loading code (`6b4b`-`6fcd`) | |
| `[54d]` | byte | `sound_off` | Toggled by Ctrl-S (`AL=0x13`, `4f77`-`4f7b`); tested before every beep (`5c95`, `5cc5`, `5d0d`, `5da9`) | `4f7b`, `5c95` |
| `[554]` | word | `speed_min` | Lower bound of the game speed word (data `0x068a`) | `06f3`, `4f94` |
| `[558]`, `[580]` | words | | Source table and derived delay table for speed (`06ed`, `0711`) | `06ed`-`0711` |

Transient fields of the record that the code writes before saving (`[5a]`, `[5b]`) are the only coordinates that persist: the runtime
`[0]`/`[1]` come from them at map entry. Data bytes of the data segment past `[4cc]` (tables near `0x4d0`-`0x7d0`) are not part of the state
and are not decoded here.

## File size: 0x180 on disk, 0x100 in memory

The real `PLAYER` is 0x180 (384) bytes; the record is the first 0x100. Evidence from the file-load code (`file_io_fcb_inline`, `52ca`):

- **Open, not create.** Every call opens the file with `INT 21h AH=0Fh` (`5311`-`5315`); a non-zero result prints `WRONG DISK` (inline text at `531b`), waits for `ESC` and retries (`5339`-`5341`). The game never creates `PLAYER`, so the file must already exist with its original length.
- **Byte-granular access.** The FCB (`DS:0x245`) is zeroed first (`52e4`-`52ed`, `0x25` bytes, so the current block and the random-record field `0x266`-`0x269` are 0), the record size word at `0x253` is set to **1** (`5364`) and `AH` is `0x27` (random block read) or `0x28` (random block write) with `CX = 0x100` and the DTA set to `DS:0x36` (`5348`-`5358`). That reads or writes exactly bytes `0x00`-`0xff` of the file and nothing else; the call then closes the file (`5375`-`5377`). All six `PLAYER` call sites load `CX=0x100` (`0796`, `543d`, `2340` (shared with the `MONX##` write), `2474`, `389f`, `59f8`).
- **The extra 0x80 bytes** are the tail of the file as shipped. The first of them (file offset `0x100`) is the DOS end-of-file marker `0x1a` and the rest are 0. They are never read into memory and never written by the game: the real file was rewritten by a `Q` save (all three of `PLAYER`, `MAPX20` and `MONX20` carry the same modification second, as one call of `22fd` writes them in a row) and the marker and padding are intact. They land nowhere in the data segment.
- The other files show the same pattern: `MAPX##` is 4,224 = 0x1000 + 0x80 and `MONX##` / `TLKX##` are 384 = 0x100 + 0x80; each is the used length plus one 128-byte record that starts with `0x1a`. This is padding added by whatever produced the distribution, **not** something the game's FCB calls do (an earlier revision of this slice and of [ULTIMAII.EXE.md](ULTIMAII.EXE.md) attributed it to FCB record rounding; with record size 1 the FCB calls cannot grow or round a file). Why the shipped files carry it is not established and does not matter for the port.
- A write of 0x100 bytes into a file shorter than 0x100 would extend it. The port must read the first 0x100 bytes, keep the tail (if any) and write back exactly 0x100 bytes at offset 0, or write a new 0x100 + 0x80 file with the same marker if it ever creates one.

## Sub-map numbering (`[4a]`)

`E` (`cmd_E_enter`, `3389`) looks at the terrain byte under the player `[14]` (the cell copy set by the redraw `5ab1`) shifted right by one, compares it with 5, 6, 7, 8, 9, 10 (`33c4`-`33fb`) and jumps to a block that prints the inline text shown and sets `[4a]` (the second digit of `MAPX##`/`MONX##`/`TLKX##`). The inline text after each call was read from the EXE:

| `[4a]` | Entered by (`[14] >> 1`) | Inline text | Set at | Position on entry | Other evidence |
|---|---|---|---|---|---|
| 0 | n/a | n/a | `3866`, `244d`, `71fb`, `7235` | restored from `[5a]`/`[5b]` | the era's world map; `Q` needs it (`3ddd`) |
| 1 | 5 | `-VILLAGE` | `3436` | (31, 62) | `[12]=4` after entry |
| 2 | 6 | `-TOWN` | `346b` | (31, 62) | same |
| 3 | 8 | `-CASTLE` | `34db` | (31, 62) | `T` (talk) sets `[6c]` only here (`4235`) |
| 4 | 7 | `-TOWER` | `34ac` | (5, 5) with `[25]` = level 0 | `D` descends here and in 5 (`3358`-`3361`); `[4a]>=4` takes the dungeon path in `A`, `G`, `0876` |
| 5 | 9 | `-DUNGEON` | `351c` | (5, 5) with `[25]` = level 0 | as 4 |
| (none) | 10 | `-THE SIGN READS:` + the era text | n/a | stays on the world map | prints text only |

So the numbering is **1 village, 2 town, 3 castle, 4 tower, 5 dungeon** (note that `[14] >> 1` is 7 for a tower and 8 for a castle, the reverse of the order of the `[4a]` values). In towers and dungeons `[25]` is the level number (not saved) and `[0]`/`[1]` start at 5, 5; all other maps start at 31, 62 (x, y). The exit rule for `[4a] != 0` (leaving the 64 x 64 area, `2423`-`244d`) restores the saved world position and sets `[4a]` to 0; it writes only `PLAYER` (`2474`-`247d`), never the town map back. No code sets `[4a]` above 5 (the writers are the rows above).

## Verification against a real save

One `PLAYER` file written by the game in the owner's Steam installation was read in place (read-only; no copy was committed, no dump or value is recorded here). Findings that need no raw values:

- **Attribute cross-check (6 BCD bytes, class, race and sex).** The six attributes minus the bonuses that the code adds for the recorded sex, race and class (`574e`-`5785`, `57cf`-`585b`, `58a6`-`5935`) sum to exactly the 90-point pool the creation screen starts from (`[29]=0x90`, `5a66`). This validates, in one test: BCD encoding, the order Strength, Agility, Stamina, Charisma, Wisdom, Intelligence, the sex byte as ASCII, and the class (0-3) and race (0-3) numbering of the table above.
- **Era and map.** `[49]` and `[4a]` select an existing `MAPX##` pair in the same directory, and `[4a]` is 0, as `Q` demands (`3ddd`).
- **Name.** ASCII, upper case, NUL padded with the 4 bytes at `0x0c`-`0x0f` empty.
- **Hit points and gold** are high byte first (the new-character writes set the first byte of each pair, `59ed`/`59f3`).
- **Position** bytes are binary: one of the two is not a valid BCD byte but both are within 0-63.
- **Game speed** is the little-endian word equal to the reset value `0x00ff` (`07e6`).
- **Weapons owned** are non-zero for two slots inside the 1-9 range; the unused slot 0 and the other seven are zero. Armour, spells and items (the rest of the inventory) and the 80 bytes at `0xb0`-`0xff` are zero. The save therefore proves the array base `0x40`/`0x41` for weapons only (not armour, spell or item bases, which stay code-only).
- **Unreferenced bytes** (`0x0c`-`0x0f`, `0x26`, `0x28`-`0x29`, `0x31`-`0x32`, `0x3b`-`0x3d`, `0x4a`-`0x5f`, `0x67`-`0x7f`, `0x8a`-`0x9f`, `0xb0`-`0xff`) are all 0 in the real file, which agrees with "never referenced" but cannot prove it.

Per-field verdicts (CONFIRMED / CORRECTED / STILL UNKNOWN). "Save" = a non-zero real byte agrees; "code" = only the code could be checked (the real byte is 0).

| File offset | Field | Verdict | Basis |
|---|---|---|---|
| `0x00`-`0x0b` | Name | CONFIRMED | save + code |
| `0x0c`-`0x0f` | unreferenced | STILL UNKNOWN | zero in the save |
| `0x10` | Sex (ASCII `M`/`F`) | CONFIRMED | save + code |
| `0x11` | Class 0-3 | CONFIRMED | save (attribute cross-check) + code |
| `0x12` | Race 0-3 | CONFIRMED | save (attribute cross-check) + code |
| `0x13` | Era number | CONFIRMED (name narrowed: era, 0-4 from the gate; planet only via `[6d]` and the `G` family) | save + code |
| `0x14` | Map in the era | CONFIRMED; numbering resolved | save + code |
| `0x15`-`0x1a` | Six attributes, BCD | CONFIRMED | save + code |
| `0x1b`-`0x1c` | Hit points, BCD big-endian | CONFIRMED | save + code |
| `0x1d`-`0x1f` | Food, 3 BCD | CONFIRMED; third byte's role still inferred | save + code |
| `0x20`-`0x21` | Experience | CONFIRMED (code); level = `[56]` as printed | code (save holds 0) |
| `0x22`-`0x23` | Gold, BCD big-endian | CONFIRMED | save + code |
| `0x24`, `0x25` | Saved x, y (binary) | CONFIRMED | save + code |
| `0x26` | unreferenced | STILL UNKNOWN | zero in the save |
| `0x27` | Last key read | CORRECTED (was "pass-loop scratch", inferred): it is the last key of the main command loop; `Q` in a `Q` save | save + code |
| `0x28`-`0x29` | unreferenced | STILL UNKNOWN | zero |
| `0x2a` | Monster-spawn kind counter | CORRECTED (was unknown): role found in `0c9c`-`0dd4` | save + code |
| `0x2b`-`0x2d` | Readied weapon, worn armour, readied spell | CONFIRMED (code) | save holds 0 |
| `0x2e`-`0x30` | Torches, keys, tools (BCD) | CONFIRMED (code) | save holds 0 |
| `0x31`-`0x32` | unreferenced | STILL UNKNOWN | zero |
| `0x33` | Parked-rocket flag | CORRECTED (was "vehicle", inferred): set only by the rocket launch, cleared on landing on Earth | code (save holds 0) |
| `0x34`-`0x35` | Parked-rocket x, y | CORRECTED (as above) | code |
| `0x36` | Quest flag | CORRECTED: needs `[6d]==9` as well as `[4a]==3` and object `0x81`; set by `T`, not `U` (see [the talk doc](ULTIMAII-talk.md)) | code (save holds 0) |
| `0x37` | Destination number, 0 = EARTH | CONFIRMED; a non-zero value is never written to disk | code (save holds 0) |
| `0x38` | Era-gate position (0, 2, 4, 6) | CONFIRMED (code); name "gate" inferred from behaviour | code (save holds 0) |
| `0x39` | Turns until the gate moves | CORRECTED (was "countdown of 8"): reload value is 8, but a fresh 0 wraps to 255 first | save + code |
| `0x3a` | Tile under the gate | CONFIRMED (code) | code (save holds 0) |
| `0x3b`-`0x3d` | unreferenced | STILL UNKNOWN | zero |
| `0x3e`-`0x3f` | Game speed word (LE) | CONFIRMED | save + code |
| `0x40` | Weapon slot 0 (HANDS) | CONFIRMED (code) | not counted; zero |
| `0x41`-`0x49` | Weapons owned 1-9 (BCD) | CONFIRMED | save (two non-zero slots) + code |
| `0x4a`-`0x5f` | unreferenced | STILL UNKNOWN | zero |
| `0x60`-`0x66` | Armour slot 0 and owned 1-6 | CONFIRMED (code) | zero |
| `0x67`-`0x7f` | unreferenced | STILL UNKNOWN | zero |
| `0x80`-`0x89` | Spell slot 0 and charges 1-9 | CONFIRMED (code) | zero |
| `0x8a`-`0x9f` | unreferenced | STILL UNKNOWN | zero |
| `0xa0`-`0xaf` | Items 0-15 | CONFIRMED (code) | zero |
| `0xb0`-`0xff` | unreferenced | STILL UNKNOWN (keep as padding) | zero |
| `0x100`-`0x17f` | File tail, not part of the record | CONFIRMED: never read or written | save + code (`0x1a` then zeros) |

## Blockers

1. **The real save is one early-game snapshot.** It exercises the name, sex, class, race, era, attributes, hit points, food, gold, position, speed, one counter, the gate timer and two weapon slots. Experience, readied weapon/armour/spell, torches, keys, tools, armour, spell charges, items, the rocket flag and the quest flag were all 0 in it, so those rows rest on the code alone. A second save from later in the game (or one produced by the port) would close this; **never commit it**.
2. **Era-gate details (resolved in U2-F).** `[6e]`-`[70]` and the table at `CS:0x2798` are tied to code (`26b7`-`26c6`, `26f9`-`2791`); the entry test at `25c5` compares the *view value* with `0x60` while the gate is stamped as the map byte `0xc0` (`2784`): `0xc0 >> 1 = 0x60`, the same cell ([time doors](ULTIMAII-timedoors.md)). The name "time gate" is the behaviour's, not a text in the EXE.
3. **`[4ca]`-`[4cc]` (resolved in U2-F)** are the ship's XENO, YAKO and ZABO position: set from the destination tables at the start (`69ad`-`69ca`), by the typed digits of the hyperwarp (`6f0c`-`6f2c`) or by the off-course draws (`6ea8`-`6ebd`); `70b3` stores the matching index in `[6d]` ([space flight](ULTIMAII-space.md)).
4. **Unreferenced record bytes** are never read or written by the visible code; they may be unused or reached by a pointer the export does not show. The port must keep the whole 0x100-byte record round-trip intact and the 0x80-byte file tail unchanged.
5. **The level (resolved in U2-F)**: there is no formula. `[56]` is the level as stored; every access of `[56]`/`[57]` was listed: the writers are death (`0c73`), the attack gain (`2def`-`2e00`) and the steal gain (`2f4d`-`2f5e`), the readers the status (`458d`, `5167`) and the spell power (`32b2`). Do not invent one.
6. **The third food byte and the death triggers (resolved in U2-F)**: the third byte is the low two digits of a six-digit amount (`12db`; steps subtract `0x19`, dungeon turns `0x10`, `PASS` `0x0a`); the eleven jumps to `player_dies` are listed with their causes in the [final fight notes](ULTIMAII-finalfight.md#death-triggers) (`0fc9` is Minax's strike, called from the monster turn at `106a`).

## Next

- Name the spell, item and quest effects when each `cmd_*` handler is read (slice 3 onwards).
- Decode the monster record (`MONX##` arrays) and tile bytes with the map slice.
