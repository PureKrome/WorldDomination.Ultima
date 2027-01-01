<h1 align="center">
  ✦ ORIGIN SYSTEMS ✦
</h1>
<p align="center"><em>We create worlds</em></p>

<p align="center"><img src="media/banner.png" alt="WorldDomination.Ultima" width="640"></p>

<p align="center">
  Faithful .NET ports of the classic <strong>Ultima I–IV</strong> games, written in modern C#.
</p>

---

## What is this?

WorldDomination.Ultima brings the early Ultima games to .NET. Each original DOS executable is
reverse-engineered, documented address by address, and ported to C# so the game plays just as it did
in the 1980s, with no emulator involved.

Why .NET? In my opinion, C# is one of the best programming languages around: expressive,
safe, fast and cross-platform. Modern .NET runs efficiently on Windows, Linux and macOS, which makes
it a great home for games that deserve to outlive the hardware they were written for.

| Game | Status |
|---|---|
| Ultima I: The First Age of Darkness | Released in [v1.0.0](https://github.com/PureKrome/WorldDomination.Ultima/releases/tag/v1.0.0) |
| Ultima I Multiplayer | Released, play online at [ultima-1-mp.world-domination.com.au](https://ultima-1-mp.world-domination.com.au/) (closed source repository) |
| Ultima II: The Revenge of the Enchantress | Released in [v1.0.0](https://github.com/PureKrome/WorldDomination.Ultima/releases/tag/v1.0.0) |
| Ultima III: Exodus | Not yet started |
| Ultima IV: Quest of the Avatar | Not yet started |

### You need the original games

This repository contains **no original game files**. You must buy your own copy of each game (for
example from Steam or GOG) and install it on the same machine. The ports check for the original
install and read its data files from there, but never change it.

## Download

The current release is **[v1.0.0](https://github.com/PureKrome/WorldDomination.Ultima/releases/tag/v1.0.0)**. Get the launcher and the games for Windows, Linux and macOS from it, or
from [GitHub Releases](https://github.com/PureKrome/WorldDomination.Ultima/releases) for every release. There is one zip per
platform (Windows x64, Linux x64, macOS arm64 for Apple silicon and macOS x64 for Intel Macs). Each holds the launcher,
Ultima I and Ultima II side by side, each a self-contained executable; no .NET install is needed. Unzip it and start the
launcher.

The builds are not code-signed, so Windows SmartScreen and macOS Gatekeeper may warn, and Windows 11 Smart App Control
may block them. On Linux the launcher also needs `libICE` and `libSM` (`sudo apt install libice6 libsm6` on Debian and
Ubuntu); a desktop Linux already has them.

## Screenshots

<p align="center">
  <img src="media/launcher-ultima1-ultima2-tour.webp" alt="A tour of the ports: the launcher's options and Ultima II character editor, a fight on the Ultima I overworld, then Ultima II gameplay" width="640"><br>
  <em>A tour: the launcher, Ultima I and Ultima II</em>
</p>

<p align="center">
  <img src="media/ultima1.gif" alt="Ultima I booting in the .NET port: the Origin logo, the intro text and the castle with its pennants flying" width="640"><br>
  <em>Ultima I booting in the .NET port</em>
</p>

<p align="center">
  <img src="media/ultima1-gameplay.webp" alt="Ultima I gameplay in the .NET port: creating a character, a castle, the overworld, the inventory and a dungeon fight" width="640"><br>
  <em>Ultima I gameplay: character creation, a castle, the overworld and a dungeon</em>
</p>

## Project structure

| Part | What it does |
|---|---|
| **Launcher** ([src/WorldDomination.Ultima.Launcher](src/WorldDomination.Ultima.Launcher/)) | An Avalonia app that finds your installed games, shows which can start, and launches them |
| **Ultima I** ([src/WorldDomination.Ultima.One](src/WorldDomination.Ultima.One/)) | The Ultima I port |
| **Ultima II** ([src/WorldDomination.Ultima.Two](src/WorldDomination.Ultima.Two/)) | The Ultima II port |
| **Shared** ([src/WorldDomination.Ultima.Shared](src/WorldDomination.Ultima.Shared/)) | Drawing code that more than one game uses |
| **Docs** ([docs/](docs/)) | Shared rules, decisions and the roadmap summary; each game's reverse-engineering notes, file formats, decisions and roadmap in its own folder ([Ultima I](docs/ultima1/README.md), [Ultima II](docs/ultima2/README.md)) |
| **Scripts** ([scripts/](scripts/)) | PowerShell scripts to publish the games and the launcher, and to make the branding art |
| **Tools** ([tools/](tools/README.md)) | Small utilities for inspecting the original EXEs, assets and save files |
| **Docker** ([docker/ghidra](docker/ghidra/)) | A container for running Ghidra on the original EXEs |

Each game splits into a platform-neutral `Domain` with the game rules, a portable `Presentation` layer for the frames,
input and game clocks, an `Application` host that owns the window, and tests for the `Domain` and `Presentation`. The
launcher has an `Application` and a `Domain` with its tests. See the
[coding standards](docs/coding-standards.md#2-folder-structure) for the full layout.

## Getting started

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download) and PowerShell 7.

### Run the code locally

From the repository root:

```powershell
dotnet build
dotnet test

# The launcher
dotnet run --project .\src\WorldDomination.Ultima.Launcher\Application

# A game directly, pointing at your installed copy
dotnet run --project .\src\WorldDomination.Ultima.One\Application -- --game-dir 'C:\Program Files (x86)\Steam\steamapps\common\Ultima I'
dotnet run --project .\src\WorldDomination.Ultima.Two\Application -- --game-dir 'C:\Program Files (x86)\Steam\steamapps\common\Ultima II'
```

### Publish single-file executables

These scripts build the same self-contained, single-file executables as the releases. `-Runtime` is `win-x64`,
`linux-x64`, `osx-arm64` or `osx-x64`:

```powershell
.\scripts\publish_launcher.ps1 -Runtime win-x64 -OutputDirectory .\work\publish
.\scripts\publish_game.ps1 -Game One -Runtime win-x64 -OutputDirectory .\work\publish-one
.\scripts\publish_game.ps1 -Game Two -Runtime win-x64 -OutputDirectory .\work\publish-two
```

Each output folder must be new or hold a previous publish of the same program. To play through the launcher, copy the
game exes next to the launcher exe.

## Learn more

- [Roadmap](docs/roadmap.md): what's done and what's next
- Game docs: [Ultima I](docs/ultima1/README.md), [Ultima II](docs/ultima2/README.md), [Ultima III](docs/ultima3/README.md) and [Ultima IV](docs/ultima4/README.md)
- [Program flow](docs/ultima1/program-flow.md): how the original EXEs fit together
- [Reading decompiled code](docs/reading-decompiled-code.md): a guide for C# developers
- [Decision register](docs/decisions.md): why things are the way they are
- [Contributor guide](AGENTS.md): coding standards and workflow

## Licence

The ports, tools and documentation are licensed under the [GNU General Public License v3.0](LICENSE).

*Ultima* is a trademark of Electronic Arts Inc. *Ultima I–IV* are © Origin Systems, Inc. and
© Electronic Arts Inc. This project is a fan tribute and is not affiliated with or endorsed by
Electronic Arts or Origin Systems. See [NOTICE](NOTICE) for details.
