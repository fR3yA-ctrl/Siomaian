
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

The visual assets were developed according to the team's intended art direction, with consideration for readability, proportions, and consistency throughout the game.

| Asset | Contribution |
|---|---|
| Food and serving assets | AI-assisted image generation using ChatGPT, followed by sprite preparation, resizing, palette adjustments, and integration by Freya Hermosilla. |
| Customer sprite | Character artwork by Jhonne Reinz Jarito. |
| Stall environment and interface | Rendered programmatically using C# and Godot's drawing methods. |
| Typography | Godot's built-in default font. |

The food and serving assets were adapted into game-ready pixel-art sprites to match the intended visual style and gameplay requirements. Editable source files, previews, and asset preparation scripts are retained in `art-source/`.

Additional information regarding AI-assisted development is documented in [ai-usage.md](ai-usage.md).

No third-party fonts or audio assets are used.