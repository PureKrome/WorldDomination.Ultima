# Playing the Ultima I port

How to run, play and save the Ultima I port. For the project overview, see the [README](../README.md).

## Run the port

The solution lives at [WorldDomination.Ultima.slnx](../WorldDomination.Ultima.slnx) in the repository root.
The Windows build covers the [DOS launcher (ULTIMA.EXE)](exe/ULTIMA.EXE.md):
the loading screen, Origin logo dissolve, two attract-mode text screens,
animated castle, and title with credits. Press a key during the intro to go to
the title at the next original keyboard poll. After the credits, the
[GEN main menu](exe/GEN.EXE.md) opens in the same window. Press **B** for
Continue, **1–4** to choose an occupied slot, or **Esc** to return to the menu.
A missing slot stays blank; a malformed or unreadable save counts as occupied
but cannot be continued.

Outdoors, use the **arrow keys** to move and **Space** to pass. Waiting for
1,500 empty input polls also passes a turn. Press **A** then an arrow to attack
with the readied weapon, or use **8/2/6/4** for North/South/East/West directly.
Press **Q** outdoors to save to the selected slot and keep playing. During the
attack direction prompt, **Q** cancels the attack and does **not** save.
A DOS-unknown printable key such as **?** spends a turn. Use **B** while standing
on a parked vehicle to board it, or **X** to disembark ordinary transport where
terrain permits. Boarding a time machine without all four gems leaves you
aboard: press a key to dismiss the warning and finish the turn, then use **X**
to get out where terrain permits. Boarding a shuttle, or a time machine with
all four gems, suspends OUT at an in-memory handoff before the turn ends.
Neither handoff writes a save or starts a DOS process. The time machine starts the in-process
[finale](exe/MONDAIN.EXE.md#winforms-key-mappings). Defeat returns to OUT;
victory leaves the ending on screen. Save outdoors with **Q** before boarding
either vehicle to keep your progress.

Shuttle flight requires a supported **SPACE.EXE** and both sprite banks for
your adapter in the local game directory: **CGASPACE.BIN** and **CGAFIGHT.BIN**
(CGA), **EGASPACE.BIN** and **EGAFIGHT.BIN** (EGA), or **T1KSPACE.BIN** and
**T1KFIGHT.BIN** (Tandy). In map view, **Left/Right** turn without changing your drift, **Up** thrusts,
**Down** applies reverse thrust, and **Space** passes. Steer into Earth to land
the shuttle and return to OUT; **Esc** does not land. After successful docking
service, choose an occupied berth with **1–4** only if prompted, then press
**Down** to back out. If no other ship is parked there, press **Down** directly.
Use **V** to switch to the cockpit, the **arrows** to aim, **1–8** for speed,
**F** to fire, and **Space** to recenter. Press **I** to scan in either view and
**Enter** to dismiss the scan without issuing a flight command.

Press **H** in the cockpit with at least 100 fuel to hyperjump. The jump spends
100 fuel on completion and follows your drift, not the crosshair. If at rest,
it follows the ship's heading. Jumping past an edge wraps the sector grid.
While enemies remain in the current sector, **V** cannot switch back to map view.
See [provisional sector travel](exe/SPACE.EXE.md#provisional-sector-travel-16)
for the evidence and pending runtime checks.

Press **R**, then **W** (weapon), **A** (armour), or **S** (spell), and choose an
owned item by its letter. Press **Z** to inspect your statistics, inventory
and readied items; advance or close with **Space** or **Enter**.

At a town or castle entrance, press **E** to enter. Use the **arrow keys** to
walk around the fixed map; step off its edge to return to the same overworld
coordinate. **Q** takes a turn indoors but does not save. Castle actors take
turns; town NPCs block movement but do not take turns. At a town counter, press **T**, then
**B** to buy or **S** to sell where supported. Shops offer food, armour,
weapons, spells, and transport (horse, cart, raft, frigate, aircar or shuttle
as stock allows). Enter food lots in tens and press **Enter**; for other
purchases pick the listed letter. Press a key to dismiss a shop acknowledgement.
Taverns, firing, and casting outside dungeons are not implemented. See the
[shop and transport notes](exe/OUT.EXE.md#town-supplies-ready-and-transport--provisional-11).

Press **E** on a landmark and acknowledge it with a key. In a castle, stand on
the tile in front of the throne and press **T**, then **S** to ask for a quest or
**P** to offer pence. Accept the quest message with **Space** or **Enter**. Return
to the same throne and press **T** to report a completed quest, then acknowledge
the reward with **Space** or **Enter**. Use **G** at a storeroom counter if the
king has granted an allowance. To get the jail key, attack the jester with **A**
then a direction. Stand directly south of a cell door and press **U**. The key may
fit the empty cell. Escape by stepping off the castle map while the princess is
adjacent. See the [provisional campaign notes](exe/OUT.EXE.md#provisional-campaign-port-14)
for the rescue and time-machine prerequisites.

On a dungeon entrance, press **E** to enter. Up steps forward, Left/Right turn,
Down turns around, **I** searches ahead, and Space passes. Face north or south
on a ladder and press **K** to climb; the first floor's up ladder returns to
the overworld. **A**, **2**, **4**, **6**, or **8** attacks in the direction
you're facing without a direction prompt. **O** opens a coffin underfoot,
**U** unlocks a chest underfoot, and **C** casts the readied spell. To ready a
spell, press **R**, **S**, then the spell's letter. **Q** does not save
underground. See the [provisional dungeon combat notes](exe/OUT-dungeons.md#provisional-combat-port-13)
for behavior and verification limits.
To reload, restart the port and select the slot again through GEN Continue.
Closing the window does not save. Press **A** to generate a character, or **Enter** on an empty
Continue roster. GEN uses the first free slot, or asks which slot to replace
and requires confirmation if all four are occupied. Saving returns to GEN;
use Continue to play the new character.

```powershell
dotnet run --project .\src\WorldDomination.Ultima.One\Application
dotnet run --project .\src\WorldDomination.Ultima.One\Application -- --game-dir 'D:\SteamLibrary\steamapps\common\Ultima I' --video cga
dotnet run --project .\src\WorldDomination.Ultima.One\Application -- --save-dir 'D:\Ultima Saves'
dotnet test
```

EGA is the default. Use `--video cga|ega|tandy` to choose the graphics mode, or
pass the original `C` argument to force CGA. At startup the app checks that the
five original EXEs are in `--game-dir`, as proof of purchase, but never reads them:
their text, tables, artwork and palettes are ported into the source
([U1-16](decisions/epics.md#rules-for-every-epic)). It reads the data files from the
same directory: `CASTLE.4` for CGA or `CASTLE.16` for EGA/Tandy, and the `.BIN` map, layout, tile,
sprite and picture files ([game files](game-files.md)). The app does not execute DOS code or write to the install. The active save directory is not shown in the window (only `--check` reports it)
and it defaults to `Saved Games\World-Domination\Ultima1` in your user folder (usually `%USERPROFILE%\Saved Games`).
Use `--save-dir` to override it. To import a DOS character, manually copy its
save to a free slot (`PLAYER1.U1` through `PLAYER4.U1`) in that directory.
Use a writable local directory outside the game install, without symlink or
junction traversal. There is no fallback to another directory.
Successful replacement or OUT save keeps the previous slot as one `.bak`. If the final
rename fails after publishing the backup, the active slot remains intact but
its `.bak` may already have been refreshed. See [U1-07](decisions/u1.md#u1-07-m1-save-storage).

To download or publish the game and the launcher, see the [README](../README.md#download).
