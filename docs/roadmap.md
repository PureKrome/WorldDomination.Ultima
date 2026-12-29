# Roadmap

What's left to do for each game, with the leads already found. Tick items off as they're documented or ported.
Status of the original files: [game-files.md](game-files.md).

| Game | Status |
|---|---|
| [Ultima I](#ultima-i) | Playable, in progress |
| [Ultima I Multiplayer](#ultima-i-multiplayer) | Planned, separate codebase |
| [Ultima II](#ultima-ii) | Playable from source, in progress |
| [Ultima III](#ultima-iii) | Not started |
| [Ultima IV](#ultima-iv) | Not started |

## Shared

Pieces that serve every game.

- [x] **Launcher** (#22, #159): [first version and options menu](enhancements.md#launcher-finding-games), including "Skip this menu", the Options action and the rotating game banner. Open: Linux and macOS detection.

## Ultima I

### OUT.EXE (main game)

#### 1. Overworld monsters: movement and attacks
- [x] `monsters_act` → overworld branch **`FUN_1000_8600`**: [how monsters move toward the player and when they attack](exe/OUT.EXE.md#monster-turns-8600) (ledger: `8600`, `monsters_act` ported).
- [x] Attack/damage code: `" attacks!"`, `" Hit!"`, `" damage"` and `"Missed!"` lines and sounds, see [monster turns](exe/OUT.EXE.md#monster-turns-8600) (`81fc`, ledger: ported).
- [x] Ranged attackers: reach 3 for tiles 23, 25, 31 and 47 (Pirate ship, Hidden archer, Wandering warlock), 1 for the rest, see [monster turns](exe/OUT.EXE.md#monster-turns-8600).
- Where to look: object table `DS:3b2c` (16-byte entries, see [formats.md](formats.md)), active monster count `[8b90]`.

#### 2. Combat: the player attacking
- [x] Outdoors/towns branch of `cmd_attack` (`10c2`) → `1072(dir, 7)`: 7 is the sound id, the range is the weapon's `DS:26de` entry, see [Attacking](exe/OUT.EXE.md#attacking-cmd_attack-100010c2). The dungeon branch `0c52` is traced in [OUT-dungeons.md](exe/OUT-dungeons.md#your-attacks-dungeon_attack-0c52--attack_dungeon_cell-0953).
- [x] Hit chance and damage formulas: damage `random(2, strength + 8·weapon)`, hit `random(1,100) <= agility + 50`, see [Attacking](exe/OUT.EXE.md#attacking-cmd_attack-100010c2).
- [x] Weapon tables `DS:26de` (range) and `DS:2804` (names): [Attacking](exe/OUT.EXE.md#attacking-cmd_attack-100010c2).
- [x] Strings and rewards: `"Hit the "`, `"Killed the "`, `" damage"`, coins `10 + random(1, 4·factor)` and XP `random(2, 5·factor)` capped at 9,999 ([Attacking](exe/OUT.EXE.md#attacking-cmd_attack-100010c2), [capped coins](exe/OUT.EXE.md#attacking-cmd_attack-100010c2)).
- [x] `cmd_fire` (`53da`): ship cannons and aircar lasers, [Firing](exe/OUT.EXE.md#firing-cmd_fire-100053da).

#### 3. Entering locations: `cmd_enter` (`52ab`)
- [x] [Coordinate lookup and name pointer table](exe/OUT.EXE.md#location-type-8b9a).
- [x] Layouts: castles use `(location − 1) % 2` (layouts 0–1), towns `(location − 1) % 8 + 2` (2–9). Type 1 = town, 2 = castle.
- [x] Stealing, guards, the jester, the key, the jail and the princess: [exe/OUT.EXE.md](exe/OUT.EXE.md).
- [x] [Interior movement, viewport and initial NPC placement](exe/OUT.EXE.md#town-and-castle-navigation-port-10).
- [ ] Remaining town tile/marker meanings (still listed under [Next to map](exe/OUT.EXE.md#next-to-map)). The shop counters and what each sells are [documented](exe/OUT.EXE.md#town-supplies-ready-and-transport--provisional-11), and T)ransact is ported in the [ledger](port-ledger/OUT.EXE.csv) (`7377`).
- [x] Provisional [#14 campaign paths](exe/OUT.EXE.md#provisional-campaign-port-14): landmark gains,
  castle quests and gems, jail rescue, and the OUT time-machine checks. Accepted: the owner's DOS comparison
  (#134) and full runs to victory ([M1 acceptance results](campaign-smoke-checklist.md#m1-acceptance-results-19)).

#### 4. Dungeons: provisional, see [exe/OUT-dungeons.md](exe/OUT-dungeons.md#provisional-combat-port-13)
- [x] Generator `generate_dungeon_level` (`4761`): fixed layout from (entrance, level, record seed), contents from the clock.
- [x] Cell format, movement and turning, monster AI, attacks, ladders, coffins, secret doors, spells, leaving.
- [x] RNG `random_range` reproduced exactly (returns `lo` only 1 time in 1,024).
- [x] Chests and traps: `cmd_unlock` (`7cf2`) rolls for the trap and calls `7b63`; `cmd_open` (`59d7`) handles coffins.
- [x] Rewards: `0761` credits capped coins; `0953` rolls kill rewards and accumulates a trip HP bonus paid on exit (`56f7`).
- [x] Kill notification: `0953` calls `08ee` before rewards. #14 consumes the raw monster type from #13.
- [x] Controlled DOS runtime comparison (#134) for combat, loot, spells and RNG continuation on exit; host input
  and adapter-specific visual parity, including wireframe, sprites and ladder strokes. Done by the owner
  (2026-11-27): every check matches DOS. See [verification and limits](exe/OUT.EXE.md#verification-and-limits-9).

#### 5. Other OUT.EXE pieces
- [x] `draw_world` (`c3ca`) and the status area (`bc8f`, `bcfa`, `bd65`, `bdb0`: hits, food, experience, coins): ported per the [ledger](port-ledger/OUT.EXE.csv); see [rendering](exe/OUT.EXE.md#rendering) and the [message area](exe/OUT.EXE.md#verification-and-limits-9). The colour-slot override `[8bac]` (`b2ae`) stays `partial`.
- [x] `cmd_quit` (`5b54`): [outdoors-only save and return to the loop](exe/OUT.EXE.md#saving-cmd_quit-10005b54).
- [x] `cmd_transact` (`7b17`) in castles: kings, quests, gems ([exe/OUT.EXE.md](exe/OUT.EXE.md#castles-king-quests)).
- [x] Shops: `transact_shop` (`7377`), prices, stock and transport counts: [Town supplies, Ready and transport](exe/OUT.EXE.md#town-supplies-ready-and-transport--provisional-11).
- [x] `cmd_cast` (`19ff`): [Casting outside dungeons](exe/OUT.EXE.md#casting-outside-dungeons-cmd_cast-100019ff). `cmd_ready` (`bc20`) and `cmd_ztats` (`bfe6`): [Ready and Z)tats](exe/OUT.EXE.md#town-supplies-ready-and-transport--provisional-11).
- [x] Sound: `cmd_noise` and the ten PC-speaker routines (bit-banged port 61h) — [exe/OUT.EXE.md](exe/OUT.EXE.md#sound-play_sound-10000476-and-cmd_noise-100058bd). All eight sounds are requested at their DOS call sites (ledger: `play_sound` ported).
- [x] `you_died` (`c47c`, `8c20`): [death and recovery](exe/OUT.EXE.md#death-and-recovery-c47c-8c20), including `"Attempting resurrection!"`.

### Other programs

- [x] **GEN.EXE**: main menu, Continue roster, selection and OUT handoff. See [GEN notes](exe/GEN.EXE.md).
- [x] **GEN.EXE**: character creation rules and the save initializer, verified against two disposable DOS runs (820-byte records differing only in the seed): [Creation and replacement](exe/GEN.EXE.md#creation-and-replacement). Open: F1-F10 and control keys in `413c` (ledger `partial`).
- [x] **SPACE.EXE**: flight, docking, combat, sound, hyperjump and Z)tats: [SPACE.EXE.md](exe/SPACE.EXE.md#playable-center-sector-flight-16). The Windows smoke passed in the owner's full runs ([results](campaign-smoke-checklist.md#m1-acceptance-results-19)). Open: the DOS trace in [remaining acceptance](exe/SPACE.EXE.md#remaining-acceptance).
- [x] **MONDAIN.EXE**: the final encounter, ending, loss handoff, `NIF.BIN` and `*Mond.Bin` loading: [port status](exe/MONDAIN.EXE.md#port-status-and-remaining-parity-gaps). The Windows smoke passed: the owner's full runs reach the victory screen ([results](campaign-smoke-checklist.md#m1-acceptance-results-19)). Open: no DOS runtime comparison yet.

### Host

- [x] **MonoGame host** (#155): `UltimaGame` replaces the WinForms window (MonoGame DesktopGL, SDL message boxes, `DynamicSoundEffectInstance` audio). Linux, macOS (arm64, x64) and Windows single-file publishes (#157, `publish_game.ps1`, unsigned on Linux and ad-hoc signed on macOS). The owner checked manually published Windows and Linux builds (2026-12). Open: manual macOS smoke.
- [x] **In-game overlay** (#161): the `~` options overlay with pause and auto-save, see [enhancements.md](enhancements.md#overlay-key). The video adapter applies on the next start.
- [x] **Display and audio live options** (#162): window size, full screen, fit or whole-number scaling, 4:3 or square pixels, volume and mute, descriptor-driven and applied live; see [enhancements.md](enhancements.md#3-higher-resolution). Open: manual check on Windows, Linux and macOS.
- [x] **Save slot details** (#163): the "Save slots" page of the overlay (Tab from the options), a read-only decoding of each slot with level, see [enhancements.md](enhancements.md#5-save-slot-details).
- [x] **Dungeon map and quest log** (#164): two overlay pages (Tab) behind the `dungeonMap` and `questLog` settings (off by default). The map is recorded in the slot sidecar from every drawn dungeon view whatever the setting; the quest log uses only ported game strings. See [enhancements.md](enhancements.md#6-dungeon-map) and [8](enhancements.md#8-quest-log). Since #186 they show only in the side panel; the overlay pages are gone ([auto-decision](auto-decisions.md#186-map-and-quest-log-only-in-the-side-panel-owner-request-2026-11-27)). Open: manual check.
- [x] **Side panel and map reveals** (#177, #178): the map (in a dungeon) and quest log live beside the frame, F11/F12 to hide or show each; the `mapReveals` option shows unfound secret doors and monsters on explored cells as letters, with a legend. See [enhancements.md](enhancements.md#6-dungeon-map) and the [auto-decisions](auto-decisions.md#side-panel-beside-the-game-frame-owner-request-2026-11-26). Open: manual check.
- [x] **Free turning** (#179): the opt-in `freeTurning` option; turning in a dungeon still counts as a turn but the monsters neither move nor attack after it. See [enhancements.md](enhancements.md) and the [auto-decision](auto-decisions.md#free-turning-owner-request-2026-11-26). Open: manual check.
- [x] **Force fields on the map and keep level changes** (#187): the map shows force fields and follows the level the game generates again; the opt-in `keepLevelChanges` option keeps destroyed fields and found secret doors between ladders for one dungeon visit. See the [auto-decision](auto-decisions.md#187-force-fields-on-the-map-and-keep-level-changes-owner-request-2026-11-27). Open: manual check.
- [x] **Turn count and coordinates** (#185): the opt-in `turnCount` and `coordinates` options add the turn counter and the overworld x/y to the side panel. See [enhancements.md](enhancements.md) and the [auto-decision](auto-decisions.md#turn-count-and-coordinates-owner-request-2026-11-27). Open: manual check.
- [x] **Character editing** (#165, U1-18): the overlay "Edit character" page (in memory, written on the next OUT `Q`) and the launcher "Edit character..." action, sharing one bounded apply function; see [enhancements.md](enhancements.md#launcher-finding-games) and [formats.md](formats.md#editable-fields-and-their-bounds-port-only).

### Release

- [x] **M1 acceptance** (#19): full runs to victory, save and Continue, CGA, EGA and Tandy handoffs, and folder
  inventories, see [M1 acceptance results](campaign-smoke-checklist.md#m1-acceptance-results-19).
- [ ] **First release `v0.1.0`** (#19, #6): run the Release workflow, then push the tag; the workflow creates the
  GitHub Release from [the notes](release-notes/v0.1.0.md). It waits for the Actions artifact quota to reset on
  2027-01-01.

### Tooling ideas

- [x] Save-file viewer/editor: [tools/U1Save.cs](../tools/U1Save.cs) (`show`, `diff`, `watch`, `set`).
- [x] Record `0xb0`/`0xb2` are the shuttle fuel and shields carried between trips: [formats.md](formats.md#player-record-player1-4u1-inuseu1-820-bytes), [SPACE.EXE.md](exe/SPACE.EXE.md#return-to-out).
- [ ] Use `U1Save watch` while playing to pin down the last unknown record bytes: object `+10..+15` (still unknown, 0 in the sample save).
- [ ] Object table "terrain" field: why some monsters hold a value other than their home terrain (`FUN_8600`?). Open; the [Monster turns](exe/OUT.EXE.md#monster-turns-8600) note says movement writes actual map terrain at `8479`, but the saved-value mismatch is not explained.
- [ ] Data-label support in the names files (`data:` prefix), so globals like `[8b9a]` get names in the decompiled output.

## Ultima I Multiplayer

Planned as a separate codebase built from this port; see [enhancements.md](enhancements.md#9-multiplayer).

## Ultima II

Discovery done (2026-12-18). The game is playable from source on the [Ultima II host](u2-host.md); what is left is under U2-E to U2-H. Questions still waiting for the owner are in [open questions](#ultima-ii-open-questions).

### What the install is

Steam folder `Ultima II`: one program, `ULTIMAII.EXE` (37,344 bytes), plus data files and no `.BIN` files. Unlike U1's five EXEs
(compiled C with a shared runtime), U2 is a **flat COM-style image** (about 36 KB, one 64 KB segment) wrapped in an MZ header. Its
entry stub at `18ac:0000` sets `SS=DS+0x10` and `RETF`s to `(DS+0x10):0x100`, so the real start is `1000:0100`
([symbols](symbols/ULTIMAII.EXE.csv)). Seeded this way, Ghidra finds 103 functions; with the 26 command handlers, the slice names and the inline-string fix below, 602 (335 of them small `blk_` code blocks: 334 after inline texts plus the hand-named `blk_speed_calibration`).

Observations from the first export (not yet documented under `docs/exe/`):

- The code looks **hand-written assembly** (jump tables such as the one at `CS:0x730` indexed by letter `A`-`Z`, a shared "invalid move" tail
  at `4fdf`, no C runtime, no stack-frame prologues). It is probably a mechanical translation of the Apple II 6502 code. Expect
  harder reading than U1 and a much higher share of "partial" ledger rows.
- It makes almost no DOS calls (4 x `INT 21h`, 7 x `INT 10h`, 4 x `INT 16h`), so it draws and times things itself. Sound and graphics
  will be direct hardware work, as in U1's PC-speaker routines.
- Data files in the install (names only, all user-supplied): `PIC*` (16 KB each: `OUT`, `TWN`, `DNG`, `SPA`, `MIN`, `DRA`: picture banks),
  `MAPX##`/`MAPG##` (4,224 / 4,096 bytes: maps per time era `X`/`G` and location), `MONX##`/`MONG##` and `MONSTERS` (monster
  placement and table), `TLKX##`/`TLKG##` (conversation clue text), and `PLAYER` (384 bytes: the save record, a single slot).
- Text such as the intro, pub rumours and shop lines lives inside the EXE and is ported into source ([U1-16](decisions.md)).

### Proposed milestones (modelled on U1)

Each is one or more issues landed under the [workflow](workflow.md); the first must finish before the rest are sized.

1. [x] **U2-A Evidence base** (#190; four slices integrated: [commands](exe/ULTIMAII-commands.md), [state and `PLAYER`](exe/ULTIMAII-state.md), [data segment](exe/ULTIMAII-data.md), [boot, demo, creation, sound](exe/ULTIMAII-boot.md); overview in [ULTIMAII.EXE.md](exe/ULTIMAII.EXE.md), [ledger](port-ledger/ULTIMAII.EXE.csv) with 602 functions; what is not yet compared or confirmed is tracked in the ledger and the notes): name the functions, document `ULTIMAII.EXE` in `docs/exe/`, start the port ledger and
   [formats.md](formats.md) entries for `PLAYER`, `MAP*`, `MON*`, `TLK*` and `PIC*`; add `tools/` helpers. Output: a sized plan.
2. [x] **U2-B Project and launcher**: `WorldDomination.Ultima.Two` with the same Domain/Application/tests layout, game-file check
   (`--check`), `GameCatalog` entry in the launcher, per-game settings folder (`ultima2/`).
3. [x] **U2-C Intro, menu and character creation** (`D`emo, `P`lay, `C`reate; #192): the Domain port is done (`BootSession`, `CharacterGeneration`, `TextScreen`, `GameSpeed`; [where](exe/ULTIMAII-boot.md#where-it-is-ported)), host independent and tested without assets. Decided by the owner (2026-12-19, [U2-01](decisions/u2.md)): original bugs are faithful by default with one switch each, crash and hang bugs are always fixed, and wait rounds are calibrated to DOSBox `cycles=500`. The window that draws it and loads the `PIC*` pictures came with U2-I.
4. [x] **U2-D Overworld, towns and castles** across the time eras: map and monster loading, movement, shops, pubs, clues. #193: the world core is ported (file naming and loading, the view cells, step rules, the era gate, entering and leaving sub-maps; see [exe/ULTIMAII-overworld.md](exe/ULTIMAII-overworld.md)); talk, shops, pubs and clues are ported in U2-D2 (#212, [exe/ULTIMAII-talk.md](exe/ULTIMAII-talk.md)); the world screen came with U2-I; the overworld idle loop and tile animation are ported (#228, [exe/ULTIMAII-idle.md](exe/ULTIMAII-idle.md)) and run in the host. The "Time Lords" in the early issue text had no evidence and were closed by the owner on 2026-12-21 ([exe/ULTIMAII-talk.md](exe/ULTIMAII-talk.md#the-time-lords)).
   - [x] **U2-D2 Talk, shops, pubs and clues** (#212, merged in #214): see [exe/ULTIMAII-talk.md](exe/ULTIMAII-talk.md).
5. [ ] **U2-E Combat, spells, dungeons and towers** (#194): **ported and on the keys; the flashes and the hit disc are drawn (U2-G12).** The monster turn (movement, specials, strikes, spawn, damage) and the player's attack on the world map and in villages, towns and castles are ported ([exe/ULTIMAII-combat.md](exe/ULTIMAII-combat.md)); M)agic, C)ast outside the dungeon and the ship's F)ire are ported too; the first-person renderer of the tower and dungeon and its cell flags are ported too (U2-E2, #219, [exe/ULTIMAII-dungeon-render.md](exe/ULTIMAII-dungeon-render.md)); the tower and dungeon movement, traps, monster turn, torch, food, `D`/`K`, `G`, `I`, `X`, the dungeon attack and the dungeon spells are ported ([exe/ULTIMAII-dungeon-engine.md](exe/ULTIMAII-dungeon-engine.md)), with entry, movement, the turn, the view and every letter on maps 4 and 5 in the host; the Minax kill is reported and, since U2-G part 1, run by the host. Pub gossip switch added (bugs row 15). `D`, `I`, `K` and `X` work on the maps 0-3 too, and the sounds play.
   - [x] **U2-E3 Commands without the dungeon** (track B): `B`, `G` (maps 0-3), `H`, `J`, `O`, `P`, `R`, `S`, `U`, `V` (with the map drawing `29d2`, done in U2-G), `W` and `Y` are Domain code with tests (`Two.Domain/Commands`, [exe/ULTIMAII-commands.md](exe/ULTIMAII-commands.md#domain-commands-without-the-dungeon-track-b)); the owner port decisions without a switch (bugs rows 19, 20 and 21: doors open in every direction, counts stop at 99, plain-math attribute gift), D30, and the settings screen with three rows per switch and paging; decision [U2-B1](decisions/u2.md) accepted. On their keys since the U2-G host work. Not in track B: `D`, `I`, `K`, `X` and the dungeon half of `G` (#194), `Z` (#229) and `Q` (#230).
6. [ ] **U2-F Space, time doors and the final fight** (Minax; #195): **ported and on the keys; the space-flight sounds are wired (U2-G, #196).** The rocket launch, the flight (stars, hyperwarp, landing) and the touchdown are ported (`Two.Domain/Space`, [exe/ULTIMAII-space.md](exe/ULTIMAII-space.md)); `N`egate time and the era-gate value are settled (`TimeDoors`, [exe/ULTIMAII-timedoors.md](exe/ULTIMAII-timedoors.md)); the ending after Minax's death is ported (`FinalFight`, [exe/ULTIMAII-finalfight.md](exe/ULTIMAII-finalfight.md)). Decisions U2-F1 and U2-F2 are accepted. The plane half of `L` is ported in the Domain (`PlaneFlight`, #227). It is on its key ([the plane on the host](exe/ULTIMAII-space.md#the-plane-on-the-host)) (the space and landing host screens are done in U2-G, as is the ending). Minax is `MONX03` slot 31, see the notes.
7. [ ] **U2-G Sound, saves and parity pass** (DOS runtime comparison, as for U1 #134). **Part 1 done:** the Minax-kill hand-off and the ending screens (`GameSession`, [exe/ULTIMAII-finalfight.md](exe/ULTIMAII-finalfight.md)). **Sound (model done):** the PC-speaker routines are a pure, tested model (`Two.Domain/Sound`, [exe/ULTIMAII-sound.md](exe/ULTIMAII-sound.md), accepted U2-G2); the sink is built (PCM through MonoGame, played in the background with a short queue, [u2-host.md](u2-host.md#speaker-sink-accepted-u2-g2)). **Command text window done:** the `CMD:` line, the status panel, the step, attack, fire, magic, cast, enter, transact and negate-time texts and the monsters' texts ([exe/ULTIMAII-textwindow.md](exe/ULTIMAII-textwindow.md)). **Sounds done:** `GameSession` calls the speaker sink ([call sites](exe/ULTIMAII-sound.md#call-sites)). The plane, the idle loop and `Q`uit and save (world map of Earth, on foot) are wired too. Still open: release packaging and the DOS runtime comparison.
8. [ ] **U2-H Overlay enhancements** (map, LoS, quest log...) per [enhancements.md](enhancements.md), opt-in as in
   [U1-12](decisions/epics.md#rules-for-every-epic). Done: the [scrolling helm map](enhancements.md#11-ultima-ii-scrolling-helm-map) (U2-G4).
9. [x] **U2-I Host: window, input, timing, settings and launcher** (#211, merged in #215): the CGA/text window on the Ultima II Domain, `get_key`, the `cycles=500` pace, one fix switch per original bug and the launcher row; an end-to-end slice from launch to the overworld. See [u2-host.md](u2-host.md) (reused and new, what is not done yet, what is checked by eye).

**Ledger plan.** [`ULTIMAII.EXE.csv`](port-ledger/ULTIMAII.EXE.csv) lists every function in the export. The status
`unreviewed` means nobody has compared the function with a port yet.
Every function with a name of its own has been reviewed; the rows still `unreviewed` are `blk_` code blocks. The
U2-G parity pass leaves none `unreviewed`, as for U1.

### Ultima II open questions

Each needs an owner answer before the code it affects is written; record the answer in [decisions.md](decisions.md) and on the issue.

1. **Video adapters** (U2-B, #191): only CGA mode 4 and BIOS text mode 1 were found in the EXE ([notes](exe/ULTIMAII.EXE.md#video)). Offer CGA only, or also EGA and Tandy as in U1? Answered: CGA only (#211). Recorded as [U2-P1](decisions/u2.md).
2. **`NOT A BLANK PLAYER DISK`** (`5a64`): character creation on an existing record ends in a deliberate infinite loop. Answered 2026-12-19 ([U2-01](decisions/u2.md)): the hang is always fixed; the port shows the message and returns to the title on a key and never overwrites (`BootPhase.NotABlank`). [boot notes](exe/ULTIMAII-boot.md#open-questions-and-blockers)
3. **The disk copy-protection check** in the `18ac` segment (dead code in the Steam build): keep any form of it? It is not run by the program ([data notes](exe/ULTIMAII-data.md)). Answered 2026-12-25 ([U2-P2](decisions/u2.md)): dropped, not ported.
4. **The dead `PICCAS` demo scene**: the port assumes the five scenes that run; confirm with DOSBox before the demo is ported (boot notes). Answered 2026-12-25 ([U2-P3](decisions/u2.md)): confirmed dead in a DOSBox recording; five scenes.
5. **Save model**: decided by the owner (recorded on the [tracker, #189](https://github.com/PureKrome/WorldDomination.Ultima/issues/189)): saves stay faithful to U2, a single `PLAYER` record (no extra slots). Recorded as [U2-P4](decisions/u2.md).
6. **Review gates for U2**: whether the [Security and Performance review roles](agents/README.md#agent-roles) become mandatory for U2 or stay conditional (they run only when a change touches their area, see [workflow](workflow.md#final-checks)). Answered 2026-12-25 ([U2-P5](decisions/u2.md)): they run when the change touches their section (files and paths; graphics, UX and UI).

## Ultima III

Not started.

## Ultima IV

Not started.
