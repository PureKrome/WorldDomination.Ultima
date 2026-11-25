# OUT.EXE: the main game

**Status: core loop, overworld movement, saving, monster spawning and dungeons mapped.** Every command has a named handler,
and their internals are partly done. Names: [../symbols/OUT.EXE.csv](../symbols/OUT.EXE.csv).
Data formats it uses: [../formats.md](../formats.md). **Dungeons: [OUT-dungeons.md](OUT-dungeons.md).**
All the state it keeps: [../state-inventory.md](../state-inventory.md).

## Startup: `main(argc, argv)` (`1000:8dae`)

```c
g_forceCga = to_upper(argv[1][0]) == 'C';
g_argVideo = argv[1];  g_argSlot = argv[2];  g_argReturn = argv[3];   // [8b88] [8b8a] [8b8c]
load_player(argv[2][0]);      // playerN.u1, or inuse.u1 if argv[3] given -> 820 bytes at DS:3a78
load_tiles();                 // Cga/Ega/T1KTiles.Bin -> DS:70dc
load_file("map.bin",  DS:3dac, 13104);
load_file("tcd.bin",  DS:8bae, 6840);
load_file(<cga|ega|t1k>town.bin, DS:a666, 1632);
g_objectCount = record.objectCount;  g_turns = record.turns;
set_random_seed(record[0x32] + clock_seed() % 999);           // 8e8a -> a854
if (hits < 1 || food < 1) you_died(); else draw_world();       // c47c / c3ca
```

## The main loop

```c
for (;;) {
    if (hits < 1 || food < 1) you_died();
    n = 0;
    do {
        key = poll_command_key();
        ++n;
        if (location == OVERWORLD) poll_animate(n);           // af57, including a returning key
    } while (key == 0 && n < 1500);
    if (key == 0) key = ' ';                                   // too slow -> "Pass"
    handler = command_table lookup (CS:8f13);
    if (handler) handler(); else cmd_unknown();                // "Huh?"

    // ---- after every command (code at 1000:9054) ----
    if (location == OVERWORLD) {
        animate_water();                                       // rotate tile 0's rows
        if (g_monsterCount < 11) spawn_overworld_monster();
    }
    g_turns++;                                                 // 32-bit [8ba8..8baa]
    monsters_act();                                            // per location type
    consume_food();
    if (location == DUNGEON) FUN_414a();
    g_prevLocation = location;
}
```

**Time passes whether or not you act**: `8ec8–8ef3` substitutes Space on the 1,500th empty
poll. `b97f` waits three `INT 1Ch` callbacks after an empty input read and one after a key.
`af57` rotates water then scans the cached 19 × 9 viewport column-first, top to bottom
in each column. Each displayed tile 19–47 except 25 consumes `random(1,100)` at
`b065` and adds the roll's low bit to the drawing tile. Tile 25 instead adds the
**poll count's** low bit. Off-screen and occluded objects do not draw. `c3ca` and
`c380` construct and paint the base view at startup without an animation roll.
Host paints and the attack direction prompt's secondary polls do not run `af57`.
`9054–9075` then runs after the command: rotate water, check spawn, increment the 32-bit
turn counter, run actors, then consume food. The poll uses the zone **before** dispatch;
post-command work uses the **destination** zone. Entering from outdoors performs the
outdoor key poll but skips the outdoor spawn, actors and food; leaving takes those
outdoor updates on the exit turn even though its key poll was indoors.
An unknown printable DOS key dispatches `7e69` and takes a turn just like Space. Every key stub in the dispatch table at `CS:8f13` (`8f8b`–`9046`) is `call handler; jmp 9054`, so every command, including F and I and every refusal, takes a turn.
The port counts polls in Domain; WinForms
supplies nominal PC BIOS callbacks (PIT clock ÷ 65,536), not a separate seconds-per-turn rule.

### Location type: `[8b9a]`

| Value | Location | `cmd_move` | `monsters_act` |
|---|---|---|---|
| 0 | Overworld | inline | `FUN_8600` |
| 1 | Town | `FUN_2e22` | `town_monsters_act` (`2a73`) |
| 2 | Castle (the castle entry code sets 2; G)et only works in 2) | `FUN_2e22` | `town_monsters_act` (`2a73`) |
| 3 | Dungeon | `dungeon_move` (`4b73`) | `dungeon_monsters_act` (`8ac9`) |

`cmd_enter` (`52ab`) uses `location_at(x, y)` (`a3ba`): compares both coordinate bytes in parallel
84-byte tables (`DS:18c8` / `DS:191c`), returns the first matching index plus one, or zero.
Only zone 0 can enter: 1–32 towns, 33–40 castles, 41–48 landmarks, 49–84 dungeons.
The location number indexes the name pointers at `DS:307c`. The overworld terrain/object tile
does not choose the location.

## Town and castle navigation (port #10)

| DOS address | Evidence from the listing |
|---|---|
| `4e63` | Town: select `2 + (location − 1) % 8`; set zone 1 and local coordinates `(19,17)`. |
| `4dbf` | Castle: select `(location − 1) % 2`; set zone 2 and local coordinates `(0,9)`. Relock both doors with tile `0x0b`, at `x=31` and `x=35`, `y=14` for layout 0 or `y=4` for layout 1. |
| `20fc` | Reload all 15 actor slots from the selected `DS:31dc + layout × 0x78` template into `DS:acc6` each visit. The placement and initial overlay are not random. |
| `2231`, `22b8`, `b34f` | Paint the whole fixed 38 × 18 layout, not a player-centered window. Draw 8 × 8 tiles from the adapter's town bank at the common `(8,8)` screen origin. Map bytes `>= 0x33` draw floor (`1`). Draw player tile `0x12`, then nonempty actors in slot order. See [asset formats](../formats.md#town-and-castle-layouts-tcdbin-6840-bytes). |
| `066f`, `2e22`, `2355`, `23e7` | Both zones share cardinal movement. A target actor blocks even on floor. Otherwise tile `1` or bytes `>= 0x33` are walkable (`0x3f` returns a distinct probe result but is also allowed by `2e22`); other tiles block. A successful step paints floor over the previous player tile without altering the TCD byte. |
| `2e9c`–`2eb3` | Any arrow crossing a map bound exits; not a special exit tile or X)it. The ordinary exit sets zone 0 and leaves record coordinates `DS:3aac/3aae` untouched. |

The port lazily reads the two interior assets on first entry and keeps local coordinates, draw state and
actor placement outside the player record. A new visit starts from the layout and actor templates;
castle doors are reset on entry. Q still takes a turn but cannot save inside (`5b54`). The port checks
the listing and synthetic fixtures, not a live DOS or WinForms interior.

