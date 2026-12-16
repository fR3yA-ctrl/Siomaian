# Siomaian — Project Documentation

**CIS 2103 Object-Oriented Programming — Final Project**
**Freya Louise Hermosilla · Kurt Michael Florentino · Jhonne Reinz Jarito**
A cozy 2D pixel-art game about running a siomai stall in front of a college.
Each school day you prep the stall, open it, serve customers and get to know
your regulars. Survive one week (Monday to Friday) by keeping your reputation
above 0 and paying the ₱1,000 rent on Friday.

| Built with | Version | Role |
|---|---|---|
| C# / .NET SDK | 10.0 | Game logic (`Siomaian.Core`) and unit tests |
| Godot Engine (.NET / C#) | 4.7.2 | Window, scenes, sprites, input, rendering |
| xUnit | 2.9 | Automated tests for the logic layer |

| ![](screenshots/runtime/01_main_menu.png) | ![](screenshots/runtime/05_prep_phase_empty_stations.png) |
|---|---|
| Main menu — New Game, Continue (save), How to Play, Exit | Monday prep phase — stations, Open Stall and Supplier Shop |

## 1. Architecture: logic separate from display

The repository is split into two C# projects with a strict rule: **all game
rules live in `Siomaian.Core`, which never references Godot.**

* `src/Siomaian.Core/` — 19 plain C# files holding 39 types (customers, stall, days, saving).
  Because it has no engine dependency, it builds and runs its 415 automated
  tests anywhere, including GitHub Actions CI on Linux.
* `game/` — the Godot project. Its ten view scripts (`game/views/`) only draw
  and forward input; `game/controllers/GameController.cs` composes the logic
  objects for one running game.

The Core sources are compiled *into* the game assembly
(`game/Siomaian.csproj` uses a `<Compile Include="..\src\Siomaian.Core\**">`
link instead of shipping a separate DLL). Note that Windows Smart App Control
on our development laptop blocks the standalone exported build, so the
verified way to run the game is through the Godot 4.7.2 .NET runtime (the
editor, or `--path game`).

The pattern throughout is: **the display asks, the logic decides, the display
shows.** Example — serving a customer: `MainView.ServeCoreSlot` only forwards
the click to `CustomerQueue.ServeCustomer(customer, plate)`; the Core's
`Customer.EvaluateOrder` decides the reaction, payment, tip and reputation
change and returns one immutable `ServiceResult` record; the view then only
formats it ("Very satisfied! +P35, rep +2").

## 2. OOP design

| Concept | Where it lives in the code |
|---|---|
| Encapsulation | `Wallet.Balance` is `private set` and validated; `Reputation.Change()` clamps 0–100; `Plate`'s mutators are `internal` so only Core can alter an order |
| Inheritance | `abstract Customer` → `StudentCustomer`, `ManongCustomer`, `RushedWorker`, `RegularSuki` |
| Polymorphism | The queue serves every customer through the base class; subclasses override `GetPatience()`, `PlaceOrder()`, `GetDialogue()`, `ReactToOrder()` |
| Abstraction | `abstract PrepTask` → slice / refill / steam tasks with `Perform()` / `IsComplete()`; `abstract Condiment` → `Calamansi`, `SoySauce`; `abstract MenuItem` → `PorkSiomai` |
| Composition | `Stall` owns its `Inventory`, `Wallet`, `Steamer`, condiments, three `PrepTask`s and the FIFO serving tray |
| Collections | `List<Customer>`, `Dictionary<string,int>` stock, `Queue<CookingState>` tray, `HashSet<Plate>`, LINQ throughout |
| Error handling | Validation throws precise built-in exceptions; expected failures return values (`PurchaseResult`, `TrySpend`, `TryConsume`); save parsing uses `catch … when` filters |
| Events | `DayManager.PhaseChanged` / `DayEnded` notify the display layer |
| JSON saving | `GameCheckpoint` (System.Text.Json) + `CheckpointFile` atomic write + `SaveStore` |

Full tables: [oop-map.md](oop-map.md) · full diagrams: [class-diagram.md](class-diagram.md).

## 3. Gameplay and features

**Day cycle — Prep → Open → Close, five days a week.**

* **Prep.** Buy supplies at the supplier shop (siomai 20/₱100, calamansi
  10/₱20, soy 20/₱20), slice calamansi into halves, hold the bottle to refill
  soy sauce, and steam up to 8 siomai: cooked in 8 s, burnt after 45 s. Move
  cooked batches to the 16-piece serving tray. Open Stall unlocks only when
  every prep task is complete.
* **Service (3 minutes).** Customers arrive faster each day (every 15 s on
  Monday down to 8 s on Friday, 3 slots). Left-click to take an order — they
  wait 40 s before walking off (−3 reputation). Build each plate from the tray
  and condiment stations, then left-click the customer's boat to serve.
  Correct + fast (≥ ½ patience left) = **₱5 tip, +2 reputation**; wrong order
  or poor cooking −5, both −10, patience run out −5. Reputation 0 ends the
  game instantly.
* **Close.** An end-of-day summary reports earnings, tips, reputation, stock
  and friendships — and the game autosaves as versioned JSON with an atomic
  write, so Continue always resumes safely.

| ![](screenshots/runtime/06_supplier_shop.png) | ![](screenshots/runtime/08_steamer_ready.png) |
|---|---|
| Supplier shop — phase-gated purchases | Steamer batch ready, timer strip shown |

| ![](screenshots/runtime/13_order_taken_regular_dialogue.png) | ![](screenshots/runtime/19_plate_assembled.png) |
|---|---|
| Regular's order card and dialogue line | Plate assembled to match the order |

**Regulars.** Three recurring *suki* — **Ate Joy** (nursing student),
**Kuya Ben** (campus guard), **Ma'am Cora** (professor) — rotate through the
queue. Each has a favourite order, own patience, and six dialogue lines that
advance with a 0–5 friendship counter as you serve them well.

**Endings.** Friday's close tries `Wallet.TrySpend(1,000)` for the rent:
paid → **victory** with a week summary; unpaid → the "kicked out" ending;
reputation 0 at any time → immediate defeat (the tutorial Monday is protected
and cannot be lost).

| ![](screenshots/runtime/23_daily_summary_monday.png) | ![](screenshots/runtime/28_victory_week_summary.png) |
|---|---|
| End-of-day summary (autosaved) | Friday victory — rent paid, week totals *(staged runtime test — reached with an edited save, not a complete five-day playthrough)* |

| ![](screenshots/runtime/29_defeat_rent.png) | ![](screenshots/runtime/30_defeat_reputation.png) |
|---|---|
| Defeat — rent unpaid *(staged runtime test, not a complete five-day playthrough)* | Defeat — reputation ran out *(staged runtime test, not a complete five-day playthrough)* |

**Controls.** *Prep:* click/hold the stations (hold the soy bottle to pour).
*Service:* left-click customer = take order · drag/click tray and condiments =
build plate · left-click boat = serve · right-click boat = put one item back ·
Shift+right-click boat = discard plate · **Esc** = pause menu.

## 4. Testing and quality

* **415 automated test cases** (300 `[Fact]` + 32 `[Theory]` with 115
  `[InlineData]` rows) across 20 xUnit classes in `tests/Siomaian.Core.Tests`,
  from single classes (wallet, steamer, plates) to a full-week integration
  scenario proving the rent math ends in a win.
* GitHub Actions (`.github/workflows/tests.yml`) runs `dotnet test
  tests/Siomaian.Core.Tests` on Ubuntu for every pull request and every push
  to `main` — the tests run in CI because Smart App Control blocks locally
  built test DLLs on the development laptop.
* A scripted runtime smoke test drove the real game (menu → prep → service →
  summary → endings); all checks passed and produced the 31 screenshots in
  `docs/screenshots/runtime/` with their step-by-step log.

## 5. Repository map

`game/` Godot project (scenes, views, assets) · `src/Siomaian.Core/` game
logic · `tests/` xUnit suites · `docs/` pitch, class diagram, OOP map,
progress log, art workflow · `docs/screenshots/runtime/` captures + smoke-test
log. Branching: work on feature branches, merged by pull request; `main`
always runs.
