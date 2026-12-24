# GEN.EXE: character generation and selection

**Port status:** main menu, Continue, character creation and the key wait (cursor, type-ahead) work in-process.
Continue starts OUT from the selected numbered save. The evidence below is from `analysis/ghidra-out/GEN.EXE/listing.asm`
and the installed Steam DOS build. The generated exports are local; see
[Ghidra setup](../ghidra-setup.md) to regenerate them.

## Main menu and Continue (assembly-verified)

| Address | Behavior |
|---|---|
| `1000:1853` | Scans the roster, sets graphics, draws the frame, and loops on the menu. Original `argv[1][0]` forces CGA when uppercased to `C`. The port uses the adapter already resolved by the launcher. |
| `1000:06bb` | Draws the title and A/B choices. Input is case-insensitive. `Q` returns to the caller but `191e..192d` loops back to the menu; it is not a quit command here. |
| `1000:13b2` | Opens each of the four numbered files in binary read mode (`DS:048c`), reads **15 bytes** from offset zero into its name buffer at `DS:0d64 + 15 * index`, and marks the slot occupied if open succeeded. `13ff` stores the read result, but the routine never branches on it. No other save fields or record-length checks are used for the roster. |
| `1000:1455` | Prints four numbered rows at column 15, rows 6–9 (0-based), with the slot name only. Missing slots are blank, not compacted. |
| `1000:16dc` | With a nonempty roster, keys `1`–`4` select the corresponding occupied slot immediately (no Enter). Other keys and unavailable slots are ignored, except Esc, which returns to the menu. With zero openable slots, Enter enters creation with index 0 and Esc returns to the menu. |
| `1000:1643` | Passes the video (`C`, `E` or `T`) and **one-based** slot digit to OUT. The port emits `OutHandoff` with the adapter and slot, rereads that slot from the active save directory, and loads the adapter's tiles and map separately from the asset directory. Before the launch it draws the `3ad7` loading frame (`GenBorder.Paint`); nothing in OUT or MONDAIN clears the whole screen, so OUT ([OUT notes](OUT.EXE.md#overworld)) and MONDAIN ([MONDAIN notes](MONDAIN.EXE.md)) both run on top of this frame. |

## Key wait, cursor and type-ahead (assembly-verified)

Every GEN prompt reads its key through `1000:39c5(colour)`. Listing lines are in `analysis/ghidra-out/GEN.EXE/listing.asm`.

| Address | Behavior |
|---|---|
| `1000:39c5` | Loop: call `413c(colour)`; with no key (`AL = 0`) call `3e5e(3)`, with a key call `3e5e(1)`; repeat until a key, then return it. A key is therefore acted on one timer tick after the poll that read it, and a prompt polls again at once after its own work. |
| `1000:3e5e`, `3e77` | Wait N timer ticks: `3e77` hooks INT 1Ch, zeroes `DS:0834` and spins until it reaches N. Ticks are the 18.2 Hz BIOS ticks. |
| `1000:413c` | Stores the colour in `DS:0a2e`, reads the BIOS text cursor (INT 10h AH=3, page 0) into `DS:0a26` (x = column * 8) and `DS:0a28` (y = row * 8), calls `41d5` (draw), then reads one key with INT 21h AH=06. No key: return 0. Extended keys: `4b/4d/48/50` become `01..04`, `3b..44` become `scan + 0x8e`, other scans return 0 (no key). Every other character is returned as read, control characters included (`41ab..41bb`). On a key it calls `4234` (flush), stores 4 in `DS:0a2a` and calls `41d5` once more (the erase). |
| `1000:41d5` | If `DS:0a2e` is 0, return (nothing drawn, `DS:0a2a` unchanged). Else draw the 8-byte shape number `DS:0a2a` from the table at `DS:09fe`: row by row from `y`, the low bit first from `x`, each pixel through `3d61` with colour `DS:0a2e` for a set bit and 0 for a clear bit. It is a plot over the whole 8 x 8 cell, not an XOR. Then `DS:0a2a = (DS:0a2a + 1) & 3`. |
| `DS:09fe` | Five shapes of 8 rows: `66 3c 18 66 66 18 3c 66`, `3c 18 66 24 24 66 18 3c`, `18 66 24 3c 3c 24 66 18`, `66 24 18 18 18 18 3c 66`, and eight zero rows (shape 4, the erase, used only after a key). |
| `1000:3d61` | Pixel plot at (x = `SI`, y = `DI`, colour `DX`) in the active mode: CGA (`DS:082c` = 0) uses `DX & 3`, Tandy `DX & 0xf`, EGA writes through the plane mask. The cell geometry is the same on every adapter: 8 x 8 at (8 * column, 8 * row). |
| `1000:4234` | Reads the BIOS model byte at `F000:FFFE`. If it is `FF` (an original PC) it returns; otherwise it copies the keyboard buffer tail (`0040:001c`) to its head (`0040:001a`), which discards all type-ahead. `4224` (its only other caller) is itself never called. |

