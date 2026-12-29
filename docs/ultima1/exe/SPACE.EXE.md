# SPACE.EXE: flight, combat, and return

Code addresses use segment `1000:` unless otherwise noted. Player offsets are relative to the [820-byte record](../formats.md#player-record-player1-4u1-inuseu1-820-bytes). Function names: [../symbols/SPACE.EXE.csv](../symbols/SPACE.EXE.csv).

## Entry and data

OUT's Board handler (`118d`) boards shuttle tile 17, moves the tile to object entry zero, removes the parked object, and sets vehicle 6. The shared handoff (`1135`) snapshots the active object count and turn counter (`0xaa` and `0xac`), writes `inuse.u1`, and passes the video and roster slot arguments. SPACE reads the record into `DS:5adc` at `3b31`; the slot is retained for the return, not used to open a `PLAYERn.U1` file.

The mode-selected `*SPACE.BIN` and `*FIGHT.BIN` supply 7,296 and 3,192 bytes (`3b49`, `3b61`). These are sprite banks, not sector maps. Flight (`603e`) selects `0x260 * (4 * shipType + orientation)` and a pre-shifted slice; combat (`614e`) uses `0x1c8`-byte frame blocks. Both draw 19 scanlines. For flight, CGA selects `(x & 3) * 152` and writes eight bytes per visible row; Tandy selects `(x & 1) * 304` and writes sixteen. These values follow `DS:12fe`, `130a`, and `1310`. Rows outside 18–141 are skipped without shifting the source. In packed modes a bytewise AND with the old screen reports overlap before XOR draws or erases. The EGA flight branch uses four bytes per row and eight phases with one bit per sprite pixel. The port checks plane zero for the read (`6136`, default EGA read map) and XORs the mask across all four planes (`60a8–60bb`, `6137–6149`).

Startup (`0d88`) builds a 7×7 sector grid from the player seed (`0x32`) and starts in the center sector. Each `0x3a`-byte sector includes an encounter word, two feature coordinate pairs, and four 12-byte ship slots (local X/Y, type, fuel, shields, orientation). The grid is not serialized.

## Flight and combat

- The loop advances flight/combat and polls for keys (`3c08–3c45`). After 1,500 polls without input it substitutes Space. This is a poll count, not a wall-clock duration. Flight mode asks for two timer callbacks per poll (`3c29` → `5b6d`, which temporarily hooks INT `1c`). Front view skips this particular wait.
- Confirmed handlers: scan (`14e5`), change view (`10b3`), navigation/aiming (`1919`), fire (`163c` → `2252`), hyperjump (`2003`). In front view, digits 1–8 set speed at a fuel cost of four times the absolute speed change (`3c68` → `165c`); directional aiming costs two fuel. Hyperjump needs front view and at least 100 fuel and spends 100 on completion. Enemies in the sector prevent switching out of front view.
- Firing requires front view and at least ten fuel. An attempt spends ten even on a miss. A hit uses the current target frame's hit box, removes one enemy, adds 100 XP (display helper caps at 9,999), and increments the persistent vessel count (`2360`, `2368`). Exactly 20 kills triggers the Ace presentation (`236c` → `21fc`). In OUT, at least 20 kills **and** 7,000 XP before the rescue payout are required for the time-machine reward, not for rescuing the princess (`4bd6`). No separate Ace flag was found.
- Docking (`3567`) checks readied armor (`0x2e`) before charging 500 coins: armor indices below 4 take the fatal path, and insufficient coins with suitable armor prevents paid service. Payment restores the active ship's fuel and shields before ship selection (`3634–3656`); once any ship choice ends, `3567` redraws Fuel and Shld and `63f9` caps the coins at 9999 and prints them at (36,24). No message mentions the fee. The two reserve helpers (`0774`, `07ab`) give `(1000,1000)`, `(5000,1000)` and `(2500,5000)` for types 0, 1 and 2 respectively.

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
| Controlled hit, two enemies, 19 kills and 6,000 XP | Spend ten fuel, one enemy remains, 20 kills and 6,100 XP. Ace presentation fires; the XP threshold for OUT's time-machine reward is unmet. |
| Shuttle at `(60,75)` in sector `(3,3)`, fuel 321, shields 654 | `S` handoff, `0xb0/0xb2` become 321/654, overworld X/Y unchanged by landing. |
| Same approach in another ship | Fatal `S` handoff, HP, food, and `0xb0/0xb2` zero. |

## Playable center-sector flight (#16)

- The port never reads `SPACE.EXE` at runtime (U1-16). Every value it used from the data segment is ported into source: the
  texts and name tables through the Ztats texts (`DS:2640`) in `SpaceTexts`, and the retrace table, berth offsets, fighter hit boxes,
  cursor frames and the three scenery patterns in `SpaceData`. Only the two DOS sprite-bank files are loaded.
- Every message text is a constant in `SpaceTexts`, ported from the NUL-terminated string at its `DS` offset (U1-16). Commands print inline (`535e`) or end the line (`5b4c`, which also returns the cursor to column 1): `V` prints
  `View` (`DS:0b36`) then the refusal lines or an empty line end; `I` prints `Inform and Search` (`DS:0ba5`) and ends the line when
  a key closes the scan; digits print `Speed ` and the number then `Not enough fuel!` if unpaid; arrows print the name from the
  `DS:01c4` (flight) or `DS:01e4` (front) table; `H` prints `HyperJump`, the dots and `Lightspeed!`, then moves the cursor to column
  10 so the padded `DS:0cf6` text overwrites both; `N` prints `Noise ` and `on` or `off`; a space prints `Pass` (flight) or
  `Center` (front; `1a97` branches on `DS:01f2`, `0c86` Pass when it is 0). The berth side is the `DS:0e18` table entry for the chosen arrow.
- Board with `B` in OUT. Left/Right rotate the ship without turning its velocity; Up thrusts and Down applies reverse thrust. Space passes, and `N` toggles the record's sound setting (`3983`). Escape does not land or return. Thrust toward Earth to land the shuttle through actual sprite overlap; there is no destination shortcut. Docking waits for matching position and heading without overlap. After successful service, choose the ship with the arrow key for its berth side (`3567` reads bytes 1–4 through `62af`) if prompted, then use Down to back out. If no other ship is parked there, use Down directly.
- The host samples a queued key after the scene update and dispatches it after two BIOS timer callbacks. No input for 1,500 flight polls invokes Pass. The host uses its existing font and adds an arrow-key hint; sounds play on the host speaker path (see [Sound](#sound-5d26-and-the-effect-table-76)). DOS message texts are in [Messages and the text log](#messages-and-the-text-log-78).
- OUT remains paused until a typed `OutTransfer` returns, including the zero-shield start (`3bde-3bf6`: `redraw_view`, `show_fuel`, `show_shields`, `fatal_return`), which still builds the cockpit and paints it with the HP/food readout once before the handoff ([D8](../bugs_and_differences.md)). The same OUT session owns death and resurrection after a fatal return. Missing/unsupported assets show an error and leave the departure pending. No DOS process, numbered save access, or `inuse.u1` access is involved in the handoff.
- Build and synthetic verification of `30f32b7`: Windows SDK 11.0.100 Debug and Release solution builds and 109 focused tests (SPACE, OUT trade/boarding, and MONDAIN) passed. Synthetic tests fly from boarding through overlap to OUT and drive berth contact and ship selection. A separate read-only geometry check using the local CGA/EGA/Tandy banks found a steered approach whose first overlap is Earth on all three.

### Independent WinForms CGA landing smoke (WinForms host, before #155)

Two runs on `30f32b7` continued slot 4 through GEN, boarded with `B` in OUT, and coasted via `(260,30)`, `(92,30)`, and `(92,75)`. The last rendered flight position was `(81,75)`; the next step landed. The observed SPACE status was 248 fuel and 654 shields, and both runs resumed OUT in the same window on slot 4. No write to the numbered slot, its backup, or `inuse.u1` was observed. The returned record was not inspected in memory, so the DOS byte comparison above is not a WinForms assertion.

These were map-view landing runs on the parent, not cockpit or combat smoke tests.

### Front view and combat layer (#16)

- `V` enters the cockpit unless the ship is at a matched berth or has no fuel. Entry speed is the ceiling of the velocity magnitude, clamped to 1–8; a stationary ship picks up one unit in its heading. Returning with `V` rescales the map velocity with the signed word arithmetic at `0ffd`–`10b2`. The map position stays fixed during front polls. Arrow keys start continuous four-pixel aim movement until another direction, the viewport edge, or Pass; Space resets the crosshair and stops aim drift (`1919`, `1a97`, `1c2a`).
- `3330` advances 40 stars and the crosshair before waiting for the speed-indexed retraces at `DS:0c9e`. The target then moves away from the aim, advances or wraps its frame via the DOS random routine (`5fff`), and may fire (`31d7`); the damaging quadrant deducts up to 321 shields. DOS delays the attack by two BIOS callbacks before damage and keyboard sampling. WinForms uses the retrace counts against a nominal 60 Hz stopwatch clock, quantized by its UI timer, and the existing BIOS clock for attack/Ace delays.
- The `614e` assembly takes **four** arguments, including draw versus erase. Each of seven 456-byte frames has 19 rows in each phase: CGA 4 phases × 6 row bytes, EGA 8 × 3, and Tandy 2 × 12 (`DS:1318/1324/132a`). Packed video uses OR to draw and AND with an inverted mask to erase; EGA computes the same operation from the plane-zero read with all planes enabled for the write. The live frame's signed inclusive bounds come from four word tables at `DS:01f6/0204/0212/0220`, not sprite pixels. The original frame zero has top 5 and bottom 4: it draws but cannot be hit (`2326–234c`). `F` uses the current frame and crosshair, charges ten fuel even on a miss, and on a hit updates the same record that returns to OUT.
- The twentieth kill flushes input, waits five BIOS callbacks, then flushes again and consumes a fresh acknowledgement key or returns after 10,001 empty probes (`21fc` → `6b27` / `0f3b`). The host lets the message loop deliver fresh input after the second flush, then batches the bounded nonblocking probes on the next update. This preserves the input order and limit, not the duration of the DOS busy loop.
- Startup clears the center encounter word at `DS:2c30` (`0ddd–0deb`). On the combat-only parent, enemy sectors were not reachable; its internal encounter-entry seam exercised real target rendering, hit testing, attack timing, fatal transfer, and an Ace kill followed by overlap-driven Earth landing. The sector-travel layer now reaches encounters through `H`; there is no player-facing spawn command.
- A headless read-only check passed both matching sprite banks through the production loader for CGA, EGA, and Tandy. This verifies asset acceptance, not adapter display or an interactive fight.

### Provisional sector travel (#16)

- `0d8e–0d9d` triples the record seed (`0x32`), truncates to AX, and signed-divides that word by two. `5803` sets the RNG word; `5fff` (`6006–6033`) adds `0x9248`, rotates the 16-bit sum right three, and folds the low ten bits onto the requested interval. `09af` consumes draws X-major then Y, including the original center before override. A station is rejected unless **both** feature deltas exceed 39; the first berth draws modulo four, the second modulo three (`0c72–0caa`). Each sector owns its encounter word, feature coordinates and four slots (`DS:26c0`, `X * 0x196 + Y * 0x3a`; slots start at `+0x0a`).
- `H` requires front view and 100 fuel. `2003` ramps cockpit polls up through speed 8, suppresses enemy fire and keyboard dispatch, then runs the warp star passes and decelerates. On completion it deducts 100, restores the prior speed, reseeds using `5bd3` plus `0x4d2`, and flushes buffered keys. The two warp passes are drawn step by step, paced to DOSBox time ([Hyperjump warp passes](#hyperjump-warp-passes-213f-and-2164-140)).
- `1e1c` steps by velocity signs, or by heading if both components are zero, wrapping each sector index independently. It transfers only the active ship to the first free destination slot, resets its local pose to `(260,90)` without changing heading or velocity, and does not affect the local wrap rules. At `21ec` DOS calls `1e1c` while `DS:c9c` is still set, so `254b` leaves the fighter unset (`2551`); the flag clears at `21f1`. The port likewise leaves the fighter unset on arrival. The first ordinary cockpit poll advances stars and waits for retraces before spawning it (`3347`, `3355`, `33e0`); the next poll moves it.
- Independent CGA runs in DOS and WinForms used normal inputs with record seed 1. Both reached sector `(2,3)` from `(3,3)` for 100 fuel, and scan dismissal did not issue the dismissal key as a flight command. The Windows run hit one fighter with a ten-fuel shot, gaining 100 XP and one vessel kill without writing the numbered slot. That run preceded the fighter-order fix; the corrected spawn order is covered by a deterministic test. This was not a post-jump landing or a complete campaign run.
- `I` opens a modal scan in either view (`14e5`/`142b`); threats obscure stations, stations obscure the first feature, and the current sector glyph blinks at seven BIOS callbacks per phase. An acknowledgement returns to the same view without dispatching a flight command. `259e` draws Earth only at home and otherwise uses the current sector's scenery and slots. `3741`/`3567`/`37e0` handle local berth contact and selection; a station with no other ship services without opening selection.
- Sector changes, parked ships and remaining enemies persist during this SPACE visit only. The existing typed `OutTransfer` retains XP, kills and shuttle reserves on overlap-driven Earth landing. No save file is read or written by the handoff. The synthetic case jumps to a seeded encounter, lands a hit, wraps back to center and returns with **21 kills and 7,000 XP**. It verifies the returned record, not the rescue itself or time-machine placement. Neither WinForms nor original DOS sector travel has been runtime-verified.

### Messages and the text log (#78)

- `5b4c` prints a string at the cursor and scrolls (`5c82`); the log is four rows, text rows 21–24, 30 columns wide, with the cursor on row 24. The port's `SpaceMessageLog` models the four rows and the host draws them at those rows.
- Screen furniture (#75): messages use the ordinary text colour (`DS:5ada`). `5662(0,24)` prints the BIOS `►` (character 10h, accent) at column 0 with white slanted edges (`583a`) before each key loop; `5c82` scrolls columns 0–29, so the marker moves up with the first line of each command's output. `6a3f(5ada)` calls `6ad8` before each key read: the cursor is one of five 8×8 frames at `DS:2686` (the fifth blank, shown when a key was found, then restart at frame 1) drawn at the BIOS text cursor. `3ade` prints `Shld:` (`DS:0f73`) at (31,21) and `Fuel:` (`DS:0f79`) at (31,22); `06fb` and `0682` print the four-column values at (36,21) and (36,22), red below 100; `63ae` prints the experience at (36,23) after a kill, and `63f9` the coins at (36,24) after a paid docking; neither has a label or the red colour. The `►` and `◄` bitmaps come from the BIOS ROM font, not the executable.
- Startup runs the lift-off countdown (`3a4e`, from `3ade` before the first shield check): it prints `10..9..…1` on the cursor row (no `..` after 1), reads one key per step (a key ends it after that step and is not dispatched) and waits 18 BIOS ticks after each step that saw no key. Then it prints a blank line and `Thou hast lifted off!`, leaving the countdown on row 22. SPACE sets no video mode and clears nothing before the countdown (`3ade` calls `init_graphics(0)`, which skips every mode set, then loads the files and runs `3a4e`), and OUT's `cmd_board` execs `space.exe` without a clear, so OUT's last overworld frame stays on screen under the countdown (#139). The countdown sets the cursor to (1,24) and prints through `535e`/`5915` at the cursor only, so it changes just the glyph cells it writes on row 24; OUT's text to the right of the digits stays. Each of the two `print_line` calls (`5b4c`) then runs `scroll_log` (`5c82`), which copies scanlines 176–199 to 168–191 for columns 0–29 and zeroes scanline rows 192–199 (the same window through INT 10h on the other adapters). The final window is OUT's old row 23, OUT's old row 24 with the countdown on it, `Thou hast lifted off!`, and a blank row 24. The first SPACE clear and draw (`redraw_view`) come after it. The port models the scroll in `SpaceLiftOff.BackgroundRows` and the host captures OUT's four log rows when the countdown starts; the one residual difference is D4 in the bugs list.
- Rejections print through `19bd` with the error beep (sound 1). Table `CS:3c8c` maps `A B C D E G K O Q R S T U X` to `Attack?`, `Board?`, `Cast?`, `Drop?`, `Enter?`, `Get?`, `Klimb?`, `Open?`, `Quit?`, `Ready?`, `Steal?`, `Transact?`, `Unlock?`, `X-it?`. `F` is `Fire?` in the flight view (`163c`). Any other byte, F1–F10 and Escape say `Huh?` (`0f0e`), in both views.
- Flight steering (`16d3`) first prints `Counter-Clockwise`, `Clockwise`, `Thrust` or `Retro` (table `DS:01c4`). With zero fuel it prints `No fuel!!` and `Wilt thou drift forever?!?`. Berth steering and ship collisions (`350a`) print `Crunch!` (beep 0), take `floor(shields/4)+5`, and at zero shields print `Thy shield is drained!` and return fatally. The star (`2665`) prints `Thy ship melts near the star!`. Earth (`2731`) prints `Thou hast landed safely!` for the shuttle, otherwise `Only space shuttles are heat` / `shielded for landings!`.
- Combat: `2252` prints `Fire!`, then `Thou hast not enough fuel!` below ten fuel, or `Hit!!!` on a hit and above 20 kills `Thou art still a Space ace!`. The 20th kill (`21fc`) draws the `0fbc`/`0f62` box (the scan panel) over the cockpit with `Thou hast achieved`, `the rank of`, `Space Ace!` at text (11,6), (14,8), (15,10). The enemy (`31d7`) prints `Alien fires!`, then `You've been hit!` for a bottom hit.
- Docking (`3567`) prints `Docked!  Welcome to base!` first. Armor below 4 prints `The spacedoors open, exposing` / `thee to a complete vacuum!` and takes the fatal path. Below 500 coins it prints `Sorry, but thou canst not` / `refuel thy ship without` / `the 500p docking fee.`, waits in `62af`, and ends the line. `62af` polls up to 1,500 times (three BIOS ticks per empty poll, one after a key) and returns zero on timeout. Ship choice repeats `Choose thy ship: ` until an arrow key (bytes 1–4, the berth side) names a parked ship (`Thou art in the left|right|top|bottom ship.`); an empty side prints `That port is not available.`.
- The fatal helper (`0f25`) prints HP in the Shld slot (`62d8`, text (36,21)) and food in the Fuel slot (`6343`, text (36,22)), clamped to 0–9999 and low-coloured below 100. `SpaceSession.FatalReadout` carries them and `SpaceFlightSession.StatusCells` draws them over the Shld and Fuel values (red because both are zero). `0f25` calls `0ebd` straight after, which only drains the ship, writes `inuse.u1` and calls `execl`; the only wait is in the failed-exec retry (`insert_disk_prompt` `39be`, which waits with `wait_key` `57cc` at `39ff`). DOS leaves the readout up through the exec and OUT's load; the host paints one frame, then hands off (difference [D8](../bugs_and_differences.md)).
- Sounds in these paths are covered under [Sound](#sound-5d26-and-the-effect-table-76).

### Sound: `5d26` and the effect table (#76)

`0411` calls `5d26` only if the record's sound flag (`0x38`, `DS:5b14`) is non-zero; `3983` toggles it. `5d26` ignores ids above 9 and calls word `DS:1152 + 2*id`. Ghidra did not split the ten routines at `5d43`–`5e15`; they decode from the EXE bytes to the same pulse lists as OUT's (see [OUT sound notes](OUT.EXE.md#sound-play_sound-10000476-and-cmd_noise-100058bd)): id 0 is 16 port-61h writes with 1000 loops each, id 1 is 48 writes with `0x163` loops, ids 2–4 are sweeps (`bl` 200, 255, 8; `dh` from `0x7e`), id 5 and id 7 are warbles (`bl`/`bh` `0xc0`/`0x3c` and `5`/`0x0f`), id 6 a rise from `0xa0`, id 8 a fall from `0xfb` and id 9 a sweep (`bl` 4, `dh` from 0). The port plays them through `OutSounds` and the portable `PcSpeakerQueue`; `SpaceSounds` names the ids SPACE requests.

| Id | Call sites |
|---|---|
| 0 | `1751` (berth steering) and `352e` (collision), after "Crunch!" |
| 1 | `19cc` (every refusal, including `Fire?`) and `0f1e` ("Huh?") |
| 2 | `2352` (player's hit, before "Hit!!!") and `32f1` (enemy hit, after "You've been hit!") |
| 8 | `22ed` (player's beam, after both beams are drawn) and `32a2` (enemy beam) |
| 9 | `1c34` and `1dd0`, the start and end of every `1c2a` star pass (two per front-view poll) |

`5d26` is reached only through `0411`, and ids 3–7 are never requested. The host drops a sound-9 tick if another sound is queued and, when the two-sound backlog is full, drops the oldest sound instead of the new one (see [differences](../bugs_and_differences.md)).

### Hyperjump warp passes (`213f` and `2164`, #140)

`2003` runs `1c2a` 201 times with mode `DS:5ffe` = 1, then reseeds with the same seed (`set_random_seed(seed | 0xbbbb)`, `init_stars`) and runs it 200 times with mode 3. Before pass 1 it erases the 40 saved star pixels (`20cc–2106`); it never clears the viewport. Each step erases the crosshair (`1c5e`, modes 1 and 3; only mode 2, the deceleration, redraws it, and `21b2` draws it once at the end). Mode 1 skips the erase of the old star pixel (`1cbd`), so pass 1 leaves a trail behind every star. Mode 3 erases the pixel drawn one step earlier, so pass 2 removes the trails and leaves the last dots of each star. `put_pixel` writes video memory directly and neither pass calls `wait_retraces` (`5cf7`; the loop at `213f` and `2164` has none); only the deceleration loop does (`2191`–`219f`, count `DS:0c9e + 2*speed`), as `front_poll` does for the ramp. The port's front polls wait the same retrace counts per step, so the ramp and deceleration timing is honoured, at a nominal 60 Hz.

Pass pace is CPU time, so the port calibrates it to the Steam DOSBox setting (`cycles=500`, 500,000 instructions per second, 2 µs each, the same reference as the sound loops, [differences](../bugs_and_differences.md) row 5 and D5). Instruction counts from the listing on the CGA/Tandy `put_pixel` path (`59cb`: 13 to `59f2`, 2 mode tests, 19 body, 8 epilogue = 42; `in_viewport` `1af5` = 18 on the inside path):

| Part of one star (`1c69–1d71`) | Instructions |
|---|---|
| two quotients and `sign` tests (`1c69–1c96`, `1ca4`, `1ca8`) | 17 + 2 |
| mode check (`1cbd`, `1cc2`) | 2 |
| old pixel erase, mode 3 only (`1cc4–1cf1`: 6 + 18 + 3 + 8 + 42 + 1) | 78 more |
| move and new `in_viewport` (`1cf3–1d21`: 14 + 18 + 3) | 35 |
| draw (`1d2d–1d4d`: 11 + 42 + 1) | 54 |
| save old position (`1d4f–1d71`) | 11 |
| **total** | **121 (pass 1), 199 (pass 2)** |

A step is 40 stars plus the crosshair erase (two `draw_line` calls of five pixels, estimated at 600, not counted) plus about 40 for the prologue, loop and the two `play_sound` calls with the sound flag off. Pass 1: 40 × 121 + 640 = 5,480 instructions = 10.96 ms. Pass 2: 40 × 199 + 640 = 8,600 instructions = 17.2 ms. Total 201 × 10.96 + 200 × 17.2 = 5.64 s. With sound on, each step adds two sound-9 sweeps (50 delay loops, 0.2 ms each), about 3 to 4 percent, which the port leaves out. The EGA path adds `out` instructions to `put_pixel`; `new_star` respawns are not counted. This is an approximation, not a measurement.

`SpaceFlightSession.AdvanceWarp(elapsed)` pays the steps out of a time budget and the host passes the real elapsed time each timer tick, so a slower tick draws several steps in one frame without changing the end state. No front poll runs while `Warping`.

### Z)tats (#77)

`3d6d` runs `662f`, sets `DS:0134` so the loop redraws the view (`259e`), and puts the row-24 marker back (`5662`).

- `662f` prints `Ztats` in the log (`DS:25d3`), clears pixels (8,8)–(311,151), and draws the header: `►` at text (13,0), ` Inventory `, `◄` at (25,0); `Player: ` plus the name (`5adc`) at (2,2); `A Level N`, ` Male ` or ` Female `, the race (`DS:14a6`), a space and the class (`DS:14ca`) at (2,3). Level is experience / 1000 + 1 (`6237`).
- Entries follow, only the nonzero ones, in this order: Hit Points to Intelligence (record words `0x16`–`0x22`, names `DS:1514`), `Copper pence.`, `Silver pieces`, `Gold crowns..` (the decimal digits of coins, each shown when its digit is nonzero), `Enemy vessels` (`0xa6`), armor (`0x54`, names `DS:15d2`), weapons (`0x60`, `DS:13e8`), spells (`0x80`, `DS:157a`), vehicles (`0x96`, `DS:1618`) and gems (`0x4c`, `DS:164e`). Armor, weapons, spells and vehicles start at index 1 and the readied one (`0x2e`, `0x2a`, `0x2c`, `0x30`) is red; gems start at 0. This is OUT's inventory view (`OutInventory`), not its paraphrased page model.
- `6530` places entry `i`: column 2 for `i` below 13, column 19 otherwise, row `i % 13 + 5`. `64bd` pads the name with dots to 13 columns and `656b` prints the unsigned word right-aligned in four columns with `.` leading fill (`5915`).
- After 26 entries a further entry triggers the page break (`64e6`): `►  More ◄` at row 19, the prompt, then the entry rows from pixel y 39 are cleared and the entries restart at index 0.
- `5ae8` prints `Press Space to continue: ` at (1,24) and waits for Space or Enter (`57cc` ignores other keys, no timeout), then clears the prompt row. The last wait is followed by the top bar redraw (`538f`, `583a`).
- The decor bar (`5bfc`, rows 152–159, accent fill with white edges) is drawn on opening Ztats and persists after the view redraw (`259e` clears only (16,16)–(303,143)); the top bar `5c4c` is unreachable because `DS:0124` is 4. The exhaust-phase toggle at `3d9f–3db3` after the redraw is also not modelled (`Redraw` restarts the exhaust state).

### Remaining acceptance

1. Capture a DOS trace of a known seeded scan, jump (including the first destination fighter update), hit/miss and attack timing, off-center docking and the return record. Compare jump/scan presentation cadence and adapter palettes; Windows uses the host font and clocks, and the DOSBox-timed speaker routines are rendered as audio.
2. Partly done (#19, [results](../campaign-smoke-checklist.md#m1-acceptance-results-19)): the owner checked startup and the OUT to SPACE to OUT handoff in CGA, EGA and Tandy, and the full runs reached the victory screen. Still open from this item: a field-by-field comparison of the returned record, docking and the fatal return. The original item: run Windows CGA/EGA/Tandy smoke on a disposable fixture: scan, jump, combat, docking/selection and fatal return. Compare the returned in-memory record, including position, turn, reserves and progression. Play through OUT's rescue and verify the time-machine reward and placement with the unchanged `4bd6` thresholds (20 kills and 7,000 XP before the rescue payout). No live save.
