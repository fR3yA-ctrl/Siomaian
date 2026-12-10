# Runtime screenshots

All 31 images are real runtime captures: the game running in Godot 4.7.2
(mono, Windows), captured from the game's own 480x270 viewport and scaled
3x with nearest-neighbour filtering. None are mock-ups.

They were taken on 2026-12-11 by a temporary automated smoke test, using
the game code from commit `6ea99f3`. The test ran on an isolated copy of
the project with its own save folder and drove the game with simulated
mouse and keyboard input. The test driver is not part of the repository.
`smoke_test_log.txt` lists every step and check (all passed).

Most images show normal play. Images marked **staged** reached a later
day quickly: the test edited the save file, or shortened the day's
remaining time. Everything after that point is normal play.

**This is not a full playthrough.** The test played Monday and opened
Tuesday's preparation. It then jumped to Friday and Wednesday through
edited saves. Tuesday's service and Thursday were never played.
Wednesday was only entered through an edited save. The Friday victory and both defeats test how each
ending is reached and shown. They do not show what a real week would
earn.

| # | Image | What it shows | Staged? |
|---|-------|---------------|---------|
| 01 | `01_main_menu.png` | Main menu with no save (Continue disabled) | No |
| 02 | `02_tutorial_page1.png` | Monday tutorial, page 1 (goal and rules) | No |
| 03 | `03_tutorial_page3.png` | Tutorial page 3 | No |
| 04 | `04_tutorial_last_page.png` | Tutorial last page (Start Monday) | No |
| 05 | `05_prep_phase_empty_stations.png` | Preparation phase, empty stations; Open Stall (disabled) and Shop either side of the gate | No |
| 06 | `06_supplier_shop.png` | Supplier shop | No |
| 07 | `07_steamer_cooking.png` | Steamer cooking (timer strip), calamansi and soy prepared | No |
| 08 | `08_steamer_ready.png` | Batch ready to transfer | No |
| 09 | `09_anim_steamer_to_tray.png` | Animation: cooked siomai flying to the serving tray, staggered | No |
| 10 | `10_serving_tray_filled.png` | Serving tray with 8 siomai | No |
| 11 | `11_prep_complete.png` | Preparation complete, Open Stall enabled | No |
| 12 | `12_customer_waiting_to_order.png` | Regular customer (Ate Joy) waiting to order | No |
| 13 | `13_order_taken_regular_dialogue.png` | Order card and the regular's first dialogue line | No |
| 14 | `14_anim_drag_siomai_highlight.png` | Animation: siomai dragged from the tray, valid boat outlined green | No |
| 15 | `15_anim_drag_over_boat.png` | Animation: dragged siomai over the boat | No |
| 16 | `16_anim_invalid_drop_returns.png` | Animation: chili dropped on the bare counter sliding back (nothing used) | No |
| 17 | `17_anim_click_flight_to_boat.png` | Animation: a clicked siomai flying to the selected boat | No |
| 18 | `18_anim_put_back_flight.png` | Animation: soy sauce put back, flying to the bottle | No |
| 19 | `19_plate_assembled.png` | Plate assembled to match the order | No |
| 20 | `20_served_status.png` | Served: payment, tip, reputation and friendship 1/5 | No |
| 21 | `21_pause_menu.png` | Pause menu | No |
| 22 | `22_pause_main_menu_confirm.png` | Return-to-main-menu warning (no autosave yet) | No |
| 23 | `23_daily_summary_monday.png` | End-of-day summary, Monday, "Progress saved." (rest of day played at 10x speed) | No |
| 24 | `24_main_menu_with_save.png` | Main menu after leaving Tuesday: saved game, day 2 | No |
| 25 | `25_continue_welcome_back.png` | Continue: Tuesday preparation, "Welcome back!" | No |
| 26 | `26_main_menu_staged_friday_save.png` | Main menu with a Friday save | **Staged** save: day 5, P1500, regulars at 4/5 |
| 27 | `27_regular_best_friend_sixth_line.png` | Kuya Ben reaches 5/5: his sixth dialogue line | **Staged** save (as 26); the serve itself is real |
| 28 | `28_victory_week_summary.png` | Victory screen: week summary, rent paid, Main Menu button. The week's totals include only the days actually played | **Staged** save, Friday's time shortened to 2 s |
| 29 | `29_defeat_rent.png` | Defeat: rent unpaid | **Staged** save: day 5, P300; time shortened |
| 30 | `30_defeat_reputation.png` | Defeat: reputation ran out (customers left unserved) | **Staged** save: day 3, reputation 1 |
| 31 | `31_main_menu_after_ending.png` | Main menu after an ending: Continue disabled | No |

Backgrounds behind menus show whatever game the menu sits over. For
example, in 24 the menu sits over a fresh Monday stall while the save
is for Tuesday.
