# ULTIMAII.EXE: boot, title menu, demo, character creation and sound

Status: **U2-A evidence, slice 4; ported in U2-C (#192)** (see [Where it is ported](#where-it-is-ported)). Everything here is read from the Ghidra export and the unmodified `ULTIMAII.EXE` bytes.
Overview and conventions: [ULTIMAII.EXE.md](ULTIMAII.EXE.md). Names: [symbols/ULTIMAII.EXE.csv](../symbols/ULTIMAII.EXE.csv)
(the "slice 4" block). Per-function status: [port ledger](../port-ledger/ULTIMAII.EXE.csv). Addresses are `1000:xxxx`; `[xx]` is `DS:00xx`
(`DS` = `1741`). Inline text is printed with `CALL 4fdf`, so in this doc "the text at `0253`" means the zero-terminated string starting there.
Screen positions are `(col, row)` on the 40x25 text screen: the code stores the row in `[2f]` and the column in `[2e]` (or `set_cursor_xy`: `DI` = column,
`SI` = row) **before** the string it belongs to.

## Flow

```mermaid
flowchart TD
    S[start 0100<br/>seed RNG bytes, text mode, reset_timer] --> I[Intro 013e<br/>ORIGIN / PART II pages + PICDRA]
    I -->|ESC at any wait| T
    I -->|demo flag 0 after PICDRA| T[Title 0242<br/>menu D / P / C]
    I -->|demo flag 1| D
    T -->|D| D[Demo 03af<br/>PICOUT, PICTWN, PICDNG, PICSPA, PICMIN]
    D -->|end of PICMIN| I
    D -->|ESC| T
    T -->|P| P[load_player_screen 0764]
    T -->|C| C[Create 5400]
    T -->|other key| T
    C -->|PLAYER already filled| H[hang 5a64]
    C -->|blank PLAYER| G[Generation 5498]
    G -->|N or invalid stat| G
    G -->|Y: write PLAYER| S
    P -->|no character| X[NO CHARACTER ON DISK, ESC retries]
    P -->|ok| M[Map + monsters load, game loop 0870]
```

## Start-up (`0100`)

| Step | Evidence |
|---|---|
| `DS`, `SS`, `SP`, `ES=0x40` set up; BIOS tick byte `0040:006c` copied into `[23f]`-`[244]`, then `[23f]` and `[240]` incremented | `0100-0130` |
| `text_mode` (`4a1c`), `[239]` = 0 (the **demo flag**), `reset_timer` (`[74]` = `0xff`), `06ed` | `0130-013b` |
| Falls into the intro at `013e` | `013e` |

`start` is also **re-entered by `CALL 0100`** from the end of character creation (`5a61`); it reloads `SP`, so the extra return address is harmless.
Because the original DOS tick byte is the only seed, the port may pick any seed source (design decision; the bytes are not evidence of anything else).

## Intro pages (`013e-0240`)

All waits go through `0688` (6000h polls) which calls `0696`: each round runs `delay_loop`(index `0xa`) and one `get_key`; **ESC (`0xff1b`) pops the
return address and jumps to the title at `0242`**. After `0688` returns, the caller polls once more (`0175`, `0200`) and ESC also goes to the title.
Any other key does **not** skip a page, it is just discarded by `get_key`.

| Page | Where | Text (position) | Wait |
|---|---|---|---|
| 1 | `013f-0172` | `ORIGIN` (16,10) `014e`; `PROUDLY PRESENTS` (11,12) `0161` | `0688` |
| 2 | `0181-01fd` | `PART ][` (16,8) `0190`; `OF THE #1 BEST SELLING` (9,10) `01a4`; `FANTASY ROLE-PLAYING GAME` (7,12) `01c7`; `BY LORD BRITISH` (12,14) `01ed` | `0688` |
| 3 | `020c-023f` | CGA mode (`4a3e`), `PICDRA` read into video RAM (`0217`), `0688`, then 5 rounds of `(2c00h-count loop, delay_loop index 8)` | see below |

After page 3: `[239]` = 0 goes to the title (`0242`); `[239]` != 0 (set by the demo) jumps to **`03af`, the demo again**. So a demo, once started, loops
(`... PICMIN` -> `013e` -> `PICDRA` -> `03af`) until ESC.

## Title menu (`0242`, `038c`)

| Item | Text | Position (col,row) | Address |
|---|---|---|---|
| Title | `ULTIMA ][` | (15,1) | `0253` |
| | `REVENGE` | (16,3) | `026a` |
| | `OF  THE` | (16,5) | `027f` |
| | `ENCHANTRESS` | (14,7) | `0294` |
| Legal | `(C)-1983,1989 BY LORD BRITISH` | (6,22) | `02ad` |
| | `AND ORIGIN` | (15,23) | `02d8` |
| Menu | `TYPE -` | (5,11) | `02f0` |
| | `'D' - FOR A DEMONSTRATION` | (6,13) | `0304` |
| | `'P' - PLAY A GAME OF ULTIMA ][` | (6,15) | `032b` |
| | `'C' - CREATE A NEW CHARACTER` | (6,17) | `0357` |
| | `CHOICE:` | (5,19) | `0381` |

Input: loop `get_key` until `AH == 0xff` (`038c`; **`AH=0xff` means "a key is ready"**, `AL` holds it, upper-cased `a-z` by `4fd3`; this corrects the
"none?" guess in the `get_key` symbol row), then echo it with `put_char` (`0394`) and compare:

| Key | Target | Notes |
|---|---|---|
| `D` (0x44) | `03af` | demo |
| `P` (0x50) | `03ac` -> `load_player_screen` (`0764`) | play |
| `C` (0x43) | `03a9` -> `5400`, which never returns (see below) | create. The `CALL 0764` that follows at `03ac` is only reached by `P` |
| anything else | `0242` | redraws the whole title |

There is no ESC, `Q` or exit key on the title menu. (`MOV DI,0x30` at `0389` is not used afterwards.)

## Demo (`03af-0685`)

`[239]` = 1, then each scene is: `clear_cga_screen` (`4b4e`, from scene 2), read a picture into `B800:0` (0x4000 bytes), print two caption lines at
the bottom (row 23 and 24), then wait with `068f` (0xa000 polls, ESC aborts to the title). Between pictures `538f` blanks rows 23 and 24 with spaces.

| # | Picture file (call) | Caption | Position (col,row) |
|---|---|---|---|
| 1 | `PICOUT` (`03c0`) | `BATTLE STRANGE CREATURES` `03d8` / `ACROSS THE FACE OF THE EARTH` `0406` | (0,23) / (0,24) |
| 2 | `PICTWN` (`043a`) | `SEARCH FOR CLUES IN CARELESS WORDS` `0452` / `SPOKEN AT THE LOCAL PUB` `0485` | (0,23) / (2,24) |
| 3 | `PICDNG` (`0527`) | `TRAVERSE DEEP DARK DEADLY DUNGEONS` `053f` / `AND TALL TERRIFYING TOWERS` `0572` | (0,23) / (1,24) |
| 4 | `PICSPA` (`05a4`) | `TRAVEL THROUGHOUT THE GALAXY` `05bc` / `TO THE PLANETS OF OUR SOLAR SYSTEM` `05ec` | (0,23) / (1,24) |
| 5 | `PICMIN` (`0622`) | `AND CONQUER TIME ITSELF TO BATTLE` `063a` / `MINAX THE ENCHANTRESS` `066c` | (0,23) / (8,24) |

After scene 5, `0685` jumps to `013e` (the intro). The intro's `PICDRA` is the first picture of the loop (see [Intro pages](#intro-pages-013e-0240)).

**Orphaned scene (`04a8-0518`):** between scenes 2 and 3 there is complete code for a sixth picture, `PICCAS` (file name at `04bc`), captioned
`PLEAD WITH MEDIEVAL KINGS` `04cf` / `FOR ASSISTANCE` `04fe` (the "kings" lines). The `JMP 0519` at `04a6` skips it, nothing else
references `04a8`, and **no `PICCAS` file exists in the Steam install** (the install has `PICDNG PICDRA PICMIN PICOUT PICSPA PICTWN`). Treat it as dead
code. The port should show five scenes, not six.

## Player file at the title

### `P`: `load_player_screen` (`0764`)

1. `text_mode`, cursor (10,12), read `PLAYER` (0x100 bytes to `[36]`, `079f`).
2. `[36]` = 0 (no name): `text_mode`, cursor (10,12), print `NO CHARACTER ON DISK` (`07c6`), then **wait for ESC** (`07db`, any other key is ignored) and
   **retry from `0764`** (re-reads the file). There is no way back to the title from here.
3. Otherwise: if `[74]` = 0 then `reset_timer`; `06ed`; read `MONSTERS` (0x800 bytes to `[474]`, `07fc`); `load_map_and_monsters` (`2290`);
   `cga_graphics_mode`; `[13]` = `[47]*2 + 0x78`; clear `[26a]`-`[26d]`; position `[0]`,`[1]` = `[5a]`,`[5b]`; if `[69]` != 0 then `[23]`,`[24]` = `[6a]`,`[6b]` and `50b3`
   draws something at the stored place (a marker byte `0x50`; not decoded); fill `[272..371]` and `[372..471]` with `0xff`; `5ab1` (view draw, 469 bytes);
   `[12]` = `0xff`; `50f9`; then the game loop starts at **`0870`** (outside this slice).

The meaning of `[47]` (character class, see below) in `[13]` is arithmetic only; `[13]` is also compared with `0x26`/`0x28` elsewhere (see `cmd_L`), so it is a
tile or mode value, not decoded here.

### `C`: `5400`

1. `text_mode`, cursor (6,12), `JMP 543b` (skips `5414-543a`, which is still-undecoded floppy-era text; the port does not need it).
2. Reads `PLAYER` (0x100 bytes to `[36]`, `5444`).
3. `[36]` != 0 (a character already exists): `NOT A BLANK` (14,11) `546b`, `PLAYER DISK` (14,13) `5489`, then `JMP 5a64`, which is **`JMP $`: the game hangs forever**.
4. `[36]` = 0: `5498` character generation.

### Character generation (`5498-5a0a`)

Screen: `PLAYER GENERATION :` `549e`, then the form (text at `54f4-56af`; read directly from the file bytes):

```
          PLAYER GENERATION :                               (row 0)
     POINTS LEFT TO DISTRIBUTE : 90                         (row 2; the 90 at column 33)
           STRENGTH.......                                  (rows 4-9, one per line, label at column 11,
           AGILITY........                                   input at column 26: STRENGTH, AGILITY,
           STAMINA........                                   STAMINA, CHARISMA, WISDOM, INTELLIGENCE)
                M/F-                                        (rows 11-14: M/F-, RACE-, TYPE-, NAME-;
               RACE-                                         the input column is 20)
               TYPE-
               NAME-
          SATISFACTORY (Y/N)-                               (row 16, input column 29)
        RACES:         TYPES:                               (row 18)
         1-HUMAN        1-FIGHTER                           (rows 19-22)
         2-ELF          2-CLERIC
         3-DWARF        3-WIZARD
         4-HOBBIT       4-THIEF
```

The form is one inline string with `CR` `LF` pairs; `put_char` moves down a row for **both** `CR` and `LF` (`500d` falls into `501a`), so `CR LF` is two rows and a lone `CR` one.

All values are **packed BCD** (the code uses `DAA`/`DAS`; `53b5` prints a BCD byte as two digits).

| Step | Detail | Evidence |
|---|---|---|
| Points | `[29]` = `0x90` (BCD 90), shown at (33,2) | `54e6`, `5a8c` |
| Stats | six 2-digit entries via `51b0` (two keys `0-9`, echoed), at column 26 on rows 4-9, into `[4b]` Strength, `[4c]` Agility, `[4d]` Stamina, `[4e]` Charisma, `[4f]` Wisdom, `[50]` Intelligence | `56b9-5739` |
| Stat check | each entry (`5a66`): value < 10 **or** value > points left (BCD subtraction borrows) prints the text at `5a99` and **restarts at `5498`**; otherwise `[29]` -= value, shown at (33,2) in colour `0x70` | `5a66-5a9e` |
| Sex | at (20,11): `M` -> `MALE` (`575b`) and `[4b]` += 5; `F` -> `FEMALE` (`5788`) and `[4e]` += 0x10; any other key repeats. Key stored in `[46]` | `5751-57ac` |
| Race | at (20,12): `1` HUMAN `57c9` `[50]` += 5; `2` ELF `57f7` `[4c]` += 5; `3` DWARF `5823` `[4b]` += 5; `4` HOBBIT `5854` `[4f]` += 0x10; `[48]` = key - `'1'`. Any other key re-sets the cursor and waits again (the key is still stored in `[48]` until a valid one replaces it) | `57bc-5879` |
| Type | at (20,13): `1` FIGHTER `589e` `[4b]` += 0x15; `2` CLERIC `58ce` `[4f]` += 0x10; `3` WIZARD `58fd` `[50]` += 0x10; `4` THIEF `592f` `[4c]` += 0x10; `[47]` = key - `'1'`. **Any other key jumps to `5879` (`5929`), which subtracts `'1'` from the race byte `[48]` again** before it waits for another key: every wrong key shifts the stored race by 0x31 ([bugs 8](../bugs_and_differences.md)) | `5891-5953` |
| Name | at (20,14): the field is blanked (15 spaces, text at `596e`), then up to 12 characters (`[36]`..`[41]`), `put_char` echo (letters upper-case via `get_key`), **Backspace (`0x08`) restarts the name** (it re-blanks the field, clears bytes 1-14 and returns the cursor to column 20; **byte 0 is not cleared**, because the loop at `5995` stops when `DI` reaches 0, [bugs 9](../bugs_and_differences.md)), Enter ends; the 12th character ends it without Enter | `595c-59bc` |
| Confirm | at (29,16): `N` -> `5498` (start over); `Y` continues; any other key repeats | `59bc-59da` |
| Defaults on `Y` | `[5a]` = `[5b]` = `0x14` (start position 20,20), `[49]` = 2, `[51]` = `[53]` = `[58]` = 4 | `59dc-59f3` |
| Save | `PLAYER` written (`AH=0x28`, 0x100 bytes from `[36]`, `59ff`); `text_mode`, cursor (11,11), then `JMP 5a61` = `CALL 0100` (restart at `start`, i.e. intro and title again) | `59f6-5a61` |

The `5a1e-5a58` text (it includes `INSERT PROGRAM MASTER` `5a43`) is **jumped over** by `JMP 5a61` at `5a1c`. Nothing reaches it; it is floppy-disk leftover.

**Record offsets (file `PLAYER`, base `[36]`):** creation fixes `+0x00..` name (12 chars, zero padded), `+0x10` sex key (`M`/`F`), `+0x11` class (0-3), `+0x12` race (0-3), `+0x13`
era/planet (`[49]`), `+0x15..+0x1a` Strength, Agility, Stamina, Charisma, Wisdom, Intelligence (BCD), `+0x1b` hit points (high BCD byte `[51]` = 4, i.e. `04xx`), `+0x1d` food
(`[53]` = 4) and `+0x22` gold (`[58]` = 4, i.e. `0400`), and `+0x24`/`+0x25` the start position. The full field list is in
[ULTIMAII-state.md](ULTIMAII-state.md#record-layout); the other record fields are not set at creation and keep the zeros of `PLAYER`'s initial content (the file already exists blank
on the original disk, see the `[36] = 0` test).

## Sound path

The speaker is driven **directly through the PIT and port 0x61**, not through any BIOS or DOS call (only `OUT 43h`, `42h` and `61h`).

| Routine | Address | Evidence |
|---|---|---|
| `speaker_start` | `5cb2` | `OUT 43h,0xB6` (channel 2, mode 3), divisor `BX` -> `OUT 42h` low, high; saves port `61h` in `CS:[5c90]`; if `[54d]` = 0 sets bits 0-1 of port `61h` (speaker on) |
| `speaker_set_divisor` | `5cd2` | `BX` -> `OUT 42h` (low, high), then a busy loop of `CX` x `[58c]` counts |
| `speaker_stop` | `5ce4` | restores port `61h` from `CS:[5c90]` |
| `beep` | `5c95` | skipped if `[54d]` != 0; `speaker_start` with divisor `0x500`, `speaker_set_divisor` with `CX` = `0x4000`, `speaker_stop`. About 933 Hz if the PIT input is 1,193,182 Hz (arithmetic, not measured) |
| `tone_sweep` | `5da9` | skipped if `[54d]` != 0. Parameters: `AX` = start divisor, `BX` = end divisor, `CX` = step (signed: `0xffff` = -1), `DX` = number of steps, `BP` = dwell (halved at `5db8`). Programs the PIT once, then moves the divisor between the two ends by `CX` per step (down from `BX` to `AX` and back up, repeating), `DX` steps in total, restoring the speaker at the end |
| `sound_5fa6` | `5fa6` | the lead from the overview: calls `tone_sweep` with `AX`=`0x2f8`, `BX`=`0x320`, `CX`=`0xffff`, `DX`=`0x50`, `BP`=`0xf00` (a warble: the divisor runs from `0x320` down to `0x2f8` and back, one step at a time, until `DX` steps are used, i.e. 80 steps over about 40 divisors); callers `26a5`, `26f2`, `2c3b`, `7335`, `734c` |
| other `tone_sweep` callers | `5e3b`, `5eac`, `5ed7`, `5ef2`, `5fc3`, `5fe0` (wrappers with their own constants), and `5e83`/`5d09`/`5ec7` which program the PIT themselves | the constants, the sequence player and the timing are decoded in [ULTIMAII-sound.md](ULTIMAII-sound.md) |

**Mute:** `[54d]` is the global sound flag. It is flipped (`XOR 0xff`) by **Ctrl-S (`AL` = `0x13`)** inside `get_key` (`4f7b`). The Ctrl-S key is swallowed
(`get_key` returns `AH`=0 and no key). `[54d]` != 0 means sound **off**. Its initial value in the file image is 0 (sound on).

**Game speed (the `06ed` / `delay_loop` pair).** `delay_loop(BX)` busy-waits `word [0x580+BX]` rounds of a 12-count inner loop (`0711`). The table at
`DS:0x580` (20 words, indices 0, 2, ... 0x26) is rebuilt by `06ed` from `[74]` and two constant tables (`[554]`, `[558+i]`): `0` if `[74]` < `[554]`, else `([74] - [554]) * [558+i] / [554]`.
`get_key` changes `[74]` with the extended keys `AX` = `0x7400` (Ctrl+Right: `[74]` -= 0x200 while `>= [554]`) and `0x7300` (Ctrl+Left: `[74]` += 0x200 while `<= 0x3a00`), then calls `06ed`; so
**Ctrl+Left and Ctrl+Right change the game speed**, `reset_timer` (`06ac`) starts at `0xff`. The initial data values are read: `[554]` = `0x068a`, `[74]` = 0 (so `reset_timer` sets `0xff` at start) and the base table `[558..]` = `6, 0x2de, 0x2000, 0x500, 3, 3, 3, 0x500, 0xa, 0x1000, 0x1e0, 0x140, 0x240, 0x200, 0x800, 1, 0, 0, 0, 0` ([ULTIMAII-data.md](ULTIMAII-data.md)); `[58c]` starts at 0 and is filled by `06ed`.
`get_key` also maps Ctrl-E, Ctrl-N and Ctrl-W (`5`, `0xe`, `0x17`) to key 0 (returned as ready, `AX` = `0xff00`), drains the keyboard buffer after every key, and remaps four function-key scan codes with a table at `CS:4f09`
(`48`->`0e`, `50`->`19`, `4d`->`05`, `4b`->`17`: up, down, right and left arrows; see [ULTIMAII-data.md](ULTIMAII-data.md)).

## Open questions and blockers

| # | Question | Why it matters / what is needed |
|---|---|---|
| 1 | `5a64` hangs on `NOT A BLANK PLAYER DISK` | **Decided 2026-12-19 ([U2-01](../decisions/u2.md)):** a hang is always fixed. The check (`544f`: first byte of `PLAYER`, the name, is non-zero) is the floppy original asking for a blank player disk; the port shows the text, returns to the title on a key and never writes the file. Same for `NO CHARACTER ON DISK` and `WRONG DISK` ([bugs 12](../bugs_and_differences.md)). |
| 2 | `PICCAS` / "PLEAD WITH MEDIEVAL KINGS" scene is dead code | Confirmed dead by the missing file and the unconditional `JMP 0519`, and by the owner's DOSBox recording of the demo (2026-12-25): one pass shows exactly five scenes, never this one ([U2-P3](../decisions/u2.md)). The port's five scenes are right. |
| 3 | Real speed curve and tone length in time | **Wait rounds decided 2026-12-19:** calibrated to the Steam DOSBox `cycles=500` like U1 ([difference D13](../bugs_and_differences.md), `BootTiming`). The tone lengths are now modelled as instruction counts at `cycles=500` ([ULTIMAII-sound.md](ULTIMAII-sound.md), difference D29, accepted U2-G2); the audio output remains for U2-G. |
| 4 | Why a new character starts with HP `04xx`, food `04xx` and gold `0400`, and in era 2 | The fields are decoded ([ULTIMAII-state.md](ULTIMAII-state.md)); the choice of starting values is the game's own data, so port them as they are. `[13]` is the avatar or vehicle tile (see the state note). |
| 5 | The message printed by `5a96` when a stat is invalid | **Resolved in U2-C:** the bytes at `5a99` are `07 07 07 00`, three BEL characters. `put_char` writes them with INT 10h `AH=9`, which draws the glyph (CP437 `0x07`) and does not beep, and `5a9e` jumps to `5498`, whose `text_mode` clears the screen at once. There is no visible message and no sound; the port prints the three BELs and restarts (`CharacterGeneration`). |
| 6 | The two floppy-era texts skipped at `5414-543a` and `5a1e-5a58` | Dead code; no action unless a path to them is found. |
| 7 | No EGA/Tandy path | Same as the overview: the title and demo only use CGA 320x200 pictures and the 40x25 text mode. |

## Port notes (facts only)

- The title menu has exactly three working keys (`D`, `P`, `C`); other keys redraw the title.
- `P` with no character waits for ESC and retries forever; the port returns to the title on any key (decision 1 above).
- Pictures are plain 0x4000-byte CGA bank dumps (see [Files: DOS FCB calls](ULTIMAII.EXE.md#files-dos-fcb-calls)); the file must be read through the managed file layer, never from the install directory at test time.
- Stat entry is BCD; keep byte-exact semantics, including the points check order (minimum 10 first, then the points-left subtraction).

## Where it is ported

U2-C (#192) ports everything above except the sound routines (U2-G) and the map load that follows a successful `P` (U2-D). The code is host independent
(`src/WorldDomination.Ultima.Two/Domain`); there is no window yet, so a host drives it by calling `BootSession.Step` once per round of the original's wait loops.

| Piece | Where |
|---|---|
| Intro, title, demo, `P` and `C` screens, restart after save | `Boot/BootSession` (state machine), `Boot/BootScript` (text, positions, picture names, wait lengths) |
| 40x25 text screen (`put_char`, cursor, scroll, BCD print) and the CGA caption layer | `Text/TextScreen` |
| Game speed `[74]`, delay table, Ctrl+Left and Ctrl+Right | `Boot/GameSpeed` |
| `PLAYER GENERATION` form and the new record | `Creation/CharacterGeneration`, `Creation/Bcd` |
| The `PLAYER` file the screens read and write | `Saves/IPlayerFile` (the host implements it over the save folder) |

Timing is kept as the original's own units, not seconds: a wait is `0x6000` (intro) or `0xa000` (demo) rounds of `delay_loop` index `0xa` plus one key poll, and
the hold after the intro picture is 5 rounds of a `0x2c00` count loop plus `delay_loop` index 8 with no key read. The wall-clock length of a round is calibrated to the Steam DOSBox `cycles=500` (`BootTiming`, [difference D13](../bugs_and_differences.md)); at the start speed `0xff` every `delay_loop` table word is 0, so DOS pacing is the key poll and the count loops alone.

Other facts the port relies on, read from the bytes in U2-C:

- A missing `PLAYER` (the FCB open at `5315` fails; a file that opens but is shorter than 0x100 bytes only gets a partial read at `536f` and shows nothing, [bugs 13](../bugs_and_differences.md)) prints `WRONG DISK` (`531b`: a CR, 15 spaces, the text) from the cursor and waits for ESC before it opens
  the file again (`5339-5341`). The port reports a missing file as `IPlayerFile.Read` returning null, shows the same text and returns to the title on a key (a host that wants a first-time player to create a character should answer a missing save with a blank record).
- Reading `PLAYER` (`P` or `C`) overwrites the speed `[74]` with the record's bytes `0x3e`-`0x3f`; `P` then resets it to `0xff` when it is 0 and rebuilds the delay
  table (`07e6-07f0`), while `C` does not rebuild it. The saved record carries the live `[74]` back (`59ff` writes the whole buffer).
- The first Ctrl+Right at the start speed divides with overflow in `06ed` (the original hangs or crashes, confirmed in DOSBox by the owner); the port always fixes it ([bugs 10](../bugs_and_differences.md)).
- Original bugs are ported faithfully by default with one `OriginalBugs` switch each (type-key race shift, name byte 0); crash and hang bugs are always fixed ([U2-01](../decisions/u2.md)).
- Timing: one wait round is 20 instructions plus 28 per delay-loop count (at 2 µs each, `BootTiming`), so at the start speed a text page waits about 0.98 s, a demo scene about 1.6 s and each of the 5 hold rounds about 45.1 ms.