# SPACE.EXE: flight, combat, and return

Code addresses use segment `1000:` unless otherwise noted. Player offsets are relative to the [820-byte record](../formats.md#player-record-player1-4u1-inuseu1-820-bytes).

## Entry and data

OUT's Board handler (`118d`) boards shuttle tile 17, moves the tile to object entry zero, removes the parked object, and sets vehicle 6. The shared handoff (`1135`) snapshots the active object count and turn counter (`0xaa` and `0xac`), writes `inuse.u1`, and passes the video and roster slot arguments. SPACE reads the record into `DS:5adc` at `3b31`; the slot is retained for the return, not used to open a `PLAYERn.U1` file.

The mode-selected `*SPACE.BIN` and `*FIGHT.BIN` supply 7,296 and 3,192 bytes (`3b49`, `3b61`). These are sprite banks, not sector maps. Flight (`603e`) selects `0x260 * (4 * shipType + orientation)` and a pre-shifted slice; combat (`614e`) uses `0x1c8`-byte frame blocks. Both draw 19 scanlines. For flight, CGA selects `(x & 3) * 152` and writes eight bytes per visible row; Tandy selects `(x & 1) * 304` and writes sixteen. These values follow `DS:12fe`, `130a`, and `1310`. Rows outside 18–141 are skipped without shifting the source. In packed modes a bytewise AND with the old screen reports overlap before XOR draws or erases. The EGA flight branch uses four bytes per row and eight phases with one bit per sprite pixel. The port checks plane zero for the read (`6136`, default EGA read map) and XORs the mask across all four planes (`60a8–60bb`, `6137–6149`).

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

The flight poll erases the old sprite (`38e3–38fd`), processes the old exhaust, updates local coordinates, and redraws the ship (`3900–394a`). Local X wraps across inclusive `[20,275]`; Y across `[10,130]`. Overshoot is discarded; this wrap does not change sectors. The new sprite's overlap branches to `350a`; only without overlap does the poll test berth contact (`3951–3965`). Exhaust uses XOR pixels with separate patterns for each ship and heading (`3109` → `281f`, `2b7b`, `2ec1`, then `27ee` → `68f8`); remove the old plume before testing overlap and draw the new one afterward.

The center sector is overwritten after seeded generation (`0ddd–0eb2`), so its scene does not depend on the seed. Earth at `(60,75)`, the first feature at `(140,70)`, and the station at `(200,100)` use word patterns at `DS:07fa`, `022e`, and `04da` respectively (`0524`, `0425`, `04ca`). In the supported MZ, DS begins at file offset `0x74d0` (entry data paragraph `0x72d` plus the `0x200` header). The port reads these patterns, not pre-rendered images, into the same surface as sprites and exhaust. The center starts with ships of types 2 and 1 parked at berth indices 3 and 0; the active shuttle occupies slot 2, and slot 3 remains empty. The berth X/Y offsets are ship-type-specific words at `DS:0aee`/`0b06` (`07e2`, `0838`); `063a` maps each side to an inward heading. Selection (`37e0`) looks up the ship at the chosen berth by position; reverse thrust disengages without the berth steering penalty.

## Return to OUT

The flight view calls the collision handler when the renderer reports an overlap (`388c`, `393e–3951`); `2665` checks proximity to the first feature before `2731` tries Earth. If neither applies, `350a` damages shields and reverses both velocity components if the ship survives. Earth approach needs sector `(3,3)` and both local coordinate deltas from `(60,75)` strictly below 25. A shuttle (ship type 0) lands safely. It copies remaining **shuttle fuel and shields** to record offsets `0xb0/0xb2` (`27be`, `27c4`); SPACE startup restores those words (`0e9a`, `0ea0`). The landing branch does not write overworld X/Y (`0x34/0x36`). A non-shuttle at the same approach clears `0xb0/0xb2` and takes the fatal path, as does the exact-zero shield check at loop entry (`3be1–3bf6`). The low-armor docking fatal branch (`35df–35f8`) does not clear the stored reserve.

The fatal helper (`0f25`) zeros HP and food (`0x16/0x28`). Both routes write all 820 bytes to `inuse.u1` (`0ee8`) and launch OUT with the original arguments plus `S` (`0f01`). If launching returns, the code waits for acknowledgement and retries. Coins (`0x24`), XP (`0x26`), sound (`0x38`), and kills (`0xa6`) can also change. Active ship fuel/shields are otherwise module-local.

### Original DOS runtime landing evidence

The #16 follow-up supplied four original DOS replays. In center sector `(3,3)`, the shuttle started at local `(260,90)` facing left with 321 fuel and 654 shields. It flew around the blocker via `(260,30)`, `(92,30)`, and `(92,75)`, then landed at local `(80,75)`.

Comparing the SPACE entry and landing-return records, only the shuttle fuel word (`0xb0`) changed, from 321 to 248. Shields stayed at 654, overworld coordinates at `(48,11)`, and HP/food at 300/500. The numbered player slot was unchanged in all four replays. These record comparisons apply to DOS only.

## Asset-free expectations for #16

| Synthetic setup | Expected result |
|---|---|
| Front view, fuel 9, fire | No fuel, XP, or kill change. |
| Front view, fuel 10, controlled miss | Fuel reaches zero; XP and kills unchanged. |
| Controlled hit, two enemies, 19 kills and 6,000 XP | Spend ten fuel, one enemy remains, 20 kills and 6,100 XP. Ace presentation fires; OUT's XP condition is unmet. |
| Shuttle at `(60,75)` in sector `(3,3)`, fuel 321, shields 654 | `S` handoff, `0xb0/0xb2` become 321/654, overworld X/Y unchanged by landing. |
| Same approach in another ship | Fatal `S` handoff, HP, food, and `0xb0/0xb2` zero. |

## Playable center-sector flight (#16)

- Board with `B` in OUT. Left/Right rotate the ship without turning its velocity; Up thrusts and Down applies reverse thrust. Space passes, and `N` toggles the record's sound setting (SPACE audio is not ported). Escape does not land or return. Thrust toward Earth to land the shuttle through actual sprite overlap; there is no destination shortcut. Docking waits for matching position and heading without overlap. After successful service, Down backs out only after a valid `1`–`4` selection of an occupied berth.
- WinForms samples a queued key after the scene update and dispatches it after two BIOS timer callbacks. No input for 1,500 flight polls invokes Pass. The host uses its existing font and adds an arrow-key hint; DOS text, acknowledgement/presentation timing, and sound are not reproduced exactly.
- OUT remains paused until a typed `OutTransfer` returns, including the asset-free zero-shield path. The same OUT session owns death and resurrection after a fatal return. Missing/unsupported assets show an error and leave the departure pending. No DOS process, numbered save access, or `inuse.u1` access is involved in the handoff.
- Build and synthetic verification of `30f32b7`: Windows SDK 11.0.100 Debug and Release solution builds and 109 focused tests (SPACE, OUT trade/boarding, and MONDAIN) passed. Synthetic tests fly from boarding through overlap to OUT and drive berth contact and ship selection. A separate read-only geometry check using the local CGA/EGA/Tandy banks found a steered approach whose first overlap is Earth on all three.

### Independent WinForms CGA landing smoke

Two runs on `30f32b7` continued slot 4 through GEN, boarded with `B` in OUT, and coasted via `(260,30)`, `(92,30)`, and `(92,75)`. The last rendered flight position was `(81,75)`; the next step landed. The observed SPACE status was 248 fuel and 654 shields, and both runs resumed OUT in the same window on slot 4. No write to the numbered slot, its backup, or `inuse.u1` was observed. The returned record was not inspected in memory, so the DOS byte comparison above is not a WinForms assertion.

These were map-view landing runs on the parent, not cockpit or combat smoke tests.

### Front view and combat layer (#16)

- `V` enters the cockpit unless the ship is at a matched berth or has no fuel. Entry speed is the ceiling of the velocity magnitude, clamped to 1–8; a stationary ship picks up one unit in its heading. Returning with `V` rescales the map velocity with the signed word arithmetic at `0ffd`–`10b2`. The map position stays fixed during front polls. Arrow keys start continuous four-pixel aim movement until another direction, the viewport edge, or Pass; Space resets the crosshair and stops aim drift (`1919`, `1a97`, `1c2a`).
- `3330` advances 40 stars and the crosshair before waiting for the speed-indexed retraces at `DS:0c9e`. The target then moves away from the aim, advances or wraps its frame via the DOS random routine (`5fff`), and may fire (`31d7`); the damaging quadrant deducts up to 321 shields. DOS delays the attack by two BIOS callbacks before damage and keyboard sampling. WinForms uses the retrace counts against a nominal 60 Hz stopwatch clock, quantized by its UI timer, and the existing BIOS clock for attack/Ace delays.
- The `614e` assembly takes **four** arguments, including draw versus erase. Each of seven 456-byte frames has 19 rows in each phase: CGA 4 phases × 6 row bytes, EGA 8 × 3, and Tandy 2 × 12 (`DS:1318/1324/132a`). Packed video uses OR to draw and AND with an inverted mask to erase; EGA computes the same operation from the plane-zero read with all planes enabled for the write. The live frame's signed inclusive bounds come from four word tables at `DS:01f6/0204/0212/0220`, not sprite pixels. The original frame zero has top 5 and bottom 4: it draws but cannot be hit (`2326–234c`). `F` uses the current frame and crosshair, charges ten fuel even on a miss, and on a hit updates the same record that returns to OUT.
- The twentieth kill flushes input, waits five BIOS callbacks, then flushes again and consumes a fresh acknowledgement key or returns after 10,001 empty probes (`21fc` → `6b27` / `0f3b`). WinForms lets the message loop deliver fresh input after the second flush, then batches the bounded nonblocking probes on the next timer callback. This preserves the input order and limit, not the duration of the DOS busy loop.
- Startup clears the center encounter word at `DS:2c30` (`0ddd–0deb`). The Windows player can switch views, aim, set speed, fire, and return to the center-sector map, but cannot reach an enemy sector in this layer. The internal encounter-entry seam spawns the destination's target before the first front poll, following `1e1c` → `254b`. Synthetic tests use it without a debug spawn command. They exercise real target drawing and hit testing, attack timing and fatal transfer, and an Ace kill followed by overlap-driven Earth landing and record persistence.
- A headless read-only check passed the original `SPACE.EXE` and both matching sprite banks through the production loader for CGA, EGA, and Tandy. This verifies asset acceptance, not adapter display or an interactive fight.

### Remaining acceptance and stack

1. Extend Windows smoke beyond the CGA landing route: check EGA/Tandy display and input, compare the returned in-memory record (including OUT position, turn and shuttle reserves), and verify real docking contact, selection, and fatal paths. Do not use a live save.
2. Add the rest of the seeded grid (`09af`/`0d88`), sector travel, scan (`14e5`), hyperjump (`2003`), and docking outside the center. Verify a full genuine combat-to-OUT rescue progression, including both of OUT's gates (at least 20 kills and 7,000 XP). `H`, `I`, and `Z` remain unported.
3. Compare against a DOS capture for the adapter palettes, front frame layering and UI cadence. The port uses the WinForms font and a shortened Ace panel, shows the player beam until the next front poll rather than following DOS sound-dependent timing, and does not reproduce SPACE audio.

#### Source and evidence dependencies

| Follow-up | Existing port seams | DOS evidence to use |
|---|---|---|
| Grid and sector travel (on top of front view) | Replace center-only state in `Domain/Space/SpaceFlightSession.cs` and `SpaceFlightSession.Station.cs` with sector-owned features, encounter count, and ship slots. Reuse the flight surface and berth tables in `SpaceFlightScene.cs`/`SpaceAssets.cs`; keep `SpaceFlight.Advance` local wrapping separate from travel. Preserve `OutTransfer` and the gate in `Domain/Out/OutSession.Campaign.cs` (`RescuePrincess`). | Grid seed/override `0d88`, generation order and spawn checks `09af`, RNG `5803`/`5fff` (use the 16-bit assembly at `6006–6033`, not the decompiler's rotate expression). `DS:26c0` stores sectors (`X * 0x196 + Y * 0x3a`), with slot entries beginning at `+0x0a`. Hyperjump `2003` calls front poll `3330` during the jump, then `1e1c` moves by velocity signs (heading fallback at rest), wraps the 7×7 grid, transfers the active slot to the destination, resets local position to `(260,90)` and initializes its encounter via `254b` when needed. Use `14e5`/`142b` for scan, `259e` for redraw, `3741`/`3567`/`37e0` for docking, and OUT `4bd6` for the unchanged rescue gate. |

Use the local SPACE listing and read-only MZ inspection for these addresses. Before claiming parity, capture original runtime traces of front-view entry and exit, hit/miss and enemy attack timing, a seeded grid and hyperjump including an encounter, and return to OUT with durable kills/XP. Combat poll pacing must not be inferred from the flight wait alone. No original assets or exports belong in fixtures.
