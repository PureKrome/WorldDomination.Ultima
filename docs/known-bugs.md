# Known bugs in the original game

Bugs and quirks of the DOS originals, and what the port does about each. Every entry needs DOS evidence (an address
in [docs/exe/](exe/) or [docs/symbols/](symbols/)); do not add entries from memory or hearsay.

**Policy.** A bug that does not crash is kept as-is (faithful port). A bug that would crash, hang, corrupt memory or
corrupt a save is made safe, and the deviation needs `review:human` approval (see [workflow.md](workflow.md)).

| Status | Meaning |
|---|---|
| Kept | Original behaviour reproduced; harmless |
| Fixed | Port deviates to avoid a crash or corruption |
| Open | Port decision not yet made or not yet verified |
| Refuted | Reported, but the disassembly shows it does not happen |

## Summary

| # | EXE | Where | Effect | Crash risk | Status |
|---|---|---|---|---|---|
| 1 | OUT | `b4c3` `random_range` | Almost never returns `lo` (1 in 1,024) | No | Kept (verified) |
| 2 | OUT | `249d` `princess_adjacent` | Tests west twice, never north-east | No | Not ported yet |
| 3 | OUT | `8a04` `dungeon_monster_step` | Monster HP stays in the old cell, so a monster that has moved dies to the next hit | No | Not ported yet |
| 4 | OUT | `4761` `generate_dungeon_level` | Reported out-of-grid write on the lowest block-table roll; does not occur | No | Refuted |

## 1. `random_range` almost never returns `lo`

`b4c3` masks the 16-bit state to 10 bits, then reduces it by repeated subtraction of `hi - lo` while it is larger
than `hi - lo`. The value 0 can therefore only come from a raw masked state of exactly 0 (1 in 1,024); every other
state lands in `1..hi-lo`. So `lo` is rare and `hi` is slightly over-represented.
Visible effect: the Dagger, Leather armor and exactly 2 food from stealing are close to impossible
([OUT.EXE.md](exe/OUT.EXE.md)). Output range is always `lo..hi`; no memory is touched.

**Port:** Kept. `DungeonRandom.Next` reproduces `b4c3` exactly (covered by `DungeonRandomRangeTests`).

## 2. Princess adjacency check

`princess_adjacent` (`249d`) tests the west neighbour twice and never tests north-east, so rescuing her can fail
(or succeed) in positions the author did not intend ([OUT.EXE.md](exe/OUT.EXE.md#rescuing-her-princess_reward-4bd6)).
No crash.

**Port:** Not ported yet (no princess code on `main`). Keep the faulty check when it is ported.

## 3. Dungeon monster HP does not move with the monster

`dungeon_monster_step` copies only the monster type (`+2`) into the new cell and leaves the HP (`+6`) behind
(listing `8a9a`-`8aa6`). The kill test is `damage >= cell HP` and a fresh cell has HP 0, so any monster that has
taken a step dies to the next hit ([OUT-dungeons.md](exe/OUT-dungeons.md)). No crash.

**Port:** Not ported yet (no dungeon monster movement on `main`). Keep the behaviour unless a human decides otherwise; it does not crash.

## 4. Out-of-grid write in dungeon block placement: refuted

**Claim** (from the dungeon-navigation PR docs): the lowest roll of the 16-entry block table makes DOS index one word
before `DS:3820`/`DS:3840`, writing outside the 11x11 grid (odd levels `DS:c646`, even `DS:b1a6`), so the port skips
that write while still consuming both RNG draws.

**Evidence against** (OUT.EXE, Ghidra export, `4761`):

```
48aa  MOV AX,0x10 ; PUSH AX        hi = 16
48ae  MOV AX,0x1  ; PUSH AX        lo = 1
48b2  CALL b4c3                    random_range(1,16)
48b7  DEC AX                       k = result - 1
48c3  SHL AX,1 ; MOV SI,AX         word index into 3820 / 3840
```

`random_range` (`b4c3`) computes `((state & 0x3ff) reduced by repeated subtraction of hi-lo) + lo`. The reduced value
is in `0..hi-lo`, so the result is in `lo..hi`. For `(1,16)` that is `1..16` and `k = 0..15`, never -1.
Checked exhaustively over all 1,024 masked states: min 1, max 16. The table is indexed 0..15 only, so there is no
read before the table and no out-of-grid write. The documented spots (all x,y in 1..9) are inside the grid on both
odd and even levels.

**Port:** the dead `index < 0` skip (from #35) was removed; `DungeonRandomRangeTests` locks the 1..16 range.

## Adding an entry

1. Cite the address and quote the listing or decompilation.
2. Say whether it can crash, hang, or corrupt state or a save.
3. Record the port's handling and link the test or PR.
4. If the port deviates from DOS, mark it `review:human`.
