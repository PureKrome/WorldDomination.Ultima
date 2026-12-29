# Reading the decompiled code: a cheat sheet for C# developers

## Mental model

These programs are 1980s C (plus a few hand-written assembly helpers) compiled for a 16-bit CPU.

| C# idea | What it looks like here |
|---|---|
| Classes, objects | None. Just functions and global variables |
| Fields / static state | Globals at fixed addresses in the data segment: `*(int *)0xdae` means "the 16-bit global at DS:0DAE" |
| `int` | 16 bits (−32768..32767). `long` is 32 bits |
| `string` | `char*`: bytes ending in `0`. Strings in the code show up as numbers, e.g. `print_string(0x1ec, ...)` means the string at DS:01EC |
| `Main(string[] args)` | `main(argc, argv)`. `argv[1]` is `*(argv + 2)` because pointers are 2 bytes |
| `Console.ReadKey` / drawing | BIOS interrupts: `swi(0x10)` = video, `swi(0x16)` = keyboard, `swi(0x21)` = DOS (files, memory, exec) |
| `switch` | Often a jump table: `JMP word ptr CS:[SI + 0x8d3]` in the listing |

## Decompiler noise glossary

| You see | It means |
|---|---|
| `FUN_1000_1853` | Unnamed function at address `1000:1853`. Name it in `docs/ultimaN/symbols/<EXE>.csv` |
| `DAT_1426_0012` | Unnamed global at `1426:0012` |
| `undefined1` / `undefined2` | 1-byte / 2-byte value of a type Ghidra couldn't work out (think `byte` / `ushort`) |
| `param_1`, `param_2` | Function arguments in order |
| `local_6` | Local variable, named after its stack position |
| `uVar1`, `iVar2`, `cVar3`, `pcVar4` | Temporaries: u = unsigned, i = int, c = char, p = pointer |
| `unaff_DS`, `in_AX` | A register value the function uses without setting it (inherited from its caller) |
| `(code *)swi(0x10); (*pcVar1)();` | An `INT 10h` call. **The decompiler hides the register arguments**: look at the listing to see `AH`, `AL`, `DX`... |
| `out(0x3d8, x)` | Write to a hardware I/O port (0x3D8 = CGA mode control register) |

## Real-mode essentials

- **Registers:** `AX BX CX DX` (each split into high/low bytes: `AH`/`AL` etc.), `SI DI` (indexes),
  `BP` (frame pointer), `SP` (stack pointer), and segment registers `CS DS ES SS`.
- **Address = segment × 16 + offset.** In GEN.EXE, DS = `1426`, so global `0xdae` is `1426:0dae`.
  Strings in `strings.txt` are listed by full address (`1426:01ec "a) Generate new character"`).
- **Calling convention:** arguments are pushed right-to-left, so the *last* `PUSH` before a `CALL` is the
  *first* argument. In the function, `[BP+4]` is arg 1, `[BP+6]` is arg 2 (near calls). The return value is in `AX`.
- **`RET 4`** at the end of a function means the function itself removes 4 bytes (2 args) from the stack.
  Typical of the hand-written assembly helpers. A plain `RET` with `MOV SP,BP` / `ADD SP,n` in the caller is compiled C.
- Interrupt references: Ralf Brown's Interrupt List. Most common here:
  `INT 10h` AH=00 set mode, 02 set cursor, 0E teletype char, 0F get mode ·
  `INT 16h` AH=00 read key, 01 key available? ·
  `INT 21h` AH=3D open, 3F read, 40 write, 3E close, 4B exec, 4C exit.

## Workflow

1. **Anchor on strings.** Find a string in `strings.txt`, then find the code that uses its offset
   (e.g. grep `0x1ec` in `decompiled.c`). That tells you what a function is about.
2. **Name the small leaf functions first** (no callees, under ~50 bytes). They're easy (e.g. `to_upper`),
   and every function that calls them gets easier to read.
3. **Read the big ones top-down** from `main`. Don't decode everything. Write a one-line guess and move on.
4. **Check against the listing** when the decompiler is vague, especially around `swi(...)` calls.
5. **Record it** in `docs/ultimaN/symbols/<EXE>.csv` (name + one-line comment), then re-run
   `./tools/ghidra-export.ps1 -Exe <EXE>`. Names flow through to every caller.
6. Mark guesses as guesses in the comment ("(guess)"). Confirm them later.
