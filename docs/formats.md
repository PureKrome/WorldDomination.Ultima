# File formats

Every format here is **confirmed two ways**: from the code that reads it (addresses given) and by
rendering it with [tools/U1Assets.cs](../tools/U1Assets.cs), which reads your own game files and writes PNGs to `work/assets/`:

```
dotnet run tools/U1Assets.cs -- "C:\Program Files (x86)\Steam\steamapps\common\Ultima I" work/assets
```

## Colours

All 16-colour modes use the **standard CGA/EGA palette**. OUT.EXE programs the EGA palette registers
with `00 01 02 03 04 05 06 07 38 39 3A 3B 3C 3D 3E 3F` (`DS:39e8`), which is the default.

| # | RGB | # | RGB |
|---|---|---|---|
| 0 | `000000` black | 8 | `555555` dark grey |
| 1 | `0000AA` blue | 9 | `5555FF` light blue |
| 2 | `00AA00` green | 10 | `55FF55` light green |
| 3 | `00AAAA` cyan | 11 | `55FFFF` light cyan |
| 4 | `AA0000` red | 12 | `FF5555` light red |
| 5 | `AA00AA` magenta | 13 | `FF55FF` light magenta |
| 6 | `AA5500` brown | 14 | `FFFF55` yellow |
| 7 | `AAAAAA` light grey | 15 | `FFFFFF` white |

CGA (BIOS mode 4) uses **palette 1, low intensity, black background**: 0 black, 1 cyan, 2 magenta, 3 light grey
(`set_mode_cga`: `INT 10h AH=0Bh` BH=0 BL=0, then BH=1 BL=1).

## Pixel layouts

Each graphics file comes in three variants. Same pixels, different encoding:

| Variant | Files | Encoding |
|---|---|---|
| CGA | `CGA*.BIN`, `CASTLE.4` | 2 bpp, 4 pixels per byte, **bits 7-6 = leftmost pixel** |
| Tandy | `T1K*.BIN`, `CASTLE.16` | 4 bpp, 2 pixels per byte, **high nibble = left pixel** |
| EGA | `EGA*.BIN` | **Planar per row**: each row is 4 planes (plane 0 first) of `width/8` bytes; bit 7 = leftmost pixel; colour = plane0·1 + plane1·2 + plane2·4 + plane3·8 |

EGA tiles are stored ready to write into EGA video memory (one plane at a time via the
sequencer map mask), so OUT does no conversion (`draw_tile16`, `1000:a5cf`).

## Map tiles: `CGATILES.BIN` / `EGATILES.BIN` / `T1KTILES.BIN`

**52 tiles, 16×16 pixels**, stored one after another. 64 bytes per tile (CGA) or 128 bytes (EGA/Tandy).
Read as a fixed 52-tile span by `load_tiles` (`1000:0441`) to `DS:70dc`.

| ID | Tile | ID | Tile |
|---|---|---|---|
| 0 | Water (animated: rows rotate each turn, `animate_water`) | 13 | Raft |
| 1 | Grass | 14, 15 | Frigate (2 frames) |
| 2 | Woods | 16 | Aircar |
| 3 | Mountains | 17 | Space shuttle (B)oard → SPACE.EXE) |
| 4, 5 | Castle (2 frames: flag) | 18 | Time machine (B)oard → MONDAIN.EXE) |
| 6 | Landmark (sign post / pillar / tower / grave) | 19–48 | **Monsters**, 2 frames each: tile = `19 + 2 × type` (see OUT.EXE.md) |
| 7, 8 | Town (2 frames) | 49 | Blue ring (unknown) |
| 9 | Dungeon entrance | 50 | Red ring (unknown) |
| 10 | Player on foot | 51 | Skull (unknown) |
| 11 | Horse | | |
| 12 | Cart | | |

Vehicle tiles 11–18 match the vehicle IDs: vehicle = tile − 10, minus one more from tile 15 on
(both frigate frames → vehicle 4).

