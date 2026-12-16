# AI Usage Disclosure

AI tools were utilized during the development of Siomaian as supplementary resources for technical guidance, debugging, implementation, testing, and documentation. Project requirements, gameplay direction, and design decisions were established by the team, with AI-assisted outputs evaluated against the intended functionality.

## AI Usage Guidelines

- Evaluate suggestions based on project requirements and intended design.
- Review and understand AI-assisted implementations.
- Validate functionality through builds, automated tests, and gameplay testing.
- Maintain accountability for the submitted code and documentation.

## Usage Log

| Date | Member | Tool | Purpose | Application and Validation |
|---|---|---|---|---|
| Nov. 23, 2026 | Freya Hermosilla | ChatGPT, Codex | System design and OOP guidance, including a draft class diagram from the pitch and project guidelines | Refined class relationships, responsibilities, and architectural design based on project requirements. The draft diagram was used for the design check (PR #1) and later replaced by a diagram of the finished code. |
| Dec. 8, 2026 | Freya Hermosilla | ChatGPT (image generation) | Generating the four full-size food images: siomai, paper boat, paper boat stack, and sliced calamansi | Used as the source of the game's food sprites. Each image's embedded Content Credentials record ChatGPT as the generator; see [art-workflow.md](art-workflow.md#asset-credits). |
| Dec. 8, 2026 | Freya Hermosilla | ChatGPT, Claude | Debugging, repository organization, and modifying the generated images into game sprites | Identified difficult-to-locate bugs, resized the food images into small pixel-art sprites, compared layouts, and tested the chosen proportions in Godot. |
| Dec. 10–11, 2026 | Freya Hermosilla | ChatGPT, Claude | Technical guidance and gameplay implementation | Evaluated implementation approaches, refined gameplay mechanics, and integrated features according to the intended game design. |
| Dec. 11, 2026 | Freya Hermosilla | ChatGPT, Claude | Testing, debugging, and documentation | Reviewed functionality, resolved technical issues, verified test results, and aligned documentation with the implemented system. |
| Dec. 11, 2026 | Freya Hermosilla | Claude | Automated gameplay verification: a temporary smoke test that drove the running game and captured the 31 runtime screenshots | Reviewed the results and committed the screenshots and log; the test driver was not committed. |
| Dec. 13, 2026 | Freya Hermosilla | Claude | Final repository audit and submission preparation, including a scripted playthrough of Monday | Reviewed and approved recommendations for code readability, removal of obsolete code, documentation improvements, and regression testing. The playthrough script was not committed. |
| Dec. 16, 2026 | Freya Hermosilla | Claude | Submission check: builds, test results, a secret and private-data scan, build instructions, and artwork origin | Reviewed the documentation updates before the final submission pull request. |

## Summary

AI was used as a supplementary development tool to assist with technical problem-solving, implementation, and verification. The team determined the project's direction, gameplay mechanics, and design preferences while evaluating AI-assisted contributions against project requirements.

Responsibility for the final implementation, functionality, and documentation remains with the team.