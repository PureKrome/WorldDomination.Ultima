# MONDAIN.EXE: final encounter and exits

Code addresses use segment `1000:` unless otherwise noted. Player offsets are relative to the [820-byte record](../formats.md#player-record-player1-4u1-inuseu1-820-bytes). Function names: [../symbols/MONDAIN.EXE.csv](../symbols/MONDAIN.EXE.csv).

## Entry and arena

OUT boards time-machine tile 18 and sets vehicle 7. Its Board handler (`118d`) checks the four gem words (`0x4c–0x52`) **after** the boarded-state update and removal of the parked object. All four must be nonzero to launch MONDAIN. Missing a gem prevents the handoff, not necessarily the boarding state change. The shared OUT writer (`1135`) snapshots object count and turn counter.

MONDAIN retains video and slot arguments and reads 820 bytes of `inuse.u1` into `DS:2058` (`2002`). The
19×9 column-major arena grid at `DS:0194` (`13a3`, `0696`) is separate from the tile graphics and the ending.
On disk, DS begins at the MZ header length plus `0x5970`: use the difference between the listing's DS
and CS (`1597:0000` and `1000:0000`), not `1597h` paragraphs from the start of the image.

The first read (`2019`) takes its name from `DS:0184` (`*TILES.BIN`) and its size from `DS:018a`: 704 / 1,408 /
1,408 bytes, the first 11 map tiles, placed at tile 10. The second read (`2034`) takes its name from `DS:0156`
(`*MOND.BIN`) and asks for bytes from tile 1 up to buffer offset `0xa80` (2,624 bytes CGA, 2,560 otherwise).
`load_file` calls `fread(buf, n, 1, f)` (`3e4f–3e5a`), whose byte loop (`4ddb`) stores bytes up to the end of the file; the disk-prompt retry tests only `DS:0071`, not the count. So the read stops at the end of the 19-tile file: tiles 1–19 are the
whole Mondain bank and tile 20 keeps map tile 10 (`2019–2045`). Tile zero is cleared at startup. The renderer (`3578`) places 16×16 tiles starting
at pixel (8, 8), with 64/128-byte tile strides and CGA packed pairs, Tandy packed nibbles, or EGA row
plane pairs. The boss is drawn separately from the grid (`13a3`).

After 1,500 polls with no input, the dispatch loop substitutes Space (`2072–20ac`). Movement checks the destination arena cell and boss position (`0696`). Attacks use directional tracing and a hit roll (`0831`, `0944`). Cast reads the selected spell (`0x2c`) and stock (`0x80` onward) and spends a charge for a stocked nonzero spell before resolving its effect (`0ed3`). Boss HP/form, arena tiles, and encounter flags are local rather than player-record fields.

### Key mappings

The executable's table at `CS:20b1` selects the command, and `4aa5` maps the DOS cursor scan codes.
Source inspection confirms the host wiring for the following subset:

| Keys | Action and evidence |
|---|---|
| Arrow keys | Move (`2129` → `0696`); supply a direction at the Attack or directional Cast prompt (`05db`). |
| `A`; `4`, `6`, `8`, `2` | `A` prompts for a direction if the readied weapon has positive range; the digits attack west, east, north, and south directly (`2137–2167` → `0a0d`). |
| `C` | Cast the readied spell (`2179` → `0ed3`). Magic Missile, Create, and Destroy ask for direction when stocked. |
| `G` | Get the encounter gem (`218d` → `1057`). |
| `R`, then `W` / `A` / `S`, then an item letter | Ready a weapon, armour, or spell (`21b6` → `43c8`, `420b`). `43c8` waits for the class key with `4161`: up to 1,500 polls of `4127` (3 ticks each when empty; `4127` passes the text colour to `4aa5`, which draws the blinking cursor `4b3e`, one phase per poll), then returns 0 and prints "nothing" (`MondainSession.PollReadyClass`). Only nonzero inventory entries can be selected. |
| Space | Pass (`21eb` → `0551`). |
| `B` `D` `E` `F` `H` `K` `O` `Q` `S` `T` `U` `V` `X` | Refusals (`2173`–`21cf` → `1194`–`124e`, via `117e`). `S` and `T` print two lines. `H` also sets the gem-lit flag `DS:0190` (`2192`). |
| `I` | Inform and Search (`219d` → `1124`); the hint depends on whether the gem is destroyed. |
| `N` | Noise on/off: toggles the record sound flag at `+0x38` (`21a7` → `0576`). |
| Any other key, Escape | "Huh?" (`21f6` → `055f`); the unmatched-key path takes a turn like every other command. |
| `Z` | Ztats (`21d4` → `478e`), see below. `21d4` sets the redraw flag `DS:204e` after `478e` returns, so the screens come first; then `21f9` redraws the arena (`13a3`) and `19c8`, the victory check, the enemy turn (`186f`) and the loss check run. The port postpones all of it until the last screen is dismissed (`MondainSession.ResumeAfterZtats`). |

Escape is accepted as a non-direction reply to an open prompt; at the command line it prints "Huh?" (`21f0`).

### Animation (`1477`)

Every main-loop poll, and every poll inside a direction prompt, runs `1477`. (1) The hazard counter `DS:0130` draws tile `14 + n` at the hazard cell and increments; at 6 it erases the cell and the counter returns to -1. (2) When the gem is lit (`DS:0190` is nonzero) it adds `DS:0192` to it (1 sets the step to 1, above 4 sets it to -1) and draws tile `DS:0190 + 5` at (14, 4). `13a3` resets both to 1 after every full redraw while it is lit; Ready and Get set that redraw flag. (3) The boss tile is the base `DS:0240` (2 standing, 11 fleeing, 4 collapsed) plus `DS:0242`: standing draws `roll(1..200) < 100` every poll, fleeing cycles 0, 1, 2. `19c8` sets `DS:0242` to 0 when the body becomes fleeing or collapsed. `MondainSession.DisplayTileAt` returns the tile DOS has on screen; the standing roll is a real draw from the encounter's random stream.

### Ztats (`478e`)

The screen clears the arena area (8,8)-(311,151) and prints, in this order: the title " Inventory " at column 14 between two pointer glyphs (`33f3` at column 13, `3495` at column 25); "Player: <name>" at (2, 2) and "A Level n Male|Female <race> <class>" at (2, 3), both in the bright colour (`DS:2040`); then the nonzero entries, each placed by `468f` (column 2, or 21 from the 14th entry, row 5 + n mod 13) as the name, `13 - length` dots (`461c`) and the count right-aligned in 4 with dot padding (`46ca`, `390f`). The order of the entries is the seven statistics (`+0x16`..`+0x22`), copper pence, silver pieces and gold crowns from the coin word (`+0x24`), enemy vessels (`+0xa6`), armour 1-5, weapons 1-15, spells 1-10, vehicles 1-7 and gems 0-3 (`46e5`). The readied armour, weapon, spell and vehicle use the highlight colour (`DS:2044`). Level is experience / 1000 + 1 (`40e9`). After 26 entries `4645` shows " More " at (16..23, 19), waits for Space or Enter (`3ae2`) and then erases the bottom title band (`3bf6`, which removes " More " and its caps) and clears the list area (8,39)-(311,151); the header stays. The last screen also waits for Space or Enter; `478e` then fills (100,0)-(220,6) in the frame colour (`DS:2042`) and draws the line at y 7 in the bright colour (`DS:2040`), which is what the host's border repaint (`GenBorder.Paint`) gives for those pixels. `MondainStats` builds the screens; the host shows one at a time.

### Sounds (`053d`, `3d20`)

`053d(n)` calls `3d20(n)` only while the record word `+0x38` (`DS:2090`) is nonzero; N)oise (`0576`) toggles it and plays nothing itself. `3d20` ignores `n > 9` and calls the routine at `DS:0aa2 + 2n`. The ten routines (`3d3d`–`3e0f`, not split by Ghidra) are the same PC-speaker pulse lists as OUT's table at `DS:24ca` (buzz, click, three sweeps, two warbles, rise, fall, last sweep), so the port queues the ids and the host plays them with `OutSounds`. The calls, in the order each command makes them:

