# ULTIMAII.EXE: the command text window, the status panel and the command loop (U2-G host)

Status: **ported** in `Two.Presentation` (`CommandWindow`, `GameSession.World`, `CombatTexts`, `CommandTiming`), tested without the game files. Companion to
[ULTIMAII-commands.md](ULTIMAII-commands.md) (the handlers), [ULTIMAII-combat.md](ULTIMAII-combat.md) (the combat texts) and [ULTIMAII-overworld.md](ULTIMAII-overworld.md)
(the step rules). Addresses are `1000:`; variables are `DS:` (`[xx]`).

## Printing

`put_char` (`5003`) masks bit 7, so `0x8d` in an inline text is a carriage return like `0x0d`. A carriage return goes to column `[54f]` (0) of the next row; on row `0x18`
the rows `0x14` to `0x17` scroll up one line (`INT 10h AH=6`, `5025-5034`). The right edge of the scrolled window is the width `[31]` (`502c`), and a character past column
`[31]` wraps (`504e-5055`).

## Status panel (`50f9-51a4`)

| Row | Text at column 30 | Value | Colour |
|---|---|---|---|
| 20 | `H.P.=` | `[51][52]`, four BCD digits | colour 2 when `[51]` is 0 (`511c-5120`) |
| 21 | `FOOD=` | `[53][54]` | colour 2 when `[53]` is 0 (`5147-514b`) |
| 22 | `EXP.=` | `[56][57]` | white |
| 23 | `GOLD=` | `[58][59]` | white |

The routine sets `[31]` = `0x28` while it prints (`50f9`), then `[31]` = `0x1d` and the cursor to column 0, row 23 (`5196-51a1`). So in the game the text window is
columns 0 to 29, and the status panel does not scroll with it. Colour 2 is what `53df` sets in graphics mode (`[478]` = 1, `4a56`): magenta in palette 1. It is drawn at
world start (`086c`), at the end of every turn (`0c1c`), at death (`0c7f`), and by the dungeon turn (`12d5`) and `Z` (`48c7`).

## Command loop (`086f-0a2f`)

1. `CMD: ` (`087e`).
2. While `[26d]` is not 0 (a sleep spell): `Z` twenty times with a wait after each (`08a7-08c3`), then `0a33`. No key is read.
3. Else poll `get_key`. With no key for long enough (below) it prints `PASS` (`0904`) and takes food (`090c`).
4. The space bar prints `PASS` (`0945`) and takes food. The four direction codes move (below). Any other key goes to `dispatch_command` (`09fb`): `A` to `Z` jump to the
   handler; anything else, key 0 included (other extended keys, Ctrl+E/N/W), prints `-ILLEGAL COMMAND!` (`2275`) and ends through `0a30`.

Every command but a step clears the step toggle `[26]` first (`0942`, `0901`, `09f7`).

**Food for a pass** (`090c-0933`): `SBB AL,0x0a` with `DAS` on `[55]`, borrowing into `[54]` and `[53]`, which takes BCD 10; a borrow out of `[53]` is death. The `P`
command (`3dbc`) takes none.

**Tails.** `0a30` is the beep (`5c95`) and then `0a33`. `0a33` prints a carriage return, clears `[20]`-`[22]`, runs the monsters (`0a6e` or `1016` for maps 0-3), draws the
status panel (`0c1c`), sets the view mode, moves the era gate, counts down the four timers (`0c1c-0c5b`) and returns to `086f`.

## Steps

The direction word (`NORTH`, `SOUTH`, `WEST`, `EAST`: `0959`, `0980`, `09a7`, `09cd`) is printed before the tile is checked. The check (`2423`) can print
`\nRING PROTECTS FROM FIELD!` (`24bc`), `\nFIELD CAUSES 1000 DAMAGE!` (`24e0`) and `--PARALIZED!` and a new line (`2527`, then it refuses). A refused step prints
`--INVALID MOVE!` (`0a02`) and ends through `0a30`, so a paralysed step shows both.

## Direction read (`2362-23e5`)

Keys that are not one of the four directions are ignored (`23ae` jumps back to the poll). After 65,536 empty polls (`[1f]`, `[20]`) it prints `PASS` (`238a`) and ends the
command through `0a30` (`2392`); that pass costs no food. The direction's word is printed (`23b0-23dc`).

## Command texts wired so far

