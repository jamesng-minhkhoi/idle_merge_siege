#!/usr/bin/env python3
"""Copies the rendered interface parts into the game and makes one soft shadow for each.
Usage: build_ui.py PARTS_DIR [BITS_DIR]   (needs Pillow)
Shadow file <name>_s.png: blurred outline at a quarter of the size, with PAD of the longer side added on every edge."""
import pathlib, sys
from PIL import Image, ImageFilter

OUT = pathlib.Path(__file__).resolve().parents[1] / "Assets/Resources/UI"
PAD = 0.10          # same number as UiKit.ShadowPad
NO_SHADOW = ("scene_table", "seal_seg_", "scales_front", "health_bar", "bit_")
WITH_SHADOW = ("bit_check_badge",)
SKIP = ("outline", "container_mini_case_looks_", "look_preview")

def shadow(im: Image.Image, big: bool) -> Image.Image:
    w, h = im.size
    pad = round(max(w, h) * PAD)
    a = Image.new("L", (w + 2 * pad, h + 2 * pad), 0)
    a.paste(im.getchannel("A"), (pad, pad))
    a = a.resize((max(1, a.width // 4), max(1, a.height // 4)), Image.BILINEAR)
    a = a.filter(ImageFilter.GaussianBlur(min(pad / 4 / 2.6, 7.0 if big else 3.5)))
    out = Image.new("RGBA", a.size, (26, 18, 12, 0))
    out.putalpha(a)
    return out

def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    wanted = set()
    for d in sys.argv[1:]:
        for p in sorted(pathlib.Path(d).glob("*.png")):
            if p.name.startswith(SKIP):
                continue
            im = Image.open(p).convert("RGBA")
            if p.name == "container_crate.png":  # its rendered ground shadow ends in a visible edge
                im.putalpha(im.getchannel("A").point(lambda v: max(0, (v - 70) * 255 // 185)))
            im.save(OUT / p.name, optimize=True); wanted.add(p.name)
            if not p.name.startswith(NO_SHADOW) or p.stem in WITH_SHADOW:
                s = shadow(im, p.name.startswith("container_"))
                s.save(OUT / (p.stem + "_s.png"), optimize=True); wanted.add(p.stem + "_s.png")
    for old in OUT.glob("*.png"):
        if old.name not in wanted:
            print("not made by this run:", old.name)
    print(len(wanted), "files,", sum(f.stat().st_size for f in OUT.glob("*.png")) // 1024, "KB")

main()
