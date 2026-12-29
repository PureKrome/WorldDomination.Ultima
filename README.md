<h1 align="center">
  ✦ ORIGIN SYSTEMS ✦
</h1>
<p align="center"><em>We create worlds</em></p>

<p align="center"><img src="assets/branding/banner.png" alt="WorldDomination.Ultima" width="640"></p>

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
| Ultima I: The First Age of Darkness | Playable, in progress |
| Ultima I Multiplayer | Planned |
| Ultima II: The Revenge of the Enchantress | Playable from source, in progress |
| Ultima III: Exodus | Planned |
| Ultima IV: Quest of the Avatar | Planned |

## Screenshots

<p align="center">
  <img src="media/launcher.png" alt="The WorldDomination.Ultima launcher" width="640"><br>
  <em>The launcher</em>
</p>

<p align="center">
  <img src="media/ultima1.gif" alt="Ultima I booting in the .NET port: the Origin logo, the intro text and the castle with its pennants flying" width="640"><br>
  <em>Ultima I booting in the .NET port</em>
</p>

<p align="center">
  <img src="media/ultima1-gameplay.webp" alt="Ultima I gameplay in the .NET port: creating a character, a castle, the overworld, the inventory and a dungeon fight" width="640"><br>
  <em>Ultima I gameplay: character creation, a castle, the overworld and a dungeon</em>
</p>

## You need the original games

This repository contains **no original game files**. You must buy your own copy of each game (for
example from Steam or GOG) and install it on the same machine. The ports check for the original
install and read its data files from there, but never change it.

## Project structure

| Part | What it does |
|---|---|
| **Launcher** ([src/WorldDomination.Ultima.Launcher](src/WorldDomination.Ultima.Launcher/)) | An Avalonia app that finds your installed games, shows which can start, and launches them |
| **Ultima I** ([src/WorldDomination.Ultima.One](src/WorldDomination.Ultima.One/)) | The Ultima I port: a platform-neutral `Domain` with the game rules, an `Application` host for display, input and timing, and `DomainTests` |
| **Ultima II** ([src/WorldDomination.Ultima.Two](src/WorldDomination.Ultima.Two/)) | The Ultima II port: the same `Domain`, `Presentation` and `Application` split, with its tests. [Host notes](docs/u2-host.md) |
| **Docs** ([docs/](docs/)) | Reverse-engineering notes, file formats, decisions and the roadmap |
| **Tools** ([tools/](tools/README.md)) | Small C# utilities for inspecting the original EXEs, assets and save files |

## Download

Get the games from **[GitHub Releases](https://github.com/PureKrome/WorldDomination.Ultima/releases/latest)**.
Each release has these downloads:

| Download | Contents |
|---|---|
| `ultima-launcher-win-x64.zip` | The launcher, for Windows |
| `ultima-launcher-linux-x64.zip` | The launcher, for Linux |
| `ultima-launcher-osx-arm64.zip` / `ultima-launcher-osx-x64.zip` | The launcher, for macOS (Apple silicon / Intel) |
| `ultima-one-win-x64.zip` | Ultima I, for Windows |
| `ultima-one-linux-x64.zip` | Ultima I, for Linux |
| `ultima-one-osx-arm64.zip` / `ultima-one-osx-x64.zip` | Ultima I, for macOS (Apple silicon / Intel) |
| `ultima-two-win-x64.zip` | Ultima II, for Windows |
| `ultima-two-linux-x64.zip` | Ultima II, for Linux |
| `ultima-two-osx-arm64.zip` / `ultima-two-osx-x64.zip` | Ultima II, for macOS (Apple silicon / Intel) |

Each zip holds one self-contained executable and nothing else (the licence files are inside it); no .NET install is needed. Unzip
the launcher and the game into the **same folder** so the launcher finds the game (or pick the game's exe in the
launcher's settings). The builds are not code-signed, so Windows SmartScreen and macOS Gatekeeper may warn, and Windows 11 Smart App
Control may block them.

Builds between releases are available as artifacts of the
[Release workflow](https://github.com/PureKrome/WorldDomination.Ultima/actions/workflows/release.yml) runs
(signed-in GitHub users only). Those lose the execute bit, so on Linux and macOS run
`chmod +x` on the launcher and the game (`WorldDomination.Ultima.Launcher.Application`, `WorldDomination.Ultima.One.Application`, `WorldDomination.Ultima.Two.Application`) after unzipping.

**Linux requirements.** glibc, an X11 or Wayland session and OpenGL drivers. **The launcher also needs `libICE` and `libSM`.** A desktop Linux has them; a minimal install or WSL does not, and the launcher then stops at start-up with `Unable to load shared library 'libICE.so.6'`. On Debian and Ubuntu install them with `sudo apt install libice6 libsm6`. The two games do not need them. No ICU package is needed: all three programs run with invariant globalization. On WSL the games may print `pw.conf` or `ALSOFT` messages about PipeWire; they come from the audio library and do not stop the game.

## Getting started

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download). From the repository root:

```powershell
dotnet build
dotnet test
dotnet run --project .\src\WorldDomination.Ultima.Launcher\Application
```

To run and play Ultima I, see [Playing the Ultima I port](docs/playing-ultima-1.md). To run Ultima II from source, see [Running it](docs/u2-host.md#running-it); for its single-file exe, see [Published exe](docs/u2-host.md#published-exe-259).

### Publish your own builds

These scripts (PowerShell 7) build the same single-file executables as the Release workflow:

```powershell
# Ultima I: -Runtime win-x64, linux-x64, osx-arm64 or osx-x64
.\scripts\publish_game.ps1 -Runtime win-x64 -OutputDirectory .\work\publish

# Ultima II: the same runtimes (docs/u2-host.md)
.\scripts\publish_game.ps1 -Game Two -Runtime win-x64 -OutputDirectory .\work\ultima-two

# The launcher (the same four runtimes)
.\scripts\publish_launcher.ps1 -Runtime win-x64 -OutputDirectory .\work\launcher
```

Each output folder must be new or a previous publish. Copy the launcher's exe next to the game's to run them together.

## Learn more

- [Roadmap](docs/roadmap.md): what's done and what's next
- [Program flow](docs/program-flow.md): how the original EXEs fit together
- [Reading decompiled code](docs/reading-decompiled-code.md): a guide for C# developers
- [Decision register](docs/decisions.md): why things are the way they are
- [Contributor guide](AGENTS.md): coding standards and workflow

## Licence

The ports, tools and documentation are licensed under the [GNU General Public License v3.0](LICENSE).

*Ultima* is a trademark of Electronic Arts Inc. *Ultima I–IV* are © Origin Systems, Inc. and
© Electronic Arts Inc. This project is a fan tribute and is not affiliated with or endorsed by
Electronic Arts or Origin Systems. See [NOTICE](NOTICE) for details.
