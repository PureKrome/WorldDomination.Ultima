# How the docs link to the Ghidra output

Everything in `docs/` can be traced back to bytes in the EXE. This page shows the chain, using one real
function from ULTIMA.EXE: **`load_castle_picture`**.

```mermaid
flowchart LR
    DOC["docs/ultima1/exe/ULTIMA.EXE.md<br/>(explanations)"] -->|name + address| SYM["docs/ultima1/symbols/ULTIMA.EXE.csv<br/>(names we chose)"]
    SYM -->|applied by ghidra-export.ps1| GH(("Ghidra"))
    EXE["ULTIMA.EXE<br/>(Steam folder, read-only)"] --> GH
    GH --> FN["functions.csv"]
    GH --> DC["decompiled.c"]
    GH --> LS["listing.asm"]
    GH --> ST["strings.txt"]
    GH --> LB["labels.asm"]
```

- **You write**: the docs, and the names file `docs/ultimaN/symbols/<EXE>.csv` (`ultimaN` is the game's folder).
- **Ghidra generates**: everything in `analysis/ghidra-out/<EXE>/`. Never edit those. They're overwritten on every export. (For `ULTIMAII.EXE` the folder is `analysis/ultima2/ghidra-out/ULTIMAII.EXE/`.)
- **The address is the key** that ties them all together. Every function has one, like `1000:0af7`.

## The worked example

### 1. The doc says

> | `0af7` | `load_castle_picture` | 110 | `main` | `castle.4` (16,384 bytes) or `castle.16` (32,000) → buffer `DS:4a2c` |

### 2. The names file says ([symbols/ULTIMA.EXE.csv](ultima1/symbols/ULTIMA.EXE.csv))

```
1000:0af7,load_castle_picture,CGA: castle.4 (16384 bytes) else castle.16 (32000 bytes) into buffer DS:4a2c
```

`address, name, comment`. The export applies this **before** Ghidra analyses the file, so the name and comment
appear everywhere below. Before the name existed, this function was called `FUN_1000_0af7`.

### 3. `functions.csv`: one row per function

```
entry,name,size,callers,callees
1000:0af7,load_castle_picture,110,main,fopen fread fclose
```

That's the quick overview: 110 bytes long, called only by `main`, calls `fopen`, `fread` and `fclose`. Use it to see
**who calls what** before reading any code. Open it in VS Code and sort or filter it, or search it.

### 4. `decompiled.c`: Ghidra's guess at the C source

Search for `==== load_castle_picture @`:

```c
// ==== load_castle_picture @ 1000:0af7

/* CGA: castle.4 (16384 bytes) else castle.16 (32000 bytes) into buffer DS:4a2c */

void __cdecl16near load_castle_picture(void)
{
  ...
  if (*(int *)0x47f8 == 0) {
    pFVar1 = fopen((char *)0x4490,(char *)0x4499);
    sVar2 = CONCAT22(pFVar1,in_stack_0000fff8);
    fread((void *)0x4a2c,CONCAT22(pFVar1,1),sVar2,in_stack_0000fffc);   // garbled!
    fclose((FILE *)(sVar2 >> 0x10));
  }
  ...
```

How to read it:
- `*(int *)0x47f8` is the global at `DS:47f8`. The doc's globals table says that's the video adapter, and 0 = CGA.
- `(char *)0x4490` is a string at `DS:4490`. Look it up in **strings.txt** (next step).
- **The `fread` line is garbled.** Because the function is *named* `fread`, Ghidra applied its built-in C-library
  signature for `fread`. That signature assumes a modern compiler and doesn't match this 1987 16-bit one, so
  the arguments come out as `CONCAT22(...)` nonsense. **When the decompiler looks wrong, read the listing.**

### 5. `listing.asm`: the actual instructions

Search for `==== load_castle_picture @`:

```
;; ==== load_castle_picture @ 1000:0af7
;; CGA: castle.4 (16384 bytes) else castle.16 (32000 bytes) into buffer DS:4a2c
1000:0af7  55             PUSH BP                     ; standard function start
1000:0af8  83EC06         SUB SP,0x6                  ; 6 bytes of local variables
1000:0afb  8BEC           MOV BP,SP
1000:0afd  833EF84700     CMP word ptr [0x47f8],0x0   ; if (video == CGA)
1000:0b02  752F           JNZ 0x1000:0b33             ;   else branch at 0b33
1000:0b04  B89944         MOV AX,0x4499
1000:0b07  50             PUSH AX                     ; arg 2: "rb"
1000:0b08  B89044         MOV AX,0x4490
1000:0b0b  50             PUSH AX                     ; arg 1: "castle.4"
1000:0b0c  E8FA04         CALL 0x1000:1009 ; -> fopen
1000:0b0f  8BE5           MOV SP,BP                   ; caller removes the args
1000:0b11  50             PUSH AX                     ; arg 4: the FILE* fopen returned (in AX)
1000:0b12  BB0100         MOV BX,0x1
1000:0b15  53             PUSH BX                     ; arg 3: count = 1
1000:0b16  BB0040         MOV BX,0x4000
1000:0b19  53             PUSH BX                     ; arg 2: size = 0x4000 (16,384)
1000:0b1a  BB2C4A         MOV BX,0x4a2c
1000:0b1d  53             PUSH BX                     ; arg 1: buffer DS:4a2c
1000:0b1e  894602         MOV word ptr [BP + 0x2],AX  ; keep the FILE* in a local
1000:0b21  E89006         CALL 0x1000:11b4 ; -> fread
```

Arguments are pushed **last-to-first**, so reading the `PUSH`es bottom-up gives
`fread(0x4a2c, 0x4000, 1, fp)`: the clean version of the garbled decompiler line.

Columns: **address** · **raw bytes** · **instruction** · `; ->` annotations added by our export script.

### 6. `strings.txt`: what `0x4490` and `0x4499` are

```
13ed:4490  "castle.4"
13ed:449c  "castle.16"
```

`13ed` is the data segment (DS) of ULTIMA.EXE, so `DS:4490` = `13ed:4490` = `"castle.4"`. (`0x4499` = `"rb"`, too short
for the strings list. See step 7.)

### 7. The raw bytes in the EXE

Both kinds of address convert to a **file offset**, so you can check anything with a hex viewer
(`xxd`, or the VS Code *Hex Editor* extension):

| Kind | Formula | Example |
|---|---|---|
| Code `1000:xxxx` | `(seg − 0x1000) × 16 + offset + 0x200` | `1000:0af7` → `0x0CF7` |
| Data `DS:xxxx` | `DS file base + offset`. ULTIMA: base = `0x40D0` (= `(0x13ed − 0x1000) × 16 + 0x200`) | `DS:4490` → `0x8560` |

(`0x200` is the size of the MZ header that comes before the program.)

```
$ xxd -s 0xCF7 -l 16 ULTIMA.EXE
00000cf7: 5583 ec06 8bec 833e f847 0075 2fb8 9944  U......>.G.u/..D
          ^^   ^^^^^^ ^^^^ ^^^^^^^^^^ ^^^^ ^^^^^^
          PUSH SUB SP MOV  CMP [47f8],0  JNZ  MOV AX,4499   <- same bytes as listing.asm

$ xxd -s 0x8560 -l 16 ULTIMA.EXE
00008560: 6361 7374 6c65 2e34 0072 6200 6361 7374  castle.4.rb.cast
          "castle.4"        \0 "rb" \0 "cast...
```

The `MzInfo` tool shows the same string at file offset `0x08560`
(`dotnet run tools/MzInfo.cs -- <exe> --strings`).

## The other generated files

| File | What | Use it for |
|---|---|---|
| `memory.txt` | Segment layout (`CODE_0`, `DATA`…) | Knowing which addresses are code vs data |
| `labels.asm` | `label:` entries from the names file (code outside functions, e.g. OUT's command stubs) with their first instructions | Jump targets such as dispatch tables |

## Workflow: from a question to a documented answer

1. **Pick something to explain** (a string you saw on screen, a file name, a function from `functions.csv`).
2. **Find it**: Ctrl+Shift+F in `analysis/ghidra-out/<EXE>/` (`ULTIMAII.EXE`: `analysis/ultima2/ghidra-out/ULTIMAII.EXE/`). For a string, search its address (e.g. `0x4490`).
3. **Read** the decompiled C. Check the listing when it looks odd.
4. **Name it**: add `address,name,comment` to `docs/ultimaN/symbols/<EXE>.csv`.
5. **Re-export**: `./tools/ghidra-export.ps1 -Exe <EXE>`. The name now appears in every caller.
6. **Write it up** in `docs/ultimaN/exe/<EXE>.md` with the address, so anyone can follow it back.

## Gotchas

- **Standard names import standard signatures.** Naming something `fopen`, `fread`, `exit` etc. makes Ghidra apply
  its C-library prototype, which may not fit this compiler (see step 4). The listing is always the truth.
- **Register arguments.** Hand-written assembly helpers (like `put_pixel_regs`, `map_tile_at`) take arguments in
  registers, which the decompiler shows as `in_AX`, `unaff_SI` etc.
- **Addresses are stable, names aren't.** Names change as understanding improves; the address never does.
  That's why the docs always give both.
- **Function sizes can overlap.** Ghidra sometimes counts shared code in two functions (e.g. `put_pixel` runs into `put_pixel_regs`).
