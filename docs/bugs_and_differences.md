# Known bugs and port differences

Index of bugs and quirks in the DOS originals, plus deliberate differences in the port.
The linked notes document the behaviour; this file records how the port handles it.
Claims about original DOS behaviour need evidence, not memory or hearsay.

**Policy.** A bug that does not crash is kept as-is (faithful port). A bug that would crash, hang, corrupt memory or
corrupt a save is made safe, and the deviation needs `review:human` approval (see [workflow.md](workflow.md)).

| Status | Meaning |
|---|---|
| Kept | Original behaviour reproduced; harmless |
| Fixed | Port deviates to avoid a crash or corruption |
| Not ported | The affected feature is not in the port yet; keep the behaviour when it is |
| Refuted | Reported, but the disassembly shows it does not happen |
| Different | Deliberate deviation from the original, approved by the owner |

| # | EXE | Where | Detail | Crash risk | Status |
|---|---|---|---|---|---|
| 1 | OUT | `b4c3` `random_range` | [OUT-dungeons.md](exe/OUT-dungeons.md), [OUT.EXE.md](exe/OUT.EXE.md) | No | Kept (`DungeonRandomRangeTests`) |
| 2 | OUT | `249d` `princess_adjacent` | [OUT.EXE.md](exe/OUT.EXE.md#rescuing-her-princess_reward-4bd6) | No | Kept (`CampaignTests`) |
| 3 | OUT | `8a04` `dungeon_monster_step` | [OUT-dungeons.md](exe/OUT-dungeons.md) | No | Kept (`DungeonCombatTests`) |
| 4 | OUT | `4761` `generate_dungeon_level` | [below](#4-out-of-grid-write-in-dungeon-block-placement-refuted) | No | Refuted |
| 5 | OUT | `0476` `play_sound` routines | [Sound notes](exe/OUT.EXE.md#sound-play_sound-10000476-and-cmd_noise-100058bd): pitch comes from CPU-speed delay loops. The port fixes 4 µs per loop (Steam DOSBox `cycles=500`). On other CPU speeds the original sounds higher or lower. The same 2 µs-per-instruction reference timing sets the busy keyboard poll of MONDAIN `1ea8` (9,998 polls of about 52 instructions, 1.04 s); on other CPU speeds the original is shorter or longer. Retune `OutSounds.LoopSeconds` if the owner finds the port sounds different. | No | Different |
| 6 | OUT | `0476` `play_sound` routines | The original busy-waits, freezing the game until the sound ends. The port plays the sound in the background. | No | Different |
| 7 | OUT | `0476` `play_sound` routines | Sounds queue and play in order, but at most two wait at once; a further sound replaces the oldest waiting one (rapid key repeat), where DOS would slow the game to match. SPACE's sound-9 star tick (`1c34`, `1dd0`; twice per front-view poll) is skipped whenever another sound is waiting, so it cannot push out a beam. Each sound also has 40 ms of lead-in silence so the audio device does not clip the ~5 ms footstep (`PcSpeakerQueue`). Dropping the oldest rather than the newest waiting sound came with SPACE sounds (#93) and applies to every module; owner-approved 2026-11-24. | No | Different |

## 4. Out-of-grid write in dungeon block placement: refuted

Claimed in the dungeon-navigation PR (#35): the lowest roll of the 16-entry block table indexes one word before
`DS:3820`/`DS:3840` and writes outside the 11x11 grid. It does not happen.

```
48aa  MOV AX,0x10 ; PUSH AX        hi = 16
48ae  MOV AX,0x1  ; PUSH AX        lo = 1
48b2  CALL b4c3                    random_range(1,16)
48b7  DEC AX                       k = result - 1
48c3  SHL AX,1 ; MOV SI,AX         word index into 3820 / 3840
```

`b4c3` returns a value in `lo..hi`, so `k` is always 0..15 (checked over all 1,024 masked states). The tables are never
read before their start, so there is no out-of-grid write. The port's `index < 0` skip was dead code and was removed.

## Adding an entry

1. Document the behaviour at its address in `docs/exe/`, then add a row here that links to it.
2. State whether it can crash, hang, or corrupt state or a save.
3. Record the port's handling and link the test or commit.
4. If the port deviates from DOS, mark it `review:human`.

## Deliberate port differences

Not bugs in the original: places where the port intentionally differs from DOS, including host behaviour and asset validation. Each needs human
approval (`review:human`); record the approval here.

| # | EXE | Where | Original | Port | Approval |
|---|---|---|---|---|---|
| D1 | ULTIMA | `0586` `draw_loading_screen` ([ULTIMA.EXE.md](exe/ULTIMA.EXE.md#the-loading-screen)) | On screen only while the castle picture loads from disk (a few ms on modern storage, so effectively invisible) | Held for at least 3 seconds; any key skips the wait and is not passed on to the intro. Host-only change in `UltimaGame` | Project owner, in session |
| D2 | All | [Original DOS assets](game-files.md#original-dos-assets) | DOS runs the original executables, which read the data banks with no validation. | Never reads the EXEs: their text and data are ported into source, and startup only checks that all five are present ([U1-16](decisions.md#ultima-i-mvp-decision-register)). Reads the `.BIN` data banks without executing DOS code, keeping checks for missing or truncated required data, supported layouts, and values needed to decode safely. Unused trailing bytes are ignored. | EXE handling: project owner on #81, 2026-11-24. Data-bank checks: pending human review in #54 |
| D3 | All | Text with no DOS counterpart ([U1-16](decisions.md#ultima-i-mvp-decision-register)) | DOS shows no text at these moments, or a disk prompt ("Insert Ultima I diskette") where the port reports a missing file. | Keeps host-only text: window titles; command-line usage and argument errors; save-safety text required by [U1-07](decisions.md#u1-07-m1-save-storage) (the `Saves:` path label, `Replace slot N? (Y-N)`, `No usable saves. Press ESCAPE.`, invalid or unreadable roster rows, save-failure details); missing-file and EXE presence errors; the startup game-file check box (lists each missing or too-short game data file (`.BIN`, `CASTLE.4`, `CASTLE.16`), the game folder and the next step: copy the files from your Ultima I install, or pass `--game-dir`); hints (`Arrow keys to move`, the SPACE help and status rows, `Press a key to return.`, `Landed.`, the ` [key]` suffix on notices); refusals where DOS would hang or the port lacks a feature (`Damage roll cannot finish.`, `Location not supported.`, `Off-map placement unsupported.`, `No supported parking tile.`); and unreachable defensive messages. **Pending approval (#163, save slot details panel):** the page title `SAVE SLOTS`, its key help (`Up/Down or 1-4: select slot`, `Tab: options    Esc or ~: close and continue`) and the options page hint `Tab: save slots`; the row words `(empty)` and `Unusable: ` (followed by the roster problem text); the labels `Weapons: `, `Armour: `, `Spells: `, `Gems: `, `Quests: N done, N in progress`, `Alive` and `Saved: yyyy-MM-dd HH:mm` (local time of the file). **Pending approval (#164, dungeon map and quest log pages):** the page titles `DUNGEON MAP` and `QUEST LOG`, the empty-page word `(none)`, the quest log markers `[ ]` (in progress) and `[x]` (done), the key help (`Up/Down: scroll    Esc or ~: close and continue`, `Esc or ~: close and continue`, `Tab: <next page>    Esc or ~: close and continue`, and the options page hint `Tab: <next page>`, with the page names `save slots`, `dungeon map` and `quest log`), and the option labels `Dungeon map` and `Quest log`. The map itself is drawn without text; the dungeon name, level label and facing name, the castle names and every quest and reward line are verbatim DOS strings. Everything else on the page is a verbatim DOS string (the Z)tats header `Player: `, `A Level `, sex, race and class, the status labels `Hits:` `Food:` `Exp.:`, `Gold crowns..` `Silver pieces` `Copper pence.`, the attribute and item names, `, thou art dead`). Every other game text is the verbatim DOS string. | Project owner on #81, 2026-11-24 |
| D4 | SPACE | `3a4e` `liftoff_countdown` over OUT's frame ([SPACE.EXE.md](exe/SPACE.EXE.md#messages-and-the-text-log-78)) | The digits and `..` are BIOS/ROM text glyphs written on OUT's bottom row; whether a glyph cell also repaints its background is not established by the decompile. | The host draws its own font, writing only the lit glyph pixels over OUT's pixels (a cell's background is left as it was). If DOS clears the cell background, a few OUT pixels around the digits differ. | Pending owner approval |
| D5 | SPACE | `2003` `cmd_hyperjump` warp passes (`213f`, `2164`), `1c2a` `advance_stars` ([SPACE.EXE.md](exe/SPACE.EXE.md)) | Pass 1 (201 steps) draws every star without erasing, then pass 2 (200 steps, same seed) erases them. Neither pass waits for a retrace, so DOS paces them by CPU speed alone and the trails are on screen for as long as pass 1 takes. | The port draws the same 401 steps one at a time, paced to the Steam DOSBox `cycles=500` (500,000 instructions per second, as in row 5): 40 stars x 121 instructions + 640 = 5,480 instructions (10.96 ms) per pass 1 step and 40 x 199 + 640 = 8,600 (17.2 ms) per pass 2 step, about 5.6 s in all (`SpaceWarp`). The instruction counts are tallied by hand on the CGA/Tandy `put_pixel` path and the crosshair erase is an estimate, so the pace is an approximation. The final picture is DOS's end state. The earlier port also cleared the viewport first, which DOS does not do. **Awaiting owner approval of the timing** (`review:human`). | Owner chose the animated warp on #140; the timing approximation awaits approval |
| D6 | MONDAIN | `1de6` intro over OUT's last view ([MONDAIN.EXE.md](exe/MONDAIN.EXE.md#intro-and-dialogs), #149) | The view ring outside the `047d` box shows the tiles OUT last drew, including any animation frame in flight. | The ring is OUT's resting tiles (`OutSession.DrawView`), so an animated tile can be in a different frame from DOS. | Pending owner approval |
| D7 | All | Game text font ([U1-19](decisions.md#ultima-i-mvp-decision-register), #154) | Text is drawn by the BIOS 8 x 8 ROM font. | Text is Cascadia Mono (SIL OFL 1.1, embedded), rasterised once into 1-bit 8 x 8 masks, so the pixels differ from the earlier Consolas look and from DOS; they are identical on every OS. Caps fill rows 0-5 and descenders rows 6-7 of the cell. ► and ◄ stay the IBM bitmaps. The CP437 shade blocks (░ ▒) come out blank and ▓ solid. Accents on capitals (Ä Å É Ö Ü Ñ) and on ì í clip at row 0, so they match the base letter; block glyphs (█ ▄ ▀ ▌ ▐ ■) are inset by a pixel. Game text uses only ASCII, ► and ◄; these reach the screen only through a player name. | Auto-decision M2-Q2, [pending owner review](auto-decisions.md#m2-and-m3-design-questions) |
| D8 | SPACE | `0f25` `fatal_return`, `0ebd` `return_to_out` ([SPACE.EXE.md](exe/SPACE.EXE.md#messages-and-the-text-log-78), #168) | After `62d8`/`6343` print HP and food in red, `0ebd` writes `inuse.u1` and `execl`s OUT. The readout stays on screen through the exec and OUT's load, until OUT repaints. | The readout is painted once and OUT's first frame replaces it at once, so it is visible for about one paint. No delay is added. | Pending owner approval |
| D9 | ULTIMA | `0926` `curtain_reveal_logo` timing ([ULTIMA.EXE.md](exe/ULTIMA.EXE.md#curtain-reveal-0926-171), #171) | The logo is drawn column by column with no wait, so its pace is CPU speed alone, after a `fill_rect` of rows 20-83. | The port pays the same 8,800 column steps from a time budget calibrated to the Steam DOSBox `cycles=500` (500,000 instructions per second, as rows 5 and D5): 488,129 instructions (976.3 ms) for the reveal plus about 6,548 (13.1 ms) for the clear, 0.989 s in all (`LauncherCurtain`). Counts are tallied by hand from the listing on the CGA/Tandy `put_pixel` path, with the `rep stosb` iterations counted as one instruction each, so the pace is an approximation. The cleared area and step order match DOS. **Awaiting owner approval of the timing** (`review:human`). | Pending owner approval |
| D10 | MONDAIN | `1b46` `main_poll_key`, `3cf1` `wait_retraces` ([MONDAIN.EXE.md](exe/MONDAIN.EXE.md), #167) | With the gem lit (`DS:0190` nonzero) an empty main-loop poll waits two BIOS ticks and then four vertical retraces (port 3DAh), not three ticks; the retrace period is the display's refresh rate. | The port counts the four retraces at a nominal 60 Hz (the convention of SPACE's `FrontRetraces`), so a lit poll takes 0.1765 s against 0.1648 s dark. DOS's real rate depends on the video mode and monitor, so the pace is an approximation. **Awaiting owner approval of the nominal rate** (`review:human`). | Pending owner approval |
| D11 | All | Host dialogs (`IHostDialogs`, #155) | No dialogs exist in DOS | The SDL message box is modal and blocks the game loop while open, so the game clocks do not tick meanwhile (the WinForms MessageBox kept the timer running). Host-only | Host-only note, awaiting owner review |
| D12 | All | Keypad keys with NumLock off (#155) | The BIOS reports scan codes | SDL reports the keypad keys as keypad keys rather than arrows; `InputRouter` handles both. Host-only | Host-only note, awaiting owner review |
