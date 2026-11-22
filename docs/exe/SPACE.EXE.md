# SPACE.EXE: flight, combat, and return

Code addresses use segment `1000:` unless otherwise noted. Player offsets are relative to the [820-byte record](../formats.md#player-record-player1-4u1-inuseu1-820-bytes).

## Entry and data

OUT's Board handler (`118d`) boards shuttle tile 17, moves the tile to object entry zero, removes the parked object, and sets vehicle 6. The shared handoff (`1135`) snapshots the active object count and turn counter (`0xaa` and `0xac`), writes `inuse.u1`, and passes the video and roster slot arguments. SPACE reads the record into `DS:5adc` at `3b31`; the slot is retained for the return, not used to open a `PLAYERn.U1` file.

The mode-selected `*SPACE.BIN` and `*FIGHT.BIN` supply 7,296 and 3,192 bytes (`3b49`, `3b61`). These are sprite banks, not sector maps. Flight (`603e`) selects `0x260 * (4 * shipType + orientation)` and a pre-shifted slice; combat (`614e`) uses `0x1c8`-byte frame blocks. Both draw 19 scanlines. For flight, CGA selects `(x & 3) * 152` and writes eight bytes per visible row; Tandy selects `(x & 1) * 304` and writes sixteen. These values follow `DS:12fe`, `130a`, and `1310`. Rows outside 18–141 are skipped without shifting the source. In packed modes a bytewise AND with the old screen reports overlap before XOR draws or erases. The EGA branch uses four bytes per row and eight phases, but its latch/read-plane semantics are not ported.

Startup (`0d88`) builds a 7×7 sector grid from the player seed (`0x32`) and starts in the center sector. Each `0x3a`-byte sector includes an encounter word, two feature coordinate pairs, and four 12-byte ship slots (local X/Y, type, fuel, shields, orientation). The grid is not serialized.

## Flight and combat

- The loop advances flight/combat and polls for keys (`3c08–3c45`). After 1,500 polls without input it substitutes Space. This is a poll count, not a wall-clock duration. Flight mode asks for two timer callbacks per poll (`3c29` → `5b6d`, which temporarily hooks INT `1c`). Front view skips this particular wait.
- Confirmed handlers: scan (`14e5`), change view (`10b3`), navigation/aiming (`1919`), fire (`163c` → `2252`), hyperjump (`2003`). In front view, digits 1–8 set speed at a fuel cost of four times the absolute speed change (`3c68` → `165c`); directional aiming costs two fuel. Hyperjump needs front view and at least 100 fuel and spends 100 on completion. Enemies in the sector prevent switching out of front view.
- Firing requires front view and at least ten fuel. An attempt spends ten even on a miss. A hit uses the current target frame's hit box, removes one enemy, adds 100 XP (display helper caps at 9,999), and increments the persistent vessel count (`2360`, `2368`). Exactly 20 kills triggers the Ace presentation (`236c` → `21fc`). OUT separately requires at least 20 kills **and** 7,000 XP (`4bd6`); no separate Ace flag was found.
- Docking (`3567`) checks readied armor (`0x2e`) before charging 500 coins: armor indices below 4 take the fatal path, and insufficient coins with suitable armor prevents paid service. Payment restores the active ship's fuel and shields before ship selection (`3634–3656`). The two reserve helpers (`0774`, `07ab`) give `(1000,1000)`, `(5000,1000)` and `(2500,5000)` for types 0, 1 and 2 respectively.

### DOS keys

Read-only MZ inspection supplies the 26 key/near-target pairs at `CS:3c8c`. The header's paragraph count at file offset `0x08` gives a `0x200` load-image offset for this executable; use that bias when disassembling with Rizin in raw-file mode (`io.va=false`, x86/16-bit). For example, the skipped case bodies start at file offset `0x3ef4`. The jump cases match the generated listing's known handler entries. The keyboard reader (`6a3f`) translates extended arrow scan bytes to 1–4; `5627` folds ASCII lowercase only.

| Key | Case address and action |
|---|---|
| Left / Right / Up / Down (`01`–`04`) | `3cf4` → `1919`; rotate left/right, apply forward/reverse thrust in flight view, or aim in front view. |
| `1`–`8` | `3c49`–`3c68` before the table; speed only in front view. Not arrow aliases. |
| `F`, `H`, `I` | `3d1e` fire, `3d28` hyperjump, `3d2d` scan. |
| `N`, `V`, `Z` | `3d40` toggle sound, `3d63` change view, `3d6d` show stats. |
| Space, Escape | `3d87` pass handler (`1a97`); `3d8c` sets `DS:01f4` then invokes `0f0e`. Escape is not a landing command. |
| `A B C D E G K O Q R S T U X` | Command-specific rejection handlers (`19d3`–`1a89`), not aliases; `Q` does not save. |
| Other bytes | `3d92` default rejection; zero means no key at the poll site. |

### Flight-view update

The shuttle starts at local `(260,90)` in sector `(3,3)`, facing left at rest (`0e95–0eb2` and initialized `DS:0128/012a`, `01ee/01f0`). The stored front-speed word starts at 5; entering front view recomputes it from velocity (`111f–11b3`). Rotation costs two fuel and clears exhaust without changing velocity. Up and Down cost five, change the velocity component by one along or against the heading, and clamp each component to ±9. Up adds ten exhaust polls; Down clears exhaust. Partial fuel pays what is available; exact zero blocks the key but not coasting (`16d3–1911`). At a matched berth (`3741` compares X, Y and orientation), non-reverse steering instead damages shields by `floor(shields/4) + 5` for nonnegative shields before spending fuel. The fatal call on that path preserves the stored shuttle reserve.

The flight poll erases the old sprite (`38e3–38fd`), processes the old exhaust, updates local coordinates, and redraws the ship (`3900–394a`). Local X wraps across inclusive `[20,275]`; Y across `[10,130]`. Overshoot is discarded; this wrap does not change sectors. The new sprite's overlap branches to `350a`; only without overlap does the poll test berth contact (`3951–3965`). Earth is not a ship sprite: it is drawn at `(60,75)` by `0524` from an 18-row × 21-column word pattern at `DS:07fa`. Redrawing and collision must share the same surface, including other sector scenery and parked ships (`259e–2656`).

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
- The Domain now has DOS byte decoding, flight-view steering and coasting, and a CGA/Tandy packed ship overlay tested with synthetic bytes. These are not yet a playable host loop. A nonfatal boarding still opens the existing diagnostic screen. No gameplay keys or synthetic route to Earth are offered there.
- The .NET 11 solution build, including WinForms, and 47 focused SPACE tests passed. This validates the build and synthetic fixtures, not a WinForms or DOS playthrough.
- The next playable slice needs a runtime asset reader plus the Earth and other scenery draw paths (`0425`, `04ca`, `0524`), sector and berth generation (`09af`), and the complete flight poll (`386b`), including old/new exhaust on the shared surface (`3109`), the pre-Earth feature collision (`2665`), and the post-miss berth check (`3741`). Wire host timing and real inputs only once those stages work together. EGA overlay, front-view transitions/combat polls, sector transfers and encounters, scan/hyperjump, docking selection, and Ace presentation are also not implemented. No live DOS or host playthrough was performed.
