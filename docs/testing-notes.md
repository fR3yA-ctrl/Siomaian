# Testing Notes

Evidence that the must-have features work and that inputs are validated.

## Automated tests

Unit tests for the game logic live in `tests/Siomaian.Core.Tests/` (xUnit).
They run on GitHub Actions on every push to `main` and on every pull request;
see the **Actions** tab or the check mark next to each commit.

They don't run on the main development laptop because Windows Smart App
Control blocks locally built test files.

**Latest GitHub Actions result:** 416 passed, 0 failed, 0 skipped, on `main`
at commit `3e32a64` (the merge of pull request #4).

The submission cleanup then removed one leftover setup test
(`SetupCheckTests`), so the suite now has **415** test cases (300 `[Fact]` and
115 `[InlineData]` rows of 32 `[Theory]` tests). Update this line with the first
GitHub Actions run that includes the cleanup.

| Test file | What it covers |
|---|---|
| `SteamerTests`, `PrepTaskTests`, `CondimentTests` | Steaming, cooking and overcooking times, slicing calamansi, refilling soy sauce, prep completion |
| `ServingTrayTests`, `StallTests`, `IngredientReturnTests`, `PlateTests` | Moving siomai to the 16-piece tray, building plates, returning and discarding ingredients without losing or creating stock |
| `InventoryTests`, `WalletTests`, `SupplyShopTests` | Stock and money never going negative, prices, the shop's phase and stock limits |
| `OrderTests`, `CustomerTests`, `CustomerQueueTests`, `ReputationTests` | Order matching, the three customer types, patience, reactions, payments and tips, the 3-customer limit, reputation limits and Monday's protection |
| `RegularTests` | The three regulars, friendship and their six lines each |
| `DayManagerTests`, `WeekTotalsTests` | Prep → Open → Close, the five days, Friday's rent and the endings |
| `CheckpointTests`, `CheckpointFileTests` | Saving and loading, and rejecting damaged, missing or unknown-version save data |
| `WeekScenarioTests` | A whole week played through the core classes (8 average customers a day), checking that a careful player can pay the rent |

`WeekScenarioTests` plays the week through the core classes only, without
Godot or a player. It checks the game's balance, not the game's screens.

## Runtime smoke test (Godot)

On 2026-12-11 the Godot game (commit `6ea99f3`) was run by a temporary
automated test. It used an isolated copy of the project with its own save
folder, so the real save file was not touched, and it drove the game with
simulated mouse and keyboard input. The test driver was not committed.

- 92 checks passed and none failed. Godot printed no errors or warnings.
- 31 screenshots were taken from the running game. None are mock-ups.
- The screenshots, their index and the full log are in
  [screenshots/runtime](screenshots/runtime/README.md).

What was played normally:

- Main menu, the Monday tutorial and the How to Play pages
- Monday's preparation: shop, steamer, tray transfer, calamansi and soy sauce
- Monday's service: taking orders, clicking and dragging ingredients, putting
  ingredients back, serving, and a regular's dialogue
- Pause menu and the Return to Main Menu warning
- End-of-day summary and autosave (the rest of Monday ran at 10× speed)
- Continue from the main menu into Tuesday's preparation
- New Game after an ending

**Staged scenarios: not a full playthrough.** The endings were reached
through edited save files, and for Friday the remaining time was shortened
to 2 seconds:

| Scenario | How it was set up |
|---|---|
| Regular reaching 5/5 (sixth line) | Save edited to Friday, regulars at 4/5; the serve itself was played |
| Victory (rent paid) | Same Friday save; time shortened |
| Defeat: rent | Save edited to Friday with ₱300; time shortened |
| Defeat: reputation | Save edited to Wednesday with reputation 1; customers left unserved |

Tuesday's service and Thursday were never played, and Wednesday was entered
only through an edited save. The week-summary totals in the victory screenshot
include only the days actually played, so they don't show what a real week
earns. A natural five-day playthrough from Monday to Friday has **not** been
recorded.

### Scripted playthrough of Monday (2026-12-13)

After the submission cleanup removed the unused prototype service loop, a
second temporary test (also not committed) played a complete Monday through
the game's own click handlers, in a copy of the project with its own save
folder. It ran headless in Godot 4.7.2 at 8× speed:

- New Game, tutorial, then all of Monday's prep: two steamer batches into the
  tray, calamansi sliced, soy sauce refilled by holding the bottle.
- The whole 3-minute service: 12 customers, all orders taken and served
  correctly, with ingredients added by clicking stations, by dragging onto a
  boat and directly; calamansi and soy restocked during service.
- End of day: the summary appeared and the autosave was written for Tuesday
  with the right wallet and reputation.
- Next Day, then Escape → Main Menu → Confirm → Continue: Tuesday's prep
  resumed with the saved wallet, reputation, stock and friendships.

All 35 checks passed, with no Godot errors or warnings, both before and after
the cleanup (commit `8e9e0ca`). It is scripted input, not a person playing:
it does not judge how the game looks or feels.

## Manual play tests

Only play tests with a record (in the commit history, the AI usage log or the
smoke test log) are listed. Add other play sessions here.

| Date | Tester | What was tested | Steps | Expected | Actual | Pass? |
|---|---|---|---|---|---|---|
| 2026-12-08 | Freya Hermosilla | Counter layout and food sprite sizes | Compared layout and size options in the running game | Readable counter at 480 × 270 | Layout B chosen and kept (commit `6fca1d1`) | Yes |
| 2026-12-11 | Freya Hermosilla | Preparation screen buttons | Played the Prep phase | Open Stall and Shop clearly separate | They looked merged in front of the gate; fixed in `6ea99f3`, then confirmed in screenshot 05 | Yes, after the fix |
| 2026-12-11 | Automated smoke test (run with Claude) | Menus, tutorial, Monday prep and service, pause, autosave, Continue, staged endings | See [smoke_test_log.txt](screenshots/runtime/smoke_test_log.txt) | All 92 checks pass, no Godot errors | All passed, no errors or warnings | Yes |

## Known limitations

| Limitation | Notes |
|---|---|
| No recorded natural full-week playthrough | See the staged scenarios above. Monday has been played in full (smoke tests of 2026-12-11 and 2026-12-13); Tuesday to Friday only through staged saves. |
| Godot views have no automated tests | Only the core is unit tested. The views were checked by the smoke test and by playing. |
| Progress during a day is not saved | Quitting mid-day resumes from the start of that day's preparation, by design. |
| Menu backgrounds | The main menu shows a fresh Monday stall behind it, even when the save is for a later day. |
| Customers behind panels | Customers can still be seen behind the open panels. |
| Day-end panel height | The day-end panel is tall. |
| Steamer label during transfer | The steamer shows EMPTY while its siomai are still flying to the tray. |
| Standalone Windows export blocked by Smart App Control | On the development laptop, the exported `Siomaian.exe` fails with ".NET: Failed to get GodotPlugins initialization function pointer". Windows' Code Integrity log (events 3033, 3077, 3118) shows Smart App Control blocking the unsigned `Siomaian.dll`. Debug and embedded-DLL exports are blocked too. The export itself was generated successfully from a clean clone of `6c7b26f`, but it has not been launched successfully on any machine. The game runs through the signed Godot runtime instead: `Godot_v4.7.2-stable_mono_win64.exe --path <repository>\game`, verified on 2026-12-11 (main menu shown, save loaded). |

## Known bugs

| Bug | How to reproduce | Status |
|---|---|---|
| None known | | |
