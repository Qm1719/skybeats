"""Regenerate Assets/bg/Shore30x60_BG.png (30x60 tiles of Shore_4). Requires Pillow.

Texture is 480x960 px (16px tiles). Import uses spritePixelsToUnits=96 so world size is 5x10
units — matches a 9:18 view with orthographic size 5 (visible height 10, width 5).
"""
from pathlib import Path

try:
    from PIL import Image
except ImportError:
    raise SystemExit("pip install Pillow")

ROOT = Path(__file__).resolve().parents[1]
shore = ROOT / "Assets" / "bg" / "miniworldsprites" / "MiniWorldSprites" / "Ground" / "Shore.png"
out = ROOT / "Assets" / "bg" / "Shore30x60_BG.png"

TILE, SX, SY, TW, TH = 16, 64, 0, 30, 60

im = Image.open(shore).convert("RGBA")
W, H = im.size


def unity_crop_to_pil_box(x, y, w, h):
    top = H - (y + h)
    left = x
    return (left, top, left + w, top + h)


tile = im.crop(unity_crop_to_pil_box(SX, SY, TILE, TILE))
canvas = Image.new("RGBA", (TW * TILE, TH * TILE))
for ty in range(TH):
    for tx in range(TW):
        canvas.paste(tile, (tx * TILE, ty * TILE))

canvas.save(out, "PNG")
print("Wrote", out, canvas.size)
