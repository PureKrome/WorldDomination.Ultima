# Known bugs in the original game

Index of bugs and quirks in the DOS originals and what the port does about each. The behaviour itself is documented
once, at the linked address-backed note; this file only records the verdict and the port's handling. Every entry needs
DOS evidence; do not add entries from memory or hearsay.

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
| 3 | OUT | `8a04` `dungeon_monster_step` | [OUT-dungeons.md](exe/OUT-dungeons.md) | No | Not ported |
| 4 | OUT | `4761` `generate_dungeon_level` | [below](#4-out-of-grid-write-in-dungeon-block-placement-refuted) | No | Refuted |
| 5 | OUT | `0476` `play_sound` routines | [Sound notes](exe/OUT.EXE.md#sound-play_sound-10000476-and-cmd_noise-100058bd): pitch comes from CPU-speed delay loops. The port fixes 4 µs per loop (Steam DOSBox `cycles=500`). On other CPU speeds the original sounds higher or lower. Retune `OutSounds.LoopSeconds` if the owner finds the port sounds different. | No | Different |
| 6 | OUT | `0476` `play_sound` routines | The original busy-waits, freezing the game until the sound ends. The port plays the sound in the background. | No | Different |
| 7 | OUT | `0476` `play_sound` routines | Sounds queue and play in order, but at most two wait at once; further sounds are dropped (rapid key repeat), where DOS would slow the game to match. Each sound also has 40 ms of lead-in silence so the audio device does not clip the ~5 ms footstep (`PcSpeakerPlayer`). | No | Different |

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
3. Record the port's handling and link the test or PR.
4. If the port deviates from DOS, mark it `review:human`.

## Deliberate port differences

Not bugs in the original: places where the port intentionally differs from DOS for usability. Each needs human
approval (`review:human`); record the approval here.

| # | EXE | Where | Original | Port | Approval |
|---|---|---|---|---|---|
| D1 | ULTIMA | `0586` `draw_loading_screen` ([ULTIMA.EXE.md](exe/ULTIMA.EXE.md#the-loading-screen)) | On screen only while the castle picture loads from disk (a few ms on modern storage, so effectively invisible) | Held for at least 3 seconds; any key skips the wait and is not passed on to the intro. Host-only change in `LauncherWindow` | Project owner, in session |
