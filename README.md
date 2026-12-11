
# Siomaian

Siomaian is a cozy 2D pixel-art game about running a
Filipino siomai stall in front of a college.

Prepare ingredients, serve customers, manage supplies,
and build friendships with regulars. Keep the business
running from Monday to Friday while maintaining your
reputation and earning enough to pay the ₱1,000 rent.

Developed as a final project for
**CIS 2103: Object-Oriented Programming**.

## Features

- Interactive ingredient preparation and timed cooking.
- Serving tray and ingredient inventory management.
- Click-based and drag-and-drop order assembly.
- Three customer types with different orders and patience.
- Three recurring regulars with friendship progression.
- Customer reactions, payments, tips and reputation.
- Supplier shop and resource management.
- Five-day progression with increasing customer frequency.
- Daily summaries and weekly performance statistics.
- Victory and defeat conditions.
- Automatic JSON saving and loading.
- Main menu, tutorial and pause system.

## Development Team

- Freya Louise D. Hermosilla
- Jhonne Reinz Jarito
- Kurt Michael Florentino

BS Computer Science  
University of San Carlos  
CIS 2103: Object-Oriented Programming

## Built With

| Tool | Version | Purpose |
|---|---|---|
| C# | 14 | Object-oriented programming language |
| .NET SDK | 10.0 | C# compilation and runtime |
| Godot Engine (.NET) | 4.7.2 | Game engine, rendering and input |
| xUnit | 2.9 | Automated gameplay logic tests |
| Git and GitHub | | Version control and collaboration |
| GitHub Actions | | Automated testing |

## Requirements

