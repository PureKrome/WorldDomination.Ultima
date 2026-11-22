# Reverse-engineering roadmap

What's left to work out, with the leads already found. Tick items off as they're documented.
Status of what's done: [game-files.md](game-files.md).

## OUT.EXE (main game)

### 1. Overworld monsters: movement and attacks
- [ ] `monsters_act` → overworld branch **`FUN_1000_8600`**. How monsters move toward the player, when they attack.
- [ ] Find the attack/damage code: strings `" attacks!"` (`DS:16e0`), `"Attacked by "` (`DS:16f0`), `"Armor destroyed!"` (`DS:16fd`).
- [ ] Ranged attackers: Pirate ship, Hidden archer, Evil ranger, Wandering warlock?
- Where to look: object table `DS:3b2c` (16-byte entries, see [formats.md](formats.md)), active monster count `[8b90]`.

### 2. Combat: the player attacking
- [ ] `cmd_attack` (`10c2`) → **`FUN_1000_1072(dir, 7)`** for outdoors/towns, **`FUN_1000_0c52`** for dungeons. Is 7 the range?
- [ ] Hit chance and damage formulas: which stats (Strength? Agility?) and weapon values.
- [ ] Weapon tables: `DS:26de` (can-attack flag per weapon), `DS:2804` (names). Find damage/range tables near them.
- [ ] Strings: `"Hit the "`, `"Missed the "`, `"Killed the "`, `" damage"`, `"Thou dost find: "`, `" copper!"`, `" silver!"`. Loot and experience rewards.
- [ ] `cmd_fire` (`53da`): ship cannons / aircar lasers (`"cannons: "`, `"lasers: "`).

### 3. Entering locations: `cmd_enter` (`52ab`)
- [x] [Coordinate lookup and name pointer table](exe/OUT.EXE.md#location-type-8b9a).
- [x] Layouts: castles use `(location − 1) % 2` (layouts 0–1), towns `(location − 1) % 8 + 2` (2–9). Type 1 = town, 2 = castle.
- [x] Stealing, guards, the jester, the key, the jail and the princess: [exe/OUT.EXE.md](exe/OUT.EXE.md).
- [x] [Interior movement, viewport and initial NPC placement](exe/OUT.EXE.md#town-and-castle-navigation-port-10).
- [ ] Remaining town tile/marker meanings and shop types: shop name tables `DS:0553`…
- [ ] Landmarks (pillars, signposts, grave, tower): the messages and stat/quest effects (`"Thou dost gain "`, the Latin signs).

### 4. Dungeons: done, see [exe/OUT-dungeons.md](exe/OUT-dungeons.md)
- [x] Generator `generate_dungeon_level` (`4761`): fixed layout from (entrance, level, record seed), contents from the clock.
- [x] Cell format, movement and turning, monster AI, attacks, ladders, coffins, secret doors, spells, leaving.
- [x] RNG `random_range` reproduced exactly (returns `lo` only 1 time in 1,024).
- [ ] Chests and traps: `cmd_open` chest path / `FUN_7b63`.
- [ ] Pixel-exact wireframe: line coordinates in `draw_left_side`, `draw_right_side`, `3b25`, `3b65`, ladder sprites.
- [ ] `FUN_0761` (coin rewards) and `FUN_08ee` (called on every kill: quest tracking?).

### 5. Other OUT.EXE pieces
- [ ] `draw_world` (`FUN_c3ca`?) and the status area (hits, food, experience, coin display).
- [x] `cmd_quit` (`5b54`): [outdoors-only save and return to the loop](exe/OUT.EXE.md#saving-cmd_quit-10005b54).
- [x] `cmd_transact` (`7b17`) in castles: kings, quests, gems ([exe/OUT.EXE.md](exe/OUT.EXE.md#castles-king-quests)).
- [ ] Shops: `transact_shop` (`7377`), prices, what each town sells (the `[8b94]` water/grass/woods counts).
- [ ] `cmd_cast` (`19ff`), `cmd_ready` (`bc20`), `cmd_ztats` (`bfe6`): spells, equipment, the stats screen.
- [x] Sound: `cmd_noise` and the ten PC-speaker routines (bit-banged port 61h) — [exe/OUT.EXE.md](exe/OUT.EXE.md#sound-play_sound-10000476-and-cmd_noise-100058bd). Wired: overworld and dungeon blocked moves, foot steps, unknown keys. Other `play_sound` call sites follow with their commands.
- [ ] `you_died` (`FUN_c47c`?): resurrection (`"Attempting resurrection!"`).

## Other programs

- [x] **GEN.EXE**: main menu, Continue roster, selection and OUT handoff. See [GEN notes](exe/GEN.EXE.md).
- [ ] **GEN.EXE**: finish mapping the character creation rules and verify the save initializer byte-for-byte before implementing writes.
- [ ] **SPACE.EXE**: space flight, docking, combat, `*Space.Bin` / `*Fight.Bin` formats.
- [ ] **MONDAIN.EXE**: the final encounter, `NIF.BIN` and `*Mond.Bin` formats.

## Tooling ideas

- [x] Save-file viewer/editor: [tools/U1Save.cs](../tools/U1Save.cs) (`show`, `diff`, `watch`, `set`).
- [ ] Use `U1Save watch` while playing to pin down the last unknown record bytes: `0xb0`/`0xb2`, object `+10..+15`.
- [ ] Object table "terrain" field: why some monsters hold a value other than their home terrain (`FUN_8600`?).
- [ ] Data-label support in the names files (`data:` prefix), so globals like `[8b9a]` get names in the decompiled output.
