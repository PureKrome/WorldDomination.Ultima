# Program flow: how the five EXEs fit together

Ultima I never runs as one program. Each part is a separate EXE, and they hand control to each
other with the C runtime's `execl()`, which loads the next program over the current one. State
travels in two ways: **command-line arguments** and the **`inuse.u1`** file.

All of this is confirmed from the code (call sites listed below).

```mermaid
flowchart TD
    U["ULTIMA.EXE<br/>intro + title"] -->|"execl gen.exe [argv1]"| G["GEN.EXE<br/>create / pick character"]
    G -->|"execl out &lt;video&gt; &lt;slot&gt;<br/>reads playerN.u1"| O["OUT.EXE<br/>main game"]
    O -->|"Board space shuttle (tile 17)<br/>writes inuse.u1<br/>execl space.exe &lt;video&gt; &lt;slot&gt;"| S["SPACE.EXE<br/>space flight + combat"]
    O -->|"Board time machine (tile 18), needs 4 gems<br/>writes inuse.u1<br/>execl mondain.exe &lt;video&gt; &lt;slot&gt;"| M["MONDAIN.EXE<br/>final encounter"]
    S -->|"Landing or death: writes inuse.u1<br/>execl out.exe &lt;video&gt; &lt;slot&gt; S"| O
    M -->|"Death: writes inuse.u1<br/>execl out.exe &lt;video&gt; &lt;slot&gt; M"| O
    M -->|"Victory: no handoff write"| V["Terminal victory presentation"]
```

## Arguments

| Program | argv[1] | argv[2] | argv[3] |
|---|---|---|---|
| `ULTIMA.EXE` | optional `C` = force CGA (typed by the user) | | |
| `GEN.EXE` | ULTIMA's argv[1], passed through unchanged. `C` = force CGA | | |
| `OUT.EXE` | video: `C` CGA · `E` EGA · `T` Tandy | save slot `1`–`4` | `S` or `M` when returning from SPACE/MONDAIN; absent when coming from GEN |
| `SPACE.EXE`, `MONDAIN.EXE` | video (from OUT) | slot (from OUT) | |

Note: Steam's DOSBox config runs plain `ultima.exe` with no arguments, so `argv[1]` is a NULL pointer.
ULTIMA saves it and passes it on as the first argument to `execl`, which ends the argument list early.
GEN then reads `argv[1][0]` through that NULL pointer (DS:0000). Real DOS tolerates this.

## Files used as state

| File | Size | Written by | Read by | Contents |
|---|---|---|---|---|
| `player1.u1`–`player4.u1` | 820 (0x334) | GEN (new character; writer at `1000:12d2`), OUT (Q)uit) | GEN (name only), OUT (from GEN) | Saved character / game |
| `inuse.u1` | 820 (0x334) | OUT, SPACE, MONDAIN, before each exec | OUT (argv[3] given), SPACE, MONDAIN | The live character record carried between programs |

Both files hold the same 820-byte record. OUT keeps it at `DS:3a78`. Before exec'ing,
OUT copies its object count and turn counter into the record (`0xaa` and `0xac`) and restores
them at startup (`1000:8e4a` onward). The presence of `argv[3]`, not its value, makes OUT
select `inuse.u1` (`1000:03e9`). It is not a victory save.

In the port, GEN Continue loads the selected numbered slot. `OutTransfer` carries the adapter,
one-based slot and an immutable `PlayerRecord` snapshot in memory. `CaptureTransfer` and
`ResumeFromTransfer` do not take a turn or access any save file; returning to OUT retains its
original slot save identity. Shuttle boarding exposes `OutSession.PendingSpaceDeparture`
as an `OutSpaceDeparture` containing this payload. Boarding the time machine with all
four gems exposes the same payload as `OutSession.PendingMondainDeparture`. Both pending
paths suspend OUT before its post-command turn, with no commands or saves accepted.
Neither writes `inuse.u1` or a numbered slot; use Q outdoors before boarding either vehicle.
If a gem is missing, the time machine is already boarded but no transfer is created.
OUT finishes the turn after the warning is acknowledged, and X can repark it where allowed.
See [OUT's campaign notes](exe/OUT.EXE.md#provisional-campaign-port-14) for the gate trace.

Rescue reads the vessel count from the active `PlayerRecord` (`0xa6`), whether it was
loaded from a numbered slot or supplied to `ResumeFromTransfer`. The host starts
the [SPACE flight session](exe/SPACE.EXE.md#playable-center-sector-flight-16) when OUT exposes
its shuttle departure. A completed SPACE transfer resumes the same OUT session.
Zero shields on entry return automatically. Otherwise, the player can steer the shuttle
to Earth, dock, or use the cockpit to [hyperjump to other sectors and fight their
encounters](exe/SPACE.EXE.md#provisional-sector-travel-16). Sector travel is provisional:
synthetic tests cover jump, combat, and return, and the owner's full runs (#19) cover it on the host;
an original DOS travel trace is still pending. The host starts
[MONDAIN](exe/MONDAIN.EXE.md#port-status-and-remaining-parity-gaps) from its pending departure and
pauses OUT. A defeat resumes the same OUT session with an in-memory death transfer; victory leaves the
ending in the current window and never returns to OUT.

## What each program loads

| Program | Files (size read) | Code |
|---|---|---|
| ULTIMA | `castle.4` (16,384) **or** `castle.16` (32,000) | `load_castle_picture` |
| GEN | first 15 bytes of each `player1-4.u1` | `1000:13b2` |
| OUT | `playerN.u1` or `inuse.u1` (820) · `CgaTiles.Bin` (3,328) / `EgaTiles.Bin` / `T1KTiles.Bin` (6,656) · `map.bin` (13,104) · `tcd.bin` (6,840) · `cgatown.bin` / `egatown.bin` / `t1ktown.bin` (up to 1,632) | `main`, `load_player`, `load_tiles` |
| [SPACE](exe/SPACE.EXE.md) | `inuse.u1` · `*Space.Bin` · `*Fight.Bin` | `1000:3b31–3b61` |
| [MONDAIN](exe/MONDAIN.EXE.md) | `inuse.u1` · `*Tiles.Bin` (first 11 tiles) · `*Mond.Bin` · `nif.bin` (victory) | `1000:2002–2045`, `1000:1f4b–1f53` |

## Call sites (evidence)

| Hand-off | Function | Address |
|---|---|---|
| ULTIMA → GEN | `title_and_launch_gen` | `ULTIMA 1000:0a27` |
| GEN → OUT | `launch_out` | `GEN 1000:1643` |
| OUT → SPACE / MONDAIN | `cmd_board` → `exec_with_player` | `OUT 1000:118d`, `1000:1135` |
| SPACE → OUT | Write record, then launch with `S` | `SPACE 1000:0ee8`, `1000:0f01` |
| MONDAIN → OUT on death | Write record, then launch with `M` | `MONDAIN 1000:1367`, `1000:1380` |

Every exec site loops forever: if `execl` returns (the file couldn't be loaded), it shows an
"Insert Ultima I disk" prompt and tries again. That's floppy-disk-era behaviour.
