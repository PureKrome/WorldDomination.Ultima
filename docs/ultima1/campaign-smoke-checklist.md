# Ultima I campaign smoke checklist

Use this checklist to compare observable behavior, not to establish new DOS
rules. “Pending” means **not tested**, not a pass. No real-asset run was made
for #18. The real-asset results for M1 acceptance (#19) are in [M1 acceptance results](#m1-acceptance-results-19).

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

The [SyntheticParity fixtures](../../src/WorldDomination.Ultima.One/DomainTests/SyntheticParity/)
generate fresh byte arrays in memory: no downloads, file I/O or generated
binaries to check in. They encode documented layouts, not dumps or reproductions
of original game content.

| Input | Expected observable result | Status / evidence |
|---|---|---|
| `PlayerRecordFixture.Create()` as slot 4, other slots absent; Tandy; press `B`, `4` | The record is selectable and GEN emits Tandy and one-based slot 4, without Enter. | CI checks the typed handoff from actual record bytes. [GEN notes](exe/GEN.EXE.md), `1000:13b2`, `1000:16dc`, `1000:1643`. |
| Same record and `OverworldDataFixture.CreateMap()` | At `(0,1)`, Right checks mountains and Down checks water (both block walking). Left checks grass at `(167,1)` but commits to `(167,78)` after the longitude seam's Y shift. Map markers alone do not determine entry. | Synthetic [OUT tests](../../src/WorldDomination.Ultima.One/DomainTests/Out/OutSessionTests/MoveTests.cs) cover blocked arrows, seam movement and turn costs; the [save test](../../src/WorldDomination.Ultima.One/DomainTests/Out/OutSessionTests/SaveTests.cs) verifies the exact seam result through a save and GEN reload. [OUT movement](exe/OUT.EXE.md#moving-cmd_move--can_move_overworlddir-100004af). |
| `DungeonDataFixture.Create()` and the seeded QA record | E starts a first-person level 1 facing south; arrows rotate or step, I can reveal a door, and K changes floors only on a ladder with the correct facing. Q inside takes a turn but cannot write. | [Dungeon tests](../../src/WorldDomination.Ultima.One/DomainTests/Out/OutSessionTests/NavigateDungeonTests.cs) and [save tests](../../src/WorldDomination.Ultima.One/DomainTests/Out/OutSessionTests/SaveTests.cs); [traces and independent DOS observations](exe/OUT-dungeons.md#navigation-port-12). |
| `InteriorDataFixture` at town and castle coordinates | E draws a fixed interior. Arrows respect terrain and actor placement. Stepping off a boundary returns to the same overworld point; E revisits from the initial layout and position. Q cannot write until outdoors. | [Interior tests](../../src/WorldDomination.Ultima.One/DomainTests/Out/OutSessionTests/EnterTests.cs), [save tests](../../src/WorldDomination.Ultima.One/DomainTests/Out/OutSessionTests/SaveTests.cs), and [OUT listing evidence](exe/OUT.EXE.md#town-and-castle-navigation-port-10). |
| Synthetic shuttle route: Int 25, 2,100 coins, turn 3,001, grass around the town | E, `T B E Space` at the armour counter, `R A E` to ready the vacuum suit, Up to transport, `T B F Space`, Down twice to exit, Left and Up to the shuttle, then `B`. Expect a pending SPACE departure with 668 coins (500 reserved for later docking), armour 4 and fuel/shields 1,000 each. No SPACE code runs. | [OUT trade tests](../../src/WorldDomination.Ultima.One/DomainTests/Out/OutSessionTests/InteractTests.cs), including the exact-15 cap and denied selections. Listing-backed synthetic check, not an original-game route. |
| Adapter-specific synthetic tile rows | OUT selects `CGATILES.BIN` (3,328 bytes), `EGATILES.BIN` (6,656) or `T1KTILES.BIN` (6,656), then decodes rows to palette indices. | Synthetic OUT tests cover [file selection](../../src/WorldDomination.Ultima.One/DomainTests/Out/OutSessionTests/StartTests.cs) and [pixel decoding](../../src/WorldDomination.Ultima.One/DomainTests/Out/OutSessionTests/DrawViewTests.cs) for all three adapters. [Pixel layouts](formats.md), OUT `draw_tile16` (`1000:a5cf`). This does not verify adapter rendering in the host. |

The synthetic record is not a GEN initializer or a safe save for a real DOS
run. The OUT save tests write synthetic records only to disposable directories.
These tests do not launch the host or exercise real assets. Separate synthetic
[MONDAIN tests](../../src/WorldDomination.Ultima.One/DomainTests/Mondain/MondainSessionTests/)
cover finale actions, terminal victory, and the defeat transfer.

## Windows smoke: prepare an authorized disposable copy

- [x] Record the port commit, Windows version, adapter, and authorized DOS
  release. Use a clean local scratch directory **outside** Steam, cloud-sync
  folders and version control. Do not point the app or a DOS emulator at the
  install. Do not use Steam launch or cloud sync for the copy.
- [x] Copy the authorized game **data** into the scratch directory. The port
  reads the DOS EXEs as read-only data and never executes them: `ULTIMA.EXE`
  supplies embedded logo and title-sequence graphics (including flag frames),
  EGA/Tandy palettes, and launcher text; `GEN.EXE` supplies menu and prompt
  strings. The castle background is separate: copy `CASTLE.4` for CGA or
  `CASTLE.16` for EGA/Tandy. When checking an OUT build, also copy the required
  map/tile inputs listed in [program flow](program-flow.md#what-each-program-loads) and `OUT.EXE` for
  the dungeon table reads. Do not bulk-copy
  saves. Create a separate disposable save directory alongside the asset
  copy, not inside it. Always pass it with `--save-dir`; never use the port
  default or the install. For read-only Continue, seed only that disposable
  directory with a deliberately prepared QA character as `PLAYER4.U1`;
  keep the other slots absent. For creation, use a fresh empty save directory.
  If safe inputs are unavailable, mark the run **blocked**.
- [x] Take a filename and SHA-256 inventory of both directories before and
  after a read-only run. Added or removed files or changed hashes fail this
  check. A creation or OUT save run should affect only its expected slot
  and its `.json` sidecar (#160), plus a `.bak` of each for an existing slot; the asset inventory must still match. Run from the
  repository root, for example:

  ```powershell
  $copy = 'C:\QA\UltimaI-smoke\Assets'
  $saves = 'C:\QA\UltimaI-smoke\DisposableSaves'
  function Get-SmokeInventory($path) {
      Get-ChildItem -LiteralPath $path -File -Recurse -Force | ForEach-Object {
          '{0} {1}' -f [IO.Path]::GetRelativePath($path, $_.FullName),
              (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
      } | Sort-Object
  }
  $before = Get-SmokeInventory 'C:\QA\UltimaI-smoke'
  dotnet run --project .\src\WorldDomination.Ultima.One\Application -- --game-dir $copy --save-dir $saves --video ega
  $after = Get-SmokeInventory 'C:\QA\UltimaI-smoke'
  Compare-Object -ReferenceObject @($before) -DifferenceObject @($after)
  ```

  An empty comparison after a successful run means no file changes were
  observed. Repeat with `--video cga` or `--video tandy` as needed. A separate
  DOS comparison, if authorized, must mount **only** its own disposable game
  copy, never Steam or a host drive. It is not required for #3.

## Windows smoke: campaign checkpoints

| Check | Input and expected observable state | Current gate / evidence |
|---|---|---|
| [x] Launcher → GEN | Press a key during the intro; wait for the title and credits to finish. GEN opens in the selected adapter. | **Passed** in CGA, EGA and Tandy ([results](#m1-acceptance-results-19)). [ULTIMA notes](exe/ULTIMA.EXE.md) and [handoff](program-flow.md#call-sites-evidence), ULTIMA `1000:0a27`. The port uses one window instead of executing DOS modules. |
| [x] GEN Continue | Press `B`; with only `PLAYER4.U1`, row 4 shows its name and other rows are blank. Try `1`, then Esc; the empty slot does not advance and Esc goes to the menu. Press `B`, `4`; no Enter needed. OUT opens with the selected adapter and slot. | **Passed** (the owner's runs; `B`, `1` on 2026-12-29). [GEN notes](exe/GEN.EXE.md#main-menu-and-continue-assembly-verified) distinguish the port's stricter size/name checks and non-pixel-exact rendering from DOS. |
| [x] GEN creation / writes | In an empty save directory, `A` or `B` then Enter starts allocation. Esc returns without writing. To create: Right ×15, Down, Right ×15, Space, `A`, `A`, `A`, type a name, Enter, `Y`. GEN returns to its menu and only `PLAYER1.U1` (820 bytes) and its `PLAYER1.U1.json` sidecar (#160) are added. `B`, `1` continues that slot. | **Passed** 2026-12-29 (EGA, published exe). [GEN creation and writer](exe/GEN.EXE.md#creation-and-replacement). |
| [ ] GEN replacement | Use a separately prepared full disposable roster. `A`, a slot digit, then `N` leaves the slot and backup unchanged. Select again, approve with `Y`, and finish creation; expect that slot to change and its `.bak` to contain the prior bytes. | Available. [GEN replacement](exe/GEN.EXE.md#creation-and-replacement) and [U1-07](decisions.md#u1-07-m1-save-storage). |
| [x] OUT first step | Continue from a disposable character on foot with a known clear grass neighbor. Press that arrow once; expect the world view to recenter one tile in that direction. Retry from a fresh copy toward known mountains; expect no position change. Compare the file inventories after exit without Q. | **Passed** 2026-12-29 (two steps east, each recentred the view). The mountain retry was not run. [OUT movement and view](exe/OUT.EXE.md#overworld); `cmd_move` `1000:066f`, `can_move_overworld` `1000:04af`. |
| [x] OUT save and reload | Follow the [numbered-slot recipe](#windows-smoke-out-save-and-reload) below. | **Passed** (the owner: save, restart and Continue mid-run). [OUT save trace](exe/OUT.EXE.md#saving-cmd_quit-10005b54). |
| [x] OUT → town/castle → OUT | Follow the [town and castle recipe](#windows-smoke-town-and-castle-save-gate). Check indoor save refusal, edge exit, and the saved record. | **Passed** in the owner's full run; the seeded recipe was not run as written. [Listing and synthetic evidence](exe/OUT.EXE.md#town-and-castle-navigation-port-10). |
| [x] OUT → dungeon → OUT | Follow the [seeded dungeon recipe](#windows-smoke-seeded-dungeon-save-gate). Check facing, the indoor save refusal and the exact record after exit. | **Passed** in the owner's full run; the seeded recipe was not run as written. The [#12 evidence](exe/OUT-dungeons.md#navigation-port-12) lists what was checked by DOS observation and synthetic tests; the owner's full runs cover the Windows view. |
| [x] OUT dungeon combat | With controlled contents RNG, compare one failed attack and one kill, a physical chest trap and coffin ambush, readied spell consumption, and exit HP bonus. Check Ready and A/O/U/C routing and monster rendering by adapter. | **Passed**: the owner's DOS comparison (#134, all checks match) and full run. Earlier status: provisional [#13 listing and synthetic evidence](exe/OUT-dungeons.md#provisional-combat-port-13); the original combat, loot and spell runs are covered by #134, and the host by the full runs. |
| [x] OUT → SPACE → OUT | `B` at shuttle tile 17 suspends OUT and hands SPACE the video mode, slot, and boarded record in memory. The DOS counterpart writes `inuse.u1` and reads it on return with `S`. On a disposable fixture, scan, jump to a seeded encounter, fight, and return to Earth. Compare the returned in-memory record. | **Passed**: the owner's handoff checks and full runs. A DOS runtime trace of SPACE is still not done. Earlier evidence: [independent CGA landing smoke](exe/SPACE.EXE.md#independent-winforms-cga-landing-smoke-winforms-host-before-155) passed twice on the center-flight parent; those runs did not cover the cockpit, travel, or combat. [Provisional travel](exe/SPACE.EXE.md#provisional-sector-travel-16) reaches seeded enemies and has synthetic coverage. The owner's full runs and adapter checks cover the host. Still open: a DOS travel trace, a field-by-field comparison of the returned record, and the docking and fatal-return runtime checks. |
| [x] OUT → MONDAIN | `B` at time-machine tile 18 without all four gems boards but does not start the finale. With all four, the finale starts in-process. Victory stays on the ending; defeat hands HP and food zero back to OUT for recovery. Neither path writes a save. | **Passed** in the owner's full run (victory screen). See the [finale keys and assets](exe/MONDAIN.EXE.md) and [synthetic tests](../../src/WorldDomination.Ultima.One/DomainTests/Mondain/MondainSessionTests/). |

### M1 acceptance results (#19)

Sanitized summary. No game files, saves or captures were kept or uploaded.

| Run | Who and when | Build and setup | Result |
|---|---|---|---|
| Full campaign | Owner, 2026-11-27 | An edited character (99 on all stats) for speed, which the owner accepted on 2026-11-28. | **Pass.** GEN creation from an empty roster, OUT, towns and castles, dungeons, SPACE and MONDAIN to the victory screen. The owner judged the port a fair 1:1 port. |
| DOS comparison (#134) | Owner, 2026-11-25 to 2026-11-27 | The original DOS game against the port, item by item, for #11, #13 and #14 | **Pass.** Every check matches DOS; no follow-up issues. |
| Save, restart, Continue | Owner, December 2026 | Mid-run | **Pass** (#19 criterion 3). |
| Adapters and handoffs | Owner, December 2026 | CGA, EGA and Tandy | **Pass.** Startup, Launcher → GEN → OUT, OUT → SPACE → OUT, and OUT → MONDAIN (#19 criterion 5). |
| Full campaign, again | Owner, reported 2026-12-29 | A December 2026 build | **Pass.** |
| Published exe and inventories | Agent, 2026-12-29, `main` at e926865e | `publish_game.ps1 -Runtime win-x64` ("Verified win-x64 publish", unsigned). A scratch copy of the 25 data files and an empty save folder, EGA. | **Pass.** `--check` ready. Intro, GEN creation (`QATEST`), `B` `1`, two steps east, `Q` ("saving game...saved.", X 51, Y 40, turns 3). The asset copy, the Steam install and `settings.json` hashed the same before and after. The save folder holds only `PLAYER1.U1`, `PLAYER1.U1.json` and a `.bak` of each. |
| Manual publishes | Owner, reported 2026-12-29 | Windows and Linux single files | **Pass.** Both run. The Release workflow has not run yet; the first run is the pre-release tag `v0.1.0-beta`. |

Not run as written: GEN replacement, the seeded town, castle and dungeon recipes below, and the OUT first-step
mountain retry. The full runs passed through those areas. A DOS runtime trace of SPACE and MONDAIN is still not done.

### Windows smoke: town and castle save gate

**Not run as written.** The owner's full run (#19) went into and out of towns and castles.

1. In the authorized disposable asset copy, include `OUT.EXE`, `TCD.BIN` and
   the selected adapter's town tile bank (`CGATOWN.BIN`, `EGATOWN.BIN`, or
   `T1KTOWN.BIN`), in addition to the normal launcher, GEN and overworld
   assets. Prepare two disposable playable slots: one on a verified town
   coordinate and one on a verified castle coordinate. For each slot, set
   both the record position (`0x34`/`0x36`) and object-zero position
   (`0xb8`/`0xba`) to its entrance coordinate. Record the initial turn
   (`0xac`) and inventory slot and backup filenames and SHA-256 hashes.
2. Continue the town slot and press **E, Q, Down, Q**. Continue the castle
   slot separately and press **E, Q, Left, Q**. In each case **E** should
   draw the fixed interior and spawn at the entry edge. Immediately after
   the first **Q**, before pressing the arrow, check that the port refuses
   the save without leaving and that slot and backup hashes and filenames
   are unchanged (no backup created if absent). The arrow should return to
   the overworld. The final **Q** should write the **pre-command** turn
   (initial **+3**, not +4), leaving both coordinate pairs unchanged. Only
   the selected slot, its `.json` sidecar and their `.bak` files should change; the backup must match
   the original slot bytes.
3. Check re-entry in a separate run on fresh disposable copies: **E, Down, E**
   for the town and **E, Left, E** for the castle. Expect the initial spawn,
   layout, and NPC placement again. Close without Q and verify that the
   save and backup inventory is unchanged.
4. If making an authorized DOS comparison, use a separate disposable DOS
   copy and compare only the immediate overlay after **E**, before any
   further command or idle pass. Do not compare later actor positions or
   routes: DOS NPC turns are not implemented in the port.

### Windows smoke: seeded dungeon save gate

1. Prepare a disposable playable slot with record seed `0` (`0x32`), turn `100`
   (`0xac`), and dungeon #49 at `(48,11)`. Set both the record position
   (`0x34`/`0x36`) and object-zero position (`0xb8`/`0xba`) to `(48,11)`.
   Inventory save filenames and SHA-256 hashes, including any `.bak` files.
2. Continue the slot and press **E**: expect floor 1, facing south. Press **Q**
   while inside: expect an outdoors-only refusal and no exit. Before any
   outdoor save, repeat the inventory and compare it with step 1. No slot or
   backup filename should be added, removed, or renamed, and all hashes must
   match. Close without saving.
3. Reopen the unchanged slot and press **E**, **K**, **Q** (no other
   commands). K must return to the overworld; Q must write turn **102** and
   leave both the record and object-zero positions at **(48,11)**. Check that
   only the active slot, its `.json` sidecar and their `.bak` files changed and the backup matches the
   pre-run slot bytes.
4. On a fresh copy of the starting record, try **E**, **Left**, **K**: east
   facing must refuse the climb. **Right**, **K** should then exit facing
   south. Close without Q; save and backup inventories must still match.

### Windows smoke: OUT save and reload

1. Create and Continue slot 1 in the disposable directory. Before any arrow,
   record `turns`, `x`, `y`, and the slot hash from the repository root:

   ```powershell
   $slot = Join-Path $saves 'PLAYER1.U1'
   dotnet run tools/U1Save.cs -- show $slot
   $priorHash = (Get-FileHash -LiteralPath $slot -Algorithm SHA256).Hash
   ```

2. Move one clear arrow step. Check that the view recenters and the slot hash
   is unchanged before `Q`. Press `Q` once; OUT should remain active and show
   success. Run `U1Save show` again: the saved X/Y should reflect the move and
   `turns` should be the initial value **+1, not +2**. Verify the backup hash:

   ```powershell
   dotnet run tools/U1Save.cs -- show $slot
   (Get-FileHash -LiteralPath "$slot.bak" -Algorithm SHA256).Hash -eq $priorHash
   ```

3. Record the new slot hash and press `Q` again without moving. Expect the
   same X/Y, one more saved turn, and a `.bak` matching the hash just before
   this Q. Neither save should affect other slots, assets or `inuse.u1`.
4. Inventory the save and asset files after the second Q. Close the window,
   start a fresh process with the same arguments, and Continue slot 1. Check
   that OUT reopens at the saved position. Close again without Q and compare
   names and hashes with the post-Q inventory; nothing should change.

For each check, retain locally: **revision/build, adapter, setup and exact key
sequence, expected vs. observed state, evidence link/address, and
pass/fail/blocked/pending**. For a read-only check record whether the inventories
matched. Report only a sanitized summary: do not commit or upload game files,
saves, exports or raw captures. Dispose of the scratch copy when finished.
