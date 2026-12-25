# ULTIMAII.EXE: data segment and code-segment gaps

Status: **U2-A slice 3 done** (classification only; no behaviour is ported). Companion to [ULTIMAII.EXE.md](ULTIMAII.EXE.md); names are in
[../symbols/ULTIMAII.EXE.csv](../symbols/ULTIMAII.EXE.csv) (block `slice 3: data`). Every claim below is from the Ghidra export (`listing.asm`,
`outside-functions.asm`) plus a direct read of the EXE bytes; nothing is copied from original assets. Code and text are `1000:xxxx` (`CS`);
variables are `DS:xxxx` with `DS` = `1741`.

## Address model

| Item | Value | Evidence |
|---|---|---|
| `DS:xxxx` in the file | file offset `0x200 + 0x7410 + xxxx` | the data segment `1741:0000-16af` follows the code segment `1000:0000-740f` (0x7410 bytes) in the load module |
| `CS:(0x7410 + xxxx)` | the same byte as `DS:xxxx`, because `DS` = `CS` + 0x741 | `4ae7` reads `CS:[0x79c0]` = `DS:05b0`, the first tile pointer; `4af2` reads `CS:[0x79ee]` = `DS:05de` |
| Initialised data | `DS:0000-16af` (5,808 bytes), mostly zero | file |
| Uninitialised tail | `DS:16b0-30ff` (not in the file) | below |
| Stack | `SS` = `DS` + 0x310, so the stack starts at `DS:3100`; `SP` = 0x100 | `start` (see [ULTIMAII.EXE.md](ULTIMAII.EXE.md#image-layout)) |
| Segment `18ac:0000-051f` | entry stub plus a dead disk-check remnant | [18ac](#18ac-entry-stub-and-the-dead-disk-check) |

## Data segment map (`1741:0000-16af` and the buffers above it)

| `DS` range | Size | What | Evidence |
|---|---|---|---|
| `0000-0035` | 0x36 | Zero-page style variables, all zero in the file (`[0]`/`[1]` player x/y; `[2e]` `[2f]` `[31]` cursor, see below) | direct operands, 112 to 148 uses for `[0]` `[1]` `[1f]` |
| `0036-0135` | 0x100 | The `PLAYER` record (`0x100` bytes read and written by `file_io_fcb_inline`) | [ULTIMAII.EXE.md](ULTIMAII.EXE.md#player-record) |
| `0137-0236` | 0x100 | The `MONX##` block: eight 32-byte arrays at `+0x137`, `+0x157`, `+0x177`, `+0x197`, `+0x1b7`, `+0x1d7`, `+0x1f7`, `+0x217` (indexed `[DI + base]`, DI 0-31) | `22c6`/`2347` load/store 0x100 bytes at `DS:0137`; the eight bases appear as `[DI+0x137]` (29 uses), `[DI+0x157]` (30), `[DI+0x177]` (30), `[DI+0x197]` (39), `[DI+0x1b7]` (28), `[DI+0x1d7]` (13), `[DI+0x1f7]` (4), `[DI+0x217]` (4) |
| `0239-023e` | 6 | `[23e]` text colour, **initial `0x0f`** (the only non-zero byte here); `[239]` is read 5 times | `5003` passes `[23e]` as the `INT 10h AH=9` attribute |
| `023f-0244` | 6 | Six bytes seeded from the BIOS tick at `start` (probably the random state) | [ULTIMAII.EXE.md](ULTIMAII.EXE.md#image-layout) |
| `0245-0269` | 37 | The **DOS FCB** used by every file access: zeroed by `52e7-52ed` (SI 0x24 down to 0), name in `0246-024d`, extension `024e-0250` forced to three spaces, record size word `[253]` = 1 | `52ca`; `5349` compares `[246]` with `0x4950` ("PI") to pick the video-RAM DTA |
| `026a-026d`, `026e-0271` | 8 | Small byte variables; `[26e]-[271]` are **initially `0e 19 05 17`**, the same four codes the arrow-key table at `CS:4f09` produces | file; `4fbe-4fcc` (below) |
| `0272-0371` | 256 | Screen tile buffer (current): `[SI+0x272]`, a byte per tile, `>= 0x80` = skip. 20 columns x 10 rows used (`4aad-4ae5`: `AX` step 0x10 to 0x140, `BX` step 0x10 to 0xa0). Filled with `0xff` by `cga_graphics_mode` | `4a5e-4a6f` fills `[BX+0x272]` and `[BX+0x372]` for BX 0xfe down to 0 |
| `0372-0471` | 256 | Second tile buffer (same size, same fill) | `4a68` |
| `0472-0477` | 6 | Three buffer pointers (words), **initial `0x1800`, `0x2900`, `0x2800`** = map, monsters, talk | file; `50c6` (map base), `07f6` (`MONSTERS` read to `[474]`), `22f1` (`TLKX##` to `[476]`) |
| `0478-04cc` | 85 | Map-view and drawing variables: `[478]` mode flag (0 text, 1 CGA, set at `4a34`/`4a56`), `[479]` `[47a]` pixel x and y and `[47b]` `[47c]` a second x/y pair (`6cc4-6cd2`), `[47f]` fill colour index, `[482]` an incremented counter (62 uses), `[483]` `[484]`; `[4bf]` and `[4c1]` are words, **initial 16 and 16**, added to pixel x/y by `4b76`, `4baa`, `4be0` (the 20x10 view starts at pixel 16,16); `[4c3]`-`[4cc]` and arrays at `+0x48f`, `+0x497`, `+0x49f`, `+0x4af` (stride 8), `+0x4cd`, `+0x50d` | direct operands (46 to 62 uses for `[479]`, `[47a]`, `[47b]`, `[47c]`, `[482]`) |
| `054d-054f` | 3 | `[54d]` **sound off** flag, toggled by Ctrl-S (`4f77-4f7b`: `XOR [54d],0xff`) and tested before every tone; `[54e]` plane-in-flight flag, set to `0xff`/`0` by `3a5a`/`3acd`/`3b69`: the map scan then skips unchanged water (`5b3d`, `5c15`; [idle loop](ULTIMAII-idle.md)); `[54f]` left margin for text (set to 1 at `456b`, 0 at `48ac`) | direct operands |
| `0550-0553` | 4 | `[550]` and `[552]`: the BIOS tick (INT 1Ah) snapshot of the speed calibration (`06b4` group) | `06c6`, `06df`-`06e3` |
| `0554-0557` | 4 | `[554]` word, **initial 0x068a**: the reference speed; `[74]` is stepped by `0x200` within `[554]-0x3a00` by the extended keys `74h`/`73h` (Ctrl-Right/Ctrl-Left) | `06f3`, `0703`, `4f94-4fb0` |
| `0558-057f` | 40 | **Base delay table**: 20 words, initial `6, 0x2de, 0x2000, 0x500, 3, 3, 3, 0x500, 0xa, 0x1000, 0x1e0, 0x140, 0x240, 0x200, 0x800, 1, 0, 0, 0, 0` | file; `06ff` `MUL [BX+0x558]` |
| `0580-05a7` | 40 | **Computed delay table**, 20 words, rebuilt by `06ed` (`speed_recompute`): word `i` = `([74] - [554]) * base[i] / [554]` (0 when `[74] < [554]`). `delay_loop` (`0711`) spins `table[BX]` times | `06ed-0710`, `0711-0720` |
| `058c` | 2 | Entry 6 of the computed table; read by the tone length loops `5cda`/`5d40` (never written directly) | direct operands |
| `05a8-05af` | 8 | Zero, not referenced | no reference found |
| `05b0-062f` | 128 | **Tile bitmap pointer table**: 64 words, entry `n` = `0x630 + 0x42*n` (all 64 verified) | file; `4ac7` (`MOV CX,[DI+0x5b0]`) |
| `0630-16af` | 4,224 | **64 tile bitmaps**, 0x42 bytes each (see below) | file; ends exactly at `16af` |
| `16b0-17ff` | 336 | Not in the file, never referenced | no reference found |
| `1800-27ff` | 4,096 | **Map buffer** (`MAPX##`/`MAPG##`), 64 x 64: tile = `[0x1800 + [24]*64 + [23]]` | `50b3-50d7` (`SHL AX,6`, `ADD BX,[472]`), `[0x23]`/`[0x24]` are the queried column/row |
| `2800-28ff` | 256 | **Talk buffer** (`TLKX##`) | `22f1`, pointer `[476]` |
| `2900-30ff` | 2,048 | **Monster definitions** (`MONSTERS`, 0x800 bytes) | `07f6-07fc`, pointer `[474]` |
| `3100-31ff` | 256 | Stack (`SS:SP` = `DS:3100 + 0x100`) | `start` |

Only the direct and `[reg + disp]` operands the export shows were counted; code that builds a pointer in a register first may touch more. The
`PLAYER` fields (`46-5b`, `5d-70`, `74`, `7f`, `d6-e5`) are the next slice's job; the most used bytes are `[1f]` (148 uses), `[1]` and `[0]` (113 and 112), `[23]`
and `[24]` (81 and 80), `[2e]` and `[2f]` (60 and 58), `[27]` (59), `[25]` (56), `[20]` (55).

Two small facts that help the later slices:

- `2028` reads one **decimal digit** (`0`-`9`) with `get_key`, echoes it and returns it in `AL`; `2052` pays a BCD amount: it subtracts `[27]:[28]`
  from `[58]:[59]` with `DAS`; on a borrow it adds it back and returns `AL=0` (not enough). `[58]:[59]` is therefore a two-byte BCD amount, probably the gold.
- `[63]+0x24` is used as an index into the master text list (`3153-315a`), so `[63]` is a small selector (0 = `NONE`) over the list from `4c60`.

### Tile bitmaps (`DS:0630-16af`)

Each bitmap is `04 10` (width in bytes, height in rows) followed by 64 bytes: **16 x 16 pixels, 4 bytes per row, 2 bits per pixel (CGA mode 4)**, 0x42 bytes
in all. There are 64 of them, addressed through the pointer table at `DS:05b0`. Drawing code: `4a74` copies a bitmap row by row to video RAM; `4c1e` XORs it
(source in `CS`, see `5288`); `4aad` walks the 20 x 10 tile buffer and calls `4a74` for each non-negative entry.

Tiles `0` and `23` (the entries read by `4ae6` and `4af1`) are **animated**: `4afc` rotates the 16 rows of the bitmap up by one on every call ([idle loop](ULTIMAII-idle.md)). `23` (bitmap at `DS:0c1e`, pixels from `0c20`) is the
`88 88 88 88 / 33 33 33 33 / 11 11 11 11 / cc cc cc cc` banded pattern at `DS:0c20`.

CGA addressing tables that the drawing code uses (all in the code segment, see the gap list):

| Address | Size | What | Evidence |
|---|---|---|---|
| `CS:48d0` | 4 | Pixel masks for `x & 3`: `c0 30 0c 03` | `4ba0` (`[BX+0x48d0]`, `BX = x & 3`) |
| `CS:48d4` | at least 5 | Fill bytes per colour index (`BP`): `ff 11 88 cc 33`; the table is followed by 3 zero bytes before `48dc` | `4bf0` (`[BP+0x48d4]`, `BP = [47f]`, one caller at `68bc`) |
| `CS:48dc` | 320 | **Row segment table**, 160 words (the 160 rows of the map view): row `r` = `0xb800 + (r & 1)*0x200 + (r >> 1)*5`. Verified for all 160 rows; ends at `4a1b`. Loaded into `ES` before each row; the byte offset inside the row is `x >> 2`, and the 80-byte row stride is the `5` paragraphs | `4a89`, `4b99`, `4bfb`, `4c09`, `4c31` |

## Code-segment gaps (`1000:0100-740f`)

The previous count was 2.9 KB not yet classified. Recomputed from the export: **148 gaps, 2,921 bytes** (`0x100-0x740f`: 20,589 B instructions, 5,946 B inline text,
2,921 B gaps). Every byte now has a kind:

| Kind | Gaps | Bytes | Notes |
|---|---:|---:|---|
| NOP padding (`0x90`) | 107 | 107 | one byte each, between functions and after jumps |
| Zero padding and code-segment scratch bytes | 9 (+2 shared) | 110 | pure padding, or a few variables the code writes (below) |
| Text tables (zero-terminated strings) | 3 | 1,332 | gossip, hints, and the master text list |
| Data tables (words, bytes, bitmap, pattern, CGA, sound) | 9 (+1 shared) | 795 | [below](#data-tables-in-the-code-segment) |
| Dead blocks skipped by a `JMP` | 8 | 241 | text and code nothing reaches |
| Undecoded code | 12 | 336 | live or unreferenced code Ghidra did not follow |
| **Total** | **148** | **2,921** | |

(Two gaps are shared between kinds: `0721-0763` is 15 zero bytes plus the 52-byte dispatch table, and `4c55-4f10` is 11 zero bytes, 676 bytes of text and 13 bytes of data. The byte totals split them; the gap counts add up to 148 with those two counted once in the data and text rows: 107 + 9 + 3 + 8 + 12 + 9.)

### Text tables

All three use the same convention: **a zero sentinel, then zero-terminated strings; the printers skip `N` terminators**. `0x8d` is the in-text line break (CR with bit 7 set;
`5003` masks bit 7). The text itself is original game content and stays in the EXE; only the structure is recorded here.

| Table | Range | Strings | Printer and index | Use |
|---|---|---:|---|---|
| Pub gossip | `16bc-1798` (sentinel at `16bc`, first string `16bd`) | 10 | `155d` (`FUN_1000_155d`, `ES=CS`, pointer in `[27]`): print string number `SI` (1-based). `16a0-16b9`: `SI = [25] + 1`, `[27] = 0x16bc` | follows the inline "THE BARKEEP SAYS:" (`168d`); `[25]` = the tip digit from `2028` plus `50d8(5217())`, wrapped to 0 when `>= 10` (`1664-1686`) |
| Hint seller | `1b6a-1d1c` (sentinel `1b6a`, first string `1b6b`) | 10 | the same `155d`; `1b3c-1b67`: `[1f]` = digit from `2028`, `SI = [1f] + 1`, `[27] = 0x1b6a`, after paying with `2052` | follows the "...PRECIOUS GOLD, A CLUE IT BUYS! HOW MUCH WILL YOU PAY *100?" text (`1ae4`): the digit is the price in hundreds and selects the hint, so the digit alone selects the hint (digit 0 = first string); `[27]:[28]` = digit:0 is the BCD price subtracted from `[58]:[59]` |
| Master text list | `4c60-4f03` (sentinel `4c60`, first string `4c61`) | 75 | `508c` (`FUN_1000_508c`): `AL` = 1-based index; scans `CS:[DI+0x4c60]` | places, items, spells and character words, below |

Pub strings start with: 1 "CAUGH...", 2 "ISN'T THIS A GREAT GAME?", 3 "HHMMM...", then seven one-line tips about which kind of character carries which
item (helms, skull keys, tassles, wands, keys, ankhs, brass buttons). The hint-seller strings are ten short clue verses, two lines each (`0x8d` inside the string).

**Master text list** (index: string; the groups are inferred from the words, the boundaries are exact):

| Index | Group | Strings |
|---|---|---|
| 1-18 | Location phrases ("IN THE WATER.", "NEAR A CASTLE.", ...) | water, marsh, grass, woods, mountains, village, towne, tower, castle, dungeon, sign, horse, frigate, plane, rocket, armour, hole, cobble |
| 19-28 | Weapons | HANDS, DAGGER, MACE, AXE, BOW, SWORD, GREAT SWORD, LIGHT SWORD, PHASER, QUICK SWORD |
| 29-35 | Armour | SKIN, CLOTH, LEATHER, CHAIN, PLATE, REFLECT, POWER |
| 36 | "None" | NONE (`[63] + 0x24` = 36 selects it when `[63]` = 0) |
| 37-45 | Spells | LIGHT, DOWN LADDER, UP LADDER, PASSWALL, SURFACE, PRAYER, MAGIC MISSILE, BLINK, KILL |
| 46-61 | Items | RING, WAND, STAFF, BOOTS, CLOAK, HELM, GEM, ANKH, RED GEM, SKULL KEY, GREEN GEM, BRASS BUTTON, BLUE TASSLE, STRANGE COIN, GREEN IDOL, TRI-LITHIUM |
| 62-67 | Attributes | STRENGTH, AGILITY, STAMINA, CHARISMA, WISDOM, INTELL. |
| 68-71 | Races | HUMAN, ELF, DWARF, HOBBIT |
| 72-75 | Classes | FIGHTER, CLERIC, WIZARD, THIEF |

Together with the pub tips (the items match the list) this gives the item and class vocabulary for the later behaviour slices.

### Data tables in the code segment

| Range | Size | What | Evidence |
|---|---:|---|---|
| `0721-072f` | 15 | Zero padding before the dispatch table | file |
| `0730-0763` | 52 | **Command dispatch table**: 26 words, `cmd_A`..`cmd_Z`; already in [ULTIMAII.EXE.md](ULTIMAII.EXE.md#commands) | `0a29` (`MOV BX,CS:[SI+0x730]`) |
| `2798-27bf` | 40 | Byte table indexed `[DI+0x2798]`; bytes `1d 38 1f 38 21 38 23 38 22 08 2f 1c 24 38 14 25 10 10 30 18 2a 18 13 34 38 34 1c 0c 21 17 14 34 12 17 32 22 34 18 08 0b` | six reads in `26f9` (`26de`, `26e7`, `271d`, `2726`, `2762`, `276b`); **era-gate position table**: 5 eras x 4 positions x (x, y), the row for era `[49]` starting at `[49]*8` (meaning resolved in [ULTIMAII-state.md](ULTIMAII-state.md), `[6e]`) |
| `48cd-4a1b` | 335 | CGA masks, fill bytes and the 160-word row table (above) | `4a89` and others |
| `4f04-4f08` | 5 | Saved `AH`, `CX`, `DX` of the file call: `[4f04]` byte, `[4f05]` word, `[4f07]` word. Initial zero, written on every call, read back for the DOS call | `52d5-52df`, `5343-536a` |
| `4f09-4f10` | 8 | **Arrow-key map**: four (scan code, code) pairs: `48 -> 0e`, `50 -> 19`, `4d -> 05`, `4b -> 17`. `get_key` scans BX = 6, 4, 2, 0 | `4fbb-4fcc` |
| `5288-52c9` | 66 | One tile-format bitmap (`04 10` + 64 bytes), a solid 16 x 16 disc, drawn with `4c1e` (XOR) by the flashes of [ULTIMAII-combat.md](ULTIMAII-combat.md#flashes) | `5270-527f` (`LEA CX,[0x5288]`) |
| `5d5d-5d68` | 12 | **Sound sequences**: three records of 3-byte notes (duration byte, divisor word) ending in a zero duration: sequence 0 = `(5, 0x4000)`, sequences 1 and 2 = `(1, 0x0100)` | `5d09-5d58`: `BP = CS:[BX*2+0x5d9b]`, `BX = [BP+1]` divisor, `CH = [BP]` duration, `0xffff` divisor = rest |
| `5d69-5d9a` | 50 | Zero padding | file |
| `5d9b-5da0` | 6 | Pointer table: `5d5d`, `5d61`, `5d65` | `5d16` |
| `5da1-5da8` | 8 | Four scratch words `5da1`, `5da3`, `5da5`, `5da7` (sweep start, end, step, current) written by the sweep routine | `5dba-5e29` |
| `620d-6290` | 132 | **1-bit-per-pixel pattern bytes**, read as `[DI+0x620d]`, `+0x620e`, `+0x6217`, `+0x6218`, `+0x6221`, `+0x6222`, `+0x6229`, `+0x622a` (looks like a set of shaped masks, each row one byte) | reads from `6299` on; meaning open |
| `697e-698f` | 18 | Byte ramp `00 00 80 c0 e0 f0 f8 fc` then zeros; no direct reference found | file |
| `6990-6998` | 9 | **Code-segment variables**: words `6990`, `6992`, `6994`, bytes `6996`, `6997`, `6998` (written at `6c3a-6c52`, `6d5b-6d7d`, `6e24-6e6c`, `7243-7295`); initial zero | direct operands |
| `6cac-6cbb`, `6cbc-6cc3` | 16 + 8 | Counting tables `01..10` and `01..08`, read by `[DI+0x6cac]` and `[DI+0x6cbc]` | `6b6e`, `6b93`, `6bc7`, `6be9` |
| `7012-702f` | 30 | Three 10-byte digit tables: `06 05 03 06 01 02 09 04 00 09`, `06 04 03 02 03 08 04 00 01 09`, `06 05 04 03 04 05 06 05 04 09`; read at `[DI+0x7012]` and `[DI+0x701c]` | `69b5`, `69bd`, `706a`, `7075` |

### Zero padding and code-segment scratch bytes

All zero in the file. `1582-158f` (14), `3777-3781` (11), `53f8-53ff` (8), `5ffd-5fff` (3), `729c-729f` (4), `740b-740f` (5) are padding with no reference. Four contain
variables the code writes: `29c7-29d1` (11 bytes; `[29d0]` and `[29d1]` are written at `29d5`/`29d9` and read at `29e6`/`29f4`), `5aa1-5ab0` (16; `[5ab0]` is
written at `5bcc` and added at `5bed`), `5c89-5c94` (12; `[5c90]` holds the saved speaker port value, `5cc1`/`5ce5`),.

Related, but not in a gap (Ghidra decodes the 8 inline name bytes as instructions): file names are written in place: `MAPXFF`, `MONXFF`, `TLKXFF` (`22b7`, `22c9`, `22f4`, `2338`, `234a`) keep two literal `FF` placeholders that `2290`/`22fd` overwrite
with `'0'+[49]` and `'0'+[4a]`; `720b` (`set_file_letter`) rewrites the `X` at `22ba`, `22cc` and `22f7`. The letters are `'X'` (0x58) at `71f1` and `'G'` (0x47) at `722b`.

### Dead blocks (skipped by an unconditional `JMP`)

Nothing falls into or jumps to these, so Ghidra never decoded them. They look like leftovers (disk prompts and a screen dump) from the DOS conversion. A port can ignore them.

| Range | Skipped by | What |
|---|---|---|
| `04a8-04ce` | `04a6` `JMP 0519` | A castle picture load: clear screen, read `0x4000` bytes from the inline file **`PICCAS`** into video RAM (`52ca` at `04b7`). The shipped game has no `PICCAS` file (the install holds `PICDRA`, `PICOUT`, `PICTWN`, `PICDNG`, `PICSPA`, `PICMIN` only). It is a seventh `PIC` name the existing file table does not list |
| `0778-0795` | `0776` `JMP 0796` | The text "(INSERT PLAYER DISK)" and a wait-for-ESC loop (`get_key`, compare `0xff1b`, retry) |
| `3116-3152` | `3114` `JMP 3153` (right after `cmd_C`'s inline text) | Clears the unused tail (`0x1900-0x1f3f`) of both CGA banks, then **writes** `0x4000` bytes of video RAM to the inline file **`PICXXX`** (`AH=0x28` at `312b`): a screen-dump routine, never reached |
| `5414-543a` | `5412` `JMP 543b` | "(INSERT A BLANK PLAYER DISK)" and the same wait-for-ESC loop |
| `5a1e-5a42` | `5a1c` `JMP 5a61` | "TO PLAY ULTIMA ][" and the cursor set-up for an "INSERT PROGRAM..." prompt |
| `71d1-71e7`, `7209-720a`, `7218-7221` | `71cf`, `7207` | "(INSERT PLAYER DISK)" and a text tail `-UDIC-)`. `7209-7221` is one 25-byte block whose middle (`720b-7217`) is the live `set_file_letter` code, so that routine was **patched into the middle of a dead text** (inference from the bytes) |

### Undecoded code

| Range | Size | What | Reached? |
|---|---:|---|---|
| `06b3-06ec` | 58 | Speed calibration: aligned decoding starts at `06b4` (`MOV [550],DX`, `MOV [74],0`, then `INT 1Ah` ticks and a 100-count loop; `[74]` is the iteration count when 20 ticks elapse). The two retry jumps (`06c4`, `06d2`) go to `06ac` (`reset_timer`: `[74] = 0xff`, `RET`) | **no `CALL`/`JMP` to `06b3` or `06b4` found**; `06ac` is called from `0138` and `07ed`. Open question: whether the routine is dead or entered at `06ac` as a different instruction stream |
| `0ade-0ae0`, `0ae8-0aea`, `0af2-0af4` | 3 each | `JMP rel8` then a NOP, inside the command dispatcher | live (jump targets) |
| `2024-2027` | 4 | `NOP; JMP 0a33` | live |
| `50e4-50ee` | 11 | `CMP AL,0; JZ`; `CMP AL,0x20; JB`; `MOV AL,0xff; RET` (a "wait for a printable key" tail) | live (`50dc`, `50ea` jump to `50e1`) |
| `5380-538e` | 15 | Delay: `BX = 0x100` loop, repeated `AL` times; no reference found | unreferenced |
| `5ced-5d08` | 28 | **PC speaker tone**: `OUT 43h,0xb6`, divisor to port 42h (two bytes), gate on with port 61h, count `CX`, restore | called from `5f63` and `5f88` |
| `5e56-5e82` | 45 | Sound sweep (skipped when `[54d] != 0`): `DX` 0x400 down to 0x100 in steps of 0x20, `BX` +0x40, calls `5cb2`, `5cd2`, `5ce4` | no direct reference found |
| `5f0d-5fa5` | 153 | A second sound effect: skipped when `[54d] != 0`; writes `CS:[5c91]` and `CS:[5c93]`; uses `[74]` and `[554]` and calls `5cd2` | no direct reference found; `5fa6` follows it |
| `6a54-6a5d` | 10 | `MOV AL,[62]`; `CMP AL,5`; `JAE`; `CALL print_inline_text` | live (continuation of a decoded block) |
| `6f7c-6f7e` | 3 | `JMP 6a79` | live |

These do not hide any data; the sound entries are part of the **PC speaker path through the PIT (ports 42h/43h) and port 61h**, with the delay
from the speed table above (routines and parameters in [ULTIMAII-boot.md](ULTIMAII-boot.md#sound-path)).

## 18ac: entry stub and the dead disk check

`18ac:0000-001f` is the entry stub already described. The remaining `0x20-0x31x` bytes are **not code the program runs**: the stub `RETF`s to
`1000:0100` and nothing calls into `18ac`. `18ac:01f9-0237` is a plain decryptor (`MOV BX,CS; MOV DS,BX`, then `XOR byte [BX],0x53` over a range) and
the bytes before it, once XORed with `0x53`, decode as normal code that reads the disk with BIOS calls and asks the player to insert the original disk
(a copy-protection check; the decoded text asks the player to insert the original disk in drive A or B, then press a key). A byte scan of the decoded `18ac:0020-01f8` finds `INT 13h` (BIOS disk, 3 sites), `INT 21h` and `INT 16h`; this is a scan for `CD xx`, not a disassembly, so treat the count as a lead. The main program (`1000:`) uses none of `INT 13h`. `18ac:0238-0317` holds more plain code that was not decoded (it belongs to the same check) and `18ac:0318-051f` is zero. No behaviour is derived from any of it; whether to keep a form of the check is a design question for a human.

## Open items and blockers

1. **No caller for the calibration routine at `06b4`** (above), and no caller for the sounds at `5e56`/`5f0d` (confirmed by a scan of every `CALL`, `JMP` and stored word; [ULTIMAII-sound.md](ULTIMAII-sound.md)). They may be reached through a path the export lacks
   (computed jump). Needs a runtime trace (DOSBox) or a manual look; this is a behaviour question, not a layout one.
2. **Meaning of the pattern tables** `620d`, `6cac`, `7012` is open until their callers (`6299-63ce`, `6b3d`, `69b5`/`706a`) are read. (`2798` is resolved: the era-gate position table, see [ULTIMAII-state.md](ULTIMAII-state.md), `[6e]`.)
3. **`PICCAS` and `PICXXX`** are in dead blocks only; the shipped game has no such files. The existing file table in [ULTIMAII.EXE.md](ULTIMAII.EXE.md#files-dos-fcb-calls) lists six `PIC` files; both new names are not used at run time.
4. **Ghidra display quirk**: `8E C0` is shown as `MOV AX,ES` (e.g. `4a8e`, `4b9e`, `4bc0`); the real instruction is `MOV ES,AX` (segment load). The symbols and port notes should use the real one.
5. The `PLAYER` field layout (`DS:36-135`) and the 32-slot arrays at `76`, `96`, `b6`, `d6` are decoded in [ULTIMAII-state.md](ULTIMAII-state.md); this note only maps where they sit.