- Windows 10/11 (64-bit)
- [.NET SDK 10.0](https://dotnet.microsoft.com/download)
- [Godot 4.7.2 (.NET build)](https://godotengine.org/download/windows/)

The .NET edition of Godot is required to compile
and run the C# project.

## How to Run

### From Godot

1. Clone or download the repository.
2. Open Godot and select **Import**.
3. Select `game/project.godot`.
4. Press **F5** to build and launch the game.

### From VS Code

1. Set the `GODOT4` environment variable to the full
   path of the Godot .NET executable.
2. Restart VS Code and open the repository folder.
3. Open Run and Debug (`Ctrl+Shift+D`).
4. Select **Play Siomaian** and press **F5**.

## How to Play

### Preparation

Purchase supplies when necessary and complete
the preparation tasks before opening the stall.

- Steam raw siomai.
- Transfer cooked siomai to the serving tray.
- Slice calamansi.
- Refill the soy sauce bottle.
- Open the stall when preparation is complete.

### Service

Take customer orders, assemble the requested
ingredients and serve them before their patience
runs out.

Correct orders earn money and improve reputation.
Mistakes and impatient customers reduce reputation.

### Closing

Review the daily earnings, tips and reputation.
Continue to the next day and purchase additional
supplies as needed.

Progress is automatically saved at the end of each day.

### Objective

Survive until Friday and pay the ₱1,000 rent.
The game ends if the player loses all reputation
after Monday or cannot afford the rent.

Monday serves as a protected introductory day.

## Controls

| Action | Control |
|---|---|
| Steam, transfer cooked siomai or throw away a burnt batch | Click steamer |
| Slice calamansi during Prep | Click calamansi bin |
| Refill soy during Prep | Hold mouse button on soy bottle |
| Take order or select customer | Left-click customer |
| Add ingredient to the selected order | Left-click serving tray, calamansi bin, soy bottle or chili jar |
| Assemble directly onto a boat | Drag ingredient to boat |
| Serve order | Left-click boat |
| Restock during service | Right-click calamansi bin or soy bottle |
| Return one ingredient (condiments first) | Right-click boat |
| Discard plate | Shift + right-click boat |
| Discard the tray's next siomai | Shift + right-click tray |
| Pause or resume (not on the day-end screen) | Escape |
| Return to main menu | Pause menu or day-end screen → **Main Menu** (asks for confirmation) |

## Project Structure

```text
Siomaian/
├── game/
│   ├── scenes/          Godot scenes
│   ├── controllers/     Gameplay coordination
│   ├── views/           Rendering and player interactions
│   └── assets/          Game artwork and resources
├── src/
│   └── Siomaian.Core/   Pure C# gameplay logic
├── tests/
│   └── Siomaian.Core.Tests/
├── art-source/          Editable artwork
└── docs/                Project documentation
```

## Architecture

Siomaian separates its gameplay rules from its
graphical interface.

- **Core:** Customers, orders, preparation, cooking,
  inventory, economy, day progression and persistence.
- **Controller:** Coordinates gameplay systems and updates.
- **Views:** Present game state and translate player
  interactions into core operations.
- **Tests:** Verify gameplay rules independently of Godot.

The core has no dependency on Godot. This allows
gameplay logic to be tested separately from rendering
and player input.

The Godot project compiles the core source files
directly into its game assembly, as configured in
`game/Siomaian.csproj`.

## Object-Oriented Programming

The project demonstrates the five required OOP concepts:

| Concept | Example |
|---|---|
| Classes and Objects | Customer, Stall, Plate and Order |
| Encapsulation | Controlled inventory and wallet operations |
| Inheritance | Specialized customer and preparation classes |
| Polymorphism | Different customer behaviors through a common type |
| Abstraction | Abstract Customer and PrepTask classes |

Composition, collections, exception handling and
JSON persistence are also used throughout the project.

See [OOP Map](docs/oop-map.md) for detailed examples.

## Testing

The core contains automated tests covering:

- Cooking and overcooking.
- Inventory and ingredient conservation.
- Serving tray capacity and transfers.
- Order matching and customer reactions.
- Customer patience and reputation.
- Payments, tips and supplier purchases.
- Day progression and rent.
- Regular customers and friendship.
- Saving, loading and invalid save data.

**Latest verified result: 416 passing tests,
0 failed, 0 skipped.**

Tests run automatically through GitHub Actions on every push
to `main` and on every pull request (see the **Actions** tab). The main development laptop
runs them there, because Windows Smart App Control
blocks locally built test files.

On a PC without Smart App Control, run them locally:

```bash
dotnet test tests/Siomaian.Core.Tests
```

To build the game:

```bash
dotnet build game/Siomaian.sln
```

Automated tests verify the core gameplay rules.
Godot integration and visual behavior are checked
through gameplay testing.

A runtime smoke test of the Godot game (commit `6ea99f3`)
is recorded in [docs/screenshots/runtime](docs/screenshots/runtime/README.md),
with 31 screenshots and a test log. The Friday victory and
defeat screens in it come from staged save files, not from
a full five-day playthrough. See
[Testing Notes](docs/testing-notes.md) for details.

## Saving and Loading

Progress is automatically saved after each day
using a versioned JSON checkpoint.

Save data includes the wallet, raw supplies,
reputation, day progression, weekly statistics
and regular-customer relationships.

The save file is stored in:

`user://siomaian_save.json`

Continue resumes from the next preparation phase.
Starting a new game replaces previous progress
after confirmation.

Progress made during an unfinished day is not saved.

## Exporting a Playable Build

1. Install the matching Godot .NET export templates.
2. Open **Project > Export**.
3. Select the Windows Desktop export preset.
4. Export the game to `builds/windows/`.

The export creates `Siomaian.exe`, `Siomaian.pck` and a
`data_Siomaian_windows_x86_64` folder; keep them together.
The core is compiled into the game's own assembly instead
of a separate DLL, because Windows Smart App Control
blocks separate unsigned DLLs in the exported game.

Export from a clean clone: the preset exports all resources,
so local files that are not committed (such as sprite drafts)
would be packed into the build.

**Smart App Control limitation.** On the development laptop,
which has Windows Smart App Control turned on, the exported
`Siomaian.exe` does not start. It fails with ".NET: Failed to
get GodotPlugins initialization function pointer". Windows'
Code Integrity log shows that Smart App Control blocks the
game's own unsigned `Siomaian.dll`. Every Godot C# game ships
this DLL, and the official export templates are not code-signed.
Debug exports and exports with the DLLs embedded are blocked
the same way.

The standalone export of commit `6c7b26f` was generated
successfully from a clean clone, but it has **not** been
launched successfully on any machine yet, including one
without Smart App Control.

To run the game on a PC with Smart App Control, launch it
through the official, signed Godot runtime instead. This
opens the game window directly, without the editor, and was
verified on the development laptop:

```bat
C:\Tools\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe --path C:\Dev\Siomaian\game
```

Change the two paths to where Godot and the repository are
on your PC. Build the project once first (open it in Godot,
or run `dotnet build game/Siomaian.sln`). Pressing **F5** in
the Godot editor works too.

Exported builds should be distributed through
GitHub Releases rather than committed to the repository.

## Documentation

| Document | Purpose |
|---|---|
| [Pitch](docs/pitch.md) | Original project proposal |
| [Class Diagram](docs/class-diagram.md) | System classes and relationships |
| [OOP Map](docs/oop-map.md) | Object-oriented programming applications |
| [Progress Log](docs/progress-log.md) | Development milestones |
| [Testing Notes](docs/testing-notes.md) | Tests and known limitations |
| [Runtime Screenshots](docs/screenshots/runtime/README.md) | Smoke test screenshots and log |
| [Art Workflow](docs/art-workflow.md) | Visual development process |
| [AI Usage](docs/ai-usage.md) | AI assistance disclosure |

## Development Workflow

- Keep `main` stable and playable.
- Develop features and fixes on separate branches.
- Merge changes into `staging` through pull requests
  before integrating them into `main`.
- Use descriptive commit messages with prefixes such
  as `feat:`, `fix:`, `docs:`, `test:` and `chore:`.
- Do not commit generated build files, local saves
  or Godot cache directories.

### Branches

| Branch | Holds | Who updates it |
|---|---|---|
| `main` | Only versions shown at a check-in. Must always open and run. | Merged from `staging` before a check-in, then tagged |
| `staging` | Finished work the team has agreed on, waiting for the next check-in | Merged from work branches through pull requests |
| `feature/…`, `fix/…`, `docs/…` | One task in progress (for example `feature/service-loop`) | The person doing that task |

### Day-to-day steps

1. Update `staging` and start a branch from it:
   ```
   git switch staging
   git pull
   git switch -c feature/prep-phase
   ```
2. Commit as you go, then push the branch: `git push -u origin feature/prep-phase`.
3. On GitHub, open a pull request **into `staging`** (not `main`). The tests run on it automatically.
4. Another team member reviews it. Merge once the tests pass and the team agrees, then delete the branch.

### Before a check-in

1. Check that `staging` opens and runs in Godot.
2. Open a pull request from `staging` into `main` and merge it.
3. Tag that commit on `main`, for example `git tag final` then `git push origin final`.
   Check-in tags: `design-check`, `progress-1`, `progress-2`, `final`.

Nobody pushes directly to `main` or `staging`; everything goes through a pull
request. GitHub doesn't enforce this on a free private repository, so it is a
team agreement.

## Libraries and Third-Party Assets

| Name | Purpose | License |
|---|---|---|
| Godot Engine | Game engine | MIT |
| xUnit and xunit.runner.visualstudio | Unit testing | Apache-2.0 |
| Microsoft.NET.Test.Sdk | Test execution | MIT |

Additional third-party assets must be credited
with their respective sources and licenses.

## Known Limitations

- Progress is saved between days, not during active service.
- Customer artwork and animations are limited.
- The game currently covers one school week.
- Burnt batches must be discarded before cooking again.
- Gameplay balancing may require further refinement.

## AI Usage

AI tools were used for technical guidance,
implementation assistance, debugging, testing
and documentation.

See [AI Usage Disclosure](docs/ai-usage.md)
for the development log.
