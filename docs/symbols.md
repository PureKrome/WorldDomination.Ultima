# Symbol files

One CSV per executable (`OUT.EXE.csv`, `GEN.EXE.csv`, ...). The headless Ghidra export applies
these before exporting, so names we work out end up in `decompiled.c` and `listing.asm`.

Format, one line per symbol (lines starting with `#` are ignored):

```
# address,name[,comment]
1000:0000,start,C runtime entry
1000:1234,detect_video_adapter,Returns 0=CGA 1=EGA 2=Tandy (guess)
```

Addresses use Ghidra's `segment:offset` form, as shown in `functions.csv`.
If no function exists at an address yet, one is created there.

For code reached by a **jump** rather than a call (e.g. command-table stubs), prefix the name with
`label:`. That disassembles and labels it without creating a function:

```
1000:8fd5,label:key_B_stub,B)oard
```

Such labels are exported with their first instructions to `labels.asm`.
Don't put data addresses in these files: they'd be disassembled as code.

Auto-analysis can still fold a named function into its neighbour afterwards, so the export shows it
only as a label inside a bigger function (Ghidra 12.2 did this to ULTIMAII.EXE's `player_dies`).
For a routine that must stay its own function, prefix the name with `function:`. After analysis,
[KeepFunctions.java](../docker/ghidra/scripts/KeepFunctions.java) splits it back out. The prefix is
not part of the name:

```
1000:0c62,function:player_dies,Zeroes HP ...
```

Use it only for real routine entries. Many plain names mark blocks inside a function, which
analysis is right to merge.

These files are our accumulated understanding of the code, so they're the most valuable thing in the repo.
