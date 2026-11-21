# MONDAIN.EXE: final encounter and exits

Code addresses use segment `1000:` unless otherwise noted. Player offsets are relative to the [820-byte record](../formats.md#player-record-player1-4u1-inuseu1-820-bytes).

## Entry and arena

OUT boards time-machine tile 18 and sets vehicle 7. Its Board handler (`118d`) checks the four gem words (`0x4c–0x52`) **after** the boarded-state update and removal of the parked object. All four must be nonzero to launch MONDAIN. Missing a gem prevents the handoff, not necessarily the boarding state change. The shared OUT writer (`1135`) snapshots object count and turn counter.

MONDAIN retains video and slot arguments and reads 820 bytes of `inuse.u1` into `DS:2058` (`2002`). The mode-selected `*MOND.BIN` begins at tile index 10; the `*TILES.BIN` prefix starts at index 1 (`2019–2045`). The prefix is `0xa80` minus one tile (2,624 bytes CGA, 2,560 otherwise), not a full OUT tile bank. The existing MOND file sizes match 19 tiles at the renderer's 64/128-byte strides (`3578`). The 19×9 column-major arena grid at `DS:0194` (`13a3`, `0696`) is separate from the tile graphics and is not read from `NIF.BIN`.

After 1,500 polls with no input, the dispatch loop substitutes Space (`2072–20ac`). Movement checks the destination arena cell and boss position (`0696`). Attacks use directional tracing and a hit roll (`0831`, `0944`). Cast reads the selected spell (`0x2c`) and stock (`0x80` onward) and spends a charge for a stocked nonzero spell before resolving its effect (`0ed3`). Boss HP/form, arena tiles, and encounter flags are local rather than player-record fields.

## Victory and loss

Attacking Mondain or approaching the gem activates the encounter. Proximity covers all eight adjacent cells (`0fc7`). Get (`1057`) requires proximity and an intact gem, removes that arena tile (`1099`), sets the destruction flag (`1096`), and charges three quarters of current HP, truncated for positive HP (`10a4–110b`). This gem is distinct from the four entry gems.

**Victory requires both destroying the gem and defeating Mondain.** With the gem intact, reaching zero boss HP downs him (`19c8`), allowing later regeneration (`186f`). After destroying the gem, defeating him sets the victory flag (`1b29`). Destroying the gem while he is still down also sets it (`1119`).

Victory (`220d` → `1f31`) shows an ending image. The `0x1a40`-byte `NIF.BIN` read (`1f4b–1f53`) and sequential bit expansion (`1e03`) establish a packed 320×168 1-bpp image without a consumed header; within-byte bit order is unverified. The restart prompt leads to an indefinite loop (`1f7e` → `3b67`, loop at `3b71–3b73`). **Victory does not write `inuse.u1` or return to OUT on this path.** The port can represent a terminal outcome without busy-spinning.

With nonpositive HP or food (`2219–222a`), the loss handler zeros both (`138d`), writes all 820 bytes (`1367`), and launches OUT with the original arguments plus `M` (`1380`). If launching returns, it waits and retries. This is a death handoff, not a saved win.

## Asset-free expectations for #17

| Synthetic setup | Expected result |
|---|---|
| Board the time machine with one entry gem missing | No MONDAIN launch or handoff write; do not expect boarding to roll back. |
| Intact arena gem, adjacent player at 100 HP, boss active; Get | Gem removed; HP becomes 25; no victory yet. |
| Boss down, gem intact | No victory. Destroying the gem while he is down wins; destroying it first and then defeating him also wins. |
| Both victory conditions met | Terminal presentation; no `M` handoff or saved victory flag. |
| HP or food nonpositive before victory | Outgoing HP and food both zero; OUT receives `M`. |

Start with the entry gate, bounded arena movement, controlled combat outcomes, gem cost, terminal victory, and loss serialization. Exact command aliases, RNG/timing, full spell effects, graphics packing, and town-tile reachability still need evidence.
