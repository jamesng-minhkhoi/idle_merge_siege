"""Flame Knight (E02) in 3D. blender -b --factory-startup -P e02_flame_knight.py -- <Knight.glb> <out folder>"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from troop import *

kit3d.PAINT.update({
    'blade':     ('#8d97a8', '#d5dce5', '#f6f9fc', '#ffffff', 'clean'),
    'red':       ('#6e1a14', '#b8321f', '#e05a38', '#f8a882', 'clean'),
    'red_cloth': ('#5b1510', '#a62c1b', '#d44f32', '#f09474', 'clean'),
    'horn_mid':  ('#55140f', '#922518', '#be3f28', '#df7658', 'clean'),
    'horn_tip':  ('#2c0907', '#561510', '#7e2418', '#a84432', 'clean'),
    'dsteel':    ('#1f1e26', '#3d3b47', '#5e5b6c', '#888598', 'clean'),
    'glove':     ('#241410', '#48271e', '#6c3e30', '#94604c', 'clean'),
    'darkboot':  ('#1c1414', '#362624', '#523b37', '#785a52', 'clean'),
})

T = start(seed=75)
C = (0, 0, 1.59)

def HD(az, el, r):  # az 0 = front (-Y), positive = troop's own left (+X)
    a, e = radians(az), radians(el); se = sin(e)
    return Vector((C[0] + r*.98*sin(a)*cos(e), C[1] - r*1.03*cos(a)*cos(e), C[2] + r*1.02*se))

def horn(name, pts, rad, bone, seg=12, sub=2):
    P = [Vector(p) for p in pts]; path, R = [], []
    for i in range(len(P)-1):
        p0, p1, p2, p3 = P[max(i-1,0)], P[i], P[i+1], P[min(i+2,len(P)-1)]
        for k in range(sub):
            t = k/sub
            path.append(.5*((2*p1)+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3))
            R.append(mixf(rad[i], rad[i+1], t))
    path.append(P[-1]); R.append(rad[-1])
    bm = bmesh.new(); rows = []
    for i, p in enumerate(path):
        if R[i] < 1e-4:
            rows.append([bm.verts.new(p)]); continue
        d = (path[min(i+1,len(path)-1)] - path[max(i-1,0)]).normalized()
        ref = Vector((0, 1, 0)) if abs(d.y) < .9 else Vector((1, 0, 0))
        u = (ref - d*ref.dot(d)).normalized(); w = d.cross(u)
        rows.append([bm.verts.new(p + (u*cos(2*pi*k/seg) + w*sin(2*pi*k/seg))*R[i]) for k in range(seg)])
    nseg = len(rows) - 1
    for i, (A, B) in enumerate(zip(rows, rows[1:])):
        frac = i / max(1, nseg - 1)
        mi = 0 if frac < .58 else (1 if frac < .76 else 2)
        for k in range(seg):
            j = (k+1) % seg
            if len(A) == 1 and len(B) == 1: continue
            if len(A) == 1: fc = bm.faces.new((A[0], B[j], B[k]))
            elif len(B) == 1: fc = bm.faces.new((A[k], A[j], B[0]))
            else: fc = bm.faces.new((A[k], A[j], B[j], B[k]))
            fc.material_index = mi
    if len(rows[0]) > 1:
        bm.faces.new(rows[0]).material_index = 0
    if len(rows[-1]) > 1:
        bm.faces.new(rows[-1]).material_index = 2
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.normal_update(); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    for mname in ('red', 'horn_mid', 'horn_tip'):
        me.materials.append(material(mname))
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    bpy.ops.object.shade_smooth_by_angle(angle=radians(75))
    o.select_set(False)
    kit3d.PARTS.append((o, bone)); return o

# --- head: rounded red dome, thick curved horns with dark tips, gold face frame & centre ridge, dark angry opening
ball('headcore', (0, -.01, 1.58), (.425, .42, .415), 'dark', 'head', 14, 8)
def dome(u, v):
    az = u*360 - 180
    e = mixf(9.0, 90.0, v)
    return HD(az, e, .458)
patch('dome', dome, 32, 7, .038, 'red', 'head', closed=True, angle=65)
def hband(u, v):
    az = mixf(38.0, 322.0, u)
    return HD(az, mixf(-50.0, 15.0, v), .458)
patch('hband', hband, 24, 4, .040, 'red', 'head', angle=60)

# Gold centre ridge from brow crest straight over the top and down the back
cv, cf, n = [], [], 14
for i in range(n):
    t = i / (n - 1); e = mixf(22.0, 224.0, t)
    w = .072 * (1.0 - .22 * t)
    b = HD(0, e, .438); q = HD(0, e, .512 + .018 * sin(pi * min(1.0, t * 1.1)))
    cv += [(-w, b.y, b.z), (-.52*w, q.y, q.z), (.52*w, q.y, q.z), (w, b.y, b.z)]
for i in range(n - 1):
    a = i * 4
    cf += [(a, a+1, a+5, a+4), (a+1, a+2, a+6, a+5), (a+2, a+3, a+7, a+6), (a+3, a, a+4, a+7)]
solid('crest', cv, cf + [(0, 3, 2, 1), (4*n-4, 4*n-3, 4*n-2, 4*n-1)], 'trim', 'head', bevel=.008, angle=38)

# Gold face frame: pointed brow crest with angry V dip + flanking cheek plates
def brow(u, v):
    az = mixf(-45.5, 45.5, u); t = abs(az) / 45.5
    if abs(az) < 28.0:
        lo = mixf(-13.0, 1.0, (abs(az) / 28.0)**.85)
    else:
        lo = mixf(1.0, -4.0, (abs(az) - 28.0) / 17.5)
    hi = 10.0 + 17.5 * (max(0.0, 1.0 - t)**1.85)
    ridge = .020 * max(0.0, 1.0 - abs(az) / 14.0)**1.6
    return HD(az, mixf(lo, hi, v), .502 + ridge)
patch('brow', brow, 14, 3, .066, 'trim', 'head', bevel=.006, angle=38)

for s in (-1, 1):
    def cheek(u, v, s=s):
        az_in = mixf(8.0, 9.0, v)
        az_out = mixf(38.0, 45.5, v)
        az = mixf(az_in, az_out, u) if s == 1 else mixf(-az_out, -az_in, u)
        t = (abs(az) - 8.0) / 37.5
        lo = mixf(-44.0, -34.0, max(0.0, t)**1.3)
        if abs(az) < 33.0:
            hi = mixf(-14.5, -7.5, (abs(az) - 8.0) / 25.0)
        elif abs(az) < 36.0:
            hi = mixf(-7.5, -1.3, (abs(az) - 33.0) / 3.0)
        else:
            hi = mixf(-1.3, 4.0, (abs(az) - 36.0) / 9.5)
        return HD(az, mixf(lo, hi, v), .494)
    patch('cheek', cheek, 5, 4, .060, 'trim', 'head', bevel=.006, angle=38)
    # Recessed angry eye glint tucked under the V brow inside the dark visor opening
    tube('glint', [HD(s*12, -8.2, .442), HD(s*21, -4.5, .444), HD(s*28, -2.8, .442)],
         (.009, .014, .007), 'trim', 'head', 6, .45, 2, Vector((0, 0, 1)))
    # Thick horns rising from sides, curving out then in and up to sharp darker tips
    horn('horn', [(s*.35, -.01, 1.64), (s*.53, -.02, 1.66), (s*.66, -.03, 1.79),
                  (s*.67, -.03, 1.98), (s*.58, -.03, 2.15), (s*.47, -.03, 2.27), (s*.44, -.03, 2.34)],
         (.148, .142, .122, .096, .064, .028, 0.0), 'head', seg=12, sub=2)
    lathe('hcol', [(.140, -.04), (.168, -.01), (.172, .025), (.152, .055), (.135, .06)],
          'horn_mid', 'head', 12, at=(s*.435, -.015, 1.65), rot=Matrix.Rotation(radians(s*82), 4, 'Y'), angle=60)

# --- torso: red breastplate, soft V collar, brown belt with gold buckle, short red tabard front & back, side tassets
lathe('waist', [(.20, .47), (.28, .52), (.285, .64), (.27, .78)], 'dsteel', 'hips', 14, 1, .86, angle=70)
lathe('chest', [(.26, .72), (.33, .82), (.372, .97), (.342, 1.10), (.23, 1.18)], 'red', 'chest', 18, 1, .86, angle=60,
      wob=lambda a, z: 1 + .085*max(0, cos(a + pi/2))**8)
lathe('collar', [(.23, 1.08), (.335, 1.11), (.345, 1.185), (.275, 1.25)], 'red', 'chest', 18, 1, .90, angle=80,
      wob=lambda a, z: 1 + .025*sin(4*a + 1))
patch('bib', lambda u, v: Vector((mixf(-.17, .17, u)*(1 - .86*(1 - v)), -.325 - .050*sin(pi*(.15 + .65*v)), 1.00 + .185*v)),
      6, 3, .035, 'red', 'chest', angle=80)
lathe('belt', [(.285, .60), (.338, .615), (.338, .705), (.285, .72)], 'leather', 'hips', 18, 1, .89, bevel=.009)
# Hollow gold buckle frame + tongue pin
prism('buckle', [(-.068, .686), (.068, .686), (.068, .716), (-.068, .716)], -.332, -.285, 'trim', 'hips', bevel=.006)
prism('buckle', [(-.068, .604), (.068, .604), (.068, .634), (-.068, .634)], -.332, -.285, 'trim', 'hips', bevel=.006)
prism('buckle', [(-.068, .604), (-.040, .604), (-.040, .716), (-.068, .716)], -.332, -.285, 'trim', 'hips', bevel=.006)
prism('buckle', [(.040, .604), (.068, .604), (.068, .716), (.040, .716)], -.332, -.285, 'trim', 'hips', bevel=.006)
prism('buckle', [(-.045, .648), (.008, .648), (.008, .672), (-.045, .672)], -.336, -.296, 'trim', 'hips', bevel=.004)

def tabard_f(u, v):
    x = mixf(-1, 1, u); w = mixf(.145, .102, v)
    wave = .016 * (1 - v) * math.cos(u * pi * 3.0)
    z = mixf(.365 + .018 * abs(sin(u * pi * 3.0)), .665, v)
    return Vector((x * w, -.285 - .055 * (1 - v) + wave, z))
patch('tabard', tabard_f, 8, 4, .032, 'red_cloth', 'hips', angle=75)

def tabard_b(u, v):
    x = mixf(1, -1, u); w = mixf(.155, .112, v)
    wave = .016 * (1 - v) * math.cos(u * pi * 3.0)
    z = mixf(.38 + .015 * abs(sin(u * pi * 3.0)), .665, v)
    return Vector((x * w, .275 + .070 * (1 - v) + wave, z))
patch('tabard', tabard_b, 8, 4, .032, 'red_cloth', 'hips', angle=75)

# Shorter wavy red cape
def cape(u, v):
    x = mixf(-1, 1, u); w = mixf(.28, .58, v**.74); wave = math.cos(u*pi*5.0 + .15)
    f = .105*(v**.85)*wave; sway = .035*v*sin(u*pi*2.0 + .3); z_hem = -.065*(v**1.35)*wave
    return Vector((x*w + sway, .24 + .08*(1 - x*x) + .26*v**1.25 + f - .10*abs(x)**3*(1 - v),
                   1.18 - .60*v + z_hem + .035*x*x*v + .03*v**4))
patch('cape', cape, 20, 8, .040, 'red_cloth',
      lambda co: {'chest': 1 - .5*max(0, min(1, (1.1 - co.z)/.55)), 'hips': .5*max(0, min(1, (1.1 - co.z)/.55))}, angle=80)

# --- limbs: round red pauldrons with gold rims, dark steel upper arms, red forearm guards with gold rims, dark brown gloves, dark legs, red knee plates, dark boots
for s, k in ((1, 'l'), (-1, 'r')):
    X = Matrix.Rotation(radians(90*s), 4, 'Y')
    UA, LA, H = 'upperarm.' + k, 'lowerarm.' + k, 'hand.' + k
    # Gold cape clasp boss at collar/chest edge
    ball('clasp', (s*.225, -.235, 1.105), (.056, .040, .056), 'trim', 'chest', 10, 5)
    # Dark steel upper arm sleeve
    lathe('sleeve', [(.112, .16), (.142, .26), (.135, .44), (.112, .52)], 'dsteel', UA, 12, at=(0, 0, 1.107), rot=X, angle=70)
    # Round red pauldron dome with chunky gold rim
    P_rot = Matrix.Rotation(radians(s*10), 4, 'Y')
    lathe('pauldron', [(.195, -.055), (.252, -.025), (.248, .045), (.212, .125), (.125, .185), (0, .205)],
          'red', UA, 14, sx=.92, sy=1.02, at=(s*.395, 0, 1.22), rot=P_rot, angle=70)
    lathe('prim', [(.190, -.090), (.262, -.072), (.278, -.035), (.260, .005), (.195, .012)],
          'trim', UA, 14, sx=.92, sy=1.02, at=(s*.395, 0, 1.22), rot=P_rot, angle=55)
    # Red forearm guard with elbow and wrist gold rims
    lathe('fore', [(.110, .44), (.172, .49), (.192, .57), (.170, .66), (.125, .71)], 'red', LA, 12, at=(0, 0, 1.107), rot=X, angle=70)
    lathe('cuff', [(.108, .44), (.148, .455), (.166, .48), (.142, .50)], 'trim', LA, 12, at=(0, 0, 1.107), rot=X, bevel=.006)
    lathe('cuff', [(.115, .65), (.165, .668), (.178, .705), (.145, .73)], 'trim', LA, 12, at=(0, 0, 1.107), rot=X, bevel=.008)
    # Dark brown gloves
    ball('fist', (s*.815, 0, 1.095), (.122, .112, .112), 'glove', H, 12, 7)
    ball('thumb', (s*.765, -.092, 1.12), (.052, .058, .048), 'glove', H, 8, 5)
    ball('knuckle', (s*.84, -.072, 1.045), (.092, .062, .058), 'glove', H, 9, 5)
    # Side hip tasset skirt with gold bottom rim, blended hips -> upperleg
    def tasset(u, v, s=s, r_off=0.0, v0=0.0, v1=1.0):
        vv = mixf(v0, v1, v)
        a = radians(mixf(32.0, 125.0, u)) if s == 1 else radians(mixf(-125.0, -32.0, u))
        r = mixf(.385, .290, vv) + r_off
        return Vector((r*sin(a), -r*cos(a), mixf(.46, .66, vv)))
    tas_w = lambda co, k=k: {'hips': .55 + .45*max(0, min(1, (co.z - .46)/.20)),
                             'upperleg.' + k: .45*(1 - max(0, min(1, (co.z - .46)/.20)))}
    patch('tasset', tasset, 5, 3, .030, 'red', tas_w, angle=50)
    patch('tasset_rim', lambda u, v, s=s: tasset(u, v, s, .018, 0.0, .25), 5, 1, .032, 'trim', tas_w, angle=45)
    # Dark steel upper legs, dark boots, sculpted red knee plates
    x = s * .171
    lathe('leg', [(.152, -.02), (.170, .10), (.156, .28)], 'dsteel', 'upperleg.' + k, 12, at=(x, 0, .285), angle=70)
    lathe('boot', [(.150, .02), (.176, .10), (.170, .20), (.192, .31), (.150, .34)], 'darkboot', 'lowerleg.' + k, 12, at=(x, .01, 0), angle=55)
    ball('foot', (x, -.085, .095), (.165, .235, .118), 'darkboot', 'foot.' + k, 12, 7)
    kv = [(0, -.115, .100), (.095, -.115, .035), (.082, -.115, -.055), (0, -.115, -.098), (-.082, -.115, -.055), (-.095, -.115, .035),
          (0, -.188, .102), (.106, -.188, .038), (.092, -.188, -.058), (0, -.188, -.102), (-.092, -.188, -.058), (-.106, -.188, .038),
          (0, -.248, .012)]
    kf = [(i, (i+1)%6, 6+(i+1)%6, 6+i) for i in range(6)] + [(6+i, 6+(i+1)%6, 12) for i in range(6)] + [(5, 4, 3, 2, 1, 0)]
    solid('knee', kv, kf, 'red', 'lowerleg.' + k, Matrix.Translation((x, 0, .315)), bevel=.006, angle=25)

# --- sword: straight broad silver blade with centre ridge, gold curved guard, brown grip, gold pommel
G = T.G
lathe('grip', [(.038, -.13), (.042, 0), (.038, .14)], 'leather', 'handslot.r', 10, rot=G)
ball('pommel', (0, 0, 0), (.062, .062, .058), 'trim', 'handslot.r', 10, 6, rot=G @ Matrix.Translation((0, 0, -.165)))
tube('guard', [G @ Vector(p) for p in ((-.24, 0, .22), (-.14, 0, .16), (0, 0, .145), (.14, 0, .16), (.24, 0, .22))],
     (.040, .050, .060, .050, .040), 'trim', 'handslot.r', 10, .85, 3, (G.to_3x3() @ Vector((0, 1, 0))).normalized())
st = [(.152, .15), (.166, .40), (.168, .68), (.160, .84), (.095, .97)]
bv, bf = [], []
for w, z in st:
    bv += [(-w, 0, z), (0, -.068, z), (w, 0, z), (0, .068, z)]
for i in range(len(st) - 1):
    a = 4 * i
    bf += [(a+j, a+(j+1)%4, a+4+(j+1)%4, a+4+j) for j in range(4)]
tip = len(bv); bv.append((0, 0, 1.06)); a = 4 * (len(st) - 1)
bf += [(a+j, a+(j+1)%4, tip) for j in range(4)]
solid('blade', bv, bf + [(3, 2, 1, 0)], 'blade', 'handslot.r', G, .0, 16)

finish(T, 'E02',
       pose=dict(weapon=(-.62, -.28, .73)),
       clips=None,
       mirror=True,
       protect=('brow', 'cheek', 'crest', 'glint', 'headcore'))