| Id | Where |
|---|---|
| 0 | Blocked move (`0696`, after "Blocked!"); the burn (`0696`, before the flash and "Burned!") |
| 1 | Unknown key (`055f`), every refusal (`117e`), range-0 weapon "?" (`0a55`), Get with no gem (`1057`) |
| 2 | After "n damage!" for the burn (`0696`), a projectile hit (`0831`), a boss hit (`161e`); five times in `1057` before "The Gem is DESTROYED!" |
| 3 | Boss melee, after "Attacked by Mondain!" (`1664`) |
| 4 | A step (`0696`) |
| 5 | Magic missile shot (`0831` argument), Create and Destroy success (`0b07`, `0be4`) before "Done.", Kill (`0cac`) after its lines, Blink (`0d88`) before "Done.", each boss spell after its name (`16e0`), three times under the victory box (`1ea8`, which first sets `DS:2090` to 1) |
| 6 | A refused Create/Destroy/Missile direction (`0b31`, `0c0e`, `0d32`), a failed handler (`0e56`, before "Failed!"), used-up spell and a spell with no handler (`0f1e`, `0f66`) |
| 7 | The shot of a readied weapon (`0a0d` → `09c0` → `0944` → `0831`) |

Pass (`0551`) and N)oise play nothing. The prayer handler `0ad9` (sound 6) is unreachable.

