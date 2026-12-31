# ULTIMA.EXE: launcher, intro and title

**Reverse engineering: complete.** All 126 functions are named in [../symbols/ULTIMA.EXE.csv](../symbols/ULTIMA.EXE.csv).
How these docs connect to the Ghidra output: [../how-the-docs-link.md](../../how-the-docs-link.md).

**C# port:** [LauncherSession](../../../src/WorldDomination.Ultima.One/Domain/Launcher/LauncherSession.cs) reproduces the
attract loop and returns the selected graphics mode and unchanged argument to the host at the GEN
handoff. The [Windows host](../../../src/WorldDomination.Ultima.One/Application/) opens the GEN menu. DOS BIOS,
memory checks and floppy retries do not apply to the managed host; missing or unsupported assets
are reported at startup. ULTIMA.EXE is never read at run time: its logo tables (DS:3262, DS:4320), flag frames
(DS:0124), palettes (DS:49AA, DS:49BC), random seed (DS:4992) and screen text are ported verbatim into
[LauncherData](../../../src/WorldDomination.Ultima.One/Domain/Launcher/LauncherData.cs). At startup the host only checks
that ULTIMA.EXE, GEN.EXE, OUT.EXE, SPACE.EXE and MONDAIN.EXE exist in the game directory
([ProofOfPurchase](../../../src/WorldDomination.Ultima.One/Domain/Launcher/ProofOfPurchase.cs)); their contents are
never opened. The port uses a Windows monospace font rather than the BIOS font and
paces the CPU-driven reveals for modern displays, while the explicit waits use DOS timer ticks.
See the [README](../../../README.md#download) to run or publish the game.

> **Pictures:** the images below are generated from *your* game files into `work/assets/` (git-ignored).
> Run once: `dotnet run tools/U1Assets.cs -- "C:\Program Files (x86)\Steam\steamapps\common\Ultima I" work/assets`
>
> **Diagrams** are Mermaid. They render on GitHub; in VS Code install the *Markdown Preview Mermaid Support* extension.

ULTIMA.EXE's whole job: check the hardware, play an attract-mode intro until a key is pressed, then
run `gen.exe`. It never returns: the last thing it does is replace itself with GEN.

---

## 1. The big picture

```mermaid
flowchart TD
    A([DOS runs ULTIMA.EXE]) --> B[entry_stub<br/>bigger stack]
    B --> C[start<br/>C runtime setup]
    C --> D[c_main_wrapper<br/>set up stdin/stdout]
    D --> E[main]
    E --> F[Check hardware<br/>video card + memory]
    F --> G[Loading screen<br/>+ load castle picture]
    G --> H{{Attract loop}}
    H --> I[Origin logo<br/>dissolves in]
    I --> J[Two text screens]
    J --> K[Castle with<br/>waving flags]
    K --> H
    I -. key .-> T
    J -. key .-> T
    K -. key .-> T
    T[Title + credits] --> X([execl gen.exe])
```

## 2. What's where in the file

```mermaid
flowchart LR
    subgraph EXE["ULTIMA.EXE (36,880 bytes)"]
        direction TB
        H0["0x0000 MZ header (512 bytes)"]
        C0["1000:0000 C runtime startup"]
        C1["1000:03e9 GAME CODE (C)"]
        C2["1000:0e4d C runtime library<br/>stdio · exec · malloc · strings"]
        C3["1000:3478 HARDWARE LAYER (assembly)<br/>video · keyboard · timer · RNG"]
        D0["13ed:0000 DATA (DS)<br/>strings · logo · palettes · tables · globals"]
        S0["188f:0000 entry_stub"]
    end
    H0 --> C0 --> C1 --> C2 --> C3 --> D0 --> S0
```

| Address range | File offset | What | Written in |
|---|---|---|---|
| (header) | `0x0000`–`0x01FF` | MZ header: sizes, relocations, entry point | |
| `1000:0000`–`03e8` | `0x0200`– | C runtime startup | C runtime |
| `1000:03e9`–`0e4c` | `0x05E9`– | **Game code**: 18 functions (`main` is the last) | C |
| `1000:0e4d`–`3477` | `0x104D`– | C runtime library: 76 functions | C runtime |
| `1000:3478`–`3ec7` | `0x3678`– | **Hardware layer**: 28 functions | assembly |
| `13ed:0000`–`a63f` | `0x40D0`– | Data segment (DS) | |
| `188f:0000` | `0x8AF0` | `entry_stub`, the real entry point in the MZ header | assembly |

---

## 3. Startup: `main` (`1000:0df9`)

```mermaid
flowchart TD
    M[main argc argv] --> M1["set_critical_error_handler(1)<br/>own INT 24h handler: no 'Abort, Retry, Fail?'"]
    M1 --> M2["save argv[1] for GEN<br/>'C' → force CGA"]
    M2 --> M3[detect_video_or_exit]
    M3 --> M3a[detect_video] & M3b[reserve_memory]
    M3 -->|mono EGA| ERR1(["'Ultima I requires a Color Graphics Adapter.'<br/>exit(1)"])
    M3 --> M4[check_memory_or_exit]
    M4 -->|"< 100 KB free"| ERR2(["'Not enough memory.'<br/>exit(1)"])
    M4 --> M5[draw_loading_screen]
    M5 --> M5a["init_graphics(1)<br/>colours + scanline table + video mode"]
    M5 --> M6[load_castle_picture]
    M6 --> M7{EGA?}
    M7 -->|yes| M8[convert_castle_to_ega]
    M7 -->|no| L
    M8 --> L{{"loop forever:<br/>intro_logo()<br/>intro_text_and_castle()"}}
```

```c
void main(int argc, char **argv)
{
    set_critical_error_handler(1);
    g_genArg   = argv[1];                        // [4a2a], handed to GEN later
    g_forceCga = to_upper(argv[1][0]) == 'C';    // [4a28]
    detect_video_or_exit();
    check_memory_or_exit();
    draw_loading_screen();                       // also sets the video mode
    load_castle_picture();                       // castle.4 or castle.16 -> DS:4a2c
    if (g_video == EGA) convert_castle_to_ega();
    for (;;) { intro_logo(); intro_text_and_castle(); }
}
```

### The loading screen

`draw_loading_screen` is on screen only while the castle picture loads from disk (a noticeable wait on a floppy):
two bands of 3 lines (x 112–200, y 58–60 and 74–76), "Ultima I" between them, "The First Age of Darkness",
and "Copyright (C) 1987 Origin Systems, Inc." at the bottom.

Text is placed with `set_cursor(col, row)` on the BIOS 40×25 text grid, so pixel position = (col × 8, row × 8).

---

## 4. The attract loop, screen by screen

```mermaid
sequenceDiagram
    participant L as main loop
    participant O as intro_logo
    participant T as intro_text_and_castle
    participant C as show_castle_animated
    participant G as title_and_launch_gen
    L->>O: 1
    O->>O: clear, fizzle-dissolve logo (2,138 steps)
    O->>O: wait 5 ticks, "Presents...", wait 45 ticks (~2.5 s)
    O-->>G: key pressed during the dissolve?
    L->>T: 2
    T->>T: "...a new release of the best selling ... adventure..." (up to 75 ticks, ~4 s)
    T->>T: "...Lord British's original fantasy masterpiece..." (up to 75 ticks)
    T->>C: 3
    C->>C: blit castle, castle palette, 100 frames x 3 ticks of flags (~16 s)
    C-->>T: key pressed?
    T-->>G: key pressed?
    Note over L: no key: loop back to 1
    G->>G: curtain-reveal logo + credits, wait 60 ticks (~3.3 s)
    G->>G: execl("gen.exe", "gen.exe", argv[1], NULL)
```

`delay_ticks` itself does not poll. The fizzle polls every LFSR step, the text screens after
each 1-tick delay, and the castle after each flag draw following a 3-tick delay. A key
pressed during the logo's 5- or 45-tick waits is picked up by the first text-screen poll.
The title's 60-tick wait cannot be skipped.

### Screen 1: the Origin logo dissolves in (`intro_logo` → `dissolve_logo`)

| 10% | 50% | 100% |
|---|---|---|
| ![](../../../work/assets/ultima_fizzle_010.png) | ![](../../../work/assets/ultima_fizzle_050.png) | ![](../../../work/assets/ultima_fizzle_100.png) |

**How the "fizzle" works** (`dissolve_region` → `fizzle_dissolve` → `dissolve_plot_cell`):

1. The logo box (21,20)–(297,83) is divided into a grid of **31 rows × 69 columns of cells**. Each cell owns
   8 pixels: 4 spread across (columns c, c+69, c+138, c+207) × 2 rows (r, r+31).
2. To visit the 2,139 cells in a random-*looking* order **without repeats and without remembering which
   were done**, it uses a **linear-feedback shift register (LFSR)**:
   ```c
   bits = bit_length(cells - 1);              // 12 bits for 2,138
   taps = lfsr_taps[bits - 2];                // table DS:43a0 -> 0xCA0
   v = 1;
   do {
       if (v / 69 < 31) plot_cell(v / 69, v % 69);
       v = (v & 1) ? (v >> 1) ^ taps : v >> 1; // Galois LFSR step
   } while (v != 1 && !key_pressed);
   ```
   With the right taps, an n-bit LFSR steps through **every value from 1 to 2ⁿ−1 exactly once**. Values past
   the last cell are skipped. The tap table at `DS:43a0` holds standard maximal-length taps for 2 to 16 bits:
   `3, 6, C, 14, 30, 60, B8, 110, 240, 500, CA0, 1B00, 3500, 6000, B400`.
3. **The catch:** an LFSR never produces **0**, so **cell 0 is never drawn**. Right after the dissolve,
   `dissolve_logo` calls `put_pixel(0x59, 0x33)`. That's cell 0's only lit pixel (column 0+69, row 0+31), drawn by hand:

   ![](../../../work/assets/ultima_fizzle_fixup.png) *(the fix-up pixel shown in red)*

The logo itself is stored in the EXE as **ASCII art**: 64 rows where `*` = pixel, split into
199- and 76-character strings in pointer tables `DS:3262` and `DS:4320`. The fizzle switches
tables at column 199 and draws only rows 0–61. The curtain switches at 198, so the second
string appears one pixel to the left (and its trailing NUL does not plot).

![](../../../work/assets/ultima_logo.png)

### Screen 2: the text screens (`intro_text_and_castle`)

Prints at rows 12–14 (white on CGA, light cyan on EGA/Tandy):
"...a new release of the best / selling personal computer / role-playing adventure...", waits up to 75 ticks,
clears rows 90–179 with `fill_rect`, then "...Lord British's original / fantasy masterpiece...", waits again.

### Screen 3: the castle (`show_castle_animated`)

![](../../../work/assets/castle16_castle_palette.png)

1. Clear the screen. On EGA/Tandy, switch to the **castle palette** (`set_castle_palette`, `DS:49bc`).
   The picture's colour numbers only look right with this palette (sky blue, grey stone, green grass).
2. Copy the picture to video memory with the adapter's blitter: `blit_castle_cga` (16 KB straight copy),
   `blit_castle_ega` (4 planes × 8,000 bytes), `blit_castle_tandy` (200 rows × 160 bytes via the scanline table).
   The port decodes visible rows only: `CASTLE.4` needs 16,192 bytes
   (`0x2000` plus 100 rows of 80 bytes), not the padding after the final odd row.
3. 100 frames: `delay_ticks(3)`, then `animate_castle_flag(123)` and `animate_castle_flag(196)`. Each picks one of
   **three 7×7 flag frames** at random and draws it at rows 55–61 with `draw_7x7_sprite`:

   ![](../../../work/assets/ultima_flags.png)

4. Clear, restore the normal palette. Return the key if one was pressed.

### The title and hand-off (`title_and_launch_gen`)

1. `curtain_reveal_logo` (`0926`, [curtain timing](#curtain-reveal-0926-171)): `fill_rect(0, 20, 319, 83, 0)` clears
   **only pixel rows 20–83** (full width), then it draws the logo **from the top and bottom rows toward the middle**:
   for each row pair i (0–31) it runs the columns 0–274, plotting row i then row 63−i of each column. Nothing else on
   the screen is touched. The paths into `0a27` differ: a key during the fizzle comes straight from `intro_logo`
   (`0df1`; `dissolve_logo` had cleared the screen, so only the logo box holds pixels), while a key at the text
   screens or the castle first clears the whole screen (`0d3f`, `fill_rect(0, 0, 319, 199, 0)`).
2. Credits: " ULTIMA and LORD BRITISH are registered / trademarks of Richard Garriott and / Origin Systems, Inc."
   and "Conversion by: John Fachini".
3. `delay_ticks(60)` (~3.3 s).
4. Loop forever: `execl("gen.exe", "gen.exe", argv[1], NULL)`. If that returns (file not found: wrong floppy),
   show "Insert ULTIMA I disk and press RETURN", wait for Enter, erase, try again.

### Curtain reveal (`0926`, #171)

The reveal never waits (no `delay_ticks`, no retrace), so DOS paces it by CPU speed alone. The port calibrates it to
the Steam DOSBox `cycles=500` (500,000 instructions per second, 2 µs each, [differences](../bugs_and_differences.md)
row 5 and D5/D9). `LauncherSession.AdvanceCurtain(elapsed)` pays the steps out of a time budget (`Tick` gives it one
DOS timer tick, 1/18.2065 s), so the picture at a given total time does not depend on the host's tick size. A step is
one column of a row pair: the top pixel (`09a5`) then the bottom pixel (`09f1`).

Instruction counts from `listing.asm` on the CGA/Tandy `put_pixel` path (`38f5` to `3a0f`: 13 to `391c`, 2 mode tests,
19 body, 8 epilogue = 42):

| Part | Instructions |
|---|---|
| column, left table (x < 198): top test `0973–09a9` 12, bottom test `09b9–09f5` 13, tail `0a05–0a13` 6 | 31 |
| column, right table (x ≥ 198): 14 + 15 + 6 | 35 |
| each lit pixel: 3 pushes, call, `put_pixel` 42, `mov sp` | 47 |
| row pair head `0960–096e` / last-column tail (`jge` taken, `0a16–0a1f`) | 4 / 3 more |
| the fill (`0926–095b` about 28, `fill_rect` setup about 50, epilogue 6, per row 21 + 80 `rep stosb` iterations) | about 6,548 |

Reveal: 32 × (198 × 31 + 77 × 35 + 4 + 3) = 282,880 loop instructions, plus 47 × 4,367 lit logo pixels = 205,249, in all
488,129 instructions = 976.3 ms. The clear before it (6,548 instructions) is 13.1 ms; together 0.989 s, about 18 timer
ticks. The EGA path adds `out` instructions to `put_pixel`, the final `ret` (about 6 instructions) is left out, and the
`rep stosb` iterations are counted as one instruction each, so this is an approximation, not a measurement.

---

## 5. The hardware layer

### Detecting the video card: `detect_video` → global `[47f8]`

```mermaid
flowchart TD
    A{BIOS model byte<br/>at F000:FFFE} -->|FD = PCjr| CGA[0 = CGA]
    A -->|FF = PC / Tandy| B{"'Tandy' found in<br/>ROM F000:A000-FFFF?"}
    B -->|yes| TANDY[2 = Tandy 1000]
    B -->|no| E
    A -->|other| E{"INT 10h AH=12h BL=10h<br/>EGA present?"}
    E -->|colour EGA| EGA[1 = EGA]
    E -->|mono EGA| MONO["-1 = refused"]
    E -->|no EGA| CGA
```

| `[47f8]` | Adapter | BIOS mode | Video memory | Row layout | Pixels |
|---|---|---|---|---|---|
| 0 | CGA | 4 (320×200×4) | `B800:0000` | 80 bytes; odd rows at +0x2000 | 2 bpp |
| 1 | EGA | 0Dh (320×200×16) | `A000:0000` | 40 bytes per plane | 4 planes × 1 bpp |
| 2 | Tandy 1000 | 09h (320×200×16) | `B800:0000` | 160 bytes; 4-way interleave (+0x2000 × (row & 3)) | 4 bpp |

`build_scanline_table` precomputes the video-memory offset of all 200 rows into `DS:4802`, so `put_pixel`
handles all three layouts with one table lookup plus a per-adapter bit-twiddle.

### Colours (`init_graphics`)

| Global | Used for | CGA | EGA / Tandy |
|---|---|---|---|
| `[4a20]` | Normal text | 3 (light grey) | 15 (white) |
| `[4a22]` | Highlight; logo on CGA | 1 (cyan) | 12 (light red) |
| `[4a24]` | Loading-screen lines | 2 (magenta) | 1 (blue) |
| `[4a26]` | Intro text | 3 (light grey) | 11 (light cyan) |
| (fixed) | Logo on EGA/Tandy | | 9 (light blue) |

CGA runs palette 1 (black, cyan, magenta, light grey). EGA uses the standard palette `DS:49aa`, except during the
castle (`DS:49bc`). Colour tables: [../formats.md](../formats.md#colours).

### Timing: `delay_ticks(n)`

Hooks the timer-tick interrupt (`INT 1Ch`, **18.2 times a second**), waits until its counter reaches n, and restores
the old handler. The program has no "frames per second": every animation is paced in these ticks.

### Keyboard: `poll_key(show_cursor)`

Non-blocking, via DOS direct console input (`INT 21h AH=06h`). Returns 0 (no key), 1–4 (arrows: left, right,
up, down), `0xC9`–`0xD2` (F1–F10), or the ASCII code. With `show_cursor`, it blinks an 8×8 XOR block at the text cursor.

### Randomness: `random_range(lo, hi)`

A 16-bit shift-register generator. Seed `[4992]`: add `0x9248`, rotate right three bits, then
mask the low 10 bits of the rotated value. Repeatedly subtract `hi - lo` while the value is
greater than `hi - lo`, then add `lo`. The same routine appears in OUT.EXE.

---

## 6. Function reference (all 126)

Addresses link nothing by themselves. Find them with **Ctrl+Shift+F** → `==== name @` in `analysis/ghidra-out/ULTIMA.EXE/`.
"Never called" = present in the EXE but unreachable (library leftovers, or one dead game function).

### Game code (C) – 18

| Address | Name | Bytes | Called by | What it does |
|---|---|---|---|---|
| `0df9` | `main` | 84 | `c_main_wrapper` | Startup checks, loading screen, castle load, then loops the intro forever |
| `04d0` | `detect_video_or_exit` | 70 | `main` | `detect_video`; mono EGA → error + `exit(1)`; `reserve_memory` (Tandy keeps 16 KB extra) |
| `0516` | `check_memory_or_exit` | 37 | `main` | Largest free block < `0x1900` paragraphs (100 KB) → error + `exit(1)` |
| `0586` | `draw_loading_screen` | 162 | `main` | `init_graphics(1)`; 6 lines; title, subtitle, copyright |
| `0af7` | `load_castle_picture` | 110 | `main` | `castle.4` (16,384 bytes) or `castle.16` (32,000) → buffer `DS:4a2c` |
| `0db3` | `intro_logo` | 70 | `main` | Logo dissolve; then "Presents..." with delays; key → title |
| `0d4c` | `dissolve_logo` | 103 | `intro_logo` | Clear; dissolve logo into (21,20)–(297,83); fix-up pixel (0x59,0x33) |
| `08bf` | `dissolve_region` | 103 | `dissolve_logo` | Box → cell grid (rows = (h−1)/2 rounded up, cols = w/4) → `fizzle_dissolve` |
| `0628` | `fizzle_dissolve` | 250 | `dissolve_region` | LFSR walk over all cells; stops early on a key |
| `0722` | `bit_length` | 34 | `fizzle_dissolve` | Number of bits in n (picks the LFSR width) |
| `0744` | `dissolve_plot_cell` | 379 | `fizzle_dissolve` | Plots one cell's 8 pixels from the ASCII-art logo |
| `0c08` | `intro_text_and_castle` | 324 | `main` | The two text screens, then the castle; key → title |
| `0b65` | `show_castle_animated` | 163 | `intro_text_and_castle` | Blit castle, castle palette, 100 frames of flags |
| `0473` | `animate_castle_flag` | 93 | `show_castle_animated` | Random one of 3 flag frames at column x; returns key |
| `03e9` | `draw_7x7_sprite` | 138 | `animate_castle_flag` | 7×7 two-colour sprite at rows 55–61 |
| `0a27` | `title_and_launch_gen` | 208 | `intro_logo`, `intro_text_and_castle` | Curtain logo, credits, wait, `execl("gen.exe"…)` with disk-prompt retry |
| `0926` | `curtain_reveal_logo` | 257 | `title_and_launch_gen` | Clears rows 20-83, then draws the logo column by column from the top and bottom rows toward the middle |
| `053b` | `unused_insert_disk_prompt` | 75 | never called | "Please insert the ULTIMA I disk...", wait for key, erase |

### Hardware layer (assembly) – 28

| Address | Name | Bytes | What it does |
|---|---|---|---|
| `3478` | `detect_video` | 109 | See the flowchart above; result in `[47f8]` |
| `3af5` | `init_graphics` | 161 | Colour globals per adapter; force-CGA; scanline table; optionally set the mode |
| `3a78` | `build_scanline_table` | 125 | 200 row offsets into `DS:4802` for the current adapter |
| `3500` | `set_mode_cga` | 53 | Video off (port 3D8), mode 4, background 0, palette 1, video on |
| `3c45` | `set_mode_ega` | 39 | Mode 0Dh + palette `DS:49aa` (`INT 10h AX=1002h`) |
| `3c1e` | `set_mode_tandy` | 39 | Mode 09h + palette `DS:49aa` |
| `3c6c` | `set_castle_palette` | 27 | Palette `DS:49bc` |
| `3c87` | `restore_palette` | 27 | Palette `DS:49aa` |
| `3bd5` | `reserve_memory` | 73 | DOS: largest free block → `[4996]`; Tandy: also reserves 16 KB (its video memory is system RAM) |
| `38f5` | `put_pixel` | 32 | `put_pixel(x, y, colour)` for all three adapters |
| `3915` | `put_pixel_regs` | 250 | Same, with register arguments (SI = x, DI = y, DX = colour) |
| `381a` | `draw_line` | 33 | `draw_line(x1, y1, x2, y2, colour)` |
| `383b` | `draw_line_impl` | 186 | Bresenham's line algorithm |
| `3566` | `fill_rect` | 664 | `fill_rect(x1, y1, x2, y2, colour)`; fast byte fills per adapter |
| `34e5` | `set_cursor` | 27 | `set_cursor(col, row)`: `INT 10h AH=02h` |
| `3535` | `print_string` | 49 | `print_string(s, colour)`: `INT 10h AH=0Eh` once per character |
| `37fe` | `to_upper` | 28 | 'a'–'z' → 'A'–'Z' |
| `3ccd` | `blit_castle_cga` | 28 | 16,384 bytes → `B800:0000` |
| `3d6a` | `blit_castle_ega` | 70 | 4 planes × 8,000 bytes → `A000:0000` via the map mask |
| `3ca2` | `blit_castle_tandy` | 43 | 200 rows × 160 bytes via the scanline table |
| `3ce9` | `convert_castle_to_ega` | 129 | Packed 4 bpp → 4 bit planes (uses a temporary DOS memory block) |
| `3a12` | `delay_ticks` | 25 | Wait n timer ticks (18.2 per second) |
| `3a2b` | `delay_impl` | 59 | Hook `INT 1Ch`, count, restore |
| `3b96` | `random_range` | 63 | `random_range(lo, hi)` |
| `3db0` | `poll_key` | 153 | Non-blocking key read (see above) |
| `3e49` | `toggle_cursor_block` | 79 | XOR an 8×8 block at the text cursor |
| `3ea8` | `flush_keyboard` | 32 | Empty the BIOS keyboard buffer (skipped on model-FF machines) |
| `3e98` | `flush_keyboard_wrapper` | 16 | Calls `flush_keyboard` (never called) |

### C runtime library – 80

These come from the compiler's standard library, not from Origin. You don't need them to understand the game,
but they show what a C program carried around in 1987.

| Group | Functions |
|---|---|
| Startup / exit | `entry_stub` (188f:0000), `start` (0000), `c_main_wrapper` (12b7), `rt_parse_decimal` (03ae), `rt_fatal_error` (03dc), `rt_init_memory` (14b7), `set_critical_error_handler` (141e), `critical_error_handler` (1476), `exit` (0e82), `_exit` (24cb) |
| stdio | `fopen` (1009), `_openfile` (1053), `fread` (11b4), `fclose` (0f96), `_filbuf` (1f5a), `_flsbuf` (20f4), `_getbuf` (2b8b), `printf` (126f), `_doprnt` (1ae7), `_doprnt_convert` (153d), `_doprnt_number` (26d5), `_doprnt_putc` (1222), `fputs` (1cd1), `_fputs_impl` (253b) |
| Low-level I/O | `open` (1d03), `creat` (1f35), `close` (1c1a), `read` (260e), `write` (28f8), `_text_mode_helper` (2d66), `_fd_lookup` (24f2) |
| One DOS call each | `dos_open` 3Dh (2437), `dos_close` 3Eh (2448), `dos_read` 3Fh (2456), `dos_write` 40h (248e), `dos_lseek` 42h (246a), `dos_ioctl` 44h (24b7), `dos_ioctl2` 44h (2be6), `dos_create` 3Ch (2bf8), `dos_create_unique` 5Ah (2c16), `dos_get_attributes` 43h (331f), `dos_call` (2c09), `dos_error_to_errno` 59h (23cc), `dos_check_result` (2428), `dos_clear_errno` (241a), `rt_set_4660` (24e5) |
| exec | `execl` (0e4d), `execv` (0e68), `execle` (1c62), `execve` (1c93), `exec_find_program` (2595), `exec_loader` (2a1a), `load_and_run_exe` (30f4) |
| Memory | `malloc` (2ca4), `_free_block` (1b71), `free` (1bfe), `_malloc_search` (2d3b), `sbrk` (33da), `sbrk_wrapper_1` (33b2), `sbrk_wrapper_2` (33c0), `sbrk_core` (33ce) |
| Strings / numbers | `strlen` (2c8d), `strcpy` (3333), `strncpy_z` (3367), `_str_helper_1` (2e3b), `_str_helper_2` (2ebc), `memmove` (2c27), `memset` (2c49), `isdigit` (2d47), `islower` (3348), `toupper` (2f3c), `strupr` (28c9), `utoa_hex` (2c5c), `ultoa` (2755), `utoa` (27b9), `ltoa` (27e0), `itoa` (2846), `ultoa_radix` (2865), `ulong_divmod` (134d), `long_divmod` (1373) |

One interesting runtime detail: **`exec` doesn't use DOS's program loader** (`INT 21h AH=4Bh`). `load_and_run_exe`
reads the next EXE's header itself, shrinks memory, loads the code over the current program, applies the
relocations and jumps to it. That's a true "replace me" exec (DOS's own loader would keep the parent in memory).
It's why the message reads "Exec *loader* error".

---

## 7. Data the code uses (DS = `13ed`)

| Address | Size | What |
|---|---|---|
| `0124`, `0164`, `01a4` | 3 × 64 | Flag frames (7 rows × 8 bytes, 0 = background) |
| `026e`–`0291` | | Loading-screen text |
| `3262` | 64 words | Logo row pointers, columns 0–197 |
| `4320` | 64 words | Logo row pointers, columns 198–274 |
| `43a0` | 15 words | LFSR taps for 2–16 bits |
| `43bf`–`453e` | | Credits, disk prompt, file names (`castle.4`, `rb`, `castle.16`, `gen.exe`), intro text |
| `47a0` | 5 | `"Tandy"`, searched for in the BIOS ROM |
| `47f8` | word | Video adapter (0 CGA, 1 EGA, 2 Tandy) |
| `47fc` | word | Bits per pixel in the current mode (2 / 1 / 4) |
| `4802` | 200 words | Scanline offset table |
| `4992` | word | RNG seed |
| `4996` | word | Largest free memory block (paragraphs) |
| `49aa` | 17 | Normal EGA palette (`00-07 38-3F`, border 0) |
| `49bc` | 17 | Castle palette |
| `4a20`–`4a26` | 4 words | Colour scheme |
| `4a28` | word | Force-CGA flag |
| `4a2a` | word | Saved `argv[1]` (passed to GEN) |
| `4a2c` | 32,000 | Picture buffer |
| `c72c` | 20 × 14 | stdio FILE table |