| Command | Text | Addresses |
|---|---|---|
| `A` | `ATTACK--`; `PARALIZED!` and `0a30` while `[26c]` runs, **before** the direction read; else the direction word, then `--HIT!!!` or `--MISS` | `2b8f-2e13` |
| `A` kill | `--HIT!!!`, new line, `KILLED--GOLD+nn--EXP.+nn` | `2bec`, `2da2`, `2dd6` |
| Minax survives | `--HIT!!!`, new line, `SHE'S GONE!!!` | `2c8f` |
| `F` | `FIRE`; ` WHAT?` and `0a30` when not a ship; else ` DIRECT-` and the direction word. A shot that hits and does not kill prints nothing: `3619` jumps to `2c19`, past `--HIT!!!` | `35c1-3619` |
| `M` | `MAGIC SPELL READY #`, the digit and a new line (`2028`), `SPELL READY => ` and the name (table `4c60`, entry `0x24 + n`) | `3b92-3bcb` |
| `C` | `CAST-` and the readied spell's name; then `\nNEED WAND OR STAFF!`, nothing (no spell readied), `\nNO SPELL!` (no charge) or `-FAILED!` | `310b-31df` |

Monster-turn texts are in [ULTIMAII-combat.md](ULTIMAII-combat.md#verified-texts). A special attack prints its own line before the protective item is tested, so a resisted
attack shows two lines (`0e70` then `0e9b`, and the three siblings). The ending (`72a0`) goes on from the cursor after `--HIT!!!`; its text starts with two carriage returns.

## E, N and T

In `GameSession.Actions`, on the maps 0-3.

| Command | Flow | Addresses |
|---|---|---|
| `E` | `ENTER`; inside a map or on nothing enterable ` WHAT?` (`0a33`); in a vehicle `-ONLY ON FOOT!` (`0a30`); on a sign `-THE SIGN READS:`, new line and `ANOS:` with `LEGENDS!`, `9,000,000 B.C.`, `1423 B.C.`, `1990 A.D.` (`[49]` 0-3) or `2112 A.D.`; else `-VILLAGE`, `-TOWN` or `-CASTLE` | `3389-35be` |
| `N` | `NEGATE TIME`, then ` HOW?` with `YOU'RE NOT EINSTEIN`, or `YOU RUB A COIN...`; both end at `0a33` | `3bce-3c2b` |
| `T` | `TRANSACT-` before the direction read; then the word and what [the talk notes](ULTIMAII-talk.md) describe. A menu waits for its key with no time-out and no idle `PASS`. Not enough gold ends at `0a30` | `4050-42f1` |

A tower or dungeon has no host yet: `E` there prints nothing and does nothing, as the other unwired letters do. The port does not enter them, so that the player is
not left on a map with no view and no commands. The original prints `ENTER-TOWER` or `ENTER-DUNGEON` and enters; leaving that out is accepted until the dungeon host exists ([U2-G5](../decisions.md)). Time gates print no text; only their sound (`StepEffects.EraGateSound`) is left to the speaker milestone.

## Waits

At `cycles=500` (2 µs an instruction, the rule of `BootTiming`), counting the game's own instructions and an `INT` as one. These are estimates. The first three are
[difference D31](../bugs_and_differences.md) (accepted); the pause after a `TLK` line is covered by [U2-G5](../decisions.md) (accepted).

| Wait | Count | At the start speed |
|---|---|---|
| Idle `PASS` | 64 passes (`[22]` from `0xc0`) of 256 polls (20 instructions each) plus about 11,000 instructions of map scan and tile rotation per pass | about 2.1 s |
| Direction read | 65,536 polls of 19 instructions | about 2.5 s |
| Sleeping turn | 20 waits of 255 x 7 instructions | about 71 ms |
| After a `TLK` person speaks (`4211-4221`) | 3 rounds of a 0xffff count and `delay_loop` at byte offset 4 | about 0.8 s |

## Unverified

- The pause after a `TLK` person speaks (about 0.8 s) is an instruction count, not measured (U2-G5).
- What a player sees on `E` at a tower or dungeon until the dungeon host exists (U2-G5): the port does nothing.
- The real lengths of the other three waits (no DOSBox measurement; the recordings show repeated idle `PASS` lines but no interval could be taken). The idle count leaves out the
  redraw of cells that change every pass (water, the force field), so the original is slower on a map with much water.
- In the plane (`[13]` = `0x26`) each idle pass also plays a sound (`08dc-08e3`, `5ec7`, 12.9 ms by [the sound notes](ULTIMAII-sound.md)), which the idle estimate leaves out; the plane cannot be boarded in the host yet.
- Where the cursor is drawn: the recordings are cropped at the bottom. The port draws no cursor.
- No side-by-side DOSBox comparison of the window; the layout is from the code and agrees with the recording notes (4 rows, status at columns 30-38, magenta below 100).

## Not done

The beep and the other sounds (accepted decision U2-G2, the speaker milestone), the flashes of the map view on a special attack (`4b26`) and on a hit (`5255`, `523e`), the
animated tiles (`4ae6-4afc`), the cursor, and the texts of the commands that have no key yet.
