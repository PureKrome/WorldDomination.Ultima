# ULTIMAII.EXE: the PC-speaker routines (U2-G sound)

Status: **the speaker model is ported** (`Two.Domain/Sound`, tested asset-free); **no audio backend and no host wiring yet** (decided U2-G2, 2026-12-22: PCM through MonoGame, played in the background; a later host milestone, see [u2-host.md](../u2-host.md#speaker-sink-accepted-u2-g2)).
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
(`cs:[6998]`), `6c4c` and `726b` call `5cd2` with a count of 1 (`SpaceFlight`); that path is not part of this model.

## The model (`Two.Domain/Sound`)

- `SpeakerRoutines.Play(SpeakerSound, SpeakerConditions)` and the direct entry points return a `SpeakerTimeline`: `Notes` (a `SpeakerNote` is audible-or-silent, a divisor and a length in instructions) and
  `TotalInstructions` (call to return, the time the original is busy). `SpeakerConditions` is the sound flag `[54d]` and the word `[58c]` (`SpeakerConditions.From(GameSpeed, soundOff)`).
- Time is the project rule: 500,000 instructions per second, 2 µs each (`cycles=500`, decision U2-01, `BootTiming.InstructionMicroseconds`).
- A note runs from the instruction that changes the speaker (the `OUT` of the divisor's high byte, or the `OUT 61h`) to the next change. The first note starts when the gate first goes on and the last ends when it goes off; equal neighbours merge.
- `ISpeakerSink.Play(SpeakerNote)` is the port a host implements; `SpeakerTimeline.PlayTo(sink)` hands the notes over. There is no implementation in the Domain and nothing is wired into `GameSession`.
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
the port's pass time (proposed decision U2-G1) does not include it yet.

## Not modelled, and why

- **`5f0d`, `5ced`.** No `CALL`, `JMP` or stored word pointer to `5f0d` (or `5e56`) exists in the code segment, and `5ced` is only called from inside `5f0d`. `5f0d` takes `BX` and `CX`, multiplies and divides by `[74]` and `[554]` (two `DIV`s that fault when the quotient does not fit), and either sounds a bit-banged tone sweep (speed below `0x1800`) or only delays through `0711`. A hang or fault is always fixed by decision U2-01 and the routine cannot be reached, so it is left out (ledger `unused`). `5e56` is modelled because it is small and in the speaker range.
- **Space-flight gate and blips** (`7242-7290`, `6c4c`): in `SpaceFlight` as flags and divisors.
- **Table-less sequences.** `Sequence` refuses an index above 2: the original would read other bytes of the code segment as pointers (decision U2-01, out-of-range reads that expose EXE bytes are refused).

## Unverified

- No DOSBox comparison: the lengths are instruction counts at 2 µs, hand-tallied. DOSBox's own timing of `IN`/`OUT` and the PIT is not measured; a real tone may differ.
- The saved value of port `61h` is assumed to have the speaker off, so `speaker_stop` turns it off.
- Only sequence 0 has a caller; sequences 1 and 2 and the rest path of `5d09` are modelled from the data bytes but no code reaches them.
- `5e56` and `5f0d` have no caller found: they may be reached by a path this analysis did not see.
- The reason for each sound (what the player hears it for) is inferred from the callers' addresses and the earlier notes, not from tested play; the enum documents the callers, not a confirmed meaning.
- The 1,193,182 Hz PIT clock is the standard value, not read from the game.
- A rest as the last note of a record would make `5d09` program the divisor word of the **next** record (`MOV BX,[BP+4]`); the model uses 0 there instead of reading other bytes (decision U2-01). No table record ends in a rest.
