"""Generate every sprite and background for the game as pixel art.

Run from anywhere:  python3 tools/gen_art.py
Writes PNG files to assets/sprites/. Sprites are drawn at 1:1 pixel scale and
the game draws them at 2x with nearest-neighbour filtering.
"""
import math
import os
import random

from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "sprites")

# Palette
INK = (24, 20, 28, 255)
WHITE = (245, 242, 230, 255)
GREY = (120, 120, 128, 255)
DARK_GREY = (64, 62, 70, 255)
LIGHT_GREY = (180, 180, 186, 255)
RED = (214, 48, 49, 255)
DARK_RED = (150, 30, 34, 255)
GREEN = (39, 150, 80, 255)
DARK_GREEN = (22, 96, 52, 255)
YELLOW = (250, 204, 21, 255)
ORANGE = (240, 130, 40, 255)
BLUE = (41, 98, 196, 255)
PINK = (236, 72, 153, 255)
SKIN = (176, 112, 74, 255)
SKIN_DARK = (130, 80, 52, 255)
BROWN = (120, 78, 44, 255)
CREAM = (236, 222, 196, 255)
CLEAR = (0, 0, 0, 0)


def new(w, h):
    img = Image.new("RGBA", (w, h), CLEAR)
    return img, ImageDraw.Draw(img)


def save(img, name):
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, name + ".png"))


def wheel(d, cx, cy, r, angle):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=INK)
    d.ellipse([cx - r + 1, cy - r + 1, cx + r - 1, cy + r - 1], outline=DARK_GREY)
    for k in range(3):
        a = angle + k * math.pi / 3
        dx, dy = math.cos(a) * (r - 1.5), math.sin(a) * (r - 1.5)
        d.line([cx - dx, cy - dy, cx + dx, cy + dy], fill=LIGHT_GREY)
    d.point((cx, cy), fill=YELLOW)


# ---------------------------------------------------------------- rickshaw
def rickshaw(frame):
    """32x26 side view facing right; frame 0..3 animates pedals and wheels."""
    img, d = new(32, 26)
    angle = frame * math.pi / 6
    # rear chassis and passenger seat
    d.rectangle([3, 15, 16, 17], fill=BLUE)
    d.rectangle([4, 12, 14, 15], fill=RED)            # seat back panel
    d.rectangle([5, 13, 13, 14], fill=YELLOW)         # painted stripe
    d.point((7, 13), fill=PINK)
    d.point((11, 13), fill=GREEN)
    # folded hood (canopy) with colourful bands
    d.pieslice([2, 1, 17, 22], 180, 270, fill=DARK_GREEN)
    d.pieslice([4, 3, 17, 20], 180, 270, fill=GREEN)
    d.line([3, 11, 9, 2], fill=YELLOW)
    d.line([6, 11, 11, 3], fill=RED)
    d.rectangle([2, 11, 4, 12], fill=PINK)
    # frame to the front
    d.line([15, 17, 25, 17], fill=INK)
    d.line([24, 9, 25, 17], fill=INK)
    d.line([22, 9, 26, 9], fill=LIGHT_GREY)           # handlebar
    # rider: lungi, shirt, head, gamchha headband
    px, py = 20, 17
    pedal = (px + round(math.cos(angle) * 2), py + round(math.sin(angle) * 2))
    pedal2 = (px - round(math.cos(angle) * 2), py - round(math.sin(angle) * 2))
    d.line([18, 13, pedal[0], pedal[1]], fill=SKIN_DARK)     # far leg
    d.rectangle([16, 11, 20, 14], fill=BLUE)                 # checked lungi
    d.point((17, 12), fill=WHITE)
    d.point((19, 13), fill=WHITE)
    d.line([19, 13, pedal2[0], pedal2[1]], fill=SKIN)        # near leg
    d.rectangle([17, 6, 20, 10], fill=WHITE)                 # vest
    d.line([20, 7, 23, 9], fill=SKIN)                        # arm
    d.rectangle([17, 2, 20, 5], fill=SKIN)                   # head
    d.line([17, 2, 20, 2], fill=RED)                         # headband
    d.point((20, 3), fill=INK)                               # eye
    d.point((16, 2), fill=RED)
    # wheels
    wheel(d, 9, 20, 5, angle)
    wheel(d, 26, 21, 4, angle)
    return img


# ---------------------------------------------------------------- traffic
def bus():
    """84x40 battered city bus facing right."""
    img, d = new(84, 40)
    d.rounded_rectangle([1, 4, 82, 32], radius=4, fill=RED, outline=INK)
    d.rectangle([2, 24, 81, 31], fill=DARK_RED)
    d.rectangle([2, 20, 81, 22], fill=YELLOW)
    for x in range(6, 70, 11):
        d.rectangle([x, 8, x + 8, 17], fill=(150, 200, 220, 255), outline=INK)
        d.point((x + 2, 10), fill=WHITE)
    d.rectangle([71, 8, 80, 19], fill=(150, 200, 220, 255), outline=INK)  # windscreen
    d.rectangle([60, 8, 66, 30], fill=DARK_GREY, outline=INK)            # door
    # dents and scratches
    for x, y in [(14, 26), (30, 27), (47, 25), (52, 28)]:
        d.arc([x, y, x + 5, y + 4], 200, 340, fill=INK)
    d.line([20, 23, 34, 21], fill=GREY)
    # passengers hanging off the door
    d.rectangle([66, 10, 68, 13], fill=SKIN)
    d.rectangle([66, 14, 68, 20], fill=GREEN)
    d.rectangle([80, 25, 82, 27], fill=YELLOW)            # headlight
    d.rectangle([0, 6, 1, 30], fill=INK)
    # route board
    d.rectangle([20, 1, 50, 4], fill=INK)
    d.rectangle([22, 2, 48, 3], fill=ORANGE)
    wheel(d, 16, 33, 6, 0.3)
    wheel(d, 66, 33, 6, 1.1)
    return img


