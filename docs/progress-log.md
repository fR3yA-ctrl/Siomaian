# Progress Log

How Siomaian was built: the setup, the milestones from the commit history,
the final state of the must-have features and the CIS 2103 check-ins.

---

## Setup: development environment (2026-11-23)

**Status:** done

- Godot 4.7.2 (.NET build) and .NET 10 SDK
- Private GitHub repository with tests running on GitHub Actions
- Godot project (`game/`), logic library (`src/Siomaian.Core/`) and test project (`tests/`)
- Pixel-art display settings checked with a placeholder sprite

---

## Development milestones

Taken from the commit history and the pull requests. The game was built on
`feature/service-loop`, merged into `staging` by pull request #2 and into
`main` by pull request #4 on 2026-12-11; the `final` tag marks that commit
(`3e32a64`). The project documentation (pull request #3) reached `staging`
after that merge, so it goes to `main` with the submission cleanup.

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
| 2026-12-11 | Documentation finalized; Smart App Control export limitation documented; merged to `main` (PR #4) and tagged `final` | `6c7b26f`, `e1de72e`, `3e32a64` |
| 2026-12-11 | 2–4 page project documentation with runtime screenshots (PR #3, into `staging`) | `4e1164a`, `8dd01d7` |
| 2026-12-13 | Submission cleanup: removed the unused prototype service loop and setup leftovers, formatting, README and documentation updates | branch `chore/submission-cleanup` |

**Result at `7c856f5`:** 416 core tests passed on GitHub Actions (0 failed,
0 skipped), and the Godot runtime smoke test passed.
**Result after the submission cleanup (`dabbfdb`):** 415 core tests passed on
GitHub Actions (0 failed, 0 skipped); the cleanup removed one leftover setup
test. See [testing-notes.md](testing-notes.md).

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

## Check-ins

The check-in sections were not filled in while the project ran, so their dates
and the instructor's feedback were not recorded here. Only the `final` tag was
created.

| Check-in | Git tag | Record |
|---|---|---|
| 1. Design check | `design-check` (not created) | Not recorded. The design-check class diagram draft is on the `docs/class-diagram-and-workflow` branch (pull request #1, closed). |
| 2. Progress check 1 | `progress-1` (not created) | Not recorded. |
| 3. Progress check 2 | `progress-2` (not created) | Not recorded. |
| 4. Final demo and defense | `final` (on `3e32a64`, 2026-12-11) | The final presentation and gameplay demonstration were completed. The feedback, as reported by the team, was mainly about refining the graphics. |
