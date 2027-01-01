# Disassembly setup (no Java on the host)

Two tools, used side by side:

| Tool | How it runs | Use it for |
|---|---|---|
| **Ghidra (headless, in Docker)** | `tools/ghidra-export.ps1` | Bulk export of disassembly and decompiled C into text files we can read, grep and annotate |
| **Cutter** | Native Windows app (rizin + Ghidra's decompiler ported to C++) | Clicking around interactively: cross-references, graphs, following jumps |

Java exists only inside the Docker image.

## A. Ghidra in Docker

Requires Docker Desktop to be running.

```powershell
./tools/ghidra-export.ps1                  # all five EXEs (first run builds the image, ~600 MB download)
./tools/ghidra-export.ps1 -Exe OUT.EXE     # one EXE
./tools/ghidra-export.ps1 -Rebuild         # rebuild the image (only needed after editing the Dockerfile or run.sh)
```

`docker/ghidra/scripts/` is mounted into the container, so edits to the Ghidra scripts take effect on the next run without a rebuild.

What happens:
- The Steam game folder is mounted **read-only** at `/game`.
- Each EXE is imported (Ghidra auto-detects *Old-style DOS Executable (MZ)*, `x86:LE:16:Real Mode`),
  auto-analysed, and then [ExportAll.java](../docker/ghidra/scripts/ExportAll.java) runs.
- If the game's `docs/ultimaN/symbols/<EXE>.csv` exists, [ApplySymbols.java](../docker/ghidra/scripts/ApplySymbols.java) applies its
  names and comments **before** auto-analysis, so new entries also seed the disassembler (see [symbols.md](symbols.md)).
  Example: `ULTIMA.EXE`'s entry stub jumps to `1000:0000` through a computed `RETF`. Without the
  `1000:0000,start` entry, Ghidra misses most of the program (37 functions found instead of 108).
- After analysis, [FindFunctions.java](../docker/ghidra/scripts/FindFunctions.java) scans for this compiler's
  function openings (`PUSH BP; SUB SP,n; MOV BP,SP` / `PUSH BP; MOV BP,SP`) in bytes Ghidra never reached,
  usually functions only called through pointer tables. It creates functions there and re-analyses.
  OUT.EXE went from 235 to 354 functions.
- Then [KeepFunctions.java](../docker/ghidra/scripts/KeepFunctions.java) splits every `function:` entry
  in the names file back out of any function that analysis folded it into (see [symbols.md](symbols.md)).
  Ghidra 12.2 folds routines that 12.1.4 kept apart, such as ULTIMAII.EXE's `player_dies`.
- Output goes to `analysis/ghidra-out/<EXE>/`, except `ULTIMAII.EXE`, which goes to `analysis/ultima2/ghidra-out/ULTIMAII.EXE/`
  (both local only and git-ignored, since they can be regenerated):

| File | Contents |
|---|---|
| `memory.txt` | Language and segment layout |
| `functions.csv` | Every function: entry, name, size, callers, callees |
| `strings.txt` | Strings Ghidra defined, with addresses |
| `listing.asm` | Disassembly grouped by function, annotated with referenced strings and called functions |
| `decompiled.c` | Ghidra's C decompilation of every function |
| `labels.asm` | `label:` entries from the names file (code outside functions) with their first instructions |

The Ghidra project is thrown away after each run. Our understanding lives in `docs/ultima*/symbols/*.csv`
and the notes in `docs/ultima*/exe/`, and gets re-applied on every export.

## B. Cutter

```powershell
winget install Rizin.Cutter
```

Open an EXE (a copy, not the Steam original) and choose **x86, 16 bits** if it asks. The
**Decompiler** panel uses the built-in Ghidra decompiler (`rz-ghidra`). Addresses won't match Ghidra's
`1000:xxxx` scheme exactly. Use file offsets or byte patterns to line the two up.

## Reading real-mode code

- Addresses are `segment:offset`. Ghidra loads the first segment at `1000:0000`, which is file offset
  `0x200` (the start of the load module). Conversion: file offset = `(seg - 0x1000) * 16 + off + 0x200`.
- **DOS calls:** `INT 21h`, function in `AH`. Look it up in Ralf Brown's Interrupt List.
  Key ones: `3Dh` open, `3Fh` read, `40h` write, `3Eh` close, `4Bh` exec, `4Ch` exit.
- **Video:** `INT 10h`. `AH=00h` sets the mode: 4 = CGA 320×200×4, 0Dh = EGA 320×200×16, 9 = Tandy 320×200×16.
  Writes to segment `B800h` (CGA/Tandy) or `A000h` (EGA) are drawing code.
- **Keyboard:** `INT 16h` (`AH=00h` wait for a key, `AH=01h` check for a key).
- 16-bit decompiler output is rough (segment arithmetic, far pointers). Read it next to the listing.
- All five EXEs share a runtime library, so once the runtime functions are named in one symbol file,
  the same names apply in the others (at different addresses).

## Suggested order

1. `ULTIMA.EXE`: small, mostly setup, good for learning the workflow.
2. `GEN.EXE`: character creation, which shows the player record layout and connects to `PLAYER1.U1`.
3. `OUT.EXE`: the big one. Start from the file opens of `map.bin`/`tcd.bin` and the main key-read loop.
