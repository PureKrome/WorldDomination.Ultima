# State inventory

Every piece of state the original keeps: where it lives, how long it lasts, and what changes it.
It's raw material for deciding what belongs to a player, to a place, or to the whole world.

Addresses are OUT.EXE's `DS:` unless noted. "?" = seen in the code but not yet understood.

## Lifetimes

```mermaid
flowchart LR
    F["<b>Static</b><br/>game files<br/>loaded at start, read-only"]
    S["<b>Save</b><br/>820-byte player record<br/>PLAYERn.U1 / inuse.u1"]
    P["<b>Process</b><br/>OUT globals<br/>lost on exec or quit"]
    Z["<b>Zone</b><br/>town / dungeon data<br/>rebuilt on every entry"]
    A["<b>Arguments</b><br/>argv between EXEs"]
    F --> P
    S <-->|load / save| P
    P --> Z
    A --> P
```

| Lifetime | Survives quitting | Survives an EXE hand-off | Survives leaving a town/dungeon |
|---|---|---|---|
| Static (files) | yes | yes (reloaded) | yes |
| **Save** (player record) | yes | **yes**: it *is* the hand-off (`inuse.u1`) | yes |
| Process (OUT globals) | no | no | yes |
| **Zone** (town/dungeon) | no | no | **no** |
| Arguments | no | one hop | n/a |

The original only saves outdoors (Q)uit refuses elsewhere), so **zone state never needs saving**.

## 1. Arguments and hand-offs

| From → to | argv | File | Details |
|---|---|---|---|
| ULTIMA → GEN | `argv[1]` passed on (`C` forces CGA) | | [program-flow.md](program-flow.md) |
| GEN → OUT | video `C`/`E`/`T`, slot `1`–`4` | `PLAYERn.U1` | |
| OUT → SPACE / MONDAIN | video, slot | `inuse.u1` written first | `exec_with_player` copies `[8ba6]` and `[8ba8]` into the record |
| SPACE / MONDAIN → OUT | video, slot, `S` / `M` | `inuse.u1` | `load_player` reads `inuse.u1` when a third argument is present |

The only things that cross a program boundary are **the record and three short arguments**.

## 2. Static data

| File | Bytes | Loaded to (OUT) | Notes |
|---|---|---|---|
| `MAP.BIN` | 13,104 | `DS:3dac` | Overworld, 168 × 156 nibbles |
| `*TILES.BIN` | 3,328 / 6,656 | `DS:70dc` | 52 map tiles. **Tile 0 (water) is changed in memory** every overworld turn (`animate_water`) |
| `TCD.BIN` | 6,840 | `DS:8bae` | 10 town/castle layouts |
| `*TOWN.BIN` | 816 / 1,632 | `DS:a666` | 51 town tiles |
| Tables inside OUT.EXE | | `DS:` | Location coordinates `18c8`/`191c`; names; monster strength `3698`; spawn chances `16cc`; food rates `36f8`; dungeon block spots `3820`/`3840` |

Other programs: ULTIMA (`CASTLE.4`/`.16`), GEN (?), SPACE (`*SPACE.BIN`, `*FIGHT.BIN`), MONDAIN (`NIF.BIN`, `*MOND.BIN`).
See [game-files.md](game-files.md).

## 3. The save record (820 bytes at `DS:3a78`)

Full layout: [formats.md](formats.md#player-record-player1-4u1-inuseu1-820-bytes). Grouped here by what changes it:

| Group | Fields | Changed by |
|---|---|---|
| Identity | name, race, class, sex | GEN only |
| Stats | Str, Agi, Sta, Cha, Wis, Int | GEN; landmarks (`FUN_50c6`, "Thou dost gain"); Mind whipper (Int); shops/kings (?) |
| Vitals | HP, food | Combat; dungeon exit bonus; `consume_food` (overworld only); Gremlin; shops |
| Wealth | coins, experience | Kills; coffins and chests; shops |
| Equipment | readied weapon/spell/armour; owned armour, weapons, spells, vehicles; gems | R)eady; shops; Thief and Gelatinous cube; kings (gems) |
| Position | vehicle, overworld x/y | Moving; boarding; returning from SPACE/MONDAIN |
| World | **object table** (39 monsters and parked vehicles), object count | Overworld spawning and despawning, monster moves, combat, boarding and leaving vehicles |
| Progress | quests (8 castles), last landmark, enemy vessels | Kings, landmarks, SPACE |
| Time | turn counter (32-bit) | Every command, including "Pass" and turning |
| Randomness | **seed** | Set by GEN (code not yet mapped). OUT only reads it: at start-up and for every dungeon layout |
| Settings | sound flag | N)oise |

## 4. OUT process globals (overworld and general)

