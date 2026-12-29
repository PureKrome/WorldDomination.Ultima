# ULTIMAII.EXE

Status: **U2-A in progress** (see the [roadmap](../roadmap.md)). Everything here comes from the Ghidra export and is
address-backed; nothing is ported yet. Names are in [symbols/ULTIMAII.EXE.csv](../symbols/ULTIMAII.EXE.csv), per-function status in
the [port ledger](../port-ledger/ULTIMAII.EXE.csv). Code and text addresses are `1000:xxxx` (the code segment, `CS`); variables are `DS:xxxx` with `DS` = `1741` (see below).

## Image layout

| Item | Value | Evidence |
|---|---|---|
| File size | 37,344 bytes (0x91E0): 0x200 MZ header + 0x8FE0 load module | file |
| Segments in Ghidra | `1000:0000-740f` code and inline text (`CS`); `1741:0000-16af` data (`DS`); `18ac:0000-051f` the entry stub | `memory.txt` |
| Entry stub | `18ac:0000`: `ES=DS`, `SS=DS+0x10`, `SP=0`, push `SS`, push `0x100`, `RETF` | listing |
| Real start | `1000:0100`: `DS=0x1741` (the relocated data segment), `SS=DS+0x310`, `SP=0x100`, `ES=0x40`, then the BIOS tick byte at `0040:006c` seeds the six bytes `DS:[23f]`-`[244]` (probably the random state) | `start` |
| Model | Small model: code in `CS`, variables and the player record in `DS` (`[0x2e]` cursor x, `[0x2f]` cursor y, `[0x31]` width, `[0x36]` PLAYER...). Text and tables read with `CS:` overrides stay in the code segment | listing |


## What the code looks like

- **Hand-written assembly**: no C runtime, no frame prologues, `NOP` padding, code reached through tables. Probably a mechanical
  translation of the Apple II program (`0x8D` is the Apple-style CR with the high bit set; the print routine masks bit 7; BCD maths with
  `DAS` on gold and hit points, for example at `0bf0`).
