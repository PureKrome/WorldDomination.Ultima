# SPACE.EXE: flight, combat, and return

Code addresses use segment `1000:` unless otherwise noted. Player offsets are relative to the [820-byte record](../formats.md#player-record-player1-4u1-inuseu1-820-bytes).

## Entry and data

OUT's Board handler (`118d`) boards shuttle tile 17, moves the tile to object entry zero, removes the parked object, and sets vehicle 6. The shared handoff (`1135`) snapshots the active object count and turn counter (`0xaa` and `0xac`), writes `inuse.u1`, and passes the video and roster slot arguments. SPACE reads the record into `DS:5adc` at `3b31`; the slot is retained for the return, not used to open a `PLAYERn.U1` file.

The mode-selected `*SPACE.BIN` and `*FIGHT.BIN` supply 7,296 and 3,192 bytes (`3b49`, `3b61`). The flight renderer (`603e`) uses `0x260`-byte ship type/orientation blocks; the combat renderer (`614e`) uses `0x1c8`-byte frame blocks. Both draw 19 scanlines and select within a block using alignment and video mode. These are sprite banks, not sector maps. The flight renderer also reports overlaps. Exact alignment/mask packing and reachable use of town tiles are open.

Startup (`0d88`) builds a 7×7 sector grid from the player seed (`0x32`) and starts in the center sector. Each `0x3a`-byte sector includes an encounter word, two feature coordinate pairs, and four 12-byte ship slots (local X/Y, type, fuel, shields, orientation). The grid is not serialized.

## Flight and combat

- The loop advances flight/combat and polls for keys (`3c08–3c45`). After 1,500 polls without input it substitutes Space. This is a poll count, not a wall-clock duration. The listing shows an indirect dispatch at `3c80–3c87`.
- Confirmed handlers: scan (`14e5`), change view (`10b3`), navigation/aiming (`1919`), fire (`163c` → `2252`), hyperjump (`2003`). In front view, digits 1–8 set speed at a fuel cost of four times the absolute speed change (`3c68` → `165c`); directional aiming costs two fuel. Hyperjump needs front view and at least 100 fuel and spends 100 on completion. Enemies in the sector prevent switching out of front view.
- Firing requires front view and at least ten fuel. An attempt spends ten even on a miss. A hit uses the current target frame's hit box, removes one enemy, adds 100 XP (display helper caps at 9,999), and increments the persistent vessel count (`2360`, `2368`). Exactly 20 kills triggers the Ace presentation (`236c` → `21fc`). OUT separately requires at least 20 kills **and** 7,000 XP (`4bd6`); no separate Ace flag was found.
- Docking (`3567`) checks readied armor (`0x2e`) before charging 500 coins: armor indices below 4 take the fatal path, and insufficient coins with suitable armor prevents paid service. Payment restores the active ship's fuel and shields before ship selection (`3634–3656`). The two reserve helpers (`0774`, `07ab`) give `(1000,1000)`, `(5000,1000)` and `(2500,5000)` for types 0, 1 and 2 respectively.

## Return to OUT

The flight view calls the collision handler when the renderer reports an overlap (`388c`, `393e–3951`); that handler checks other ship collisions before trying Earth (`3510–3513`). Earth approach (`2731`) needs sector `(3,3)` and both local coordinate deltas from `(60,75)` strictly below 25. A shuttle (ship type 0) lands safely. It copies remaining **shuttle fuel and shields** to record offsets `0xb0/0xb2` (`27be`, `27c4`); SPACE startup restores those words (`0e9a`, `0ea0`). The landing branch does not write overworld X/Y (`0x34/0x36`). A non-shuttle at the same approach clears `0xb0/0xb2` and takes the fatal path, as does the exact-zero shield check at loop entry (`3be1–3bf6`). The low-armor docking fatal branch (`35df–35f8`) does not clear the stored reserve.

The fatal helper (`0f25`) zeros HP and food (`0x16/0x28`). Both routes write all 820 bytes to `inuse.u1` (`0ee8`) and launch OUT with the original arguments plus `S` (`0f01`). If launching returns, the code waits for acknowledgement and retries. Coins (`0x24`), XP (`0x26`), sound (`0x38`), and kills (`0xa6`) can also change. Active ship fuel/shields are otherwise module-local.

## Asset-free expectations for #16

| Synthetic setup | Expected result |
|---|---|
| Front view, fuel 9, fire | No fuel, XP, or kill change. |
| Front view, fuel 10, controlled miss | Fuel reaches zero; XP and kills unchanged. |
| Controlled hit, two enemies, 19 kills and 6,000 XP | Spend ten fuel, one enemy remains, 20 kills and 6,100 XP. Ace presentation fires; OUT's XP condition is unmet. |
| Shuttle at `(60,75)` in sector `(3,3)`, fuel 321, shields 654 | `S` handoff, `0xb0/0xb2` become 321/654, overworld X/Y unchanged by landing. |
| Same approach in another ship | Fatal `S` handoff, HP, food, and `0xb0/0xb2` zero. |

## Provisional port (#16)

- The WinForms host consumes `PendingSpaceDeparture`, pauses OUT's clock, and routes a completed `OutTransfer` back into the same OUT session. Zero startup shields exercise the automatic fatal return; OUT then owns death and resurrection. The host does not start DOS or read or write either save file for the transfer.
- `SpaceSession` owns a copy of all 820 bytes. Domain fixtures drive the digit speed rule, front-view fire, the signed inclusive frame bounds (`2326–234c`), XP and kill persistence, the exact twentieth-kill signal, station service after contact, and the Earth branch after a supplied overlap. The Ace signal does not replace OUT's XP gate. The tests supply frame bounds, current encounter count, and flight position; those inputs are not yet generated by the host.
- A nonfatal boarding opens a diagnostic SPACE screen with reserve values, not a playable flight view. No guessed controls or synthetic route to Earth are offered in the host. The listing shows the direct digit test but skips the jump-table data and case bodies after `3c87`; the remaining key bytes and aliases are not established from that export. Native sprite rendering, mask/overlap decoding, sector/encounter generation and timing, steering, hyperjump/scan, enemy behavior, docking selection, collision ordering outside the Earth branch, and Ace presentation are still open. No live DOS or host playthrough was performed.