Timing and sequence. A prompt's first poll draws at once. Without a key the cursor advances one frame every
3 ticks (about 165 ms): shapes 0, 1, 2, 3, 0, ... (`DS:0a2a` starts at 0). A key is read at a poll; that poll
erases the cell (shape 4 is drawn and the next frame is shape 1), the wait sleeps 1 tick, the key is returned and the
screen changes, and the next prompt polls at once. A prompt that passes colour 0 (the attribute allocation, `10b8`)
draws and advances nothing, so the erase leaves `DS:0a2a` at 4 and the first draw of the next prompt is the blank
shape 4, with shape 1 three ticks later.

Cursor cells (the BIOS cursor the prompt left, `set_cursor(col, row)` has the column first) and colours:

| Prompt | Call | Cell (column, row) | Colour |
|---|---|---|---|
| Main menu | `077b` | 25, 18 (after `Thy choice: `) | `DS:0dac` |
| Race, sex, class | `08ab`, `0a12`, `0b42` | 20, 17 / 19, 17 / 21, 17 | `DS:0dac` |
| Name | `0c6e` | 19 + length, 17 (typing advances it, `0cd0` moves it back) | `DS:0dac` |
| Save Y/N | `0d8c` | 30, 22 (after the 27-character prompt) | `DS:0dac` |
| Allocation | `10b8` | none (colour 0) | |
| Save error | `1396` | 26, 19 (after `Press RETURN`) | `DS:0daa` |
| Replacement | `1584` | 16, 18 | `DS:0dac` |
| Empty roster | `1792` | 33, 13 | `DS:0da6` |
| Roster | `1812` | 29, 16 | `DS:0dac` |

`DS:0da6`, `0daa` and `0dac` are 15, 12 and 11 on EGA and Tandy and 3, 1 and 3 on CGA (`03e9..0454`); the CGA
plot keeps two bits, so 11 plots as 3. The "Insert Ultima I diskette" routine at `15b7` has no caller.

The Y/N confirm (`0d50`) prints the string at `DS:0325`, `Yes` (the data segment holds `Yes` there, verified from
the installed EXE), in `DS:0dac` right after the prompt, so at column 30, row 22, once it has read Y (`0da0..0da8`),
and then returns so the caller writes the file. `N` prints nothing.

The port draws the cursor from `GenText.CursorCell` and `GenCursor`, ticked by `GameRunner.AdvanceGen` on the BIOS
tick clock from the start of the GEN session. `InputRouter` holds a 15-key type-ahead buffer, one key is
read per poll and every other waiting key is dropped (`TryPollGenKey`). The screens that exist only in the port (the
replacement Y/N and the unusable-save list) have no cursor. The port prints `Yes` and redraws one frame before it
writes the save. Only the lit pixels of a cursor shape are drawn; the cell is empty at a prompt, so the black
pixels of the original plot change nothing visible. Uncertain: `4234` flushes only when the model byte is not `FF`;
The Steam `dosboxULTIMA1.conf` sets `machine=svga_s3` (read from the file), whose DOSBox model byte is `FC` (from memory, unchecked), so DOS flushes and the port
always flushes. A Tandy machine type or real PC or Tandy hardware (`FF`) would not flush.

The port does not read `GEN.EXE` at runtime (decision U1-16). Every menu, prompt, label and the race, sex and
class name tables (DS:013c, DS:0160) are ported verbatim into `GenData` (`Domain/Gen/GenData.cs`), each with its
DS offset; the data segment starts `0x4260` bytes into the load image after the `0x200`-byte MZ header. The menu and roster coordinates follow the
listing; the host reuses its existing text renderer, so DOS font and
frame decoration are not pixel-exact.

The port refreshes the roster when entering Continue or Generate rather than caching it
at GEN startup. It deliberately rejects unreadable, wrong-size, or malformed-name
slots instead of enabling them just because DOS could open them. A selectable
slot is exactly 820 bytes and has a printable, nonblank CP437 name terminated
within its 16-byte field (up to 15 display bytes). No gameplay fields are
validated here. If only unusable files are present, it shows their errors and
offers Esc rather than claiming the roster is empty. Continue never writes a save.

## Creation and replacement

