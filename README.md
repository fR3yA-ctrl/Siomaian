# Siomaian

[![Tests](https://github.com/fR3yA-ctrl/Siomaian/actions/workflows/tests.yml/badge.svg)](https://github.com/fR3yA-ctrl/Siomaian/actions/workflows/tests.yml)

Siomaian is a cozy 2D pixel-art game about running a Filipino siomai stall in
front of a college. Prepare the stall, serve customers before they lose
patience, restock your supplies and befriend three regulars. Keep your
reputation up from Monday to Friday and earn enough to pay the ₱1,000 rent.

Final project for **CIS 2103: Object-Oriented Programming**, University of San
Carlos.

| ![Main menu](docs/screenshots/runtime/01_main_menu.png) | ![Preparing the stall](docs/screenshots/runtime/05_prep_phase_empty_stations.png) |
|---|---|
| Main menu | Monday's preparation |
| ![Serving an order](docs/screenshots/runtime/19_plate_assembled.png) | ![End-of-day summary](docs/screenshots/runtime/23_daily_summary_monday.png) |
| A plate built to match the order | End-of-day summary and autosave |

## Contents

- [How to play](#how-to-play)
- [Requirements](#requirements)
- [Running the game](#running-the-game)
- [Controls](#controls)
- [Building and testing](#building-and-testing)
- [Project structure](#project-structure)
- [Architecture and OOP](#architecture-and-oop)
- [Saving](#saving)
- [Known limitations](#known-limitations)
- [Troubleshooting](#troubleshooting)
- [Documentation](#documentation)
- [Team, credits and AI usage](#team-credits-and-ai-usage)
- [Development workflow](#development-workflow)

## How to play

**Goal:** survive one school week. You win if you still have reputation on
Friday evening and can pay the ₱1,000 rent. You lose if your reputation drops
to 0, or if you can't pay the rent. Monday is a tutorial day that can't be lost.

Each day has three phases:

1. **Prep.** Buy supplies from the supplier if you need them. Then steam the
   siomai (8 at a time, cooked after 8 s and burnt after 45 s) and move them to
   the 16-piece serving tray, slice calamansi and refill the soy sauce. The
   stall opens only when every station is ready.
2. **Service (3 minutes).** Up to three customers stand at the counter. Click a
   customer to take their order, build it in their paper boat from the tray and
   the condiment stations, then click the boat to serve it. A correct,
   well-cooked plate earns money and reputation, plus a ₱5 tip when served
   quickly. Wrong or badly cooked plates and customers who wait too long cost
   reputation. Customers come more often as the week goes on.
3. **Close.** A summary shows the day's sales, tips, reputation and stock, and
   the game saves automatically. Continue to the next day.

Three customer types (students, *manongs* and rushed workers) order
differently and have different patience. Three regulars visit every day;
serving them well raises their friendship and unlocks new dialogue.

## Requirements

| Software | Version | Notes |
|---|---|---|
| Windows | 10 or 11, 64-bit | Developed and tested on Windows 11. |
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | 10.0 | The SDK, not only the runtime. Tested with 10.0.400. |
| [Godot Engine, **.NET** edition](https://godotengine.org/download/archive/) | 4.7.2 stable | Choose the **.NET** download. The standard Godot download can't run C# projects. |
| [Git](https://git-scm.com/downloads) | any | Optional: you can download the code as a ZIP instead. |

The Godot .NET download is a ZIP file. Extract **all** of it, and keep the
`GodotSharp` folder next to the `.exe` files. Godot doesn't need installing.

To check the .NET SDK, run `dotnet --version` in a terminal. It should print a
version that starts with `10.`

## Running the game

### 1. Get the code

```bash
git clone https://github.com/fR3yA-ctrl/Siomaian.git
```

Or, on GitHub, click **Code → Download ZIP** and extract it.

### 2a. Run it from the Godot editor (recommended)

1. Start `Godot_v4.7.2-stable_mono_win64.exe`.
2. In the Project Manager, click **Import** and select
   `Siomaian/game/project.godot`, then open the project. The first time, Godot
   imports the sprites, which takes a few seconds.
3. Press **F5** (or the ▶ **Run Project** button at the top right). Godot
   builds the C# code and opens the game at its main menu.

### 2b. Or run it from the command line

Use the `_console.exe` that comes in the Godot ZIP; it waits for each step to
finish. In PowerShell, from the `Siomaian` folder (change the first line to
where you extracted Godot):

```powershell
$godot = "C:\Tools\Godot\Godot_v4.7.2-stable_mono_win64_console.exe"
& $godot --headless --path game --import   # first time only: import the sprites
dotnet build game/Siomaian.csproj          # build the C# code
& $godot --path game                       # start the game
```

The import step is needed once after cloning, because the game can't load its
sprites until Godot has imported them. Opening the project in the editor does
the same.

## Controls

Everything is played with the mouse; **Esc** pauses.

| Action | Control |
|---|---|
| Steam siomai, move a cooked batch to the tray, or throw away a burnt batch | Click the steamer |
| Slice calamansi (Prep) | Click the calamansi bin |
| Refill the soy sauce (Prep) | Hold the mouse button on the soy bottle |
| Take an order, or select a customer | Left-click the customer |
| Add an ingredient to the selected order | Left-click the serving tray, calamansi bin, soy bottle or chili jar |
| Add an ingredient to a particular boat | Drag it from the station to the boat |
| Serve an order | Left-click the boat |
| Restock calamansi or soy sauce during service | Right-click the bin, or hold right-click on the bottle |
| Put back the last item (condiments first, then siomai) | Right-click the boat |
| Throw away a whole plate | Shift + right-click the boat |
| Throw away the tray's next siomai | Shift + right-click the tray |
| Pause or resume | Esc (not on the end-of-day screen) |
| Return to the main menu | Pause menu or end-of-day screen → **Main Menu** |

The in-game **How to Play** pages (from the main menu or the pause menu) explain
the same controls.

## Building and testing

The game rules live in a separate C# library, `Siomaian.Core`, which has no
Godot dependency. Its automated tests (xUnit, 415 test cases) cover cooking,
stock, the serving tray, orders, customers, reputation, money, the supply shop,
days and rent, regulars and saving, including a whole week played through the
core classes.

```bash
dotnet build game/Siomaian.csproj                 # build the game (includes the core's source)
dotnet build src/Siomaian.Core/Siomaian.Core.csproj  # build the core library on its own
dotnet test tests/Siomaian.Core.Tests             # build and run the tests
```

These three commands were checked on 2026-12-16 with the .NET 10.0.400 SDK.
Build the projects directly, as above. Godot's `game/Siomaian.sln` also builds
in its default Debug configuration, but it has no `Release` configuration, so
`dotnet build game/Siomaian.sln -c Release` fails with error MSB4126. It also
leaves the test project out of the build.

On a Windows PC with Smart App Control turned on, `dotnet test` builds the tests
but can't run them (see [Troubleshooting](#troubleshooting)); that is not a
failing test.

The tests also run on GitHub Actions for every pull request and every push to
`main` (see the badge above and the **Actions** tab). The Godot screens are
checked by playing; see [testing notes](docs/testing-notes.md).

## Project structure

```text
Siomaian/
├── game/                       Godot project (open game/project.godot)
│   ├── scenes/main.tscn        The one game scene
│   ├── controllers/            GameController (one running game), SaveStore (save file)
│   ├── views/                  Drawing and mouse input: MainView, StallView, CustomerView, panels
│   └── assets/sprites/         Food and customer sprites
├── src/Siomaian.Core/          Game rules in plain C#, no Godot
│   ├── Customers/              Customer and its subclasses, regulars, queue, reputation
│   ├── Days/                   DayManager: Prep → Open → Close, five days, rent
│   ├── Menu/                   Orders, menu items, condiments
│   ├── Plates/                 Plate: what is in one paper boat
│   ├── Prep/                   Preparation tasks
│   ├── Saving/                 End-of-day checkpoint and JSON file
│   └── Stall/                  Stall, steamer, inventory, wallet, supply shop
├── tests/Siomaian.Core.Tests/  xUnit tests for the core
├── docs/                       Documentation and runtime screenshots
└── art-source/                 Full-size artwork and the scripts that make the sprites
```

## Architecture and OOP

The project keeps the **rules** separate from the **screen**:

- `src/Siomaian.Core` decides everything: what customers order, how long food
  cooks, what a plate earns, when the day ends and what is saved.
- `game/` only shows the state and passes the player's clicks to the core.
  `GameController` holds the core objects for one game; `MainView` reads them
  every frame and draws the result.

Because the core never references Godot, it is tested on its own. The Godot
project compiles the core's source files into the game (see
`game/Siomaian.csproj`).

The four OOP pillars, with real examples from the code:

| Pillar | Where | How |
|---|---|---|
| **Encapsulation** | [`Wallet`](src/Siomaian.Core/Stall/Wallet.cs), [`Plate`](src/Siomaian.Core/Plates/Plate.cs), [`Reputation`](src/Siomaian.Core/Customers/Reputation.cs) | `Wallet.Balance` has a private setter: money only changes through `Deposit()` and `TrySpend()`, which refuse invalid amounts. A plate's contents can only be changed by the core (`internal` methods), never by the screens. Reputation is kept between 0 and 100. |
| **Abstraction** | [`Customer`](src/Siomaian.Core/Customers/Customer.cs), [`PrepTask`](src/Siomaian.Core/Prep/PrepTask.cs) | The abstract `Customer` declares what every customer must do (`GetPatience()`, `PlaceOrder()`, `GetDialogue()`) and implements the shared parts (patience, judging a plate). `PrepTask` does the same for preparation tasks (`Perform()`, `IsComplete()`). |
| **Inheritance** | [`CustomerTypes.cs`](src/Siomaian.Core/Customers/CustomerTypes.cs), [`Regular.cs`](src/Siomaian.Core/Customers/Regular.cs), [`ModalPanel`](game/views/ModalPanel.cs) | `StudentCustomer`, `ManongCustomer`, `RushedWorker` and `RegularSuki` extend `Customer`. Three tasks extend `PrepTask`. Five menus and panels extend `ModalPanel`, which gives them the same frame and style. |
| **Polymorphism** | [`CustomerQueue`](src/Siomaian.Core/Customers/CustomerQueue.cs) | The queue handles every customer as a `Customer`. Taking an order calls the subclass's own `PlaceOrder()`; serving calls `ReactToOrder()`, which `RegularSuki` overrides to also raise the regular's friendship. |

The core also uses composition (`Stall` owns its steamer, inventory, wallet and
tasks), collections (a FIFO `Queue` for the serving tray, `Dictionary` stock),
events (`DayManager.PhaseChanged`), exceptions for invalid arguments, and JSON
saving. Details: [OOP map](docs/oop-map.md) and
[class diagram](docs/class-diagram.md).

## Saving

The game saves automatically at the end of each day, as a versioned JSON file.
It stores the day, wallet, raw supplies, reputation, the week's totals and each
regular's friendship. **Continue** on the main menu resumes at the start of the
next day; **New Game** asks before replacing a saved game. Progress during a
day is not saved.

On Windows the file is
`%APPDATA%\Godot\app_userdata\Siomaian\siomaian_save.json` (Godot's
`user://siomaian_save.json`). Delete it to start completely fresh.

## Known limitations

- The game covers one school week, with no audio. All customers use one
  placeholder sprite; each regular has their own colour.
- Progress is saved between days, not during a day.
- A natural Monday-to-Friday playthrough has not been recorded. Monday was
  played in full by scripted tests; the other days and the endings were checked
  with edited saves. See [testing notes](docs/testing-notes.md).
- **No standalone Windows build is provided.** A Windows export
  (`Siomaian.exe`) can be generated, but it has not been run successfully on
  any machine: on the development laptop, Windows Smart App Control blocks the
  game's unsigned C# library (`Siomaian.dll`). The verified way to run the game
  is through the Godot 4.7.2 .NET runtime, from the editor or with
  `--path game`, as shown in [Running the game](#running-the-game).

## Troubleshooting

| Problem | Fix |
|---|---|
| Godot can't open the project, or mentions C# / .NET | You have the standard Godot. Download the **.NET** edition of Godot 4.7.2. |
| The build fails, or Godot can't find .NET | Install the .NET 10 **SDK**, then restart Godot (or the terminal). |
| Errors about missing sprites or `.godot/imported` files | Run the import step (`--import`) once, or open the project in the Godot editor. |
| `dotnet test` fails with "An Application Control policy has blocked this file" | Windows Smart App Control is blocking the freshly built test files; this isn't a failing test. Check the results on GitHub Actions instead, or run on a PC without Smart App Control. |
| Want to start over | Choose **New Game**, or delete the save file (see [Saving](#saving)). |

## Documentation

| Document | Contents |
|---|---|
| [Project documentation](docs/project-documentation.md) ([Word version](docs/Siomaian-Project-Documentation.docx)) | Short project report with screenshots |
| [OOP map](docs/oop-map.md) | Where each OOP concept is used |
| [Class diagram](docs/class-diagram.md) | All classes and their relationships |
| [Testing notes](docs/testing-notes.md) | Automated tests, runtime tests and known limitations |
| [Runtime screenshots](docs/screenshots/runtime/README.md) | 31 screenshots from the running game, with the test log |
| [Progress log](docs/progress-log.md) | Milestones and check-ins |
| [Art workflow](docs/art-workflow.md) | Art style, sprites and asset credits |
| [Pitch](docs/pitch.md) | The original project proposal |
| [AI usage](docs/ai-usage.md) | How AI tools were used |

## Team, credits and AI usage

**Development team:** Freya Louise D. Hermosilla, Jhonne Reinz Jarito and
Kurt Michael Florentino. BS Computer Science, University of San Carlos.

| Used | For | License |
|---|---|---|
| [Godot Engine](https://godotengine.org) 4.7.2 (.NET) | Game engine, rendering and input | MIT |
| [xUnit](https://xunit.net) and xunit.runner.visualstudio | Unit tests | Apache-2.0 |
| Microsoft.NET.Test.Sdk | Running the tests | MIT |

Artwork: see [asset credits](docs/art-workflow.md#asset-credits).

**AI usage.** AI tools (ChatGPT, Codex and Claude) were used for technical
guidance, implementation help, debugging, testing and documentation. The
full-size food images were generated with ChatGPT's image generation (see
[asset credits](docs/art-workflow.md#asset-credits)). The team
reviewed the results and is responsible for the submitted code. The
[AI usage log](docs/ai-usage.md) lists each use.

## Development workflow

- `main` holds the version that is shown and submitted. It must always run.
- Work happens on `feature/…`, `fix/…` or `docs/…` branches. Each one is merged
  into `staging` by a pull request, and `staging` is merged into `main` by a pull
  request.
- GitHub Actions runs the tests on every pull request.
- Commit messages start with `feat:`, `fix:`, `docs:`, `test:`, `chore:` and
  similar.
- Build output, Godot's `.godot/` cache, save files and local sprite drafts are
  never committed (see `.gitignore`).
