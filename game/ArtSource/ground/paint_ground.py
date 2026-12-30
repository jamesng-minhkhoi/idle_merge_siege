# Paints the battlefield ground, one picture per region. World x -5.6..5.6, z -9.5..14.5 (top of the picture).
# The camera looks down at 50 degrees without perspective, so a picture pixel is about a phone pixel.
# Run: python paint_ground.py OUTDIR [region ...]
import math, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
W, H, SS = 2048, 3072, 2
X0, X1, Z0, Z1 = -5.6, 5.6, -9.5, 14.5
hexc = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
REGIONS = {
    # grass dark, mid, light, tip; dirt dark, mid, light; gravel, gravel light; water deep, mid, foam; stone dark, light; flowers
    'meadow': dict(g=('4F7038', '638843', '789C4C', '9DBB5E'), d=('6E4D32', '94694A', 'AB7F58'), p=('8C7355', 'A18765'), w=('2F7F86', '49A3A2', 'BFE6D6'), s=('77705F', 'B3A88F'), f=('F4EBD2', 'F2C14E', 'E98B6B')),
    'autumn': dict(g=('7A6A2E', '998338', 'B59A42', 'D6B95A'), d=('5F4230', '835B40', '9C7150'), p=('7C6550', '947B60'), w=('33667A', '4C8A9A', 'C6E2DD'), s=('6E655B', 'A99C8A'), f=('E0763A', 'C94F33', 'F2C14E')),
    'snow': dict(g=('9FB6C4', 'BED0D8', 'D9E5E8', 'F4F8F6'), d=('66574F', '88766A', 'A28F80'), p=('7F7C7C', '9A9694'), w=('3C7FA6', '6CB0CE', 'E9F6F8'), s=('6F7886', 'A9B4BF'), f=('7FA9C9', 'F7FBFB', 'C24F4A')),
    'ember': dict(g=('6B4436', '855644', '9E6A50', 'BE8763'), d=('43302C', '5C423A', '73554A'), p=('66534B', '7E685D'), w=('B53A1E', 'EE7A2B', 'FFD873'), s=('4C4342', '857672'), f=('F2A13E', 'E0562B', 'FFD873')),
}
def noise(rng, cells, octaves=3):
    out = np.zeros((H, W), np.float32); amp = 1.0; tot = 0
    for o in range(octaves):
        c = cells * 2 ** o
        small = Image.fromarray((rng.random((int(c * H / W) + 3, c + 3)) * 255).astype(np.uint8))
        out += amp * np.asarray(small.resize((W, H), Image.BICUBIC), np.float32) / 255; tot += amp; amp *= .5
    return out / tot - .5
