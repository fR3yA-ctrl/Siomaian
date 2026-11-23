# Art Workflow

How pixel art goes from the drawing program into the game. This works the
same in Aseprite, Pixelorama or LibreSprite.

## Rules

- **Placeholders first.** Simple shapes until the gameplay works, so art never holds up a check-in.
- **Game resolution is 480×270.** Godot scales it up in whole steps (3× in a 1440×810 window).
- **Character frames are 32×48.** Keep every frame of a sheet the same size.
- **One small fixed palette** (16 to 32 colors), so everything matches.
- **Third-party assets** (fonts, sounds, images) only if allowed by the instructor, and each one is credited with its license in the README.

## Steps

| Step | What to do |
|---|---|
| 1. Draw | One canvas per character or object. One **tag** per animation (`idle`, `happy`, `angry`, `steam`, …). |
| 2. Save the source | Keep the editable file (`.aseprite`, `.pxo`) in `art-source/`, which Godot doesn't scan. |
| 3. Export | **Export Sprite Sheet** → PNG. One row per animation, **trim off**, no padding, so every frame keeps the same size. |
| 4. Add to the game | Save the PNG in `game/assets/sprites/<group>/` (for example `customers/`, `stall/`, `ui/`). Godot imports it automatically. |
| 5. Use it | `Sprite2D` with `Hframes` / `Vframes` set to the grid size, or `AnimatedSprite2D` → SpriteFrames → *Add frames from sprite sheet*. |

## Why the art stays crisp

These settings are already in `game/project.godot`. Don't change them.

| Setting | Value |
|---|---|
| Rendering → Textures → Default Texture Filter | Nearest |
| Display → Window → Stretch Mode / Scale Mode | viewport / integer |
| Rendering → 2D → Snap 2D Transforms to Pixel | On |
| Import: compression / mipmaps (Godot's defaults for 2D) | Lossless / off |

## File naming

Lowercase with underscores, grouped by folder:
`customers/student_idle.png`, `stall/steamer.png`, `ui/button_serve.png`.
