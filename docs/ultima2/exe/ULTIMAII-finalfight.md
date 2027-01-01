# ULTIMAII.EXE: the final fight and the ending (U2-F)

Status: **ending ported and wired** (`Two.Domain/FinalFight`, run by `Two.Presentation/Session/GameSession`, U2-G part 1); the fight itself is an ordinary kill handled by the combat milestone (U2-E), which reports it.
Addresses are `1000:xxxx`, variables `DS:xxxx`.

## How the fight ends

Minax is a monster whose **kind byte `[di + 0x197]` is `0x40`**. The attack command's kill path (`2ca4-2cd0`) puts the saved tile back, reads that byte and, when it is `0x40`, calls `72a0` (`minax_dies`) and returns to the main loop (`2ccd-2cd0`); the other kinds are 0x60 (keys), 0xfc, 0xf0 and so on (`2cd4-...`). The hit points, the damage and the kill test belong to U2-E; the port exposes `MinaxDeath.MinaxKind` and `MinaxDeath.Run` as the seam. U2-E's `PlayerAttack` (#217) already reports the kill as `CombatEventKind.MinaxKilled` (tile `0x40`, the cell restored, nothing else done), which is the point where the host calls `Run`.

**Where Minax stands (read from the installed data files, 2026-12-21)**: of the 41 `MONX##`/`MONG##` files, the only slot whose kind byte (file offset `0x60 + slot`) is `0x40` is **slot 31 of `MONX03`** (era 0, map 3): x `0x3c` (60), y `0x03`, with `[177]` = `0xff`, `[1b7]` = `0x70` and `[1d7]` = `0x84`. The cell (60, 3) of `MAPX03` holds tile `0x40` as well, in a walled room at the top right of the map. `[1d7]` has bit 7 set, which satisfies the test in front of Minax's strike at `1027-1033` (see below). An earlier revision of these notes said no file had a non-zero kind byte; that was wrong (the scan used the wrong offset). Which map number `[4a]` takes for this map, and how the player reaches it, were not traced. The kill path itself (hit points, damage) still belongs to U2-E.

`0f8e` is **reachable**: it is Minax's strike (the text `MINAX CRIES: DIE FOOL!` at `0f8f`, then 100 hit points: the BCD byte `[51]` minus 1, and a jump to `player_dies` when that borrows). The only reference is `106a: call 0f8e`, in the per-turn monster loop (`1016-1076`, slots 31 down to 0, entered from `0a4e`, `0a55` and `0a5c` while `[4a]` is 1, 2 or 3). The call is reached when the slot's kind `[di+0x197]` is `0x40` (`1040-1046`), its hit/status byte `[di+0x1d7]` is 0 or has bit 7 set (`1027-1033`) and both `|monster x - [0]|` and `|monster y - [1]|` are below 4 (`1048-1068`; `50ef` is the absolute value). `1040` is also entered by `jmp` from `0ba8` after a command while `[4a]` is not 0 (and from other branches of the loop and `2192`, `226f`). Whether any map actually places a kind-`0x40` monster is not verified (see above): the code is reachable; the data is the open question. An earlier revision of these notes called the block unreachable because the scan looked for absolute jump words and missed this relative call. The strike is part of the monster turn, so it belongs to U2-E (#217 ports it as `MonsterTurn.MinaxCheck`). It is not ported here.

## The ending (`72a0-740a`, `MinaxDeath.Run`)

1. Width `[31] = 0x28`; print `MINAX IS DEAD!!` and `ALL HER WORKS SHALL DIE!` (`72a1-72d9`).
2. 64 passes (`[1f]`, `72da`): sound `5ed7`; 64 times (`[20]`) two draws of the **game** random generator masked to `0x3f` give x and y and the cell becomes tile `0x74` (`72e7-7306`; `50b3` also sets `SI` = 0); then a redraw (`5ab1`) and a wait of `0xe` (`7308-730e`). Total 4096 stamps, 8192 draws.
3. `YOU FEEL A STRANGE FORCE!` and a tone; **`MAPX30` is read over the map in memory** (`7338-7341`: era 3, map 0, whatever the current era is; `52ca` prints `WRONG DISK` and waits when the file is missing, the port returns a fault).
4. A tone, then `YOU HAVE SAVED THE UNIVERSE,` / `AND COMPLETED ULTIMA ][! SEEK` / `NOW TO CONQUER WICKED EXODUS,` / `FOUND IN ULTIMA ]I[-D ]II[-P!` (`7352-73cd`; the game's own spelling).
5. `[12] = 0xff`, `[13] = 0x28` (the rocket), `[0]` = `[1]` = 0, then **for ever**: y + 1 (mod 64), x + 1 whenever the new y is a multiple of 4, redraw (`5ab1`), wait 6 (`73e1-7409`). There is no key test and no exit: the player resets the machine.

**Nothing is saved**: no `PLAYER`, `MAP*` or `MON*` write is on this path, so the files stay as the last save left them and there is **no "won" flag**. The record is not touched.

`MinaxDeath` ends with `Finished`; the host calls `ScrollStep` and waits. Because the original loop never ends, stopping it is a design question (accepted decision U2-F1, [decisions](../decisions.md)): the host stops the scroll on a key and returns to the title.

## Death triggers

All eleven jumps to `player_dies` (`0c62`) are now explained. In the original every one ends with `IS DEAD!` and the self-jump at `0c9a` (`EB FE`), so the machine must be reset and nothing is saved. The port shows the same text and, as for the explosion and sun endings (U2-F2) and by owner decision U2-P6 (2026-12-25), a key press returns to the title (`GameSession` stage `Dead`, `RestartAtTitle`). The record is cleared in memory only (`OverworldState.Die`); no write happens on this path, so the title reads the `PLAYER` file as the last save left it.

| Jump | Trigger | Where |
|---|---|---|
| `0c00`, `0c1a` | Hit points below 0 after the monsters' blows in the turn (`0be7-0c1a`) | combat (U2-E) |
| `0fc9` | Minax's strike `MINAX CRIES: DIE FOOL!` (hit points - 100, borrow), called from `106a` | monster turn (U2-E, #217) |
| `1304` | Food: the borrow out of `[53]` in `12db` (dungeon turn, `0x10`) | dungeon (U2-E) |
| `13a4` | Hit points below 0 after the random damage `((rand & ...) & 0x77) + [20]` (`1380-13a4`) | dungeon (U2-E) |
| `140d` | `A GREMLIN STOLE SOME FOOD!`: `[53]` minus 1 borrows | dungeon (U2-E) |
| `228d` | Starvation on the world map: the borrow out of `[53]` after `PASS` (`090c`, `0930`), a foot step (`25bd`) or a vehicle step (`264b`) | ported (`Bcd.Subtract`, `StepRules`) |
| `24ae` | Hit points below 0 on a damaging tile (`2495`) | ported |
| `251d` | `FIELD CAUSES 1000 DAMAGE!`: the field tile without the RING takes `0x10` from the hundreds byte `[51]` (`24e0-251b`); the code at `24fe` is the continuation after that inline text, which is why no jump targets it | ported (`StepRules.CrossRingField`) |
| `28e3` | `ARGH! A TRAP!` with no TOOLS (`[66] = 0`; with tools `ESCAPED! BY USE OF TOOLS!`) | dungeon (U2-E) |
| `39d4` | Rocket touchdown on a tile other than 8 | ported (`LandingWalk.Touchdown`) |

## Unverified

- **Host wiring (done in U2-G part 1)**: `GameSession` calls `MinaxDeath.Run` when `PlayerAttack` reports `MinaxKilled` (the kill returns to nothing: `72a0` never comes back to `0a33`, so the turn does not finish) and plays it in the original's order: the death text (`72a1-72d9`), 64 stamping passes with one redraw each (`7308`), `YOU FEEL A STRANGE FORCE!` and the closing text (`731a`, `7352`, `73b1`) and then the endless scroll (`73e1-7409`), which accepted decision U2-F1 stops on a key and returns to the title. `MAPX30` missing is `WRONG DISK` (message screen, any key returns to the title). Nothing is saved; the world in memory is discarded with the return to the title. The EXE bytes at `72a0-73ff` were read from the installed file (read only) and match the texts, the counts (`0x40` passes of `0x40` stamps), the tile `0x74`, the waits (`delay_loop` offsets `0xe` per pass, `6` per scroll step) and the two tone calls (`5fa6` at `7335` and `734c`). A key pressed during the fight and its text is dropped when the closing text appears, so it is not taken for the exit key.
- **Sounds (done)**: `5ed7` starts each pass and the two `5fa6` calls come before the closing text; the port waits for them, so the 64 passes take about 17 s with the sound on ([ULTIMAII-sound.md](ULTIMAII-sound.md#the-ending), accepted U2-G10). **Host work for later (stated, not done)**: (1) the flashes. (2) The real pass time: the port waits the `delay_loop` part (`EndingTiming`, zero at the start speed), never less than one frame (60 Hz, a host choice, accepted as U2-G1), plus the tone, because the stamping and the redraw take time the port does not model; a DOSBox run would show the real pace. (3) The cursor: `72a0` sets no cursor, so the death text goes on from where `A`ttack left it, after `--HIT!!!`; the port does the same since the command text window was built ([ULTIMAII-textwindow.md](ULTIMAII-textwindow.md)). (4) The window is 29 wide in the world (`5196`); `72a1` widens it to 40 again and the port does the same, so the ending scrolls the status panel away. (5) The first redraw of the new map happens after the first scroll step (y = 1), as in the original; until then the last stamped view stays on screen.
- **Minax strike (`0f8e`)**: `MonsterTurn.Run` already reports it and `GameSession` reaches the player's death (`0c62`) through the existing death screen on maps 1-3 (tested). The text is shown in the command text window ([ULTIMAII-textwindow.md](ULTIMAII-textwindow.md)). The strike sounds `5ef2` (`0fb5`).
- Whether the A command always reaches `2ccd` for her, how the player reaches `MAPX03`, and the hit points the kill needs (U2-E). Her slot (`MONX03` slot 31) was read from the installed files and not compared with a DOSBox run.
- The 4096 stamps use the game random generator, so the rubble pattern depends on the generator's seed (the BIOS tick); it was not compared with a DOSBox run.
- `[31]`, the text width of 40, was not matched against the closing text's line breaks.
