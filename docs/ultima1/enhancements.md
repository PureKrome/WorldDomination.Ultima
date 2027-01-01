# Ultima I enhancements

The Ultima I enhancements, numbered as in the [summary](../enhancements.md#summary). The [ground rules](../enhancements.md#ground-rules) apply to each.

## 3. Higher resolution

**Goal:** a sharper, larger picture on modern screens.

**Why this is not one setting:** the original renders everything into a **320×200** frame with
16-colour palettes. The pieces are built differently, so "higher resolution" means different things
for each:

| Piece | How it is made | What higher resolution can mean |
|---|---|---|
| Overworld | 16×16 tile bitmaps (`*TILES.BIN`), 19×9 view (304×144) | Scaling and filtering; optional user tile packs; a wider view changes gameplay |
| Towns and castles | 8×8 tile bitmaps (`*TOWN.BIN`), 38×18 maps | Same as overworld |
| Title picture | `CASTLE.16` / `CASTLE.4`: a fixed 320×200 bitmap | Scaling and filtering only; there are no more pixels to show |
| Ending | `NIF.BIN`: a 320×168 1-bpp bitmap | Scaling and filtering only |
| Dungeons | Wireframe **drawn from line coordinates** at runtime | Can be redrawn natively at any resolution with crisp lines |
| Text | 8×8 bitmap font | Scaling, or an optional modern font |
| Space (SPACE.EXE) | Not yet reverse-engineered | Decide once the renderer is understood |

Also note that 320×200 on a 4:3 display uses **non-square pixels** (each pixel is 1.2 times taller
than it is wide); the current host already corrects for this. Exact integer scaling needs different
horizontal and vertical factors (for example 5×6 gives 1600×1200).

### Stages

1. **Scaling and fullscreen** (no fidelity risk): resizable window, fullscreen, integer or
   fit-to-screen scaling, correct 4:3 or square-pixel modes. **Built (#162)** as live options (`windowSize`, `fullscreen`, `scaling`, `aspect`); `FrameFit` (Shared) holds the rectangle maths, and the defaults (640 x 480 window, fit, 4:3) are the M2 behaviour. Fullscreen is borderless at the desktop size. Whole-number scaling uses 320 x 240 steps at 4:3 and 320 x 200 steps with square pixels, and falls back to fit when not even 1x fits.
2. **Filters** (no fidelity risk): pixel-art upscalers (Scale2x/EPX, hqx, xBRZ) and an optional CRT
   shader. Applied to the final frame, so every screen benefits, including `CASTLE.16`.
3. **Native vector dungeons** (no gameplay change): render the dungeon wireframe at output resolution
   from the same line geometry. Depends on the
   [pixel-exact wireframe work](roadmap.md#4-dungeons-provisional-see-exeout-dungeonsmd) being documented.
   Check whether dungeon monsters are line-drawn too.
4. **Wider view / widescreen** (**changes gameplay**, accepted deviation, U1-12): showing more than
   19×9 tiles reveals monsters and terrain the original hides. A **separate toggle, off by default**,
   offering several view sizes and clearly labelled as different from the original.
5. **User tile packs** (optional): load replacement high-resolution tiles from a user folder, falling
   back to the originals. We never ship art.

**Open question:** how far past stage 2 to go. Stages 1–2 deliver most of the visible gain.

---

## 4. Character creation info

**Goal:** explain choices while creating a character in GEN.

**Ideas:**

- What each stat (Strength, Agility, Stamina, Charisma, Wisdom, Intelligence) affects in play, for
  example hit chance, damage, prices or spell success.
- What each race, class and sex changes (stat bonuses, allowed weapons and spells).
- Remaining points and a live preview of the resulting stats.

**Constraint:** every explanation must trace to a documented formula. The
[roadmap](roadmap.md#other-programs) still lists finishing GEN's creation rules, and combat, shop
and spell formulas in OUT. Items without evidence show nothing rather than a guess.

**Built (#175).** The `creationInfo` setting (off by default, live; U1-12) adds a "Creation info" page to the `~` overlay while GEN is on a creation screen, as picked in [auto-decisions.md](auto-decisions.md#175-character-creation-info-page). The page shows the points left, the attributes as they are, what the selected attribute does in play, and for the race and class still to be chosen the attributes each would give, with GEN's own bonuses. Race, sex and class effects are listed once chosen. Every line ends in its listing address; the catalog is `CreationInfo` (Domain), which `GenCreation` also takes its bonus tables from. The GEN frames are not changed by the setting. Not shown, for lack of evidence: allowed weapons and spells per class (OUT has no such check), any race effect beyond GEN's bonus, and any stat effect that is not traced and ported. Open: a live side panel next to the GEN screen instead of a paused page (the frame has no room for it).

---

## 5. Save slot details

**Goal:** show what is in each of the four slots before choosing Continue.

**Shown from the 820-byte record** ([formats.md](formats.md)): name, race, class, sex, hit points,
food, experience, coins, the six stats, equipment and spells owned, quests completed, gems, and
whether the character is alive. The file's modified time can stand in for "last played"; the original
does not record play time.

**Notes:** this is the cheapest enhancement because the record layout is already documented and
`tools/U1Save.cs` already decodes it. Derived values such as "level" must use the game's own formula.
Pure read: selecting a slot must not write anything.

**Built (#163).** A "Save slots" page in the `~` overlay, reached with Tab (or Page Up or Page Down) from the options and shown on every screen the overlay opens on, GEN's Continue screen included
([auto-decisions.md](auto-decisions.md#163-save-slots-page-in-the-overlay)). It lists the four slots and shows the selected slot's details: name, level, race, class, sex, hit points, food, experience, coins,
the six stats, weapons, armour and spells owned, gems, quests done and in progress, alive or dead, and the file's modified time. Level is `experience / 1000 + 1`, traced to OUT `player_level` (`1000:b941`).
`SlotCharacter` and `SlotSummary` (Domain, `PlayerSlotStorage.ReadSummary`) decode the record read-only; a slot is empty, usable or unusable by exactly the GEN roster rules, and an unusable one shows the roster's problem text.
Opening or browsing the page writes nothing (tests assert bytes, write time and folder listing are unchanged). Item names and the Z)tats/status words are the verbatim OUT strings; the few host-only labels are listed as pending approval in D3 of [bugs and differences](bugs_and_differences.md#deliberate-port-differences).

---

## 6. Dungeon map

**Goal:** an automap that only shows what the player has actually seen, remembered between visits.

**Why it works cleanly:** a dungeon's **walls are fixed** for a given character. The layout seed is
`entranceX*5 + entranceY*3 + level*17 + record.seed`; only chests, coffins and monsters are re-rolled
from the clock on each visit ([OUT-dungeons.md](exe/OUT-dungeons.md)). So a remembered map stays
correct across visits.

**Design:**

- Record cells as they appear in the first-person view (within its visible depth), not the whole
  level. A cell is "seen" once drawn.
- Store walls, doors, ladders, force fields (#187) and similar features only. Do not store chests, coffins or
  monsters, because they change every visit. Secret doors appear only once discovered, and only for that visit: they are hidden again when the level is left or generated again (#183), unless the Map reveals option is on.
- Key the map by character, dungeon (entrance position) and level.
- Persist in the [slot sidecar](#slot-sidecar-files). A new character in that slot starts
  with no map.
- Show as a toggled overlay, or a side panel if #3 provides extra screen space.
- **Availability is a game setting** in `settings.json`, off by default like every enhancement
  (owner, 2026-11-22; [U1-12](../decisions/epics.md#rules-for-every-epic)). **Seen cells are recorded even while
  the setting is off**, so turning it on later shows everything already explored ([U1-15](decisions.md)).

**Status (#164): built.** `DungeonSight` (an observer of the drawn view, run after every dungeon command) marks the cells the view reaches into the sidecar `dungeonMaps` section whatever the setting; the side panel (setting `dungeonMap`, off by default) draws the current level with the player's arrow while the player is in a dungeon (the overlay page of #164 was removed in #186). A secret door stays a wall until found (and is hidden again when the level is left, #183); force fields are stored and drawn as a red `=` (#187, #188), and when a level is generated again its seen cells are reset to the new level. The open questions (facing, ladders) were picked in [auto-decisions](auto-decisions.md#164-dungeon-map-and-quest-log-pages): a yellow arrow and the game's facing name; a green ladder icon with a small triangle for up or down.

---

## 7. Sound

**Goal:** sound on all platforms, faithful first.

**Today:** the [roadmap](roadmap.md#5-other-outexe-pieces) lists sound as **not yet looked at**:
how `cmd_noise` toggles it and how it is produced (PC speaker through ports 42h/43h/61h, or BIOS).
Tandy machines may also use their three-voice sound chip; this is unverified.

**Stages:**

1. **Faithful sound** (owner, 2026-11-22; [U1-13](../decisions/epics.md#rules-for-every-epic)): the same audio
   as the original. Reverse-engineer the sound routines and synthesise the same tones (square waves
   at the programmed frequencies and durations) through the host's audio stream. `cmd_noise` keeps its
   original toggle.
2. **Volume and mute: built (#162)** as live options (default 100 and off). They scale the samples the host plays; `cmd_noise` is unaffected.
3. **Ideas, not decided:** optional user-supplied sound or music packs mapped to
   game events. Nothing is shipped.

---

## 8. Quest log

**Goal:** list quests when given and cross them off when done.

**What the save already holds:** one quest slot per castle (8 kings) at record offset `0x3a`:
`-1` = on a quest, `1` = done and awaiting the reward, `0` = none
([OUT.EXE.md](exe/OUT.EXE.md#castles-king-quests)). Active and completed quests can be shown straight
from the record.

**What needs the sidecar:** once a reward is collected the slot returns to `0`, so the record forgets
the quest ever happened. Keeping a "crossed off" history requires recording it in the slot sidecar
when the reward is given. **History is recorded even while the quest log setting is off**, so turning
it on later shows every quest already completed ([U1-15](decisions.md)). Recording is done (#160): each reward appends a `questHistory` entry (castle, strength or gem, amount or gem index, turn) to the slot sidecar on the next Q; **Status (#164): built.** The side panel's quest log (setting `questLog`, off by default; the overlay page of #164 was removed in #186) lists the record's in-progress and done quests, then the rewards already given, worded only with ported strings (see [auto-decisions](auto-decisions.md#164-dungeon-map-and-quest-log-pages)).

**Content:** the quest wording must come from the game's own strings (which king, what was asked).
Other long-term goals (gems, the princess, space) could be added only where the save tracks them.

---

## 9. Multiplayer

**Out of scope for this codebase.** Multiplayer will be a separate project built from what this port
learns, and needs its own plan and decisions. [U1-06](decisions.md) already defers it. The plan and the
decisions so far live in that project's repository, `WorldDomination.Ultima.Multiplayer`, in `docs/multiplayer.md`.
It is played online at https://ultima-1-mp.world-domination.com.au/; the launcher's Ultima I Multiplayer row links there.

What this port can do now to help later: keep Domain free of host and I/O concerns, and keep the
documented formats and rules accurate so they can be reused.

---

## Game-specific options (Ultima I)

| Option | Launcher | Overlay (live) | Notes |
|---|---|---|---|
| Game directory | Yes | No | Validates that the expected files exist; assets cannot be swapped mid-game |
| Video adapter: CGA, EGA, Tandy | Yes | Saved at once, applies on restart (#161) | The original loads its tile set once at startup; switching live means rebuilding every session, a Domain change, so the overlay saves it and the next start uses it |
| Display: window size (2x, 3x, 4x of 320 x 240), full screen, fit or whole-number scaling, 4:3 or square pixels (#162, stage 1 of #3) | Yes | Yes (live) | Window resizes immediately; defaults are the M2 look. Filters (stage 2) are not built |
| Dungeon map and quest log (#164, #186) | Yes | Yes (live) | `dungeonMap` and `questLog`, off by default. Each adds a part of the side panel beside the frame (no overlay page since [#186](auto-decisions.md#186-map-and-quest-log-only-in-the-side-panel-owner-request-2026-11-27)) (the map only in a dungeon; F11 and F12 hide or show each part, [auto-decision](auto-decisions.md#side-panel-beside-the-game-frame-owner-request-2026-11-26)); the map is recorded either way |
| Map reveals | Yes | Yes (live) | `mapReveals`, off by default. The dungeon map also shows unfound secret doors (grey `S`) and live monsters on explored cells as letters ([auto-decision](auto-decisions.md#dungeon-map-reveals-owner-request-2026-11-26)) |
| Keep level changes | Yes | Yes (live) | `keepLevelChanges`, off by default. A gameplay change: while the player stays in one dungeon, a level keeps its destroyed force fields and found secret doors between ladders; leaving the dungeon or dying resets them ([auto-decision](auto-decisions.md#187-force-fields-on-the-map-and-keep-level-changes-owner-request-2026-11-27)) |
| Free turning | Yes | Yes (live) | `freeTurning`, off by default. A gameplay change: turning in a dungeon still counts as a turn, but the monsters neither move nor attack after it ([auto-decision](auto-decisions.md#free-turning-owner-request-2026-11-26)) |
| Turn count and coordinates | Yes | Yes (live) | `turnCount` and `coordinates`, off by default. Lines at the foot of the side panel: the game's turn counter whenever OUT runs, and the overworld x/y while on the overworld ([auto-decision](auto-decisions.md#turn-count-and-coordinates-owner-request-2026-11-27)) |
| Character creation info page (#175) | Yes | Yes (live) | `creationInfo`, off by default. Adds the "Creation info" page to the overlay while GEN creates a character |
| Enhancement toggles (#3–#8) | Yes | Yes | All off by default |
| Audio volume (0 to 100) and mute (#162, stage 2 of #7) | Yes | Yes (live) | Scale the sink's samples; mute gives zeros. `cmd_noise` keeps its own in-game toggle, independent of mute (U1-13) |
| Custom fixes (each opt-in, off by default) | Yes | Yes, if feasible | Each one is a deliberate deviation from DOS and needs `review:human` approval. First candidate: at 9,999 coins DOS prints `Thou dost find:` and nothing after it (see [OUT notes, capped coins](exe/OUT.EXE.md)); a fix would complete that line. Add a row per fix as it is approved. |
| Character editing (U1-18, [#143](https://github.com/PureKrome/WorldDomination.Ultima/issues/143), built in #165) | "Edit character..." in the options menu: pick a slot, change values, Save (staged write, sidecar kept) | "Edit character" page (Tab, only while OUT runs with a character): changes the running session in memory, written on the next OUT `Q` | Opt-in; nothing changes until the player edits. Fields and bounds: [formats.md](formats.md#editable-fields-and-their-bounds-port-only). Name and seed word are never edited. One apply function (`CharacterEditor`) serves both. Close the game before using the launcher: a running game's next `Q` is refused (the slot changed), so the edit stays on disk. No quit warning, because the original has no quit command. |
| Character editing, Ultima II ([U2-L1](../decisions.md)) | "Edit character..." in the Ultima II Options window (#285): the one `PLAYER` character, its name, values and items, Save (staged write, `PLAYER.bak` kept) | None | Opt-in; launcher only. Fields and bounds: [formats.md](../ultima2/formats.md#editable-fields-ultima-ii-port-only). A save is refused when `PLAYER` changed since it was loaded; close the game first. |

CLI flags (`--game-dir`, `--save-dir`, `--video`) keep working for scripted starts and override the
saved settings for that run without overwriting them.

## Slot sidecar files

The original save is a fixed 820-byte record with no spare room, so new per-character data (the
dungeon map in #6, quest history in #8) goes in a companion file beside each slot (owner, 2026-11-22; [U1-15](decisions.md)):

- **Name:** the slot name plus `.json`, for example `PLAYER1.U1.json` beside `PLAYER1.U1`.
- **Content:** JSON with a `schemaVersion`, a character identity, and one section per feature
  (`dungeonMaps`, `questHistory`). Unknown sections in a usable file are kept on rewrite.
- **Identity check:** the character's name and the record's seed word (offset `0x32`), which is set
  at creation and differs between characters ([formats.md](formats.md)). Nothing writes
  the seed after creation (traced in OUT, GEN, SPACE and MONDAIN: [formats.md](formats.md#the-seed-word-is-written-only-at-creation-trace)). If the identity does not match the slot, the sidecar is ignored when
  read, so a slot copied in without its sidecar, or with someone else's, never shows the wrong map; the next Q
  overwrites it.
- **Lifecycle:** follows [U1-07](decisions.md#u1-07-m1-save-storage). Written with the same
  temporary-file-then-replace method, alongside the record on OUT `Q`. Creating a character (in an
  empty slot or as a replacement) writes an empty sidecar with the record, overwriting any existing file and keeping
  it as the `.bak` (#160). Manual copy means copying both files.
- **Optional:** a slot without a sidecar loads normally; the features start empty.
- **Status (#160):** the file, identity check, staged write with `.bak` and the empty sidecar written at creation are in the Domain
  (`SlotSidecar`, `PlayerSlotStorage`), format in [formats.md](formats.md#slot-sidecar-playernu1json-port-only). The
  `questHistory` (#160) and `dungeonMaps` (#164) sections are written. Decisions the issue left open: Q always overwrites an
  existing sidecar, whatever its state (foreign, corrupt, unknown or newer schema), keeping the old file as the `.bak`
  (owner, 2026-11-26); Q always writes the sidecar, even with no history, so the identity is on file.
