
# Art Workflow

Siomaian uses a 2D pixel-art style inspired by Filipino
street food stalls. The visuals were developed alongside
the gameplay, starting with placeholders and gradually
refining the assets, proportions and layout.

## Art Direction

- Cozy and casual Filipino street food atmosphere.
- Warm colors and simple pixel-art details.
- Clear visual distinction between interactive stations.
- Readable ingredient, order and customer indicators.
- Consistent proportions across characters and objects.

## Technical Specifications

| Property | Value |
|---|---|
| Base game resolution | 480 × 270 |
| Target window resolution | 1440 × 810 |
| Character frame size | 32 × 48 pixels |
| Asset format | PNG |
| Texture filtering | Nearest neighbor |
| Scaling | Viewport stretch, integer scale only (3× in a 1440 × 810 window) |
| Pixel snapping | 2D transforms snapped to whole pixels |
| Visual style | 2D pixel art |

These settings are in `game/project.godot`
(`default_texture_filter=0`, `stretch/mode="viewport"`,
`stretch/scale_mode="integer"`, `snap_2d_transforms_to_pixel=true`).

## Development Workflow

| Step | Description |
|---|---|
| 1. References | Gather visual references for food, utensils, stalls and character designs. |
| 2. Placeholders | Use temporary assets while developing gameplay mechanics. |
| 3. Asset refinement | Adjust sprites, colors, sizes and proportions to suit the intended layout. |
| 4. Integration | Import assets into Godot and position them within the game scene. |
| 5. Dynamic rendering | Use C# and Godot drawing methods to display changing ingredient quantities, cooking states and customer orders. |
| 6. Gameplay testing | Test visibility, readability and proportions during actual gameplay, then make adjustments as needed. |

## Asset Organization

Game assets are organized by purpose under
`game/assets/`.

Use lowercase filenames with underscores and keep
related assets grouped together.

Editable art source files should be stored separately
from exported game assets when available.

## Current Assets

Sprites used by the game, in `game/assets/sprites/`:

| File | Size (px) | Used for |
|---|---|---|
| `food/siomai_32px.png` | 32 × 29 | Siomai in the steamer, tray, boats and animations |
| `food/paper_boat_empty_92x34.png` | 92 × 34 | Paper boats (one per service slot) |
| `food/paper_boat_stack_80x34.png` | 80 × 34 | Stack of spare paper boats |
| `food/calamansi_half_16x14.png` | 16 × 14 | Calamansi halves in the bin |
| `food/calamansi_half_12x10.png` | 12 × 10 | Calamansi icon on boats and order cards |
| `customers/placeholder_customer.png` | 64 × 48 | Placeholder customer: two 32 × 48 frames (normal, happy), tinted per customer |

`food/siomai_plain.png` (64 × 58) is committed but not used by the game; it is
the source for the size drafts below.

Everything else on the stall is drawn in code by `StallView`
(`game/views/StallView.cs`) with Godot's drawing methods: the counter, awning,
steamer, serving tray, calamansi bin, soy bottle, chili jar, order cards,
patience meters and text. These change every frame with the game state, so the
picture always matches the stall's real stock.

No fonts or audio have been added; the game uses Godot's default font.

## Art Source Files

Editable and full-size files are in `art-source/`, which Godot does not import:

| Folder | Contents |
|---|---|
| `siomai/` | Aseprite files (`siomai_master.ase`, `siomai_counter.ase`, `siomai_test.ase`), the full-size `siomai_master.png` and the 32 px export |
| `paper_boats/` | Full-size paper boat images, an 8× preview, and `export_trays.ps1` |
| `calamansi/` | Full-size sliced calamansi image, a 12× preview, and `export_calamansi.ps1` |
| `tools/` | `make_size_drafts.py`, which makes trial sizes of a sprite (needs Pillow) |

`export_trays.ps1` and `export_calamansi.ps1` turn the full-size images into
the small game sprites: they resize with nearest-neighbour sampling and map
every pixel to a small fixed palette, then save the PNGs to
`game/assets/sprites/food/`.

Size drafts (`game/assets/sprites/food/drafts/`) are local trial files for
choosing sizes. They are not committed: `drafts/` is in `.gitignore`.

## Maintaining Visual Consistency

- Preserve pixel clarity when scaling assets.
- Avoid unnecessary smoothing or texture filtering.
- Keep interactive objects visually recognizable.
- Ensure displayed ingredients reflect actual game inventory.
- Prioritize readability and functionality over excessive detail.

## Asset Credits

No third-party fonts or audio are used. Text uses Godot's built-in default
font, which ships with the engine. Everything on the stall except the sprites
below is drawn in code by `StallView`.

The repository does not yet record where the artwork came from. The team must
complete the table below before the repository is made public. For each image,
say whether a team member drew it, generated it with an AI tool (name the
tool) or took it from elsewhere (give the source and its license). An image
whose license does not allow sharing it in a public repository has to be
replaced or removed first. AI help with resizing is logged in
[ai-usage.md](ai-usage.md); AI-generated artwork must be logged there too.

| File | What it is | Added in | Origin | Author or source | License or terms |
|---|---|---|---|---|---|
| `art-source/siomai/siomai_master.png` (1312 × 1199) | Full-size siomai image; source of the game's siomai sprite | `d00f2ee` (2026-12-08) | *to confirm* | *to confirm* | *to confirm* |
| `art-source/siomai/siomai_master.ase`, `siomai_counter.ase`, `siomai_test.ase` | Aseprite files for the siomai sprite | `d00f2ee` | *to confirm* | *to confirm* | *to confirm* |
| `art-source/paper_boats/siomai_plate.png` (2061 × 763) | Full-size empty paper boat; source of the boat sprite | `d00f2ee` | *to confirm* | *to confirm* | *to confirm* |
| `art-source/paper_boats/siomai_plate_stack.png` (1921 × 819) | Full-size stack of paper boats; source of the stack sprite | `d00f2ee` | *to confirm* | *to confirm* | *to confirm* |
| `art-source/calamansi/calamansi_sliced.png` (1341 × 1173) | Full-size sliced calamansi; source of both calamansi sprites | `d00f2ee` | *to confirm* | *to confirm* | *to confirm* |
| `game/assets/sprites/customers/placeholder_customer.png` (64 × 48) | Placeholder customer, two frames, tinted in the game | `2657ca7` (2026-11-23) | *to confirm* | *to confirm* | *to confirm* |

These files are made from the full-size images above, so they share their
origin and license: `game/assets/sprites/food/siomai_32px.png`,
`siomai_plain.png`, `paper_boat_empty_92x34.png`, `paper_boat_stack_80x34.png`,
`calamansi_half_16x14.png` and `calamansi_half_12x10.png`, and the previews
`art-source/siomai/siomai_32px.png`, `art-source/paper_boats/paper_boats_preview_8x.png`
and `art-source/calamansi/calamansi_sliced_12x.png`. The export scripts
(`export_trays.ps1`, `export_calamansi.ps1`) and `make_size_drafts.py` were
written for this project.
