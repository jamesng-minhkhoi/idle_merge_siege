"""Frost Witch (F02) in 3D, rank 1.
Run: blender -b --factory-startup -P f02_frost_witch.py -- <Knight.glb> <out folder>"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from troop import *
import kit3d

kit3d.PAINT.update({
    'robe':         ('#1b3f8e', '#2f6fd0', '#5b9bf0', '#8ec4ff', 'cloth'),
    'robe_lt':      ('#4c8ad8', '#7fb6f4', '#b4d8ff', '#e4f2ff', 'clean'),
    'fur':          ('#c4b294', '#f1e6d0', '#f9f4eb', '#ffffff', 'clean'),
    'hair':         ('#142544', '#223b68', '#35568d', '#587cb8', 'clean'),
    'ice_c':        ('#3c9be8', '#7cd0ff', '#c2ecff', '#f2fbff', 'clean'),
    'ice_hi':       ('#6cc4ff', '#a8e4ff', '#daf5ff', '#ffffff', 'clean'),
    'staff_wood':   ('#3b2214', '#6b4228', '#8f5d3b', '#b88258', 'plank'),
    'staff_collar': ('#2e1a10', '#543320', '#754b30', '#9c6e4c', 'plank'),
    'eye_hi':       ('#eef4ff', '#ffffff', '#ffffff', '#ffffff', 'glow'),
    'mouth':        ('#5a2c22', '#7a3f32', '#945040', '#a86452', 'plain'),
    'shoe':         ('#1d171c', '#33292d', '#493c40', '#68585d', 'clean'),
})

T = start(7)


def smoothstep(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def robe_w(co):
    # Below z .60 strictly 100% hips so the bell hem stays level and hides the shoes
    t = smoothstep(0.60, 0.96, co.z)
    if t <= 0.0:
        return {'hips': 1.0}
    if t >= 1.0:
        return {'chest': 1.0}
    return {'hips': 1.0 - t, 'chest': t}


def robe_z(v):
    return mixf(0.19, 1.24, v)


def robe_r(v):
    # Plump toy-like bell silhouette: wide hem flaring from a snug upper torso
    pts = [(0.00, 0.495), (0.16, 0.462), (0.36, 0.402), (0.56, 0.340),
           (0.76, 0.296), (0.90, 0.275), (1.00, 0.232)]
    for (v0, r0), (v1, r1) in zip(pts, pts[1:]):
        if v <= v1:
            return mixf(r0, r1, (v - v0) / (v1 - v0))
    return pts[-1][1]


def robe_gap(v):
    return mixf(23.5, 11.5, v ** 0.85)


def robe_pt(az_deg, v, dr=0.0, fold_scale=1.0):
    a = radians(az_deg)
    z = robe_z(v)
    gap = robe_gap(v)
    # Damp pleats near the front opening so trim edges lie clean and flush
    edge_d = abs(((az_deg + 180.0) % 360.0) - 180.0) - gap
    damp = smoothstep(0.0, 26.0, edge_d)
    fold = 1.0 + fold_scale * 0.042 * ((1.0 - v) ** 1.2) * cos(5.0 * a + 0.3) * damp
    r = (robe_r(v) + dr) * fold
    return Vector((r * 1.04 * sin(a), -r * 0.94 * cos(a), z))


def scalloped_tube(name, pts, base_r, bump, lobes, mat, bone, seg=7, sub=2, up=Vector((1, 0, 0))):
    P = [Vector(p) for p in pts]
    path = []
    for i in range(len(P) - 1):
        p0, p1, p2, p3 = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
        for k in range(sub):
            t = k / sub
            path.append(0.5 * ((2 * p1) + (p2 - p0) * t +
                               (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t +
                               (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    path.append(P[-1])
    bm = bmesh.new()
    rows = []
    n = len(path)
    for i, p in enumerate(path):
        s = i / max(1, n - 1)
        d = (path[min(i + 1, n - 1)] - path[max(i - 1, 0)]).normalized()
        u = (up - d * up.dot(d)).normalized()
        w = d.cross(u)
        r = base_r * (1.0 - 0.14 * s) + bump * abs(sin(pi * lobes * s)) ** 0.7
        rows.append([bm.verts.new(p + (u * cos(2 * pi * k / seg) + w * sin(2 * pi * k / seg)) * r)
                     for k in range(seg)])
    for A, B in zip(rows, rows[1:]):
        for k in range(seg):
            j = (k + 1) % seg
            bm.faces.new((A[k], A[j], B[j], B[k]))
    bm.faces.new(rows[0])
    bm.faces.new(list(reversed(rows[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return kit3d._obj(name, bm, mat, bone, angle=72)


def loft_tube(name, pts, rxs, rzs, mat, bone, seg=16, sub=2, cap_start=True):
    P = [Vector(p) for p in pts]
    path, RX, RZ = [], [], []
    for i in range(len(P) - 1):
        p0, p1, p2, p3 = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
        for k in range(sub):
            t = k / sub
            path.append(0.5 * ((2 * p1) + (p2 - p0) * t +
                               (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t +
                               (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
            RX.append(mixf(rxs[i], rxs[i + 1], t))
            RZ.append(mixf(rzs[i], rzs[i + 1], t))
    path.append(P[-1])
    RX.append(rxs[-1])
    RZ.append(rzs[-1])
    bm = bmesh.new()
    rows = []
    d_prev = (path[1] - path[0]).normalized()
    u = (Vector((1, 0, 0)) - d_prev * d_prev.x).normalized()
    for i, p in enumerate(path):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        u = (d_prev.rotation_difference(d) @ u).normalized()
        u = (u - d * u.dot(d)).normalized()
        d_prev = d
        n = d.cross(u)
        if RX[i] < 1e-4 and RZ[i] < 1e-4:
            rows.append([bm.verts.new(p)])
            continue
        rows.append([bm.verts.new(p + u * (RX[i] * cos(2 * pi * k / seg)) +
                                  n * (RZ[i] * sin(2 * pi * k / seg)))
                     for k in range(seg)])
    for A, B in zip(rows, rows[1:]):
        for k in range(seg):
            j = (k + 1) % seg
            if len(A) == 1 and len(B) == 1:
                continue
            if len(A) == 1:
                bm.faces.new((A[0], B[j], B[k]))
            elif len(B) == 1:
                bm.faces.new((A[k], A[j], B[0]))
            else:
                bm.faces.new((A[k], A[j], B[j], B[k]))
    if cap_start and len(rows[0]) > 1:
        # Tuck cap inside the dome so no open rim ever peeks behind the fur
        back_c = path[0] + (path[1] - path[0]).normalized() * 0.14
        vc = bm.verts.new(back_c)
        for k in range(seg):
            bm.faces.new((rows[0][(k + 1) % seg], rows[0][k], vc))
    if len(rows[-1]) > 1:
        bm.faces.new(rows[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return kit3d._obj(name, bm, mat, bone, angle=70)


def crystal_spike(name, base, tip, hw, hd, mat, bone, M=None, bulge=0.45):
    b = Vector(base)
    t = Vector(tip)
    axis = t - b
    length = axis.length
    d = axis / length
    # Normal faces local +/-Y (flat face of the snowflake in G's X-Z plane)
    n = Vector((0, 1, 0))
    w = d.cross(n).normalized()
    p1 = b + d * (length * bulge)
    p2 = b + d * (length * min(0.84, bulge + 0.25))
    verts = [
        b,
        p1 - w * hw, p1 - n * hd, p1 + w * hw, p1 + n * hd,
        p2 - w * (hw * 0.72), p2 - n * (hd * 0.74), p2 + w * (hw * 0.72), p2 + n * (hd * 0.74),
        t,
    ]
    faces = []
    for k in range(4):
        j = (k + 1) % 4
        faces.append((0, 1 + j, 1 + k))
        faces.append((1 + k, 1 + j, 5 + j, 5 + k))
        faces.append((5 + k, 5 + j, 9))
    return solid(name, verts, faces, mat, bone, M=M, bevel=0.0, angle=14)


# ------------------------------------------------------------ shoes (hidden under hem)
for s, k in ((1, 'l'), (-1, 'r')):
    x = s * 0.171
    ball('shoe', (x, -0.05, 0.072), (0.115, 0.165, 0.076), 'shoe', 'foot.' + k, seg=10, rings=5)
    lathe('ankle', [(0.082, 0.11), (0.088, 0.20), (0.084, 0.30)], 'shoe', 'lowerleg.' + k,
          seg=8, at=(x, -0.01, 0.0), angle=65)


# ------------------------------------------------------------ long bell-shaped blue robe
def robe_surf(u, v):
    gap = robe_gap(v)
    az = mixf(gap, 360.0 - gap, u)
    return robe_pt(az, v)


patch('robe_body', robe_surf, 24, 9, 0.048, 'robe', robe_w, angle=72)


def front_panel_surf(u, v):
    half = robe_gap(v) + 5.5
    az = mixf(-half, half, u)
    arch = 0.012 * cos(radians(az / max(1.0, half) * 90.0))
    return robe_pt(az, v, dr=-0.024 + arch, fold_scale=0.0)


patch('front_panel', front_panel_surf, 8, 8, 0.030, 'robe_lt', robe_w, angle=68)

# Two thick cream-white scalloped fur edges flanking the front opening
for s in (-1, 1):
    pts = [robe_pt(s * robe_gap(t), t, dr=0.018, fold_scale=0.0)
           for t in (0.0, 0.15, 0.30, 0.45, 0.60, 0.75, 0.90)]
    scalloped_tube('front_fur', pts, 0.046, 0.018, 7.0, 'fur', robe_w, seg=7, sub=2,
                   up=Vector((1, 0, 0)))

# Thick cream-white fur hem made of fat overlapping rounded lumps (stays above base rim)
N_HEM = 14
for i in range(N_HEM):
    az = 360.0 * i / N_HEM
    jitter = 0.008 * sin(i * 2.3 + 0.5)
    c = robe_pt(az, 0.0, dr=0.012, fold_scale=0.45)
    c.z = 0.205 + jitter
    rot = Matrix.Rotation(radians(-az), 4, 'Z')
    ball('fur_hem', c, (0.145 + 0.012 * cos(i * 1.7), 0.095, 0.072), 'fur', 'hips',
         seg=8, rings=4, rot=rot)


# ------------------------------------------------------------ short cloak flying behind free side (+X before mirror)
def cloak_surf(u, v):
    # u=0 outer trailing wing (+X), u=1 inner back edge (-X); du x dv faces backward (+Y)
    out = 1.0 - u
    x = mixf(-0.02, 0.74, out) * mixf(0.92, 1.0, v) - 0.12 * (1.0 - v) * out
    y = 0.24 + 0.24 * (out ** 1.05) + 0.06 * sin(pi * v) * out - 0.04 * (1.0 - out) * v
    top_z = mixf(1.20, 0.98, out ** 1.1) + 0.06 * sin(pi * out)
    bot_z = mixf(0.68, 0.80, out ** 0.95) - 0.07 * sin(pi * out * 1.45)
    z = mixf(bot_z, top_z, v)
    return Vector((x, y, z))


patch('cloak', cloak_surf, 11, 5, 0.042, 'robe', robe_w, angle=72)


# ------------------------------------------------------------ light blue diamond emblem on back
def back_diamond(name, hw, hh, out, mat):
    v0 = 0.42
    pts_2d = [(0.0, hh), (hw, 0.0), (0.0, -hh), (-hw, 0.0)]
    front, back = [], []
    for dx, dz in pts_2d:
        vv = max(0.05, min(0.95, v0 + dz / (1.24 - 0.19)))
        r_here = robe_r(vv) * 1.04
        az = 180.0 - math.degrees(math.asin(max(-0.9, min(0.9, dx / max(0.1, r_here)))))
        front.append(robe_pt(az, vv, dr=out))
        back.append(robe_pt(az, vv, dr=-0.014))
    cf = (robe_pt(180.0, v0, dr=out + 0.028))
    cb = (robe_pt(180.0, v0, dr=-0.016))
    verts = front + back + [cf, cb]
    faces = []
    for i in range(4):
        j = (i + 1) % 4
        faces.append((i, j, 8))
        faces.append((4 + j, 4 + i, 9))
        faces.append((i, 4 + i, 4 + j, j))
    solid(name, verts, faces, mat, robe_w, bevel=0.0, angle=20)


back_diamond('back_diamond_o', 0.125, 0.168, 0.026, 'ice_c')
back_diamond('back_diamond_i', 0.068, 0.095, 0.040, 'ice_hi')


# ------------------------------------------------------------ fur collar, round gold clasp and light blue gem
N_COL = 10
for i in range(N_COL):
    # Frame the front gold clasp cleanly while keeping continuous overlap round the shoulders
    az = 24.0 + 312.0 * i / (N_COL - 1)
    a = radians(az)
    dip = -0.045 * max(0.0, cos(a)) ** 1.4
    c = Vector((0.295 * sin(a), -0.258 * cos(a), 1.205 + dip + 0.008 * sin(i * 2.1)))
    rot = Matrix.Rotation(radians(-az), 4, 'Z')
    ball('fur_collar', c, (0.128, 0.112, 0.102), 'fur', 'chest', seg=8, rings=4, rot=rot)

clasp_rot = Matrix.Rotation(radians(80), 4, 'X')
ball('clasp_rim', (0.0, -0.342, 1.158), (0.074, 0.074, 0.042), 'trim', 'chest',
     seg=12, rings=6, rot=clasp_rot)
ball('clasp_gem', (0.0, -0.370, 1.163), (0.046, 0.046, 0.032), 'ice_hi', 'chest',
     seg=8, rings=4, rot=clasp_rot)


# ------------------------------------------------------------ wide sleeves, fur cuffs and small tan hands
for s, k in ((1, 'l'), (-1, 'r')):
    X = Matrix.Rotation(radians(90 * s), 4, 'Y')
    UA, LA, H = 'upperarm.' + k, 'lowerarm.' + k, 'hand.' + k
    lathe('sleeve_u', [(0.140, 0.16), (0.168, 0.28), (0.184, 0.42), (0.172, 0.48)],
          'robe', UA, seg=10, sx=1.06, sy=1.0, at=(0, 0, 1.107), rot=X, angle=70)
    lathe('sleeve_l', [(0.162, 0.42), (0.194, 0.52), (0.222, 0.63), (0.200, 0.705), (0.120, 0.715)],
          'robe', LA, seg=12, sx=1.08, sy=1.0, at=(0, 0, 1.107), rot=X, angle=70)
    N_CUFF = 7
    for i in range(N_CUFF):
        a = 2.0 * pi * i / N_CUFF
        c = Vector((s * 0.700, 0.142 * cos(a), 1.107 + 0.148 * sin(a)))
        ball('cuff', c, (0.082, 0.082, 0.082), 'fur', LA, seg=8, rings=4)
    ball('hand', (s * 0.798, 0.0, 1.107), (0.082, 0.070, 0.070), 'skin', H, seg=8, rings=5)
    ball('thumb', (s * 0.768, -0.056, 1.132), (0.036, 0.038, 0.034), 'skin', H, seg=6, rings=4)


# ------------------------------------------------------------ head: small round face, dark blue hair, oval eyes, mouth
FC = Vector((0.0, -0.065, 1.545))
FR = Vector((0.315, 0.315, 0.305))


def FACE(az_deg, el_deg, d=0.0):
    a, e = radians(az_deg), radians(el_deg)
    return Vector((FC.x + (FR.x + d) * sin(a) * cos(e),
                   FC.y - (FR.y + d) * cos(a) * cos(e),
                   FC.z + (FR.z + d) * sin(e)))


ball('face', FC, tuple(FR), 'skin', 'head', seg=16, rings=10)


def hair_surf(u, v):
    az = mixf(-82.0, 82.0, u)
    t = abs(az) / 82.0
    # Swept soft dark-blue brow fringe dipping slightly along both cheeks
    lo = 23.0 - 44.0 * (t ** 1.65) + 3.5 * cos(radians(az * 2.2))
    hi = 64.0 - 12.0 * t
    return FACE(az, mixf(lo, hi, v), 0.020)


patch('hair', hair_surf, 14, 3, 0.038, 'hair', 'head', angle=70)

for s in (-1, 1):
    ep = FACE(s * 22.0, -4.0, -0.004)
    er = Matrix.Rotation(radians(s * 22.0), 4, 'Z')
    ball('eye', ep, (0.034, 0.017, 0.058), 'eye', 'head', seg=10, rings=6, rot=er)
    # Crisp bright catchlight on the upper-left side of each oval eye
    hp = FACE(s * 22.0 - 2.6, 2.2, 0.010)
    ball('eye_hi', hp, (0.012, 0.008, 0.014), 'eye_hi', 'head', seg=8, rings=4, rot=er)

mouth_pts = [FACE(-6.5, -31.5, 0.001), FACE(0.0, -33.2, 0.002), FACE(6.5, -31.5, 0.001)]
tube('mouth', mouth_pts, (0.007, 0.009, 0.007), 'mouth', 'head', seg=6, flat=0.9, sub=2,
     up=Vector((0, 0, 1)))


# ------------------------------------------------------------ big blue hood sweeping back and to free side (+X before mirror)
hood_pts = [
    (0.000, -0.240, 1.540),
    (0.000, -0.050, 1.580),
    (0.015,  0.140, 1.640),
    (0.065,  0.320, 1.690),
    (0.155,  0.470, 1.710),
    (0.275,  0.580, 1.640),
    (0.385,  0.630, 1.600),
    (0.465,  0.640, 1.640),
    (0.490,  0.640, 1.665),
]
hood_rxs = [0.388, 0.440, 0.425, 0.340, 0.235, 0.145, 0.085, 0.038, 0.000]
hood_rzs = [0.378, 0.420, 0.385, 0.315, 0.220, 0.135, 0.080, 0.036, 0.000]
loft_tube('hood', hood_pts, hood_rxs, hood_rzs, 'robe', 'head', seg=16, sub=2, cap_start=True)

# Thick cream-white fur rim around the face opening made of fat rounded lumps
N_RIM = 13
for i in range(N_RIM):
    ang = radians(mixf(-138.0, 138.0, i / (N_RIM - 1)))
    ca, sa = cos(ang), sin(ang)
    c = Vector((0.365 * sa, -0.225 - 0.082 * max(0.0, ca) ** 1.15, 1.545 + 0.382 * ca))
    bump = 0.010 * cos(i * 1.9)
    rot = Matrix.Rotation(-ang, 4, 'Y')
    ball('hood_fur', c, (0.102 + bump, 0.092, 0.088 + 0.5 * bump), 'fur', 'head',
         seg=9, rings=5, rot=rot)


# ------------------------------------------------------------ wooden staff, collar and six-armed ice snowflake
G = T.G
lathe('staff', [(0.0, -0.95), (0.032, -0.935), (0.038, -0.82), (0.041, -0.35),
                (0.042, 0.00), (0.044, 0.28), (0.050, 0.46), (0.0, 0.465)],
      'staff_wood', 'handslot.r', seg=10, rot=G, angle=70,
      wob=lambda a, z: 1.0 + 0.022 * sin(3.0 * a + z * 5.0))
lathe('staff_band', [(0.0, 0.28), (0.056, 0.295), (0.058, 0.32), (0.0, 0.33)],
      'staff_collar', 'handslot.r', seg=10, rot=G, angle=55)
lathe('staff_collar', [(0.0, 0.335), (0.056, 0.345), (0.076, 0.385), (0.084, 0.425),
                       (0.094, 0.465), (0.086, 0.495), (0.048, 0.500), (0.0, 0.49)],
      'staff_collar', 'handslot.r', seg=12, rot=G, angle=50)

# Faceted six-armed snowflake crystal (~0.5 wide) in G's X-Z plane centered at z=.63
SC = Vector((0.0, 0.0, 0.63))
_c = Matrix.Translation(Vector(SC)); GS = G @ Matrix.Translation((0, 0, .10)) @ _c @ Matrix.Scale(1.5, 4) @ _c.inverted()
crystal_spike('snow_core_u', SC + Vector((0, 0, -0.095)), SC + Vector((0, 0, 0.095)),
              0.092, 0.068, 'ice_hi', 'handslot.r', M=GS, bulge=0.50)
ARM_LEN = 0.268
for i in range(6):
    th = radians(i * 60.0)
    dv = Vector((sin(th), 0.0, cos(th)))
    tip = SC + dv * ARM_LEN
    crystal_spike('snow_arm', SC + dv * 0.025, tip, 0.048, 0.044, 'ice_c', 'handslot.r', M=GS, bulge=0.44)
    # Angled V-chevrons sprouting along each crystal arm
    base_b = SC + dv * 0.145
    for sg in (-1, 1):
        bth = th + radians(sg * 50.0)
        bdv = Vector((sin(bth), 0.0, cos(bth)))
        crystal_spike('snow_twig', base_b, base_b + bdv * 0.092,
                      0.028, 0.026, 'ice_c', 'handslot.r', M=GS, bulge=0.38)


finish(
    T,
    'F02',
    pose=dict(
        drop=0.02,
        legs=(8, 0, 0),
        chest=10,
        head=-10,
        weapon=(-0.09, -0.03, 0.995),
        shield=None,
        aims=[
            ('upperarm.r', (-0.70, -0.20, -0.68), 0.015),
            ('lowerarm.r', (-0.72, -0.56,  0.41), 0.020),
            ('hand.r',     (-0.25, -0.95,  0.15), 0.0),
            ('upperarm.l', ( 0.76, -0.15, -0.63), 0.015),
            ('lowerarm.l', ( 0.82, -0.55, -0.14), 0.015),
            ('hand.l',     ( 0.75, -0.60,  0.25), 0.0),
        ],
    ),
    clips=dict(Attack='Spellcast_Shoot'),
    mirror=True,
    protect=('face', 'hair', 'eye', 'eye_hi', 'mouth'),
)
