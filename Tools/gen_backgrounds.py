"""
Generate the Undercroft's night backgrounds.

Why 1920x1080: MapUIManager.ShowStage puts the sprite on a SpriteRenderer at world
origin with no scaling, and the mod loader creates sprites at 100 pixels per unit.
A 1920x1080 image therefore covers a 19.2 x 10.8 unit view, which is the shape the
vanilla backgrounds use.

Output: Textures/Paper/lt_bg_*.jpg  (the loader turns them into Sprites, and
CustomUIManager.GetSprite resolves "lantern:lt_bg_pumphouse").

    python Tools/gen_backgrounds.py
"""
from __future__ import annotations

import os

import numpy as np
from PIL import Image, ImageDraw, ImageEnhance

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Samples", "Undercroft", "Textures", "Paper")
W, H = 1920, 1080


# ---------------------------------------------------------------- helpers

def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def vertical_gradient(top, bottom):
    image = Image.new("RGB", (W, H), top)
    draw = ImageDraw.Draw(image)
    for y in range(H):
        draw.line((0, y, W, y), fill=lerp(top, bottom, y / (H - 1)))
    return image


def vignette(image, strength=0.45):
    array = np.asarray(image).astype(np.float32)
    yy, xx = np.mgrid[0:H, 0:W]
    cx, cy = W / 2.0, H / 2.0
    distance = np.sqrt(((xx - cx) / cx) ** 2 + ((yy - cy) / cy) ** 2) / np.sqrt(2.0)
    mask = np.clip(1.0 - strength * np.clip(distance, 0.0, 1.0) ** 1.7, 0.0, 1.0)[..., None]
    return Image.fromarray((array * mask).clip(0, 255).astype(np.uint8))


def grain(image, amount=5, seed=1):
    rng = np.random.default_rng(seed)
    array = np.asarray(image).astype(np.int16)
    noise = rng.integers(-amount, amount + 1, size=(H, W, 1), dtype=np.int16)
    return Image.fromarray((array + noise).clip(0, 255).astype(np.uint8))


def glow(image, centre, radius, colour, strength=140):
    """Additive light pool.

    Blending toward a mostly-black layer (the obvious approach) darkens the whole
    frame - that is what turned the first pass into a black screen.
    """
    array = np.asarray(image).astype(np.float32)
    cx, cy = centre
    yy, xx = np.mgrid[0:H, 0:W]
    d = np.sqrt(((xx - cx) / max(1.0, radius)) ** 2 + ((yy - cy) / max(1.0, radius * 0.72)) ** 2)
    falloff = np.clip(1.0 - d, 0.0, 1.0) ** 2.2
    add = np.array(colour, dtype=np.float32)[None, None, :] * (falloff * (strength / 255.0))[..., None]
    return Image.fromarray((array + add).clip(0, 255).astype(np.uint8))


class Lights:
    """Collects light pools and applies them after all geometry is drawn.

    Reassigning `image` inside a drawing loop leaves the local `draw` pointing at
    the OLD image, so everything drawn afterwards is silently discarded.
    """

    def __init__(self):
        self.spots = []

    def add(self, spot):
        self.spots.append(spot)

    def apply(self, image):
        for spot in self.spots:
            image = glow(image, *spot)
        return image


def wet_floor(image, horizon, tint=(40, 70, 78), ripple=26):
    draw = ImageDraw.Draw(image, "RGBA")
    draw.rectangle((0, horizon, W, H), fill=(*tint, 120))
    for i in range(ripple):
        y = horizon + int((H - horizon) * (i / ripple) ** 1.4)
        alpha = int(70 - i * 2)
        if alpha <= 0:
            continue
        draw.line((0, y, W, y), fill=(*lerp(tint, (200, 220, 220), 0.4), alpha), width=2)
    return image


