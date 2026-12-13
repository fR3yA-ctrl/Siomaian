
# AI Usage Disclosure

AI tools were used throughout Siomaian's development to support
learning, debugging, implementation, testing and documentation.
The team remains responsible for design decisions, reviewing
changes and understanding the submitted code.

## Rules the Team Follows

- Review and understand AI-assisted changes before submission.
- Evaluate suggestions against the project's intended design.
- Verify implementations through code reviews, builds, automated
  tests and gameplay testing.
- Disclose AI assistance and remain accountable for the final output.

## Log

| Date | Member | Tool | What it was used for | What we did with the result |
|---|---|---|---|---|
| 2026-11-23 | Freya Hermosilla | ChatGPT / Codex | Drafted a proposed class diagram and explanations from the Siomaian pitch, project structure and final project guidelines. Suggested responsibility boundaries and OOP refinements. | Draft saved in `docs/class-diagram.md` (PR #1) for the design check; later replaced by the diagram of the finished code. |
| 2026-12-08 | Freya Hermosilla | Claude | Repository setup and documentation assistance. | Reviewed changes and submitted documentation through PR #1. |
| 2026-12-08 | Freya Hermosilla | Claude | Identifying bugs that were difficult to locate. | Reviewed and applied appropriate fixes. |
| 2026-12-08 | Freya Hermosilla | ChatGPT, Claude | Asset resizing and layout adjustments. | Compared layouts, selected preferred proportions and tested them in Godot. |
| 2026-12-10 | Freya Hermosilla | Claude | Repository maintenance and commit organization. | Reviewed changes and organized them into pull requests. |
| 2026-12-10–11 | Freya Hermosilla | ChatGPT, Claude | Gameplay design, C# implementation guidance and core-to-Godot integration. | Defined the intended gameplay, implemented initial changes, and reviewed AI-assisted implementations and corrections. |
| 2026-12-11 | Freya Hermosilla | ChatGPT, Claude | Gameplay balancing, inventory management, persistence and remaining feature integration. | Evaluated suggestions based on gameplay testing, adjusted mechanics according to the intended cozy experience, and reviewed implementations. |
| 2026-12-11 | Freya Hermosilla | ChatGPT, Claude | Debugging, automated testing and code quality verification. | Resolved compilation issues, reviewed test coverage and verified results through GitHub Actions. |
| 2026-12-11 | Freya Hermosilla | ChatGPT | Class diagram and documentation refinement. | Updated documentation to reflect the implemented system. |
| 2026-12-11 | Freya Hermosilla | Claude | Ingredient transfer animations, interaction feedback, Return to Main Menu and the prep button layout fix. | Specified the behaviour, reviewed the changes and approved each commit after the builds and GitHub Actions tests passed. |
| 2026-12-11 | Freya Hermosilla | Claude | A temporary automated runtime smoke test in Godot, and the 31 runtime screenshots. | Reviewed the results; committed the screenshots, index and log. The test driver was not committed. |
| 2026-12-11 | Freya Hermosilla | Claude | Final documentation audit: checked the README, class diagram, OOP map, testing notes, progress log and art workflow against the code. | Pending team review. |
| 2026-12-13 | Freya Hermosilla | Claude | Submission audit and cleanup: a repository and Git-history audit for public release; removing the unused prototype service loop, the setup leftovers and debug output; formatting; README and documentation updates; a temporary scripted playthrough of Monday to check the game still works. | Reviewed the audit and approved the cleanup plan. The changes are on the `chore/submission-cleanup` branch for team review before merging. The playthrough script was not committed. |

## Summary

AI served as a development aid for technical guidance,
implementation assistance, debugging and verification.
Gameplay direction, feature decisions and design preferences
were determined through the team's requirements and gameplay
testing. The team remains responsible for understanding,
maintaining and presenting the finished system.