| Address | Meaning | Changed by |
|---|---|---|
| `[8b88]` `[8b8a]` `[8b8c]` | argv pointers: video, slot, return flag | `main` |
| `[8b8e]` | Overworld food step counter, initialized to 1 on load | `main`, `consume_food` |
| `[8b90]` | Active overworld monsters (spawning stops at 11) | spawn / despawn / kills |
| `[8b92]` | ? | `main`, `FUN_70cf` |
| `[8b94]` `[8b96]` `[8b98]` | Water / grass / woods tiles in the 3 × 3 around the location you entered | `cmd_enter`. Read by `FUN_6f58`/`FUN_70cf` (lead: shops selling boats only near water?) |
| `[8b9a]` | **Location type**: 0 overworld, 1 town, 2 castle, 3 dungeon | entering / leaving |
| `[8b9c]` | ? (previous location?) | `main`, `FUN_2a73` |
| `[8b9e]` | Princess freed (set by unlocking the right cell, cleared if she dies). Written but never read | `enter_castle`, `unlock_cell`, `town_attack` |
| `[8ba0]` | Holding the castle key (killed the jester) | `enter_castle` (0), `town_attack` (1) |
| `[8ba4]` | Items left in the king's storeroom allowance (set to 9 by a reward, G)et lowers it) | Castle entry (0), king reward (9), `castle_get_item` (−1) |
| `[8ba2]` | 1 in location 33, The Castle of Lord British: the king there takes no damage | `cmd_enter` |
| `[8ba6]` | Object count (copied to/from the record) | object helpers |
| `[8ba8]` | Turn counter, 32-bit (copied to/from the record) | after every command |
| `[267c]` | **RNG seed** for `random_range` | `set_random_seed`, `random_range` |
| `[17a4]` | Separate RNG state used to order the overworld chase axes | `91d4` |
| `[19d0]` | Video mode for drawing: 2 CGA, 4 Tandy, else EGA | start-up |
| `[3a70]`–`[3a76]` | Text colours | start-up |

## 5. Zone state

### Towns and castles (partly mapped)

Built on entry from a `TCD.BIN` layout (`FUN_4e63` towns, `FUN_4dbf` castles, which uses `random_range`).

| Address | Meaning |
|---|---|
| `[ad3e]` / `[ad40]` | Player X / Y in the town |
| `[ad42]` | Which `TCD.BIN` layout (0–9) |
| `[ad44]` | Redraw flag |
| `[ad46]` | **Guards alerted**: set when caught stealing or after attacking anyone; cleared on entry. See [OUT.EXE.md](exe/OUT.EXE.md#towns-and-castles-stealing-cmd_steal-10005db1) |
| `[ad48]` | Cleared on town entry, incremented and compared with Stamina / 4 in the tavern; see [listing addresses](exe/OUT.EXE.md#town-and-castle-navigation-port-10). |
| `[ad4a]` | Castle index 0–7 (location − 33) |
| `[ad4e]` | Which cell door the key fits: `0x3c` west or `0x3d` east (coin flip on entry) |
| `DS:acc6` | People: 15 × `{ tile, x, y, hp }`, copied from `DS:31dc` per layout |
| `[ad4c]` | Which castle/king (indexes the quest array at record `0x3a`) |

See [entry, layout selection and navigation](exe/OUT.EXE.md#town-and-castle-navigation-port-10)
and [the jester, jail and princess](exe/OUT.EXE.md#castles-the-jester-the-key-the-jail-and-the-princess).

### Dungeons (fully mapped)

| Address | Meaning |
|---|---|
| `[ad3e]` / `[ad40]` | Player cell (1–9). Same variables as in towns |
| `[ad50]` | Level 1–10 |
| `[ad52]` | Facing 1 W, 2 E, 3 N, 4 S |
| `[ad54]` | HP bonus earned this trip (2 × experience from kills), paid out on leaving |
| `DS:ad56` | 11 × 11 × 8-byte cells: type, monster, item, monster HP |
| `DS:b11e` | 5 "monster type in use" flags |

The **layout** is a pure function of (entrance x, entrance y, level, record seed). The **contents** come from the clock.
Details: [exe/OUT-dungeons.md](exe/OUT-dungeons.md).

## 6. Randomness

There's **one** generator (`random_range`, seed `[267c]`) for everything in OUT: combat, spawning, loot and dungeons.

| When | Seeded with |
|---|---|
| OUT start-up | `record.seed + clock_seed() % 999` |
| Dungeon level generated, part 1 (walls) | `entranceX·5 + entranceY·3 + level·17 + record.seed` |
| Dungeon level generated, part 2 (contents) | `clock_seed() + 0x6f1` |

`clock_seed` is the DOS time mixed into 12 bits. So apart from dungeon walls, nothing repeats between sessions.

## 7. What moves time forward

The world only moves **after a command** (or after the idle timeout "Pass", 1,500 key polls). The code at `9054`
then runs:

| Step | Overworld | Town/castle | Dungeon |
|---|---|---|---|
| Animate water | yes | | |
| Maybe spawn a monster (if < 11 active) | yes | | |
| Turn counter + 1 | yes | yes | yes |
| `monsters_act` | `FUN_8600` | `FUN_2a73` | `dungeon_monsters_act` |
| `consume_food` | yes | (returns at once) | (returns at once) |
| Redraw the 3D view | | | `draw_dungeon_view` |

Every command counts, including turning on the spot, failed moves and "Huh?" (unknown key).

## 8. How the original scopes each kind of state

Facts only: which owner the *original* gives each piece of state. The original has exactly one player, so
"the character" and "the world" are often the same thing in it.

| State | Lives in | Effectively scoped to | Depends on |
|---|---|---|---|
| Overworld terrain | `MAP.BIN` | Everyone (read-only) | |
| Town/castle layouts | `TCD.BIN` | Everyone (read-only). 40 places share 10 layouts | |
| Overworld monsters and parked vehicles | **The character's save** | The character | Spawning uses the player's **level** and **view**; despawning uses the player's **continent** |
| Town occupants | Zone memory | One visit | Rebuilt on entry |
| Dungeon walls | Generated | Character + dungeon + level | The character's **seed** |
| Dungeon monsters and items | Zone memory | One visit to one level | The clock |
| Turn counter, food clock | Save / process | The character | Every one of that player's commands |
| Quests, gems, landmark bonus | Save | The character | |
| RNG | Process | The process | One stream for everything |
