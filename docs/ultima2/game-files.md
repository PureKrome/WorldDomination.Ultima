# Ultima II game files

The original files of the player's Ultima II install, and the port's own files beside them (U2-B). Every game: [game-files.md](../game-files.md).

`WorldDomination.Ultima.Two.Application` opens the game window ([u2-host.md](host.md)) and offers `--check`, `--game-dir` and `--save-dir`. Evidence for
every name and size below is in [exe/ULTIMAII.EXE.md](exe/ULTIMAII.EXE.md#files-dos-fcb-calls).

- **Game folder:** the player's Ultima II install, default `<ProgramFilesX86>\Steam\steamapps\common\Ultima II` (Linux and macOS as for [Ultima I](../ultima1/game-files.md#game-settings-settingsjson)). It is never written to.
- **Proof of purchase:** `ULTIMAII.EXE` must exist (presence only).
- **Checked files** (too short when under the byte count the game reads; the shipped extra tail is accepted): `PICDRA`, `PICOUT`, `PICTWN`, `PICDNG`, `PICSPA`, `PICMIN` (0x4000 each),
  `PLAYER` (0x100; 0x180 on disk) and `MONSTERS` (0x800).
- **Not checked by `--check`:** the `MAPX##`, `MAPG##`, `MONX##`, `MONG##`, `TLKX##` and `TLKG##` families. The EXE builds those names from digits at run time (the pattern is in
  [formats.md](formats.md#map-files-mapx-monx-tlkx-and-the-g-planet-family)) and the game loads them as needed, but the evidence does not list which names must exist, so no list is guessed.
- **`--check`** prints the same JSON shape as [Ultima I](../ultima1/game-files.md#check-mode---check) with `"game": "ultima2"` (exit 0 ready, 1 not ready, 2 bad arguments).
- **Settings:** `<root>/world-domination.ultima/ultima2/settings.json` with `gameDirectory` and `video` (only `cga` is accepted, [U2-P1](decisions.md)), the fix switches and optional extras, and the window and display choices `windowSize`, `fullscreen`, `scaling` and `aspect` (see [u2-host.md](host.md#window-and-display-u2-h6-292)).
- **Saves:** the Windows `Saved Games` known folder under `World-Domination\Ultima2` (elsewhere the per-user local data folder under `WorldDomination.Ultima/Two/Saves`; `SaveLocation`, [U1-20](../decisions/epics.md#rules-for-every-epic); the sidecar `PLAYER.json` beside `PLAYER`, [formats.md](formats.md#sidecar-playerjson-port-only); U2-02). The record is one `PLAYER`: the first 0x100 bytes are read and written whole, and the 0x80-byte file tail is left untouched. The previous version is `PLAYER.bak`, and every saved file is replaced through a temporary file ([U2-G11](decisions.md), proposed).
- **Running on Linux and macOS:** published and run as for [Ultima I](../ultima1/game-files.md#running-the-published-game-on-linux-and-macos).
