# ULTIMAII.EXE: time doors, era numbers and negating time (U2-F)

Status: **ported** (`Two.Domain/TimeDoors`; the gate itself was ported in U2-D, `Overworld/EraGate`). Addresses are `1000:xxxx`, variables `DS:xxxx`.

## The time door is the moving era gate

The manual's *time doors* are the tile the code calls the era gate: ported in [ULTIMAII-overworld.md](ULTIMAII-overworld.md) (`EraGate.Tick`, `EraGate.Step`, table `CS:2798`). This milestone closes the open question about its two values:

- **`0xc0` versus `0x60` is resolved.** `2784` stamps the map byte `0xc0`; the step test at `25c0-25c5` reads the view value (`[29]`, the tile after `RefreshView`'s `(tile >> 1) & ...`) and compares `[29] & 0x7f` with `0x60`. `0xc0 >> 1 = 0x60`: the same cell, seen as a map byte and as a view value. The code that restores the tile under the gate (`2731`) compares the map byte `0xc0`.
- The gate leads to the era `[6e] >> 1` (plus 1 when that is not below the current era), so it never leads to the current era; era numbers 0-4 only. The `ANOS:` texts of `E`nter on a sign name the eras: `2112 A.D.` (4), `LEGENDS!`, `9,000,000 B.C.`, `1423 B.C.`, `1990 A.D.` ([sub-map numbering](ULTIMAII-state.md#sub-map-numbering-4a)).
- On a planet (`[6d] != 0`) the gate does not move (`26f9`), so there are no time doors in the `G` maps. Space flight returns to Earth in era 4 ([space notes](ULTIMAII-space.md)).
- Stepping onto the gate while a destination is set is not possible; the gate tick returns at once.

## Negate time (`cmd_N_negate`, `3bce-3c2e`, `NegateTime.Run`)

Prints `NEGATE TIME`. Without a STRANGE COIN (`[e3]`, BCD item 13) it prints ` HOW?` and `YOU'RE NOT EINSTEIN`. With one it uses one coin up (SBB + DAS), prints `YOU RUB A COIN...` and sets `[26a]` to 20 (`0x14`). `[26a]` is counted down once per turn with the other three timers (`0c54-0c5b`, `OverworldState.EndTurn`), is 0 at the start (`081a`) and is read once: the monster-move test `2199` (`219c-21a3`) jumps to the "no move" exit while it is non-zero. So **monsters stand still for 20 turns**. The monster-move code is the combat milestone's; the port exposes `OverworldState.NegateTimeTimer` for it.

## Host work for later (not started; U2-G)

`GameSession` wires no `N` command, so `NEGATE TIME`, ` HOW?`, `YOU'RE NOT EINSTEIN` and `YOU RUB A COIN...` are not shown; the `ANOS:` sign texts of `E`nter and the era-gate step texts need the same command text window as the other commands. The gate itself ticks and steps in the domain (`EraGate`, `OverworldState.EndTurn`).

## Time Lords: no evidence

The EXE has no text, tile or table that names Time Lords or places an NPC for them. `LORD BRITISH` appears only in the copyright and demo texts; the only time words are `NEGATE TIME`, the `ANOS:` era signs, the pub clue `TIME AND TRAVEL MADE ME WISE,` (`1ae3`, [talk notes](ULTIMAII-talk.md)) and the clue and TLK data. Recorded as a finding; **no NPC is invented**.

## Resolved evidence gaps (from the state notes)

| Gap | Answer | Evidence |
|---|---|---|
| Era gate `0x60` vs `0xc0` | Same cell: `0xc0 >> 1` | above |
| `[4ca]`-`[4cc]` | The flight position XENO, YAKO, ZABO | [space notes](ULTIMAII-space.md) |
| Third food byte | The low two digits of a six-digit BCD amount. `12db` subtracts `AL` from `[55]` with borrow into `[54]` and `[53]`; callers subtract `0x19` per foot step, `0x10` per dungeon turn, `0x0a` for `PASS` (`090c`); only `[53]`, `[54]` are printed; a borrow out of `[53]` is death | `090c-0930`, `12d2-1304`, `25a5-25bd` |
| The level formula | There is none. `[56]` (high byte of the two-byte BCD experience) is the level; the only writers are death (`0c73`), the attack gain (`2def-2e00`) and the steal gain (`2f4d-2f5e`); the readers are the status (`458d`, `5167`) and the spell power (`32b2`) | byte scan of every `[56]`/`[57]` access |
| The six death triggers | See [the death table](ULTIMAII-finalfight.md#death-triggers) | |
