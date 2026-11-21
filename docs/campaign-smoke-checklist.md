# Ultima I campaign smoke checklist

Use this checklist to compare observable behavior, not to establish new DOS
rules. “Pending” means **not tested**, not a pass. No real-asset run was made
for #18.

## Asset-free CI

After `dotnet build`, CI uses native .NET 11 `dotnet test --no-build` in
[Microsoft.Testing.Platform (MTP) mode](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-mtp-mode),
as selected by the root `global.json`. This runs every test project in the
solution, so adding a test project to the solution needs no workflow change.
[`dotnet run --project`](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-run-and-debug?tabs=dotnetcli)
also works with standalone xUnit v3 projects on MTP v2 and is valid for CI,
but it runs only the specified project. For an optional local run, use this
command from the repository root:

```powershell
dotnet run --project .\src\WorldDomination.Ultima.One\DomainTests\WorldDomination.Ultima.One.DomainTests.csproj
```

The [SyntheticParity fixtures](../src/WorldDomination.Ultima.One/DomainTests/SyntheticParity/)
generate fresh byte arrays in memory: no downloads, file I/O or generated
binaries to check in. They encode documented layouts, not dumps or reproductions
of original game content.

| Input | Expected observable result | Status / evidence |
|---|---|---|
| `PlayerRecordFixture.Create()` as slot 4, other slots absent; Tandy; press `B`, `4` | The record is selectable and GEN emits Tandy and one-based slot 4, without Enter. | CI checks the typed handoff from actual record bytes. [GEN notes](exe/GEN.EXE.md), `1000:13b2`, `1000:16dc`, `1000:1643`. |
| Same record and `OverworldDataFixture.CreateMap()` | OUT's initial state sees `QA Walker`, HP 150, food 200, seed `0x1234`, turn counter `0x00010203` and position `(0,1)`. In separate fresh runs: Right targets mountains and Down targets water (position unchanged on foot); Left crosses the seam to grass at `(167,1)`. The north row has landmark, town and dungeon tile IDs 6, 7 and 9 at x=0, 1 and 2. These markers are not location entries. | Pending #3 integration; the GEN test does not validate these fields or movement. [Record and map formats](formats.md), [OUT movement](exe/OUT.EXE.md#moving-cmd_move--can_move_overworlddir-100004af), and [OUT symbols](symbols/OUT.EXE.csv) (`load_player`, `map_tile_at`, `view_to_map_x/y`, `cmd_move`). No assertions about turn costs, idle timing, encounters or RNG. |
| `OverworldDataFixture.CreateMapTiles(adapter)` | Tile 0, top row starts with palette indices `1,2,3,0` for CGA, `1,2,4,8` for EGA, and `1,14` for Tandy. Remaining pixels are zero. | Pending OUT decoder consumption; [pixel layouts and tile sizes](formats.md), OUT `draw_tile16` (`1000:a5cf`). |

The record is a read-side fixture, not a GEN initializer or a safe save for a
real DOS run. No fixtures model writing, town/dungeon progression, space combat
or the finale.

## Windows smoke: prepare an authorized disposable copy

- [ ] Record the port commit, Windows version, adapter, and authorized DOS
  release. Use a clean local scratch directory **outside** Steam, cloud-sync
  folders and version control. Do not point the app or a DOS emulator at the
  install. Do not use Steam launch or cloud sync for the copy.
