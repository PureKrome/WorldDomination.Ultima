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
- [ ] Outdoors/towns branch of `cmd_attack` (`10c2`) → `FUN_1000_1072(dir, 7)`. Is 7 the range? Dungeon branch `0c52` is traced below.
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
- [x] Provisional [#14 campaign paths](exe/OUT.EXE.md#provisional-campaign-port-14): landmark gains,
  castle quests and gems, jail rescue, and the OUT time-machine checks. Native acceptance is still open.

### 4. Dungeons: provisional, see [exe/OUT-dungeons.md](exe/OUT-dungeons.md#provisional-combat-port-13)
- [x] Generator `generate_dungeon_level` (`4761`): fixed layout from (entrance, level, record seed), contents from the clock.
- [x] Cell format, movement and turning, monster AI, attacks, ladders, coffins, secret doors, spells, leaving.
- [x] RNG `random_range` reproduced exactly (returns `lo` only 1 time in 1,024).
- [x] Chests and traps: `cmd_unlock` (`7cf2`) rolls for the trap and calls `7b63`; `cmd_open` (`59d7`) handles coffins.
- [x] Rewards: `0761` credits capped coins; `0953` rolls kill rewards and accumulates a trip HP bonus paid on exit (`56f7`).
- [x] Kill notification: `0953` calls `08ee` before rewards. #14 consumes the raw monster type from #13.
- [ ] Controlled DOS runtime comparison for combat, loot, spells and RNG continuation on exit; host input
  and adapter-specific visual parity, including wireframe, sprites and ladder strokes.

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

## Host

- [x] **Launcher** (#22, #159): [first version and options menu](enhancements.md#launcher-finding-games), including "Skip this menu" and the Options action. Open: banner, Linux and macOS detection.
- [x] **MonoGame host** (#155): `UltimaGame` replaces the WinForms window (MonoGame DesktopGL, SDL message boxes, `DynamicSoundEffectInstance` audio). Linux, macOS (arm64, x64) and Windows single-file publishes (#157, `publish_game.ps1`, unsigned on Linux and ad-hoc signed on macOS). Open: manual Windows, Linux and macOS smoke.
- [x] **In-game overlay** (#161): the `~` options overlay with pause and auto-save, see [enhancements.md](enhancements.md#overlay-key). The video adapter applies on the next start.
- [x] **Display and audio live options** (#162): window size, full screen, fit or whole-number scaling, 4:3 or square pixels, volume and mute, descriptor-driven and applied live; see [enhancements.md](enhancements.md#3-higher-resolution). Open: manual check on Windows, Linux and macOS.
- [x] **In-game overlay** (#161): the `~` options overlay with pause and auto-save, see [enhancements.md](enhancements.md#overlay-key). The video adapter applies on the next start; the display and audio options (#162) register live handlers later.
- [x] **Save slot details** (#163): the "Save slots" page of the overlay (Tab from the options), a read-only decoding of each slot with level, see [enhancements.md](enhancements.md#5-save-slot-details).
- [x] **Dungeon map and quest log** (#164): two overlay pages (Tab) behind the `dungeonMap` and `questLog` settings (off by default). The map is recorded in the slot sidecar from every drawn dungeon view whatever the setting; the quest log uses only ported game strings. See [enhancements.md](enhancements.md#6-dungeon-map) and [8](enhancements.md#8-quest-log). Open: manual check.
- [x] **Character editing** (#165, U1-18): the overlay "Edit character" page (in memory, written on the next OUT `Q`) and the launcher "Edit character..." action, sharing one bounded apply function; see [enhancements.md](enhancements.md#launcher-finding-games) and [formats.md](formats.md#editable-fields-and-their-bounds-port-only).

## Tooling ideas

- [x] Save-file viewer/editor: [tools/U1Save.cs](../tools/U1Save.cs) (`show`, `diff`, `watch`, `set`).
- [ ] Use `U1Save watch` while playing to pin down the last unknown record bytes: `0xb0`/`0xb2`, object `+10..+15`.
- [ ] Object table "terrain" field: why some monsters hold a value other than their home terrain (`FUN_8600`?).
- [ ] Data-label support in the names files (`data:` prefix), so globals like `[8b9a]` get names in the decompiled output.
