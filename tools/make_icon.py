"""Generate the Android launcher icon (a pixel-art rickshaw wheel and hood).

Run from the repository root:  python3 tools/make_icon.py
"""
import math
import os

from PIL import Image, ImageDraw

DENSITIES = {"mdpi": 48, "hdpi": 72, "xhdpi": 96, "xxhdpi": 144, "xxxhdpi": 192}
BASE = 32  # icon is drawn on a 32x32 pixel grid, then scaled with nearest neighbour


def draw_base() -> Image.Image:
    img = Image.new("RGBA", (BASE, BASE), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, BASE - 1, BASE - 1], radius=7, fill=(232, 72, 52, 255))
    # hood
    d.pieslice([5, 4, 25, 22], 180, 360, fill=(34, 139, 84, 255))
    d.rectangle([5, 13, 25, 15], fill=(250, 204, 21, 255))
    # seat / body
    d.rectangle([8, 15, 22, 19], fill=(30, 64, 175, 255))
    # wheel with spokes
    cx, cy, r = 15, 23, 6
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(20, 20, 20, 255), width=2)
    for k in range(6):
        a = k * math.pi / 3
        d.line([cx, cy, cx + (r - 1) * math.cos(a), cy + (r - 1) * math.sin(a)], fill=(200, 200, 200, 255))
    return img


def main() -> None:
    root = os.path.join(os.path.dirname(__file__), "..", "android", "src", "main", "res")
    base = draw_base()
    for name, size in DENSITIES.items():
        out = os.path.join(root, f"mipmap-{name}")
        os.makedirs(out, exist_ok=True)
        base.resize((size, size), Image.NEAREST).save(os.path.join(out, "ic_launcher.png"))


if __name__ == "__main__":
    main()
