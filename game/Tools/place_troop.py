"""Puts a cut-out troop picture (transparent PNG) into the game: same base size and place for every troop.
Use: python3 game/Tools/place_troop.py <cutout.png> <id> <tier>   e.g. g02 1. Needs Pillow."""
import sys
from PIL import Image
SIZE, BASE_W, BOTTOM = 1024, 624, 1010
src, uid, tier = sys.argv[1:4]
im = Image.open(src).convert('RGBA')
if im.size != (SIZE, SIZE):
    im = im.resize((SIZE, SIZE), Image.LANCZOS)
im.putalpha(im.getchannel('A').point(lambda v: 0 if v < 14 else v))   # faint dirt from the cut-out
a = im.getchannel('A').point(lambda v: 255 if v > 128 else 0)
low = a.getbbox()[3]
l, _, r, _ = a.crop((0, low - 90, SIZE, low - 25)).getbbox()   # the stone base, not capes or grass
s = BASE_W / (r - l)
im = im.resize((round(SIZE * s),) * 2, Image.LANCZOS)
out = Image.new('RGBA', (SIZE, SIZE), (0, 0, 0, 0))
out.paste(im, (round(SIZE / 2 - (l + r) / 2 * s), round(BOTTOM - low * s)))
b = out.getchannel('A').getbbox()
if b[0] <= 1 or b[1] <= 1 or b[2] >= SIZE - 1:
    print('WARNING: touches the edge', b)
out.save('game/Assets/Resources/Painted/Units/%s_%s.png' % (uid, tier))
print(uid, tier, 'scale %.2f' % s, b)
