# ULTIMAII.EXE: the tower and dungeon engine (U2-E, #194)

Status: **movement, traps, the monster turn, the torch, food, `D`/`K`, `G`, `I`, `X`, the attack and the nine spells are ported** in `WorldDomination.Ultima.Two.Domain` (`Dungeon`: `DungeonMove`, `DungeonTurn`,
`DungeonState`, `DungeonLevels`, `DungeonGet`, `DungeonAttack`, `DungeonSpells`; `Commands`: `IgniteCommand`, `XitCommand`), tested without the game files. The host
runs the entry, the movement keys, the turn, the view and all 26 letters ([host](#host)); the flashes are in [ULTIMAII-combat.md](ULTIMAII-combat.md#flashes) (the dungeon attack disc is drawn on the player's cell, U2-G12).
Code addresses are `1000:xxxx`, variables `DS:xxxx` (`[xx]`). Read from the local Ghidra listing; texts from the restored `ULTIMAII.EXE` (read only). The first-person view and
the cell flags are in [ULTIMAII-dungeon-render.md](ULTIMAII-dungeon-render.md).

## Map, position and facing

A tower (`[4a]` = 4) and a dungeon (5) use the same code. The map is the 0x1000 bytes at `DS:1800` read as 16 levels of 16 x 16 cells (`1451`, `144c`: the same address
rule as `68c0`). A cell byte has the terrain in the high nibble and the monster number in the low nibble. `DungeonState.Cells` shares the bytes of the state's map.

`[25]` is the level and `[0]`, `[1]` the position. **`[2]`, `[3]` are the facing step in x and y**: the forward step adds them to the position (`288c-28a2`) and the turns rotate them.
Entry sets them to 1 and 0 (`349a-34a2`, `350c-3514`), so the player faces east. `[26]`, the overworld step toggle, is the torch light here. `E` is not a step command, so it clears
`[26]` before it runs (`09f7`): it is dark on entry. The loop's own command dispatch (`285e` to `09fb`) does not pass `09f7`, so other commands keep the light.

## The loop (`27c0-29c4`)

| Step | Address | Port |
|---|---|---|
| While `[26d]` is set: `CMD: ` and 20 times `Z`, `[26d]` - 1, no key, then the turn | `27c1-27ee` | `DungeonMove.TakeSleepTurn` |
| `CMD: ` and a key; no key in time prints `PASS` | `27f2-282f` | host; `DungeonMove.Pass` |
| Forward key: refused (`-BLOCKED!`, beep) when `[15] and 0x0f` or `[15] = 0x80`; else position + facing, both `and 0x3f` | `2861-28a2` | `DungeonMove.Forward` |
| Trap: a random byte below the level. Screen cleared, `[26] = 0`, `ARGH! A TRAP!`, sounds; with `[66]` tools one is used (`ESCAPED! BY USE OF TOOLS!`), with none the player dies | `28a5-290f` | `DungeonMove.Forward` |
| Left and right keys: facing `(x, y)` becomes `(y, -x)` or `(-y, x)` | `2912-2974` | `TurnLeft`, `TurnRight` |
| Back key: refused when `[16] and 0x8f`; else position - facing, `and 0x3f`; no trap | `2977-29b9` | `DungeonMove.Back` |
| Space: `PASS` | `29bc` | `DungeonMove.Pass` |
| Any other key: `dispatch_command` | `285e` | host |

`[15]` and `[16]` are the cells the renderer read at the end of the last turn (`DungeonFlags`); nothing changes the map or position between that and the next key, so the port reads
them when the command runs.

## The turn (`0a33` to `115e`/`115f`)

`0a33` sends `[4a]` 4 to `115f` and 5 to `115e`; both fall into the same code, which ends at `086f` and so never reaches the world and town tail `0c1c`. In a tower or dungeon the
countdowns `[26a]`, `[26b]`, `[26c]` therefore do not move (`[26d]` moves only at `27ea`; bugs row 24), and the movement block `[26b]` is not tested. `DungeonTurn.Run` does, in order:

1. **Spawn (`147f-152b`).** Every empty slot, 31 down to 1, gets one try (`152b` jumps back to the slot loop, so this is not one monster per turn). x and y are each
   `(random and 7) * 2 + 1`; the level is `slot / 2` (x, y and level are stored even when the try fails). The cell must be 0. `random and 7` = 7, or twice it above the level, ends the
   try (the player's position is not looked at, bugs row 23); otherwise the monster number is it plus 1 (1 to 7), the health `((number * 2 + level) * 8) or 0x10`, and the number is written into the cell.
2. **Monsters (`1164-128e`).** Slots 31 down to 1 with a number. The step is the sign of (player - monster) on each axis, reversed when health is below 0x0f. x first, then y:
   a target on the player is a strike; a monster on another level does not move; a cell of 0, or of any value but 0x80 and 0xff with no bits 0-2, is entered (doors, ladders, `0x90`);
   a cell with bits 0-2 ends the monster's turn; 0x80 (and 0xff) lets the other axis be tried. Moving clears the low nibble of the old cell and ORs the number into the new one.
3. **Strike (`1308-13a8`).** A random byte first, then the level test (so an adjacent monster on another level still uses a byte). Below 0x40: monster 2 puts the torch out
   (`YOUR TORCH IS BLOWN OUT!`, nothing if already dark), 5 takes 1 from `[53]`, a hundred food (`A GREMLIN STOLE SOME FOOD!`), 7 sets `[26d]` to `random and 7`
   (`YOU FEEL A STRONG MAGIC!`). Otherwise, and for the other numbers: a random byte with bit 7 set or with `and 7` below the armour `[62]` misses; a hit takes
   `(random and 0x77) + (level * 4 and 0x77)` from the hit points (`SBB`, `DAS`), death on a borrow. The sum is a binary `ADC` without `DAA` (bugs row 22).
4. **Torch (`1292-12cd`).** With `[26] = 0` the screen is cleared and `IT'S DARK!` printed; otherwise `[26]` - 1, and at 0 `TORCH BURNED OUT!` with a beep. The renderer `6000`
   then draws only when `[26]` is not 0, so the last picture stays for the turn in which the torch burns out.
5. **Food (`12d0`, `12db`).** 0x10 is taken from the three decimal bytes `[53]-[55]` (`[55]` is the part below one unit, so 0.10 food a turn); death on a borrow.

The host draws the view and the status (`50f9`). A death (`0c62`) stops the turn where it happens.

## Host

`GameSession` (`GameSession.Dungeon.cs`) runs this loop on maps 4 and 5.

- **Entry.** `E` on a tower or dungeon prints `ENTER-TOWER` or `ENTER-DUNGEON` and ends through `0a33` (`34b2`, `3522`), so a dungeon turn follows at once and prints `IT'S DARK!`.
- **Keys.** The arrows, the space bar and every letter ([table](#every-letter-on-maps-4-and-5)); any other key prints `-ILLEGAL COMMAND!` (`09fb`, `2275`). No letter stores `[5d]` or clears the torch. The direction reads of `O`, `S`, `T` and `U` time out with `PASS` and a turn as on the other maps (`2389-2392`). `X` is not a way out: in a
  tower or dungeon the player is on foot, so it only prints ` WHAT?` (`44df-44e3`).
- **Status screen.** Leaving `Z` is a mode set (`48c4`), so the host clears the picture before the turn that follows.
- **View.** `6000` draws into video memory during the turn and the picture stays until the next draw or clear. Only the first 160 pixel rows are cleared (`4b4e`), so the text stays.
  A dark turn clears the view (`1299`) before `IT'S DARK!`. The turn in which the torch burns out prints `TORCH BURNED OUT!` and neither clears nor draws (`12ae-12cd`, `600d`), so it
  still shows the last view; the next turn is black, as in the owner's recording. A trap clears the view before its text (`28b2`). A death leaves the screen as it is, except that
  starving comes after the view is drawn (`12cd`, then `12d0`).
- **`MONSTERS`.** The first 0x800 bytes are read from the player's files at the first lit view (the original reads them at start, `07f3-07fc`); a file that cannot be read shows the
  disk message.
- **Waits** (decision [U2-G7](../decisions.md), estimates from instruction counts at `cycles=500`). The idle `PASS` comes after 65,791 empty polls of 32
  instructions (`27fb-2825`: `DI` starts at `0xff`, `SI` at 2), about 4.2 s with an empty delay table; it costs only the turn's food. A sleeping turn waits 255 `DEC`, `JNZ` after each
  of its 20 `Z` (`27db-27e2`), about 20 ms.
- **`A`** prints `ATTACK--` and at once `HIT!` or `MISS`; a kill adds a line `KILLED--GOLD+nn--EXP.+nn` (`2e91`, `2f67`, `2f05`, `2f39`).
- **`M`** has no map test (`3b92-3bcb`), so it is the same command as in the world, texts included. Its digit read (`2028`) has no time-out.
- **`C`** prints `CAST-` and the readied spell's name (`NONE` for 0) before any test, then a new line and `NEED WAND OR STAFF!` (`316a`) or `NO SPELL!` (`319f`), or
  `-FAILED!` (`3235`). A ladder spell that works prints `TO LEVEL nn` like `D` and `K` (`382a`), a kill prints the line of `A` without `HIT!` (`2ed1`), and the other spells print
  nothing. A spell that leaves goes on with the world's turn.
- **`G`** prints the texts [below](#get). The chest is gone from the view that the same turn draws.
- The sounds play ([call sites](ULTIMAII-sound.md#call-sites)); `G` and `M` have none. The flashes are drawn (the dungeon monster's hit inversion `1368`; the attack disc `2e96` on the player's cell by owner decision, over the view that still shows the monster until the flash ends): see [ULTIMAII-combat.md](ULTIMAII-combat.md#flashes), U2-G12.

## Level changes, `I` and `X`

| Command | Address | Rule | Port |
|---|---|---|---|
| `D` | `334d-3388` | Maps 4 and 5 only and `[14] and 0x20`, else `-WHAT?` with a beep. In a dungeon the level goes up by 1 (`3381`); in a tower it goes down by 1 (`3823`) | `DungeonLevels.Descend` |
| `K` | `37f1-3822` | Maps 4 and 5 and `[14] and 0x10`, else `-WHAT?` with **no** beep. A dungeon goes down by 1, a tower up by 1 | `DungeonLevels.Klimb` |
| New level | `382a-3841` | `TO LEVEL ` and two decimal digits (`DAA`, `53b5`) | same |
| Before level 0 | `3844-38ad` | Saved position `[5a]`, `[5b]`, the era's world map and monsters, then `PLAYER` is written, or on a planet (`[6d]` not 0) the parked rocket is stamped. The next turn is the world's | `StepRules.TryReturnToWorld` |
| `I` | `3794-37da` | `IGNITE TORCH`; on maps 0-3 nothing else. With `[64]` = 0 `NONE OWNED!` and a beep; else one torch less and `[26] = 0x96`, also over a burning torch | `IgniteCommand` |
| `X` | `44d4-4541` | `X-IT`; on foot ` WHAT?`. `[14]` must be 4, or 0 with the frigate `0x24`, else `-NOT HERE!`; the cell takes `[13] * 2` and `[13]` becomes `0x78 + 2 * class` | `XitCommand` |

`D` tests only bit 5 of the cell (`3370-3375`), so besides the down ladder it works **inside a hidden door** (`0xE0`), on every level. This is what the original does and the port
is faithful; there is no switch (owner accepted 2026-12-24). In a tower `D` goes down, so from a hidden door on level 0 it leaves the tower. `K` needs bit 4, which a hidden door does not have.

The level has no upper bound in the original. On level 15, `MAPX15`, `MAPX25`, `MAPX35` and `MAPX45` (read only) each have 12 hidden doors that can be reached from the entrance (checked with monsters and traps left out),
so `D` there goes past the level data: the original reads the talk buffer at `DS:2800` as level 16. The port refuses the move
([D33](../bugs_and_differences.md)). No shipped tower has a level-15 cell that lets `K` go further up.

`X` says `WHAT?` only on foot. In a tower or dungeon that is always the case (`E` needs the player on foot, `33a7`, and `B` refuses there). `B` does work in a village, town or
castle, and shipped maps hold vehicle tiles there (for example `MAPX03` and `MAPX32`), so after boarding one `X` works.

## Attack

`A` on maps 4 and 5 (`2b9b` to `2e16-2f61`) prints `ATTACK--` and swings at the cell ahead, `[0] + [2]`, `[1] + [3]`. It reads no direction key and, unlike the world map, never tests
the paralysis countdown `[26c]`. Port: `DungeonAttack`.

1. A cell whose low three bits are 0 is `MISS`. Otherwise the slots are searched from 31 down for the cell's `x`, `y` and level.
2. After a mismatch the search goes on only while the byte it last compared is not 0 (`OR AL,AL`, `2e76`), so a slot with a 0 there ends it with `MISS`. This has no visible effect
   in play: the spawn has written an odd `x` and `y` into every slot from 31 to 1 before the player can act, and no monster can walk into row or column 0 (all wall in the shipped
   `MAP??4` and `MAP??5` files). Below slot 0 the index wraps to 255, outside the block; the port stops
   ([D34](../bugs_and_differences.md)).
3. Found: a random byte halved must be below the agility `[4c]`, else `MISS`. Then `HIT!`, and the damage is the world map's, `((weapon * 8 + strength) and 0xff) / 4`.
4. A monster with less health than the damage dies (`2ed1`): health, number and level are cleared (`x`, `y` stay), the cell keeps its high nibble, then `KILLED--GOLD+` with
   `(random and 0x17) or 1` and `--EXP.+` with `random and 7`, both added in BCD. The experience can be 0; the world map adds 1 to it.

## Spells

`C` runs the same tests and takes the same charge on every map (`310b-31c5`); on maps 4 and 5 it then casts (`31e2-3309`, `DungeonSpells`). `-FAILED!` (`3232`) keeps the charge spent.

| Spell | Address | Effect |
|---|---|---|
| 1 | `321c` | `[26] = 0x96`: light for 150 turns |
| 2 | `3224` | A dungeon goes down one level, a tower up toward the ground (from level 0 it leaves). Not past level 15. See the cell test below |
| 3 | `3253` | The other way |
| 4 | `3272` | The cell ahead (`and 0x0f`), not in row or column 0: a cell with bit 7 (wall, door, hidden door) becomes empty; any other fails |
| 5 | `32a2` | Leaves to the world (`3844`) |
| 6 | `32a5` | A random byte with bit 7 set fails; otherwise as spell 9 |
| 7 | `32ad` | Monster ahead: the damage byte is twice the byte `[56]` plus `0x1e` and the carry of the doubling. The `CMC` at `32c0` has no `STC` before it, so the `SBB` borrows 1 more unless that `ADC` carried: the monster usually loses damage + 1. It prints nothing when the monster lives; a borrow kills as above |
| 8 | `32d2` | One try at a random odd column and row of the level: moves there if the cell is empty |
| 9 | `3301` | Kills the monster ahead (`330c`: slots 31 to 1) |

**The cell spells 2 and 3 test is the one behind the player.** They call the cell reader `1451` with the new level but never set `[23]`, `[24]`. Every command ends with a turn
(`0a33`), and every turn ends in the renderer `6000`, which last writes the cell behind the player there (`6061-606e`), lit or dark; `C` changes neither byte. So the spell fails
unless the cell **behind** the player is empty on the new level, and the player can arrive inside a wall or on a monster. Bugs row 25, fix setting `FixDungeonLadderSpell`.

## Get

`G` on maps 4 and 5 (`363b` to `36c3-3774`, `DungeonGet`) needs `[14] = 0x40`, a bare chest: a chest with a monster on it, or any other cell, is ` WHAT?` with no beep. It prints
` CHEST!`, a new line and `IT CONTAINS `, and empties the cell before the contents are decided.

- Level 15: `TRI-LITHIUM!`, `[e5]` + 1 in BCD. No random byte. The original wraps 99 to 00 (`376a-3771` `CLC; ADC; DAA`); the port stops
  at 99 like other found counts. Accepted by the owner, 2026-12-24 (bugs row 20).
- A random byte of `0x40` or more: `GOLD!`. A second byte gives `((random and 0x1f) + 2 * level) and 0x77`, added to `[58]`, `[59]` in BCD; it wraps past 9999 like the kill
  rewards; the owner accepted keeping that wrap here, 2026-12-24 (bugs row 18). No amount is shown.
- Otherwise an item, picked up as on the world map ([commands](ULTIMAII-commands.md#domain-commands-without-the-dungeon-track-b)): on an even level `A ` and `3665` (` WEAPON`, so
  the screen reads `A  WEAPON`), on an odd level `369b` (` ARMOUR`, no `A `). `361c` does nothing on these maps (`361c-3621`).

## Every letter on maps 4 and 5

The loop hands every key it does not know to `dispatch_command` (`285e` to `09fb`), so all 26 handlers run here. "Turn" is `0a33` (a new line, then the tower or dungeon turn); "beep" is `0a30`, which beeps
and then does the same. The loop has two differences from the world loop that every letter shares: the key is **not** stored in `[5d]` (only `0936` does that) and the torch `[26]` is **not** cleared
(only `0942`, `0901` and `09f7` do that). The port entry points are Domain code; which keys the host has wired is under [host](#host).

| Key | Maps 4/5 behaviour | Port status |
|---|---|---|
| `A` | `ATTACK--` at the cell ahead, no direction read ([attack](#attack)); turn | Ported: `DungeonAttack.Attack` (`PlayerAttack` refuses these maps) |
| `B` | `BOARD`, new line, `THINK AGAIN ` and the name (`2f78-2f93`); beep | Ported: `BoardCommand.Run` |
| `C` | The tests and the charge, then the spell ([spells](#spells)) | Ported: `DungeonSpells.Cast` (`SpellCasting.Cast` refuses these maps) |
| `D` | Ladder or hidden door, else `-WHAT?` ([levels](#level-changes-i-and-x)); turn, or beep when refused | Ported: `DungeonLevels.Descend` |
| `E` | `ENTER WHAT?` (`3392-33a3`); turn | Ported: `OverworldState.Enter` gives `AlreadyInside` |
| `F` | `FIRE WHAT?` (`35c9-35da`: the player is always on foot here); beep | Ported: `ShipFire.CanFire` is false; `Fire` is not reached |
| `G` | A chest, else ` WHAT?` ([get](#get)); turn | Ported: `DungeonGet.Run` (`GetCommand.Run` refuses these maps) |
| `H` | `HYPER WHAT?`; turn | Ported: `HyperspaceCommand.Run` |
| `I` | `IGNITE TORCH`; turn, or `NONE OWNED!` and beep | Ported: `IgniteCommand.Run` |
| `J` | `JUMP...WHEE...`; turn | Ported: `JumpCommand.Run` |
| `K` | Ladder, else `-WHAT?`; turn in both cases | Ported: `DungeonLevels.Klimb` |
| `L` | `LAUNCH WHAT?` (`38bf-38cf`: on foot); turn | Ported: `RocketLaunch.Launch` gives `NotAVehicle` |
| `M` | `MAGIC SPELL READY #`, a digit, the name; turn | Ported: `SpellCasting.ReadySpell` |
| `N` | With a coin: one used, `[26a]` = 20; turn. By default the dungeon turn neither tests nor counts `[26a]`, so nothing happens until the player is outside; with `FixDungeonFrozenTimers` on it counts `[26a]` down (bugs row 24). Without a coin: ` HOW?`, `YOU'RE NOT EINSTEIN` (`3be4-3c01`); turn | Ported: `NegateTime.Run` |
| `O` | Direction read, slot search `23e6`. Nobody: `OFFER TO WHOM?`. A monster beside the player: `HOW MUCH (*100) ? `, the gold is paid, `THANK YOU VERY MUCH!` (`3ca5-3caa`: gifts need map 2). `23e6` does not compare the level, so a monster at that x and y on **any** level takes the gold (bugs row 26, fix setting `FixDungeonOfferLevel`); turn, or beep when the gold is short | Ported: `OfferCommand.Start` |
| `P` | `PASS`; turn. The same as the space bar here (`29bc`) | Ported: `PassCommand.Run` |
| `Q` | `QUIT OR SAVE GAME.`, `ONLY OUTDOORS!` (`3ddd-3df7`); beep, nothing is written ([saving](#saving)) | Ported: `QuitSaveCommand.Run` |
| `R` | Menu and digit, as on the other maps; turn, or beep when not owned | Ported: `ReadyWeaponCommand.Run` |
| `S` | Direction read, then always `NO LUCK!`, one random byte, and one time in eight `113a`, which marks array 5 of the monster block with 1; the dungeon turn does not read it, and `T` speaks only for a byte of 0x80 or more (`40c0-40c8`), which `113a` never writes; turn | Ported: `StealCommand.Run` (it threw here before) |
| `T` | Direction read, then always `FUNNY, NO RESPONSE!`: a monster number (1 to 7) is none of the people at `40cc-41d5`; turn | Ported: `TalkSession.Start` |
| `U` | Direction read, then always `NO DOOR THERE!`; beep, no key used | Ported: `UnlockCommand.Run` (it threw here before) |
| `V` | `VIEW WHAT?` with or without a helm (`4396-439b`); turn, no helm used | Ported: `ViewCommand.Run` |
| `W` | Menu and digit, as on the other maps; turn | Ported: `WearArmourCommand.Run` |
| `X` | `X-IT WHAT?` (on foot); see [above](#level-changes-i-and-x) | Ported: `XitCommand.Run` |
| `Y` | `YELL WHAT?`, keys echoed until return; turn | Ported: `YellSession` |
| `Z` | The status screen until a key; turn. Going back to graphics (`48c4`, a mode set) leaves the view **blank**, so if the torch burns out in that turn there is no last view to keep | Ported: `ZtatusCommand` |

**Why `S`, `T` and `U` never find anything.** Their tile tests use `50b3`, which addresses the map as 64 x 64 (`y * 64 + x`) and not as levels, so they do not look at the cell beside the player: from (5, 5) of
level 0, east is byte `0x146`, a cell of level 1. The address stays inside the map for every position a player can reach. It makes no difference in play: `U` needs a byte `0xa0` and `S` and the shops of `T` a
`0x68`, and none of the installed tower and dungeon maps (`MAPX15`, `MAPX24`, `MAPX25`, `MAPX34`, `MAPX35`, `MAPX45`, `MAPG15`, `mapg44`, `MAPG45`, `mapg85`, counted read only) has either. Play cannot make one: a
monster changes only the low nibble of a cell, no cell has a high nibble of 6 or A, and the other writes empty the cell. The port keeps the same addressing.

## Saving

**No `PLAYER` file can say that the player is inside a tower or dungeon**, so a game never starts in one. Only four places write `PLAYER` (every `MOV AH,0x28` with the record at `DS:0036`):

| Writer | When | `[4a]` in the file |
|---|---|---|
| `22fd` (`2356`) | Called by `Q` (`3e4a`, only with `[4a]` 0, `3ddd`), by `E` (`3427`, `345c`, `3492`, `34cc`, `3504`, each **before** `[4a]` is set), by the launch (`395a`, only with `[4a]` 0, `3942`) and by the era gate (`26b4`, in the world's step code, which the dungeon loop never runs) | 0 |
| `247d` | Leaving a village, town or castle, after `[4a]` = 0 (`244d`) | 0 |
| `38a2` | Leaving a tower or dungeon, after `[4a]` = 0 (`3866`) | 0 |
| `59ff` | Character creation, before any game | the blank record's |

The first three write only on Earth: `22fd` returns at once while the planet `[6d]` is not 0 (`22fd-2304`), and the writes at `247d` and `38a2` are skipped then (`2453-2458`, `3878-387d`).

A death writes nothing. So quitting the program inside a tower or dungeon loses what happened there. On Earth the file still holds the save that `E` made outside; on another planet `E` saves nothing and `Q` refuses (`3dfa`),
so the file still holds the last save made on Earth. The Earth case agrees with the owner's recordings (a game left inside a tower
came back beside it with the hit points and food of the moment of entry). The test at `0873-087a` that sends `[4a]` of 4 or more to this loop is there for the turns, which all return to `086f`; from a start it could only be
reached with an edited file. The port writes at the same points (`OverworldStateTests/EnterTests`) and does not model such a start.

## Supporting observations

The owner's DOSBox recording of a lit dungeon (not committed) shows `TORCH BURNED OUT!` with that step's view still drawn and `IT'S DARK!` on a black view after the next command,
which agrees with step 4; monster hits show no text, which agrees with step 3. It is support only; nothing here rests on it.

In the recording of a dark tower the prompt waits about 3.0 s between two commands (`TURN LEFT` and `IGNITE TORCH`) without printing `PASS`. The idle wait here is therefore longer than the world
loop's 2.2 s over land, which agrees with the 4.2 s counted under [host](#host) but does not measure it. No idle `PASS` in a tower or dungeon was recorded.

## Not done

- Nothing of the flashes: all are drawn, see [ULTIMAII-combat.md](ULTIMAII-combat.md#flashes) (U2-G12).

## Unverified

- The owner's recording shows `KLIMB-WHAT?`, `IGNITE TORCH` and `NONE OWNED!`; no level change, exit or `X` was seen.
- The two dungeon waits are counted from the listing (twice, independently, with the same result for the idle wait), not timed; the recordings give only the lower bound of about 3 s above.
- With no spell readied the listing and the name table give `CAST-NONE` (`3153-315a`, entry `0x24`); the notes on the owner's recording have only `CAST` there. The frame was not
  looked at again.
- No DOSBox run of the port. Trap, monster movement, the special strikes and a spell that works have not been seen in a recording. `ATTACK--HIT!`,
  `ATTACK--MISS`, the kill line, `GET CHEST!` with `IT CONTAINS GOLD!`, and `NEED WAND OR STAFF!` have.
- That spells 2 and 3 test the cell behind the player comes from the listing alone; it has not been tried in DOSBox.
- Of the letters without a branch of their own here only `OFFER TO WHOM?` was seen in a recording; the rest of the [table](#every-letter-on-maps-4-and-5) is from the listing.
- That `O` takes gold for a monster on another level comes from the listing alone; it has not been tried in DOSBox. Treating it as a bug with a switch (row 26, off by default) is **Accepted** (owner, 2026-12-24).