## Overworld: `MAP.BIN` (13,104 bytes)

- **168 × 156 tiles**, wraps around in both directions (`view_to_map_x/y`: x mod 168, y mod 156).
- **84 bytes per row, 2 tiles per byte**: even x = high nibble, odd x = low nibble.
- Nibble → tile ID: 0–4 unchanged; values above 4 skip IDs 5 and 8 (the second animation frames), so
  `5→6, 6→7, 7→9` (`map_tile_at`, `1000:a37d`). Only nibbles 0–7 occur in the file.
- The map is **four 84 × 78 continents**, one per quadrant: `continent_of(x,y) = (y > 77)·2 + (x > 83)`.
  Names: "of Lord British", "of the Feudal Lords", "of the Dark Unknown", "of Danger and Despair".

Tile counts in the file: water 16,074 · grass 6,324 · woods 2,528 · mountains 1,198 ·
**castles 8 · landmarks 8 · towns 32 · dungeons 36** (= the 84 location names in OUT.EXE's strings).

Monsters and vehicles are **not** in MAP.BIN. They're objects in the player record (see below), drawn over the map.

## Town tiles: `CGATOWN.BIN` / `EGATOWN.BIN` / `T1KTOWN.BIN`

**51 tiles, 8×8 pixels**. 16 bytes per tile (CGA) or 32 (EGA/Tandy). Same encodings as above.
Includes floor, walls, water, trees, people and a font of letters for shop signs.

## Town and castle layouts: `TCD.BIN` (6,840 bytes)

- **10 maps × 684 bytes, each 38 × 18 tiles** of the 8×8 town tiles. That's 304 × 144 pixels, the same size as the outdoor view.
- **Column-major**: `offset = map × 684 + x × 18 + y` (OUT: `[ad42]*0x2ac + [ad3e]*0x12 + [ad40]`).
- One byte per cell: values below `0x33` index the town tile bank; higher values render as floor.
  The 32 towns and 8 castles share these 10 layouts. See [interior rendering and movement](exe/OUT.EXE.md#town-and-castle-navigation-port-10).

## Castle picture

- **`CASTLE.16`**: 320×200, Tandy encoding (4 bpp, high nibble left), 160 bytes per row, rows linear.
  **Uses its own palette**: ULTIMA.EXE switches to the 16 EGA colour values at `DS:49bc`
  (`00 18 07 3F 3F 22 3A 0E 14 07 3D 3B 01 39 07 3F`) while it's shown. With the standard palette the colours are wrong.
- **`CASTLE.4`**: raw CGA video memory: even rows at offset 0, odd rows at 0x2000, 80 bytes per row.

## Player record: `PLAYER1-4.U1`, `inuse.u1` (820 bytes)

Loaded to `DS:3a78` in OUT, so record offset `n` is global `DS:3a78 + n` (e.g. HP `0x16` = `[3a8e]`).
All values are 16-bit little-endian words unless noted. View, diff and edit a save with
[tools/U1Save.cs](../tools/U1Save.cs) (`show`, `diff`, `watch`, `set`).

| Offset | Size | Meaning | Evidence |
|---|---|---|---|
| `0x00` | 16 bytes | Name, NUL-terminated | `cmd_ztats` |
| `0x10` | word | Race: 0 Human, 1 Elf, 2 Dwarf, 3 Bobbit (names `DS:283c`) | `cmd_ztats` |
| `0x12` | word | Class: 0 Fighter, 1 Cleric, 2 Wizard, 3 Thief (names `DS:2860`) | `cmd_ztats` |
| `0x14` | word | Sex: 0 male, otherwise female | `cmd_ztats` |
| `0x16` | word | **Hit points** (death at < 1) | main loop; stat names `DS:28aa` |
| `0x18` | word | Strength (melee damage) | `dungeon_attack` |
| `0x1a` | word | Agility (hit chance) | `dungeon_attack` |
| `0x1c` | word | Stamina (dodging) | `dungeon_monster_attack` |
| `0x1e` | word | Charisma | stat names |
| `0x20` | word | Wisdom | stat names |
| `0x22` | word | Intelligence | stat names; Mind whipper |
| `0x24` | word | **Coins, counted in copper**: /100 = gold crowns, /10 % 10 = silver pieces, % 10 = copper pence | `cmd_ztats` |
| `0x26` | word | Experience (level = exp / 1000 + 1, signed `IDIV` by `0x3e8` then `INC`, OUT `1000:b941`) | `player_level` |
| `0x28` | word | **Food** (death at < 1) | main loop; `consume_food` |
| `0x2a` | word | Readied weapon (index into weapons) | `cmd_attack` |
| `0x2c` | word | Readied spell (index into spells) | `cmd_ztats` |
| `0x2e` | word | Readied armour (index into armours) | `dungeon_monster_attack` |
| `0x30` | word | Vehicle: 0 foot, 1 horse, 2 cart, 3 raft, 4 frigate, 5 aircar, 6 shuttle, 7 time machine | `cmd_board`, names `DS:29ae` |
| `0x32` | word | **Seed**: mixed into the RNG at start-up and into every dungeon layout | `main`, `seed_dungeon_layout` |
| `0x34` / `0x36` | word | Overworld X / Y (stays at the entrance while in a town or dungeon) | `cmd_move`, `location_at` |
| `0x38` | word | Sound on/off (N)oise | `cmd_noise`, `play_sound` |
| `0x3a` | word | Quest slot 0: never used (castles are numbered 1–8) | |
| `0x3c`–`0x4a` | 8 words | **Quests**, slot *n* = castle *n* (location 32 + *n*): −1 in progress, 1 done (not yet reported), 0 none. See [exe/OUT.EXE.md](exe/OUT.EXE.md#castles-king-quests) | `king_give_quest`, `king_check_quest`, `quest_done` |
| `0x4c`–`0x52` | 4 words | Gem counts: red, green, blue, white (all four must be nonzero to launch the time machine) | `7738`, `cmd_board`, names `DS:29e4` |
| `0x54`–`0x5e` | 6 words | **Armour owned**, by index: Skin, Leather armor, Chain mail, Plate mail, Vacuum suit, Reflect suit | `cmd_ztats`, names `DS:2968` |
| `0x60`–`0x7e` | 16 words | **Weapons owned**: Hands, Dagger, Mace, Axe, Rope & Spikes, Sword, Great Sword, Bow & Arrows, Amulet, Wand, Staff, Triangle, Pistol, Light Sword, Phazor, Blaster | `cmd_ztats`, names `DS:277e` |
| `0x80`–`0x94` | 11 words | **Spells owned**: Prayer, Open, Unlock, Magic Missile, Steal, Ladder Down, Ladder Up, Blink, Create, Destroy, Kill | `cmd_ztats`, names `DS:2910` |
| `0x96`–`0xa4` | 8 words | **Vehicles owned** (same order as `0x30`) | `cmd_ztats` |
| `0xa6` | word | Enemy vessels destroyed (space) | `cmd_ztats` |
| `0xa8` | word | Last landmark visited (prevents repeating its bonus) | `FUN_50c6` |
| `0xaa` | word | Last occupied object index (copied from `[8ba6]`; index 0 is always occupied) | `exec_with_player`, Q writer `5b0e` |
| `0xac` | dword | Turn counter (Q writes it before post-command housekeeping) | `exec_with_player`, `main`, Q writer `5b0e` |
| `0xb0` / `0xb2` | 2 words | Shuttle fuel / shields carried between trips | [SPACE.EXE](exe/SPACE.EXE.md#return-to-out) |
| `0xb4` | 40 × 16 | **Object table**: entry 0 = the player's vehicle, entries 1–39 = monsters and parked vehicles | `add_object` etc. |

In the "owned" arrays, element 0 is **−1** in a real save: bare hands, skin, Prayer and walking are always available.

Object table entry (16 bytes, at `DS:3b2c + 16·i`):

| Offset | Meaning |
|---|---|
| +0 | Tile ID (monster frame / vehicle) |
| +2 | Terrain class (0 water, 1 grass, 2 woods). **Open question**: in a real save some monsters have a value that isn't their home terrain from the spawn table (a Hood with 1, a Necromancer with 2). Check how `FUN_8600` updates it |
| +4 / +6 | X / Y |
| +8 | Hit points |
| +10..+15 | (unknown; 0 in the sample save) |

**What the record doesn't hold**: transient zone state. [Q saves only outdoors](exe/OUT.EXE.md#saving-cmd_quit-10005b54), and town and dungeon
state is rebuilt on entry (see [exe/OUT-dungeons.md](exe/OUT-dungeons.md#what-isnt-saved)).

## Dungeon levels (generated, in memory only)

11 × 11 cells × 8 bytes at OUT `DS:ad56`, column-major (`x × 88 + y × 8`). Per cell: type word (0 open, 1 wall,
2 secret door, 3 door, 6 ladder down, 7 ladder up, 8 force field), monster type (−1 none), item (4 chest, 5 coffin),
monster HP. Generation and the RNG: [exe/OUT-dungeons.md](exe/OUT-dungeons.md).

### Slot sidecar (`PLAYERn.U1.json`, port only)

Not a DOS file. It sits beside a slot record and holds what the 820-byte record has no room for
([U1-15](decisions/u1.md), [enhancements.md](enhancements.md#slot-sidecar-files)). The record stays
byte-identical. UTF-8 JSON, one object:

```json
{
  "schemaVersion": 1,
  "identity": { "name": "QA Walker", "seed": 4660 },
  "questHistory": [ { "castle": 2, "reward": "gem", "value": 0, "turns": 66051 } ]
}
```

- `identity.name` is the record name (`0x00`); `identity.seed` is the seed word at `0x32`, unsigned 16-bit. A file whose
  identity does not equal the record's is ignored when read (reading never changes it), as is a file that is not this
  shape or has a `schemaVersion` other than 1. The next OUT `Q` overwrites any such file with a clean current one (#160).
- `questHistory`, oldest first: `castle` 1 to 8; `reward` is `strength` (`value` = points gained) or `gem` (`value` = gem
  index 0 red, 1 green, 2 blue, 3 white); `turns` is the turn counter when the king paid.
- `dungeonMaps` (#164), ordered by last visit (the last entry is the most recent): `x`, `y` (the dungeon entrance on the overworld) and `level` 1 to 10, and `rows`, 11 strings of 11 characters (row = cell y, column = cell x, the 11 x 11 grid of [dungeon levels](#dungeon-levels-generated-in-memory-only)). Characters: `?` not seen, `.` open, `#` wall, `D` door, `s` secret door not yet found, `S` secret door found, `f` force field (#187), `^` ladder up, `v` ladder down. When the game generates a level again (a ladder, or entering the dungeon) every seen cell of that level is reset to what the new level holds: a found `S` goes back to `s` as the game hides it again (#183), and force fields destroyed or created before are back or gone (#187), unless the `keepLevelChanges` option kept them; maps written before `s` and `S` hold an unfound one as `#` and a found one as `D`, and the next sighting turns both into `s`. Chests, coffins and monsters are never stored (secret doors since the map reveals option, [auto-decision](auto-decisions.md#dungeon-map-reveals-owner-request-2026-11-26)). Recorded from every drawn view whatever the dungeon map setting. An entry this build cannot read (bad level, wrong row shape, a repeated level) is kept as it is on rewrite.
- In a usable file, every other top-level property is an unknown section and is written back unchanged.
- OUT `Q` writes it with the record, always replacing an existing file: staged, previous version kept as
  `PLAYERn.U1.json.bak`. Only a file that cannot be opened (locked, denied, a directory) is skipped, so the record still saves. Creating a character (new slot or
  replacement) writes an empty sidecar (schema version and identity only) with the record, overwriting any existing
  file, which is kept as `.json.bak` (#160).

### Editable fields and their bounds (port only)

The in-game overlay and the launcher may change only these words of the record ([U1-18](decisions/launcher.md), [CharacterFields](../src/WorldDomination.Ultima.One/Domain/Saves/CharacterFields.cs)), each with a bound the EXEs enforce. Addresses are listing addresses in segment `1000`. Out-of-range values are refused, never clamped. The full table, the reasoning and what is not offered are in [auto-decisions.md](auto-decisions.md#165-character-editing-the-traced-bounds-and-the-page).

| Offset | Field | Bounds | Enforced at |
|---|---|---|---|
| `0x10` / `0x12` / `0x14` | Race, class, sex | 0 to 3, 0 to 3, 0 or 1 | GEN `08bc..08c4`, `0b53..0b5b`, `0a21..0a3d` |
| `0x18`..`0x22` | Six attributes | 5 to 99 (Strength, Wisdom), 10 to 99 (the others) | max OUT `1b75`, `51e9`, `76a3`; min GEN `0e32`, `0933`, OUT `6324..6330` |
| `0x24` | Coins | 0 to 9999 | OUT `0774`, `bdc3`, `1c10`; SPACE `640c`; MONDAIN `4573` |
| `0x28` | Food | 1 to 9999 | OUT `bd2b`, `8e96`; SPACE `6374`; MONDAIN `44d3` |
| `0x56`..`0x5e`, `0x62`..`0x7e`, `0x82`..`0x94` | Armour, weapons, spells owned (index 1 up) | 0 to 255 | OUT `5da0`, `6b73`, `1b9e`, `5ca9`, `67b8`, `6daa` |
| `0x2a` / `0x2c` / `0x2e` | Readied weapon, spell, armour | an owned index, 0 to 15 / 10 / 5 | OUT `ba63` (`bb4a..bb51`, `bb6a`) |

Never edited: the name (`0x00`), the seed word (`0x32`), the first item of each list (always `-1`), hit points, experience, vehicles, gems, quests, position and the object table. Bytes outside the edited words are kept exactly.

#### The seed word is written only at creation (trace)

The identity relies on `0x32` never changing after GEN creates the record. Checked in the local Ghidra exports (read-only):

- **GEN** writes the whole record once, at `1000:12d2..131c`, including the seed computed from the clock, Wisdom and class
  ([InitialPlayerRecord](../src/WorldDomination.Ultima.One/Domain/Gen/InitialPlayerRecord.cs)). The roster reads only the first 15 bytes (`1000:13b2`).
- **OUT** loads the record to `DS:3a78`, so the seed is `DS:3aaa`. The listing has exactly two absolute references to
  `3aaa`, both reads: `1000:45f3` (`seed_dungeon_layout`, `ADD BX,[3aaa]`) and `1000:8e84` (`set_random_seed` at start-up,
  `MOV AX,[3aaa]`). Whole-record uses of `3a78` are the load (`1000:041b`, `load_file`), the two saves (`1000:115f` inuse.u1
  and `1000:5b35` Q, `save_file`) and string prints of the name (`a043`, `a531` take the name as `char *`).
  The indexed writers that start below the seed (`0x3a8e + 2*i`, the stat table) take `i` from `random_range(1,6)` or the
  1 to 6 stat menu, so they stop at `0x3a9a`; the quest and inventory tables sit above `0x3aaa` or at `0x3ab2` and up.
- **SPACE** loads the record to `DS:5adc` (seed `DS:5b0e`) and **MONDAIN** to `DS:2058` (seed `DS:208a`). The only
  references are reads: SPACE `1000:0d8e`, `3bb8`, `3bc9`; MONDAIN `1000:2051`. Both write the buffer back whole to `inuse.u1`.

Nothing assigns the seed after creation, so name plus seed is stable for the life of a character. Limits: the trace covers
absolute and bounded-index references; a pointer computed from a wholly unbounded value was not found, and a human
editing the record (for example with `U1Save`) can of course change it, which only means the sidecar is ignored.

# Ultima II (U2)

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

Not a DOS file. It sits beside `PLAYER` in the save folder and holds what the 0x180-byte file has no room for (decision U2-H1, [u2-host.md](u2-host.md#sidecar-playerjson-u2-h1-266)). `PLAYER` stays byte-identical to the original's layout.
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
- `conversations`, oldest first: the person and the text. The pair is the identity (U2-P5), so each appears once. The person is the upper-case role (`GUARD`, `JESTER`, `MERCHANT`, `FIGHTER`, `CLERIC`, `WIZARD`, `THIEF`, `HIT-POINT PRIEST`) or `PERSON n` with n the number of the talk-file string; the text is what `T`alk printed, with `\n` for a line break (U2-H4, [u2-host.md](u2-host.md)). Entries are cleaned before they are kept: a lone UTF-16 surrogate becomes U+FFFD and a control character other than the line feed becomes a space, so the file can always be written. Text and person are at most 4096 characters, and at most 1000 entries are kept (later ones are not added; a larger file loses the entries past the 1000th when read).
- Any other top-level property is an unknown section and is written back unchanged.
- Written after `PLAYER` on every `PLAYER` save, and also when the Avatar leaves a tower or dungeon and when the game exits (#303), to a temporary file renamed over the old one ([U2-G11](decisions/u2.md)). A missing file loads empty. A file that is not this shape (invalid JSON, a known section of the wrong shape, a value out of range, a repeated map and level, a `schemaVersion` other than 1, over 16 MiB, or one that cannot be opened) is **replaced** (owner decision, U2-H5, #274): the file is renamed to `PLAYER.json.bad` (an older `.bad` is overwritten), a new empty one is written and the game says so once when the world starts (`PLAYER.JSON WAS CORRUPT. A NEW ONE WAS CREATED. OLD SAVED EXTRAS ARE LOST.`). A file that cannot be opened at all (locked, a directory, an ambiguous name), or that cannot be renamed, is **never overwritten**: the game runs with an empty sidecar in memory, nothing of it is saved and `PLAYER` saves normally. The launcher's character editor does not touch it.

### Editable fields: Ultima II (port only)

The launcher's "Edit character..." on the Ultima II row ([U2-L1](decisions.md)) may change only these parts of the record ([PlayerFields](../src/WorldDomination.Ultima.Two/Domain/Saves/PlayerFields.cs), [PlayerEditor](../src/WorldDomination.Ultima.Two/Domain/Saves/PlayerEditor.cs)). Values are decimal; a BCD field is written as the digits it spells. Out-of-range values are refused, never clamped. Each bound was traced in the local Ghidra export of `ULTIMAII.EXE` (`analysis/ultima2/ghidra-out/`, 2026-12-24); addresses are `1000:xxxx`. The original has no cap below the BCD limit: gold, experience and counts are added with `ADC`/`DAA` and the carry out of the top byte is dropped (`2dc2-2dd3`, `2def-2e00`, `3732-3740`), so 99 and 9999 are the largest values it can store and print.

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

Never edited: the position and map, the era-gate bytes, the rocket, the quest flag, game speed, the scratch bytes and every byte no code references. Bytes outside the edited ones are kept exactly. The file is written by the game's own writer ([U2-G11](decisions.md)): a copy of the old file becomes `PLAYER.bak`, and each file is replaced whole through a new temporary file.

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