def pipe(draw, x, y0, y1, width, colour, highlight):
    draw.rectangle((x, y0, x + width, y1), fill=colour)
    draw.rectangle((x + 2, y0, x + width // 3, y1), fill=highlight)
    for y in range(y0 + 60, y1, 180):
        draw.rectangle((x - 4, y, x + width + 4, y + 12), fill=lerp(colour, (0, 0, 0), 0.35))


# ---------------------------------------------------------------- scenes

def pump_house():
    lights = Lights()
    image = vertical_gradient((26, 36, 42), (10, 14, 18))
    draw = ImageDraw.Draw(image)

    for x in range(0, W, 160):
        draw.line((x, 0, x, 760), fill=(22, 32, 36))

    for x, w, c in ((120, 58, (62, 74, 78)), (196, 34, (78, 88, 90)),
                    (1420, 66, (58, 70, 74)), (1502, 40, (70, 82, 84)), (1620, 30, (82, 92, 92))):
        pipe(draw, x, 0, 780, w, c, (120, 132, 132))

    # central pump housing
    draw.rounded_rectangle((690, 300, 1230, 760), radius=26, fill=(52, 62, 66), outline=(28, 34, 38), width=8)
    draw.rounded_rectangle((760, 380, 1160, 620), radius=14, fill=(38, 48, 52), outline=(96, 112, 112), width=4)
    for i in range(3):
        draw.ellipse((820 + i * 110, 430, 900 + i * 110, 510), outline=(150, 168, 164), width=6)
        draw.line((860 + i * 110, 470, 872 + i * 110, 428), fill=(240, 190, 90), width=5)

    # gauge
    draw.ellipse((960, 250, 1050, 340), fill=(20, 26, 30), outline=(150, 168, 164), width=6)
    draw.line((1005, 295, 1028, 268), fill=(240, 130, 96), width=4)

    image = wet_floor(image, 760, (34, 56, 62))

    # work lamps
    for cx in (430, 1490):
        draw.line((cx, 0, cx, 190), fill=(36, 44, 46), width=4)
        draw.polygon([(cx - 46, 250), (cx + 46, 250), (cx + 26, 190), (cx - 26, 190)], fill=(66, 74, 72))
        draw.ellipse((cx - 30, 244, cx + 30, 268), fill=(255, 224, 160))
        lights.add(((cx, 258), 320, (255, 196, 108), 120))

    lights.add(((1005, 300), 240, (255, 176, 88), 90))
    return lights.apply(image)


def bone_market():
    lights = Lights()
    image = vertical_gradient((28, 30, 32), (12, 14, 16))
    draw = ImageDraw.Draw(image)

    # tarpaulin ceiling
    draw.polygon([(0, 0), (W, 0), (W, 230), (0, 160)], fill=(62, 50, 42))
    for x in range(0, W, 240):
        draw.line((x, 0, x + 40, 200), fill=(36, 28, 24))

    for i, x in enumerate((110, 510, 910, 1310, 1610)):
        w = 250 if i < 4 else 180
        # counter
        draw.rectangle((x + 10, 590, x + w - 10, 810), fill=(78, 58, 42))
        draw.rectangle((x, 640, x + w, 676), fill=(100, 76, 52))
        # posts + canopy
        draw.rectangle((x + 12, 360, x + 30, 810), fill=(56, 44, 34))
        draw.rectangle((x + w - 30, 360, x + w - 12, 810), fill=(56, 44, 34))
        draw.polygon([(x - 24, 360), (x + w + 24, 360), (x + w + 6, 270), (x - 6, 270)],
                     fill=lerp((92, 70, 52), (56, 44, 34), i / 5))
        # goods
        for j in range(3):
            bx = x + 34 + j * 62
            draw.rectangle((bx, 700, bx + 50, 780), fill=(96, 74, 50), outline=(44, 32, 22))
            draw.rectangle((bx + 6, 712, bx + 44, 720), fill=(132, 104, 70))
        # small bulb
        cx = x + w // 2
        draw.line((cx, 270, cx, 320), fill=(26, 22, 18), width=3)
        draw.ellipse((cx - 7, 316, cx + 7, 334), fill=(255, 222, 158))
        lights.add(((cx, 326), 170, (255, 190, 110), 92))

    image = wet_floor(image, 810, (44, 40, 36), 16)
    return lights.apply(image)


def chapel():
    lights = Lights()
    image = vertical_gradient((20, 24, 34), (8, 9, 14))
    draw = ImageDraw.Draw(image)

    for i in range(5):
        inset = 80 + i * 60
        top = 120 + i * 26
        draw.arc((inset, top, W - inset, H - 120), 180, 360,
                 fill=(40 + i * 6, 44 + i * 7, 60 + i * 8), width=14)
        draw.arc((inset + 30, top + 30, W - inset - 30, H - 150), 180, 360,
                 fill=(26 + i * 4, 28 + i * 5, 40 + i * 6), width=6)

    draw.rectangle((0, 830, W, H), fill=(22, 24, 30))
    for x in range(-400, W + 400, 120):
        draw.line((W // 2, 830, x, H), fill=(38, 40, 48), width=2)

    # altar + relay
    draw.rectangle((760, 640, 1160, 840), fill=(46, 46, 54))
    draw.rectangle((790, 560, 1130, 650), fill=(58, 58, 66))
    draw.rounded_rectangle((900, 470, 1020, 580), radius=16, fill=(96, 82, 52), outline=(190, 154, 78), width=5)
    draw.ellipse((930, 495, 990, 555), fill=(255, 238, 176))
    lights.add(((960, 520), 460, (255, 206, 122), 150))

    for x in range(400, 1600, 150):
        draw.rectangle((x, 700, x + 14, 750), fill=(224, 214, 190))
        draw.ellipse((x - 2, 688, x + 16, 706), fill=(255, 220, 150))
        lights.add(((x + 7, 696), 100, (255, 196, 110), 78))

    for x in (240, 1640):
        draw.polygon([(x, 0), (x + 120, 0), (x + 90, 420), (x + 30, 460)], fill=(44, 36, 48))

    return lights.apply(image)


def platform():
    lights = Lights()
    image = vertical_gradient((22, 32, 38), (8, 12, 16))
    draw = ImageDraw.Draw(image)

    # tunnel mouth
    draw.rounded_rectangle((520, 260, 1400, 760), radius=380, fill=(14, 18, 22), outline=(58, 72, 76), width=10)
    draw.ellipse((600, 340, 1320, 760), fill=(8, 11, 14))

    for x in (140, 1720):
        draw.rectangle((x, 220, x + 70, 820), fill=(46, 56, 58), outline=(26, 32, 34))
    draw.rectangle((0, 760, W, 800), fill=(62, 72, 72))
    draw.rectangle((0, 800, W, H), fill=(28, 56, 66))

    # destination board
    draw.rectangle((700, 180, 1220, 280), fill=(18, 24, 26), outline=(96, 112, 112), width=4)
    for i in range(3):
        draw.rectangle((730 + i * 160, 205, 850 + i * 160, 220), fill=(150, 172, 150))
        draw.rectangle((730 + i * 160, 230, 810 + i * 160, 242), fill=(92, 110, 102))

    for i in range(40):
        y = 810 + int(i * 7)
        draw.line((0, y, W, y), fill=(40 + i, 80 + i, 88 + i))
    lights.add(((960, 560), 520, (120, 190, 200), 55))

    draw.line((960, 0, 960, 150), fill=(30, 38, 40), width=4)
    draw.ellipse((938, 146, 982, 178), fill=(246, 236, 206))
    lights.add(((960, 162), 300, (255, 224, 168), 92))

    return lights.apply(image)


def old_platform():
    lights = Lights()
    image = vertical_gradient((20, 28, 34), (8, 10, 14))
    draw = ImageDraw.Draw(image)

    for i in range(8):
        x = 120 + i * 230
        draw.rectangle((x, 180, x + 34, 900), fill=(46, 54, 58))
        draw.line((x + 6, 180, x + 6, 900), fill=(78, 88, 92), width=3)

    draw.rectangle((0, 690, W, 730), fill=(58, 66, 70))
    for x in range(0, W, 90):
        draw.line((x, 730, x + 20, 780), fill=(40, 46, 50), width=4)
    draw.line((0, 700, W, 700), fill=(120, 134, 138), width=3)

    for i in range(6):
        y = 120 + i * 26
        draw.arc((200 - i * 20, y, 1720 + i * 20, y + 220), 200, 340, fill=(54, 60, 64), width=3)

    draw.polygon([(0, 420), (320, 360), (320, 900), (0, 900)], fill=(6, 8, 10))
    draw.line((320, 360, 320, 900), fill=(110, 126, 130), width=6)

    lights.add(((1500, 560), 460, (150, 210, 210), 95))
    draw.ellipse((1480, 540, 1520, 566), fill=(228, 252, 250))

    image = wet_floor(image, 900, (36, 50, 56), 12)
    return lights.apply(image)


SCENES = {
    "lt_bg_pumphouse": pump_house,
    "lt_bg_bonemarket": bone_market,
    "lt_bg_chapel": chapel,
    "lt_bg_platform": platform,
    "lt_bg_oldplatform": old_platform,
}


def main():
    os.makedirs(OUT, exist_ok=True)
    for index, (key, builder) in enumerate(SCENES.items()):
        image = builder()

        # Uniform post pass: scenes are authored dark, then lifted here so every
        # location shares one exposure instead of drifting per scene.
        image = ImageEnhance.Brightness(image).enhance(2.1)
        image = ImageEnhance.Contrast(image).enhance(1.08)
        image = vignette(image, 0.45)
        image = grain(image, 5, seed=101 + index)

        path = os.path.join(OUT, key + ".jpg")
        image.save(path, quality=88, optimize=True)
        print("background", path, os.path.getsize(path) // 1024, "KB")

        # Travel-card thumbnail. TransitUI shows it with preserveAspect inside a
        # card, so a downscaled 16:9 copy is enough and keeps the package small.
        thumb_key = "lt_thumb_" + key[len("lt_bg_"):]
        thumb_path = os.path.join(OUT, thumb_key + ".jpg")
        image.resize((480, 270), Image.LANCZOS).save(thumb_path, quality=86, optimize=True)
        print("thumbnail ", thumb_path, os.path.getsize(thumb_path) // 1024, "KB")


if __name__ == "__main__":
    main()