def cng():
    """32x26 three-wheeler auto-rickshaw with a green cage body."""
    img, d = new(32, 26)
    d.rounded_rectangle([2, 3, 26, 20], radius=6, fill=GREEN, outline=INK)
    d.rectangle([3, 15, 25, 19], fill=DARK_GREEN)
    # metal cage door with bars
    d.rectangle([5, 7, 15, 15], fill=DARK_GREEN, outline=INK)
    for x in range(7, 15, 2):
        d.line([x, 7, x, 15], fill=LIGHT_GREY)
    d.rectangle([18, 6, 25, 12], fill=(150, 200, 220, 255), outline=INK)
    d.rectangle([20, 9, 22, 12], fill=SKIN)
    d.rectangle([26, 14, 29, 17], fill=GREEN, outline=INK)   # nose
    d.point((29, 15), fill=YELLOW)
    d.rectangle([3, 2, 24, 3], fill=INK)
    wheel(d, 8, 21, 4, 0.2)
    wheel(d, 25, 21, 4, 0.9)
    return img


def cow():
    """28x20 cow standing in the road, facing left."""
    img, d = new(28, 20)
    d.rounded_rectangle([7, 5, 25, 13], radius=3, fill=WHITE, outline=INK)
    d.ellipse([12, 6, 17, 10], fill=BROWN)
    d.ellipse([20, 8, 23, 11], fill=BROWN)
    for x in (9, 12, 20, 23):
        d.line([x, 13, x, 18], fill=INK)
    d.rounded_rectangle([1, 3, 8, 9], radius=2, fill=WHITE, outline=INK)  # head
    d.rectangle([0, 6, 2, 8], fill=PINK)                                  # muzzle
    d.point((4, 5), fill=INK)
    d.line([3, 3, 2, 0], fill=CREAM)
    d.line([6, 3, 7, 0], fill=CREAM)
    d.line([25, 6, 27, 12], fill=INK)                                     # tail
    d.rectangle([2, 10, 6, 11], fill=ORANGE)                              # garland
    return img


def pothole():
    img, d = new(18, 7)
    d.ellipse([0, 0, 17, 6], fill=(40, 34, 30, 255), outline=(90, 84, 80, 255))
    d.ellipse([3, 2, 13, 5], fill=(20, 16, 14, 255))
    d.point((2, 1), fill=GREY)
    d.point((15, 5), fill=GREY)
    return img


def puddle():
    img, d = new(24, 7)
    d.ellipse([0, 0, 23, 6], fill=(92, 120, 150, 220))
    d.ellipse([3, 1, 20, 5], fill=(120, 150, 180, 220))
    d.line([6, 2, 10, 2], fill=(220, 235, 245, 255))
    d.line([14, 4, 16, 4], fill=(220, 235, 245, 255))
    return img


def repair_kit():
    img, d = new(13, 13)
    d.rectangle([1, 4, 11, 12], fill=ORANGE, outline=INK)
    d.rectangle([4, 2, 8, 4], outline=INK)
    d.rectangle([5, 7, 7, 11], fill=WHITE)
    d.rectangle([3, 8, 9, 10], fill=WHITE)
    return img


# ---------------------------------------------------------------- backgrounds
def sky():
    img, d = new(8, 128)
    top, bottom = (255, 178, 102), (255, 236, 179)
    for y in range(128):
        t = y / 127
        d.point((0, y), fill=tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,))
        d.line([0, y, 7, y], fill=tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,))
    return img


def skyline(seed=3):
    """400x110 tileable far skyline: tall apartment blocks and a mosque dome."""
    rnd = random.Random(seed)
    w, h = 400, 110
    img, d = new(w, h)
    colours = [(196, 120, 110, 255), (176, 140, 128, 255), (150, 120, 130, 255), (210, 150, 120, 255)]
    x = 0
    while x < w:
        bw = rnd.randint(22, 46)
        bh = rnd.randint(40, 100)
        c = rnd.choice(colours)
        d.rectangle([x, h - bh, min(x + bw, w - 1), h - 1], fill=c)
        for wy in range(h - bh + 4, h - 6, 7):
            for wx in range(x + 3, min(x + bw, w) - 3, 6):
                lit = rnd.random() < 0.25
                d.rectangle([wx, wy, wx + 2, wy + 3], fill=(255, 220, 140, 255) if lit else (110, 80, 90, 255))
        if rnd.random() < 0.4:  # rooftop water tank
            d.rectangle([x + 4, h - bh - 5, x + 10, h - bh - 1], fill=(90, 90, 110, 255))
        x += bw + rnd.randint(0, 4)
    # mosque dome and minaret
    d.ellipse([180, 30, 220, 70], fill=(240, 236, 220, 255))
    d.rectangle([176, 50, 224, 109], fill=(240, 236, 220, 255))
    d.rectangle([230, 14, 236, 109], fill=(240, 236, 220, 255))
    d.polygon([(229, 14), (233, 4), (237, 14)], fill=(39, 150, 80, 255))
    d.point((200, 29), fill=YELLOW)
    return img


