# GEN.EXE: character generation and selection

**Port status:** main menu, Continue, and character creation work in-process.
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

The port does not read `GEN.EXE` at runtime (decision U1-16). Every menu, prompt, label and the race, sex and
class name tables (DS:013c, DS:0160) are ported verbatim into `GenData` (`Domain/Gen/GenData.cs`), each with its
DS offset; the data segment starts `0x4260` bytes into the load image after the `0x200`-byte MZ header. The menu and roster coordinates follow the
listing; the host reuses its existing text renderer, so DOS font, cursor and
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
  These prompts and name entry ignore Esc.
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
  [U1-07](../decisions.md#u1-07-m1-save-storage), the port stages writes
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
