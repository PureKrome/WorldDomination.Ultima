# ULTIMAII.EXE: monsters and combat on the world map and in towns (U2-E, #194)

Status: **partly ported** in `WorldDomination.Ultima.Two.Domain.Combat` (`MonsterTurn`, `PlayerAttack`, `CombatEvent`), tested without the game files.
The tower and dungeon attack and spells are in the [dungeon engine](ULTIMAII-dungeon-engine.md#attack); see [what is not done](#not-done-and-blockers). Companion to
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
| Attack (`A`) on maps 0-3: refused while `[26c]` runs; target = position + direction (not masked); no monster there, or `(random >> 1) >= agility` (plain bytes), misses; in a sub-map slots 0-7 and the slot become hostile (`113a`); damage `((weapon*8 + strength + carry) and 0xff) >> 2` (`2bfb-2c0e`: three `ADD AL,AL`, then `ADC AL,[4b]` takes the carry of the third; only a weapon byte of 0x20 or more has one); a monster survives when health >= damage (equal leaves it at 0, because the borrow test kills only when damage is larger); Minax, if he survives, jumps to the cell with x and y swapped and goes to mode 0x84; the search `23e6` never finds slot 0 (bugs row 27, fix `FixAttackSlotZero`) | `2b9b-2e13`, `2c26-2c9e` | `PlayerAttack.Attack`, `Displace` |
| Kill rewards: tile `0x60` keys +2; `0xfc` a 1 in 4 tool and a random item 1-15 +1; `0xf0` a 1 in 4 item 5, torches + (random and 3) + 1; `0xf8` item 1 or 2 +1; every kill gold + ((random and 0x17) or 1) and experience + (random and 3) + 1, in BCD with the carry | `2cd4-2e03` | `PlayerAttack.Kill` |

Draw order of the random numbers follows the original call order, so a seeded `OriginalRandom` reproduces it.

## Not done and blockers

1. **Tower and dungeon (`[4a]` 4 and 5)**: movement, the monster turn, `D`/`K`, the attack and the spells are ported ([engine](ULTIMAII-dungeon-engine.md)) and wired into the host ([host](ULTIMAII-dungeon-engine.md#host)).
2. **Spells (`C`, `M`)**: ported: the tests and the charge in `Domain/Spells/SpellCasting` (see the rules table), the effects on maps 4 and 5 (`31e2-3309`) in `Domain/Dungeon/DungeonSpells` ([engine](ULTIMAII-dungeon-engine.md#spells)). What `PRAYER` does in play is not confirmed.
3. **Minax kill (`72a0`)** (ported in U2-F and run by `GameSession` since U2-G part 1): killing Minax (tile `0x40`) runs a sequence that writes tile `0x74` over random cells 0x40 times per round, redraws and then reads `MAPX30` into the map. It prints `MINAX IS DEAD!!` and, on the next line (a CR, byte `0x8d`), `ALL HER WORKS SHALL DIE!` (`72a9`), then the "YOU FEEL A STRANGE FORCE!" and "YOU HAVE SAVED THE UNIVERSE, AND COMPLETED ULTIMA ][!" texts (`731a`, `7352`) and reads `MAPX30` through `52ca`: this is the ending, owned by U2-F (#218). Only `MinaxKilled` is reported here.
4. Of the other commands the issue lists as related, `D`, `K`, `I` and `X` are in the [engine](ULTIMAII-dungeon-engine.md#level-changes-i-and-x) (`R` and `W` are in [commands](ULTIMAII-commands.md#domain-commands-without-the-dungeon-track-b), `N` in [time doors](ULTIMAII-timedoors.md)).
5. **Host wiring (done for maps 0-3):** `GameSession` runs `MonsterTurn` after every command and handles `A` and `F` with their direction key (the original gives up after 65536 empty polls; the port does the same, ignoring other keys), `M` with its digit and `C`. The `CombatEvent` texts are shown in the command text window ([ULTIMAII-textwindow.md](ULTIMAII-textwindow.md)). On maps 4 and 5 the letters have their own behaviour ([table](ULTIMAII-dungeon-engine.md#every-letter-on-maps-4-and-5)). The RNG is seeded from the clock (the original seeds from the BIOS tick, `0112`).
6. `[2]`/`[3]` are the dungeon facing step ([engine](ULTIMAII-dungeon-engine.md#map-position-and-facing)).

## Flashes

Read from the local Ghidra listing (2026-12-25) and checked against the bytes of the restored EXE (`5238-52c9`). The original draws every flash by **XOR** straight into CGA memory, then calls a tone routine, which busy-waits, and draws the same flash again to take it away. So a flash is on the screen for the tone's busy time. Ported as `ScreenFlash`, `CombatCues` (Domain) and `GameSession.Flash.cs`, `CgaVideo.InvertPlayfield` and `CgaVideo.XorTile` (host).

| Routine | What it draws |
|---|---|
| `4b26` (`4b35` for each bank, `B800` and `BA00`) | XOR `0xffff` over the first `0x1900` bytes of each bank: pixel rows 0 to 159 (the view, not the text window); colour `c` becomes `3 - c`. |
| `5255` | the disc on the player: pixel x `0x90`, y `0x50` (view column 9, row 5), through `527f` and `4c1e` with the bitmap at `5288`. |
| `523e` | tests `[1a]` then `[19]`: `[1a]` = 1 south, disc at (`0x90`, `0x60`) (`525e`); -1 north, (`0x90`, `0x40`) (`5267`); else `[19]` = 1 east, (`0xa0`, `0x50`) (`5270`); -1 west, (`0x80`, `0x50`) (`5279`); else falls into `5255`, the centre. |
| `4c1e` | XORs a 16-row, 4-byte tile (`CS:[BX*2+48dc]` gives each row's segment, `x shr 2` the byte column), so a second call removes it. |

The disc (`5288`, after its `04 10` header) is 16 rows: eight rows (`00 0f f0 00`, `00 ff ff 00`, `03 ff ff c0`, `0f ff ff f0` twice, `3f ff ff fc` three times), then the same eight in reverse order: a solid colour-3 circle, which turns each pixel it covers into `c xor 3`.

| Site | Flash | Around | What |
|---|---|---|---|
| `0e84`-`0e8a`, `0ed6`-`0edc`, `0f25`-`0f2b`, `0f59`-`0f5f` | inversion | `5fc3` (1.30 s) | the four specials, after their text and before the protective item is tested (so also when it saves) |
| `0fb2`-`0fb8` | disc at the centre (`[19]`, `[1a]` cleared at `0fac`) | `5ef2` (144 ms) | Minax's strike |
| `0bc6`-`0bcc` | centre disc (`5255`) | `5ef2` | each monster hit in the tail, after `5eac` (36 ms) for each attack (`0bb9`) and after the view is drawn (`0baf`) |
| `2be6` to `2c2a` / `2e03` | disc toward the direction read | `5ed7` (251 ms) | the player's hit (`A`): drawn before `--HIT!!!`, taken away at the end of the strike (surviving monster `2c2a`, kill after the texts `2e03`) |
| `360b` to `2c2a` / `2e03` | disc toward the direction read | `5ed7` | `F`ire, which joins `2c19` |
| `2c38`-`2c3e` | inversion | `5fa6` (1.54 s) | Minax struck and alive, before she jumps |
| `2506`-`250c` | centre disc (`[19]`, `[1a]` cleared at `24fe`) | `5ef2` | the ring field crossed without the ring (the ring's `24da` sounds the tone with no flash) |
| `1368`-`136e` | inversion | `5ef2` | a monster's hit in a tower or dungeon (`1354` sounds `5eac` for every swing) |
| `2e96`-`2e9c` | disc, cell from `[19]`/`[1a]` as they were left | `5ed7` | the dungeon attack, only on a hit (`2e8d` is reached after the hit roll and the slot search; a miss or no target goes to `2f64`): drawn **on the player's cell** by owner decision, see below |

Other facts. A killed Minax (`2ccd`) calls `72a0` and never takes the disc away; the ending's first redraw is where it goes (unverified). With the sound off (`[54d]`, Ctrl+S) every routine returns after 19 instructions, so the original draws and removes the flash within 40 microseconds and none is seen. The `A` target cell is `[0]`/`[1]` plus `[19]`/`[1a]`, which `2362` zeroes before the direction read (`23b9`, `23c7`, `23d4`, `23e1`).

**Port.** `CombatCues` lists the tones in the original's call order, each with its flash. `GameSession` asks for the tones as before and, for a cue with a flash, shows the flash from where that tone starts in the action's sounds for the tone's busy time (`SpeakerTimeline.TotalMicroseconds`, counted at `cycles=500`, so an estimate like the other waits). The game does not wait ([U2-G2](../decisions/u2.md), [U2-G12](../decisions/u2.md)); a flash shorter than one 60 Hz frame is not shown. The XOR is applied to video memory only around each composed frame and removed again, so the view is never left changed.

**The dungeon attack's disc (`2e96`, `2e9c`) is drawn on the player's cell (pixel 144, 80), by owner decision (U2-G12; a deviation).** In a tower or dungeon `A` does not read a direction, so `[19]` and `[1a]` hold what the last writer left: the town and dungeon monster code (`0b13`-`0b22`, `1093`-`10cb`, `11a7`-`11b2`, `152e` called from the dungeon monster loop at `1194`, which stores them at `153b`/`154a`), `2362`, `29dd` and `4f20`. In a dungeon that is probably the last processed monster's scaled offset, but the scratch bytes are not ported and nobody traced which writer runs last in play, so the original's cell is unknown; the derived cell was not chosen.

**The view under the attack disc (#289, owner decision option C, 2026-12-26; U2-G12 part 5; the world attack and the ship's fire, #298).** In the dungeon attack the original orders the calls: hit test `2e88`, disc `2e96`, tone `5ed7`, disc taken away `2e9c`, then the damage and, on a kill, the monster slot cleared (`2ed1-2edc`) and the cell cleared (`2ef8-2f00`); the first-person view is redrawn only by the turn that follows (`0a33`, `6000`). So the disc is over the view that **still shows the monster** and is gone before it disappears. The world and sub-map A)ttack and the ship's F)ire hold the same picture (#298; the owner's video showed their disc over an empty cell). Their order is different in memory: the disc is drawn at `2be6` (A)ttack, after the hit roll) or `360b` (F)ire, which then runs the damage code at `2c19`), the monster slot and the cell are cleared at `2d8c-2d9e` and `2cb2-2cc3` and the kill text is printed at `2da2`, all before the disc is taken away at `2c2a` (a survivor) or `2e03` (a kill). The screen is not redrawn in between (the text goes to the text window, the map writes go to memory), so on the screen the disc is still over the monster and is gone before it disappears, as in the dungeon. The port cannot show the kill text while the disc is up (see Differences in time and order below). The port still computes the whole attack at once, but `GameSession.SoundCombatHoldingView` (called by the dungeon attack and by the world attack and ship fire) keeps a copy of the view as it was before the attack (`HoldView`) and, when the attack draws the disc (a hit), composes that copy, with the disc over it, from the action until the disc's flash ends (the `5ed7` busy time); the live view, with the monster removed, shows from then on. Only the picture is held: the clock, the text window, the sounds and the keys run on, so the game does not wait (U2-G12 part 1) and a key pressed during the disc is answered in the same frame. In the world the view is drawn again every frame, so the copy is the picture the last frame showed. A miss, a missed target and the sound off (a flash under one frame) draw no disc and hold nothing. Not verified against a DOSBox frame sequence; the order is read from the listing.

**Differences in time and order.** The original draws the player-hit disc at `2be6`, before the `--HIT!!!` text, and keeps it up through the text and the `5ed7` tone until `2c2a`/`2e03`; the port shows it only for the `5ed7` tone from where that tone starts, so it shows shorter. The original prints each text between its flash and tone; the port prints the monster turn's texts after the whole turn is computed.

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
| `2e8e` | `HIT!` | dungeon attack branch (`DungeonAttack`) |
| `2f02` | `KILLED--GOLD+` | dungeon attack kill (`DungeonAttack`) |
| `72a6`, `7317`, `734f`, `73ae` | `MINAX IS DEAD!!` ..., `YOU FEEL A STRANGE FORCE!`, the ending texts | `72a0` ending sequence (U2-F, #218) |

The test at `2ccd` (`CMP AL,0x40; JNZ 2cd3; CALL 72a0; JMP 0a33`) is confirmed in the listing: killing tile `0x40` runs the ending, so tile `0x40` is Minax.

## Unverified

After a resisted special the original `RET`s with `AL` left as the print routine leaves it; the port assumes it never equals one of the compared tiles (not checked against the print routine). The pub gossip item (bugs row 15) and the shop counter (row 16) are in [bugs and differences](../bugs_and_differences.md).

## Tower and dungeon engine

Movement, traps, the monster turn, the torch and food are ported and described in [ULTIMAII-dungeon-engine.md](ULTIMAII-dungeon-engine.md). `D`/`K`, `I` and `X` are there too. The [attack](ULTIMAII-dungeon-engine.md#attack) and the [spells](ULTIMAII-dungeon-engine.md#spells) are there too. The renderer is in [ULTIMAII-dungeon-render.md](ULTIMAII-dungeon-render.md).

## Naming: tile `0x40` is Minax

The first rules pass called monster tile `0x40` a "guard". It is Minax, **verified against the restored EXE on 2026-12-21**: the text printed at `0f8f` is `MINAX CRIES: DIE FOOL!`, `2c8f` prints `SHE'S GONE!!!`, and the kill path at `2ccd` calls `72a0`, whose first text is `MINAX IS DEAD!!` (with `ALL HER WORKS SHALL DIE!` on the next line). (Worker 65's earlier read of a pre-overwrite copy agrees.) The code uses `MinaxCheck`, `MinaxStrike`, `MinaxDisplaced` and `MinaxKilled`.
