# OUT.EXE: dungeons

**Status: mapped.** Covers generation, the cell format, movement and turning, the 3D view, monsters, combat, ladders,
spells and leaving. Function names: [../symbols/OUT.EXE.csv](../symbols/OUT.EXE.csv) (section "dungeons").
Search `analysis/ghidra-out/OUT.EXE/decompiled.c` for `==== <name> @` to read any of them.

## Navigation port (#12)

- **Entry and storage.** `52ab`/`a3ba` find the first matching overworld coordinate in the two 84-byte tables,
  regardless of map tile or vehicle, and enter only locations 49–84 in this slice. `4bb0` starts at floor 1,
  cell (1,1), facing south. The dungeon is session-only: OUT retains the numbered-slot handoff, overworld
  coordinates, vehicle and object zero. `5b54` refuses Q underground without writing the slot or making a backup.
- **Generation and commands.** `b4c3`, `45c8`, and `4761` determine the terrain and ladders; the
  `ad24` clock mix reseeds passive chest/coffin placement via an injected local clock. The block-table index
  (`48b7`, `random_range(1,16) - 1`) is always 0–15, so DOS never reads outside the 16-entry tables or writes outside
  the grid (see [bugs and differences](../bugs_and_differences.md#4-out-of-grid-write-in-dungeon-block-placement-refuted)).
  `3f7f`/`4b73` govern arrows;
  `55b1` reveals only the secret door immediately ahead and not while standing in a doorway.
  `581a` checks the current cell before requiring north/south facing; `56f7`/`57df` rebuild the destination
  floor without moving or turning the player. The floor-1 up ladder leaves the dungeon (`56f7`).
  Each routed command, including refused Q, failed moves/climbs and explicit Space/Pass, takes one turn
  (`9054` increments after dispatch). Food does not tick underground.
- **First-person view.** `40d4`/`414a` cap the forward view at five cells and draw back to front. Side
  walls/secret doors use sloped edges (`33b0`/`3430`); openings use horizontal edges (`355a`/`35dc`),
  side doors add jamb and hinge strokes (`37db`/`390d`), and transitions use the vertical edges
  (`3b25`/`3b65`). `34b0` and `3a54` draw front walls and doors (no front door at depth five).
  A doorway suppresses the player's immediate sides, and a solid cell directly ahead from the doorway
  yields the near-wall view. `3722` draws fields without stopping sight. `365e`–`36f1` and
  `ac91`/`ad06` provide the facing-specific ladder strokes: the renderer scales signed coordinate
  pairs by shifts 0, 1, 2, 3, 5, uses `7e` for a pen move/plot and `7f` for end, and applies the
  integer line stepping in `a8ac`. `3df5` passes cell depth + 1 via `3bf5`/`3c13` without a depth
  guard: at five cells ahead, `ac91` clamps chest/coffin depth 6 to the farthest origin (index 4)
  and shift 5 (`aca2`–`acc4`). The ladder helpers instead skip depth 6 before calling `ac91`.
- **Tables are ported into source (#120, decision U1-16).** OUT.EXE is not read at runtime. The values
  come from the 69,858-byte reference build (`0x200`-byte header, DS data at file offset `0xd680`;
  entry `0000`, listing CS `1000` and DS `1d48`) and live in `OutData` with their DS offsets: the
  coordinate and name tables (`18c8`/`191c`, `307c`, monster names `3930`), block and perspective word
  tables (`3820`/`3840`, `3808`/`3814`), sprite origins (`24bc`) and the sprite strokes `1d10`–`247f`
  that the `2480` pointers address (sprite 20 at `22e4` is only the end marker). Missing or malformed
  overworld data (`MAP.BIN`, tiles) still prevents Continue. No DOS code runs. The port's direct palette-index raster
  has no DOS hardware framebuffer, sound or BIOS text, and message layout is not pixel-exact.
  The port draws visible chest and coffin sprites but omits their DOS item-name announcements.
- **Independent DOS observation.** At location 49, overworld (48,11), record seed 0 and turn 100:
  E gave floor 1, (1,1), south, turn 101 with open terrain ahead. Left/east faced a door; right/west
  and Down/north faced walls (turn 102). Up after Down was blocked at (1,1) on turn 103.
  K exited while facing south or north, but not east or west. E then K then Q saved turn 102 at
  (48,11) in both position fields (record and object zero); Q while inside was denied.
  Synthetic tests use independently invented tables and include these observed seed/facing/save
  vectors, exact column-major terrain at floors 1, 2 and 10, a descend/ascend route, and selected
  perspective pixels.   In a separate observation with the same seed, coordinates and initial turn, **E, Up, Left, Up, Up**
  ended at (3,2), east, turn 105. **I** made (4,2) a door (type 3) without moving or turning the player,
  ending at turn 106. This validates search, not combat, treasure, magic or monster placement.
  DOS runtime screenshots, traversal through a door and deeper ladder transitions were **not**
  independently observed; their rules come from the listing.

## Provisional combat port (#13)

The rules below were checked against the local OUT listing. Synthetic tests exercise the shared post-command actor
path (including entry, blocked movement and idle Pass), exact reward and damage draws, monster and item cell writes,
spell consumption, and byte-for-byte saves after an underground kill. The #12 layout and the #37 block-index
correction are unchanged. The #9 RNG instance represents `DS:267c`: `45c8` seeds layout; `4915` reseeds contents;
item rolls and initial spawns share the stream with commands, replacements and actor turns. `56f7` doesn't reseed
on the exit to the overworld, so the exiting command's outdoor phase continues that stream.

**Verification gates:** The supplied DOS run covers only #49 search. A controlled original-game comparison of
combat/loot/spell branches and the RNG continuation on exit, and a host smoke check of A/O/U/C/Ready input and
monster sprites across adapters, are still pending. The host uses compact messages and no DOS sound or denomination
display; the record receives the traced coin amount. Campaign quest effects use the raw kill notification
described below; no SPACE behavior is introduced.

## The big picture

```mermaid
flowchart TD
    E["E)nter on a dungeon tile<br/>cmd_enter 52ab"] --> L["location_at(x,y) a3ba<br/>→ 49..84 = dungeon"]
    L --> ED["enter_dungeon 4bb0<br/>level 1, cell (1,1), facing south"]
    ED --> G["generate_dungeon_level 4761"]
    G --> LOOP{{"main loop: wait for a key"}}
    LOOP --> CMD["command handler<br/>dungeon_move / dungeon_attack / cmd_klimb / cmd_open / cmd_cast / cmd_inform"]
    CMD --> AFTER["after EVERY command (9054)<br/>turns++ · dungeon_monsters_act · draw_dungeon_view"]
    AFTER --> LOOP
    CMD -->|"K)limb on a ladder"| CL["climb_up / climb_down<br/>→ generate_dungeon_level"]
    CL -->|level 0| OUT["back to the overworld<br/>+ HP bonus"]
```

## Which dungeon you're in

`location_at(x, y)` (`a3ba`) searches two 84-byte tables, **`DS:18c8` (x)** and **`DS:191c` (y)**, for the player's
overworld position and returns its index + 1:

| Location number | Kind | Entered by |
|---|---|---|
| 1–32 | Towns | `FUN_4e63` |
| 33–40 | Castles | `FUN_4dbf` |
| 41–48 | Landmarks | `FUN_50c6` |
| **49–84** | **Dungeons (36)** | `enter_dungeon` (`4bb0`) |

Names: pointer table `DS:307c`, indexed by location number. While you're underground, the overworld position in the
save record (`x`/`y` at `0x34`/`0x36`) **stays at the entrance**. That's what identifies the dungeon.

## The data

### Dungeon globals

| Address | Meaning |
|---|---|
| `[8b9a]` | Location type: **3** = dungeon |
| `[ad3e]` / `[ad40]` | Player cell X / Y (1–9) |
| `[ad50]` | Level, 1–10 |
| `[ad52]` | Facing: 1 W, 2 E, 3 N, 4 S |
| `[ad54]` | HP bonus earned on this trip (paid out when you leave) |
| `DS:ad56` | **The level: 11 × 11 cells × 8 bytes** (968 bytes) |
| `DS:b11e` | 5 flags: which of this level's 5 monster types are already in use |
| `[267c]` | Random-number seed (shared with everything else) |

### The grid

Cell (x, y) is at **`DS:ad56 + x × 88 + y × 8`**, column-major like the towns. The outer ring (x or y = 0 or 10) is
always wall, so the playable area is 9 × 9.

| Offset | Meaning |
|---|---|
| `+0` | **Cell type** (table below) |
| `+2` | Monster type 0–24, or −1 for none |
| `+4` | Item: 0 none, **4 chest**, **5 coffin**. +1000 while a monster has just moved here (see [monsters](#monsters)) |
| `+6` | Monster hit points |

| Type | Meaning | Blocks movement | Blocks sight | Drawn by |
|---|---|---|---|---|
| 0 | Open | | | |
| 1 | Wall | yes | yes | `draw_front_wall` |
| 2 | **Secret door** (drawn exactly like a wall) | yes | yes | `draw_front_wall` |
| 3 | Door | only door → door | yes | `draw_door` |
| 6 | Ladder down | | | ladder sprites `365e`–`36f1` |
| 7 | Ladder up | | | ladder sprites |
| 8 | **Force field** (spells Create/Destroy) | yes | no | `draw_force_field` |

Evidence: `dungeon_blocked` (`3f7f`), `sight_blocked_at` (`407e`), `draw_dungeon_cell` (`3df5`),
`dungeon_search` (`55b1`: type 2 → 3, "Thou dost find a secret door!"), `cast_spell_effect` (`13a8`:
Create writes 8 "Field created!", Destroy clears it "Field destroyed!").

## Generation: `generate_dungeon_level` (`4761`)

**The layout is fixed, but the contents are random.** The walls come from a seed that only depends on where the dungeon is,
which level, and the character. Then the generator reseeds from the clock before placing chests, coffins and monsters.

```c
void generate_dungeon_level(void)
{
    draw_level_label();
    // ---- 1. fixed layout ----
    set_random_seed(entranceX*5 + entranceY*3 + level*17 + record.seed);   // seed_dungeon_layout 45c8
    clear all 121 cells: type 0, monster -1, item 0, hp 0;
    outer ring (x or y = 0 or 10) = 1;                                       // wall
    for (x = 2; x <= 8; x += 2)                     // (a loop setting cells with x and y both even to 1 is
        for (y = 1; y <= 9; y++)                    //  here too, but this next loop overwrites all of it)
            cell[x][y].type = random_range(1,4) - 1;   // 1 wall / 2 secret door / 3 door (open almost never: see RNG)
    for (i = 0; i <= level*2; i++) {                // 2·level+1 extra blocks
        type = random_range(1,255) < 161 ? 1 : 8;   // wall (63%) or force field (37%)
        k = random_range(1,16) - 1;                 // one of 16 fixed spots
        if (level is odd) cell[T3820[k]][T3840[k]].type = type;
        else              cell[T3840[k]][T3820[k]].type = type;   // transposed on even levels
    }
    // ---- 2. random contents ----
    set_random_seed(clock_seed() + 0x6f1);         // DOS time: different every visit
    for (i = 0; i <= level; i++) {                 // level+1 tries
        r = random_range(1,100);  x = random_range(10,99)/10;  y = random_range(10,99)/10;
        if (cell[x][y].type is not 1, 2 or 8) cell[x][y].item = (r & 1) + 4;    // chest or coffin
    }
    ladders();                                     // table below
    clear the 5 monster-type flags;
    spawn_dungeon_monster(); spawn_dungeon_monster(); spawn_dungeon_monster();
}
```

The 16 extra-block spots (`DS:3820` / `DS:3840`, as (x, y) on odd levels):
`(4,1) (8,1) (5,2) (2,3) (8,3) (1,4) (5,4) (4,5) (6,5) (1,6) (3,6) (7,6) (3,8) (9,8) (2,9) (6,9)`.

### The shape this produces

```
 x→ 0 1 2 3 4 5 6 7 8 9 10
y 0 # # # # # # # # # # #      #  outer wall (always)
  1 # . ? . ? . ? . ? . #      ?  wall-column cell: wall, secret door or door (≈⅓ each)
  2 # . ? . ? . ? . ? . #      .  open, unless one of the 2·level+1 extra blocks lands here
  3 # . ? . ? . ? . ? . #
  …         (rows 4–9 the same)
 10 # # # # # # # # # # #
```

So every level is **four north–south wall lines (x = 2, 4, 6, 8)** full of doors and secret doors, with open corridors
between them and a few extra walls or force fields scattered in the corridors.

### Ladders

| Level | Cell (7, 3) | Cell (3, 7) | Cell (1, 1) |
|---|---|---|---|
| 1 | open | ladder down | **ladder up (exit)** |
| odd (3, 5, 7, 9) | ladder up | ladder down | |
| even (2, 4, 6, 8) | ladder down | ladder up | |
| 10 | open (no way further down) | ladder up | |

The cell south of the start, (1, 2), is always cleared. Climbing keeps your X/Y, so you always arrive on the matching
ladder of the next level. **There are 10 levels.**

### The random-number generator: `random_range(lo, hi)` (`b4c3`)

You need this exact function to reproduce the original's dungeon layouts. .NET's `Random` gives different layouts
*and* a different distribution.

```c
uint16 seed;                          // DS:267c, set by set_random_seed (a854)
int random_range(int lo, int hi)      // RET 4: assembly, arguments popped by the callee
{
    seed = ror16(seed + 0x9248, 3);   // add, then rotate right 3 bits
    unsigned v = seed & 0x3ff;        // 10 bits
    if (hi > 255) hi = 255;
    unsigned span = hi - lo;
    while (v > span) v -= span;       // NOT v % (span+1)
    return (lo + v) & 0xff;
}
```

The subtraction loop is the catch. It only gives 0 when `v` is exactly 0, so **`random_range(lo, hi)` returns `lo`
about once in 1,024 calls**. Everything else is spread evenly over `lo+1 … hi`. A simulation of 100,000 calls of
`random_range(1,4)` gave 1 = 106, 2 = 33,249, 3 = 33,347, 4 = 33,298. That's why the wall columns are almost never open.
Period from seed 0: 63,331.

## Moving and turning: `dungeon_move` (`4b73`)

The arrow keys don't move you in a compass direction underground. They mean:

| Key | Handler | Effect |
|---|---|---|
| ↑ | `move_forward` (`4b16`) | "Forward" one cell, or " - path blocked!" (with a sound) |
| ← | `turn_left` (`4a82`) | "Turn left" |
| → | `turn_right` (`4acc`) | "Turn right" |
| ↓ | `turn_around` (`4a38`) | "Turn around" |

`dungeon_blocked(dx, dy)` (`3f7f`) stops you at a wall, secret door, force field or monster. It also stops you moving from
one door cell straight into another.

### Why turning lets the monsters move

The turn handlers only change `[ad52]`. But they're called through the normal command table, so the **post-command code
at `9054` runs after them exactly as after any other command**:

```mermaid
sequenceDiagram
    participant P as Player
    participant M as main loop
    participant H as turn_left
    participant A as after-command (9054)
    P->>M: ← key
    M->>H: dungeon_move(1)
    H-->>M: facing changed, nothing else
    M->>A: always
    A->>A: turns++
    A->>A: monsters_act → dungeon_monsters_act (monsters step or attack)
    A->>A: draw_dungeon_view
```

So in the original, **turning on the spot costs a full turn**. Nothing in the turn handlers or the post-command code treats
a turn differently from a step. The same goes for the idle timeout ("Pass" after 1,500 polls without a key).

## The 3D view: `draw_dungeon_view` (`414a`)

Redrawn after every dungeon turn. It works out how far you can see straight ahead (`view_depth`, `40d4`: up to **5**
cells, stopping at a wall, secret door, door or visible monster). Then it draws from the far end towards you: left and
right side walls per depth (`draw_left_side` / `draw_right_side`), the edges between them, and what's in each cell
(`draw_dungeon_cell`). The compass line ("North" …) is `draw_compass`, and the status line " Level n" is `draw_level_label`.

- **Monsters you can see through** (`visible_monster_at`, `4013`): Gelatinous cube (9), Mimic (11) and Invisible seeker (20)
  don't stop the view.
- **Sides behind a visible monster:** when the far cell is at depth 1–4 and contains a visible monster that is
  not on a door, `4420`–`4455` select one extra pair of side strokes at depth + 1 (`44b9`, `44c9`), using the
  cells flanking the monster. `44ce`–`44f7` add an edge at the monster's depth on each open side.
- **The Gelatinous cube is drawn as a wall** (`draw_dungeon_monster`, `3ba5`). The Mimic's name in the table is "Chest".
- Standing in a doorway changes the view: your own cell's side walls aren't drawn, and if the next cell is a wall,
  secret door or door you see only a wall.

## Monsters

### Which monsters

`type = ((level − 1) / 2) × 5 + n`, with n = 0–4 and no type repeated on a level (flags at `DS:b11e`). Names: pointer
table `DS:3930`.

| Levels | n = 0 | 1 | 2 | 3 | 4 |
|---|---|---|---|---|---|
| 1–2 | Ranger | Skeleton | Thief | Giant rat | Bat |
| 3–4 | Spider | Viper | Orc | Cyclops | Gelatinous cube |
| 5–6 | Ettin | Mimic ("Chest") | Lizard man | Minatour | Carrion creeper |
| 7–8 | Tangler | Gremlin | Wandering eyes | Wraith | Lich |
| 9–10 | Invisible seeker | Mind whipper | Zorn | Daemon | Balron |

(Type numbers run across the rows: Ranger 0 … Balron 24. "Thief" and "Orc" reuse the overworld name strings.)

### Spawning: `spawn_dungeon_monster` (`4602`)

- `4a2a`–`4a30` make **three spawn attempts** after items and ladders; `0b5a` makes one replacement attempt per kill.
- `4614`/`462a`: each coordinate is `random_range(0,242) % 9 + 1`. Reject monsters, walls, secret doors, fields
  and chests. The loop can draw a 501st pair but cannot place after 500 failures (`46b6`–`46cb`).
  A valid candidate on the player's cell **aborts** (`46ce`–`46de`) rather than retrying.
- `46e0`–`4702`: draw `random_range(0,49) / 10` until the index's flag is clear, then set the flag.
- **HP = `random_range(1, level² + 1) + 10 + type`.**
- Opening a coffin can also spawn one in front of you (`spawn_monster_at`, `58f8`).

### Moving and attacking: `dungeon_monsters_act` (`8ac9`)

Runs once per turn (see [above](#why-turning-lets-the-monsters-move)). It scans the grid column by column, x = 1…9 then
y = 1…9:

```c
for each cell with a monster that hasn't moved this turn:
    d = |dx| + |dy|                              // distance to the player in steps
    if (d == 1)      dungeon_monster_attack();   // next to you
    else if (d < 7)  step toward the player: try along x first; if that's blocked, try along y
    if the player is dead: break the inner (y) loop only
afterwards: subtract 1000 from every cell[+4] >= 1000
```

- **No pathfinding.** The x step writes a result reused by the y fallback. A purely vertical chaser inherits the
  previous result, so a prior success can suppress its y step (`8acf`, `8b81`–`8bb7`).
- Monsters walk through doors, but not through walls, secret doors or force fields (`dungeon_monster_step`, `8a04`).
- **"Moved this turn" is stored by adding 1000 to the destination's item field** (`+4`), so a monster can't move twice
  in one scan. The flags are cleared at the end.

**Quirk: a monster's hit points don't move with it.** `dungeon_monster_step` copies only the monster type (`+2`) to the
new cell. The HP (`+6`) stays in the old cell (listing `8a9a`–`8aa6`). Since a fresh cell has HP 0 and the kill test is
`damage >= cell HP`, **a monster that has taken even one step dies to the next hit**, unless it walked onto a cell where
another monster's HP was left behind. The port preserves this.

### Monster attacks: `dungeon_monster_attack` (`873d`)

"Attacked by <name>!" then:

- **Hit** if `random_range(1,255) > Stamina/2 + armour × 8 + 56`; otherwise "Missed!". Armour is the *readied* armour's index.
- After a successful hit, `8853` consumes `random_range(1,255)` even for monsters without a special.
  **Damage = level + type²**; if greater than 255, `8879` rolls `random_range(type+1,255)` before specials.
- **Special attacks, which replace the damage:**
  - Gelatinous cube (9) with armour readied: "Armor destroyed!", one of that armour is lost and nothing is readied.
  - Gremlin (16): "A gremlin stole some food!", food halved.
  - Mind whipper (21), if the special roll is below 128: "Mental attack!", Intelligence = Intelligence/2 + 5.
- **Thief (2)** steals your first un-readied weapon ("Thief stole a …") *and* still does damage.
- No attack draw if you stand in a force field, or if the monster is in a door and you stand in a door, wall
  or secret door (`873d`).

## Your attacks: `dungeon_attack` (`0c52`) → `attack_dungeon_cell` (`0953`)

- `10c2` rejects zero weapon range at `DS:26de`; dungeon weapons fire along current facing. `0baa` finds the first
  monster along that range, stopping at a wall, secret door, field or door (a monster on a door can be targeted).
  No target means no damage or hit draw for A.
- **Damage = `random_range(2, Strength + weapon × 8)`** (`0ca8`), using the readied weapon ID, **before**
  `09c6` rolls `random_range(1,100)` against Agility + 50. The hit draw is used even if terrain prevents the hit:
  wall/secret door/field under the player always blocks, and from a door only open or ladder cells can be hit.
- `0a35`/`0a44` print DS:01ac "Hit! " first unless the damage is 10,000 (Kill spell). If damage < monster HP: "Hit! n damage!". Otherwise it is killed, printed as "Hit! <name> killed!" (" destroyed!" for the Kill spell, no prefix):
  1. `0aa7` calls `08ee` with the raw monster type, **before** any reward. `08ee` probes its type table at
     `CS:090b` and uses `5085` for a matching campaign notification (see [quests](OUT.EXE.md#the-eight-quests)).
     The port exposes this point as `OutSession.DungeonMonsterKilled`; the #14 consumer updates the quest
     before the rewards below.
  2. Draw coins `random_range(2, level × 3 + 10 + type)` (`0ad9`); `0761` adds that amount, capped at 9,999.
  3. Clear the type flag and cell type/HP, then at `0b45` roll XP `random_range(2, level² + 10)`.
     Cap displayed XP at 9,999 (`bd65`); add twice the **roll**, not twice the clamped XP delta, to `[ad54]`.
  4. Try a replacement spawn.
- Row 24 after a kill (#141): `0953` prints `Hit! `, the name and ` killed!` (`ac0a`, a finished row), `Thou dost find: ` (`a043`) and
  `0761` (`0af4`). A gain above 0 finishes its own rows, so `bd65`'s `9fd6(1,0x18)` only parks the cursor on a blank row. A gain capped
  to 0 prints nothing, so the prefix stays on row 24 and the cursor returns to column 1. The next prints are the monsters
  (`8ceb` → `8ac9`, each message by `ac0a`) and then `draw_dungeon_view` (`414a`, called from the main loop at `907f`) with `3ba5`, `3bf5` and
  `3c13` naming what it draws (far to near, then the chest or coffin underfoot at `451a` in `414a`). The first print lands at column 1 over the
  prefix and every later one is a row of its own, so `Chest` over `Thou ` gives `Chestdost find: `. This is faithful, not a
  bug; `OutSession.AfterCommand` overlays the first new line the same way (`OutSessionTests/NavigateDungeonTests`).
- `b4ed` cannot finish an equal-bound damage roll when its masked draw is nonzero (weapon upper bound 2
  or missile Intelligence 1). The port returns `StalledRoll` without post-command actors or a completed turn,
  retaining the draw (and any spell charge already consumed); it does not invent damage.

## Ladders, coffins, secret doors and spells

- **K)limb** (`cmd_klimb`) needs you on a ladder **facing north or south**. Otherwise you get "Thou must face the ladder!".
  `climb_down` (`57df`) and `climb_up` (`56f7`) change the level and regenerate it, so the level you left is gone.
  Going back gives the same walls but new monsters and items.
- **Leaving**: climbing up from level 1 adds the trip's HP bonus to your hit points (capped so HP ≤ 9,999),
  "Thou dost gain n hit points", and returns you to the overworld.
- **Coffins** (O)pen, `59d7`): requires item 5 underfoot. If `random_range(1,255) < 104` and the cell ahead
  contains no monster and is neither a wall nor a secret door, call `58f8` without clearing the coffin.
  `58f8` further requires open/ladder terrain, so a door or field can give neither monster nor coins.
  Its type draw allows the last candidate even after 50 occupied rolls. Otherwise, `5afb` clears the item and
  draws `random_range(3, level² + 9)` coins.
- **Chests** (U)nlock, `7cf2` → `7b63`): first draw `random_range(1,75)` even without a chest.
  For item 4 underfoot, Agility below the roll and class other than Thief (3) takes level damage and leaves
  the chest in place. Otherwise clear it and draw `random_range(3, level² + 9)` coins (`7c1e`).
- **Secret doors**: I)nform and search (`dungeon_search`, `55b1`) turns a secret door straight ahead into a door. It doesn't
  work from a door cell.
- **Spells**: `19ff` consumes one owned instance of the readied spell before testing its effect;
  zero stock does not cast. `13a8` dispatches the effect:

| # | Spell | In a dungeon |
|---|---|---|
| 0 | Prayer | No charge; `1769` rolls `random_range(1,10)`, mapping 4 to 5 |
| 1 / 2 | Open / Unlock | Clear matching item underfoot and roll treasure via `1351`; no ambush/trap roll |
| 3 | Magic Missile | `0baa` range 5; `12f2` rolls `random_range(1, Intelligence)`, then weapon IDs 8, 9, 10/11 multiply by 3/2 (truncated), 2, 3 respectively. `0953` still rolls to hit at chance 101 and applies terrain restrictions |
| 4 | Steal | No dungeon effect |
| 5 / 6 | Ladder Down / Up | Turns your cell into a ladder ("Ladder created!"). Not on a cell where x and y are both even, not on a force field, and no Ladder Down on level 10 |
| 7 | Blink | Roll x/y with `random_range(1,9)` until the cell is free, passable and different from the current one; keep facing |
| 8 / 9 | Create / Destroy | Create needs open terrain with no item or monster immediately ahead; Destroy changes a field immediately ahead to open |
| 10 | Kill | Attack an adjacent monster ahead via `0953` with chance 101 and damage 10,000; terrain can still block |

## What isn't saved

**Q)uit only works outdoors** ("Quit - only allowed outdoors!"). Dungeon state lives only in memory: the grid, your
cell, level and facing, and the HP bonus. Leave the dungeon and it's gone. Re-entering regenerates level 1: same walls,
new contents.

**Food isn't used up underground.** `consume_food` returns straight away unless the location is the overworld. Food only
drops underground when a Gremlin steals it.

## Original behaviours to decide on for your modes

| Behaviour | Original | Evidence |
|---|---|---|
| Turning costs a turn | Yes: monsters step or attack | post-command `9054` runs for every command |
| Idle costs a turn | Yes, after 1,500 polls | main loop |
| Monster HP follows the monster | **No**: moved monsters die in one hit | `dungeon_monster_step` |
| Monster pathfinding | None: x first, then y | `dungeon_monsters_act` |
| Layout | Same for a character + dungeon + level | `seed_dungeon_layout` |
| Contents | New every visit | `clock_seed` reseed |
| Food underground | Not consumed | `consume_food` |
| Dungeon map | None; the only position info is the compass and level | `draw_dungeon_view` |

## Open questions

- Adapter-specific on-screen comparison of the port's [traced wall and door geometry](#navigation-port-12)
  and monster rendering against real DOS frames.
