# Ultima II roadmap

What's left to do for Ultima II, with the leads already found. Tick items off as they're documented or ported.
Summary of every game: [roadmap.md](../roadmap.md). Decisions: [decisions.md](decisions.md).

Discovery done (2026-12-18). The game is playable on the [Ultima II host](host.md), and the owner passed the
[validation checklist](decisions.md#validation-checklist) on 2026-12-27, including the DOS runtime comparison
(#196) and the published release builds. All the [open questions](#open-questions) are answered.

## What the install is

Steam folder `Ultima II`: one program, `ULTIMAII.EXE` (37,344 bytes), plus data files and no `.BIN` files. Unlike U1's five EXEs
(compiled C with a shared runtime), U2 is a **flat COM-style image** (about 36 KB, one 64 KB segment) wrapped in an MZ header. Its
entry stub at `18ac:0000` sets `SS=DS+0x10` and `RETF`s to `(DS+0x10):0x100`, so the real start is `1000:0100`
([symbols](symbols/ULTIMAII.EXE.csv)). Seeded this way, Ghidra finds 103 functions; with the 26 command handlers, the slice names and the inline-string fix below, 602 (335 of them small `blk_` code blocks: 334 after inline texts plus the hand-named `blk_speed_calibration`).

Observations from the first export (not yet documented under `docs/ultima2/exe/`):

- The code looks **hand-written assembly** (jump tables such as the one at `CS:0x730` indexed by letter `A`-`Z`, a shared "invalid move" tail
  at `4fdf`, no C runtime, no stack-frame prologues). It is probably a mechanical translation of the Apple II 6502 code. Expect
  harder reading than U1 and a much higher share of "partial" ledger rows.
- It makes almost no DOS calls (4 x `INT 21h`, 7 x `INT 10h`, 4 x `INT 16h`), so it draws and times things itself. Sound and graphics
  will be direct hardware work, as in U1's PC-speaker routines.
- Data files in the install (names only, all user-supplied): `PIC*` (16 KB each: `OUT`, `TWN`, `DNG`, `SPA`, `MIN`, `DRA`: picture banks),
  `MAPX##`/`MAPG##` (4,224 / 4,096 bytes: maps per time era `X`/`G` and location), `MONX##`/`MONG##` and `MONSTERS` (monster
  placement and table), `TLKX##`/`TLKG##` (conversation clue text), and `PLAYER` (384 bytes: the save record, a single slot).
- Text such as the intro, pub rumours and shop lines lives inside the EXE and is ported into source ([U1-16](../decisions.md)).

## Milestones (modelled on U1)

Each is one or more issues landed under the [workflow](../workflow.md).

1. [x] **U2-A Evidence base** (#190; four slices integrated: [commands](exe/ULTIMAII-commands.md), [state and `PLAYER`](exe/ULTIMAII-state.md), [data segment](exe/ULTIMAII-data.md), [boot, demo, creation, sound](exe/ULTIMAII-boot.md); overview in [ULTIMAII.EXE.md](exe/ULTIMAII.EXE.md), [ledger](port-ledger/ULTIMAII.EXE.csv) with 602 functions; what is not yet compared or confirmed is tracked in the ledger and the notes): name the functions, document `ULTIMAII.EXE` in `docs/ultima2/exe/`, start the port ledger and
   [formats.md](formats.md) entries for `PLAYER`, `MAP*`, `MON*`, `TLK*` and `PIC*`; add `tools/` helpers. Output: a sized plan.
2. [x] **U2-B Project and launcher**: `WorldDomination.Ultima.Two` with the same Domain/Application/tests layout, game-file check
   (`--check`), `GameCatalog` entry in the launcher, per-game settings folder (`ultima2/`).
3. [x] **U2-C Intro, menu and character creation** (`D`emo, `P`lay, `C`reate; #192): the Domain port is done (`BootSession`, `CharacterGeneration`, `TextScreen`, `GameSpeed`; [where](exe/ULTIMAII-boot.md#where-it-is-ported)), host independent and tested without assets. Decided by the owner (2026-12-19, [U2-01](decisions.md)): original bugs are faithful by default with one switch each, crash and hang bugs are always fixed, and wait rounds are calibrated to DOSBox `cycles=500`. The window that draws it and loads the `PIC*` pictures came with U2-I.
4. [x] **U2-D Overworld, towns and castles** across the time eras: map and monster loading, movement, shops, pubs, clues. #193: the world core is ported (file naming and loading, the view cells, step rules, the era gate, entering and leaving sub-maps; see [exe/ULTIMAII-overworld.md](exe/ULTIMAII-overworld.md)); talk, shops, pubs and clues are ported in U2-D2 (#212, [exe/ULTIMAII-talk.md](exe/ULTIMAII-talk.md)); the world screen came with U2-I; the overworld idle loop and tile animation are ported (#228, [exe/ULTIMAII-idle.md](exe/ULTIMAII-idle.md)) and run in the host. The "Time Lords" in the early issue text had no evidence and were closed by the owner on 2026-12-21 ([exe/ULTIMAII-talk.md](exe/ULTIMAII-talk.md#the-time-lords)).
   - [x] **U2-D2 Talk, shops, pubs and clues** (#212, merged in #214): see [exe/ULTIMAII-talk.md](exe/ULTIMAII-talk.md).
5. [x] **U2-E Combat, spells, dungeons and towers** (#194): **ported and on the keys; the flashes and the hit disc are drawn (U2-G12).** The monster turn (movement, specials, strikes, spawn, damage) and the player's attack on the world map and in villages, towns and castles are ported ([exe/ULTIMAII-combat.md](exe/ULTIMAII-combat.md)); M)agic, C)ast outside the dungeon and the ship's F)ire are ported too; the first-person renderer of the tower and dungeon and its cell flags are ported too (U2-E2, #219, [exe/ULTIMAII-dungeon-render.md](exe/ULTIMAII-dungeon-render.md)); the tower and dungeon movement, traps, monster turn, torch, food, `D`/`K`, `G`, `I`, `X`, the dungeon attack and the dungeon spells are ported ([exe/ULTIMAII-dungeon-engine.md](exe/ULTIMAII-dungeon-engine.md)), with entry, movement, the turn, the view and every letter on maps 4 and 5 in the host; the Minax kill is reported and, since U2-G part 1, run by the host. Pub gossip switch added (bugs row 15). `D`, `I`, `K` and `X` work on the maps 0-3 too, and the sounds play.
   - [x] **U2-E3 Commands without the dungeon** (track B): `B`, `G` (maps 0-3), `H`, `J`, `O`, `P`, `R`, `S`, `U`, `V` (with the map drawing `29d2`, done in U2-G), `W` and `Y` are Domain code with tests (`Two.Domain/Commands`, [exe/ULTIMAII-commands.md](exe/ULTIMAII-commands.md#domain-commands-without-the-dungeon-track-b)); the owner port decisions without a switch (bugs rows 19, 20 and 21: doors open in every direction, counts stop at 99, plain-math attribute gift), D30, and the settings screen with three rows per switch and paging; decision [U2-B1](decisions.md) accepted. On their keys since the U2-G host work. Not in track B: `D`, `I`, `K`, `X` and the dungeon half of `G` (#194), `Z` (#229) and `Q` (#230).
6. [x] **U2-F Space, time doors and the final fight** (Minax; #195): **ported and on the keys; the space-flight sounds are wired (U2-G, #196).** The rocket launch, the flight (stars, hyperwarp, landing) and the touchdown are ported (`Two.Domain/Space`, [exe/ULTIMAII-space.md](exe/ULTIMAII-space.md)); `N`egate time and the era-gate value are settled (`TimeDoors`, [exe/ULTIMAII-timedoors.md](exe/ULTIMAII-timedoors.md)); the ending after Minax's death is ported (`FinalFight`, [exe/ULTIMAII-finalfight.md](exe/ULTIMAII-finalfight.md)). Decisions U2-F1 and U2-F2 are accepted. The plane half of `L` is ported in the Domain (`PlaneFlight`, #227). It is on its key ([the plane on the host](exe/ULTIMAII-space.md#the-plane-on-the-host)) (the space and landing host screens are done in U2-G, as is the ending). Minax is `MONX03` slot 31, see the notes.
7. [x] **U2-G Sound, saves and parity pass** (DOS runtime comparison, as for U1 #134). **Part 1 done:** the Minax-kill hand-off and the ending screens (`GameSession`, [exe/ULTIMAII-finalfight.md](exe/ULTIMAII-finalfight.md)). **Sound (model done):** the PC-speaker routines are a pure, tested model (`Two.Domain/Sound`, [exe/ULTIMAII-sound.md](exe/ULTIMAII-sound.md), accepted U2-G2); the sink is built (PCM through MonoGame, played in the background with a short queue, [u2-host.md](host.md#speaker-sink-accepted-u2-g2)). **Command text window done:** the `CMD:` line, the status panel, the step, attack, fire, magic, cast, enter, transact and negate-time texts and the monsters' texts ([exe/ULTIMAII-textwindow.md](exe/ULTIMAII-textwindow.md)). **Sounds done:** `GameSession` calls the speaker sink ([call sites](exe/ULTIMAII-sound.md#call-sites)). The plane, the idle loop and `Q`uit and save (world map of Earth, on foot) are wired too. **DOS runtime comparison done:** the owner passed checklist items 3 to 8 on 2026-12-27 ([#196](https://github.com/PureKrome/WorldDomination.Ultima/issues/196)). **Release packaging done:** the published win-x64 single-file builds start from the launcher, and the Linux builds pass `--check` under WSL (checklist item 11, 2026-12-27; #306, #308, #309).
8. [x] **U2-H Overlay enhancements** per [enhancements.md](enhancements.md), opt-in as in
   [U1-12](../decisions/epics.md#rules-for-every-epic) except `steadySound`, which is on by default. Built: the [scrolling helm map](enhancements.md#11-ultima-ii-scrolling-helm-map) (U2-G4) and U2-H1 to U2-H9 ([decisions](decisions.md)): the `PLAYER.json` sidecar, the time period indicator, the world and dungeon maps, the conversation log, the notice for an unusable sidecar, the window and display settings, the speed text, steady sound and the no-sound notice.
9. [x] **U2-I Host: window, input, timing, settings and launcher** (#211, merged in #215): the CGA/text window on the Ultima II Domain, `get_key`, the `cycles=500` pace, one fix switch per original bug and the launcher row; an end-to-end slice from launch to the overworld. See [u2-host.md](host.md) (reused and new, what is not done yet, what is checked by eye).

**Ledger plan.** [`ULTIMAII.EXE.csv`](port-ledger/ULTIMAII.EXE.csv) lists every function in the export. The status
`unreviewed` means nobody has compared the function with a port yet.
No row is `unreviewed`: the last 37 `blk_` code blocks were reviewed on 2026-12-25
([epics](../decisions/epics.md#u2-ultima-ii)).

## Open questions

All six are answered and recorded in [decisions.md](decisions.md) (U2-P1 to U2-P5, and U2-01).

1. **Video adapters** (U2-B, #191): only CGA mode 4 and BIOS text mode 1 were found in the EXE ([notes](exe/ULTIMAII.EXE.md#video)). Offer CGA only, or also EGA and Tandy as in U1? Answered: CGA only (#211). Recorded as [U2-P1](decisions.md).
2. **`NOT A BLANK PLAYER DISK`** (`5a64`): character creation on an existing record ends in a deliberate infinite loop. Answered 2026-12-19 ([U2-01](decisions.md)): the hang is always fixed; the port shows the message and returns to the title on a key and never overwrites (`BootPhase.NotABlank`). [boot notes](exe/ULTIMAII-boot.md#open-questions-and-blockers)
3. **The disk copy-protection check** in the `18ac` segment (dead code in the Steam build): keep any form of it? It is not run by the program ([data notes](exe/ULTIMAII-data.md)). Answered 2026-12-25 ([U2-P2](decisions.md)): dropped, not ported.
4. **The dead `PICCAS` demo scene**: the port assumes the five scenes that run; confirm with DOSBox before the demo is ported (boot notes). Answered 2026-12-25 ([U2-P3](decisions.md)): confirmed dead in a DOSBox recording; five scenes.
5. **Save model**: decided by the owner (recorded on the [tracker, #189](https://github.com/PureKrome/WorldDomination.Ultima/issues/189)): saves stay faithful to U2, a single `PLAYER` record (no extra slots). Recorded as [U2-P4](decisions.md).
6. **Review gates for U2**: whether the [Security and Performance review roles](../agents/README.md#agent-roles) become mandatory for U2 or stay conditional (they run only when a change touches their area, see [workflow](../workflow.md#final-checks)). Answered 2026-12-25 ([U2-P5](decisions.md)): they run when the change touches their section (files and paths; graphics, UX and UI).
