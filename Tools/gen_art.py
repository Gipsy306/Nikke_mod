"""
Generate placeholder item/machine sprites for Lantern.

This is deliberately art-agnostic: it exists so the mod is playable and readable
before real art arrives, and so the sprite pipeline is proven to work. Replace
the PNGs in Textures/Items/ with your own whenever you like - same filename,
same id, no code change.

    python Tools/gen_art.py

32x32 pixels is intentional: the game divides the sprite size by its UI grid
size to derive the item's slot footprint, so 32x32 gives a compact 4x4 item and
keeps a full shop screen readable.
"""
from __future__ import annotations

import math
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Samples", "Undercroft", "Textures", "Items")
SIZE = 32

FONT_BOLD = "C:/Windows/Fonts/arialbd.ttf"
FONT_REGULAR = "C:/Windows/Fonts/calibri.ttf"


def font(path, size):
    try:
        return ImageFont.truetype(path, size)
    except Exception:
        return ImageFont.load_default()

# id -> (base colour, accent colour, motif)
# motif: one of salt, water, clean_water, book, note, core, coin, battery,
#        tag, scrip, map, salve, still, press
ART = {
    "lt_brine_salt":        ((72, 82, 86), (196, 206, 204), "salt"),
    "lt_filtered_water":    ((62, 74, 76), (128, 168, 160), "water"),
    "lt_purified_water":    ((30, 62, 78), (120, 214, 224), "clean_water"),
    "lt_drowned_ledger":    ((54, 38, 28), (198, 158, 92), "book"),
    "lt_pell_note":         ((214, 204, 176), (92, 74, 56), "note"),
    "lt_relay_core":        ((38, 48, 60), (244, 196, 92), "core"),
    "lt_moth_coin":         ((120, 92, 40), (246, 214, 128), "coin"),
    "lt_lamp_battery":      ((44, 52, 44), (170, 226, 120), "battery"),
    "lt_warden_token":      ((96, 104, 96), (198, 202, 190), "tag"),
    "lt_court_scrip":       ((214, 204, 168), (150, 96, 44), "scrip"),
    "lt_tunnel_map":        ((198, 188, 160), (176, 62, 52), "map"),
    "lt_salt_salve":        ((228, 224, 208), (74, 118, 112), "salve"),
    "lt_brine_still":       ((66, 58, 50), (206, 150, 74), "still"),
    "lt_ledger_press":      ((58, 56, 62), (198, 168, 84), "press"),
}


def shade(colour, factor):
    return tuple(max(0, min(255, int(c * factor))) for c in colour)


def noise(draw, base, seed):
    """Cheap deterministic speckle so large flat areas do not look like debug art."""
    state = seed
    for y in range(SIZE):
        for x in range(SIZE):
            state = (state * 1103515245 + 12345) & 0x7FFFFFFF
            if (state >> 16) % 9 == 0:
                draw.point((x, y), fill=shade(base, 1.08 if (state >> 8) % 2 else 0.92))


def rounded(draw, box, fill, outline=None, radius=3):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline)


