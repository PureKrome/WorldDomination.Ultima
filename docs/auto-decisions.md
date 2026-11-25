# Auto-decisions awaiting owner review

The owner delegated these decisions overnight (2026-11-26, from 01:04 +11:00) so blocked issues
could move. Each entry lists the options, the one the agent picked and why. Review each one:

- **Approve:** nothing needs to happen. Tick the box.
- **Reject:** write the option letter to use instead. The agent will refactor to it.

Decisions that the owner approves move to [decisions.md](decisions.md) or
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
