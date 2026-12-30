#!/usr/bin/env python3
"""Google Play feature graphic (1024x500) from the game's own painted pictures: build_feature.py OUT.png"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
R = Path(__file__).resolve().parents[1] / "Assets/Resources"
W, H, TOP, FADE = 1024, 500, 118, 60
field = Image.open(R / "Painted/Ground/field_meadow.png").convert("RGB")
field = field.resize((W, round(field.height * W / field.width)), Image.LANCZOS)
sky = field.resize((W, 1), Image.BOX, box=(0, 0, W, 3)).resize((1, 1), Image.BOX).getpixel((0, 0))
im = Image.new("RGB", (W, H), sky)
mask = Image.new("L", field.size, 255)
for y in range(FADE):
    mask.paste(round(255 * y / FADE), (0, y, W, y + 1))
im.paste(field, (0, TOP), mask)
for name, height, x, y in (("f02", 185, 110, 480), ("f01", 195, 265, 492), ("e01", 195, 760, 492), ("e03", 190, 915, 480)):
    u = Image.open(R / f"Painted/Units/{name}_1.png").convert("RGBA")
    u = u.crop(u.getbbox())
    u = u.resize((round(u.width * height / u.height), height), Image.LANCZOS)
    im.paste(u, (x - u.width // 2, y - height), u)
d = ImageDraw.Draw(im)
font = ImageFont.truetype(str(R / "Fonts/Title.ttf"), 100)
a, b, r, _ = d.textbbox((0, 0), "Idle Merge Siege", font=font, stroke_width=6)
d.text(((W - r - a) // 2, 14 - b), "Idle Merge Siege", "#ffedb9", font=font, stroke_width=6, stroke_fill="#08282c")
im.save(sys.argv[1])
