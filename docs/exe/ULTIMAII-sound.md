# ULTIMAII.EXE: the PC-speaker routines (U2-G sound)

Status: **the speaker model is ported** (`Two.Domain/Sound`, tested asset-free); **the host renders and plays it** (PCM through MonoGame, in the background, decided U2-G2, see [u2-host.md](../u2-host.md#speaker-sink-accepted-u2-g2)); **`GameSession` plays them at the [call sites](#call-sites)**, including the plane, the idle loop and [space flight](#space-flight).
Evidence: the code bytes of `5c95-5fe0` of the installed `ULTIMAII.EXE`, disassembled read-only (the file was only read; nothing was written to the game folder), checked
against the earlier notes in [ULTIMAII-boot.md](ULTIMAII-boot.md#sound-path) and [ULTIMAII-data.md](ULTIMAII-data.md). No Ghidra export of this EXE was used. Addresses are `1000:xxxx`.

## How the speaker is driven

Only port I/O, no BIOS or DOS call. `speaker_start` (`5cb2`) writes `0xB6` to port `43h` (channel 2, mode 3, square wave), the divisor to port `42h` (low, high) and then, when
`[54d]` is 0, sets bits 0-1 of port `61h` (the gate). `speaker_set_divisor` (`5cd2`) writes a new divisor and then spins; `speaker_stop` (`5ce4`) writes the saved port `61h` back.
The frequency is `1,193,182 / divisor` Hz (a divisor of 0 counts as 65,536).

**Every tone is timed by a busy loop.** The length loop (`5cda-5ce1`, copied inline at `5d40`) is `MOV AX,[58c]`, `DEC AX` / `JNS` until the word goes negative, `DEC CX`, `JNZ`:
`3 + 2 x ([58c] + 1)` instructions per count, so 5 per count at the start speed (`[58c]` = delay table entry 6 = 0 while `[74]` < `0x68a`, see [ULTIMAII-boot.md](ULTIMAII-boot.md#sound-path)).
A count of 0 wraps and runs 65,536 passes. The original is frozen for the whole sound: the callers do not return until the routine does. The port's host plays in the background instead (decision U2-G2, difference D29).

## Routines

| Address | Name | What it does |
|---|---|---|
| `5c95` | `beep` | Skipped when `[54d]` != 0 (3 instructions). Else start (divisor `0x500`), set-divisor with count `0x4000`, stop. 932 Hz. |
| `5cb2` | `speaker_start` | 16 instructions: mode and divisor (the divisor is in effect after the 8th), save port `61h` in `CS:[5c90]`, gate on after the 14th. |
| `5cd2` | `speaker_set_divisor` | 5 instructions, the new divisor, the length loop, `RET`. |
| `5ce4` | `speaker_stop` | 4 instructions to the gate off, then `POP`, `RET`. |
| `5ced` | `tone_speaker` | Bit-banged tone: mode, divisor, gate on, spin `CX` (`DEC` / `JNZ`), gate off. Called only from `5f63` and `5f88`. Not modelled (see below). |
| `5d09` | sequence player | `BX` = 0-2 picks a record from the pointers at `CS:5d9b`. Each note is a duration byte and a divisor word; the count is the byte times 256; divisor `0xffff` is a rest; a zero duration ends. Skipped when `[54d]` != 0 (11 instructions). |
| `5ec7` | sequence 0 | Skipped when `[54d]` != 0 (3 instructions); else `BX` = 0 and `5d09`. |
| `5da9` | `tone_sweep` | `AX` start, `BX` end, `CX` step, `DX` notes, `BP` dwell (halved to the count at `5db8`). See below. |
| `5e3b`, `5eac`, `5ed7`, `5ef2`, `5fa6`, `5fc3`, `5fe0` | wrappers | Load the constants below and call `5da9`; they do not test `[54d]` themselves (the test is in `5da9`). |
| `5e56` | `sound_sweep_a` | 24 notes: divisor from `0x600` up by `0x40`, count from `0x400` down by `0x20` while it stays above `0x100`. |
| `5e83` | sweep | 33 notes: divisor from `0x800` down by `0x40` while the subtraction stays non-negative (so the 33rd note is divisor 0), count from `0x100` down by 2. |
| `5f0d` | `sound_sweep_b` | See "Not modelled". |

### `tone_sweep` (`5da9`)

1. Skipped when `[54d]` != 0 (4 instructions: `CMP`, `JZ`, `JMP`, `RET`). Else it saves `AX`, `BX`, `CX` into `CS:5da1`, `5da3`, `5da5`, halves `BP` and calls `speaker_start` with the **start** divisor `AX`.
2. `0 - CX` decides the direction: when the result has bit 15 set (`CX` from 1 to `0x8000`) the sweep **rises**: it starts at `AX` and adds `CX` while the sum stays below `BX` (`JB`); the step is stored unchanged. Otherwise (`CX` = 0 or `0x8001-0xffff`) the stored step is `0 - CX` (so `0xffff` is 1) and the sweep **falls**: it starts at `BX` and subtracts while the result stays above `AX` (`JNBE`).
3. At the end of a run it turns round: a rise that reaches `BX` continues from `BX` down; a fall that reaches `AX` continues from `AX` up. Each note is a `speaker_set_divisor` of the current value with count `BP / 2`.
4. `DX` is decremented after every note and the sweep stops at 0, so `DX` notes sound (0 wraps to 65,536). Then `speaker_stop`.

The first divisor is programmed by `speaker_start` at the **start** value and the first note replaces it a few instructions later, so a falling sweep has a 16-instruction lead note at `AX` before its first note (a rising sweep's first note has the same divisor, so the two merge).

### The wrappers' constants (read from the code bytes)

| Routine | `AX` start | `BX` end | `CX` step | `DX` notes | `BP` dwell | Count | Direction | Callers (call sites checked on instruction boundaries) |
|---|---|---|---|---|---|---|---|---|
| `5e3b` | `0x100` | `0x4000` | 1 | `0x1000` | `0x80` | `0x40` | rises | `28cd` (the trap step) |
| `5eac` | `0x300` | `0x1000` | 2 | `0x200` | 8 | 4 | rises | `0bb9`, `1354`, `35ed` |
| `5ed7` | `0x200` | `0x3000` | `0x20` | `0xe00` | 8 | 4 | rises | `2bf8`, `2e99`, `360e`, `72df` (once per pass of the ending) |
| `5ef2` | `0x800` | `0x1800` | `0x47` | `0x800` | 8 | 4 | rises | `0bc9`, `0fb5`, `136b`, `24da`, `2509`, `28d0`, `28d3`, `28d6`, `28d9` |
| `5fa6` | `0x2f8` | `0x320` | `0xffff` | `0x50` | `0xf00` | `0x780` | falls | `26a5`, `26f2`, `2c3b`, `7335`, `734c` |
| `5fc3` | `0x492` | `0x4c0` | `0xffff` | `0x5c` | `0xb00` | `0x580` | falls | `0e87`, `0ed9`, `0f28`, `0f5c`, `31b0` |
| `5fe0` | `0x400` | `0x1000` | 1 | `0x200` | `0x80` | `0x40` | rises | `2bc1`, `2e17` |

Other callers: `5c95` from `0a30` (the end of a refused command), `12ca`, `13cf`, `13f9`, `142e`; `5ec7` from `08e3`, `2557`, `2575`, `2590`, `3a5f`; `5e83` from `317f`, `31aa`, `31dc`, `323e`.
(`5fa6` matches the caller list of the boot notes exactly. A few callers are in dungeon code that is not ported yet.) Space flight drives the speaker itself: `7276` and `7289` switch the gate
(`cs:[6998]`), `6c4c` and `726b` call `5cd2` with a count of 1 (`SpaceFlight`); that path is [its own model](#space-flight), not the routines above.

## Call sites

`GameSession` (`GameSession.Sound.cs`) asks for each sound at the call below and hands everything one action asked for to `ISpeakerOutput.Play` as one entry. A scan of the code bytes for direct calls finds exactly these sites. They are listed in the order of the code; "refused"
and similar words name the branch the call is in, read from the bytes around it.

| Site | Sound | When the original plays it |
|---|---|---|
| `08e3` | `5ec7` | every pass of the `CMD:` idle loop while the avatar `[13]` is `0x26` |
| `0a30` | `5c95` | the end of every command that leaves through `0a30` (a refusal, `GameSession.Refuse`; not `0a33`, where every command ends) |
| `0bb9`, `0bc9` | `5eac`, `5ef2` | the monsters' turn, once per attack (`MonsterTurnResult.Attacks`): `5eac`, then for the first `Hits` of them also `5ef2` between two flashes |
| `0e87`, `0ed9`, `0f28`, `0f5c` | `5fc3` | after `LEGS PARALIZED!`, `ARMS PARALIZED!`, `MAGIC MISSILE!` and `SLEEP SPELL!`, between two flashes; before the protective item is tested, so also when the attack is turned aside |
| `0fb5` | `5ef2` | Minax's strike for 100 hit points, between two flashes |
| `12ca` | `5c95` | dungeon turn: the torch burned out |
| `1354`, `136b` | `5eac`, `5ef2` | dungeon turn: a monster swings (hit or miss); the swing hits, between two flashes |
| `13cf`, `13f9`, `142e` | `5c95` | dungeon turn: torch blown out, food stolen, `YOU FEEL A STRONG MAGIC!` |
| `24da`, `2509` | `5ef2` | the field with the RING; the field without it, between two flashes (`StepEffects.RingFieldCrossed`, `RingFieldBurned`) |
| `2557` | `5ec7` | a step on the horse (avatar `0x22`): once, a wait, then the walking path (`264e` calls `2575`), so three sounds in all (`StepEffects.FootstepSound`) |
| `2575`, `2590` | `5ec7` | a step on foot (and in the plane, whose `2607` calls `2575` through `2626`): twice, each followed by a wait, before the food and the terrain test. The ship (`2619`) makes none (`StepEffects.FootstepSound`, [below](#the-walking-sound)) |
| `26a5`, `26f2` | `5fa6` | the era gate: before the map changes and after the new view is drawn (`StepEffects.EraGateSound`) |
| `28cd`, `28d0`, `28d3`, `28d6`, `28d9` | `5e3b`, then `5ef2` four times | the dungeon trap, after `ARGH! A TRAP!` |
| `2bc1` | `5fe0` | `A`ttack: every swing, after the direction and before the target is looked for |
| `2bf8` | `5ed7` | `A`ttack: after `--HIT!!!` |
| `2c3b` | `5fa6` | tile `0x40` (Minax) was hit by `A` or `F` and **survives**, after a flash and before she jumps (`CombatEventKind.MinaxDisplaced`); not a kill |
| `2e17`, `2e99` | `5fe0`, `5ed7` | `A`ttack in a dungeon: every swing; after `HIT!`, between two flashes |
| `317f`, `31aa` | `5e83` | `C`ast refused: no wand or staff; no charge left |
| `31b0` | `5fc3` | `C`ast: a charge is about to be used |
| `31dc`, `323e` | `5e83` | `-FAILED!`: outside a tower or dungeon; the dungeon spell that fails |
| `35ed`, `360e` | `5eac`, `5ed7` | `F`ire: after the direction; the shot hits |
| `3a5f` | `5ec7` | the plane's flight loop, once a round (one cell flown), each its own action ([the plane on the host](ULTIMAII-space.md#the-plane-on-the-host)) |
| `72df` | `5ed7` | the ending, once per stamping pass (64) |
| `7335`, `734c` | `5fa6` | the ending: after `YOU FEEL A STRANGE FORCE!`; after `MAPX30` is loaded |
| `6c4c` | `5cd2` (count 1) | the star pass of the first two modes (0 and 1): after every star the sweep divisor `cs:[6990]` changes by the step and is programmed ([space flight](#space-flight)) |
| `6c59` (to `7242`, `7258-726e`) | `7276`, `5cd2` (count 1) | the star pass of the other modes: when the blip counter reaches 0 and the speaker is off, one `random_byte` draw gives the divisor `((draw & 0x1f) + 1) << 8`; `7276` starts the speaker (`5cb2`) with it and `726b` programs it (`cs:[6994]` = `0x18`) |
| `724b` (to `7289`, `7292`) | `5ce4` | the same, when the speaker is on: stop it (`cs:[6994]` = `0xe0`) |
| `6e30` | `7276` | the start of each hyperwarp-in, before the first pass of mode 0, with divisor `0x2200` (`BX` is still the sweep start); only when the speaker is off |
| `6a74`, `7203`, `723e` | `7289` | the end of the flight: the explosion, the sun, a landing on Earth, a landing elsewhere; only when the speaker is on |

### Space flight

The flight drives the speaker itself (`6c4c`, `726b`, `7276`, `7289`) and never waits for a tone: `5cd2` with a count of 1 is 5 instructions of length loop at the start speed (plus the call), so the divisor changes after each star and the tone lasts until the next change. `[6998]` is the flag (0xff off, 0 on): `7276` calls `5cb2` (the divisor in `BX`, the gate on when `[54d]` is 0) only when it is off, `7289` calls `5ce4` only when it is on. `[54d]` is tested only inside `5cb2`, so Ctrl+S changes nothing for a tone already running and a flight begun with the sound off stays silent for good.

Port: `SpaceFlight` records each call as a `FlightSpeakerEvent` (action, divisor, number of stars of the pass moved so far; `TakeSpeakerEvents`). `FlightSpeaker` (`Two.Domain/Sound`) keeps the gate and divisor between passes and turns the calls of one pass into one `SpeakerTimeline` as long as the pass (`CommandTiming.StarPassTotalInstructions`, the accepted U2-G5 estimate of 125 instructions a star plus the pass's wait): call `k` happens `k` x 125 instructions into the pass and the wait runs under the last state. `GameSession.SoundFlightPass` plays that timeline when `Show` draws the pass, so the tone keeps in step with the stars. A pass with no sound is kept as a silent note once the flight has sounded, so the rhythm of the blips (0x18 stars on, 0xe0 off) holds. Timing is therefore as accurate as the pass estimate, no more; the 1/60 s frame rule does not apply (a pass is at least 16 ms).

**The landing's extra pass:** a granted landing runs one more star pass before it stops the speaker (`71e8` and `7222` call `6b3d`, then `delay_loop(0x14)`, then `7289`). The port runs it (`SpaceFlight.RequestLanding`, issue #196): in the idle mode `0x80` and with the blip counter the idle loop left, so it may draw the blip (`7242`) and start the tone, shown and sounded like an idle pass, and the stop follows it. Nothing else in the flight touches the speaker (`5cb2`, `5cd2`, `5ce4` are called only at the addresses listed).

### The walking sound

**Optional steady timing (U2-H8, #301, on by default):** `steadySound` makes the tones, the flashes that follow them and these waits use the fastest speed whatever the game speed; see [enhancements.md](../enhancements.md#17-ultima-ii-steady-sound). The description below is the original, which is what the switch off gives.

`SpeakerRoutines.Footsteps` adds the waits the code puts between the calls, as silence: 255 passes of a 32-count loop and `delay_loop(0x10)` after a `5ec7` (`255a-2572`, `2578-258e`), and `delay_loop(0x12)` after the last (`2593-2599`). At the start speed the gap is 37 ms, so a step on foot is two ticks and a step on the horse three. A horse or plane pays food once before the walk (`2627-264b`): if that kills, the horse has sounded only its first footstep and the plane none.

### One action, one entry

The original plays every sound because it waits; the host's queue drops the oldest waiting entry when it is full (U2-G2). Everything one action asked for is one `Play` call, one entry and never cut ([U2-G8](../decisions/u2.md), accepted), so the trap passes its five timelines together and a turn's monster attacks and hits go with the command that caused them. Except for the walking waits and the ending's waits, the time between two sounds of an action is not in the timelines.

### The ending

`72df` sounds `5ed7` at the start of each of the 64 passes, before the stamping, and `7335` and `734c` sound `5fa6` around the reload of `MAPX30`. The original waits for each, so the port's pass lasts the tone plus its `delay_loop` part (at least a frame), the fight's closing text waits for the two warbles, and the first pass waits for the swing's sounds (accepted, [U2-G10](../decisions/u2.md)). With the sound off nothing waits. The stamping and redraw time is still not modelled. With steadySound on the tone that is played is fixed at the fastest speed, but these waits still follow the speed ([enhancements section 17](../enhancements.md#17-ultima-ii-steady-sound)).

## The model (`Two.Domain/Sound`)

- `SpeakerRoutines.Play(SpeakerSound, SpeakerConditions)` and the direct entry points return a `SpeakerTimeline`: `Notes` (a `SpeakerNote` is audible-or-silent, a divisor and a length in instructions) and
  `TotalInstructions` (call to return, the time the original is busy). `SpeakerConditions` is the sound flag `[54d]` and the word `[58c]` (`SpeakerConditions.From(GameSpeed, soundOff)`).
- Time is the project rule: 500,000 instructions per second, 2 µs each (`cycles=500`, decision U2-01, `BootTiming.InstructionMicroseconds`).
- A note runs from the instruction that changes the speaker (the `OUT` of the divisor's high byte, or the `OUT 61h`) to the next change. The first note starts when the gate first goes on and the last ends when it goes off; equal neighbours merge.
- `ISpeakerSink.Play(SpeakerNote)` is the port a host implements; `SpeakerTimeline.PlayTo(sink)` hands the notes over. The host implements it (`SpeakerSampleRenderer`), and `GameSession` asks for the sounds at the [call sites](#call-sites).
- The instruction counts are hand-tallied from the listing, counting each instruction once (as `BootTiming` does), so the pace is an approximation (difference D29).

### What the model gives at the start speed (`[58c]` = 0)

| Sound | Notes | Busy time (call to return) | Note |
|---|---|---|---|
| `5c95` beep | 1 (0x500) | 81,959 instr = 0.164 s | 932 Hz |
| `5ec7` | 1 (0x4000) | 6,463 instr = 12.9 ms | 72.8 Hz |
| `5fa6` | 81 (80 + lead) | 769,262 instr = 1.54 s | 1,491 to 1,570 Hz, 19.2 ms a note |
| `5fc3` | 93 | 649,122 instr = 1.30 s | 981 to 1,020 Hz, 14.1 ms a note |
| `5ed7` | 3,584 | 125,517 instr = **0.251 s** | 70 µs a note; once per pass of the ending |
| `5e83` | 33 | 37,325 instr = 74.7 ms | 583 Hz up to 18.6 kHz; the last note is 18 Hz |
| `5e3b` | 4,096 | 1,372,215 instr = 2.74 s | 670 µs a note |

At a slower game speed `[58c]` grows (entry 6 of the table: `(speed - 0x68a) x 3 / 0x68a`) and every count costs more, so the tones lengthen with it.
The ending (`72df`) therefore spends about 0.25 s of busy time on the tone in each of its 64 passes (about 16 s in all) on top of the stamping and the redraw;
the port's pass time (accepted decision U2-G1) does not include it yet.

## Not modelled, and why

- **`5f0d`, `5ced`.** No `CALL`, `JMP` or stored word pointer to `5f0d` (or `5e56`) exists in the code segment, and `5ced` is only called from inside `5f0d`. `5f0d` takes `BX` and `CX`, multiplies and divides by `[74]` and `[554]` (two `DIV`s that fault when the quotient does not fit), and either sounds a bit-banged tone sweep (speed below `0x1800`) or only delays through `0711`. A hang or fault is always fixed by decision U2-01 and the routine cannot be reached, so it is left out (ledger `unused`). `5e56` is modelled because it is small and in the speaker range.
- **Space-flight gate and blips** (`7242-7290`, `6c4c`): modelled as `FlightSpeaker`, [above](#space-flight).
- **Table-less sequences.** `Sequence` refuses an index above 2: the original would read other bytes of the code segment as pointers (decision U2-01, out-of-range reads that expose EXE bytes are refused).

## Unverified

- No DOSBox comparison: the lengths are instruction counts at 2 µs, hand-tallied. DOSBox's own timing of `IN`/`OUT` and the PIT is not measured; a real tone may differ.
- The saved value of port `61h` is assumed to have the speaker off, so `speaker_stop` turns it off.
- Only sequence 0 has a caller; sequences 1 and 2 and the rest path of `5d09` are modelled from the data bytes but no code reaches them.
- `5e56` and `5f0d` have no caller found: they may be reached by a path this analysis did not see.
- The reason for each sound (what the player hears it for) is inferred from the callers' addresses and the earlier notes, not from tested play; the enum documents the callers, not a confirmed meaning.
- The 1,193,182 Hz PIT clock is the standard value, not read from the game.
- On a new divisor the port changes the pitch at once and keeps the phase. A real PIT in mode 3 finishes the running half cycle first; this is not modelled, and the difference has not been heard or measured.
- The wave starts when the gate goes on; the original starts it 6 instructions (12 µs) earlier, when the divisor is written.
- A rest as the last note of a record would make `5d09` program the divisor word of the **next** record (`MOV BX,[BP+4]`); the model uses 0 there instead of reading other bytes (decision U2-01). No table record ends in a rest.
