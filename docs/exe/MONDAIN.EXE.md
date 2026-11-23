# MONDAIN.EXE: final encounter and exits

Code addresses use segment `1000:` unless otherwise noted. Player offsets are relative to the [820-byte record](../formats.md#player-record-player1-4u1-inuseu1-820-bytes).

## Entry and arena

OUT boards time-machine tile 18 and sets vehicle 7. Its Board handler (`118d`) checks the four gem words (`0x4c–0x52`) **after** the boarded-state update and removal of the parked object. All four must be nonzero to launch MONDAIN. Missing a gem prevents the handoff, not necessarily the boarding state change. The shared OUT writer (`1135`) snapshots object count and turn counter.

MONDAIN retains video and slot arguments and reads 820 bytes of `inuse.u1` into `DS:2058` (`2002`). The
19×9 column-major arena grid at `DS:0194` (`13a3`, `0696`) is separate from the tile graphics and the ending.
On disk, DS begins at the MZ header length plus `0x5970`: use the difference between the listing's DS
and CS (`1597:0000` and `1000:0000`), not `1597h` paragraphs from the start of the image.

The mode-selected `*MOND.BIN` read starts at tile 10. The size words at `DS:018a` select 704 / 1,408 /
1,408 bytes (11 tiles), **not** the entire 19-tile files on disk. Next, the `*TILES.BIN` read starts at
tile 1 and ends at buffer offset `0xa80` (2,624 bytes CGA, 2,560 otherwise), overwriting all of the first
read (`2019–2045`). Tile zero is cleared at startup. The renderer (`3578`) places 16×16 tiles starting
at pixel (8, 8), with 64/128-byte tile strides and CGA packed pairs, Tandy packed nibbles, or EGA row
plane pairs. The boss is drawn separately from the grid (`13a3`).

After 1,500 polls with no input, the dispatch loop substitutes Space (`2072–20ac`). Movement checks the destination arena cell and boss position (`0696`). Attacks use directional tracing and a hit roll (`0831`, `0944`). Cast reads the selected spell (`0x2c`) and stock (`0x80` onward) and spends a charge for a stocked nonzero spell before resolving its effect (`0ed3`). Boss HP/form, arena tiles, and encounter flags are local rather than player-record fields.

### WinForms key mappings

The executable's table at `CS:20b1` selects the command, and `4aa5` maps the DOS cursor scan codes.
Source inspection confirms the host wiring for the following subset:

| Keys | Action and evidence |
|---|---|
| Arrow keys | Move (`2129` → `0696`); supply a direction at the Attack or directional Cast prompt (`05db`). |
| `A`; `4`, `6`, `8`, `2` | `A` prompts for a direction if the readied weapon has positive range; the digits attack west, east, north, and south directly (`2137–2167` → `0a0d`). |
| `C` | Cast the readied spell (`2179` → `0ed3`). Magic Missile, Create, and Destroy ask for direction when stocked. |
| `G` | Get the encounter gem (`218d` → `1057`). |
| `R`, then `W` / `A` / `S`, then an item letter | Ready a weapon, armour, or spell (`21b6` → `43c8`, `420b`). Only nonzero inventory entries can be selected. |
| Space | Pass (`21eb` → `0551`). |

Escape is accepted as a non-direction reply to an open prompt, not an exit. Other DOS commands are
not mapped to speculative host actions.

## Victory and loss

Attacking Mondain or approaching the gem activates the encounter. Proximity covers all eight adjacent cells (`0fc7`). Get (`1057`) requires proximity and an intact gem, removes that arena tile (`1099`), sets the destruction flag (`1096`), and charges three quarters of current HP, truncated for positive HP (`10a4–110b`). This gem is distinct from the four entry gems.

**Victory requires both destroying the gem and defeating Mondain.** With the gem intact, reaching zero boss HP downs him (`19c8`), allowing later regeneration (`186f`). After destroying the gem, defeating him sets the victory flag (`1b29`). Destroying the gem while he is still down also sets it (`1119`).

Victory (`220d` → `1f31`) shows an ending image. The `0x1a40`-byte `NIF.BIN` read (`1f4b–1f53`)
and sequential bit expansion (`1e03`) establish a packed 320×168 1-bpp image without a consumed header.
The executable's `DS:08bb` mask table supplies the bit order (high bit first in the supported file).
Foreground is index 3 on CGA and 15 otherwise. The restart prompt leads to an indefinite loop
(`1f7e` → `3b67`, loop at `3b71–3b73`). **Victory does not write `inuse.u1` or return to OUT.**

With nonpositive HP or food (`2219–222a`), the loss handler zeros both (`138d`), writes all 820 bytes (`1367`), and launches OUT with the original arguments plus `M` (`1380`). If launching returns, it waits and retries. This is a death handoff, not a saved win.

## Asset-free expectations for #17

| Synthetic setup | Expected result |
|---|---|
| Board the time machine with one entry gem missing | No MONDAIN launch or handoff write; do not expect boarding to roll back. |
| Intact arena gem, adjacent player at 100 HP, boss active; Get | Gem removed; HP becomes 25; no victory yet. |
| Boss down, gem intact | No victory. Destroying the gem while he is down wins; destroying it first and then defeating him also wins. |
| Both victory conditions met | Terminal presentation; no `M` handoff or saved victory flag. |
| HP or food nonpositive before victory | Outgoing HP and food both zero; OUT receives `M`. |

## Port status and remaining parity gaps

Before starting the encounter, the host's bounded asset loader reads through
the arena's equipment pointer tables and uses the DOS read spans for the
two tile banks and ending image. A load failure leaves the departure pending and shows
an error in place; it does not resume OUT. OUT input and timer ticks stay suspended during the encounter.
Victory leaves the ending in the current window. Defeat alone resumes the same OUT session with the typed
death transfer, following a 50-BIOS-tick loss hold (`12ec`). Neither outcome writes a file in the port.

The host uses the DOS local-clock and record seed (`3bcd`, `2051–2058`) and the roll recurrence (`4069`),
but not the exact DOS random-call sequence: idle boss animation calls, sound and retrace waits, and prompt
timing are not reproduced. Main-loop polling uses the nominal unlit three-BIOS-tick cadence and does not
model the gem-lit retrace variant (`1b46`). The arena uses base boss and hazard tiles; DOS intro, flashes,
gem and boss animation, victory prelude, and exact status and prompt layout are not implemented. The host
also omits non-core commands such as Inform, Noise, and Ztats, and the DOS failed-launch retry dialogue.
Town-tile reachability and original end-to-end play have not been validated. Static file and listing
checks plus synthetic fixtures cover the loader, pixels, command boundaries, and transfers.
No DOS runtime comparison or WinForms smoke check was run.

## Player stat words used in combat

The player record is loaded at `DS:2058`, so `DS:2078` is Wisdom (`+0x20`) and `DS:207a` is Intelligence (`+0x22`).
Spell success (`0618`, read at `062b`) is `roll(1..249) < Intelligence + 0xa0` or class 1. Missile damage (`0a7a`, read
at `0a80`) is `roll(2..Intelligence)`. Mondain's resisted cast (`16e0`, `1732–173f`) uses
`(0xc3 - (Wisdom + Intelligence / 2)) * 2`. While the encounter is dormant (`DS:0246` is zero) `186f` draws
`roll(1..200)` first and, below 17, prints the string at `DS:05df`; it then returns without a boss action.