def paint(name, out):
    C = REGIONS[name]; rng = np.random.default_rng(20261230 + len(name)); rnd = np.random.default_rng(5)
    col = {k: [np.array(hexc(v), np.float32) for v in vs] for k, vs in C.items()}
    xs = np.linspace(X0, X1, W, dtype=np.float32)[None, :]; zs = np.linspace(Z1, Z0, H, dtype=np.float32)[:, None]
    X = np.broadcast_to(xs, (H, W)); Z = np.broadcast_to(zs, (H, W))
    n1, n2, n3 = noise(rng, 7), noise(rng, 22), noise(rng, 90, 2)
    step = lambda v, w=.012: np.clip(v / w + .5, 0, 1)[..., None]
    img = np.empty((H, W, 3), np.float32); img[:] = col['g'][1]
    mix = lambda a, c, m: a + (c - a) * m
    img = mix(img, col['g'][2], step(n1 + .25 * n2 - .06) * .75)
    img = mix(img, col['g'][0], step(-n1 + .3 * n2 - .08) * .7)
    img = mix(img, col['g'][0], step(n2 + .4 * n3 - .19) * .35)
    # darker towards the sides and behind the fort
    edge = np.clip((np.abs(X) - 2.9) / 2.4, 0, 1)
    wood = step((Z - 6.3) + n2 * 2.2, .10)[..., 0]
    img = mix(img, col['g'][0] * .82, (np.maximum(edge * .55, wood * .75))[..., None])
    def rrect(cx, cz, hx, hz, r):
        qx = np.abs(X - cx) - hx + r; qz = np.abs(Z - cz) - hz + r
        return -(np.hypot(np.maximum(qx, 0), np.maximum(qz, 0)) + np.minimum(np.maximum(qx, qz), 0) - r)
    cx = .10 * np.sin(Z * .55); wob = n2 * .55 + n3 * .10
    road = (.98 + .22 * np.clip((-Z - 4.6) / 3, 0, 1) + wob) - np.abs(X - cx)
    road = np.where(Z > 4.9, -1, road)
    court = rrect(0, 4.15, 2.9, .75, .5) + wob * .8
    camp = rrect(0, -4.45, 1.95, .95, .45) + wob * .7
    field = np.maximum(rrect(0, 2.15, 2.98, 1.56, .40), rrect(0, -2.15, 2.98, 1.56, .40)) + wob * .45
    dirt = np.maximum(road, court)
    rim = col['g'][0] * .72
    for d, base, light in ((dirt, col['d'][1], col['d'][2]), (np.maximum(field, camp), col['p'][0], col['p'][1])):
        img = mix(img, rim, step(d + .055) * .85)
        img = mix(img, base, step(d))
        img = mix(img, light, step(d - .10 + n2 * .9 - .05) * step(n1 + n2 * .7 + .02) * .8)
        img = mix(img, base * .82, step(d) * step(.05 - d, .05) * .75)
        img = mix(img, base * .88, step(d) * step(n3 + .5 * n2 - .17, .03) * .6)
    ruts = np.minimum(np.abs(np.abs(X - cx) - .46), 9)
    rutm = step(.075 + n3 * .12 - ruts) * step(road) * ((Z < -5.5)[..., None])
    img = mix(img, col['d'][0], rutm * .55)
    # brook between the two armies, with a stony bank
    zc = .10 * np.sin(X * 1.15 + .6) + .05 * np.sin(X * 2.9)
    wid = .36 + .05 * np.sin(X * 1.7 + 1) + n3 * .10
    b = wid - np.abs(Z - zc)
    img = mix(img, col['d'][0] * .85, step(b + .17 + n2 * .16))
    img = mix(img, col['s'][0], step(b + .10 + n3 * .22) * .55)
    img = mix(img, col['w'][0], step(b))
    img = mix(img, col['w'][1], step(b - .09 + n3 * .10))
    flow = np.sin((Z - zc) * 34 + np.sin(X * 3.1) * 1.3 + n2 * 9) * np.sin(X * 2.3 + n1 * 9)
    img = mix(img, col['w'][2], step(b - .05) * step(flow - .80, .06) * .75)
    img = mix(img, col['w'][2], step(b) * step(.035 - b, .02) * .8)
    # soft shade under slabs, fort and walls
    sh = np.zeros((H, W), np.float32)
    cells = [((c - 1.5) * 1.38, z) for z in (1.45, 2.85, -1.45, -2.85) for c in range(4)] + [(-.8, -4.45), (.8, -4.45)]
    for x, z in cells: sh = np.maximum(sh, np.clip((rrect(x + .03, z - .05, .69, .68, .10) + .13) / .16, 0, 1))
    sh = np.maximum(sh, np.clip((rrect(0, 4.9, 5.6, 1.0, .3) + .3) / .5, 0, 1) * .8)
    img = img * (1 - .34 * sh[..., None]) + np.array((38, 26, 40), np.float32) * (.34 * sh[..., None]) * .6
    base = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).resize((W * SS, H * SS), Image.BICUBIC)
    D = ImageDraw.Draw(base)
    px = lambda x, z: ((x - X0) / (X1 - X0) * W * SS, (Z1 - z) / (Z1 - Z0) * H * SS)
    at = lambda F, x, z: F[min(H - 1, max(0, int((Z1 - z) / (Z1 - Z0) * H))), min(W - 1, max(0, int((x - X0) / (X1 - X0) * W)))]
    solid = np.maximum(np.maximum(dirt, np.maximum(field, camp)), b + .15)
    T = lambda c, k=1.0: tuple(int(max(0, min(255, v * k))) for v in c)
    def tuft(x, z, s, dark, light):
        X_, Y_ = px(x, z); s *= SS
        n = int(rnd.integers(4, 7))
        D.ellipse([X_ - 15 * s, Y_ - 5 * s, X_ + 15 * s, Y_ + 5 * s], fill=T(dark, .92))
        for i in range(n):
            a = (i / (n - 1) - .5) * 1.7 + rnd.uniform(-.12, .12); L = (22 - abs(a) * 7) * s * rnd.uniform(.8, 1.15); bx = X_ + (i / (n - 1) - .5) * 18 * s
            tx, ty = bx + math.sin(a) * L, Y_ - math.cos(a) * L; w = 3.4 * s
            D.polygon([(bx - w, Y_ + 1 * s), (tx, ty), (bx + w, Y_ + 1 * s)], fill=T(light if i % 2 == 0 else (dark * .35 + light * .65)))
    def stone(x, z, r):
        X_, Y_ = px(x, z); r *= SS; k = int(rnd.integers(5, 8)); a0 = rnd.uniform(0, 6)
        P = [(X_ + math.cos(a0 + i * math.tau / k) * r * rnd.uniform(.85, 1.15), Y_ + math.sin(a0 + i * math.tau / k) * r * .72 * rnd.uniform(.85, 1.1)) for i in range(k)]
        D.polygon([(p + 2 * SS, q + 4 * SS) for p, q in P], fill=T(col['g'][0], .55)); D.polygon(P, fill=T(col['s'][0]))
        D.polygon([(X_ + (p - X_) * .72 - r * .10, Y_ + (q - Y_) * .62 - r * .20) for p, q in P], fill=T(col['s'][1]))
    items = []
    for _ in range(5200):
        x, z = rnd.uniform(X0, X1), rnd.uniform(Z0, Z1); s = at(solid, x, z); e = abs(s)
        if s > -.03: continue
        keep = .30 if e > .35 else .95
        if at(n1, x, z) > .03: keep += .16
        if rnd.random() < keep * .62: items.append((z, 'tuft', x, rnd.uniform(.62, 1.15) * (1.12 if e < .3 else 1)))
    for _ in range(420):
        x, z = rnd.uniform(X0, X1), rnd.uniform(Z0, Z1); s = at(solid, x, z)
        if s < -.12 and rnd.random() < .55:
            for _k in range(int(rnd.integers(2, 6))): items.append((z + rnd.uniform(-.14, .14), 'flower', x + rnd.uniform(-.2, .2), rnd.uniform(.8, 1.25)))
    for _ in range(900):
        x, z = rnd.uniform(X0, X1), rnd.uniform(Z0, 5); s = max(at(dirt, x, z), at(np.maximum(field, camp), x, z)); q = at(b, x, z)
        if -.16 < q < -.02 and rnd.random() < .9: items.append((z, 'stone', x, rnd.uniform(8, 17)))
        elif q < -.2 and 0 < s < .22 and rnd.random() < .5: items.append((z, 'stone', x, rnd.uniform(4, 10)))
        elif q < -.2 and s > .2 and rnd.random() < .16: items.append((z, 'stone', x, rnd.uniform(3, 7)))
    items.sort(key=lambda t: -t[0])
    fl = [np.array(c) for c in col['f']]
    for z, k, x, s in items:
        if k == 'tuft':
            dk = np.clip((abs(x) - 2.9) / 2.4, 0, 1) * .25 + (.22 if z > 6.3 else 0)
            light = col['g'][3] if rnd.random() < .35 else col['g'][2]
            tuft(x, z, s, col['g'][0] * (1 - dk), light * (1 - dk))
        elif k == 'stone': stone(x, z, s)
        else:
            X_, Y_ = px(x, z); r = 5.2 * SS * s; c = fl[int(abs(math.sin(x * 1.3 + z * .7)) * 2.99)]
            D.ellipse([X_ - r, Y_ - r * .5 + 5 * SS, X_ + r, Y_ + r * .9 + 5 * SS], fill=T(col['g'][0], .8))
            for i in range(5): a = i * math.tau / 5 + x; D.ellipse([X_ + math.cos(a) * r * .8 - r * .62, Y_ + math.sin(a) * r * .65 - r * .55, X_ + math.cos(a) * r * .8 + r * .62, Y_ + math.sin(a) * r * .65 + r * .55], fill=T(c))
            D.ellipse([X_ - r * .42, Y_ - r * .38, X_ + r * .42, Y_ + r * .38], fill=T(fl[1], .92))
    base.resize((W, H), Image.LANCZOS).save(f'{out}/ground_{name}.png')
for r in (sys.argv[2:] or REGIONS): paint(r, sys.argv[1])
