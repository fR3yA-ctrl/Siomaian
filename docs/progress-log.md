# Progress Log

One section per check-in from the CIS 2103 guidelines. Fill in each section
before the check-in, then add the instructor's feedback right after it.
Tag the commit you present (for example `git tag design-check`) so the
exact version can be found later.

---

## Setup: development environment (2026-11-23)

**Status:** done

- Godot 4.7.2 (.NET build) and .NET 10 SDK
- Private GitHub repository with tests running on GitHub Actions
- Godot project (`game/`), logic library (`src/Siomaian.Core/`) and test project (`tests/`)
- Pixel-art display settings checked with a placeholder sprite

---

## Development milestones

Taken from the commit history. All of this work is on the `feature/service-loop`
branch (pull request #2 into `staging`); none of it has been merged into `main`
yet, and no check-in tags have been created.

| Date | Milestone | Commits |
|---|---|---|
| 2026-11-23 | Project setup: Godot C# project, `Siomaian.Core` and test project on .NET 10, GitHub Actions tests, VS Code debugging, documentation skeleton, Windows export preset | `2d34624` to `adc86e5` |
| 2026-12-08 | Food sprites and art sources; stall moved to the new counter layout with order cards | `d00f2ee`, `6fca1d1` |
| 2026-12-10 | Core: day cycle, stall and preparation tasks, plates, reputation, returning items from plates, with tests | `f3e49c6` to `89e983d` |
| 2026-12-11 | Core: customers, orders, the customer queue and the supply shop, with tests | `13707c2` to `cd2f961` |
| 2026-12-11 | Game: `GameController` and the core-driven prep, customers, orders, plates and serving in `MainView` | `e8591f1` to `5062764` |
| 2026-12-11 | Supplier shop, end-of-day summary, next day and the game endings | `5d5eba1`, `0e68729` |
| 2026-12-11 | Balancing (cooking, patience, starting stock) and customer pacing by day | `43383ea`, `23fba2c` |
| 2026-12-11 | Real station contents, cooking indicators, clearer HUD and the 16-piece serving tray | `04e2150`, `8ff04ed` |
| 2026-12-11 | Regulars with friendship, weekly totals and end-of-day save checkpoints | `c1583f1`, `eb9e224` |
| 2026-12-11 | Main menu, How to Play, pause menu and automatic saving in the game | `bdb2ec5`, `f2473e0` |
| 2026-12-11 | Ingredient animations and interaction feedback; Return to Main Menu | `8150ff4`, `cf58e6d`, `2f013bc` |
| 2026-12-11 | Prep button layout fix; runtime smoke test and 31 screenshots | `6ea99f3`, `7c856f5` |

**Result at `7c856f5`:** 416 core tests passed on GitHub Actions (0 failed,
0 skipped), and the Godot runtime smoke test passed. See
[testing-notes.md](testing-notes.md).

## Final feature status

Must-have features from the [pitch](pitch.md), as they stand at `7c856f5`.

| Must-have feature | Working? | Where |
|---|---|---|
| 1. Prep phase | Yes | `PrepTask` and subclasses, `Steamer`, `Stall`; the stall can't open until prep is done |
| 2. Service phase | Yes | `Stall` plate methods, `CustomerQueue.ServeCustomer()`; clicking and dragging in `MainView` |
| 3. Customers (3 types) | Yes | `StudentCustomer`, `ManongCustomer`, `RushedWorker` |
| 4. Regulars (3, with dialogue) | Yes | `Regular`, `RegularSuki`, `RegularRoster`; six lines each, one per friendship level |
| 5. Day cycle and end-of-day summary | Yes | `DayManager`, `DayEndPanel` |
| 6. One-week run and endings | Yes | `DayManager` (Monday protected, Friday rent), victory and two defeat screens. Endings were tested with staged saves; no natural full week has been recorded. |
| 7. Save/load | Yes | `GameCheckpoint`, `CheckpointFile`, `SaveStore`; saved at the end of each day |

Nice-to-have features done: drag-and-drop order building with animations.
Not done: background music and sound effects, more weeks, more menu items,
stall upgrades, weather and branching dialogue.

---

## Check-in 1: Design check

**What to show:** final class diagram with fields, methods and relationships.
**Date:**
**Git tag:** `design-check`
**Status:** not started

**Prepared:**
- [ ] Class diagram ([class-diagram.md](class-diagram.md))
- [ ] OOP map draft ([oop-map.md](oop-map.md))

**Instructor feedback:**

**Changes made after feedback:**

---

## Check-in 2: Progress check 1

**What to show:** core classes written and the main flow running, even with a rough interface.
**Date:**
**Git tag:** `progress-1`
**Status:** not started

**Done:**

**Not done yet / blockers:**

**Instructor feedback:**

---

## Check-in 3: Progress check 2

**What to show:** all must-have features working. Bugs and polish can remain.
**Date:**
**Git tag:** `progress-2`
**Status:** not started

| Must-have feature | Working? | Notes |
|---|---|---|
| 1. Prep phase | | |
| 2. Service phase | | |
| 3. Customers (3 types) | | |
| 4. Regulars (3, with dialogue) | | |
| 5. Day cycle and end-of-day summary | | |
| 6. One-week run and endings | | |
| 7. Save/load | | |

**Instructor feedback:**

---

## Check-in 4: Final demo and defense

**What to show:** live demo, then questions on the code. Every member must be able to explain any part.
**Date:**
**Git tag:** `final`
**Status:** not started

**Instructor feedback:**
