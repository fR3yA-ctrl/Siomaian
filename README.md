# Siomaian

A cozy 2D pixel-art game about running a siomai stall in front of a college.
Prep the stall, open it, serve customers and get to know your regulars.
Survive one school week (Monday to Friday) by keeping your reputation above 0
and paying the rent on Friday.

CIS 2103 Object-Oriented Programming, final project.

> **Status:** development environment ready. Gameplay is implemented after the design check.

## Team

| Member | Role |
|---|---|
| TODO | |

## Built with

| Tool | Version | Purpose |
|---|---|---|
| C# | 14 | Programming language |
| .NET SDK | 10.0 | Compiles and runs the C# code |
| Godot Engine (.NET build) | 4.7.2 | Game engine: window, scenes, sprites, input |
| xUnit | 2.9 | Unit tests for the game logic |

## Requirements to run from source

1. Windows 10/11 (64-bit)
2. [.NET SDK 10.0](https://dotnet.microsoft.com/download)
3. [Godot 4.7.2, **.NET** build](https://godotengine.org/download/windows/). The standard build cannot run C#, and the Steam or Epic versions don't include C#.

## How to run

**From Godot (simplest)**

1. Open Godot, choose **Import**, and select `game/project.godot`.
2. Press **F5**. Godot builds the C# code and starts the game.

**From VS Code (with debugging)**

1. Set a user environment variable `GODOT4` to the full path of the Godot .NET `.exe`, then restart VS Code completely.
2. Open the repository folder in VS Code.
3. Run and Debug (`Ctrl+Shift+D`) → **Play Siomaian** → **F5**. Breakpoints work in both `game/views/` and `src/Siomaian.Core/`.

**Tests**

The logic tests run on GitHub Actions after every push to `main` and on every
pull request (see the **Actions** tab).
On a PC without Smart App Control, they also run locally:

```
dotnet test tests/Siomaian.Core.Tests
```

## Project structure

```
Siomaian/
├── game/                    Godot project: scenes, view scripts, assets
│   ├── scenes/              .tscn scene files
│   ├── views/               C# scripts attached to scenes (display only, no game rules)
│   └── assets/              exported sprites, fonts, audio
├── src/Siomaian.Core/       Plain C# game logic, no Godot reference
├── tests/                   xUnit tests for Siomaian.Core
├── art-source/              editable art files (.aseprite, .pxo)
└── docs/                    design and project documentation
```

**Architecture rule:** all game rules live in `Siomaian.Core`, which does not
reference Godot. The `game/views` scripts only show things on screen and pass
player input to the logic. The display layer *asks*, the logic layer
*decides*, and the display layer *shows* the result.

`Siomaian.Core` is built and tested as its own project, without Godot. The
game compiles Core's source files into its own assembly (see
`game/Siomaian.csproj`) instead of shipping a separate DLL, because Windows
Smart App Control blocks separate unsigned DLLs in the exported game.

## Exporting a playable build

1. Install the Godot 4.7.2 **.NET** export templates (Editor → Manage Export Templates).
2. Project → Export → **Windows Desktop** → Export Project. The build goes to `builds/windows/`, which is not committed.
3. Share builds through GitHub Releases, not commits.

## Documentation

| Document | Purpose |
|---|---|
| [docs/pitch.md](docs/pitch.md) | Approved pitch and any later scope changes |
| [docs/class-diagram.md](docs/class-diagram.md) | Class diagram (design check, then final version) |
| [docs/oop-map.md](docs/oop-map.md) | Where each OOP concept appears in the code |
| [docs/progress-log.md](docs/progress-log.md) | Check-ins and instructor feedback |
| [docs/testing-notes.md](docs/testing-notes.md) | Tests, play tests and known bugs |
| [docs/art-workflow.md](docs/art-workflow.md) | How pixel art gets into the game |
| [docs/ai-usage.md](docs/ai-usage.md) | AI usage disclosure |

## Working on the project

**Branches**

| Branch | Holds | Who updates it |
|---|---|---|
| `main` | Only versions shown at a check-in. Must always open and run. | Merged from `staging` before a check-in, then tagged |
| `staging` | Finished work the team has agreed on, waiting for the next check-in | Merged from work branches through pull requests |
| `feature/…`, `fix/…`, `docs/…` | One task in progress (`feature/prep-phase`, `fix/steamer-timer`, `docs/class-diagram`) | The person doing that task |

**Day-to-day steps**

1. Update `staging` and start a branch from it:
   ```
   git switch staging
   git pull
   git switch -c feature/prep-phase
   ```
2. Commit as you go, then push the branch: `git push -u origin feature/prep-phase`.
3. On GitHub, open a pull request **into `staging`** (not `main`). The tests run on it automatically.
4. The other member reviews it. Merge once the tests pass and you both agree, then delete the branch.

**Before a check-in**

1. Check that `staging` opens and runs in Godot.
2. Open a pull request from `staging` into `main` and merge it.
3. Tag that commit on `main`: `git tag design-check` then `git push origin design-check`.

**Rules**

- Nobody pushes directly to `main` or `staging`; everything goes through a pull request. GitHub doesn't enforce this on a free private repository, so it is a team agreement.
- Commit messages start with a type: `feat:`, `fix:`, `docs:`, `test:`, `chore:`.
- Check-in tags: `design-check`, `progress-1`, `progress-2`, `final`.
- Never commit `.godot/`, `bin/`, `obj/`, exported builds or save files (see `.gitignore`).

## Libraries and third-party assets

Every library, font, sound or image not made by the team is listed here
with its license.

| Name | Used for | License |
|---|---|---|
| Godot Engine 4.7.2 | Game engine | MIT |
| xUnit 2.9 and xunit.runner.visualstudio | Unit tests (test project only, not shipped in the game) | Apache-2.0 |
| Microsoft.NET.Test.Sdk | Runs the unit tests (test project only) | MIT |

## AI usage

See [docs/ai-usage.md](docs/ai-usage.md).