- `1000:1423` returns the first unused **zero-based** index (`0`–`3`), or `-1`.
  When full, `1000:14bb` draws the roster and replacement prompt. Keys `1`–`4`
  return `key - '1'`; Esc returns `-1` (`1580..15af`). The port treats
  unusable entries as occupied and asks for explicit Y/N approval after slot
  selection, before beginning creation for that slot. The prompt is bound
  to a full-file fingerprint of the displayed occupant, even if the file
  is malformed. If the contents change, the player must select and confirm
  again. Files that cannot be safely read are not replaceable.
- `1000:106a` initializes six attributes to 10 (`1051..1060`) and the
  allocation pool to 30 (`1082`). BIOS Left/Right/Up/Down scan codes
  `4b/4d/48/50` become `01/02/03/04` (`4180..4194`). Dispatch
  (`10b8..1166`) uses Left to refund and Right to spend between 10 and 25,
  Up/Down to wrap the selected row, Space to accept only at zero, and Esc to return.
- Race (`07e2`) accepts A–D: Int +5, Agi +5, Str +5, or Wis +10 and Str −5.
  Sex (`0995`) accepts A–B. Class (`0a91`) accepts A–D: Str +10 and Agi +10,
  Wis +10, Int +10, or Agi +10. Bonuses are not capped by allocation.
  These prompts and name entry ignore Esc. The bonus tables are `CreationInfo.RaceBonus` and `ClassBonus` (Domain): Human Int +5 `08e0`, Elf Agi +5 `08fa`, Dwarf Str +5 `0914`, Bobbit Wis +10 `092e` and Str -5 `0933`; Fighter Str +10 `0b77` and Agi +10 `0b7c`, Cleric Wis +10 `0b9f`, Wizard Int +10 `0bb9`, Thief Agi +10 `0bd3`. Sex (`0995`) changes no attribute. `GenCreation` applies them and the optional creation info page ([#175](../auto-decisions.md#175-character-creation-info-page)) previews them with the same tables.
- Name entry (`0c2c`) allows up to 14 bytes, no leading space, and Backspace
  or Left to erase. Nonempty Enter terminates the name without clearing the
  unused buffer tail (`0c98`, `0ce6`); the port also requires a nonblank name
  without DEL to match roster validation. The confirmation prompt (`0d50`)
  accepts only Y/N. N jumps back to allocation in the same slot (`13aa`).
- The writer (`12d2..131c`) opens the selected slot in `wb` mode and writes
  `0xb4` bytes from `DS:0a30` and `0x280` bytes from `DS:0ae4`: the record
  header plus 40 objects, exactly 820 bytes. At `131f..135c` it updates the
  in-memory roster. The initializer (`118d..12cf`) includes HP 150, coins
  100, food 200, starting inventory and `(49, 40)`. Object zero starts
  on tile 10, terrain 1, at `(49, 40)`. BSS starts zeroed (`005e..0072`).
  `3ec4` shifts local DOS time bytes independently (hour left 1, minute
  left 2, second left 3; hundredths unchanged), sums the two register
  words, XORs `0x91eb` and masks to `0x0fff`; the caller then adds final
  Wisdom and the zero-based class index.
- Both creation callers return to the menu: `190e` falls through cleanup at
  `1913` and loops to `18ab`; the empty-roster call at `17b5` returns through
  `184e` to the Continue caller at `191b`. `1843` (occupied-slot selection)
  is the only call to `launch_out`. Creation does not launch OUT. Per
  [U1-07](../decisions/u1.md#u1-07-m1-save-storage), the port stages writes
  in the active directory, keeps the previous slot as one `.bak` on success,
  and reports failure without trying another location. If the final rename
  fails after backup publication, the active slot stays intact but the
  `.bak` may already have been refreshed. Cooperating port writers serialize
  writes with a per-directory lock (machine-wide on Windows) and recheck
  the approved contents before backup publication and the final rename.
  If the lock is busy or inaccessible, the save fails without using another
  lock. This is not a guarantee against external concurrent swaps.

Two disposable DOS runs with the same Human Male Fighter, 15 points allocated
to each of Strength and Agility, and the name `Parity` produced 820-byte
records differing only in the seed word (`0x32`). Their final attributes were
35 / 35 / 10 / 10 / 10 / 15. Object zero matched the initializer above, and
the remaining object data was zero. The automated byte-level test constructs
its own fixture from the traced fields and a fixed clock; no DOS saves are
included.

See the [record layout](../formats.md#player-record-player1-4u1-inuseu1-820-bytes)
and [GEN symbols](../symbols/GEN.EXE.csv).
