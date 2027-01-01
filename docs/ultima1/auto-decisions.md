# Auto-decisions awaiting owner review

The owner delegated these decisions overnight (2026-11-26, from 01:04 +11:00) so blocked issues
could move. Each entry lists the options, the one the agent picked and why. Review each one:

- **Approve:** nothing needs to happen. Tick the box.
- **Reject:** write the option letter to use instead. The agent will refactor to it.

Decisions that the owner approves move to [decisions.md](../decisions.md) or
[bugs_and_differences.md](bugs_and_differences.md) as usual; this file is the review queue only.

## #139: SPACE lift-off countdown on a blank window

DOS evidence (issue comment): SPACE.EXE `main` (`1000:3ade`) never sets a video mode or clears the
screen before `liftoff_countdown` (`1000:3a4e`), and OUT's `cmd_board` starts SPACE with no clear.
So the countdown is printed over OUT's last frame.

- a. Keep the black window (today).
- **b. Keep OUT's last frame on screen and print the countdown on row 24 over it, as DOS does. Draw the SPACE view only after the countdown.** (picked)
- c. Draw the SPACE view first, then the countdown.

**Why b:** it is what the decompile shows; a and c both invent a screen DOS never draws. The only
inference is that OUT's frame is still in video memory at exec time, which nothing in OUT clears.

- [ ] Approved

## #140: Hyperjump shows no star streaks

DOS evidence (issue comment): pass 1 draws 201 steps without erasing (trails), pass 2 replays the
same seed and erases them. No retrace wait in either pass, so how long the trails are visible
depends on CPU speed.

- a. Keep the batched draw: only the end state shows, no streaks (today).
- b. Show pass 1's finished frame for a fixed time, then pass 2's end state.
- **c. Animate both passes step by step, with a per-step time calibrated to the Steam DOSBox setting (`cycles=500`), the same calibration rule the port already uses for sound (U1-13).** (picked)

**Why c:** it reproduces the DOS timeline (trails grow, then are wiped), not just one frame of it,
and it reuses an approved precedent for CPU-speed-dependent timing. The end state is unchanged.
The step time is an approximation; it is recorded in
[bugs_and_differences.md](bugs_and_differences.md) as a port difference.

- [ ] Approved

## #141: Chest message reads `Chestdost find:`

DOS evidence (issue comment): after a kill, `bd65` moves the cursor to column 1 of row 24, and the
dungeon redraw prints the chest label `Chest` there, over `Thou `. The text is faithful.

- a. Close as faithful, no change.
- **b. Close as faithful, and make the port's overwrite order match DOS in every case (chest visible, underfoot, none, a monster message in between), with tests.** (picked)
- c. "Fix" the text so `Thou dost find:` always shows (a deliberate deviation).

**Why b:** a leaves a known ordering gap untested; c changes original behaviour without need.

- [ ] Approved

## #19: Release signing (Q3, Q4)

Q2 (licence) is settled by the owner's commit `3066402` (GPL-3.0 with an EA notice).

**Q4. Does the first release wait for signing?**

- **a. Ship the first release unsigned, with a note on SmartScreen and Smart App Control.** (picked)
- b. Wait for signing.

**Why a:** SignPath, if used, needs an existing release first, and signing is not on the critical
path for the owner's own testing. The release itself is still the owner's action; no agent publishes
it.

**Q3. How are the release exes signed?**

- a. SignPath Foundation (free).
- **b. Certum Open Source Code Signing (about EUR 49 a year).** (picked)
- c. Azure Artifact Signing (US/Canada individuals only).
- d. A commercial certificate.

**Why b:** cheapest option that is issued in the owner's name and fits a GPL repo. SignPath
requires "no proprietary component", and the ported EA content in source may fail that test; c is
not available to the owner as an individual outside the US and Canada; d costs several times more.
This costs money, so nothing is bought or set up: it is a recommendation only.

- [ ] Approved

## #143: Character editing, legal ranges

The owner answered Q1 to Q3 (fields, save on OUT `Q`, name fixed). What remains is each field's
legal range.

- **a. Offer a field only with the bounds the EXEs enforce (a traced clamp or cap, such as the 9999 coin cap in `0761`); fields with no traced bound are not offered.** (picked)
- b. Use each field's full byte or word range in the record.
- c. Use the range that creation and normal play can produce, even where nothing clamps it.

**Why a:** it is the issue's own rule ("no evidence means the field is not offered"), and it
guarantees the original game still loads and plays the record. b can produce values the DOS code
never expects; c needs proof of "can produce" for every field, which is harder than a clamp.
Implementation waits for the in-game overlay (U1-11), see the M2/M3 order below.

- [ ] Approved

## #158: The game writes settings.json (revises the #20 rule)

The #20 decision says the game only reads `settings.json`, and the launcher or the player writes it.
U1-11 says the overlay auto-saves, which needs the game to write it. The two cannot both stand.

