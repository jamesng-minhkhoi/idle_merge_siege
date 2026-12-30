"""Final icon files from the Blender renders: python3 game/Tools/build_icon.py RENDER_DIR
RENDER_DIR holds icon_full.png and icon_fg.png from game/ArtSource/store/icon.py."""
import pathlib, sys
from PIL import Image, ImageEnhance
R = pathlib.Path(sys.argv[1]); O = pathlib.Path("game/Assets/IMS/Icon"); C = pathlib.Path("Idle_Merge_Siege_Handoff/creative/icon")
def lift(im): return ImageEnhance.Contrast(ImageEnhance.Color(im).enhance(1.28)).enhance(1.10)
full = lift(Image.open(R / "icon_full.png").convert("RGB"))
glow = Image.new("RGB", full.size, (120, 232, 214)); m = Image.new("L", (256, 256)); p = m.load()
for y in range(256):
    for x in range(256): p[x, y] = int(max(0, 1 - ((x - 108) ** 2 + (y - 88) ** 2) ** .5 / 130) ** 1.5 * 120)
fg = Image.open(R / "icon_fg.png").convert("RGBA")
# the glow lies on the wall only: teal pixels, not the figure
r, g, b = full.split(); wall = Image.eval(Image.merge("RGB", (r, g, b)).convert("HSV").split()[0], lambda h: 255 if 105 < h < 150 else 0)
full = Image.composite(glow, full, Image.composite(m.resize(full.size), Image.new("L", full.size), wall))
full.save(O / "icon_1024.png"); full.save(C / "ios_1024.png"); full.resize((512, 512), Image.LANCZOS).save(C / "play_512.png")
f = fg.resize((432, 432), Image.LANCZOS); rgb = lift(f.convert("RGB")); rgb.putalpha(f.split()[3])
bg = Image.new("RGB", (432, 432)); q = bg.load()
for y in range(432):
    for x in range(432):
        d = min(1, ((x - 190) ** 2 + (y - 180) ** 2) ** .5 / 320); q[x, y] = tuple(int(a + (z - a) * d) for a, z in zip((92, 204, 192), (22, 98, 104)))
for d in (O, C): rgb.save(d / "android_fg_432.png"); bg.save(d / "android_bg_432.png")