def motif(draw, kind, base, accent):
    dark = shade(base, 0.55)
    light = shade(accent, 1.0)

    if kind == "salt":
        for cx, cy, r in ((10, 20, 5), (20, 14, 4), (22, 23, 6), (14, 25, 3)):
            draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=light, outline=dark)

    elif kind == "water":
        rounded(draw, (9, 11, 23, 25), shade(light, 0.7), dark, 3)
        draw.rectangle((9, 11, 23, 15), fill=shade(light, 1.05))
        draw.line((11, 19, 21, 19), fill=dark)

    elif kind == "clean_water":
        rounded(draw, (8, 9, 24, 26), shade(light, 0.85), dark, 4)
        draw.ellipse((11, 12, 21, 22), fill=(236, 252, 255))
        draw.arc((12, 13, 20, 21), 200, 320, fill=(150, 220, 235), width=1)
        draw.rectangle((8, 9, 24, 12), fill=(236, 252, 255))

    elif kind == "book":
        rounded(draw, (7, 9, 25, 25), shade(light, 0.8), dark, 2)
        draw.rectangle((9, 11, 23, 23), fill=shade(light, 1.05))
        draw.line((16, 11, 16, 23), fill=dark)
        draw.line((11, 15, 14, 15), fill=shade(base, 0.6))
        draw.line((11, 18, 14, 18), fill=shade(base, 0.6))
        draw.line((18, 15, 21, 15), fill=shade(base, 0.6))
        draw.line((18, 18, 21, 18), fill=shade(base, 0.6))

    elif kind == "note":
        draw.polygon([(9, 7), (23, 7), (23, 19), (17, 25), (9, 25)],
                     fill=(238, 232, 210), outline=dark)
        draw.polygon([(17, 25), (23, 19), (17, 19)], fill=shade(base, 0.85))
        for y in (11, 14, 17, 20):
            draw.line((12, y, 20, y), fill=shade(base, 0.7))

    elif kind == "core":
        rounded(draw, (8, 8, 24, 24), shade(base, 1.2), light, 5)
        draw.ellipse((11, 11, 21, 21), fill=light)
        draw.ellipse((14, 14, 18, 18), fill=(255, 252, 226))
        for x, y in ((6, 13), (24, 13), (13, 6), (13, 24)):
            draw.point((x, y), fill=shade(light, 0.9))

    elif kind == "coin":
        draw.ellipse((8, 8, 24, 24), fill=light, outline=dark)
        draw.ellipse((11, 11, 21, 21), outline=shade(base, 0.7))
        draw.line((12, 12, 20, 20), fill=shade(base, 0.75))
        draw.line((20, 12, 12, 20), fill=shade(base, 0.75))

    elif kind == "battery":
        rounded(draw, (10, 9, 22, 25), shade(base, 1.1), dark, 2)
        draw.rectangle((14, 6, 18, 9), fill=shade(dark, 1.2))
        for y in (12, 16, 20):
            draw.line((13, y, 19, y), fill=light)
        draw.polygon([(18, 10), (13, 17), (16, 17), (14, 24), (20, 15), (17, 15)],
                     fill=shade(light, 1.05))

    elif kind == "tag":
        draw.ellipse((14, 4, 20, 10), outline=dark, width=2)
        rounded(draw, (8, 10, 24, 26), shade(light, 0.9), dark, 3)
        draw.line((12, 16, 20, 16), fill=dark)
        draw.line((12, 20, 20, 20), fill=dark)

    elif kind == "scrip":
        rounded(draw, (6, 10, 26, 23), (232, 224, 196), dark, 2)
        draw.rectangle((9, 13, 23, 20), outline=shade(base, 0.8))
        draw.line((11, 15, 21, 15), fill=shade(base, 0.7))
        draw.line((11, 18, 18, 18), fill=shade(base, 0.7))
        draw.ellipse((19, 16, 23, 20), outline=shade(base, 0.9))

    elif kind == "map":
        rounded(draw, (6, 8, 26, 25), (228, 220, 196), dark, 2)
        draw.line((11, 11, 20, 22), fill=shade(accent, 0.9), width=2)
        draw.line((20, 22, 23, 14), fill=shade(accent, 0.9), width=2)
        draw.line((8, 21, 13, 12), fill=shade(base, 0.65))
        draw.ellipse((19, 20, 23, 24), outline=accent)

    elif kind == "salve":
        rounded(draw, (10, 12, 22, 26), shade(light, 0.85), dark, 3)
        draw.rectangle((12, 8, 20, 12), fill=shade(base, 0.8))
        draw.rectangle((13, 16, 19, 22), fill=shade(base, 0.9))
        draw.line((14, 18, 18, 18), fill=light)
        draw.line((14, 20, 18, 20), fill=light)

    elif kind == "still":
        rounded(draw, (8, 8, 24, 24), shade(base, 1.15), dark, 4)
        draw.ellipse((11, 14, 21, 23), fill=shade(accent, 0.95))
        draw.rectangle((14, 4, 18, 9), fill=shade(dark, 1.3))
        draw.line((18, 6, 24, 10), fill=shade(accent, 0.9))
        draw.arc((10, 12, 22, 22), 200, 340, fill=shade(accent, 1.15))

    elif kind == "press":
        rounded(draw, (7, 10, 25, 26), shade(base, 1.2), dark, 3)
        draw.rectangle((10, 13, 22, 18), fill=shade(accent, 0.9))
        draw.rectangle((13, 5, 19, 10), fill=shade(dark, 1.4))
        draw.line((16, 10, 16, 13), fill=shade(accent, 1.1), width=2)
        draw.ellipse((11, 19, 21, 24), outline=shade(accent, 0.8))


def build(item_id, base, accent, kind):
    image = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)

    rounded(draw, (2, 2, 29, 29), shade(base, 0.9), shade(base, 0.45), 4)
    noise(draw, shade(base, 0.9), sum(ord(c) for c in item_id))
    rounded(draw, (4, 4, 27, 27), None, shade(accent, 0.75), 3)
    motif(draw, kind, base, accent)

    path = os.path.join(OUT, item_id + ".png")
    image.save(path)
    return path


