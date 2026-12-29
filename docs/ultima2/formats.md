# Ultima II file formats

Ultima II (`ULTIMAII.EXE`) formats are decoded from the EXE, not from a second source yet, so each row is marked with how it was found. The full
field list, evidence addresses and open blockers are in [exe/ULTIMAII-state.md](exe/ULTIMAII-state.md). File access is the DOS FCB
interface described in [exe/ULTIMAII.EXE.md](exe/ULTIMAII.EXE.md#files-dos-fcb-calls).

## Player record: `PLAYER` (0x100-byte record in a 0x180-byte file)

Read to and written from `DS:0x36` (file offset = `DS` - `0x36`). The file is 0x180 bytes, but the game reads and writes exactly the first 0x100
(FCB record size 1, `CX=0x100`, always from record 0); the other 0x80 bytes are the file's shipped tail (`0x1a` at `0x100`, then zeros),
which the game neither reads nor changes. The port must read the first 0x100 bytes and write back exactly 0x100, leaving any tail alone (it is
not FCB rounding; see [the state doc](exe/ULTIMAII-state.md#file-size-0x180-on-disk-0x100-in-memory)). Counters are **packed BCD**. The layout
was checked against a real save written by the game: the verdict for every field is in
[exe/ULTIMAII-state.md](exe/ULTIMAII-state.md#verification-against-a-real-save).

| Offset | Size | Meaning | Status |
|---|---|---|---|
| `0x00` | 12 + NUL | Name, ASCII upper case, NUL padded; first byte 0 = no character | confirmed (save) |
| `0x10` | 1 | Sex, ASCII `M` or `F` | confirmed (save) |
| `0x11` | 1 | Class 0 Fighter, 1 Cleric, 2 Wizard, 3 Thief | confirmed (save) |
| `0x12` | 1 | Race 0 Human, 1 Elf, 2 Dwarf, 3 Hobbit | confirmed (save) |
| `0x13` | 1 | Era number (digit 1 of `MAPX##`/`MONX##`/`TLKX##`; 0-4 via the era gate; the destination number when `[6d]` is non-zero) | confirmed (save) |
| `0x14` | 1 | Map within the era (digit 2): 0 world map, 1 village, 2 town, 3 castle, 4 tower, 5 dungeon | confirmed (save) |
| `0x15`-`0x1a` | 6 BCD | Strength, Agility, Stamina, Charisma, Wisdom, Intelligence | confirmed (save) |
| `0x1b`-`0x1c` | 2 BCD | Hit points (high byte first) | confirmed (save) |
| `0x1d`-`0x1f` | 3 BCD | Food (first two bytes shown, third is a finer step) | confirmed (save) |
| `0x20`-`0x21` | 2 BCD | Experience (the high byte is printed as the level) | confirmed (code) |
| `0x22`-`0x23` | 2 BCD | Gold (high byte first) | confirmed (save) |
| `0x24`, `0x25` | 1 each | Saved position x, y on the current 64x64 map (binary, not BCD) | confirmed (save) |
| `0x27` | 1 | Last key read by the command loop (scratch, but saved) | confirmed (save) |
| `0x2a` | 1 | Monster-spawn kind counter | confirmed (save) |
| `0x2b`, `0x2c`, `0x2d` | 1 each | Readied weapon (0-9), worn armour (0-6), readied spell (0-9) | confirmed (code) |
| `0x2e`, `0x2f`, `0x30` | 1 BCD each | Torches, keys, tools | confirmed (code) |
| `0x33`-`0x35` | 3 | Parked-rocket flag, x, y (set by the launch on Earth, cleared on landing) | confirmed (code) |
| `0x36` | 1 | Quest flag (`EARN THE RING`); set by `U` only at destination 9, in a castle | confirmed (code) |
| `0x37` | 1 | Destination number, 0 = Earth; a non-zero value is never written to disk | confirmed (code) |
| `0x38`, `0x39`, `0x3a` | 1 each | Era-gate position (0, 2, 4, 6), turns until it moves (reload 8, a fresh 0 wraps to 255), tile under it | confirmed (code; `0x39` save) |
| `0x3e` | word, LE | Game speed (reset value `0x00ff`) | confirmed (save) |
| `0x41`-`0x49` | 9 BCD | Weapons owned, slots 1-9 (Dagger ... Quick Sword); slot 0 at `0x40` is not counted | confirmed (save) |
| `0x61`-`0x66` | 6 BCD | Armour owned, slots 1-6 (Cloth ... Power); slot 0 at `0x60` is not counted | confirmed (code) |
| `0x81`-`0x89` | 9 BCD | Spell charges, slots 1-9 (Light ... Kill); slot 0 at `0x80` | confirmed (code) |
| `0xa0`-`0xaf` | 16 | Items (Ring, Wand, Staff, Boots, Cloak, Helm, Gem, Ankh, Red Gem, Skull Key, Green Gem, Brass Button, Blue Tassle, Strange Coin, Green Idol, Tri-Lithium) | confirmed (code) |
| `0xb0`-`0xff` | 80 | Not referenced by the code; keep as padding | unknown |

"save" = a non-zero byte of the real file agrees with the code; "code" = only the code could be checked (the real byte is 0). Bytes in `0x00`-`0xaf`
not listed above are not referenced by the code (see the state doc); the port must round-trip the whole 0x100 block unchanged. Still open:
the third food byte's role, the era-gate entry test, and every byte listed as never referenced
([blockers](exe/ULTIMAII-state.md#blockers)).

### Sidecar (`PLAYER.json`, port only)

Not a DOS file. It sits beside `PLAYER` in the save folder and holds what the 0x180-byte file has no room for (decision U2-H1, [u2-host.md](host.md#sidecar-playerjson-u2-h1-266)). `PLAYER` stays byte-identical to the original's layout.
UTF-8 JSON, one object; every section but `schemaVersion` and `identity` is left out while empty:

```json
{
  "schemaVersion": 1,
  "identity": { "name": "AVATAR" },
  "knownPeriods": [true, false, false, true, false],
  "worldCells": { "0": "<1024 hex digits>" },
  "mapCells": [ { "map": 7, "level": 0, "cells": "<64 hex digits>" } ],
  "doorCells": [ { "map": 7, "level": 0, "cells": "<64 hex digits>" } ],
  "eastWalls": [ { "map": 7, "level": 0, "cells": "<64 hex digits>" } ],
  "conversations": [ { "person": "GUARD", "text": "HALT!" } ]
}
```

- `identity.name` is the `PLAYER` name (`0x00`, up to 12 characters). Ultima II has no seed word, so the name alone is the identity. A valid file for another name is ignored when read and replaced by the next save, so a new character or a changed name starts empty. A blank `PLAYER` (no name) has the empty name, so it also starts empty.
- `knownPeriods`: five booleans for the eras 0 to 4.
- `worldCells`: per era (the key, "0" to "4") the 64 x 64 world cells seen, one bit per cell, bit `y * 64 + x` (least significant bit first within each byte, lower-case hex, 512 bytes).
- `mapCells`: per tower or dungeon map (the port writes `era * 8 + map number` where `era` is, for the dungeon (map 5), the lowest era with a readable map file (so one entry for every era, whatever its walls: owner ruling 2026-12-27), and for any other map the lowest era whose map has the same walls, so a map that differs, such as the towers, has its own; older files kept one per era (and a #304 build one for eras 2 to 4, under era 2), which are united into the canonical entry the first time that map is used and left in the file; the format allows 0 to 255) and level (0 to 15), the 16 x 16 cells seen, bit `y * 16 + x`, 32 bytes of hex. A map and level appears once.
- `doorCells`: the same shape as `mapCells` (map, level, 16 x 16 bits, bit `y * 16 + x`); a set bit is a secret door (cell bits 7, 6 and 5) that the Avatar has stood in or a monster has been seen in, which the F3 map then draws as a door. Added after the first release of the sidecar; `schemaVersion` stays 1 and a file without it loads as no known doors.
- `eastWalls`: the same shape as `mapCells`; a set bit `y * 16 + 15` means the wall past the east edge of row `y` has been seen. The game reads that wall as the west wall of the next row (the same cell of the level), but the F3 map keeps the two sightings apart so seeing one does not draw the other. A file without it loads as no east walls seen; `schemaVersion` stays 1.
- `conversations`, oldest first: the person and the text. The pair is the identity (U2-P5), so each appears once. The person is the upper-case role (`GUARD`, `JESTER`, `MERCHANT`, `FIGHTER`, `CLERIC`, `WIZARD`, `THIEF`, `HIT-POINT PRIEST`) or `PERSON n` with n the number of the talk-file string; the text is what `T`alk printed, with `\n` for a line break (U2-H4, [u2-host.md](host.md)). Entries are cleaned before they are kept: a lone UTF-16 surrogate becomes U+FFFD and a control character other than the line feed becomes a space, so the file can always be written. Text and person are at most 4096 characters, and at most 1000 entries are kept (later ones are not added; a larger file loses the entries past the 1000th when read).
- Any other top-level property is an unknown section and is written back unchanged.
- Written after `PLAYER` on every `PLAYER` save, and also when the Avatar leaves a tower or dungeon and when the game exits (#303), to a temporary file renamed over the old one ([U2-G11](decisions.md)). A missing file loads empty. A file that is not this shape (invalid JSON, a known section of the wrong shape, a value out of range, a repeated map and level, a `schemaVersion` other than 1, over 16 MiB, or one that cannot be opened) is **replaced** (owner decision, U2-H5, #274): the file is renamed to `PLAYER.json.bad` (an older `.bad` is overwritten), a new empty one is written and the game says so once when the world starts (`PLAYER.JSON WAS CORRUPT. A NEW ONE WAS CREATED. OLD SAVED EXTRAS ARE LOST.`). A file that cannot be opened at all (locked, a directory, an ambiguous name), or that cannot be renamed, is **never overwritten**: the game runs with an empty sidecar in memory, nothing of it is saved and `PLAYER` saves normally. The launcher's character editor does not touch it.

### Editable fields: Ultima II (port only)

The launcher's "Edit character..." on the Ultima II row ([U2-L1](../decisions.md)) may change only these parts of the record ([PlayerFields](../../src/WorldDomination.Ultima.Two/Domain/Saves/PlayerFields.cs), [PlayerEditor](../../src/WorldDomination.Ultima.Two/Domain/Saves/PlayerEditor.cs)). Values are decimal; a BCD field is written as the digits it spells. Out-of-range values are refused, never clamped. Each bound was traced in the local Ghidra export of `ULTIMAII.EXE` (`analysis/ultima2/ghidra-out/`, 2026-12-24); addresses are `1000:xxxx`. The original has no cap below the BCD limit: gold, experience and counts are added with `ADC`/`DAA` and the carry out of the top byte is dropped (`2dc2-2dd3`, `2def-2e00`, `3732-3740`), so 99 and 9999 are the largest values it can store and print.

| Offset | Field | Bounds | Basis |
|---|---|---|---|
| `0x00` | Name | 1 to 12 printable ASCII characters, upper-cased, NUL padded; the bytes at `0x0c`-`0x0f` are kept | creation (`595c-59bc`) takes up to 12 keys, letters upper-cased by `get_key` |
| `0x12` / `0x11` / `0x10` | Race, class, sex | 0 to 3, 0 to 3, `M` or `F` | creation menus |
| `0x15`-`0x1a` | Six attributes | 10 to 99 | creation refuses below 10 (`5a66`); one BCD byte |
| `0x1b`-`0x1c` | Hit points | 1 to 9999 | damage is subtracted from both bytes and a borrow out of the high byte is death (`0bf0-0c00`, `0c62`); 0 is storable but dies at the next hit, so 1 is the port minimum |
| `0x20`-`0x21`, `0x22`-`0x23` | Experience, gold | 0 to 9999 | two BCD bytes |
| `0x1d`-`0x1e` | Food (the third byte, `0x1f`, is kept) | 1 to 9999 | `consume_food` (`12db-1304`) subtracts from all three BCD bytes and a borrow out of the top one is death; `0x1f` is the finer pair and only the first two are shown; 0 would die at the next meal, so 1 is the port minimum |
| `0x2e`, `0x2f`, `0x30` | Torches, keys, tools | 0 to 99 | one BCD byte |
| `0x41`-`0x49`, `0x61`-`0x66`, `0x81`-`0x89` | Weapons, armour and spell counts owned (slot 1 up) | 0 to 99 | one BCD byte each |
| `0x2b` / `0x2c` / `0x2d` | Readied weapon, worn armour, readied spell | 0 to 9, 0 to 6, 0 to 9. A non-zero weapon or armour must be owned: `R)eady` and `W)ear` refuse a count of 0 (`3ed1`, `4481`). A spell needs no charges: `M)agic` stores any digit (`3ba9-3bac`) and only `C)ast` tests them (`3190-319c`) | the name tables `NameTable` prints. Both also need `digit * 8` (as a byte) below the raw agility byte `[4c]` (weapon, `3ed4-3ee1`) or strength byte `[4b]` (armour, `4484-4491`), which the editor enforces too (checked when the item, its count or that attribute changes) |
| `0xa0`-`0xaf` | The 16 items | 0 to 99 | one BCD byte each |

Never edited: the position and map, the era-gate bytes, the rocket, the quest flag, game speed, the scratch bytes and every byte no code references. Bytes outside the edited ones are kept exactly. The file is written by the game's own writer ([U2-G11](../decisions.md)): a copy of the old file becomes `PLAYER.bak`, and each file is replaced whole through a new temporary file.

## Map files: `MAPX##`, `MONX##`, `TLKX##` (and the `G` planet family)

Decoded from the loader code (U2-D, #193; rules and addresses in [exe/ULTIMAII-overworld.md](exe/ULTIMAII-overworld.md)); the original files are never committed.

| File | Used bytes | On disk | Meaning |
|---|---|---|---|
| `MAPX<era><map>` | first `0x1000` | `0x1080` (a 0x80 record starting with `0x1a` follows) | 64 x 64 tiles, row-major (`y * 64 + x`); the view value of a tile is `(tile >> 1) and 0xfe`, twice the bitmap number `tile >> 2` (`50b3`, `5b2c`) |
| `MONX<era><map>` | first `0x100` | `0x180` | Eight 32-slot arrays: x, y, then six per-monster bytes (`2290`, `4f15`, `4f27`) |
| `TLKX<era><map>` | first `0x100` | `0x180` | Talk block, read only when a village, town or castle is entered (`22d5`); its layout is not decoded yet |

`<era>` is `[49]` and `<map>` is `[4a]` (0 world map, 1 village, 2 town, 3 castle, 4 tower, 5 dungeon), each written as `'0' + value`. After the
orbit code patches the letter (`720b`), `MAPG##`/`MONG##`/`TLKG##` are read with the destination number as `<era>`. The save routine always writes
the `X` names. Like `PLAYER`, only the first bytes are read or written and the tail is left alone.

In a tower or dungeon (`<map>` 4 or 5) the `MAPX` bytes are 16 levels of 16 x 16 cells (`level * 256 + y * 16 + x`), each cell the terrain in the high nibble and the monster number in the low nibble; the bits the first-person renderer reads are in [exe/ULTIMAII-dungeon-render.md](exe/ULTIMAII-dungeon-render.md#the-cell-byte-rules-decoded-from-6144). `MONSTERS` (0x800 bytes at `DS:2900`) holds the dungeon monster sprites as streams of two-byte block records (x; row in bits 0-4 and colour in bits 5-7) ended by an x of 0: one 0x100-byte page per monster number and the far-distance sprites in page 0 from `0x80` (same page).
