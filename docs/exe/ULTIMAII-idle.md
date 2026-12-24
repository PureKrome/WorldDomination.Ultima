# ULTIMAII.EXE: the idle loop of the prompt and the animated tiles (#228)

Status: **ported** as `Two.Domain/Idle` (`TileAnimation`, `MapViewCells`, `IdleTiming`, `OverworldIdleLoop`) and `Two.Presentation/Idle` (`MapViewDrawer`), tested without the
game files. `GameSession` runs it on the maps 0-3 ([in the host](#in-the-host)). Addresses are `1000:`; variables are `DS:` (`[xx]`). The rest of the command loop is in
[ULTIMAII-textwindow.md](ULTIMAII-textwindow.md#command-loop-086f-0a2f).

## The loop (`0873-08fd`, maps 0-3)

Maps 4 and 5 leave at `0873-087a` for their own loop (`27c0`), which has no animation.

1. `CMD: ` (`087e`).
2. Rotate the tiles: `4ae6` four times, `4af1` once (`0887-0893`). Nothing is drawn.
3. `[21]` = 0, `[22]` = `0xc0` (`0896-089d`). A sleeping turn (`[26d]`, `08a0`) branches off here, after the rotation.
4. Poll: `delay_loop` with byte offset 0, `get_key`; a key goes to `0936`. Else `INC [21]` and poll again until it wraps, 256 polls (`08c8-08da`).
5. In the plane (`[13]` = `0x26`) the sound `5ec7` (`08dc-08e3`).
6. Redraw, `5ab1` (`08e7`), **then** rotate again as in 2 (`08ea-08f6`). So a rotation is seen one pass later.
7. `INC [22]`; back to 4 until it wraps, 64 passes (`08f9-08fd`). Then `PASS` and its food (`08ff-0933`).

The redraw also renews the cells `[14]`-`[18]` that the next step tests, because `5ab1` computes them.

The direction read (`2362`), the menus and the pauses have no redraw and no rotation, so the water stands still there.

## The rotation (`4ae6`, `4af1`, `4afc`)

`4afc` takes a bitmap, saves its first row, moves the other 15 up one and puts the saved row last. `4ae6` gives it bitmap 0 (water; `CS:79c0` is `DS:05b0`, entry 0) and `4af1`
bitmap 23 (the force field; `CS:79ee` is `DS:05de`, entry 23). Per rotation water moves up 4 rows and the field 1, so water has 4 pictures. The bitmaps are changed in place and
nothing restores them, so the rotation goes on for as long as the program runs.

## Which cells are drawn (`5b33-5b4d`, `5c0b-5c25`, `4aad`)

| Cell | Drawn |
|---|---|
| Value differs from the one drawn last (`[372]`) | yes |
| Same value, force field (`0x2e`) | yes |
| Same value, water (`0`) | yes, unless `[54e]` is `0xff` |
| Same value, anything else | no (bit 7 is set and `4ac1` skips it) |
| The player's cell (9, 5) | yes; `[13]` is stored after the comparison (`5b8f`, `5c67`) |

`[54e]` is 0 in the file. Only the plane's flight sets it to `0xff` (`3a5a`) and clears it (`3acd`, `3b69`), so over water in the plane old cells keep their picture. The cache is
filled with `0xff`, which draws everything next time, at `0850-0862`, `3851-3862`, `3964-3972`, `43d7-43ed` and `4a5e-4a6f`.

## Timing

Counted at `cycles=500` (2 µs an instruction, an `INT` as one), on the path for the world map (`[12]` = `0xff`):

| Part | Instructions |
|---|---|
| 256 empty polls | 256 x 20 = 5,120 (more with a delay table) |
| `5ab1`: call and setup 25, 199 unchanged cells x 41, the player's cell 36, row ends 69, tail 13, cache copy (240 bytes) 1,684 | 9,986 |
| `4aad` with all 200 cells skipped | 1,453 |
| Player's cell drawn (`4a74` and its call) | 184 |
| Rotations: 5 x 125 | 625 |
| Plane test and `[22]` | 6 |
| **Redraw with no water** | **12,254** |
| Each cell of unchanged water or force field | + 183 |

**Measured.** In the owner's recordings of the original (DOSBox, `cycles=500`, 30 frames a second) one water cell was followed frame by frame. It steps through exactly four
pictures, each 4 rows on.

| Screen | Water cells | Steps | Measured | Counted |
|---|---|---|---|---|
| First prompt after the start (recording 1, 26.7 s) | 63 | 40 in 73 frames | 60.8 ms a pass | 57.8 ms |
| Idle on land (recording 3, 128.6 s) | 58 | 35 in 62 frames | 59.0 ms a pass | 56.0 ms |

Both measurements are 3.0 ms (about 5 %) longer than the count. The cause is not known; a fixed extra in every poll, such as an `INT 16h` that costs more than one instruction,
would fit, but nothing proves it. The port keeps the plain count, as everywhere else, and is not fitted to the recordings.

So an idle `PASS` comes after 64 passes: about 2.2 s with no water in view, 3.7 s with 63 water cells and 6.9 s with nothing but water. The host's first value, a fixed 2.1 s
([D31](../bugs_and_differences.md)), left the drawn cells out, so it was too short with water in view. See [D35](../bugs_and_differences.md) and decision [U2-G9](../decisions.md#ultima-ii-decision-register).

## In the host

`GameSession.Idle` holds one `TileAnimation`, `MapViewCells` and `OverworldIdleLoop` for the life of the session; the rotation is never reset.

- **World start:** the cells are reset and drawn (`0850`, `0864`), then the prompt.
- **Prompt** (maps 0-3): `CMD: `, the rotation and both counters (`087e-089d`), then the sleeping turn's test.
- **No key at the prompt:** `OverworldIdleLoop.Advance`; after the 64th pass the idle `PASS` and its food. In the plane `5ec7` plays once a pass (`08e3`). A question (a direction, a digit, a menu) and the pauses have no redraw and no rotation.
- **End of a turn:** the view is redrawn before the next prompt rotates the tiles (`0baf`).
- **Drawing:** the frame shows `MapViewDrawer.Draw`, that is, the cells as last drawn.
- **Other redraws:** each step of the touchdown walk (`39ae`), the ending's 64 passes and its scroll (`7308`, `7400`), and each round of the plane's flight with the water frozen (`3ad6`). None of them rotates.
- **Reset** when the view comes back after another picture: the rocket flight (the mode set of `699a`, `4a5e`; the touchdown, `3964`), the helm's map (`43d7`), graphics mode after `Z` (`4a5e`), and a tower or dungeon (`3851`).
- **Not shown:** the two short redraws of the era gate (`269c`, `26ef`).

## Unverified

- Why the measured passes are 3.0 ms longer than counted ([timing](#timing)).
- That `PASS` comes after exactly 64 passes was read from the code, not timed: no recording shows an idle wait that is certain to have had no key.
- The time inside villages, towns and castles uses the world map's count. By the listing a cell inside the map costs 2 instructions more and one outside it
  16 to 21 fewer. With no water the port's pass is about 2 % short in the middle of such a map and 18 % long in its corner (0, 0).
- The rotation of the force field was not seen in a recording.
- A speed key (Ctrl+Left, Ctrl+Right) changes the original's very next poll; the port uses the new speed for the whole pass that is running.
