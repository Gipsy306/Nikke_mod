"""
Build a counter portrait from a transparent full-body render.

The counter shows the client's sprite at the walking root, with a CENTRE pivot.
So the only thing you tune is the canvas: pixel size / 100 = world size, and

    head_world_y = root + (canvas_height / 2 - head_y_px) / 100

To keep the head where it is while changing the canvas height H, keep
`H/2 - head_y = 73.5` (the value the current art uses). The script does that for
you when --head is omitted.

Usage
    python Tools/make_portrait.py --source art.png
    python Tools/make_portrait.py --source art.png --canvas 460          # feet 20px lower
    python Tools/make_portrait.py --source art.png --canvas 460 --head 156
    python Tools/make_portrait.py --source art.png --width 160 --canvas 470

Then restart the game: Mods\\Nikke\\Textures\\Items\\ is read from disk, no rebuild.
"""
from __future__ import annotations

import argparse
import os

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEFAULT_OUT = os.path.join(ROOT, "Textures", "Items", "nk_idoll_ocean_portrait.png")

# 143x273 centre-pivot sprite had its head at y=63, i.e. 73.5px above the root.
HEAD_OFFSET = 73.5


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--source", required=True, help="transparent PNG of the character")
    parser.add_argument("--out", default=DEFAULT_OUT)
    parser.add_argument("--width", type=int, default=143, help="canvas width in px (143 = walker width)")
    parser.add_argument("--base-scale", type=float, default=1.0,
                        help="the scale you use at 1x; high-res scale = base-scale / mult")
    parser.add_argument("--mult", type=int, default=1,
                        help="pixel multiplier for high-res art; also prints the scale to use in JSON")
    parser.add_argument("--canvas", type=int, default=419, help="canvas height in px; bigger = feet lower")
    parser.add_argument("--head", type=int, default=None,
                        help="head top in px from the canvas top; default keeps the head in place")
    parser.add_argument("--trim", action="store_true", default=True,
                        help="crop transparent margins first (default on)")
    args = parser.parse_args()

    image = Image.open(args.source).convert("RGBA")
    bbox = image.getchannel("A").getbbox()
    if bbox:
        image = image.crop(bbox)

    mult = max(1, args.mult)
    width = args.width * mult
    canvas_h = args.canvas * mult
    head_arg = None if args.head is None else args.head * mult

    body = image.resize(
        (width, max(1, int(image.height * width / image.width))),
        Image.LANCZOS,
    )

    head = head_arg if head_arg is not None else int(round(canvas_h / 2 - HEAD_OFFSET * mult))
    canvas = Image.new("RGBA", (width, canvas_h), (0, 0, 0, 0))
    canvas.paste(body, (0, head))

    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    canvas.save(args.out)

    print(f"canvas {width}x{canvas_h}, body {body.width}x{body.height}, head_y {head}")
    if mult > 1:
        print(f'high-res: set "scale": {args.base_scale / mult:.2f} in the visitor JSON (pivotY stays the same)')
    print(f"feet are {(canvas_h - head - body.height)}px above the canvas bottom (clipped if negative)")
    print(f"saved {args.out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())