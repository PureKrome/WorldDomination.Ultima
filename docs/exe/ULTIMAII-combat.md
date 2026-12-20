# ULTIMAII.EXE: monsters and combat on the world map and in towns (U2-E, #194)

Status: **partly ported** in `WorldDomination.Ultima.Two.Domain.Combat` (`MonsterTurn`, `PlayerAttack`, `CombatEvent`), tested without the game files.
Spells, ship fire, the tower and dungeon engine and the host screen are **not done**; see [what is not done](#not-done-and-blockers). Companion to
[ULTIMAII-overworld.md](ULTIMAII-overworld.md), [ULTIMAII-state.md](ULTIMAII-state.md) and [ULTIMAII-commands.md](ULTIMAII-commands.md). Code addresses are `1000:xxxx`,
variables `DS:xxxx` (`[xx]`). Everything below was read from the local Ghidra listing; the function-by-function status is in the [port ledger](../port-ledger/ULTIMAII.EXE.csv).
**Inline texts were not re-read** (see [Unverified](#unverified)).

## Turn structure

A command ends in `0a33` (print CR, clear `[22]`, `[20]`, `[21]`), which dispatches on the map number `[4a]`: 0 runs the world loop `0a6e`, 1-3 the town loop
`1016`, 4 the tower loop `115f`, 5 the dungeon loop `115e`. The monster part ends in `0baf` and then the turn tail `0c1c` (ported earlier as `OverworldState.EndTurn`).
`MonsterTurn.Run` is `0a33`-`0c1a` for maps 0-3; `[20]` counts monster attacks, `[21]` hits, `[22]` the damage sum.

The `MONX##` block (see `MonsterBlock`) holds 32 slots in eight arrays: x `+137`, y `+157`, health `+177`, tile `+197`, the tile underneath `+1b7`, mode `+1d7`, step x `+1f7`,
step y `+217`. **Monsters are drawn into the map buffer itself** (the tile byte is written at the monster's cell and the old tile is kept in the under array).

## Rules ported

| Rule | Address | Port |
|---|---|---|
| World loop: slots 31 down to 1, empty tile skipped; on the horse (`[13]` = 0x22) with the step toggle `[26]` negative every monster except tiles `0x48`, `0x3c`, `0x2c` skips the turn | `0a6e-0aa4` | `MonsterTurn.WorldLoop` |
| Town loop: slots 31 down to **0**, mode `[1d7]`: 0 or 0x80+ idle, 1 hostile (`Act`), 2 follows (step by `monster_offset_x4`, no attack), 3+ wanders; every slot is followed by the guard check | `1016-1078` | `MonsterTurn.TownLoop`, `Wander` |
| Act: if both offsets are below 3 and a random byte is below 0x20, the special of tiles `0x34`, `0x38`, `0xf8`, `0x3c`; then scaled offsets (each difference x4, sign), reversed when health is below 0x0f (flee); the target cell is the player: strike, else move | `0aa7-0b4a` | `MonsterTurn.Act` |
| Specials: item 3 (BOOTS) / 4 (CLOAK) / 14 resist 3 times in 4 (random >= 0x40); otherwise the countdown `[26b]` (blocks movement), `[26c]` (blocks the player's attack), `[26d]` (costs the player the turn) is set to a random low nibble. Tile `0xf8` has no item: two extra attacks and hits and `[22]` + 0x40 | `0e70-0f4b` | `MonsterTurn.Special` |
| Strike: tile `0xfc` first tries to steal (random below 0x40, item = random and 0xf, count decremented in BCD); then a random byte: bit 7 set misses, `byte and 7` below the armour `[62]` misses; a hit adds `(health >> 2) + [22] + 1` to `[22]`, doubled on terrain 6 | `0b4d-0b9d`, `0fcd-0ff5` | `MonsterTurn.Strike`, `Steal` |
| Move: health below 0x10 gains 1; target (x+dx, y+dy) masked with 0x3f; if blocked try (x, y+dy) when dy is not 0, then (x+dx, y); a monster never steps on the player | `2122-2198`, `2201-2272` | `MonsterTurn.Move`, `Commit` |
| Passable: `[26a]` (time stopped by `N`) blocks all; tiles `0x2c` and `0x48` need target 0; others refuse target 0x10, 4, 0, accept below 0x14 or 0x70 (and 0x5c for tiles below 0x78); in a sub-map a target with x or y equal to 0 is refused | `2199-21fe` | `MonsterTurn.Passable` |
| Wander: stored step, one time in four new random signs; target must lie in 4-0x3b on both axes, differ from the player's x **and** y, and be tile `0x70` or `0x08` | `1086-1137` | `MonsterTurn.Wander` |
| Guard: tile `0x40` within 3 cells (both axes) takes 1 from the high hit-point byte (100 hit points) per turn, death on a borrow | `1040-106a`, `0f8e-0fcc` | `MonsterTurn.GuardCheck` |
| Spawn (world map only, after the loop): first free slot (31 down to 1), `random < 0x3f` = x, then a random with bit 7 clear = y (the x is stored even when the y roll fails); the counter `[60]` is incremented and its **lowest set bit** picks the kind: 1 `0x30` hp 0x10, 2 `0xfc` 0x20, 4 `0x34` 0x40, 8 `0x2c` 0x40 (water), 0x10 `0xf0` 0x80, 0x20 `0x48` 0xa0 (water), 0x40 `0x38` 0xc0, 0x80 `0xf8` 0xe0, 0 `0x3c` 0xff. The ground under the chosen cell must be `0x08` (or `0x00` for the water kinds), else the counter is put back | `0c9c-0e6d` | `MonsterTurn.Spawn` |
| Damage: `[22]` not 0 becomes `((random and [22] and 0x77) + 1)`, subtracted from `[51][52]` in BCD, death on a borrow; in a sub-map the map number `[4a]` is then subtracted again from the high byte `[51]` | `0bd1-0c1a` | `MonsterTurn.Tail` |
| Attack (`A`) on maps 0-3: refused while `[26c]` runs; target = position + direction (not masked); no monster there, or `(random >> 1) >= agility` (plain bytes), misses; in a sub-map slots 0-7 and the slot become hostile (`113a`); damage `((weapon*8 + strength) and 0xff) >> 2`; a monster survives when health >= damage (equal leaves it at 0, because the borrow test kills only when damage is larger); a guard that survives jumps to the cell with x and y swapped and goes to mode 0x84 | `2b9b-2e13`, `2c26-2c9e` | `PlayerAttack.Attack`, `Displace` |
| Kill rewards: tile `0x60` keys +2; `0xfc` a 1 in 4 tool and a random item 1-15 +1; `0xf0` a 1 in 4 item 5, torches + (random and 3) + 1; `0xf8` item 1 or 2 +1; every kill gold + ((random and 0x17) or 1) and experience + (random and 3) + 1, in BCD with the carry | `2cd4-2e03` | `PlayerAttack.Kill` |

Draw order of the random numbers follows the original call order, so a seeded `OriginalRandom` reproduces it.

## Not done and blockers

1. **Tower and dungeon (`[4a]` 4 and 5)**: the main loop (`115e`, `115f`, `27c0`), the cell reader `1451`, `D`escend/`K`limb level changes (`3823`, `382a`, `3844`), the attack branch `2e16-2f6c` and the dungeon monsters are decoded only as far as the entry points. Not ported.
2. **Spells (`C`, `M`)**: `cmd_C` (`310b`) prints the readied spell, refuses with no wand or staff, subtracts one charge and then jumps by spell number 1-8 to code that changes the dungeon level (`382a`, `3844`), searches for a target (`330c`) or sets the light timer `[26] = 0x96`. Six of the nine spells need the dungeon engine, so none is ported.
3. **Guard kill (`72a0`)**: killing a guard (tile `0x40`) runs a sequence that writes tile `0x74` over random cells 0x40 times per round, redraws and then reads `MAPX30` into the map. It reads an inline file name and texts that were not reviewed; only `GuardKilled` is reported.
4. **Fire (`F`, `35c1`)**, ship guns, and the other commands the issue lists as related are not ported.
5. **Host wiring**: the new `MonsterTurn` and `PlayerAttack` are not yet called from the window host (`Two.Application`), so the game cannot be fought in the window. `CombatEvent` carries what the host must show.
6. The `[2]`/`[3]` dungeon facing variables (see the overworld blockers) remain open.

## Unverified

The installed `ULTIMAII.EXE` was overwritten by mistake while this slice was written (see the PR), so **no inline text could be read**. These need checking against the EXE once it is restored; nothing in the code depends on them (texts are host-side):

| Text call | Meaning to confirm |
|---|---|
| `0e9b`, `0eed`, `0f70` | the three "resisted" messages |
| `0e70`, `0ec2`, `0f12`, `0f48` | the four special-attack messages |
| `0ff5` | the theft message |
| `0f8f` | the guard strike message |
| `2bad` | the refusal text (`PARALIZED!` by the commands note) |
| `2bec`, `2c8f`, `2da2`, `2dd6`, `2f02` ... | hit, guard gone, killed, gold, experience |
| `2e09` | the miss text |

Also unverified: after a resisted special the original `RET`s with `AL` left as the print routine leaves it; the port assumes it never equals one of the compared tiles. The pub gossip item (bugs row 15) and the shop counter (row 16) are in [bugs and differences](../bugs_and_differences.md).