def preview():
    """A 512x512 Workshop thumbnail: a flooded service level, and the mod's name."""
    width = height = 512
    image = Image.new("RGB", (width, height), (10, 16, 20))
    draw = ImageDraw.Draw(image)

    # deep gradient
    for y in range(height):
        t = y / height
        draw.line((0, y, width, y),
                  fill=(int(8 + 14 * t), int(14 + 24 * t), int(18 + 26 * t)))

    # distant station arches, receding
    for i, depth in enumerate((0.9, 0.7, 0.5)):
        inset = int(70 + 78 * i)
        top = int(120 + 34 * i)
        colour = (int(26 + 10 * i), int(40 + 12 * i), int(46 + 12 * i))
        draw.arc((inset, top, width - inset, height - 40), 180, 360, fill=colour, width=10)

    # water line and reflections
    water = 392
    draw.rectangle((0, water, width, height), fill=(18, 44, 52))
    for i in range(14):
        y = water + 4 + i * 8
        alpha = 90 - i * 5
        draw.line((0, y, width, y), fill=(30 + i, 62 + i, 70 + i))

    # hanging lantern
    draw.line((256, 0, 256, 84), fill=(46, 58, 62), width=5)
    draw.rounded_rectangle((196, 84, 316, 262), radius=18, fill=(226, 176, 84), outline=(122, 92, 42), width=7)
    draw.rectangle((216, 106, 296, 240), fill=(255, 228, 150))
    draw.line((216, 173, 296, 173), fill=(198, 148, 58), width=5)
    draw.line((256, 106, 256, 240), fill=(198, 148, 58), width=5)
    draw.rounded_rectangle((180, 262, 332, 286), radius=10, fill=(122, 92, 42))
    draw.rounded_rectangle((214, 64, 298, 88), radius=10, fill=(122, 92, 42))

    # light spilling onto the water, kept away from the caption band
    for i in range(24):
        spread = 26 + i * 8
        draw.line((256 - spread, water, 256 - spread + 18, 424), fill=(34 + i, 54 + i, 50 + i))

    # caption band: a solid strip so the text stays readable over the water
    draw.rectangle((0, 404, width, height), fill=(12, 20, 24))
    draw.line((0, 404, width, 404), fill=(66, 104, 104))

    draw.text((256, 330), "LANTERN", font=font(FONT_BOLD, 44), fill=(238, 230, 202), anchor="mm")
    draw.text((256, 364), "a chapter beneath Ticonderoga Station", font=font(FONT_REGULAR, 19),
              fill=(142, 186, 186), anchor="mm")

    draw.text((256, 438), "NEW PLACES  .  PEOPLE  .  MACHINES", font=font(FONT_BOLD, 16),
              fill=(198, 210, 190), anchor="mm")
    draw.text((256, 468), "DATA-DRIVEN CONTENT FRAMEWORK", font=font(FONT_REGULAR, 15),
              fill=(112, 150, 150), anchor="mm")

    path = os.path.join(ROOT, "preview.png")
    image.save(path)
    return path


def build_portrait(item_id, coat, skin, hair, accent):
    """A 128x256 client bust. Vanilla client art is roughly 1:2, so keep that."""
    w, h = 143, 273
    image = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    dark = shade(coat, 0.6)

    # head
    head_top, head_bottom = 22, 78
    # legs (full body: feet at the bottom edge)
    draw.rectangle((56, 196, 68, 268), fill=shade(coat, 0.75), outline=dark)
    draw.rectangle((75, 196, 87, 268), fill=shade(coat, 0.75), outline=dark)
    draw.rectangle((52, 264, 70, 272), fill=(32, 30, 28))
    draw.rectangle((73, 264, 91, 272), fill=(32, 30, 28))
    # torso
    draw.polygon([(44, 196), (36, 128), (52, 104), (91, 104), (107, 128), (99, 196)],
                 fill=coat, outline=dark)
    # coat opening
    draw.line((71, 110, 71, 196), fill=shade(coat, 0.6), width=2)
    # collar
    draw.polygon([(58, 104), (71, 124), (85, 104)], fill=shade(coat, 1.18), outline=dark)
    # neck
    draw.rectangle((63, 92, 79, 106), fill=shade(skin, 0.9))
    # head
    draw.ellipse((50, head_top, 92, head_bottom), fill=skin, outline=shade(skin, 0.75))
    # hair
    draw.chord((48, head_top - 6, 94, head_bottom - 18), 180, 360, fill=hair)
    draw.rectangle((48, 48, 54, 72), fill=hair)
    draw.rectangle((88, 48, 94, 72), fill=hair)
    # eyes / mouth
    draw.ellipse((61, 56, 66, 62), fill=(28, 30, 32))
    draw.ellipse((77, 56, 82, 62), fill=(28, 30, 32))
    draw.line((64, 74, 78, 74), fill=shade(skin, 0.6))
    # courier wire + tag
    draw.line((88, 128, 108, 156), fill=accent, width=3)
    draw.rounded_rectangle((104, 154, 124, 172), radius=3, fill=accent, outline=shade(accent, 0.6))
    draw.line((110, 162, 118, 162), fill=shade(accent, 0.5))

    path = os.path.join(OUT, item_id + ".png")
    image.save(path)
    return path


def main():
    os.makedirs(OUT, exist_ok=True)
    for item_id, (base, accent, kind) in ART.items():
        print("sprite", build(item_id, base, accent, kind))

    # Client portraits live in the same folder: the loader turns every PNG there
    # into a Sprite, and VisitorFactory registers it into SpriteDict by filename.
    print("portrait", build_portrait("lt_visitor_test", (96, 104, 112), (214, 186, 160), (58, 50, 46), (200, 150, 70)))
    print("preview", preview())


if __name__ == "__main__":
    main()