- Ghidra alone finds only the entry. Two things were needed to cover the code, both now in the export:
  1. the 26 command handlers from the table at `CS:0x730` ([below](#commands));
  2. the **inline-string convention**, which hid all the code that follows each text.
- Coverage of the code segment `0x100-0x740f` (29,456 bytes) after this: about 20.6 KB instructions, 5.9 KB inline text, 2.9 KB not yet classified
  (mostly text tables and data; the biggest gaps are `4c55-4f10`, `1b6a-1d1c`, `48cd-4a1b`, `16bc-1798`).

### Inline strings: `CALL 4fdf`

`4fdf` (`print_inline_text`) pops its own return address, prints the **zero-terminated text that follows the `CALL`** with `5003`, then returns
to the byte after the terminator. So `E8 xx yy` + `"TEXT\0"` + code. 334 such calls
([tools/Find-U2InlineStrings.ps1](../../../tools/Find-U2InlineStrings.ps1) lists them). This answers the "leading byte" seen before each string in Ghidra's string list: it is just the high byte of the
call's relative offset (for example the `N` before `ORIGIN`), not part of the text.

#### Reproducing the Ghidra export (PowerShell only, no scripts changed)

Ghidra treats `4fdf` as non-returning and decodes the text as instructions, which loses the code behind it. The export therefore runs on
a throwaway **analysis copy** of the EXE, and the code after each text is declared in the symbols file. The export is written to
`analysis/ultima2/ghidra-out/ULTIMAII.EXE/` (local only, never committed):

```powershell
./tools/Find-U2InlineStrings.ps1 -AnalysisCopy "$env:TEMP\u2-analysis"   # NOPs over every inline string; copy stays outside the repo and the install
./tools/ghidra-export.ps1 -Exe ULTIMAII.EXE -GameDir "$env:TEMP\u2-analysis"
```

The `blk_xxxx` rows in [symbols/ULTIMAII.EXE.csv](../symbols/ULTIMAII.EXE.csv) come from `./tools/Find-U2InlineStrings.ps1 -SymbolRows`. The copy
only exists for analysis; it is never committed or run. Inline text itself is therefore missing from `strings.txt`; list it with `-ListText <file>`.
For a second opinion without Ghidra, WSL has `objdump -D -b binary -m i8086`.
### Text output (`5003`)

Characters are `AL & 0x7F`. `0x0D` and `0x0A` start a new line (column `[2e]` from the left margin `[54f]`, row `[2f]` + 1, scrolling the 40x25
screen at row `0x18` with BIOS `INT 10h AH=6`); anything else is written with `INT 10h AH=9` (colour `[23e]`, 1 character) and the column
advances; it wraps at the width `[31]` (`0x28`, 40 columns). So the game text is **BIOS text mode 1 (40x25, colour)**, not drawn glyphs as in U1.

### Video

| Mode | Where set | Notes |
|---|---|---|
| Text, mode 1 (40x25 colour) | `4a1c` | menus, status, messages |
| CGA 320x200, mode 4, palette 1 | `4a3e` (`INT 10h AH=0Bh`) | graphics screens; picture files are read straight into video RAM at `B800:0` (`4b4e` clears both banks, `B800` and `BA00`) |

No EGA or Tandy path was seen (only CGA and text). The adapter question for the port is therefore open (U1 offered CGA, EGA and Tandy).

### Keyboard

`4f4d` polls `INT 16h` (AH=1, then AH=0), returns the key in AX. **`AH=0xff` means a key is ready** (`AL` holds it, upper-cased `a-z`); `0xff1b` is ESC in the callers' tests ([boot notes](ULTIMAII-boot.md)). Only 4 `INT 16h` calls exist.

### Files: DOS FCB calls

`52ca` (`file_io_fcb_inline`) uses the old **FCB** interface (`INT 21h` 0Fh open, 1Ah set DTA, 27h random block read or 28h write, 10h close). The
8-character file name is an **inline operand** after the `CALL` (the return address skips 8 bytes); the FCB sits at `DS:0x245`, record size
1. `AH` = 0x27 reads or 0x28 writes, `CX` = byte count, `DX` = buffer. A name beginning `PI` sets the DTA to segment `B800`, so pictures
land in video memory. On open failure it prints an inline message.

| File (name in the code) | Call sites | Direction | Bytes used | Buffer | File size on disk |
|---|---|---|---|---|---|
| `PICDRA`, `PICOUT`, `PICTWN`, `PICDNG`, `PICSPA`, `PICMIN` | `0217`, `03c0`, `043a`, `0527`, `05a4`, `0622` | read | 0x4000 | video RAM `B800:0` | 16,384 (`PICDRA` 16,512) |
| `PLAYER` | `079f`, `5444` read; `2356`, `247d`, `38a2`, `59ff` write | both | 0x100 | `DS:0x36` | 384 |
| `MONSTERS` | `07fc` | read | 0x800 | `[474]` | 2,176 |
| `MAPX##` | `22b4` read, `2335` write, `7341` (`MAPX30`) | both | 0x1000 | `[472]` | 4,224 (some 4,096) |
| `MONX##` | `22c6` read, `2347` write | both | 0x100 | `DS:0x137` | 384 |
| `TLKX##` | `22f1` | read | 0x100 | `[476]` | 384 |

Sizes on disk are the used length plus, for most files, a 128-byte tail whose first byte is `0x1a` (`PLAYER` 0x100 -> 384, `MAPX##` 0x1000 -> 4,224; the pictures other than `PICDRA` have none). It is **not** FCB rounding: the record size is 1, so the calls read and write exactly `CX` bytes from record 0 and never round or grow a file ([ULTIMAII-state.md](ULTIMAII-state.md#file-size-0x180-on-disk-0x100-in-memory)). The port must read the used part, leave the tail alone and write back only the used part.

**File name patching:** `2290` and `22fd` build the name in place: the two characters after `MAPX`, `MONX` and `TLKX` are
`'0' + [0x49]` and `'0' + [0x4a]`; the letter `X` can be replaced by `720b` (`set_file_letter`, seen with `'G'` at `7229`, the planet
entry). So **`[49]` is the era number (0-4, the only values the era gate produces) and `[4a]` the map within it**; while
`[6d]` is non-zero `[49]` holds the destination number instead and the `G` file family is used (details in
[ULTIMAII-state.md](ULTIMAII-state.md)). `MAP*` and `MON*` and `TLK*` for one location share the two digits.

### Player record

The `PLAYER` record is 0x100 bytes at `DS:0x36`; `[0x36]` is the first character of the name and `0` means "no character" (`07aa`:
`NO CHARACTER ON DISK`). Game state below it (`[0]` and `[1]` are the player's position, copied to `[5a]` and `[5b]` on save) is not part of the file.
Monster positions live at `DS:0x137` (x) and `DS:0x157` (y), 32 slots, loaded from `MONX##`. The full field list (name, sex, class, race, era and map, the six stats, hit points, food, experience, gold, position, inventory) is decoded in
[ULTIMAII-state.md](ULTIMAII-state.md#record-layout) and [formats.md](../formats.md).

### Commands

`dispatch_command` (`09fb`) takes an upper-case key in `AL`, sends anything outside `A`-`Z` to the invalid-move text (`--INVALID MOVE!`, `0a04`)
and otherwise jumps through the word table at `CS:0x730`. The 26 handlers (`cmd_A_attack` ... `cmd_Z_status`, addresses `2b8f` to `4568`) are named
and described in [ULTIMAII-commands.md](ULTIMAII-commands.md), which holds the key to handler map.
### Other facts

- Only 4 `INT 21h` (all inside `52ca`), 7 `INT 10h` (`4a1c`, `4a3e`, `5003`, `51fd`) and 4 `INT 16h` (`4f4d`) calls exist, so
  drawing, timing and sound are direct hardware access. Sound is PC-speaker port I/O, see [ULTIMAII-boot.md](ULTIMAII-boot.md); `06ed`/`0711` are the game-speed delay table and loop.
- `[74]` is a 16-bit counter; `06ac` sets it to `0xff`; `07e6` tests it.
- `5da9` (`tone_sweep`) and `5fa6` take `AX,BX,CX,DX,BP` as parameters: a PC-speaker divisor sweep (boot notes).

## Slice notes (all in `docs/ultima2/exe/`)

| Note | Covers |
|---|---|
| [ULTIMAII-commands.md](ULTIMAII-commands.md) | The 26 command handlers |
| [ULTIMAII-state.md](ULTIMAII-state.md) | The `PLAYER` record and game-state variables; also in [formats.md](../formats.md) |
| [ULTIMAII-data.md](ULTIMAII-data.md) | The data segment, text tables and code-segment gaps |
| [ULTIMAII-boot.md](ULTIMAII-boot.md) | Title menu, demo, character creation, sound, game speed |
| [ULTIMAII-sound.md](ULTIMAII-sound.md) | The PC-speaker routines `5c95-5fe0`, the tone sweeps and their timing (U2-G sound) |
| [ULTIMAII-talk.md](ULTIMAII-talk.md) | `T`alk, TLK files, pub, shops, clues |
| [ULTIMAII-combat.md](ULTIMAII-combat.md) | The monster turn, spawn and the player's attack on the world map and in towns; the world and town side of `C`; what is not done |
| [ULTIMAII-space.md](ULTIMAII-space.md) | The rocket launch, the flight screen, hyperwarp, landing (U2-F) |
| [ULTIMAII-timedoors.md](ULTIMAII-timedoors.md) | The time door (era gate) values, `N`egate time, Time Lords, resolved evidence gaps (U2-F) |
| [ULTIMAII-dungeon-render.md](ULTIMAII-dungeon-render.md) | The tower and dungeon first-person renderer (`6000-68ed`), the cell flags `[14]`-`[16]` and the interface for the engine |
| [ULTIMAII-dungeon-engine.md](ULTIMAII-dungeon-engine.md) | Tower and dungeon movement, traps, monster turn, torch and food, `D`/`K`, `G`, `I`, `X`, attack and spells |
| [ULTIMAII-finalfight.md](ULTIMAII-finalfight.md) | The ending after Minax's death, Minax's strike (monster turn), the death triggers (U2-F) |
| [ULTIMAII-idle.md](ULTIMAII-idle.md) | The idle loop of the prompt, the animated water and force field, which cells a redraw draws, its timing (#228) |

## Next

1. Behaviour of each command beyond its first lines (the commands note says what is decoded and what is not).
2. Reconcile the open items the slices list (initial values of `[554]`/`[558..]`, the unreferenced record bytes, the undecoded sound and calibration code).
3. Move ledger rows off `unreviewed` as functions are understood, and generate the formats for `MAP*`, `MON*`, `TLK*` and `PIC*` files.
