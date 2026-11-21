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
    S -->|"writes inuse.u1<br/>execl out.exe &lt;video&gt; &lt;slot&gt; S"| O
    M -->|"writes inuse.u1<br/>execl out.exe &lt;video&gt; &lt;slot&gt; M"| O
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
OUT copies its turn counter into the record (`[3b22..3b26]`), and restores it from there at startup.

## What each program loads

| Program | Files (size read) | Code |
|---|---|---|
| ULTIMA | `castle.4` (16,384) **or** `castle.16` (32,000) | `load_castle_picture` |
| GEN | first 15 bytes of each `player1-4.u1` | `1000:13b2` |
| OUT | `playerN.u1` or `inuse.u1` (820) · `CgaTiles.Bin` (3,328) / `EgaTiles.Bin` / `T1KTiles.Bin` (6,656) · `map.bin` (13,104) · `tcd.bin` (6,840) · `cgatown.bin` / `egatown.bin` / `t1ktown.bin` (up to 1,632) | `main`, `load_player`, `load_tiles` |
| SPACE | `inuse.u1` · `*Space.Bin` · `*Fight.Bin` · town tiles | (to map) |
| MONDAIN | `inuse.u1` · `*Mond.Bin` · `*Tiles.Bin` · `nif.bin` · town tiles | (to map) |

## Call sites (evidence)

| Hand-off | Function | Address |
|---|---|---|
| ULTIMA → GEN | `title_and_launch_gen` | `ULTIMA 1000:0a27` |
| GEN → OUT | `launch_out` | `GEN 1000:1643` |
| OUT → SPACE / MONDAIN | `cmd_board` → `exec_with_player` | `OUT 1000:118d`, `1000:1135` |
| SPACE → OUT | (unnamed) `execl("out.exe", …, "S", NULL)` | `SPACE` decompiled.c, string `0xb27` |
| MONDAIN → OUT | (unnamed) `execl("out.exe", …, "M", NULL)` | `MONDAIN` decompiled.c, string `0x566` |

Every exec site loops forever: if `execl` returns (the file couldn't be loaded), it shows an
"Insert Ultima I disk" prompt and tries again. That's floppy-disk-era behaviour.