def shops(seed=9):
    """400x90 tileable near layer: shop fronts with signboards and power lines."""
    rnd = random.Random(seed)
    w, h = 400, 90
    img, d = new(w, h)
    wall = [(230, 200, 150, 255), (200, 210, 190, 255), (220, 170, 160, 255), (190, 190, 210, 255)]
    signs = [RED, BLUE, GREEN, YELLOW, ORANGE, PINK]
    x = 0
    while x < w:
        bw = rnd.randint(40, 64)
        bw = min(bw, w - x)
        bh = rnd.randint(50, 80)
        d.rectangle([x, h - bh, x + bw - 1, h - 1], fill=rnd.choice(wall), outline=INK)
        s = rnd.choice(signs)
        d.rectangle([x + 3, h - bh + 6, x + bw - 4, h - bh + 15], fill=s, outline=INK)
        for lx in range(x + 6, x + bw - 6, 4):  # squiggly "lettering"
            d.line([lx, h - bh + 9, lx + 2, h - bh + 12], fill=WHITE)
        d.rectangle([x + 4, h - 26, x + bw - 5, h - 1], fill=DARK_GREY)            # shutter
        for sy in range(h - 24, h - 1, 3):
            d.line([x + 5, sy, x + bw - 6, sy], fill=GREY)
        d.rectangle([x + 2, h - 30, x + bw - 3, h - 27], fill=rnd.choice(signs))     # awning
        x += bw
    # power poles and sagging cables
    for px in (60, 260):
        d.rectangle([px, 0, px + 2, h - 1], fill=(80, 70, 70, 255))
        d.line([px - 6, 4, px + 8, 4], fill=(80, 70, 70, 255))
    for k, y0 in enumerate((4, 7, 10)):
        for a, b in ((60, 260), (260, 460), (-140, 60)):
            pts = [(a + (b - a) * t / 20, y0 + 10 * math.sin(math.pi * t / 20)) for t in range(21)]
            d.line(pts, fill=INK)
    return img


def road():
    """64x160 tileable road segment: kerb at top, asphalt with three lanes."""
    w, h = 64, 160
    img, d = new(w, h)
    d.rectangle([0, 0, w - 1, h - 1], fill=(70, 68, 72, 255))
    rnd = random.Random(5)
    for _ in range(90):
        x, y = rnd.randrange(w), rnd.randrange(8, h - 6)
        d.point((x, y), fill=(86, 84, 88, 255) if rnd.random() < 0.6 else (58, 56, 60, 255))
    d.rectangle([0, 0, w - 1, 5], fill=(180, 170, 150, 255))   # footpath kerb (top of road)
    for x in range(0, w, 8):
        d.rectangle([x, 4, x + 3, 5], fill=YELLOW)
    d.rectangle([0, h - 6, w - 1, h - 1], fill=(150, 140, 120, 255))
    # dashed lane dividers between three lanes of 50 px
    for y in (6 + 50, 6 + 100):
        d.rectangle([4, y - 1, 27, y], fill=(230, 230, 220, 255))
    return img


def sparks():
    img, d = new(4, 4)
    d.rectangle([0, 0, 3, 3], fill=WHITE)
    return img


def preview(items):
    """Contact sheet used only for checking the art."""
    sheet = Image.new("RGBA", (440, 300), (255, 255, 255, 255))
    x, y, row_h = 4, 4, 0
    for img in items:
        big = img.resize((img.width * 2, img.height * 2), Image.NEAREST)
        if x + big.width > sheet.width:
            x, y, row_h = 4, y + row_h + 4, 0
        sheet.alpha_composite(big, (x, y))
        x += big.width + 4
        row_h = max(row_h, big.height)
    return sheet


def main():
    frames = [rickshaw(f) for f in range(4)]
    for i, f in enumerate(frames):
        save(f, f"rickshaw_{i}")
    art = {
        "bus": bus(), "cng": cng(), "cow": cow(), "pothole": pothole(), "puddle": puddle(),
        "repair_kit": repair_kit(), "sky": sky(), "skyline": skyline(), "shops": shops(),
        "road": road(), "spark": sparks(),
    }
    for name, img in art.items():
        save(img, name)
    if os.environ.get("PREVIEW"):
        preview(frames + [art[k] for k in ("bus", "cng", "cow", "pothole", "puddle", "repair_kit")]).save(os.environ["PREVIEW"])


if __name__ == "__main__":
    main()
