# GEN.EXE: character generation and selection

**Port status:** main menu and Continue work in-process; creation and OUT are
explicit placeholders. The evidence below is from `analysis/ghidra-out/GEN.EXE/listing.asm`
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
| `1000:1643` | Passes the video (`C`, `E` or `T`) and **one-based** slot digit to OUT. The port emits `OutHandoff` with the adapter and slot and stops at an OUT placeholder. |

The port reads menu strings from the local `GEN.EXE` as data. The supported
Steam layout has a `0x200`-byte MZ header and initialized data starting
`0x4260` bytes into the load image. The menu and roster coordinates follow the
listing; the host reuses its existing text renderer, so DOS font, cursor and
frame decoration are not pixel-exact.

The port refreshes the roster when entering Continue rather than caching it
at GEN startup. It deliberately rejects unreadable, wrong-size, or malformed-name
slots instead of enabling them just because DOS could open them. A selectable
slot is exactly 820 bytes and has a printable, nonblank CP437 name terminated
within its 16-byte field (up to 15 display bytes). No gameplay fields are
validated here. If only unusable files are present, it shows their errors and
offers Esc rather than claiming the roster is empty. It never writes a save.

## Creation and replacement (partly traced; not ported)

- `1000:1423` returns the first unused **zero-based** index (`0`–`3`), or `-1`.
  When full, `1000:14bb` draws the roster and replacement prompt. Keys `1`–`4`
  return `key - '1'`; Esc returns `-1` (`1580..15af`).
- `1000:106a` initializes six attributes to 10 (`1051..1060`) and the
  allocation pool to 30 (`1082`). Its key dispatch and stat update path
  (`10b8..1166`) still need a complete trace of bounds and navigation.
  The accepted allocation path then calls race (`07e2`), sex (`0995`), class
  (`0a91`), name (`0c2c`), and confirmation (`0d50`) in that order.
  Race/class bonuses and cancellation within these screens need verification.
- The writer (`12d2..131c`) opens the selected slot in `wb` mode and writes
  `0xb4` bytes from `DS:0a30` and `0x280` bytes from `DS:0ae4`: the record
  header plus 40 objects, exactly 820 bytes. At `131f..135c` it updates the
  in-memory roster. The preceding initialization sets HP 150, coin word
  100, food word 200, and initial coordinates `(49, 40)`; the complete
  initializer, RNG seed and object data still need validation against saves
  created in a disposable copy of the original game.
- Both creation callers return to the menu: `190e` falls through cleanup at
  `1913` and loops to `18ab`; the empty-roster call at `17b5` returns through
  `184e` to the Continue caller at `191b`. `1843` (occupied-slot selection)
  is the only call to `launch_out`. Creation does not launch OUT.

See the [record layout](../formats.md#player-record-player1-4u1-inuseu1-820-bytes)
and [GEN symbols](../symbols/GEN.EXE.csv).
