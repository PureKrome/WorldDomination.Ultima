# Known bugs and port differences

Index of bugs and quirks in the DOS originals, plus deliberate differences in the port.
The linked notes document the behaviour; this file records how the port handles it.
Claims about original DOS behaviour need evidence, not memory or hearsay.

**Policy.** A bug that does not crash is kept as-is (faithful port). A bug that would crash, hang, corrupt memory or
corrupt a save is made safe, and the deviation needs `review:human` approval (see [workflow.md](workflow.md)).

The rows themselves are in each game's file: [Ultima I](ultima1/bugs_and_differences.md) and [Ultima II](ultima2/bugs_and_differences.md). Each row keeps the number it had before the split, so existing references such as "bugs row 15" still hold.

| Status | Meaning |
|---|---|
| Kept | Original behaviour reproduced; harmless |
| Fixed | Port deviates to avoid a crash or corruption |
| Not ported | The affected feature is not in the port yet; keep the behaviour when it is |
| Refuted | Reported, but the disassembly shows it does not happen |
| Different | Deliberate deviation from the original, approved by the owner |
| Fix setting | U2: faithful by default, with its own `OriginalBugs` switch to fix it |
| Fixed always | U2: crashes or hangs the original; fixed with no faithful option |
| Port decision | U2: a read or behaviour the port refuses for good (no switch) |

## Adding an entry

1. Document the behaviour at its address in the game's `docs/ultimaN/exe/` notes, then add a row to that game's file that links to it.
2. State whether it can crash, hang, or corrupt state or a save.
3. Record the port's handling and link the test or commit.
4. If the port deviates from DOS, mark it `review:human`.

## Deliberate port differences

Not bugs in the original: places where the port intentionally differs from DOS, including host behaviour and asset validation. Each needs human
approval (`review:human`); record the approval here.

Differences that apply to every game:

| # | EXE | Where | Original | Port | Approval |
|---|---|---|---|---|---|
| D37 | All | The port's version text (L-01, #307) | The originals show no version. | **Owner approved 2026-12-27 (#307).** Host-only text `Version <tag version>`, shown here as `Version 0.1.0` for a `v0.1.0` release (Ultima II in capitals): a centred footer on row 24 of the Ultima I loading and credits screens and of the Ultima II title screen, the right end of the Ultima I options overlay title line, and row 1 of the Ultima II F1 screen. The original text and layout are otherwise identical. | See [enhancements.md](enhancements.md#19-release-version). |
