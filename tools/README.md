# Tools

Small C# file-based apps and scripts. Run them from the repository root with
`dotnet run tools/<Tool>.cs -- args`. Generated output goes to the git-ignored `work/` folder.

- `tools/MzInfo.cs`: dump an MZ (DOS .EXE) header, entry point bytes, packer/toolchain hints and strings.
  ```
  dotnet run tools/MzInfo.cs -- "C:\Program Files (x86)\Steam\steamapps\common\Ultima I\OUT.EXE" --strings
  ```
- `tools/U1Assets.cs`: decode the game's graphics and maps and render them to PNG (verifies [docs/ultima1/formats.md](../docs/ultima1/formats.md)).
  ```
  dotnet run tools/U1Assets.cs -- "C:\Program Files (x86)\Steam\steamapps\common\Ultima I" work/assets
  ```
- `tools/U1Save.cs`: view, compare, watch and edit save files (`PLAYER1-4.U1`, `inuse.u1`). `set` makes a backup first.
  ```
  dotnet run tools/U1Save.cs -- show "C:\Program Files (x86)\Steam\steamapps\common\Ultima I\PLAYER1.U1"
  dotnet run tools/U1Save.cs -- watch "C:\Program Files (x86)\Steam\steamapps\common\Ultima I\PLAYER1.U1"
  dotnet run tools/U1Save.cs -- set <save> coins 5000
  ```
- `tools/ghidra-export.ps1`: run headless Ghidra in Docker and export disassembly and decompiled C to the ignored `analysis/ghidra-out/` folder (`ULTIMAII.EXE`: `analysis/ultima2/ghidra-out/`).
  ```
  ./tools/ghidra-export.ps1
  ```