The original #10 slice used static NPCs. Castle turns and the rescue path are now covered by
[provisional #14](#provisional-campaign-port-14). Since #58, towns use the same NPC turn (`8ceb` runs `2a73`
for zones 1 and 2, skipping the entry turn), and `0cf3` sends town attacks to `2b6d` as well. Differences by
zone: `252c` prints "Iolo stole something!" (`DS:443`) or "Iolo the Bard sings:" / "Ho eyoh he hum!"
(`DS:476`/`48b`) in a town, and " The jester stole something!" (`DS:459`) or "Gwino the jester sings:" /
"I've got the key!" (`DS:49b`/`4b3`) in a castle. Only a castle jester's death grants the key. Every NPC
step plays sound 4. A guard's attack (`294e`) prints "Attacked by guard!" (`DS:4c5`) with sound 7, then
"Missed!" or "Hit!..." (`DS:4d8`), the damage and " damage!" with sound 2. Since #67, S)teal (`5db1`) is
the other way to alert the guards; see [stealing](#towns-and-castles-stealing-cmd_steal-10005db1). The
port shows the command word ("Steal", "Get") on the command line and the handler's later lines below it.
Since #102 every OUT text is the string at its DS offset, printed at the DOS call point; since #120 (decision U1-16)
the fixed texts are ported verbatim into source (`OutText` and the placed-text tables, each with its DS offset), and the
name, rule, coordinate, actor, cursor and skull tables are in `OutData`, so OUT.EXE is never read at runtime:
`OutSession.CommandLine` is what `a043` pieces and `ac0a` print for the command, the lines after it
are `OutSession.TurnMessages`, placed screens (king, princess, time machine) are `OutTextCell`s at their `21e7`
columns and rows, and the shop lists and tavern screens place their strings under the banner. The only host
texts left are notices for cases the port does not run: SPACE placement, an unreadable save, a missing
location or quest target, the damage roll that cannot finish, the "Arrow keys to move" start line and the
[key] and save-error prompts.
Only the observed rendering/passability classes are used for the remaining TCD markers.

At town entry `4e69` clears `DS:ad48`. In the tavern, `62ee` increments that word and
`62f5`–`6304` compares it with Stamina (`DS:3a94`) divided by four. This records the observed
operations only; since #68 the port keeps the count as `InteriorVisit.Drinks` (new on every entry) and runs the
tavern in `OutTavern`: `622c` charges 1 coin per drink; when Stamina/4 is below the count and `619c` finds a
courtier (`0x32`) among the eight neighbours, `5ec9(0)` shows the seduction, coins are halved and Wisdom
(`DS:3a98`, not Charisma) drops by one (a result of 4 is put back to 5); then `random_range(1,255) < 75` draws
`random_range(11,89)/10` as tip 1-8 (8 is the two-page Mondain story). Selling shows "We have plenty of booze
already!", no coins shows "Thou art broke!"; the command line ends on "ale" or "nothing" and no sound plays.
Since #71 every shop transaction also shows its name (`2f3b`, `2ff6`, `30c0`, `31b1`, `3240`, `32f8`: the frame is
redrawn at the B/S key and the name placed at row 4, the list starting at row 6 or 7), and a landmark shows its
`4ea2` inscription above the result; the position tables are `OutBanners`.
Banner (`32f8`), seduction, tip and story texts are ported verbatim (#120); every screen waits for a key
where DOS polls once (`2141`) or, for the story pages, loops on `c5bc`.

## Commands (`CS:8f13`)

30 entries of `{ word key; word stub }`, each stub = `CALL handler; JMP 9054`. Ghidra can't follow the
indirect jump, so the stubs are seeded as `label:` entries in the names file.

| Key | Handler | Address | | Key | Handler | Address |
|---|---|---|---|---|---|---|
| Arrows (1–4) | `cmd_move(dir)` | `066f` | | `K` | `cmd_klimb` | `581a` |
| `8` `2` `6` `4` | `cmd_attack(3/4/2/1)` | `10c2` | | `N` | `cmd_noise` | `58bd` |
| `A` | `cmd_attack(-1)` (ask) | `10c2` | | `O` | `cmd_open` | `59d7` |
| `B` | `cmd_board` | `118d` | | `Q` | `cmd_quit` | `5b54` |
| `C` | `cmd_cast` | `19ff` | | `R` | `cmd_ready` | `bc20` |
| `D` | `cmd_drop` | `204d` | | `S` | `cmd_steal` | `5db1` |
| `E` | `cmd_enter` | `52ab` | | `T` | `cmd_transact` | `7b17` |
| `F` | `cmd_fire` | `53da` | | `U` | `cmd_unlock` | `7cf2` |
| `G` | `cmd_get` | `5550` | | `V` | `cmd_view` | `7b4c` |
| `H` | `cmd_hyperjump` | `559a` | | `X` | `cmd_xit` | `7d6b` |
| `I` | `cmd_inform` | `564b` | | `Z` | `cmd_ztats` | `bfe6` |
| Space | `cmd_pass` ("Pass") | `7e5b` | | ESC | sets `[182]=1`, then `cmd_unknown` | |

Direction codes everywhere: **1 = West, 2 = East, 3 = North, 4 = South** (word table `DS:37d4`).

## Overworld

### View

The outdoor view is **19 × 9 tiles** of 16×16 pixels (304 × 144) with an 8-pixel border. The player is always at
view cell **(9, 4)**. `view_to_map_x(col)` = `(playerX − 9 + col) mod 168`, `view_to_map_y(row)` =
`(playerY − 4 + row) mod 156`. `in_view(col,row)` checks 0–18 / 0–8.

The border around the view is not drawn by OUT. `main` calls `b2ae(0)`, which sets no video mode, and OUT never clears the
whole screen, so the frame GEN drew with `3ad7` before the exec (`GEN 1643` clears the screen first) stays: bars in `DS:2042`,
edge lines in `DS:2040` at (7,7)-(312,152), the line at y `0x9f`, the status split at x `0xf1`/`0xf6` down to y 199 and black
notches at the **top** corners only ([GEN notes](GEN.EXE.md)). OUT touches the frame in three ways and never paints a
notch (`GEN 048a`): `c47c`, `1cf6`, `b9e2` and the other redraws clear only the view `a074(8,8,0x137,0x97)` and the
message area (`a074(0,0xc0,0xe6,199)`, `ab39`); `ad9d`/`ad4d` cut the top and bottom title bands (x `0x50`-`0xd8`) in `DS:3a72` and
redraw the lines at y 7, `0x98` and `0x9f` in `DS:3a70`; `1d35`/`ba27` (`a074(0x7f,0,199,6)`) and
`cmd_ztats` `bfe6` (`a074(100,0,0xdc,6)`) refill the top title strip in `DS:3a72` with the line at y 7 in `DS:3a70`. The port draws the `3ad7` frame (`GenBorder.Paint`) under
the view and does not yet cut the title bands in OUT (the dungeon labels and screen titles are text over the frame).

`tile_at(x, y)` returns the object at (x, y) if there is one (monster or vehicle), otherwise the map tile.

### Moving: `cmd_move` → `can_move_overworld(dir)` (`1000:04af`)

Looks at the tile in that direction, then:

| Target tile | Vehicle | Result |
|---|---|---|
| 19–47 (monster) | any | blocked: "Blocked by a <monster>" |
| 3 mountains | any | "Mountains are impassable!" |
| 0 water | not raft/frigate/aircar | "You can't walk on water!" |
| 2 woods | aircar | "Aircars can't pass woods!" |
| not water | frigate | "Frigates like water!" |
| not water | raft | "Rafts like water!" |
| any | shuttle / time machine | "Can't move on land!" |

Messages: pointer table `DS:37ae`. On a successful move, the direction name is printed (`North`…). If you've
crossed into another continent, `despawn_continent_monsters(old)` removes the monsters you left behind.

Message text (#72): `048a` prints entry *n* of `DS:37ae` (0 water, 1 mountains, 2 woods, 3 frigate, 4 raft, 6 land;
entry 5 is "Blocked by a" at `DS:378c`). The monster case prints that string, "n" when the name's first letter is a
vowel (`b900`: A, E, I, O or U after `to_upper`), a space, the `0742` name (`DS:2ab8`, index `(tile−19)/2`) and
`DS:018d` ("!"). For tile 47 `04af` also calls `add3` and `9fd6(1,0x18)` after the space (the `ac0a` newline), so the name and `!` are a
second line (#130): `OutSession.MoveText` and the command line end at the space and the name line is the first turn message.
The port exposes the text as `OutSession.MoveText`.

### Names, coins and dungeon monster texts (#72)

- `3c31` `print_monster_name` prints `DS:085d` for type 11 and the `DS:3930` name otherwise. `3ba5`, `3bf5` and
  `3c13` print the table name (never "Mimic"), "Coffin" (`DS:02e1`) or "Chest" (`DS:02e8`) to the message area as
  `draw_dungeon_view` (`414a`, called after the monsters act) draws each visible monster at depth below 5, coffin
  or chest. The port collects these in draw order after `Act`.
- `0761` (coins, column 0): the caller prints `DS:01c7` ("Thou dost find: "), then the amount, capped at
  `9999 − coins`, is shown as units (`DS:0192`), the tens digit (`DS:019c`, two wide) and thousands (`DS:01a5`,
  two wide), two parts to a line with the first after the prefix. The hundreds digit is never shown. With a
  nonzero column (the overworld kill, which the port does not print yet) `DS:018f` or `DS:018d` ends the first line.
- `873d` prints "Attacked by " (`DS:16f0`), the `3c31` name and "!". A miss prints "Missed!" (`DS:01e1`). A hit
  prints "Armor destroyed!" (`16fd`, type 9 with armour), "A gremlin stole some food!" (`170e`), "Mental attack!"
  (`1729`), or "Hit! " (`01ac`), the damage and " damage!" (`01d8`). A thief (type 2) first prints "Thief stole a"
  (`1738`), "n " (`1746`) before a vowel (`b900` on the `DS:277e` name) or a space, then the name; names over 11
  characters go on the next line. `0953`/`0aa7` print the name with " killed!" (`01be`) or, for the Kill spell
  (damage 10000), " destroyed!" (`01b2`), then "Thou dost find: " and the coin lines.
- Z)tats (`bfe6`, #74): the command line reads "Ztats" (`DS:3969`, ended with `ac0a`). Outdoors-and-dungeon alike it clears the view
  (`a074(8,8,0x137,0x97)`), hides the dungeon Level and facing labels (`ad9d`, `ad4d`) and draws " Inventory "
  (`DS:396f`) between ornaments at columns 13 and 25 of row 0. Row 2, column 2 reads "Player: " (`397b`) and the
  name; row 3 reads "A Level " (`3984`), the level (`experience / 1000 + 1`), " Male " or " Female " (`398d`/`3994`),
  the `DS:283c` race, a space and the `DS:2860` class. Entries (`bf3d`) are the seven `DS:28aa` attributes, copper
  (units, `399d`), silver (tens digit, `39ab`), gold (`coins / 100`, `39b9`), "Enemy vessels" (`39c7`, record `0xa6`),
  then owned armour 1–5, weapons 1–15, spells 1–10, vehicles 1–7 and gems 0–3; zero values are skipped. `bee7` puts
  entry *i* of a page at column 2 (21 from the 14th) and row 5 + *i* mod 13; `be74` pads the name with dots to 13
  characters and `bf22` prints the unsigned value four wide with dots. The readied entry uses colour slot `DS:3a74`
  (EGA 12, CGA 1) instead of `3a76` (EGA 11, CGA 3). After 26 entries `be9d` shows " More " (`DS:3962`) between
  ornaments at columns 16 and 23 of row 19, calls `ab39`, then `ad4d` and clears (`a074(8,0x27,0x137,0x97)`) rows 5 and below and restarts the index. `ab39` is shared: `bfe6` calls it after the last page, `be9d` at every page break and the king screens (#131) as well. The port
  draws the ornaments as triangle glyphs (the DOS ones are drawn from characters 0x10/0x11 plus lines) and prints "Press Space to continue: " (`DS:19d2`) on row 24 under the finished "Ztats" line and waits for
  Space or Enter. The Ready menu (`b9e2`, `ba63`) uses the same clear and " Ready " (`DS:267e`) title at column 16,
  then one row per owned item at column 15, row 10 − *n*/2 + *k*: the lowercase letter, `DS:2686` and the name.
- `bc20` prints "Ready Weapon,Armour,Spell:" (`DS:26a3`), clears from column 7 and leaves "Ready ". `bb99`, `bbc6`
  and `bbf3` print "weapon: " (`2689`), "armour: " (`2692`) or "spell: " (`269b`) there, and `ba63` ends the line with
  the chosen name (the current one for an invalid key). An unknown first key prints "nothing" (`DS:26be`).

### Food: `consume_food` (`1000:7e80`)

Overworld only. Startup sets `DS:8b8e` to 1 (`8e5e`), independently of the saved turn count.
`7e80` compares the counter against the vehicle word in `DS:36f8`, decrements food and resets
the counter if the threshold was met, then increments the counter. Indoors it does neither.

| Foot | Horse | Cart | Raft | Frigate | Aircar | Shuttle | Time machine |
|---|---|---|---|---|---|---|---|
| 2 | 3 | 3 | 4 | 5 | 6 | 11 | 0 (every command) |

### Monster spawning: `spawn_overworld_monster` (`1000:7f0f`)

Called after each overworld turn while fewer than 11 monsters are active (`[8b90]`).

1. **Chance:** `random(1,255) < spawnChance[exp / 1000]`, table `DS:16cc`:
   35, 55, 75, 95, 115, 135, 155, 175, 195, 205. About 14% per turn at level 1, about 80% at level 10.
2. **Type:** draw `random(1,8)` first (the capped doubled result is unused), then
   `random(0,149) / 10` → 0–14. Types 0–3 live on water, 4–8 in woods, 9–14 on grass.
3. **Place:** draw x magnitude `random(10,15)`, y magnitude `random(5,15)`, then two
   `random(1,16)` sign rolls (odd negates, x first). Two conditions:
   the tile matches the monster's terrain, and the spot is at least 9 columns / 6 rows from its continent's
   west/north edge (`x mod 84 > 8`, `y mod 78 > 5`). The retry local tested at `8060` is initialized
   to zero and never incremented: repeat the four placement draws only while *neither* holds.
4. **Create** only if *both* hold (otherwise this turn's spawn silently fails):
   `add_object(tile = 19 + 2·type, terrain, x, y, hp = 10·strength[type] + level + 1)`.
   `8099` advances the spawn count even if the object table is already full. Startup's
   `b5e1` counts tiles `>=19`, which is not the actor scheduling range.

| Type | Monster | Terrain | Strength (`DS:3698`) | Tiles |
|---|---|---|---|---|
| 0 | Ness creature | water | 4 | 19–20 |
| 1 | Giant squid | water | 6 | 21–22 |
| 2 | Dragon turtle | water | 8 | 23–24 |
| 3 | Pirate ship | water | 10 | 25–26 |
| 4 | Hood | woods | 1 | 27–28 |
| 5 | Bear | woods | 2 | 29–30 |
| 6 | Hidden archer | woods | 4 | 31–32 |
| 7 | Dark knight | woods | 6 | 33–34 |
| 8 | Evil trent | woods | 8 | 35–36 |
| 9 | Thief | grass | 2 | 37–38 |
| 10 | Orc | grass | 4 | 39–40 |
| 11 | Knight | grass | 6 | 41–42 |
| 12 | Necromancer | grass | 8 | 43–44 |
| 13 | Evil ranger | grass | 9 | 45–46 |
| 14 | Wandering warlock | grass | 10 | 47–48 |

Names: pointer table `DS:2ab8` (the Thief entry reuses the class name "Thief").

### Monster turns: `8600`

- Scan occupied entries from 1, acting only on actual tile IDs 19–47. `8194` uses
  Chebyshev distance from the unwrapped coordinate difference: reach 3 for tiles 23,
  25, 31 and 47, otherwise 1. Monsters in reach queue for attack; others try to move immediately.
- `8598` uses the low bit of a **separate** state word (`DS:17a4`, initially 1):
  `91d4` returns `(state * 0xe5d + 3) & 0x7fff`. Odd tries vertical first; even tries
  horizontal first. If the first axis cannot move, try the other. A zero component
  does not draw; each actual step attempt first consumes `random(1,100)` against
  the vehicle's `DS:36e8` threshold, then checks the wrapped object-over-terrain
  tile including object zero. Tiles 19–25 need water, 31 and 35 need woods,
  others take grass/woods (all require the spawn margin) or tile 4–9 (margin bypassed).
  Movement writes actual map terrain and coordinates at `8479`; no second action is queued.
- Run queued attacks in reverse order; stop at HP zero. `81fc` steps along the
  signed components toward the player, stopping at a mountain, at the player, or at
  the reach limit. Then draw `random(1,255)` **even if the ray did not reach**.
  On reaching the player and rolling below `200 − stamina/2 − 8·armour`, draw
  `random(1,2·factor+1)` and subtract it from HP. Use the word read at
  `DS:368c + 2·((tile−19)/2)`, not the spawn-strength lookup at `DS:3698`.
- Messages (#56): `81fc` prints the name from the `DS:2ab8` pointer table (`0742`, index
  `(tile−19)/2`) followed by " attacks!", then plays sound 3 on the first projectile step. A hit plays
  sound 2. Names shorter than 11 characters end the line with " Hit!" (`DS:16ea`). Longer names put
  "Hit! " (`DS:1ac`) at the start of the next line. `a966` prints the damage two characters wide, padded with
  spaces, then " damage" (`DS:20c`). A miss or blocked ray prints "Missed!" (`DS:1e1`), after a space on the
  same line for names shorter than 9 characters, otherwise on a new line. The port reports these lines and
  sounds, and the projectile frames described under `0cf3` (#130). OUT startup rejects a
  missing name for tiles 19–47.

### Objects

Monsters and parked vehicles live in the **object table inside the player record** (`DS:3b2c`, 16 bytes each,
up to 39 + the player). So **saving the game saves the monsters around you**. Helpers: `add_object`,
`find_object(x,y,from)`, `remove_object(x,y)`. Layout: [formats.md](../formats.md#player-record-player1-4u1-inuseu1-820-bytes).

### Sound: `play_sound` (`1000:0476`) and `cmd_noise` (`1000:58bd`)

- `play_sound(id)` does nothing when the sound word `[3ab0]` (record `0x38`) is zero; otherwise it calls `play_sound_dispatch`
  (`ae48`), which saves `SI/DI/DS/ES` and calls word `DS:24ca + 2*id` for `id` 0–9. Higher ids are ignored.
- `cmd_noise` flips `[3ab0]` between 0 and 1 and prints `Noise ` + `on` (`1d48:0d0c`) or `off` (`0d0f`). It makes no sound itself.
- There is no PIT programming: every routine reads port `61h`, clears bits 0–1, then bit-bangs bit 1 with `out 61h,al; xor al,2`
  separated by `dec reg / jnz` delay loops, and finally writes the original value back. Pitch is therefore CPU-speed dependent.
  Ghidra did not disassemble `ae65–af56`; the routines were decoded from the EXE bytes (file offset `0xb065`).

| Id | Entry | Pattern (all counts are loop iterations of `dec/jnz`) | Played by |
|---|---|---|---|
| 0 | `ae65` | 16 writes, 1000 loops each | `blocked_message`, blocked overworld/dungeon moves |
| 1 | `ae7d` | 48 writes, 355 (`0x163`) loops each | `cmd_unknown`, and the refusal of most commands (`118d`, `52ab`, `581a`, `59d7`, `5b54`, `5ea4`, `7b17`, `7b63`, `7c31`, `794e`, `7d6b`, ...) |
| 2 | `ae9b` | 200 writes; delay is `dh` (starts `0x7e`, `+5` per write, 8-bit, 0 = 256) | hits and damage: `0953`, `0cf3`, `2b6d`, `81fc`, `873d`, `294e`; chest trap (`7b63`); death (`c47c`) |
| 3 | `aea2` | as 2 with 255 writes | a monster or ranged attack starting (`81fc`, `873d`) |
| 4 | `aea9` | as 2 with 8 writes | `cmd_move` on foot, horse or cart |
| 5 | `aec9` | `ch=0xc0` falling, `cl=1` rising, 26 steps × 60 repeats of a 2-write cycle | spell success (`13a8`, `0953`), quest done (`5085`), landmark gain (`50c6`), resurrection (`c47c`) |
| 6 | `aed0` | 160 writes, delay falls `0xa0 → 1` | spell failure and no effect (`13a8`, `19ff`, `50c6`) |
| 7 | `aeea` | as 5 with `ch=5`, 15 repeats | the player's swing: `0c52`, `0cf3`, `2b6d`; guard attack (`294e`) |
| 8 | `af1e` | 251 writes, delay `256 − bl` for `bl = 0xfb → 1` | never called |
| 9 | `af37` | as 2 with `dh` starting at 0, 4 writes | never called |

The port reproduces these as pulse lists (`OutSounds`). The original has no calibration, so absolute pitch depends on the CPU.
The port uses the Steam release's DOSBox setting (`dosboxULTIMA1.conf`: `cycles=500`, a delay loop of `dec`+`jnz` = 2 instructions) = 4 µs per loop.
The port plays a sound without freezing the game, while DOS busy-waits until it finishes.

### Saving: `cmd_quit` (`1000:5b54`)

- `03e9–0440` validates slot `1`–`4`, patches `playerx.u1`, and reads `0x334` bytes into `DS:3a78`.
  The alternate-load flag `[8b8c]` selects `inuse.u1` instead; the numbered filename is still patched.
- `5b67` requires location type `[8b9a] == 0`. Otherwise the handler prints the outdoors-only message
  and returns without calling the writer. The gate covers town, castle and dungeon.
- `5b0e` copies the last occupied object index from `[8ba6]` to record `0xaa` and both words of the
  turn counter from `[8ba8..8baa]` to `0xac`. `5b35–5b41` writes all 820 bytes to the selected
  `PLAYERn.U1`. The handler returns to the loop; `9054–906d` runs overworld housekeeping and increments
  the 32-bit counter **after** the write. Despite the DOS command name, **Q saves and keeps playing**.
- The separate `1135` path copies the same fields at `114b–115b`, writes the same size record to
  `inuse.u1`, then calls `execl` at `1180`. Q does not use that path.

Local DOS QA with disposable copies observed: from turn 0, `Q` writes turn 0, `QQ` writes turn 1,
`East, Q` writes turn 1, and `Q, East, Q` writes turn 2. Slots 1 and 2 were checked; `inuse.u1`
was not created or modified. Q saved outside a town and did not write after entering it.
[Independent dungeon QA](OUT-dungeons.md#navigation-port-12) also observed Q denied underground.
The castle restriction follows from the assembly gate alone.

The port preserves the loaded bytes except for verified changes. Overworld movement updates header
X/Y, then copies them to object zero at `071b–0725`. When objects are removed, `b58e–b5d8` compacts
the table by copying full 16-byte entries and does **not** clear the now-unused tail entry. Q writes
before its turn's spawn, actor action and food update. A Q that causes starvation can still
write the living pre-command state; no command is dispatched once the death sequence has started. Writes follow
[U1-07](../decisions.md#u1-07-m1-save-storage); there is no save on movement or host close.

### Boarding: `cmd_board` (`1000:118d`)

Vehicles are tiles 11–18. Horse and cart are "Mount"ed, the others "Board"ed. The vehicle object is removed
from the table and becomes the player's vehicle. Tile 17 → `space.exe`. Tile 18 → `mondain.exe`, but
only with all four gems; otherwise "Thou canst not determine how to operate the craft at this time."
Both successful departures go through `exec_with_player`: copy object count and turn counter into the
record, write `inuse.u1`, `execl`. The missing-gem branch calls the acknowledgement at `12dd` before
returning to the command loop. See [the provisional port](#provisional-campaign-port-14).

### Town supplies, Ready and transport — provisional #11

Shop boxes (ledger rows `5e6c` Sold! `DS:0da6`, `5e88` Done! `DS:0dac`, `5ea4` Thou canst not afford it! `DS:0db2` with sound 1): each clears the window (`5e4f`), places its text with `21e7` (column 18, 18, 8; row 9) and waits in `2141`. The port clears only that window and keeps the view visible behind it (`OutSession.InteractionClearsWindow`).

- **T)ransact** (`7b17`, `7377`) reads the TCD cell underfoot, including the hidden counter markers
  `0x36`–`0x3e`; adjacency to a visible NPC is not the trigger. Food (`6de3`) is sold in lots
  of ten at `5 − Int/20` coins per lot. `b0b5` suppresses leading zeroes and accepts four digits
  or an earlier terminator. The purchase and its acknowledgement are one command. Food
  consumption still belongs to the inherited overworld command loop, not the shop.
- Armour (`6a77`), weapons (`665d`) and spells (`6c53`) use their own stock and prices. Stock
  reads the town layout parity, the character's class, or elapsed turns as appropriate.
  Sale prices for armour and weapons use Charisma; selling a readied item clears that
  selection even if a copy remains. Buying does not ready equipment. Food and spells
  cannot be sold to their vendors.
- **R)eady** (`bc20`, `ba63`) takes W, A or S, then an inventory-index letter (A is index zero).
  Unowned or invalid choices retain the existing selection. The signed, nonzero owned counts
  are read from the active record; the port neither seeds defaults nor spends them on Ready.
  **Z)tats** (`bfe6`, `bf3d`) reads the same arrays and marks the readied entries.
- Ordinary transport (`70cf`, `7034`, `6f58`) sells horse, cart, raft, frigate and aircar where
  the town entrance permits. The visit counts object-aware water, grass and woods in its
  entrance's 3 × 3 region (`52ab`); a purchase consumes one matching placement and parks the
  vehicle on the first match, scanning left to right then top to bottom. Price is
  `(200 − Int)/5 × vehicle²` with integer division before multiplication. Aircar needs grass
  and more than 3,000 turns. The transport counter (`8b92`) starts with active entries
  whose tile is below 18 (including object zero, `b617`), and increments on purchase.
- Shuttle **F** (`7145–7297`) needs grass and more than 3,000 turns. At exactly 15 on
  the transport counter, only the shuttle may be offered, and only if none is owned.
  Away from that exact count, ownership hides the listing but does not clear F's input
  flag (`7280` jumps to `7292`). The gate is equality, not `>=`; buying the shuttle
  at 15 increments the counter to 16. On a successful purchase the price and counter
  change before acknowledgement; afterwards `7354–7364` initializes fuel and shields
  (`0xb0`/`0xb2`) to 1,000 each, increments owned vehicle 6 and parks tile 17 on grass.
- Ordinary **B)oard** updates object zero and compacts the parked-object table, without changing
  ownership. **X)-it** (`7d6b`) requires a local tile below 3 and at least one non-water map
  tile within two cells. It parks at the same coordinates. The parked entry's `+2` is the
  viewport center byte (`DS:8b31` = `8adc + 9×9 + 4`, written by `c418` after `8600`); it
  is not the grass/water tile used to check eligibility. Entry zero's `+2` takes the old vehicle
  tile, and entry zero's tile returns to foot. Q persists these fields via the existing writer.
- Boarding a shuttle uses the same object-zero update and whole-entry compaction,
  setting vehicle 6. It captures the [typed SPACE departure](../program-flow.md#files-used-as-state)
  before OUT's post-command housekeeping. The port suspends OUT there without saving,
  launching SPACE, or inventing a way to back out of the transfer.

DOS `2141` polls for a key up to 10,001 times directly, without the timed waits of the
main command loop. The port requires an explicit key for shop acknowledgements rather
than guessing a wall-clock duration. Exact prompt presentation and unchecked transport
placement beyond world edges remain unverified; the port does not substitute a placement.
King transactions and time-machine boarding were outside #11; see
[provisional #14](#provisional-campaign-port-14). Casting outside dungeons
and module gameplay are still out of scope here.

The supplied DOS food observation is the `(39,39)` route that buys ten food for four
coins and saves at turn 23. The automated food and horse cases recreate the supplied
vectors with synthetic records and maps. The shuttle purchase and handoff are based
on the listing and synthetic tests, not a DOS purchase or flight observation.

### Attacking: `cmd_attack` (`1000:10c2`)

`10c2` refuses a zero weapon range at `DS:26de`, otherwise dispatches overworld attacks through
`1072` and `0fef`. A waits for an arrow (1,500 empty polls in `b9b9`, without the main poll's
animation); an invalid choice or timeout still spends the turn. Q at the prompt is an
invalid direction, not a save. A direction byte greater than 4 skips the attack damage draw.
Timeout returns zero, which passes `108c` and consumes the damage draw at `1026` before
the post-command spawn check. `0cf3` leaves the zero-direction ray offsets undefined; the
port intentionally consumes the verified draw without inventing a ray or hit. The numeric shortcuts
8/2/6/4 supply North/South/East/West directly.

`0fef` draws `random(2,strength+8·weapon)` **before** tracing the `DS:26de`-length cardinal ray.
`0cf3` stops at a mountain, the first object tile `>=19`, or the end of range. Only when there
is a target does it draw `random(1,100)` and compare `<= agility+50`. A hit subtracts damage from
the object's word at `+8`; on death, compact, decrement the spawn count, draw coins
`10+random(1,4·factor)` and then XP `random(2,5·factor)`, and apply the 9,999 caps.
Projectile map reads pass raw coordinates to `a37d`; unlike movement, they do not wrap at the
seams. The packed byte address can alias the adjacent record or tile data.

**Projectile animation (#130).** `0cf3` (player, tile `0x32`; spell `0x31`) and `81fc` (monster, tile `0x32`) draw
with `a5b4(tile, column, row)` at view cell `(9+dx, 4+dy)` per step, then `play_sound(n)` on the first step (the sound
blocks for its length) or `ac2b(2)` (two INT 1Ch ticks) on the later ones, then redraw `tile_at` (`81fc` with objects
from index 0, `0cf3` from 1). A hit draws the projectile again on the target (`0cf3`) or the player (`81fc`, cell (9,4)); it
stays while sound 2 plays, then the monster is redrawn (a wound), the `map_tile_at` terrain (a kill) or the player tile. The port
records these draws as stills (`OutAnimationFrame`: the 19 x 9 view tiles and a tick count). `OutSession.IsAnimating` is true
while they last; `AdvanceDosTimerTick` steps through them, `DrawView` draws the current one and commands wait (DOS takes no
key until the loop ends). A sound's length is its `OutSounds` pulse loops at 4 microseconds, rounded up to 18.2 Hz ticks; with
sound off the first step shows nothing, as in DOS.

**Text and status redraws between the stills (#136).** Each still also carries the message lines finished so far, the
unfinished row-24 text and the four status values DOS has drawn, so the host shows what is on screen while DOS waits.
`81fc` prints `<name>` + `" attacks!"` (`a043`, DS:16e0) before its first `a5b4`, so every still of the ray shows that open
line; the hit holds the projectile on sound 2 *before* printing `" Hit!"` (or `ac0a(DS:019b)` and `"Hit! "` for a name of 11 or more
characters), the damage (`a966`, two wide) and `" damage"`, then redraws the player tile, subtracts the damage and calls `bc8f`
(the hit points on screen change only then, for the next attacker's stills). `0cf3` prints `"Hit the "` + name, the
terminator and the damage line *before* it plays sound 2 on a wound, but on a kill prints only `"Killed the "` + name before the
hold; `0761` then prints the terminator (DS:018f for a name under 7 characters, else `ac0a(DS:018d)`) and the coin lines
and calls `bdb0`, and `0cf3` ends with `bd65`. `18fc` keeps the incantation open on row 24 while sound 5 plays (`play_sound`
blocks), then ends the line with `ac0a(DS:019b)`. `1769` flashes tile 0x31 over the removed monster (`a5b4`), prints
DS:033b, plays sound 5, redraws `map_tile_at` and removes it. The text writer is `OutLineWriter` (`a043` prints at the cursor
without clearing the row, `ac0a` ends the line, `9fd6(1,0x18)` in `bc8f`, `bd65` and `bdb0` returns the cursor to column 1).

**Capped coins (#136).** `0761` does everything, the terminator included, inside `if (param_1 != 0)` after capping the gain to
`9999 - coins`. When the coins are already 9,999 nothing is printed, but its caller has already printed the prefix inline:
`0cf3` `"Killed the "` + name, or `0953` and `1351` `"Thou dost find: "` (DS:01c7). The overworld kill (`0cf3`) and the
dungeon kill (`0953`, `0761` then `bd65` then `spawn_dungeon_monster`) then call `bd65`, which puts the cursor back at column 1 of row 24, so the unfinished line stays on screen and the next text (a monster's name, or
the next command line) is printed over its first characters, leaving the tail (`Killed the QA imp` under `Pass` reads
`Passed the QA imp`). The other `0761` callers (`1351` and the two chest/coffin loots in `59d7` and `7b63`) call nothing
after it, so there the cursor stays after the prefix and the next text continues that line. The port keeps this as `OutOpenRow` (the characters and the cursor column). The overwrite assumes `a043`
(BIOS teletype) draws only the cells it prints, as the BIOS does; the EXE does not clear row 24 itself.

**Keys typed during an animation (#136).** `play_sound` and `ac2b` do not read the keyboard, so keys typed meanwhile stay in the
BIOS buffer (a ring of 16 words, 15 keys; PC BIOS behaviour, not visible in the EXE) and are read after them. The Domain refuses commands while `IsAnimating` (as before);
the host keeps the keys in an `OutKeyBuffer` and replays them, in order, once the animation ends (a 16th key is dropped, as the
BIOS beeps and drops it). This is host-side because the Domain has no single key entry point to queue.

**`ac2b` delays (#136).** `ac2b(n)` waits `n` INT 1Ch ticks. `0cf3` and `81fc` use `ac2b(2)` between projectile steps (modelled as
stills). `4bd6` (the princess) waits `ac2b(5)` after the reward text and `7738` (the gem) `ac2b(10)` before `ab39` prints
"Press Space to continue"; both are modelled by `OutSession.IsAnimating` (keys wait, the cursor is hidden and, for `7738`, the
prompt is hidden until the wait ends). `a81d` waits `ac2b(3)` per empty poll (the main-poll cadence, `NoKeyWait`) and `ac2b(1)`
after a key; that one tick delays the caller by 55 ms and nothing is drawn or changed in it (keys typed meanwhile are buffered),
so it is not modelled.

**All `ac2b` call sites (#172).** Eleven calls in listing.asm: `0dab` (2, `0cf3` later projectile steps) and `82c2` (2, `81fc`),
modelled as animation frames; `4da5` (5, `4bd6`) and `789c` (10, `7738`), modelled by the delay ticks; `a836`/`a841` (3 empty,
1 after a key, `a81d`) and `b9a1`/`b9ac` (3 / 1, `b97f`, the main poll and the `b9b9` pass poll), modelled as the 3-tick poll
cadence (the 1-tick wait after a key and the `a81d` prompt waits are not visible); `c4f2` (80), `c516` (1 x 99, hit points) and
`c559` (1 x 99, food) in the death routine `c47c`, modelled by `AdvanceDeath` (278 ticks). There are no other call sites.

### Death and recovery (`c47c`, `8c20`)

`8e8f/8ea8` check HP and food before entering the key loop. `c47c` starts by clearing HP,
food and coins, sets the overworld zone, waits 80 timer callbacks (after presentation/sound),
and adds 99 HP over 99 callbacks. It purges monsters on all four continents, then adds
99 food over 99 callbacks. It removes one carried instance of the ridden vehicle, returns
to foot, clears owned weapons 1–15 and sets readied weapon, spell and armour to zero.
It retains XP and takes no command turn. `8c20` draws x then y offsets with `random(3,23)-13`,
clamps each out-of-range axis back to the old coordinate, and retries until it finds a
grass/woods tile on the same continent, testing objects from index 1. No Q is accepted during
this non-interactive sequence. The port checks that a legal destination exists on synthetic
or malformed maps instead of entering a nonterminating retry loop.

Presentation (#57): `a074(8,8,0x137,0x97,0)` fills the whole view with colour 0. `ab9d` then draws a
skull: 95 rows of four words from `DS:1a14`, most significant bit first (masks `DS:19ec`), from screen
(128,31) in the line colour `[3a70]` (15 for EGA and Tandy, 3 for CGA). Three `play_sound(2)` calls follow,
then the player name and ", thou art dead" (`DS:39fa`) on one line. After the 80-callback wait it prints
"Attempting resurrection!" (`DS:3a0a`), and `play_sound(5)` comes before `8c20`. `c3ca` then redraws the
view. The port draws the blank view and skull while `IsDead`, reports both lines as turn messages that stay
until the next command, and queues the sounds.

### Verification and limits (#9)

Continue requires the supported local `OUT.EXE` image and its overworld rule tables.
Missing or invalid input stops OUT startup with a load error; no balance defaults are substituted.
`8e8a` calls `a854` to set the `DS:267c` state used by `b4c3` to the saved seed plus
`clock_seed() % 999` (word wrap). The food counter and RNG are session-local.

Independent DOS runtime checks supplied for #9 used disposable synthetic records. At
`(57,22)` a successful east move, a blocked north move and Space each spent one turn.
Q wrote the pre-command turn. Food dropped by one every two commands on foot and every
three on horseback; reloading reset that cadence independently of the saved turn.
With tile 19 two squares east, the player moved before the same-turn monster reaction.
An adjacent kill awarded coins and XP and compacted the object table; the exact rewards
varied. For tile 19 the listing implies 11–50 coins and 2–50 XP before caps; the
fixed synthetic seed-zero vector at `(57,22)` gives +16 coins/+23 XP after the key poll.
The DOS death check observed food reach zero and Q not save; it did not establish
post-recovery state or the presentation. The recovery implementation comes from the listing.

For a manual command-count check, enter the sequence promptly, without incidental idle
passes; do not infer a fixed reward seed from interactive input. Even empty polls that
do not cause Pass can advance RNG when a monster is visible. Synthetic MTP vectors
control the poll count and seed to distinguish those cases.

Since #75 the message area is modelled as DOS leaves it: `ac0a` ends a line and `add3` scrolls the four rows
(21 to 24; width below) up, so `OutSession.MessageRows` is the newest three finished lines above the prompt on
row 24. Text uses `DS:3a76` (cyan `0xb` on EGA and Tandy, 3 on CGA), hit points and food below 100 use `DS:3a74`
(`bc8f`, `bcfa`), and `add3` scrolls from column 0 (the same loop as MONDAIN `3c7c`), so the
prompt marker climbs with its command line: each command line keeps its `►`, the lines a command prints after it
have none, and `OutSession.Caps` lists the markers on rows 21 to 23 plus the fresh one on row 24. `a3ea` and `a48c`
draw the caps as pixels (the prompt marker at column 0, row 24 every poll, the
dungeon level and facing labels, the Ready and Z)tats titles) and `c655` blinks the `DS:3a24` cursor after the text on
row 24 every three timer ticks while OUT waits for a key.

Width and over-long lines (#135): `add3` copies 30 words per pixel row from column 0 (columns 0 to 29) and
`ac0a` ends with `9fd6(1,0x18)`, so text fills columns 1 to 29 (`OutMessageArea.TextColumns`); the status labels start
at column 31. `a043` is a loop of BIOS teletype calls (`INT 10h`, `AH=0Eh`, after `AH=0Fh`), with no clip, wrap or
length check of its own; a longer line would run on past column 29 over the status panel (the 40-column BIOS wrap
is BIOS behaviour, not seen in the EXE). No DOS path prints such a line: composed lines reach at most 29
characters (for example `Killed the Wandering warlock!`), `04af` scrolls with `add3` and `9fd6(1,0x18)` before the name for tile 0x2f (`Wandering warlock`) because
`Blocked by a Wandering warlock!` would be 31, the other `Blocked by a(n) ...!` lines are at most 27, and the
Thief theft in `873d` breaks the line with `ac0a(0x19b)` when the weapon name is longer than 11 characters. The port
therefore never reaches the 29-character cut in `OutMessageArea`, which is only defensive. `insert_disk_prompt`
(`8d1e`) has one more `add3` before its two lines; it is only called to swap the original diskettes
(`load_file`, `exec_with_player`, `save_file`), which the host never does, so the port has no path to it.

WinForms uses nominal BIOS cadence and omits the per-key wait, audio
and input-buffer flushing. No foreground host parity run was
performed. The [provisional #13 dungeon port](OUT-dungeons.md#provisional-combat-port-13)
shares `DS:267c` with the overworld, including the generator's reseeds. Controlled
original-game verification of the resulting RNG sequence on exit is pending. The projectile animation
is modelled as stills (above); the host draws them through `DrawView`.

### Firing: `cmd_fire` (`1000:53da`)

In zones 1-3 it prints "Fire?" (`DS:0bca`) with sound 1; on foot, horse, cart, raft, shuttle or time machine it prints
"Fire " (`DS:0bd0`) + "what?" (`DS:0bd6`) with sound 1. A frigate (4) prints "cannons: " (`DS:0bdc`), an aircar (5)
"lasers: " (`DS:0be6`), then calls `1072(-1, 8)`. `1072` shares the A)ttack direction prompt; `0fef` then rolls
`30 + random(1, vehicle * 10)` damage and calls `0cf3` with sound 8, range 3 and hit chance 80 (the "8" is the sound id,
not a range). Every path takes a turn.

### Casting outside dungeons: `cmd_cast` (`1000:19ff`)

Zones 1 and 2 print "Cast -- " (`DS:0385`) + "Hmmmm... no effect!" (`DS:034c`) with sound 6. Elsewhere "Cast " + the
spell name (`DS:2910`). Prayer (`1769`) prints the incantation (`DS:2b56`, first entry): outdoors it raises hit points,
then food, below 15 to 15 (" Shazam!", sound 5), else with random(1, 100) < 25 removes the first object in `8194` range
(distance 1, or 3 for tiles `0x17 0x19 0x1f 0x2f`) with "Monster removed!" and sound 5; otherwise "Hmmmm... no effect!" and sound 6.
Any other spell with no charges prints "You've used up that spell!" (`DS:0394`) and sound 6; otherwise the charge goes first, and
outdoors only Magic Missile (3) and Kill (10) run `18fc`, the rest print "Failed, dungeon spell only!" (`DS:03af`) and sound 6.

`18fc` prints ": ", waits for a direction as A)ttack does and prints it; any other key prints "Nothing" and returns the charge.
Then it prints the incantation (`DS:0360` "DELCIO-ERE-UI" or `DS:0371` "INTERFICIO-NUNC!"), rolls Magic Missile damage (`12f2`) or
uses 9999, and succeeds always when `[3a8a]` (class) is 1 (Cleric) or when random(1, 100) < `[3a98]` (Wisdom) + 50. Success
plays sound 5 and calls `0cf3(dir, 7, 3, damage, 101, 0x31)`; failure appends "Failed!" (`DS:032a`) and plays sound 6. (The
issue text names Wizard and Intelligence; the listing tests class 1 and Wisdom.)

## Towns and castles: dropping (`cmd_drop`, `1000:204d`)

Only in a town or castle (`[8b9a]` 1 or 2); elsewhere it prints "Drop?" (`DS:0423`) with sound 1. Otherwise it asks
"Drop Pence,Weapon,Armour:" (`DS:0429`) and reads one key (`to_upper`): `P` runs `1bc0`, `W` `1d71`, `A` `1edf`,
anything else prints "nothing". Every path takes a turn like any other OUT command.

- **Pence (`1bc0`)**: "pence: " and a four-digit amount (`b0b5`). Zero prints "none"; more than the coins prints
  "Thou hast not that much!" with sound 1. Otherwise the coins drop and the outcome depends on the zone:
  - Town, tile `'3'`: hits += amount * 3 / 2, then `random(1, 255)`; below 17 picks `random(1, 7)` (3 becomes 4),
    raises the word at `DS:3afa + 2 * spell` (spell-table index spell + 1, no cap) and prints "Alakazot!",
    otherwise "Shazam!"; sound 5 either way. Other town tiles print "Ok!" with no draw and no sound.
  - Castle (`1ae4`), tile `'3'`, `'4'` or `'5'`: "Shazam!" and sound 5 first, then tile `'5'` adds amount * 3 food,
    tile `'4'` with an amount of 10 or more adds one `random(1, 15)` weapon (below 255), tile `'3'` adds
    amount / 10 to attribute `random(1, 6)` (capped at 99). Other castle tiles print "Ok!".
- **Weapon / armour (`1d71`, `1edf`)**: "weapon: " / "armour: "; owned items 1.. are listed in a window (`1cf6`)
  as the letter `'a' + index`, `)` and the name. None owned prints "none" with no window. The reply is lowercased
  (`a30c`) and minus `'a'` is the index; a bad or unowned index prints "none". A valid choice prints the name and
  decrements the count; if it was the record's readied weapon (`0x2a`) or armour (`0x2e`) and the count reaches
  zero, the readied field becomes 0. `1d35` closes the window and sets the redraw flag `[ad44]`.

## Towns and castles: stealing (`cmd_steal`, `1000:5db1`)

Only works in a town or castle (`[8b9a]` 1 or 2); anywhere else it prints "?". You must be standing on a shop
**counter tile**. The tile under you (`TCD.BIN` layout `[ad42]`, cell `[ad3e]`,`[ad40]`) picks what you steal:

| Counter tile | Handler | What you get |
|---|---|---|
| `0x39` | `steal_food` (`5cba`) | `random(2, 31)` food: "Thou dost find *n* bags of food!" |
| `0x3b` | `steal_weapon` (`5bfa`) | One of weapon 1–15, `random(1, 15)`: "Thou dost find a(n) *weapon*" |
| `0x37` | `steal_armour` (`5d34`) | One of armour 1–5, `random(1, 5)` |
| anything else | | "Steal - nothing here!" |

The item is added to the owned-count arrays in the record (`0x28` food, `0x60` weapons, `0x54` armours; item
counts stop at 255). The pick ignores what that shop sells, so any weapon counter can give a Blaster.
Because `random_range` almost never returns `lo` (see [OUT-dungeons.md](OUT-dungeons.md)), the Dagger, Leather armor
and exactly 2 food are close to impossible (1 in 1,024). The other results are about equally likely.

### Getting caught: `steal_caught_check` (`5b8a`)

Runs before the item is handed over:

```c
r = random_range(1, 255);
caught = guardsAlerted /* [ad46] */ || r < 38;
if (!caught && class == THIEF /* record 0x12 == 3 */) return OK;
if (!caught && r > 77) return OK;
print("Oh no!  Thou wert caught!");  guardsAlerted = 1;  return CAUGHT;   // you get nothing
```

| Class | Chance of being caught (computed from the real RNG) |
|---|---|
| Thief | 152 / 1,024 ≈ **15%** |
| Fighter, Cleric, Wizard | 312 / 1,024 ≈ **30%** |
| Anyone, once the guards are alerted | **100%** |

### What "alerted" means: `[ad46]`

`[ad46]` is set by being caught stealing **or by attacking anyone** in the town (`town_attack`, `2b6d`). It's
cleared only when you enter a town or castle, so leaving and coming back resets it.

The player's attack (`2b6d`) plays sound 7 first, then walks the ray like `0cf3`. A miss or empty cell prints
"Missed!" (`DS:1e1`). A hit prints "Hit " (`DS:4e0`) and then looks the target tile up in a six-entry table at
`CS:2cae` (word pairs, searched from the last entry: tile, handler). Each handler prints one name and jumps to `2d4a`:
`0x14` "King! ", `0x11` "Guard! ", `0x15` "Merchant! ", `0x16` "Princess! ", `0x13` "Bard! " in a town or "Jester! "
in a castle, `0x32` "Wench! " for a male player or "Lecher! " for a female one (`DS:4e5..522`). Every other tile (any other actor) skips the table and prints no name, falling through to `2d4a`; the ray stops at the first actor of any kind. `2d4a` sets `[ad46]`,
plays sound 2, then prints the damage (width 2) and " damage!" or "Killed!" (`DS:52b`). While it's set:

- **Guards (town tile `0x11`) hunt you** (`town_monsters_act`): a guard within Manhattan distance 12 steps towards
  you, along x first and then y (`guard_step`, `286b`). A guard next to you, diagonals included, attacks
  (`guard_attack`, `294e`):
  - misses if `random(1,255) < Stamina/2 + armour×8 + 56` (the same test dungeon monsters use);
  - otherwise does `random(2, HP/128 + 15)` damage, so guards hit harder the more hit points you have.
- Shops refuse you: T)ransact prints "None will talk to thee!".
- Most other townsfolk stop wandering.
- Every further steal attempt fails.

Stealing takes a turn like any other command.

### Related: the king's storeroom (`castle_get_item`, `54fb`)

G)et in a castle (location type 2 only) uses the same three counter handlers with the caught check switched off.
It only works while `[8ba4]` > 0. The white-gem quest reward from the king of Shamino sets that to 9 ("to take nine
items from my storerooms - but only nine!"), and each item taken lowers it by 1. Leaving the castle resets it to 0. Otherwise: "Thou hast not the king's permission!".

## Castles: the jester, the key, the jail and the princess

### Who's in a town or castle

On entry, `load_town_people` (`20fc`) copies 15 entries of `{ tile, x, y, hp }` (words) from `DS:31dc + layout × 0x78`
to the live table `DS:acc6` (−1 = empty slot). The people are town tiles:

| Tile | Who | Name when hit | Moves (`town_monsters_act`) |
|---|---|---|---|
| `0x11` | Guard | "Guard!" | Stands still; hunts you when alerted (see stealing) |
| `0x13` | Bard (town) / **Jester** (castle) | "Bard!" / "Jester!" | Wanders; steals weapons (`jester_act`, `252c`) |
| `0x14` | King | "King!" | Stands still |
| `0x15` | Merchant | "Merchant!" | |
| `0x16` | **Princess** | "Princess!" | Wanders; **follows you when alerted** (`princess_act`, `2776`) |
| `0x32` | Wench / Lecher (the opposite of your sex, record `0x14`) | "Wench!" / "Lecher!" | Wanders; freezes when alerted |

Castles use layout 0 or 1: `(location − 1) % 2`. Both castle layouts have the same cast:

| Layout | King (2,000 HP) | Princess (1 HP) | Jester (1 HP) | Guards (500 HP each) |
|---|---|---|---|---|
| 0 | (33, 4) | (35, 12), in the **east** cell | (35, 6) | 6 |
| 1 | (25, 4) | (31, 2), in the **west** cell | (22, 14) | 7 |

Wandering = one random step per turn, each axis −1/0/+1 (`random(1,215) % 3`), only onto open floor.

### The jester (`jester_act`, `252c`)

Each turn, while the guards aren't alerted, the jester takes a random step. If that step would land on you, he
**steals a weapon**: the highest-numbered weapon you own that isn't the one you have readied.

- You only notice if `random(1,255) < Agility + 128`: "The jester stole something!". Otherwise it's silent.
- If he didn't steal this turn, there's a 15/255 (≈6%) chance he sings: "Gwino the jester sings: I've got the key!"
  (In towns the same character is "Iolo the Bard sings: Ho eyoh he hum!".)

### The key

The song is the hint: **killing the jester in a castle** gives "Thou hast found a key!" and sets `[8ba0]` = 1. He has
1 HP. Like any attack in a town, it also alerts the guards (`[ad46]`). The key is never saved: it's cleared whenever
you enter a castle (`4dfa` clears the held-key word at `DS:8ba0`).

### The jail (`unlock_cell`, `7c31`, called from U)nlock)

Each castle layout has **two cells** side by side, with doors (tile `0x0b`) at x = 31 and x = 35:
y = 14 in layout 0, y = 4 in layout 1. To unlock one, stand on the tile just south of its door. That tile is
`0x3c` for the west door and `0x3d` for the east door.

On entry, `enter_castle` (`4dbf`) puts both doors back (unlocking changes the layout in memory).
Separately, `4e3e`–`4e5e` chooses which door the key fits: a random draw sets `DS:ad4e` to `0x3c` or
`0x3d`. `7c31` checks the held key and the door fit, then unlocks on a match without consuming the key.

```c
if (!hasKey)                 print("Thou hast not a key!");
else if (tileUnder == fits)  { print("The door is open!"); princessFreed = 1; /* [8b9e] */  door tile = 1 (floor); }
else                         print("Thou hast not the correct key!");
```

The princess is always in the same cell (east in layout 0, west in layout 1), so **half the time the key opens the
empty cell**. Then you can't free her on this visit. Leaving and coming back re-rolls the coin, but it also brings
the jester back and takes your key away. `[8b9e]` is written (set on unlock, cleared if she's killed) but **never
read**.

### Rescuing her (`princess_reward`, `4bd6`)

Once the door is open she walks out by herself: with the guards alerted (which killing the jester did), she steps
towards you each turn, picking x-first or y-first at random. **Walk off the edge of the castle map with her next to
you** and you get the reward. The adjacency check (`princess_adjacent`, `249d`) is buggy: it tests west twice and
never tests north-east.

Reward:
- +500 hit points, +500 coins (copper, so 5 gold) and +500 experience. "Thou hast saved the princess *name*.
  She giveth thee 500 hit points, pence and experience points."
- **The time machine:** `4bde`/`4beb` check at least 20 enemy vessels (record `0xa6`) and at least 7,000 XP
  **before** the rescue payout. The hint is shown if both pass. If ownership (`0xa4`) is below nine,
  `4ce5` increments it **before** trying placement. `4d38`–`4d9f` makes up to 500 pairs of draws
  (X 12–21, Y 11–15), added to `(0 or 83, 0 or 77)` for the current continent. It uses the
  object-inclusive tile probe, appends tile 18 on the first woods result and can silently fail.
- Crossing the boundary calls rescue before changing zones (`2ea3`–`2eb3`). Adjacency alone is
  sufficient; neither the held key nor the written-but-unread freed flag is a rescue prerequisite.

### Other castle rules

- **Lord British can't be hurt.** When the location is 33, "The Castle of Lord British" (`[8ba2]`), hits on a king
  do no damage.
- Killing anyone in a town or castle gives +1 experience, or +15 for a guard. Killing the princess gives nothing.
- The king's storeroom: see stealing, above.

## Castles: king quests

T)ransact in a castle → `king_transact` (`794e`). You must stand on the tile in front of the throne (town tile `0x3e`,
`>`); otherwise "He is not here!". If the guards are alerted: "He rejects thine offer!".

```c
castle = location - 32;                       // [ad4c], 1..8
if (quest[castle] == 1) { report_quest(); return; }   // done: reward, and the slot goes back to 0
ask("Dost thou offer pence or service: ");
'P': n = read_number(4 digits);  coins -= n;  hp += n * 3 / 2;   // "In return I give unto thee n hit points"
'S': if (quest[castle] == -1) "Thou art on a quest for me already!";
     else give_quest();                       // quest[castle] = -1
```

Quests live in the record at **`0x3a + 2 × castle`** (so `0x3c`–`0x4a`; slot `0x3a` is never used).
`−1` = in progress, `1` = done but not yet reported, `0` = none.
The throne marker, not the king actor's position, is the transaction gate. `7526`, `769d`
and `7738` mutate the record before waiting in `ab39`: it prints "Press Space to continue: " (`DS:19d2`) at column 1, row 24, waits for Space or Enter and clears the row.

### The eight quests

Odd castles send you to a landmark; even castles send you to kill a dungeon monster.

| # | Castle (continent) | Quest | Completed when | Reward |
|---|---|---|---|---|
| 1 | Lord British (0) | "Go forth and find The Grave of the Lost Soul" | You E)nter that landmark | Strength |
| 2 | the Lost King (0) | "Go now and kill a Gelatinous Cube" | You kill one (dungeon levels 3–4) | **Red gem** |
| 3 | Barataria (1) | Find The Southern Sign Post | Enter it | Strength |
| 4 | Rondorin (1) | Kill a Carrion Creeper (levels 5–6) | Kill one | **Green gem** |
| 5 | Olympus (2) | Find The Pillar of Ozymandias | Enter it | Strength |
| 6 | the Black Dragon (2) | Kill a Lich (levels 7–8) | Kill one | **Blue gem** |
| 7 | the White Dragon (3) | Find The Tower of Knowledge | Enter it | Strength |
| 8 | Shamino (3) | Kill a Balron (levels 9–10) | Kill one | **White gem** + 9 items from the storeroom |

- Each landmark quest's target is on a **different continent** from its castle.
- Completion (`quest_done`, `5085`) only counts while that quest is in progress (`−1`). It sets the slot to 1 and
  prints "A quest has been completed!".
  - **Landmarks:** `enter_landmark` (`50c6`) calls it for the odd-numbered landmarks: location 41 + *k* for odd
    *k*, completing quest 8 − *k*. It runs before the "already visited" check, so revisiting a landmark still
    completes the quest.
  - **Kills:** `quest_kill_check` (`08ee`) runs on every dungeon kill. Monster types 9 / 14 / 19 / 24 (Gelatinous
    cube, Carrion creeper, Lich, Balron) complete quests 2 / 4 / 6 / 8.
- You get the reward by going back to the same king and choosing T)ransact again (`king_check_quest`, `78af`):
  "Ah, *name*! Thou hast completed thy quest."

### Rewards

- **Strength** (odd castles, `quest_reward_strength`, `769d`): `+ (99 − Str) / 8`, at least 1 unless Strength is
  already 99. So the gain shrinks as you get stronger: 10 → +11, 50 → +6, 92 → +1.
- **Gem** (even castles, `quest_reward_gem`, `7738`): the gem is chosen by the **continent you're on** (your overworld
  position, which stays at the castle entrance), not by the castle number. Each continent has one gem castle, so it
  works out the same. Each king also gives a hint:

  | Continent | Gem | Hint |
  |---|---|---|
  | 0 | Red | "It requires all four gems to launch a time machine!" |
  | 1 | Green | "The time machine must be used in order to win." |
  | 2 | Blue | "The princess will help a space ace through time!" |
  | 3 | White | "Take nine items from my storerooms - but only nine!" (`[8ba4]` = 9) |

### Quests can be repeated

Reporting sets the slot back to 0, and "service" only refuses while a quest is in progress. So you can ask the same
king again. Gems are counts, so they go up each time. Strength keeps rising until 99. Every Shamino quest gives
another 9 storeroom items.

### Paying the king

You can offer up to 4 digits (9,999) of coins. They're taken from the coin count at record `0x24`, which is stored in
copper. You get `n × 3 / 2` hit points, so at most 14,998 per offer. If you don't have that much: "Thou hast not
that much!".

### Landmark gains and acknowledgement

`50c6` uses the zero-based index (`location − 41`). After the quest check, it compares and updates
the **last** landmark, not a set of visited places. `5106` reads the attribute selector from `DS:3708`;
the corresponding record word is at `0x16 + 2 × selector`. For an attribute below 99, the gain is
`(value + 8) / 10`, capped at 99. Index 2 with selector zero instead grants the lowest unowned weapon
(nonzero IDs); index 6 gives no gain but still updates the last index. All landmark screens reach `2141`,
including repeat visits and index 6. The gain text (#72) is "You find a" (`DS:0b82`), "n" before a vowel (`b900` on
the `DS:2804` name), a space, the `DS:277e` weapon name and "!" (`DS:018d`); or "Thou dost gain " (`DS:0b8d`), the
amount, a space and the `DS:28aa` attribute name. Otherwise it prints "Hmmmm...no effect!" (`DS:0b9d`). The name of
the landmark is not repeated.

The supplied DOS fixture at `(98,88)` begins with quest #1 at −1, Stamina 10, last landmark 0,
turn 0 and food 200. E then Space produces quest 1, Stamina 11, last landmark 7 and turn 1; Q
snapshots that pre-Q turn. Without an intervening Q turn, the second E/Space leaves Stamina 11,
advances to turn 2 and consumes one food. This is runtime evidence for that landmark only.

### Provisional campaign port (#14)

- `0953`/`0aa7` calls `08ee` with the raw monster type before rolling coins or XP. OUT consumes
  the #13 notification at that point. `7738` increments the continent's gem **word** (not a bitset);
  the white reward also sets the visit-local allowance to nine. G at an armour, food or weapon
  counter uses `54fb`/`5492`–`54d8`; the next castle visit resets the allowance.
- `11fe`–`1220` changes vehicle to 7 and removes the parked machine **before** the gem checks.
  `1277`–`1291` rejects any zero among the four gem words. Failure leaves the player aboard and
  calls `2141` at `12dd`. The port waits for an explicit key before applying the turn and its
  post-command updates; X can then park the machine on supported terrain (`7d6b`). Success takes
  the pre-turn `1135` path to MONDAIN. The port suspends OUT and the host starts the
  [in-process finale](MONDAIN.EXE.md#winforms-key-mappings). Defeat resumes OUT;
  victory does not. Neither departure writes a save or starts DOS. Press Q outdoors
  before boarding either vehicle. See [transfer and synthetic SPACE return sources](../program-flow.md#files-used-as-state).
- `4dbf` and `2a73` reload the visit, roll one key fit, and skip NPC moves on the entry turn.
  `2b6d`, `7c31`, `2776` and `249d` govern key acquisition, unlock, following and exit. West is
  still tested twice and northeast omitted. Opening the empty cell does not free the princess.
- Synthetic fixtures use the real command/turn path, including injected dungeon encounters at the
  corresponding depths and a scripted jail escape. Host prompts summarize the DOS text. For
  `2141`, the port requires acknowledgement instead of simulating the uncalibrated 10,001 busy
  polls; audio and exact text/visual timing are not reproduced.

**Native acceptance still open:** #11 and #13 remain open dependencies (#10 is closed).
The local fixtures do not establish a native end-to-end campaign: paired DOS/port runs are still
needed for all king offers/reports and the raw dungeon targets, both live castle layouts with guard
and princess movement, successful/failed time-machine placement, and four-gem boarding with a real
SPACE-return record. No live DOS run beyond the supplied landmark evidence was performed here.

## Rendering

- `draw_tile16` (`1000:a5cf`, register args AX = column, BX = row, CX = tile) copies one 16×16 tile to video memory.
  It has three paths, chosen by `[19d0]` (2 = CGA, 4 = Tandy, otherwise EGA planar). Scanline offsets come from
  the table at `DS:24ec`.
- `animate_water` (`1000:a554`) rotates the pixel rows of tile 0 in memory; the overworld invokes
  it on each main input poll and once after dispatch.

## Next to map

1. Towns and castles: meanings and uses of the remaining layout markers.
2. Verify the zero-direction attack's undefined stack offsets in DOS before modeling any ray effects.
