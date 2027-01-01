"""Snow Golem (F03) in 3D. blender -b --factory-startup -P f03_snow_golem.py -- <Knight.glb> <out folder>"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from troop import *

kit3d.PAINT.update({
    'sg_dark':    ('#272d3c', '#4a5468', '#76839c', '#98a6bf', 'clean'),
    'sg_deep':    ('#1a1f2b', '#363f52', '#58647c', '#76839c', 'clean'),
    'sg_pale':    ('#566072', '#8f98a7', '#c3cad4', '#e6ebf1', 'clean'),
    'sg_steel':   ('#5f6a7c', '#a0a9b8', '#d3d9e1', '#f4f7fa', 'clean'),
    'sg_crys':    ('#1c63b8', '#4aa8f5', '#b9e6ff', '#e8f8ff', 'ice'),
    'sg_eye':     ('#4aa8f5', '#8ad8ff', '#d6f4ff', '#ffffff', 'glow'),
    'sg_slit':    ('#0f131c', '#181e2c', '#212838', '#2a3346', 'plain'),
    'sg_blue':    ('#133f88', '#2467c4', '#4a8ee8', '#8ec2ff', 'clean'),
    'sg_cloth':   ('#133f88', '#2467c4', '#4789e0', '#80baff', 'cloth'),
    'sg_diam':    ('#52a8ee', '#9cd8ff', '#d8f3ff', '#ffffff', 'clean'),
    'sg_diam_in': ('#8ecdf8', '#c8ecff', '#ecfaff', '#ffffff', 'glow'),
})

T = start(7)


def boulder(name, c, r, mat, bone, seg=8, bevel=0.018, angle=25, seed=0, rot=None):
    """Chunky flat-faceted stone boulder with soft bevels."""
    rng = random.Random(seed)
    rows = [(0.58, -0.95), (1.00, -0.36), (0.98, 0.34), (0.56, 0.94)]
    v = []
    for k, (rad, z) in enumerate(rows):
        phase = 0.25 * (k % 2)
        for i in range(seg):
            a = 2 * pi * (i + phase) / seg
            w = 1.0 + rng.uniform(-0.08, 0.08)
            dz = rng.uniform(-0.04, 0.04)
            v.append((rad * w * cos(a), rad * w * sin(a), z + dz))
    f = [tuple(range(seg - 1, -1, -1)), tuple(range(3 * seg, 4 * seg))]
    for k in range(3):
        a0, b0 = k * seg, (k + 1) * seg
        for i in range(seg):
            j = (i + 1) % seg
            f.append((a0 + i, a0 + j, b0 + j, b0 + i))
    M = Matrix.Translation(c) @ (rot if rot else Matrix()) @ Matrix.Diagonal((*r, 1))
    return solid(name, v, f, mat, bone, M, bevel=bevel, angle=angle)


def crystal(name, base, dir_v, rx, ry, h, mat, bone, seg=6, bevel=0.008, angle=22, twist=0.0):
    """Faceted crystal prism emerging from base along dir_v (buried root avoids gaps)."""
    d = Vector(dir_v).normalized()
    rot = Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4() @ Matrix.Rotation(radians(twist), 4, 'Z')
    rows = [(0.78, -0.09), (0.96, 0.08 * h), (1.00, 0.54 * h)]
    v = []
    for rad, z in rows:
        for i in range(seg):
            a = 2 * pi * i / seg
            v.append((rad * rx * cos(a), rad * ry * sin(a), z))
    apex = len(v)
    v.append((0.0, 0.0, h))
    f = [tuple(range(seg - 1, -1, -1))]
    for k in range(2):
        a0, b0 = k * seg, (k + 1) * seg
        for i in range(seg):
            j = (i + 1) % seg
            f.append((a0 + i, a0 + j, b0 + j, b0 + i))
    a0 = 2 * seg
    for i in range(seg):
        j = (i + 1) % seg
        f.append((a0 + i, a0 + j, apex))
    M = Matrix.Translation(base) @ rot
    return solid(name, v, f, mat, bone, M, bevel=bevel, angle=angle)


def arch_shell(name, sections, mat, bone, bevel=0.016, angle=25):
    """Closed manifold thick curved shell through cross-section point loops."""
    K = len(sections)
    M = len(sections[0])
    v = [pt for sec in sections for pt in sec]
    f = []
    for k in range(K - 1):
        a0, b0 = k * M, (k + 1) * M
        for j in range(M):
            jn = (j + 1) % M
            f.append((a0 + j, a0 + jn, b0 + jn, b0 + j))
    if M == 8:
        caps = ((0, 1, 6, 7), (1, 2, 5, 6), (2, 3, 4, 5))
    elif M == 6:
        caps = ((0, 1, 4, 5), (1, 2, 3, 4))
    else:
        caps = (tuple(range(M)),)
    for q in caps:
        f.append(q)
        f.append(tuple((K - 1) * M + idx for idx in reversed(q)))
    return solid(name, v, f, mat, bone, bevel=bevel, angle=angle)


# ------------------------------------------------------------ head & crystal crest (centre z ~1.50)
lathe('neck', [(.25, 1.13), (.26, 1.24), (.24, 1.38), (.20, 1.44)], 'sg_deep', 'chest', 10, 1.08, 0.94, at=(0, 0.01, 0), angle=35)
boulder('headcore', (0, -0.01, 1.49), (0.30, 0.29, 0.26), 'sg_dark', 'head', seg=8, bevel=0.012, angle=28, seed=11)
boulder('cranium', (0, 0.03, 1.57), (0.305, 0.29, 0.215), 'sg_pale', 'head', seg=8, bevel=0.016, angle=25, seed=12)

# Dark eye slit band wrapping the front of the head (protected)
slit_sec = []
for i in range(7):
    t = i / 6.0
    x = mixf(-0.255, 0.255, t)
    ax = abs(x)
    yf = -0.326 + 1.42 * ax * ax
    yb = -0.175 + 0.65 * ax * ax
    dip = 0.018 * (1.0 - min(1.0, ax / 0.22))
    slit_sec.append([
        (x, yf, 1.432),
        (x, yf - 0.002, 1.540 - dip * 0.4),
        (x, yb, 1.545 - dip * 0.4),
        (x, yb, 1.428),
    ])
arch_shell('slit', slit_sec, 'sg_slit', 'head', bevel=0.0, angle=25)

# Two glowing light blue eyes inside the dark slit (protected)
for s in (-1, 1):
    erot = Matrix.Rotation(radians(-s * 16), 4, 'Z') @ Matrix.Rotation(radians(-s * 9), 4, 'Y')
    ball('eye', (s * 0.106, -0.324, 1.486), (0.058, 0.028, 0.031), 'sg_eye', 'head', seg=10, rings=6, rot=erot)

# Pale stone brow plate overhanging the eye slit (protected)
brow_sec = []
for i in range(7):
    t = i / 6.0
    x = mixf(-0.295, 0.295, t)
    ax = abs(x)
    k = min(1.0, ax / 0.295)
    yf = -0.384 + 1.38 * ax * ax
    yb = 0.06 - 0.14 * k * k
    z_bot = 1.524 + 0.032 * sin(pi * min(1.0, k * 1.15)) - 0.032 * (k ** 2.2)
    z_mid = z_bot + 0.092 + 0.015 * (1.0 - k)
    z_top = 1.715 - 0.090 * (k ** 1.7)
    brow_sec.append([
        (x, yf, z_bot),
        (x, yf + 0.032, z_mid),
        (x, mixf(yf, yb, 0.52), z_top),
        (x, yb, z_top - 0.035),
        (x, yb, z_bot + 0.010),
        (x, mixf(yf, yb, 0.20), z_bot - 0.004),
    ])
arch_shell('brow', brow_sec, 'sg_pale', 'head', bevel=0.014, angle=25)

# Heavy pale stone jaw and cheek plate (protected)
jaw_sec = []
for i in range(7):
    t = i / 6.0
    x = mixf(-0.305, 0.305, t)
    ax = abs(x)
    k = min(1.0, ax / 0.305)
    yf = -0.370 + 1.24 * ax * ax
    yb = -0.02 + 0.14 * (k ** 1.6)
    z_top = 1.448 - 0.014 * (1.0 - k) + 0.020 * (k ** 1.8)
    z_bot = 1.258 + 0.030 * (k ** 1.8)
    jaw_sec.append([
        (x, yf + 0.015, z_bot),
        (x, yf, mixf(z_bot, z_top, 0.55)),
        (x, yf + 0.008, z_top),
        (x, yb, z_top + 0.015),
        (x, yb, mixf(z_bot, z_top, 0.50)),
        (x, yb, z_bot + 0.010),
    ])
arch_shell('jaw', jaw_sec, 'sg_pale', 'head', bevel=0.014, angle=25)

# Stone collar socket around the crystal crest base
for s in (-1, 1):
    boulder('crest_rim', (s * 0.15, 0.02, 1.68), (0.14, 0.13, 0.075), 'sg_pale', 'head', seg=7, bevel=0.010, angle=25, seed=20 + s, rot=Matrix.Rotation(radians(s * 18), 4, 'Y'))

# Crystal crest: one big central blue crystal + two smaller flanking ones
crystal('crys_m', (0.0, -0.01, 1.64), (0.0, 0.07, 1.0), 0.148, 0.132, 0.58, 'sg_crys', 'head', seg=6, bevel=0.008, angle=22, twist=15)
for s in (-1, 1):
    crystal('crys_s', (s * 0.165, 0.00, 1.62), (s * 0.42, 0.12, 0.90), 0.090, 0.084, 0.36, 'sg_crys', 'head', seg=6, bevel=0.007, angle=22, twist=s * 22)

# ------------------------------------------------------------ barrel chest, collar, back & hips
lathe('chest_core', [(.32, .64), (.41, .78), (.46, .96), (.43, 1.15), (.33, 1.28)], 'sg_deep', 'chest', 10, 1.08, 0.92, angle=32)

# Broad pale stone gorget/collar framing the sunk head and jaw
collar_sec = []
for i in range(7):
    t = i / 6.0
    x = mixf(-0.345, 0.345, t)
    ax = abs(x)
    k = min(1.0, ax / 0.345)
    yf = -0.352 + 1.08 * ax * ax
    yb = -0.10 + 0.16 * k
    z_bot = 1.155 + 0.025 * k
    z_top = 1.335 - 0.018 * (1.0 - k)
    collar_sec.append([
        (x, yf + 0.022, z_bot),
        (x, yf, mixf(z_bot, z_top, 0.58)),
        (x, yf + 0.018, z_top),
        (x, yb, z_top + 0.012),
        (x, yb, z_bot + 0.010),
        (x, mixf(yf, yb, 0.35), z_bot - 0.005),
    ])
arch_shell('collar', collar_sec, 'sg_pale', 'chest', bevel=0.015, angle=25)

# Chunky barrel chest boulders
for s in (-1, 1):
    boulder('pec', (s * 0.20, -0.21, 1.05), (0.26, 0.23, 0.20), 'sg_dark', 'chest', seg=8, bevel=0.020, angle=25, seed=30 + s, rot=Matrix.Rotation(radians(s * 12), 4, 'Z'))
    boulder('rib', (s * 0.35, -0.02, 0.86), (0.20, 0.26, 0.21), 'sg_dark', 'chest', seg=8, bevel=0.018, angle=25, seed=35 + s)
boulder('belly', (0.0, -0.20, 0.80), (0.35, 0.24, 0.19), 'sg_dark', 'chest', seg=8, bevel=0.020, angle=25, seed=40)
boulder('back_u', (0.0, 0.25, 1.12), (0.45, 0.26, 0.27), 'sg_dark', 'chest', seg=8, bevel=0.022, angle=25, seed=41)
boulder('back_m', (0.0, 0.24, 0.83), (0.39, 0.22, 0.20), 'sg_dark', 'chest', seg=8, bevel=0.020, angle=25, seed=42)

# Hips / pelvis boulders
lathe('pelvis', [(.27, .37), (.34, .48), (.36, .62), (.32, .73)], 'sg_deep', 'hips', 10, 1.10, 0.88, angle=32)
boulder('belt_f', (0.0, -0.20, 0.56), (0.27, 0.18, 0.155), 'sg_dark', 'hips', seg=8, bevel=0.018, angle=25, seed=45)
boulder('belt_b', (0.0, 0.22, 0.56), (0.32, 0.19, 0.155), 'sg_dark', 'hips', seg=8, bevel=0.018, angle=25, seed=46)
for s in (-1, 1):
    boulder('hip', (s * 0.28, -0.02, 0.58), (0.175, 0.22, 0.165), 'sg_dark', 'hips', seg=8, bevel=0.016, angle=25, seed=50 + s)

# Small torn blue cloth behind the hip (sweeps slightly behind the right hip so it peeks out in front 3/4 view)
def cloth_fn(u, v):
    x = mixf(-0.46, 0.22, u) * mixf(0.72, 1.18, v) - 0.14 * (v ** 1.15)
    y = 0.23 + 0.06 * (1.0 - (2 * u - 1) ** 2) + 0.34 * (v ** 1.15) + 0.045 * sin(u * pi * 3.0) * v
    tear = 0.08 * (v ** 1.6) * (0.55 * sin(u * pi * 5.0 + 0.4) - 0.45 * cos(u * pi * 2.0))
    z = 0.72 - 0.36 * v + tear + 0.03 * (u - 0.5) ** 2 * v
    return Vector((x, y, z))

patch('cloth', cloth_fn, 10, 6, 0.046, 'sg_cloth',
      lambda co: {'hips': 1.0 - 0.25 * max(0.0, min(1.0, (co.z - 0.58) / 0.12)),
                  'chest': 0.25 * max(0.0, min(1.0, (co.z - 0.58) / 0.12))},
      angle=55)

# ------------------------------------------------------------ very large pale grey angular shoulder plates
for s in (-1, 1):
    y_stations = (-0.34, -0.22, -0.06, 0.10, 0.24, 0.34)
    sh_sec = []
    for y in y_stations:
        t = (y + 0.34) / 0.68
        env = sin(pi * mixf(0.14, 0.88, t))
        flare = mixf(0.79, 0.96, env)
        z_in = mixf(1.40, 1.51, env)
        z_pk = mixf(1.50, 1.63, env)
        z_md = mixf(1.36, 1.49, env)
        z_ou = mixf(1.12, 1.25, env)
        sh_sec.append([
            (s * 0.26, y, z_in),
            (s * (0.46 + 0.04 * env), y, z_pk),
            (s * (0.68 + 0.08 * env), y, z_md),
            (s * flare, y, z_ou),
            (s * (flare - 0.10), y, z_ou - 0.045),
            (s * (0.63 + 0.06 * env), y, z_md - 0.145),
            (s * (0.45 + 0.03 * env), y, z_pk - 0.175),
            (s * 0.26, y, z_in - 0.165),
        ])
    arch_shell('sh_plate', sh_sec, 'sg_pale', 'chest', bevel=0.022, angle=25)

    # Raised upper beveled armor cap on each shoulder plate
    cap_sec = []
    for y in (-0.21, -0.07, 0.09, 0.22):
        t = (y + 0.21) / 0.43
        env = sin(pi * mixf(0.16, 0.84, t))
        cap_sec.append([
            (s * 0.34, y, mixf(1.49, 1.57, env)),
            (s * 0.52, y, mixf(1.55, 1.67, env)),
            (s * 0.72, y, mixf(1.44, 1.54, env)),
            (s * 0.69, y, mixf(1.36, 1.45, env)),
            (s * 0.51, y, mixf(1.46, 1.56, env)),
            (s * 0.34, y, mixf(1.41, 1.49, env)),
        ])
    arch_shell('sh_trim', cap_sec, 'sg_steel', 'chest', bevel=0.014, angle=25)

# ------------------------------------------------------------ thick dark blue-grey arms, boulder forearms & fists
for s, k in ((1, 'l'), (-1, 'r')):
    UA, LA, H = 'upperarm.' + k, 'lowerarm.' + k, 'hand.' + k
    X = Matrix.Rotation(radians(90 * s), 4, 'Y')
    boulder('sh_ball', (s * 0.32, 0.0, 1.11), (0.225, 0.225, 0.215), 'sg_dark', UA, seg=8, bevel=0.016, angle=25, seed=60 + s)
    boulder('bicep', (s * 0.42, 0.0, 1.10), (0.175, 0.195, 0.185), 'sg_dark', UA, seg=8, bevel=0.015, angle=25, seed=62 + s)
    boulder('elb', (s * 0.47, 0.0, 1.105), (0.155, 0.175, 0.165), 'sg_deep', LA, seg=7, bevel=0.0, angle=35, seed=64 + s)
    boulder('fore_a', (s * 0.62, 0.0, 1.107), (0.215, 0.230, 0.215), 'sg_dark', LA, seg=8, bevel=0.020, angle=25, seed=66 + s)
    boulder('fore_top', (s * 0.63, 0.08, 1.19), (0.145, 0.145, 0.120), 'sg_dark', LA, seg=7, bevel=0.014, angle=25, seed=68 + s)
    lathe('cuff', [(.165, .71), (.202, .735), (.202, .795), (.165, .82)], 'sg_pale', LA, 8, 1.0, 1.0, at=(0, 0, 1.107), rot=X, bevel=0.014, angle=25)
    boulder('fist', (s * 0.87, -0.02, 1.095), (0.205, 0.215, 0.205), "sg_dark", H, seg=8, bevel=0.016, angle=25, seed=70 + s)
    boulder('knuckle', (s * 0.92, -0.095, 1.055), (0.115, 0.105, 0.088), 'sg_dark', H, seg=7, bevel=0.0, angle=30, seed=72 + s)
    boulder('thumb', (s * 0.83, -0.145, 1.13), (0.075, 0.085, 0.075), 'sg_dark', H, seg=7, bevel=0.0, angle=30, seed=74 + s)

# Blue crystal set in the right forearm (in stance: outer-top-front face)
crot = Vector((0, 0, 1)).rotation_difference(Vector((-0.22, 0.76, 0.62)).normalized()).to_matrix().to_4x4()
boulder('crys_sock', (-0.61, 0.15, 1.18), (0.118, 0.095, 0.085), 'sg_pale', 'lowerarm.r', seg=7, bevel=0.010, angle=25, seed=78, rot=crot)
crystal('fore_crys', (-0.60, 0.11, 1.155), (-0.22, 0.76, 0.62), 0.096, 0.086, 0.275, 'sg_crys', 'lowerarm.r', seg=6, bevel=0.007, angle=22, twist=12)

# ------------------------------------------------------------ short thick legs with block feet
for s, k in ((1, 'l'), (-1, 'r')):
    x = s * 0.185
    boulder('thigh', (x, 0.0, 0.44), (0.180, 0.198, 0.182), 'sg_dark', 'upperleg.' + k, seg=8, bevel=0.018, angle=25, seed=80 + s)
    boulder('shin', (x, -0.02, 0.235), (0.188, 0.205, 0.158), 'sg_dark', 'lowerleg.' + k, seg=8, bevel=0.018, angle=25, seed=82 + s)
    boulder('knee', (x, -0.155, 0.295), (0.125, 0.095, 0.105), 'sg_pale', 'lowerleg.' + k, seg=7, bevel=0.012, angle=25, seed=84 + s)
    # Chunky flat-bottomed block foot resting at z=0
    fv = [
        (x - 0.165, -0.305, 0.00), (x + 0.165, -0.305, 0.00), (x + 0.175, 0.145, 0.00), (x - 0.175, 0.145, 0.00),
        (x - 0.145, -0.275, 0.135), (x + 0.145, -0.275, 0.135), (x + 0.165, 0.135, 0.205), (x - 0.165, 0.135, 0.205),
    ]
    ff = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    solid('foot', fv, ff, 'sg_dark', 'foot.' + k, bevel=0.024, angle=25)

# the whole shield stands .15 in front of the fist, so the fist never comes through it
SH3 = T.SH @ Matrix.Translation((0, -.19, .04)) @ Matrix.Scale(1.14, 4)
# ------------------------------------------------------------ large kite shield on left arm (bone 'handslot.l', SH3 space)
SCX, SCZ = 0.09, -0.05
SH_HALF = [
    (0.000,  0.480),
    (0.130,  0.430),
    (0.270,  0.380),
    (0.365,  0.320),
    (0.380,  0.180),
    (0.360,  0.010),
    (0.300, -0.160),
    (0.200, -0.320),
    (0.090, -0.425),
    (0.000, -0.480),
]


def sh_y(x):
    dx = (x - SCX) / 0.38
    return 0.085 * dx * dx


def sh_ring(sx, sz, z_off=0.0):
    right = [(SCX + sx * x, SCZ + sz * z + z_off) for x, z in SH_HALF]
    left = [(SCX - sx * x, SCZ + sz * z + z_off) for x, z in SH_HALF[-2:0:-1]]
    return right + left


def shield_slab(name, sx, sz, z_off, dy_front, dy_back, mat, bevel=0.0, angle=28):
    n = len(SH_HALF)
    v = []
    # Front: center spine (0..n-1), right (n..2n-3), left (2n-2..3n-5)
    def add_layer(dy):
        base = len(v)
        c_pts = [(SCX, sh_y(SCX) + dy, SCZ + sz * z + z_off) for _, z in SH_HALF]
        r_pts = [(SCX + sx * x, sh_y(SCX + sx * x) + dy, SCZ + sz * z + z_off) for x, z in SH_HALF[1:-1]]
        l_pts = [(SCX - sx * x, sh_y(SCX - sx * x) + dy, SCZ + sz * z + z_off) for x, z in SH_HALF[1:-1]]
        v.extend(c_pts + r_pts + l_pts)
        ci = [base + i for i in range(n)]
        ri = [None] + [base + n + i for i in range(n - 2)] + [None]
        li = [None] + [base + 2 * n - 2 + i for i in range(n - 2)] + [None]
        return ci, ri, li

    fc, fr, fl = add_layer(dy_front)
    bc, br, bl = add_layer(dy_back)
    f = []
    for c, r, l, rev in ((fc, fr, fl, False), (bc, br, bl, True)):
        tris = [
            (c[0], r[1], c[1]), (c[0], c[1], l[1]),
            (c[n - 2], r[n - 2], c[n - 1]), (l[n - 2], c[n - 2], c[n - 1]),
        ]
        quads = []
        for i in range(1, n - 2):
            quads.append((c[i], r[i], r[i + 1], c[i + 1]))
            quads.append((l[i], c[i], c[i + 1], l[i + 1]))
        for face in tris + quads:
            f.append(tuple(reversed(face)) if rev else face)
    ring_f = [fc[0]] + [fr[i] for i in range(1, n - 1)] + [fc[n - 1]] + [fl[i] for i in range(n - 2, 0, -1)]
    ring_b = [bc[0]] + [br[i] for i in range(1, n - 1)] + [bc[n - 1]] + [bl[i] for i in range(n - 2, 0, -1)]
    m = len(ring_f)
    for j in range(m):
        jn = (j + 1) % m
        f.append((ring_f[j], ring_f[jn], ring_b[jn], ring_b[j]))
    return solid(name, v, f, mat, 'handslot.l', SH3, bevel=bevel, angle=angle)


# Solid dark backing + stout grip connecting cleanly to hand.l
shield_slab('sh_back', 0.995, 0.995, 0.0, 0.025, 0.095, 'sg_deep', bevel=0.012, angle=28)
prism('sh_grip', [(-0.125, -0.055), (0.075, -0.055), (0.075, 0.125), (-0.125, 0.125)], 0.06, 0.33, 'sg_dark', 'handslot.l', SH3, bevel=0.010)

# Thick pale steel bevelled rim (closed 4-loop ring framing the recessed blue field)
rim_loops = [
    (1.000, 1.000, 0.000,  0.055),
    (0.955, 0.960, 0.000, -0.048),
    (0.815, 0.835, 0.005, -0.048),
    (0.770, 0.790, 0.005,  0.015),
]
rv, rf = [], []
N_RIM = 2 * len(SH_HALF) - 2
for sx, sz, zo, dy in rim_loops:
    for px, pz in sh_ring(sx, sz, zo):
        rv.append((px, sh_y(px) + dy, pz))
for r in range(4):
    a0, b0 = r * N_RIM, ((r + 1) % 4) * N_RIM
    for j in range(N_RIM):
        jn = (j + 1) % N_RIM
        rf.append((a0 + j, a0 + jn, b0 + jn, b0 + j))
solid('sh_rim', rv, rf, 'sg_steel', 'handslot.l', SH3, bevel=0.0, angle=22)

# Blue shield field tucked cleanly inside the inner steel rim lip
shield_slab('sh_field', 0.800, 0.820, 0.005, -0.008, 0.030, 'sg_blue', bevel=0.0, angle=35)

# Light ice-blue diamond outline (protected)
DCZ = SCZ + 0.035
diam_outer = [(SCX, DCZ + 0.215), (SCX + 0.160, DCZ), (SCX, DCZ - 0.215), (SCX - 0.160, DCZ)]
diam_inner = [(SCX, DCZ + 0.130), (SCX + 0.096, DCZ), (SCX, DCZ - 0.130), (SCX - 0.096, DCZ)]
dv, df = [], []
for pts, dy in ((diam_outer, 0.004), (diam_outer, -0.036), (diam_inner, -0.036), (diam_inner, 0.004)):
    for px, pz in pts:
        dv.append((px, sh_y(px) + dy, pz))
for r in range(4):
    a0, b0 = r * 4, ((r + 1) % 4) * 4
    for j in range(4):
        jn = (j + 1) % 4
        df.append((a0 + j, a0 + jn, b0 + jn, b0 + j))
solid('sh_diam_out', dv, df, 'sg_diam', 'handslot.l', SH3, bevel=0.005, angle=25)

# Small bright ice-blue diamond in the middle (protected)
d_mid = [(SCX, DCZ + 0.068), (SCX + 0.050, DCZ), (SCX, DCZ - 0.068), (SCX - 0.050, DCZ)]
mv, mf = [], []
for dy in (0.004, -0.042):
    for px, pz in d_mid:
        mv.append((px, sh_y(px) + dy, pz))
mf = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
solid('sh_diam_in', mv, mf, 'sg_diam_in', 'handslot.l', SH3, bevel=0.004, angle=25)

finish(
    T,
    'F03',
    pose=dict(
        drop=0.10,
        legs=(14, -5, 5),
        chest=10,
        head=-8,
        weapon=None,
        shield=((0.25, -0.95, 0.1), (0, 0, 1)),
        aims=[
            ('upperarm.r', (-0.82, -0.12, -0.56), 0.02),
            ('lowerarm.r', (0.08, -0.88, -0.46), 0.03),
            ('hand.r', (0.22, -0.88, -0.42), 0),
            ('upperarm.l', (0.65, -0.45, -0.60), 0.02),
            ('lowerarm.l', (0.15, -0.95, -0.10), 0),
            ('hand.l', (0.15, -0.95, -0.10), 0),
        ],
    ),
    clips=dict(Attack='Unarmed_Melee_Attack_Punch_A', Walk='Walking_C'),
    mirror=False,
    protect=('slit', 'eye', 'brow', 'jaw', 'sh_diam_out', 'sh_diam_in'),
)