### Message area

`3b46` prints a string in the text colour, `3c7c` scrolls the four-row area (rows 21-24, columns 0-29) up one line and the cursor returns to (1, 24). `30f2` prints without scrolling. The port keeps this area in `MondainSession.Log`; `MondainSession.Messages` holds the lines the last command printed. All text is read from the executable at its data-segment offset (`MondainText`); the direction words come from the pointer table at `DS:1dc8`, so the loader reads through `DS:1dd0`. Numbers use `390f` at width 1, as unsigned words.

| Command | Lines printed (DOS order) |
|---|---|
| Move (`0696`) | direction word; or `Blocked!`; or `Burned! n damage!` |
| Attack (`0a0d`, `09c0`, `0831`) | `Attack with <weapon>` then `: <direction>` (or `nothing`, or `?` for a range-0 weapon), then `Hit Mondain! n damage!` or `Missed!` |
| Cast (`0ed3`, `0e56`) | `Cast <spell>` then the handler's lines; `You've used up that spell!` when the stock is zero; `Failed!` after any handler that returns zero, or for a spell with no handler |
| Get (`1057`) | `Get (Gem)` then `... n damage!` and `The Gem is DESTROYED!`, or `..'tis nothing here!` |
| Boss turn (`186f`, `1664`, `16e0`, `161e`) | `Attacked by Mondain!` then `Hit! n damage!` or `Missed!`; or `Mondain casts <spell>` then the effect line or `Missed!`; the dormant chanting line |
| Form change (`19c8`) | `Mondain is dead!` followed on the same line by `...or is he?` (gem intact) or nothing |
| Death (`12ec`) | `THOU ART DEAD!` before the box |

### Intro and dialogs

`1f85` calls `1de6` after the status panel is drawn (`45a3`) and before the first arena draw (`13a3`). It shows four screens (`1b9b`, `1caf`, `1d53`, `1d94`), each in the large frame (`047d` clears (22,15)-(300,143), `0423` draws the outline (25,18)-(297,140)) and each followed by `3ae2`, which prints "Press Space to continue: " at (1, 24) and accepts only Space or Enter. Screen 1 draws the four gem holes as character 4 at columns 12, 17, 22, 27 on row 7: colours 2, 1, 1, 3 on CGA and 12, 10, 9, 15 otherwise. The death (`12ec`) and victory boxes use the small frame (`0518` clears (31,23)-(287,127), `04be` outlines (34,26)-(284,124)). Text colour (`DS:2046`) is 3 on CGA and 11 otherwise, the frame colour (`DS:2042`) 2 and 1, and the low-value colour (`DS:2044`) 1 and 12 (`3f58`).