- a. Keep "the game only reads"; the overlay would have to hand changes to the launcher (needs inter-process communication, which option A in [enhancements.md](../enhancements.md#how-the-launcher-and-the-game-share-options) rejected).
- **b. Revise the rule: the game may write `settings.json`, only through `SettingsWriter` (temp file then replace, unknown keys kept, an unreadable or non-object file is never overwritten).** (picked)
- c. The overlay writes a separate second file that the game merges at start.

**Why b:** U1-11 is an accepted decision and b is the smallest change that satisfies it. The writer
keeps every property it does not know, so the launcher's and a hand-edited file survive. Nothing
calls the writer yet; the overlay (#161) will. The launcher keeps its own writer for now.

- [ ] Approved

## #158: A `folder` option kind

The issue lists the kinds bool, choice and int, but its first entry, the game directory, is a path.

- a. Store the game directory as a plain string choice (no validation, not a real choice).
- **b. Add a fourth kind, `folder`: a full path, and a missing value means the game resolves its own default (the Steam path).** (picked)
- c. Leave the game directory out of the descriptor.

**Why b:** it reuses the existing rule for `gameDirectory` (a full path, otherwise ignored) and lets
the launcher menu draw a folder picker from the descriptor, as the issue asks.

- [ ] Approved

## M2 and M3 order

The owner asked for the remaining M2 and M3 work to start now that M1 plays end to end. There are
no open M2 issues and only one M3 issue (#143). The in-game overlay, the options menu and every M3
feature are drawn by the host, and M2 replaces the host.

- **a. M2 first: port the host to MonoGame DesktopGL (U1-08), then build the M3 host features on it. In parallel, build the M3 parts that do not touch the game host: the options descriptor (U1-14), the launcher's options menu and "Skip this menu" (U1-10), and Domain models for the features.** (picked)
- b. Build M3 features on WinForms now and port them to MonoGame later.
- c. Do M3 entirely before M2.

**Why a:** b and c draw every overlay and option screen twice. Host-free parts have no such cost,
so they run alongside. New issues are filed for each slice.

- [ ] Approved

## M2 and M3 design questions

The M2/M3 plan was filed as #150 to #165. These picks unblock it.

**M2-Q1. Project layout for the host-neutral code** (#151)

- a. `Application` becomes a library and a new `Host.MonoGame` project becomes the exe (renames the exe).
- **b. Keep `Application` as the exe; add a portable `WorldDomination.Ultima.One.Presentation` library (frame composition, input routing, clock, audio queue) with `PresentationTests`.** (picked)
- c. One project with folders, tested through the exe.

**Why b:** the launcher, scripts and players' stored `executablePath` all use the current exe name; b keeps it, and still gives a testable host-free layer.

- [ ] Approved

**M2-Q2. Text font off Windows** (#154; revises U1-19)

- **a. Embed an OFL monospace font (Cascadia Mono, the closest to Consolas), rasterized once into 1-bpp 8x8 masks.** (picked)
- b. Use the IBM PC 8x8 BIOS font for all text (reverses U1-19; copyright unclear).
- c. Use an OS font where one exists (different pixels per OS, untestable).

**Why a:** Consolas cannot be shipped and is not on Linux or macOS. a keeps the look you accepted in U1-19 and gives identical pixels on every OS.

**Owner, 2026-11-27: overruled.** Cascadia looked ugly. Game text is now a fixed table of bitmaps rendered once from Consolas (no font file, no OS code); see [U1-19](decisions.md).

- [x] Overruled

**M2-Q3. Host-only UI without WinForms** (#155)

- **a. Errors in an SDL message box (works before any window exists); the save path drawn as a thin strip under the frame, like today's label.** (picked)
- b. Errors drawn inside the game window; save path in the window title.
- c. Errors to stderr and a log; path only in `--check`.

**Why a:** closest to today's behaviour, and covers startup errors.

**Owner, 2026-11-27 (#182):** errors stay in SDL message boxes; the save path strip is removed and the game shows no save path.

- [x] Amended

**M2-Q4. Overlay drawing surface** (#161)

- **a. A separate fixed 640x400 overlay buffer, same glyph renderer, over the dimmed frame, scaled like the frame.** (picked)
- b. Inside the 320x200 frame (cramped).
- c. Native window resolution (layout depends on window size; hard to test).

**Why a:** deterministic and testable, with room for labels.

- [ ] Approved

**M2-Q5. Overlay key on non-US layouts** (#161)

- a. MonoGame `Keys.OemTilde` only; document the limit.
- **b. Read the physical key (`SDL_SCANCODE_GRAVE`) if the spike (#150) confirms it is reachable; otherwise fall back to a.** (picked)
- c. A different or second key (a decision change).

**Why b:** U1-11 says "the physical key left of 1", which only the scancode gives on DE, FR and Nordic layouts.

- [ ] Approved

**M2-Q6. Where save slot details appear** (#163)

- **a. A "Save slots" panel in the `~` overlay, also on GEN's Continue screen.** (picked)
- b. In the launcher options menu.
- c. Both.

**Why a:** one place, no extra screen space needed; b can be added later.

- [ ] Approved

**M2-Q7. macOS distribution** (#157)

- **a. Bare single files for osx-arm64 and osx-x64, ad-hoc signed, with a documented Gatekeeper workaround; `.app` and notarisation follow #19 signing.** (picked)
- b. An unsigned `.app` bundle in M2.
- c. No macOS build until notarisation.

**Why a:** arm64 refuses unsigned binaries; ad-hoc signing is free. Notarisation needs a paid Apple account, which is your call.

- [ ] Approved

**Plan shape.** 16 slices: the M2 critical path is #150, #151, then #152 / #153 / #154, then #155, then #157. #156, #158 and #160 have no host dependency and start now. M3 host features (#161 to #165) wait for #155. Character creation info (enhancement 4) is deferred until GEN's creation rules are mapped.

- [ ] Approved

## #160: Slot sidecar save rules

The sidecar (`PLAYERn.U1.json`) follows U1-15. These finer points had no rule, so the agent picked:

**A. Foreign, unreadable or newer-schema sidecar when the player presses `Q`** (superseded by the owner ruling below)

- ~~a. Never touch it; skip writing a sidecar. The record still saves, but that session's quest history is lost.~~ (picked overnight, superseded)
- b. Move it to `.json.bak` and write a fresh one (could overwrite an older `.bak`).

**Why a (superseded):** U1-15 then said a mismatched sidecar is "ignored, never deleted"; b risks losing the older backup.

**B. `Q` always writes a sidecar, even with no history** (picked), so the identity is on file from the first save. Alternative: write only once there is data.

**C. ~~A `schemaVersion` above 1 is treated as unreadable and left alone~~** (picked overnight, superseded by the owner ruling below). Alternative: read the known sections of a newer file and keep the rest.

**Owner ruling (2026-11-26), replacing A and C:** `Q` always overwrites an existing sidecar, whatever its state.

- Missing: a new file is written.
- Corrupt: it is overwritten and is now clean.
- Old, bad, unknown or newer schema: it is overwritten and is now up to date.
- A foreign identity is overwritten too.
- Creating a character (in an empty slot or as a replacement) writes the record and an empty sidecar together, overwriting any existing sidecar (owner, 2026-11-26).

Reading still never changes the file. The overwrite keeps the old file as `PLAYERn.U1.json.bak`, under the same U1-07 rule as every save. A file the OS will not open (locked, access denied, or a directory) still cannot be replaced, so it is skipped and the record still saves, as before. U1-15, formats.md, game-files.md and enhancements.md are updated to match.

**D. Quest history entry shape: `{castle, reward: "strength" | "gem", value, turns}`** (picked). For strength, `value` is the points gained; for a gem, the continent index. The issue gave no shape.

**E. Two-file atomicity is best effort** (picked). A crash between the sidecar publish and the record rename leaves a newer sidecar beside the older record; both share the identity, so it is harmless. True atomicity across two files is not available on the file system.

**F. A locked or unreadable old sidecar on character replacement is left in place** (picked) rather than blocking the replacement. Since the owner ruling it is the only case where no empty sidecar is written: the OS will not let the file be replaced, so it is skipped and the record still saves. A new character normally has a different seed word, so the old file is then ignored by identity mismatch, and the next `Q` overwrites it once it can be opened.

- [x] A and C replaced by the owner ruling above; B, D, E and F still pending approval

## Port differences recorded overnight

Each of these is a row in [bugs_and_differences.md](bugs_and_differences.md#deliberate-port-differences),
marked pending your approval. Approve here, or say which ones to change.

| Row | Issue | What differs | Why it was accepted for now |
|---|---|---|---|
| D4 | #139 | SPACE lift-off countdown glyphs: whether DOS repaints a glyph cell's background is unknown; the port draws lit pixels only. | The decompile does not settle it; the visible difference is a few pixels at most. |
| D5 | #140 | Hyperjump warp pacing is calibrated to DOSBox `cycles=500` from instruction counts (about 5.6 s). | DOS has no timing of its own here; same rule as sound (U1-13). |
| D6 | #149 | MONDAIN intro: the OUT view ring shows OUT's resting tile frame; an animated tile may be in a different frame. | The port does not keep OUT's exact animation phase across the handoff. |
| D7 | #154 | Game text is a fixed table of Consolas bitmaps (owner overruled M2-Q2 on 2026-11-27; see U1-19). | Cascadia Mono looked ugly; a bitmap table needs no font file or OS code. |
| D8 | #168 | SPACE fatal HP/food readout is shown for about one paint; DOS leaves it up through the exec and OUT's load. | The port has no exec or disk load to wait on. |
| D9 | #171 | ULTIMA curtain reveal pacing calibrated to DOSBox `cycles=500` (about 1 s). | Same rule as D5. |
| D10 | #167 | MONDAIN gem-lit poll waits 4 vertical retraces, fed at a nominal 60 Hz (about 5 polls a second lit, 6 dark). | The real retrace rate depends on the video mode; 60 Hz is the same convention as SPACE. |

- [ ] Approved (D4 to D10)

## #161: Overlay in SPACE and MONDAIN

The `~` overlay (U1-11) says to recheck SPACE and MONDAIN. Neither program reads free text (only GEN's name entry does), and the overlay key is
caught before the router, so it never reaches either key table. What was open was whether to open the overlay there at all.

- **a. Open it in every mode, SPACE and MONDAIN included. Opening calls `GameRunner.Pause`, which stops every clock, so SPACE's poll and retrace
  waits and MONDAIN's polls, flash, prompts and ending clock freeze and resume with no catch-up.** (picked)
- b. Open it everywhere except SPACE and MONDAIN (the key is swallowed there).
- c. Open it there, but let those clocks run behind it.

**Why a:** U1-11 says the overlay is available in the running game and play pauses while it is open; b makes the options unreachable for a whole stretch
of play, and c would let a fight or a flight continue unseen behind the dimmed screen. One exception stays: GEN's character name entry types the
key instead (a free-text field, `0c2c`). PC speaker sound already queued keeps playing while the overlay is open; it is audio, not game state.

- [ ] Approved

## #161: Video adapter in the overlay applies on restart

U1-11 and enhancements 2 list the video adapter as "live with reload". The adapter is chosen once at start and every session (launcher, GEN,
OUT, SPACE, MONDAIN, their text and tile sets) is built around it. Switching it mid-game means rebuilding sessions from Domain state, a Domain change
(U1-12 keeps Domain rules untouched here).

- a. Reload live: rebuild every session with the new adapter.
- **b. Save the choice at once and use it on the next start; the overlay line shows "applies on restart" until it matches the running adapter.** (picked)

**Why b:** nothing in DOS does a mid-game adapter switch, and the reload would reach into Domain. The live-apply registry (`OverlayApplier`) exists, so a
later option or a later live reload only registers a handler. To make "next start" true, the game now reads `video` from `settings.json` at start
(`--video` still wins for that run).

- [ ] Approved

## #163: Save slots page in the overlay

M2-Q6 picked a "Save slots" panel in the `~` overlay (also on GEN's Continue screen, where the overlay already opens). Open: how the page is reached,
what it shows and which texts it uses.

- **Reached with Tab (or Page Up or Page Down) from the options page; Tab (or those keys) again returns; Esc or `~` closes the overlay from either page. The page
  lists the four slots with a selection bar and shows the details of the selected slot below. Up and Down, or 1 to 4, select. It is read again each time the page is shown.** (picked)
- b. A "Save slots" row at the end of the options list that Enter opens.
- c. A separate key for the page.

**Why Tab:** the options list is a flat descriptor-driven menu with a fixed set of rows (#162 adds more), and a page is not an option; a row would mix a page link into
the option rows and the `Rows` the tests and #162 read. Tab is unused in every program the overlay covers (the overlay takes every key while open), and a hint line
`Tab: save slots` on the options page makes it discoverable. The page only appears when the host gives the overlay a `PlayerSlotStorage` (`GameOverlay.Slots`).

**Pure read.** `PlayerSlotStorage.ReadSummary` goes through the existing roster read (`ReadSlot`), so empty, usable and unusable are by exactly the GEN roster rules
(`SaveSlot.Read`: size, name bytes), plus the file's last write time. Nothing creates, replaces, backs up or touches a file; tests assert the bytes, the write time and the folder listing are unchanged.

**Level.** Shown, because the formula is traced: OUT `player_level` at `1000:b941` (listing.asm) is `IDIV` of the word at `DS:3a9e` (record `0x26`, experience) by `0x3e8` plus one, a signed division, so level = experience / 1000 + 1 as the game prints it on Z)tats (`A Level `). MONDAIN `1000:40e9` and SPACE `1000:6237` repeat it.

**Alive.** Hit points above zero and food above zero, the game's own death test (`CheckDeath`, [formats](formats.md)); a dead character shows the verbatim `, thou art dead` line (`DS:39fa`) after the name.

**Wording.** Game strings are used wherever the game has them; the host-only labels are listed in the D3 note of [bugs and differences](bugs_and_differences.md#deliberate-port-differences) as pending approval.

- [ ] Approved

## #164: Dungeon map and quest log pages

M3 asks for a dungeon map (enhancements 6) and a quest log (enhancements 8) in the overlay. The issue left these open: how the map shows facing and ladders, what a
recorded cell stands for, and how the quest log is worded. Picks follow; the host-only text is listed in D3 as pending approval.

**What is recorded.** Each time OUT draws a dungeon view (after every command, `9054`) a read-only observer (`DungeonSight`) marks the cells that view
reaches: the cell stood on, the cells ahead up to the first that stops sight or holds a visible monster (at most five), the cell on each side of the ones passed
(left out for the standing cell in a doorway, as the view does), and the cells beside a flanked monster. It runs whatever the settings, writes only to the slot
sidecar's `dungeonMaps` section, and touches no record, random draw or timer (U1-12). A map is keyed by entrance and level; `dungeonMaps` is ordered by last visit,
so the last entry is "the level seen most recently".

- **a. What a cell stores.** Open, wall, door, ladder up, ladder down. Chests, coffins, monsters and force fields are never stored: a cell holding one shows as
  open floor. (picked)
- b. Store force fields as well. Rejected: the Create and Destroy spells make and remove them for the visit only, so a spell-made field would stay on the map for good.

(Revised by [#187](#187-force-fields-on-the-map-and-keep-level-changes-owner-request-2026-11-27): force fields are stored, and a level generated again resets its seen cells, so a spell-made field no longer stays on the map.)

**Secret doors.** A secret door is drawn as a wall by the game, so it is stored as a wall. `Search` makes it a door and the next view stores a door. The level is
generated again each visit with the door hidden again, so the map never lets a wall replace a door: a found secret door stays a door. Nothing about an undiscovered
secret door is stored. (Revised by [Dungeon map reveals](#dungeon-map-reveals-owner-request-2026-11-26) and #183: a found door is hidden again when the level is left or generated again.)

**Facing (open question).**
- **a. A filled yellow triangle on the player's cell pointing the way the player faces (north is up, as the grid's y grows southwards), plus the game's facing name
  (`DS:0863` to `DS:087b`, "North" and so on) on the line above the map.** (picked)
- b. A letter or the cell colour only. Less readable at a glance.

**Ladders (open question).**
- **a. A green ladder icon on open floor (two rails, three rungs) with a small triangle at its top for a ladder up and at its foot for a ladder down.** (picked)
- b. The letters U and D, or the characters `^` and `v`. No game string exists for them, and the arrow for facing would be confused with them.

**Which level the page shows.** The level the player is on now, with the arrow; when not in a dungeon, the level seen most recently, with no arrow (the position is
not stored). The page shows the dungeon name (`DS:307c`) and the game's level label (`DS:0883`, "Level  5"). Nothing seen yet shows the host word `(none)`.

**Quest log wording.** Only ported strings: the castle name (`DS:307c`) as the heading, the quest the king gives (`DS:1328` with the landmark name, or `DS:12df` with
the monster at `DS:12f1`, `1302`, `1313` or `131d`; the king's own line breaks are joined with a space), `completed thy quest.` (`DS:1555`) once the quest is
done, and for a reward already given the king's own words (`DS:1361` to `DS:1382`, or the last lines of the `7738` gem screen). In progress comes from the record's
quest words (`0x3a + 2 * castle`, -1), done and not yet reported (1) too, rewards given from the sidecar's `questHistory`. The only host text is the marker `[ ]`
(in progress) or `[x]` (done), the title `QUEST LOG`, the word `(none)` and the key help. Up and Down scroll when the log is longer than the window.

**Settings.** `dungeonMap` and `questLog`: bool, off by default, live. A page is in the Tab cycle only while its setting is on (Options, Save slots, Dungeon map,
Quest log). The Tab hint on every page now names the next page.

- [ ] Approved

## Side panel beside the game frame (owner request, 2026-11-26)

The owner asked for the dungeon map and quest log while playing, not only behind the overlay, which pauses the game. Owner picks: **a side panel beside the frame;
the map only while in a dungeon, the quest log all the time; hotkeys hide or show each part when its setting is on.** Host-only; it reads the running session and
changes no rule, record or timer (U1-12).

- **Where.** A 256 x 400 panel (`SidePanelBuffer`, the overlay's pixel scale) to the right of the frame, as tall as the frame and 256/640 of its width, the pair
  centred (`FrameLayout.WithPanel`, for both scaling modes and both pixel shapes). The original 320 x 200 frame is drawn unchanged; while the panel shows it gets
  640/896 of the window width, so a 4:3 window shrinks it (a wide or full-screen window loses little). Nothing shows, and the frame keeps the whole width, when
  neither part has anything to show.
- **What.** Map part (option `dungeonMap`, only while in a dungeon): the page's title, the dungeon name, level and facing, the same grid and colours. Quest part
  (option `questLog`, whenever OUT runs): open quests before done ones, wrapped to 28 columns, as many lines as fit, then `...`. No new settings.
- **Keys (picked).** F11 hides or shows the map, F12 the quest log, for this run only (not saved). Every program maps F11 and F12 to a scan code DOS ignores
  (`InputRouter.ToDosKey`, SPACE and MONDAIN read only F1 to F10), so no original key is lost. A key whose option is off, a modified key, and any key before OUT
  starts or while the overlay is open reach the game as before.
- **Host text (D3).** `...` and the hints `F11: map` and `F12: quests` at the panel's foot (only for parts whose option is on).
- **Also fixed.** The map and quest log overlay pages printed "Esc or ~: close and continue" twice when another page followed in the Tab cycle; it now appears once.

**Owner, 2026-11-27:** approved.

- [x] Approved

## Dungeon map reveals (owner request, 2026-11-26)

The owner asked the map to show unfound secret doors and monsters. Both are things the game hides, so they sit behind their own option. Owner picks:
**a separate `mapReveals` option (bool, off by default, live); monsters only on cells already explored; each monster type as a letter and colour.**
This revises #164 ("nothing about an undiscovered secret door is stored"). Reading the session for it changes no rule, record, random draw or timer (U1-12).

- **Secret doors.** The map now stores a seen secret door as one (`s` in the sidecar) and, once `I` turns it into a door, as a found secret door (`S`) for the rest of
  that visit. The game generates a level again on every visit with its secret doors hidden, so leaving the level (a ladder, leaving the dungeon, death)
  or entering it again hides the found ones on the map too: the avatar must search again (owner, 2026-11-27, #183). Older maps upgrade on the next
  sighting (a door or a wall seen hidden becomes an unfound secret door). Drawing: unfound shows as the wall the game draws unless `mapReveals` is on, then as a grey `S` on dark grey; found always shows as a
  white `S` on the door colour (the player found it, so nothing is revealed).
- **Monsters (`mapReveals` only).** On the level the player is on, every monster standing on an explored cell shows as its letter, live each turn; cells never
  seen stay dark and hide what stands there. Invisible monsters (gelatinous cube, invisible seeker, the mimic) show too, as the option reveals hidden things.
- **Letters (host-only, D3).** One per type of the DS:3930 table, the first letter of the game name where it is free, otherwise another letter of the name or
  lower case (`S` is kept for the secret door, so Skeleton is `K`): R Ranger, K Skeleton, T Thief, r Giant rat, B Bat, s Spider, V Viper, O Orc, C Cyclops, G Gelatinous cube, E Ettin, M Mimic, l Lizard man,
  m Minatour, c Carrion creeper, t Tangler, g Gremlin, W Wandering eyes, w Wraith, L Lich, I Invisible seeker, P Mind whipper, Z Zorn, D Daemon, b Balron.
  Colours are EGA colours that read on the dark floor ([MonsterMarks](../../src/WorldDomination.Ultima.One/Presentation/Frames/MonsterMarks.cs)).
- **Legend (owner request, 2026-11-27).** Under the grid, on the overlay page and in the side panel (at most four rows there), one entry per letter the map
  draws: `S secret door` first, then each monster type on an explored cell of the players level in table order, the letter in its colour and the games
  name (DS:3930, `Mimic` for type 11). Entries pack two spaces apart. No letters, no legend.

**Owner, 2026-11-27:** approved.

- [x] Approved

## #165: Character editing (the traced bounds and the page)

Implements #143 after the option a pick above. Every bound was traced in the local Ghidra listings (segment `1000`); the catalog
([CharacterFields](../../src/WorldDomination.Ultima.One/Domain/Saves/CharacterFields.cs)) cites each one. Offered fields and bounds:

| Field (record offset) | Bounds | Evidence |
|---|---|---|
| Race `0x10` | 0 to 3 | GEN `08bc..08c4` (the race prompt accepts A to D) |
| Class `0x12` | 0 to 3 | GEN `0b53..0b5b` |
| Sex `0x14` | 0 or 1 | GEN `0a21..0a3d` (A or B) |
| Strength `0x18` | 5 to 99 | min: GEN `0e32` (allocation stops at 10), `0933` (`SUB [0a48],5`: Bobbit takes 5 from Strength); max: OUT `1b75`, `51e9`, `76a3` |
| Agility `0x1a`, Stamina `0x1c`, Charisma `0x1e` | 10 to 99 | min: GEN `0e32`; max: OUT `1b75`, `51e9` |
| Wisdom `0x20` | 5 to 99 | min: OUT `6324..6330` (the courtesan never takes Wisdom below 5); max as above |
| Intelligence `0x22` | 10 to 99 | min: GEN `0e32`; max as above |
| Coins `0x24` | 0 to 9999 | max: OUT `0774` (`award_coins`), `bdc3`; SPACE `640c`; MONDAIN `4573`. min: OUT `1c10` refuses a spend above the coins held |
| Food `0x28` | 1 to 9999 | max: OUT `bd2b`, SPACE `6374`, MONDAIN `44d3`. min 1: OUT `8e96` (food at 0 or below is death; the redraw `bd20` clamps below zero to 0) |
| Armour owned 1 to 5 (`0x56..0x5e`) | 0 to 255 | max: OUT `5da0`, `6b73`; min: `1ff4..2029` use armour only while not 0 |
| Weapons owned 1 to 15 (`0x62..0x7e`) | 0 to 255 | max: OUT `1b9e`, `5ca9`, `67b8`; min: `25bc..25d0` |
| Spells owned 1 to 10 (`0x82..0x94`) | 0 to 255 | max: OUT `6daa`; min: `1a6d..1a98` |
| Readied weapon `0x2a` / spell `0x2c` / armour `0x2e` | 0 to 15 / 0 to 10 / 0 to 5, and owned | OUT `ba63` (`cmd_ready`): an index inside the list (`bb4a..bb51`) whose count is not 0 (`bb6a`); callers `bb99`, `bbf3`, `bbc6` |

**Added 2026-12-27 (owner request).** Hit points (`0x16`, 1 to 9999: OUT `bc8f` clamps and stores 9999, below 1 is death) and the four gem counts (`0x4c..0x52`, 0 to 99). The game has no cap on gems (a bare `INC` at `7738`), so 99 is the owner's choice (2026-12-27).

**Not offered.** Experience: the owner's Q1 answer names stats (read as the six attributes), race, class, sex, gold, food and inventory, so
experience was not asked for (its clamp exists: HP, food, experience and coins are drawn through 0 to 9999 at OUT `bc8f`, `bcfa`, `bd65`, `bdb0`; adding
it is a one-line catalog change if wanted). Vehicles owned and the readied vehicle (the owner judged them too hard: they tie to the map), quests (the quest log is enough), position, the sound flag, the object table and the
turn counter: not in Q1, and the vehicle and object table tie to the map. Element 0 of the armour, weapon and spell lists (skin, hands, Prayer): `-1` in
a real save, always available, no bound. The name and the seed word: fixed (Q3, U1-15 identity). Every other byte is kept as it was.

**Choices made, awaiting owner review.**

- **Lower bounds.** The EXEs clamp the top of an attribute (99) but only the Wisdom floor is a clamp. The other minimums are the lowest value any EXE path stores
  (GEN's allocation floor of 10, the Bobbit Strength penalty, the Wisdom floor). This reads option a slightly loosely; the alternative is to offer 1 to 99.
- **Food starts at 1,** not at the clamp's 0, because 0 is death at the next check (`8e96`) and would destroy the character's gear (`c47c`).
- **Race and class do not adjust attributes.** GEN adds the race and class bonuses once at creation; editing only stores the value, so nothing is changed twice.
  The seed word was computed from Wisdom and class at creation and stays as it is (identity).
- **Readied items must be owned,** checked only for what the edit touches (so an old save that already breaks the rule is not refused for an unrelated change). In the
  overlay a readied item steps to the next owned one; to take away the last of the readied item, ready something else first.
- **One apply function.** `CharacterEditor.Apply` checks a `CharacterEdit` against the catalog and writes the words. The overlay calls it through
  `OutSession.EditCharacter` (in memory, on the running record, only while no prompt, animation, death or SPACE/MONDAIN handoff is active); the launcher
  calls it through `CharacterSlotEditor` (read slot, apply, `PlayerSlotStorage.UpdateSlot`, the staged write and sidecar OUT `Q` uses). Same edit, same bytes
  (tested). A value out of range is refused, never clamped.
- **Overlay page.** "Edit character" is in the Tab cycle only while OUT runs with a character loaded. Left/Right change by 1, Shift by 10, Ctrl by 100, Home and End jump to
  the lowest and highest. It shows "Edits are not saved until you press Q outdoors in the game." and, once edited, a red unsaved-edits line "Edited: written to the slot on the next Q." (shown once; a successful edit leaves the status line empty, #180)
- **No quit warning.** The original has no quit command (`Q` saves and keeps playing, `5b54`), so there is no exit path in the game to warn on; closing the window loses
  unsaved play of any kind, edits included. Documented, not warned.
- **Launcher.** An "Edit character..." button in the game's options menu opens a window: pick a slot, change values, Save. It needs the save and game folders the port's
  `--check` reported. It refuses a slot that now holds another character (name plus seed). Close the game first: if the game is running, its next `Q` is refused with "The confirmed save slot changed" (`VerifyOccupant`), so the edit stays on disk and the game reports an error.

- [ ] Approved

## #175: Character creation info page

Enhancement 4 asks for explanations while creating a character in GEN: what each stat does, what each race, class and sex changes, and the points left with a
preview of the result. The issue left open where it is shown. Options and pick follow; the host-only text is listed in D3 as pending approval.

- **a. An overlay page, "Creation info", reached with `~` during the GEN creation screens (picked).** It is only offered while GEN is on the creation screen and the
  `creationInfo` option is on. The overlay then opens on it (Tab goes to the options and back, Esc or `~` closes). It reads the `GenCreation` and changes nothing; like every
  overlay page it pauses GEN, so the screen under it is frozen. While allocating, Up and Down choose which attribute's effects to read.
- b. A panel drawn beside or under the GEN screen. Rejected: the GEN screens fill the 320 x 200 frame (allocation uses rows 0 to 20, the confirmation prompt row 22, the
  race, sex and class choices rows 19 to 22), so the free rows would hold one short line at most, and every line has to carry its address. Widening the window would
  change the frame the port keeps identical to DOS.
- c. One-line hints printed into free rows of the GEN screen. Rejected for the same room, and because it would put host text into the faithful frames.

**Why a.** GEN is drawn by `GenText` and `FrameComposer.Compose` from `GenSession` alone, and the page never touches either, so the creation frames are byte-identical with the
setting off (and on, with the overlay closed); tests compare the frames at every step. The page costs no room in the frame, can cite an address on each line and reuses
the paging, pause and settings the overlay already has. The limit of a: it is a pause, not a live side panel. The page shows the points left and the attributes as they are
when it is opened, and the result each race and class would give on top of them, so the preview is current each time it is opened, not while the player is pressing
the arrow keys. A true side-by-side view is a later change if the owner wants one.

**What is shown (each line has a listing address, the port member and the doc; [CreationInfo](../../src/WorldDomination.Ultima.One/Domain/Gen/CreationInfo.cs)).** Only formulas the port
has ported and documented; an attribute, race, class or sex with nothing traced shows nothing for that part.

| Choice | Effect | Address (`listing.asm`, segment `1000`) |
|---|---|---|
| Strength | Hit damage is random 2 to Strength + 8 x weapon number (outdoors, dungeons) | OUT `0c9a` (dungeon), `1015` (outdoors) |
| Agility | Hit chance Agility + 50 out of 100 | OUT `0c8c`, `1006` |
| Agility | Dungeon chest trap if Agility is below a roll of 1 to 75; Thief never | OUT `7bb1`, `7bb7` |
| Stamina | Dungeon monster hits if roll 1 to 255 is above Stamina / 2 + 8 x armour + 56 | OUT `880f` |
| Stamina | Outdoor monster attack hits if roll 1 to 255 is below 200 - Stamina / 2 - 8 x armour | OUT `8328` |
| Stamina | Tavern: a courtesan can approach after more than Stamina / 4 drinks | OUT `62f5` |
| Charisma | Sell armour: Charisma / 4 x armour number; sell weapon: (Charisma + 40) x n x n / 256 + 1 | OUT `680c`, `63d4` |
| Wisdom | Outdoor Magic Missile and Kill succeed below Wisdom + 50 of 100 (Cleric always) | OUT `199b`, `1980` |
| Wisdom | Spell price (200 - Wisdom) / 32 x spell number | OUT `6bac` |
| Intelligence | Food 5 - Int / 20 per lot; armour (200 - Int) / 4 x n; weapon (255 - Int) x n x n / 256 + 5; vehicle (200 - Int) / 5 x n x n | OUT `6e2d`, `67f1`, `63b3`, `7034` |
| Intelligence | Magic Missile damage random 1 to Int, then the weapon multiplier | OUT `12f2` |
| Intelligence | Last battle: spell works below Int + 160 of 249 (Cleric always), missile damage 2 to Int | MONDAIN `062b`, `0a80`, `0637` |
| Human, Elf, Dwarf, Bobbit | Int +5; Agi +5; Str +5; Wis +10 and Str -5 (no cap, so a Bobbit can end at Strength 5) | GEN `08e0`, `08fa`, `0914`, `092e`, `0933` |
| Male, Female | No stat change; sex is used only for words: the tavern tip (wench or lecher), the Z)tats label, and the castle shout (Wench! or Lecher!; the export does not disassemble the handler bodies, so the dispatch `2ca2` is cited) | GEN `0a2b`, `0a37`; OUT `5f9a`, `c093`, `2ca2` |
| Fighter, Cleric, Wizard, Thief | Str +10 and Agi +10; Wis +10; Int +10; Agi +10 | GEN `0b77`, `0b7c`, `0b9f`, `0bb9`, `0bd3` |
| Cleric | Outdoor casts and the last battle's spells always work | OUT `1980`; MONDAIN `0637` |
| Wizard | Can be sold spell numbers 1 to 10, other classes 1 to 6 | OUT `6cb4` |
| Thief | Never trapped by a chest; caught stealing in a castle about 15% against 30% | OUT `7bb7`; `5bbc`, `5bd0` |

**Left out for lack of evidence.** Allowed weapons and spells per class: OUT has no class check on readying, buying or casting beyond the lines above (the shop
class tests are `5bbc`, `6cb4`, `7bb7` and the cast test `1980`), so no class-to-weapon or class-to-spell list is shown. Race has no effect beyond GEN's bonus: no race
read was found in OUT (only the Z)tats readout, `c0b6`) or MONDAIN (only its status readout, `485e`); SPACE only lists the record. Charisma shows only selling prices; no other read of it was found. Wisdom's tavern loss, Intelligence's Mind whipper halving,
Mondain's resisted cast and the SPACE stat reads are traced but are not creation advice, so they are not listed. Anything else a stat might do in the original is not shown.

**Preview.** `CreationInfo.Resulting` adds a race and/or class bonus to the attributes (GEN adds them straight to the allocated value, with no cap), and
`GenCreation` now uses the same tables, so the preview and the creation cannot differ; tests drive `GenCreation` through the same keys and compare.

**Setting.** `creationInfo` (bool, default off, live; `GameSettings.CreationInfo`, `ultima1.options.json`). It is saved at once like the other overlay options.

- [ ] Approved

## Free turning (owner request, 2026-11-26)

The owner asked for a setting so that turning does not move the monsters. In DOS every dungeon command, turns included, ends with the monster pass (the view at `9054`
is drawn after it; ported as `DungeonRun.Act`), so a turn lets every monster in range step or attack. A gameplay change, so under U1-12 it is a separate,
labelled toggle, off by default.

- **Option.** `freeTurning` ("Free turning"), bool, live. Off is the DOS rule.
- **What changes.** When on, turning left, right or around skips the monster pass only: no monster moves and none attacks. The turn still counts (the turn
  counter advances), the view is redrawn and recorded, and the town and castle rules are untouched. Every other command (Forward, Pass, Search, Attack,
  Climb, Open, Unlock, Cast) keeps the monster pass. The random stream differs from DOS while it is on, as the skipped pass draws no numbers.
- **Host text (D3).** The option label `Free turning`.

**Owner, 2026-11-27:** approved.

- [x] Approved

## Turn count and coordinates (owner request, 2026-11-27)

The owner asked for two more settings, off by default and available in the overlay and the launcher: the steps made and the x/y coordinates. Owner picks:
**the game's own turn counter, shown in the side panel, with the overworld coordinates only.** Host-only; it reads the running session and changes no rule,
record, random draw or timer (U1-12).

- **Options.** `turnCount` ("Turn count") and `coordinates` ("Coordinates"), bool, live, off by default (`GameSettings`, `ultima1.options.json`).
- **Turns.** The 32-bit turn counter (`[8ba8]`, record `0xac`, `OutSession.Turns`), which counts every command, turns, Pass, failed moves and "Huh?"
  included, not only the steps that moved. Shown whenever OUT runs.
- **Coordinates.** The overworld position from the record (`OutSession.Position`), as the game stores it (0-based). Shown only on the overworld and
  not in the space view; hidden in towns, castles and dungeons.
- **Where.** One line each at the foot of the side panel, above a blank row and the key hints, in this order; the quest log stops a blank row above them.
  Either line alone makes the panel show. No hotkey.
- **Host text (D3).** `Turns: <n>` and `X: <x>  Y: <y>`, and the option labels.

**Owner, 2026-11-27:** asked for this and picked the counter, the place and the coordinates.

- [x] Approved

## #186: Map and quest log only in the side panel (owner request, 2026-11-27)

Playing with the side panel on, the owner found the "Dungeon map" and "Quest log" overlay pages of #164 add nothing: the side panel already shows both
live, and the overlay map cannot browse other dungeons or levels. This revises #164 ("A page is in the Tab cycle only while its setting is on").

- **Removed.** Both overlay pages, their Tab entries, the quest log scrolling (Up/Down) and the page key help `Up/Down: scroll`. The overlay keeps its
  options page and the save slots, creation info and edit character pages.
- **Kept.** The `dungeonMap` and `questLog` options, in the overlay options and the launcher; they now only switch the side panel parts (map in a
  dungeon, quest log whenever OUT runs), live. The map is still recorded in the slot sidecar whatever the setting, and the quest history too.

**Owner, 2026-11-27:** asked for this.

- [x] Approved

## #187: Force fields on the map and keep level changes (owner request, 2026-11-27)

The owner found that force fields (barriers) are missing from the dungeon map, that the Destroy spell removes one, and that fields come back when
the player changes level or enters the dungeon again. In DOS every level change and every entry runs `generate_dungeon_level` (4761): the layout
(walls, secret doors, doors, the extra walls and force fields, ladders) comes from a fixed seed, so destroyed fields are back, created ones and
created ladders are gone, and secret doors are hidden again. Create and Destroy are `cast_spell_effect` (13a8).

- **The map shows force fields (always).** The view draws them (they do not stop sight), so this reveals nothing. A field is stored as `f` in the
  sidecar and drawn as a red `=` on dark red (`F` until #188), with the legend entry `= force field` after the secret door. A destroyed field is seen as open floor
  on the next drawn view, a created one as a field.
- **The map follows a level generated again (agent pick).** When the game generates a level (a ladder, or entering the dungeon), every seen cell
  of that level takes what the new level holds. This brings back destroyed fields, drops created fields and ladders, and hides found secret doors
  again (the #183 rule, now for the level the player arrives on). Leaving the dungeon or dying still hides found secret doors on every level (#183).
- **Option `keepLevelChanges` ("Keep level changes"), bool, live, off by default.** A gameplay change (U1-12). While on, climbing to another level
  keeps the level left's destroyed force fields and found secret doors, and a level visited before in this visit gets them back once generated; the
  map keeps them too. Leaving the dungeon or dying resets everything, as the next visit generates level 1 again. Turning the option off drops what
  was kept at the next ladder. Only those two kinds of change are kept (the owner's ask): created fields and created ladders still vanish, as in DOS.
  The kept cells are worked out from the layout seed with a separate generator, so the game's random stream is untouched.
- **Host text (D3).** The option label `Keep level changes`, the mark `=` (was `F`, #188) and the legend word `force field`.

**Owner, 2026-11-27:** asked for the map to show fields, and for the option (remember destroyed fields and secret doors between levels, always reset
when leaving the dungeon).

- [x] Approved

## #181: Window icon and title (owner request, 2026-11-27)

The game window and taskbar showed MonoGame's default icon: MonoGame DesktopGL takes the window icon only from an embedded BMP resource named
`Icon.bmp`, and the exe's `ApplicationIcon` is used by Explorer alone. The launcher's Avalonia windows set no icon either. The title showed
technical details with the enum casing, for example `Ultima I - Overworld (Ega, slot 3)`.

- **Icon.** The branding icon is embedded as `Icon.bmp` in the game (a 128 x 128, 32-bit BMP with alpha, made from `media/icon-256.png`
  by `scripts/New-WindowIcon.ps1`) and as `LauncherIcon.ico` in the launcher, set on every launcher window.
- **Ultima I icon (owner request, 2026-11-28).** The game now uses its own icon, `src/WorldDomination.Ultima.One/Application/Media/icon.png` (cropped from the Steam library hero image): it
  becomes `Media/icon.bmp` (the window) and `Media/icon.ico` (the exe) via `scripts/New-WindowIcon.ps1 -Source ... -Target ... -IconTarget ...`.
  The launcher keeps the branding icon.
- **Title (owner pick: name and stage).** `WorldDomination Ultima I - <stage>`, with no adapter or slot: Main Menu, Character Selection, Character
  Generation, Character Replacement, Save Error, then where the player is: Overworld, Town, Castle, Dungeon, Space or Mondain; `(asset load error)` is
  appended when a trip's files cannot be loaded, and the bare app name is shown during the launcher intro. Message box titles use the same app name.
  `WindowTitle.Of` works the title out from the live scene and the host shows it after every drawn frame, so it follows the zone (#184; the first
  version set it only when a program started).

**Owner, 2026-11-27:** asked for this and picked the title form.

- [x] Approved
