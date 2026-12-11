"""Make draft size variants of a sprite, for size previews only.

Usage (needs Pillow: pip install pillow):
    python make_size_drafts.py SOURCE.png OUT_DIR NAME WIDTH [WIDTH ...]

Example:
    python art-source/tools/make_size_drafts.py ^
        game/assets/sprites/food/siomai_plain.png ^
        game/assets/sprites/food/drafts siomai 24 32

For each WIDTH this writes OUT_DIR/NAME_wWIDTH_draft.png, where WIDTH is the
width of the visible sprite (transparent padding is cropped off first).

Steps, in order:
1. Crop to the visible pixels (alpha >= 50%).
2. Shrink to WIDTH, keeping the proportions, by averaging the source pixels.
3. Make every pixel fully opaque or fully transparent (no soft edges).
4. Snap every colour to a 16-colour palette taken from the source.
5. Redraw a 1-pixel outline in the source's own outline colour.

The results are DRAFTS: good enough to judge size on screen, but they still
need hand cleanup in Aseprite before they are final art. The source file is
only read, never changed.
"""

import sys
from collections import Counter
from pathlib import Path

from PIL import Image

PALETTE_SIZE = 16
ALPHA_CUTOFF = 128


def visible_box(image: Image.Image) -> tuple[int, int, int, int]:
    alpha = image.getchannel("A").point(lambda a: 255 if a >= ALPHA_CUTOFF else 0)
    box = alpha.getbbox()
    if box is None:
        raise SystemExit("The source image has no visible pixels.")
    return box


def outline_colour(image: Image.Image) -> tuple[int, int, int]:
    """Most common colour on the visible edge of the source."""
    px = image.load()
    w, h = image.size
    edge = Counter()
    for y in range(h):
        for x in range(w):
            if px[x, y][3] < ALPHA_CUTOFF:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if not (0 <= nx < w and 0 <= ny < h) or px[nx, ny][3] < ALPHA_CUTOFF:
                    edge[px[x, y][:3]] += 1
                    break
    # Ignore near-black stray pixels; the drawn outline is the dark brown.
    candidates = [(c, n) for c, n in edge.most_common() if sum(c) > 60]
    return candidates[0][0] if candidates else edge.most_common(1)[0][0]


def make_draft(source: Image.Image, width: int, palette: Image.Image,
               outline: tuple[int, int, int]) -> Image.Image:
    left, top, right, bottom = visible_box(source)
    cropped = source.crop((left, top, right, bottom))
    height = max(1, round(cropped.height * width / cropped.width))

    # Average in premultiplied alpha so transparent pixels don't darken edges.
    small = cropped.convert("RGBa").resize((width, height), Image.Resampling.BOX).convert("RGBA")

    rgb = small.convert("RGB").quantize(palette=palette, dither=Image.Dither.NONE).convert("RGB")
    out = Image.new("RGBA", small.size, (0, 0, 0, 0))
    src_px, rgb_px, out_px = small.load(), rgb.load(), out.load()
    for y in range(height):
        for x in range(width):
            if src_px[x, y][3] >= ALPHA_CUTOFF:
                out_px[x, y] = rgb_px[x, y] + (255,)

    # Clean 1-pixel outline on the silhouette edge.
    solid = [[out_px[x, y][3] > 0 for x in range(width)] for y in range(height)]
    for y in range(height):
        for x in range(width):
            if not solid[y][x]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if not (0 <= nx < width and 0 <= ny < height) or not solid[ny][nx]:
                    out_px[x, y] = outline + (255,)
                    break
    return out


def main() -> None:
    if len(sys.argv) < 5:
        raise SystemExit(__doc__)
    source_path, out_dir, name = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3]
    widths = [int(w) for w in sys.argv[4:]]

    source = Image.open(source_path).convert("RGBA")
    left, top, right, bottom = visible_box(source)
    print(f"source {source.width}x{source.height}, visible {right - left}x{bottom - top}")

    # Palette from visible pixels only, so the transparent background
    # doesn't add black to it.
    px = source.load()
    visible = [px[x, y][:3] for y in range(source.height) for x in range(source.width)
               if px[x, y][3] >= ALPHA_CUTOFF]
    strip = Image.new("RGB", (len(visible), 1))
    strip.putdata(visible)
    palette = strip.quantize(colors=PALETTE_SIZE, method=Image.Quantize.MEDIANCUT)
    outline = outline_colour(source)
    print("outline colour #%02x%02x%02x" % outline)

    out_dir.mkdir(parents=True, exist_ok=True)
    for width in widths:
        draft = make_draft(source, width, palette, outline)
        target = out_dir / f"{name}_w{width}_draft.png"
        draft.save(target)
        print(f"wrote {target} ({draft.width}x{draft.height})")


if __name__ == "__main__":
    main()