The intro screens do not clear the whole view, so the OUT view stays visible around the box (#149). `047d` clears only (22,15)-(300,143) and `0423` draws a one-pixel outline (`draw_line`/`draw_line_to`, `3834`/`3812`, Bresenham through `put_pixel_regs` `39e5`, no pattern); MONDAIN sets no video mode (`3f58(0)`) and OUT execs it from Board Time Machine without clearing. The Steam capture's dotted band with a zigzag along the top is therefore OUT's outer terrain ring: the parts of the outermost tile columns and rows of the 19 x 9 view that lie outside the `047d` box, which cuts those 16-pixel tiles mid-tile (14 of 16 pixels stay on the left, 7 of 16 on top): x 8-21 and 301-311, y 8-14 and 144-151, in the OUT tile colours. OUT reaches MONDAIN through its Board command (`118d`) and `exec_with_player` (`1135`), neither of which clears the screen. Nothing in MONDAIN or GEN draws a hatch or a zigzag: GEN's `3ad7` is solid bars in `DS:2042` with solid edge lines in `DS:2040`, and the intro box is a one-pixel line in `DS:2042`; its apparent thickness in the capture comes from the dots beside it. `MondainFrame.PaintOutView` puts the view under the dialog, and the host calls it with `OutSession.DrawView` for the four intro screens only (the Ready, Ztats, death and victory screens cover the whole view). The text rows are the `04a2` calls as ported (`1b9b`: (5,3), (5,4), (12,6), (4,9), (5,11), (11,12), (4,14), (6,15), (6,16), gems on row 7). Measured on the Steam and port captures, the rows agree (Steam row 24 top and the first text row sit at the same character rows); the apparent one-row offset comes from the port window's 1.2 vertical stretch, so no row changes. The message area is kept too: the intro prints only at (1, 24) (`3ae2`, which also erases only row 24, x 0-0xe6, after the key) and `45a3` rewrites only columns 31 and up, so OUT's rows 21-23 and their `►` markers (for example `>West`, `>Board Time Machine`) stay under the intro and scroll up with `3c7c` afterwards (`MondainSession.InheritMessageArea`; the host seeds it from `OutSession.MessageRows` and `Caps`, which now include the Board line OUT ends at the departure with `ac0a`/`add3`: "HyperJump?" on row 22 and "Board Time Machine" on row 23 after an `H` then `B`). Only the tile animation frame of the ring is not matched ([bugs and differences](../bugs_and_differences.md), D6).

## Victory and loss

Attacking Mondain or approaching the gem activates the encounter. Proximity covers all eight adjacent cells (`0fc7`). Get (`1057`) requires proximity and an intact gem, removes that arena tile (`1099`), sets the destruction flag (`1096`), and charges three quarters of current HP, truncated for positive HP (`10a4–110b`). This gem is distinct from the four entry gems.

**Victory requires both destroying the gem and defeating Mondain.** With the gem intact, reaching zero boss HP downs him (`19c8`), allowing later regeneration (`186f`). After destroying the gem, defeating him sets the victory flag (`1b29`). Destroying the gem while he is still down also sets it (`1119`).

Victory (`220d` → `1f31`) first runs the prelude `1ea8`: the collapsed boss tile (4) stays on the arena, the small dialog frame is drawn and "THOU ART VICTORIOUS!" is printed at (11, 8), with three sound-5 calls after forcing the sound flag on. Each call blocks for its speaker routine (about 1.204 s at the reference speed), so the box stays about 3.6 s (65.8 ticks, `MondainEnding.PreludeSoundTicks`) before the delay starts. It first plots one pixel at (50, 7) in the bright colour (`39c5`, `DS:2040`). After `3b67(10)` and a keyboard flush it polls `4aa5` (no cursor, no delay) until a key arrives or 9,998 empty polls pass (the counter starts at 3, left by the sound loop, and the loop ends once it passes 10,000; `MondainEnding.Press`/`Expire`). Each poll is about 52 instructions (42 in `4aa5` with a zero colour, 10 in the loop), 104 µs at the 2 µs-per-instruction reference speed ([bugs and differences](../bugs_and_differences.md), row 5), so the window lasts about 1.04 s and the prelude ends at `MondainEnding.PreludeEndTick` (sounds, delay and window); a key pressed during it ends the prelude at once. Then `1f31` clears the whole 320×200 screen (`fill_rect(0, 0, 0x13f, 0xc7, 0)` at `1f37–1f46`, border included) and shows an ending image; the host draws no border from then on. The `0x1a40`-byte `NIF.BIN` read (`1f4b–1f53`)
and sequential bit expansion (`1e03`) establish a packed 320×168 1-bpp image without a consumed header.
The executable's `DS:08bb` mask table supplies the bit order (high bit first in the supported file).
Foreground is index 3 on CGA and 15 otherwise. The restart prompt leads to an indefinite loop
(`1f7e` → `3b67`, loop at `3b71–3b73`): 75 ticks after the image it prints "Press CONTROL-ALT-DEL to Restart" at (4, 24). **Victory does not write `inuse.u1` or return to OUT.**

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

MONDAIN.EXE is never read at runtime: its strings, name tables, start state (player, boss, health, grid), weapon
ranges, ending masks, cursor shapes and flash registers are ported into `MondainText` and `MondainData` (DS offsets
in the comments). Before starting the encounter, the host's bounded asset loader reads only
the DOS read spans for the
two tile banks (`*TILES.BIN` then `*MOND.BIN`, see the read order above) and `NIF.BIN`. A load failure leaves the departure pending and shows
an error in place; it does not resume OUT. OUT input and timer ticks stay suspended during the encounter.
Victory leaves the ending in the current window. Defeat alone resumes the same OUT session with the typed
death transfer, following a 50-BIOS-tick loss hold (`12ec`). Neither outcome writes a file in the port.

The host uses the DOS local-clock and record seed (`3bcd`, `2051–2058`) and the roll recurrence (`4069`),
and the per-poll random call of the boss animation (`1477`), but not prompt
timing. Main-loop polling (`1b46`, called at `2072`) reads the key, waits one BIOS tick (`3b67`), and with no key waits one more; then, with `DS:0190` zero, a third tick, or, with the gem lit (`1b78`), four vertical retraces (`3cf1`, port 3DAh, `1b8e`). An empty poll is therefore three ticks (0.165 s) dark and two ticks plus four retraces (0.177 s at 60 Hz) lit; the direction prompt (`05db`) and the class wait (`4161`) never use the retrace wait. The host counts the retraces at a nominal 60 Hz (`MondainSession.PollWait`, `GameRunner.MondainPollDue`; [D10](../bugs_and_differences.md)), reading the lit flag as each poll starts. Screen furniture follows `33f3`/`3495` (caps, also the `►` prompt marker, which `3c7c` scrolls with the text),
`3bf6`/`3c46` (title bands), `4b3e` (cursor: four shapes at `DS:1fee`, one phase per three ticks) and `4031`/`3ff9`
(flash for the length of the sound it wraps: sound 2 for the burn, sound 5 for Psionic shock). The border under
the bands is not drawn by MONDAIN: `init_graphics(0)` (`3f58`) sets no video mode, and neither OUT (`main` calls `b2ae(0)`; `1135` execs without clearing) nor MONDAIN clears the whole screen, so the frame GEN drew with `3ad7` before launching OUT ([GEN `1643`](GEN.EXE.md)) stays (bars in `DS:2042`, edge lines at (7,7)-(312,152) and the status split at x `0xf1`/`0xf6` in `DS:2040`, black corner notches). `GenBorder.Paint` paints it under every frame until the ending image (shared with GEN and OUT); the bands (`3bf6`, `3c46`) cut into it and `41cf` restores it. The host
answers every key of the command table, and plays the sounds above through the OUT speaker player, but omits the DOS failed-launch retry dialogue.
Town-tile reachability and original end-to-end play have not been validated. Static file and listing
checks plus synthetic fixtures cover the loader, pixels, command boundaries, and transfers.
No DOS runtime comparison was run. On the host, the owner's full runs reach the victory screen (#19, [results](../campaign-smoke-checklist.md#m1-acceptance-results-19)).

## Player stat words used in combat

The player record is loaded at `DS:2058`, so `DS:2078` is Wisdom (`+0x20`) and `DS:207a` is Intelligence (`+0x22`).
Spell success (`0618`, read at `062b`) is `roll(1..249) < Intelligence + 0xa0` or class 1. Missile damage (`0a7a`, read
at `0a80`) is `roll(2..Intelligence)`. Mondain's resisted cast (`16e0`, `1732–173f`) uses
`(0xc3 - (Wisdom + Intelligence / 2)) * 2`. While the encounter is dormant (`DS:0246` is zero) `186f` draws
`roll(1..200)` first and, below 17, prints the string at `DS:05df`; it then returns without a boss action.
