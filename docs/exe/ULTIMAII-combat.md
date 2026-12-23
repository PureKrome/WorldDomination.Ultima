# ULTIMAII.EXE: monsters and combat on the world map and in towns (U2-E, #194)

Status: **partly ported** in `WorldDomination.Ultima.Two.Domain.Combat` (`MonsterTurn`, `PlayerAttack`, `CombatEvent`), tested without the game files.
The spells that act in the tower and dungeon, the tower and dungeon engine and the combat texts on screen are **not done**; see [what is not done](#not-done-and-blockers). Companion to
[ULTIMAII-overworld.md](ULTIMAII-overworld.md), [ULTIMAII-state.md](ULTIMAII-state.md) and [ULTIMAII-commands.md](ULTIMAII-commands.md). Code addresses are `1000:xxxx`,
variables `DS:xxxx` (`[xx]`). Everything below was read from the local Ghidra listing; the function-by-function status is in the [port ledger](../port-ledger/ULTIMAII.EXE.csv).
**Inline texts were read from the restored EXE on 2026-12-21** (see [Verified texts](#verified-texts) and [Unverified](#unverified)).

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
| Town loop: slots 31 down to **0**, mode `[1d7]`: 0 or 0x80+ idle, 1 hostile (`Act`), 2 follows (step by `monster_offset_x4`, no attack), 3+ wanders; every slot is followed by the Minax check | `1016-1078` | `MonsterTurn.TownLoop`, `Wander` |
| Act: if both offsets are below 3 and a random byte is below 0x20, the special of tiles `0x34`, `0x38`, `0xf8`, `0x3c`; then scaled offsets (each difference x4, sign), reversed when health is below 0x0f (flee); the target cell is the player: strike, else move | `0aa7-0b4a` | `MonsterTurn.Act` |
| Specials: item 3 (BOOTS) / 4 (CLOAK) / 14 resist 3 times in 4 (random >= 0x40); otherwise the countdown `[26b]` (blocks movement), `[26c]` (blocks the player's attack), `[26d]` (costs the player the turn) is set to a random low nibble. Tile `0xf8` has no item: two extra attacks and hits and `[22]` + 0x40 | `0e70-0f4b` | `MonsterTurn.Special` |
| Strike: tile `0xfc` first tries to steal (random below 0x40, item = random and 0xf, count decremented in BCD); then a random byte: bit 7 set misses, `byte and 7` below the armour `[62]` misses; a hit adds `(health >> 2) + [22] + 1` to `[22]`, doubled on terrain 6 | `0b4d-0b9d`, `0fcd-0ff5` | `MonsterTurn.Strike`, `Steal` |
| Move: health below 0x10 gains 1; target (x+dx, y+dy) masked with 0x3f; if blocked try (x, y+dy) when dy is not 0, then (x+dx, y); a monster never steps on the player | `2122-2198`, `2201-2272` | `MonsterTurn.Move`, `Commit` |
| Passable: `[26a]` (time stopped by `N`) blocks all; tiles `0x2c` and `0x48` need target 0; others refuse target 0x10, 4, 0, accept below 0x14 or 0x70 (and 0x5c for tiles below 0x78); in a sub-map a target with x or y equal to 0 is refused | `2199-21fe` | `MonsterTurn.Passable` |
| Wander: stored step, one time in four new random signs; target must lie in 4-0x3b on both axes, differ from the player's x **and** y, and be tile `0x70` or `0x08` | `1086-1137` | `MonsterTurn.Wander` |
| Minax: tile `0x40` within 3 cells (both axes) takes 1 from the high hit-point byte (100 hit points) per turn, death on a borrow | `1040-106a`, `0f8e-0fcc` | `MonsterTurn.MinaxCheck` |
| M)agic: reads a digit (`2028`, other keys ignored) and stores it as the readied spell `[63]`, 0 to 9 (0 = none, 1 to 9 = `LIGHT`, `DOWN LADDER`, `UP LADDER`, `PASSWALL`, `SURFACE`, `PRAYER`, `MAGIC MISSILE`, `BLINK`, `KILL`; the name is entry `0x24 + n` of the table at `4c60`); no other check | `3b92-3bcb` | `SpellCasting.ReadySpell` |
| C)ast on maps 0-3: no wand or staff (items 1 and 2, plain-byte sum 0) refuses; no readied spell ends; no charge refuses; otherwise one BCD charge `[b6 + n]` is used and the spell does nothing (`-FAILED!`) | `3154-31df` | `SpellCasting.Cast` |
| F)ire needs the ship avatar `[13] = 0x24` (else `WHAT?`), then a direction; the shot reaches the one cell next to the ship (`23e6`); no monster there is a miss; otherwise `random or 0x20` hit points, no hit roll, no hostile switch, then the attack's kill rules | `35c1-3619`, `23e6` | `ShipFire` |
| Spawn (world map only, after the loop): first free slot (31 down to 1), `random < 0x3f` = x, then a random with bit 7 clear = y (the x is stored even when the y roll fails); the counter `[60]` is incremented and its **lowest set bit** picks the kind: 1 `0x30` hp 0x10, 2 `0xfc` 0x20, 4 `0x34` 0x40, 8 `0x2c` 0x40 (water), 0x10 `0xf0` 0x80, 0x20 `0x48` 0xa0 (water), 0x40 `0x38` 0xc0, 0x80 `0xf8` 0xe0, 0 `0x3c` 0xff. The ground under the chosen cell must be `0x08` (or `0x00` for the water kinds), else the counter is put back | `0c9c-0e6d` | `MonsterTurn.Spawn` |
| Damage: `[22]` not 0 becomes `((random and [22] and 0x77) + 1)`, subtracted from `[51][52]` in BCD, death on a borrow; in a sub-map the map number `[4a]` is then subtracted again from the high byte `[51]` | `0bd1-0c1a` | `MonsterTurn.Tail` |
| Attack (`A`) on maps 0-3: refused while `[26c]` runs; target = position + direction (not masked); no monster there, or `(random >> 1) >= agility` (plain bytes), misses; in a sub-map slots 0-7 and the slot become hostile (`113a`); damage `((weapon*8 + strength + carry) and 0xff) >> 2` (`2bfb-2c0e`: three `ADD AL,AL`, then `ADC AL,[4b]` takes the carry of the third; only a weapon byte of 0x20 or more has one); a monster survives when health >= damage (equal leaves it at 0, because the borrow test kills only when damage is larger); Minax, if he survives, jumps to the cell with x and y swapped and goes to mode 0x84 | `2b9b-2e13`, `2c26-2c9e` | `PlayerAttack.Attack`, `Displace` |
| Kill rewards: tile `0x60` keys +2; `0xfc` a 1 in 4 tool and a random item 1-15 +1; `0xf0` a 1 in 4 item 5, torches + (random and 3) + 1; `0xf8` item 1 or 2 +1; every kill gold + ((random and 0x17) or 1) and experience + (random and 3) + 1, in BCD with the carry | `2cd4-2e03` | `PlayerAttack.Kill` |

Draw order of the random numbers follows the original call order, so a seeded `OriginalRandom` reproduces it.

## Not done and blockers

1. **Tower and dungeon (`[4a]` 4 and 5)**: the main loop (`115e`, `115f`, `27c0`), the cell reader `1451`, `D`escend/`K`limb level changes (`3823`, `382a`, `3844`), the attack branch `2e16-2f6c` and the dungeon monsters are decoded only as far as the entry points. Not ported.
2. **Spells (`C`, `M`)**: ported outside the tower and dungeon in `Domain/Spells/SpellCasting` (see the rules table). Everything after the map-number test at `31c9` (`31e2-3309`) acts only on maps 4 and 5: spell 1 sets the light timer `[26] = 0x96` (`321c`), 2 and 3 change the dungeon level (`382a`), 4 (`3272`) opens a wall cell, 5 leaves the dungeon (`3844`), 6 (`PRAYER`, `32a5`) is decoded only as a branch (a random byte with bit 7 set fails, otherwise it jumps to `3301`, the path spell 9 uses; its effect in play is not confirmed), 7 (`32ad`) is the magic missile (damage `[56] * 2 + 0x1e` off the target ahead, `330c`), 8 (`32d2`) teleports to a random free cell of the level, 9 kills the monster ahead (`3301`, `2ed1`). These are not ported: they need the dungeon engine (#194).
3. **Minax kill (`72a0`)** (ported in U2-F and run by `GameSession` since U2-G part 1): killing Minax (tile `0x40`) runs a sequence that writes tile `0x74` over random cells 0x40 times per round, redraws and then reads `MAPX30` into the map. It prints `MINAX IS DEAD!!` and, on the next line (a CR, byte `0x8d`), `ALL HER WORKS SHALL DIE!` (`72a9`), then the "YOU FEEL A STRANGE FORCE!" and "YOU HAVE SAVED THE UNIVERSE, AND COMPLETED ULTIMA ][!" texts (`731a`, `7352`) and reads `MAPX30` through `52ca`: this is the ending, owned by U2-F (#218). Only `MinaxKilled` is reported here.
4. Of the other commands the issue lists as related, `D`, `K`, `I` and `X` are not ported (`R` and `W` are in [commands](ULTIMAII-commands.md#domain-commands-without-the-dungeon-track-b), `N` in [time doors](ULTIMAII-timedoors.md)).
5. **Host wiring (done for maps 0-3):** `GameSession` runs `MonsterTurn` after every command and handles `A` and `F` with their direction key (the original gives up after 65536 empty polls; the host waits for a key and treats a non-direction key as giving up), `M` with its digit and `C`. The `CombatEvent` texts are not shown yet (they need the command text window). Maps 4 and 5 ignore `A`. The RNG is seeded from the clock (the original seeds from the BIOS tick, `0112`).
6. The `[2]`/`[3]` dungeon facing variables (see the overworld blockers) remain open.

## Verified texts

Read from the restored `ULTIMAII.EXE` (37,344 bytes) on 2026-12-21 with `tools/Find-U2InlineStrings.ps1 -ListText` writing to a temp folder (the call address is the text address minus 3; `\r` is byte `0x8d`). The mapping of each text to its rule matches the code in `0e70-0f8d`; nothing in the code depends on the wording (texts are host-side).

| Call | Text | Rule |
|---|---|---|
| `0e70` | `LEGS PARALIZED!` | special that sets `[26b]` (movement block) |
| `0e9b` | `SAVED BY MAGICAL BOOTS!` | its resisted message (boots item) |
| `0ec2` | `ARMS PARALIZED!` | special that sets `[26c]` (attack block) |
| `0eed` | `SAVED BY MAGICAL CLOAK` | its resisted message (cloak item) |
| `0f12` | `MAGIC MISSILE!` | tile `0xf8` special: two extra attacks and hits, `[22]` + 0x40 (no item resists it) |
| `0f48` | `SLEEP SPELL!` | special that sets `[26d]` (action block) |
| `0f70` | `SAVED BY IDOL!` | its resisted message (idol item) |
| `0f8f` | `MINAX CRIES: DIE FOOL!` | strike of tile `0x40` within three cells (`0f8e`) |
| `0ff5` | `A THIEF STOLE SOMETHING!` | theft |
| `2b8f` | `ATTACK--` | `A` prompt |
| `2bad` | `PARALIZED!` | attack refused while `[26c]` runs |
| `2bec` | `--HIT!!!` | player hit |
| `2c8f` | `SHE'S GONE!!!` | struck Minax survives and jumps away (`2c38-2c8f`) |
| `2da2` | `KILLED--GOLD+` | kill, gold |
| `2dd6` | `--EXP.+` | kill, experience |
| `2e09` | `--MISS` | player misses |
| `2e8e` | `HIT!` | dungeon attack branch (not ported) |
| `2f02` | `KILLED--GOLD+` | dungeon attack kill (not ported) |
| `72a6`, `7317`, `734f`, `73ae` | `MINAX IS DEAD!!` ..., `YOU FEEL A STRANGE FORCE!`, the ending texts | `72a0` ending sequence (U2-F, #218) |

The test at `2ccd` (`CMP AL,0x40; JNZ 2cd3; CALL 72a0; JMP 0a33`) is confirmed in the listing: killing tile `0x40` runs the ending, so tile `0x40` is Minax.

## Unverified

The host still shows no combat event text; wiring them is part of the remaining U2-E work. After a resisted special the original `RET`s with `AL` left as the print routine leaves it; the port assumes it never equals one of the compared tiles (not checked against the print routine). The pub gossip item (bugs row 15) and the shop counter (row 16) are in [bugs and differences](../bugs_and_differences.md). Two host choices are not from the EXE: a non-direction key after `F` gives up and the turn still passes (as for `A`), and `F`, `M` and `C` are ignored on maps 4 and 5 (the same stance as `A`).

## Tower and dungeon engine: decoded as far as read, not ported

Read from the listing for the next slice (all `1000:`; texts unread):

- **Entry and loop.** `0873` sends `[4a] >= 4` to `27c0`: if `[26d]` is set it prints a text 0x14 times and ends the turn (`27c1-27ee`); else it prints the prompt, polls keys with a long delay (`27f2-2827`) and dispatches: north key `[26e]` = forward (`2861`), west key = turn (`2912`), east key = the other turn (`2944`), south key = step back (`2977`), space = pass (`29bc`), anything else `dispatch_command`. After the command `0a33` sends `[4a]` 5 to `115e` and 4 to `115f`; both run the dungeon monster loop (`1160-1291`), then redraw (`6000`), `consume_food(0x10)` (`12d2`) and `draw_status_panel`.
- **Map and facing.** A dungeon or tower map is 16 levels of 16 x 16 cells in the `MAPX##` buffer: `1451` reads `base + level * 256 + y * 16 + x` (`[25]` = level, `[23]`, `[24]` = cell); the cell byte has the terrain in the high nibble and the monster number in the low nibble (`1263`, `1288`: `and 0xf0`, `or monster`). `[2]`, `[3]` are the facing step (`2920-2974` rotate it: `(dx, dy)` becomes `(dy, 0)` or `(0, -dx)`).
- **Forward step (`2861-28cd`).** A cell ahead with a non-zero low nibble or the value `0x80` refuses; the move adds `[2]`, `[3]` to `[0]`, `[1]` (masked with 0x3f); then a random byte below the level `[25]` springs a trap: the screen is cleared, a sound, and the tools counter `[66]` decides (0 = `player_dies`, else one tool is used). Stepping back (`2977`) refuses when `[16] and 0x8f` is set.
- **Monster loop (`1160-1308`).** Slots 31 to 1 with a non-zero tile; offsets by `152e` (signs); health below 0x0f flees; the monster moves along x then y when the target cell (`143c`, `144c`) is on its level and free (`and 0x7f` zero); the cell's monster number is moved with it. A monster on the player's cell (`1308`) strikes: 1 in 4 at most (random below 0x40), by monster number 2, 5 and 7 specials (`13ab`: `[26] = 0`; `13da`: food `[53]` - 1, death on a borrow; `1410`: `[26d]` = random and 7), otherwise the armour test (`and 7` against `[62]`, bit 7 misses) and damage `(random and 0x77) + (level * 4 and 0x77)` in BCD off `[52]`, death on a borrow.
- **Spawn (`147f-152b`).** One free slot: x and y are `(random and 7) * 2 + 1`; the cell must be free; `[DI + 0x1b7]` takes `slot / 2`, the kind is `(random and 7)` limited by the level (`2 * kind <= level`); health `(kind * 2 + level) * 8 or 0x10`.
- **Level changes (`3823`, `382a`, `3844`, `3381`).** `D` and `K` need `[14] and 0x20` and `[14] and 0x10` (cell flags); in a tower `D` and `K` swap roles (`3358-337e`, `3819-3820`); level 0 going up leaves through `3844` (saved position, map 0 reloaded, `PLAYER` written).
- **Renderer: ported (U2-E2, #219).** `6000` and the routines `6078-68ed`, which set `[14]`, `[15]`, `[16]`, are in [ULTIMAII-dungeon-render.md](ULTIMAII-dungeon-render.md) with the interface the engine uses.
- **Not read:** the dungeon attack branch `2e16-2f6c` beyond what the table lists, `cmd_F` (`35c1`), `cmd_C` effects (`3224-3301`) and the `M`agic/`I`gnite/`X`it handlers.

The renderer and the cell flags it computes are now ported (see above); the engine is the remaining work.

## Naming: tile `0x40` is Minax

The first rules pass called monster tile `0x40` a "guard". It is Minax, **verified against the restored EXE on 2026-12-21**: the text printed at `0f8f` is `MINAX CRIES: DIE FOOL!`, `2c8f` prints `SHE'S GONE!!!`, and the kill path at `2ccd` calls `72a0`, whose first text is `MINAX IS DEAD!!` (with `ALL HER WORKS SHALL DIE!` on the next line). (Worker 65's earlier read of a pre-overwrite copy agrees.) The code uses `MinaxCheck`, `MinaxStrike`, `MinaxDisplaced` and `MinaxKilled`.