- [ ] Copy the authorized game **data** into the scratch directory. The port
  reads the DOS EXEs as read-only data and never executes them: `ULTIMA.EXE`
  supplies embedded logo and title-sequence graphics (including flag frames),
  EGA/Tandy palettes, and launcher text; `GEN.EXE` supplies menu and prompt
  strings. The castle background is separate: copy `CASTLE.4` for CGA or
  `CASTLE.16` for EGA/Tandy. When checking an OUT build, also copy the required
  map/tile inputs listed in [program flow](program-flow.md#what-each-program-loads). Do not bulk-copy
  saves. For Continue, use only a deliberately prepared, disposable QA
  character, for example as `PLAYER4.U1`; keep the other slots absent.
  If safe inputs are unavailable, mark the run **blocked**.
- [ ] Take a filename and SHA-256 inventory before and after a read-only run.
  Added or removed files or changed hashes (including any `PLAYER*.U1` or
  `inuse.u1`) fail this check. Run from the repository root with an explicit
  `--game-dir`, for example:

  ```powershell
  $copy = 'C:\QA\UltimaI-smoke'
  function Get-SmokeInventory($path) {
      Get-ChildItem -LiteralPath $path -File -Recurse -Force | ForEach-Object {
          '{0} {1}' -f [IO.Path]::GetRelativePath($path, $_.FullName),
              (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
      } | Sort-Object
  }
  $before = Get-SmokeInventory $copy
  dotnet run --project .\src\WorldDomination.Ultima.One\Application -- --game-dir $copy --video ega
  $after = Get-SmokeInventory $copy
  Compare-Object -ReferenceObject $before -DifferenceObject $after
  ```

  An empty comparison after a successful run means no file changes were
  observed. Repeat with `--video cga` or `--video tandy` as needed. A separate
  DOS comparison, if authorized, must mount **only** its own disposable game
  copy, never Steam or a host drive. It is not required for #3.

## Windows smoke: campaign checkpoints

| Check | Input and expected observable state | Current gate / evidence |
|---|---|---|
| [ ] Launcher → GEN | Press a key during the intro; wait for the title and credits to finish. GEN opens in the selected adapter. | Available. [ULTIMA notes](exe/ULTIMA.EXE.md) and [handoff](program-flow.md#call-sites-evidence), ULTIMA `1000:0a27`. The port uses one window instead of executing DOS modules. |
| [ ] GEN Continue | Press `B`; with only `PLAYER4.U1`, row 4 shows its name and other rows are blank. Try `1`, then Esc; the empty slot does not advance and Esc goes to the menu. Press `B`, `4`; no Enter needed. The base port stops at the OUT placeholder, preserving adapter and slot. | Available. [GEN notes](exe/GEN.EXE.md) distinguish the port's stricter size/name checks and non-pixel-exact rendering from DOS. |
| [ ] GEN creation / writes | `A`, or `B` then Enter on a truly empty roster, shows creation unavailable. Esc returns; there is no new save. Do not try to validate character creation, slot replacement or `Q` save/reload yet. | Unavailable screen is observable now; writers are pending. [GEN writer](exe/GEN.EXE.md#creation-and-replacement-partly-traced-not-ported) and OUT `cmd_quit` (`1000:5b54`) are DOS evidence, not permission to port or exercise writing. |
| [ ] OUT first step | On a build with #3, Continue from a disposable character on foot with a known clear grass neighbor. Note the starting coordinates and direction, then press that arrow once; expect the world view to recenter one tile in that direction. Retry from a fresh copy toward known mountains; expect no position change. Compare the file inventories after exit. | Pending #3 at this baseline. [OUT movement and view](exe/OUT.EXE.md#overworld); `cmd_move` `1000:066f`, `can_move_overworld` `1000:04af`. Town, castle, dungeon and further turn behavior are not covered by this slice. |
| [ ] OUT → SPACE → OUT | Checkpoint for later: `B` at shuttle tile 17. The documented DOS boundary carries video and slot with `inuse.u1`, and OUT reads `inuse.u1` on return with `S`. | Pending #15 and a port; no flight, combat or return-trigger expectations yet. [Program flow](program-flow.md#call-sites-evidence), OUT `1000:118d`, `1000:1135`, `load_player` `1000:03e9`. |
| [ ] OUT → MONDAIN → OUT | Checkpoint for later: `B` at time-machine tile 18. DOS refuses boarding without all four gems; the documented handoff with them uses `inuse.u1`, and OUT reads it on return with `M`. | Pending #15 and a port; no finale input, win, exit-trigger or record-delta expectations yet. [OUT boarding](exe/OUT.EXE.md#boarding-cmd_board-1000118d) and [program flow](program-flow.md#call-sites-evidence). |

For each check, retain locally: **revision/build, adapter, setup and exact key
sequence, expected vs. observed state, evidence link/address, and
pass/fail/blocked/pending**. For a read-only check record whether the inventories
matched. Report only a sanitized summary: do not commit or upload game files,
saves, exports or raw captures. Dispose of the scratch copy when finished.
