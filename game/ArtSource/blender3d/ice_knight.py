"""Ice Knight (F01) in 3D. blender -b -P ice_knight.py -- <Knight.glb> <out folder>"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit3d import *
import kit3d
SRC, OUT = sys.argv[sys.argv.index('--')+1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 30
bpy.ops.import_scene.gltf(filepath=SRC)
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
hb = rig.data.bones['handslot.r']; bpy.context.view_layer.update()   # grip point in the rest pose, not in the pose the file opens with
slot = rig.matrix_world @ hb.matrix_local @ (rig.matrix_world @ rig.pose.bones['handslot.r'].matrix).inverted() @ bpy.data.objects['1H_Sword'].matrix_world
for o in list(bpy.data.objects):
    if o.type != 'ARMATURE': bpy.data.objects.remove(o)
random.seed(4); TILT = (0, 0)  # carries the blade upward like the picture
def sph(az, el, r, c=(0,0,1.69), s=(1,1,1.04)):  # az 0 = front (-Y), positive = his left (+X)
    a, e = radians(az), radians(el); return Vector((c[0]+r*s[0]*sin(a)*cos(e), c[1]-r*s[1]*cos(a)*cos(e), c[2]+r*s[2]*sin(e)))
mixf = lambda a, b, t: a+(b-a)*t
# --- head: smooth tapered helmet, thick raised lower band, flat-ish cheeks & jaw, dark brow shadow, flat gold inner rim
C = (0,0,1.60)
def HD(az, el, r):
    a, e = radians(az), radians(el); se = sin(e)
    taper = 1.0 - 0.13*max(0.0, se)**1.45
    cheek = 1.0 - 0.055*(abs(sin(a))**2.2)*max(0.0, 1.0 - abs(el-2.0)/48.0)
    jaw = 1.0 - 0.05*max(0.0, cos(a))**2*max(0.0, -se)
    return Vector((C[0]+r*.96*taper*cheek*sin(a)*cos(e), C[1]-r*1.04*taper*jaw*cos(a)*cos(e), C[2]+r*1.04*se))
ball('face', (0,-.025,1.565), (.39,.385,.38), 'skin', 'head', 16, 10)
def shade(u, v):
    az = mixf(-48, 48, u); t = abs(az)/48.0
    lo = -11.5 + 13.5*(t**1.15); e = mixf(lo, 22.0, v)
    return HD(az, e, .438)
patch('shade', shade, 14, 4, .04, 'dark', 'head', angle=70)
for s in (-1, 1):
    # Barely visible angry eye slit tucked along the dark brow shadow edge
    tube('eye', [HD(s*12,-11.5,.448), HD(s*21,-8.2,.448), HD(s*29,-5.0,.445)], (.010,.015,.008), 'dark', 'head', 6, .5, 2, Vector((0,0,1)))
    tube('glint', [HD(s*14,-12.0,.446), HD(s*22,-9.0,.446)], (.007,.008), 'trim', 'head', 6, .4, 2, Vector((0,0,1)))
def dome(u, v):
    az = u*360-180; k = max(0, 1-abs(az)/50); lo = 9.0 - 7.5*(k**1.5)
    e = mixf(lo, 90, v); ridge = .030*math.exp(-(az/14)**2)*max(0, cos(radians(e*1.05))) + .022*math.exp(-((abs(az)-180)/16)**2)*cos(radians(e))
    return HD(az, e, .465+ridge)
patch('dome', dome, 36, 9, .035, 'silver', 'head', closed=True, angle=55)
def band(u, v):
    az = mixf(44, 316, u)
    if v < .18: t = v/.18; r = mixf(.445, .528, t); e = mixf(-45, -36, t)
    elif v < .82: t = (v-.18)/.64; r = mixf(.528, .520, t); e = mixf(-36, 5, t)
    else: t = (v-.82)/.18; r = mixf(.520, .468, t); e = mixf(5, 10, t)
    return HD(az, e, r)
patch('band', band, 28, 6, .055, 'silver', 'head', bevel=.012, angle=42)
patch('hskirt', lambda u, v: HD(mixf(46, 314, u), mixf(-54, -40, v), mixf(.42, .465, v)), 20, 2, .04, 'silver', 'head', bevel=.008, angle=45)
def chin(u, v):
    az = mixf(-48, 48, u); s = abs(2*u-1); e = mixf(-54, -31-2*(1-s), v)
    p = HD(az, e, mixf(.43, .505, v)+.018*(1-s))
    if p.y < -.32: p.y = mixf(p.y, -.455, .38*(1-s))
    return p
patch('chin', chin, 12, 3, .055, 'silver', 'head', bevel=.012, angle=42)
# Flat inner gold bezel rim around the face opening (CCW for outward normal)
fr = [(0,2.5),(15,5.5),(31,9.0),(44,8.5),(47,-1),(45,-16),(39,-29),(20,-33),(0,-34)]
fr_ccw = [(0,2.5)] + [(-a, e) for a, e in fr[1:-1]] + [(0,-34)] + [(a, e) for a, e in fr[-2:0:-1]]
def frame_pt(u, v):
    t = (u % 1.0) * len(fr_ccw); i = int(t); f = t - i
    a0, e0 = fr_ccw[i]; a1, e1 = fr_ccw[(i+1) % len(fr_ccw)]
    az, el = mixf(a0, a1, f), mixf(e0, e1, f)
    azi, eli = az*.87, -13.0 + (el+13.0)*.74
    if v < .5: k = v*2; return HD(mixf(az, azi, k), mixf(el, eli, k), mixf(.502, .496, k))
    k = (v-.5)*2; return HD(azi, eli, mixf(.496, .450, k))
patch('frame', frame_pt, 32, 2, .028, 'trim', 'head', bevel=.005, closed=True, angle=38)
cv, cf, n = [], [], 13   # stepped flat-topped crest ridge running to the brow peak
for i in range(n):
    t = i/(n-1); e = mixf(10, 126, t); w = .095*sin(pi*min(1, .12+t*.92))**.75+.005; b = HD(0, e, .472); q = HD(0, e, .535+.048*sin(pi*min(1, t*1.05)))
    cv += [(-w, b.y, b.z), (-.32*w, q.y, q.z), (.32*w, q.y, q.z), (w, b.y, b.z)]
for i in range(n-1):
    a = i*4; cf += [(a, a+1, a+5, a+4), (a+1, a+2, a+6, a+5), (a+2, a+3, a+7, a+6)]
solid('crest', cv, cf+[(0,3,2,1), (4*n-4, 4*n-3, 4*n-2, 4*n-1)], 'silver', 'head', bevel=.009, angle=38)
# plume: three broad overlapping sculpted locks with pointed, upturned tips, clearly separated
def plume_lock(name, pts, hs, ws, mat, bone, seg=8, sub=3):
    P = [Vector(p) for p in pts]; path, H, W = [], [], []
    for i in range(len(P)-1):
        p0, p1, p2, p3 = P[max(i-1,0)], P[i], P[i+1], P[min(i+2,len(P)-1)]
        for k in range(sub):
            t = k/sub
            path.append(.5*((2*p1)+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3))
            H.append(mixf(hs[i], hs[i+1], t)); W.append(mixf(ws[i], ws[i+1], t))
    path.append(P[-1]); H.append(hs[-1]); W.append(ws[-1])
    bm = bmesh.new(); rows = []
    for i, p in enumerate(path):
        if H[i] < 1e-4 and W[i] < 1e-4: rows.append([bm.verts.new(p)]); continue
        d = (path[min(i+1,len(path)-1)] - path[max(i-1,0)]).normalized()
        u = (Vector((1,0,0)) - d*d.x).normalized(); n = d.cross(u)
        rows.append([bm.verts.new(p + u*(W[i]*cos(2*pi*k/seg)) + n*(H[i]*sin(2*pi*k/seg)*(1.0+.12*sin(2*pi*k/seg)))) for k in range(seg)])
    for A, B in zip(rows, rows[1:]):
        for k in range(seg):
            j = (k+1) % seg
            if len(A) == 1: bm.faces.new((A[0], B[j], B[k]))
            elif len(B) == 1: bm.faces.new((A[k], A[j], B[0]))
            else: bm.faces.new((A[k], A[j], B[j], B[k]))
    if len(rows[0]) > 1: bm.faces.new(rows[0])
    if len(rows[-1]) > 1: bm.faces.new(rows[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return kit3d._obj(name, bm, mat, bone, angle=70)
plume_lock('plume1', [(0,-.05,2.00),(0,.07,2.20),(0,.34,2.34),(0,.68,2.20),(0,.96,2.06),(0,1.22,2.20)], (.10,.15,.17,.14,.085,0.0), (.075,.115,.125,.095,.055,0.0), 'plumeb', 'head')
plume_lock('plume2', [(.02,.05,1.96),(.05,.25,2.10),(.06,.52,2.10),(.05,.82,1.87),(.04,1.08,1.94)], (.085,.125,.13,.09,0.0), (.065,.095,.098,.06,0.0), 'plumeb', 'head')
plume_lock('plume3', [(-.02,.13,1.94),(-.05,.33,2.01),(-.06,.56,1.94),(-.05,.77,1.72),(-.04,.95,1.77)], (.07,.10,.10,.065,0.0), (.055,.078,.075,.042,0.0), 'plumeb', 'head')
# --- body: shorter dark navy tunic & sleeves, slim collar trim, brown belt
lathe('tunic', [(.22,.50),(.35,.51),(.33,.57),(.29,.66),(.30,.80),(.29,.96)], 'navy', lambda co: {'hips': 1-max(0,min(1,(co.z-.64)/.22)), 'chest': max(0,min(1,(co.z-.64)/.22))}, 20, 1, .86, angle=70, wob=lambda a, z: 1+(.045*sin(6*a+.6) if z < .58 else 0))
lathe('chest', [(.27,.74),(.34,.83),(.375,.97),(.345,1.10),(.23,1.18)], 'navy', 'chest', 20, 1, .85, angle=60, wob=lambda a, z: 1+.08*max(0, cos(a+pi/2))**8)
lathe('belt', [(.29,.605),(.33,.62),(.33,.705),(.29,.72)], 'leather', 'hips', 20, 1, .88, bevel=.01); prism('buckle', [(-.06,.61),(.06,.61),(.06,.715),(-.06,.715)], -.34, -.275, 'trim', 'hips', bevel=.018)
lathe('scarf', [(.22,1.10),(.33,1.12),(.34,1.18),(.27,1.23)], 'bsteel', 'chest', 18, 1, .90, angle=80, wob=lambda a, z: 1+.02*sin(4*a+1))
patch('bib', lambda u, v: Vector((mixf(-.16,.16,1-u)*(1-.92*v), -.335-.045*sin(pi*(.2+.6*v)), 1.16-.17*v)), 6, 3, .03, 'bsteel', 'chest', angle=80)
def cape(u, v):
    x = mixf(-1, 1, u); w = mixf(.29, .64, v**.72); wave = math.cos(u*pi*6.0+.15)
    f = .125*(v**.85)*wave; sway = .045*v*sin(u*pi*2.0+.4); z_hem = -.085*(v**1.35)*wave
    return Vector((x*w+sway, .25+.09*(1-x*x)+.24*v**1.25+f-.11*abs(x)**3*(1-v), 1.18-.76*v+z_hem+.04*x*x*v+.04*v**4))
patch('cape', cape, 28, 12, .042, 'capeb', lambda co: {'chest': 1-.5*max(0,min(1,(1.1-co.z)/.7)), 'hips': .5*max(0,min(1,(1.1-co.z)/.7))}, angle=80)
def rsq(hx, hy, c):
    return [(hx,hy-c),(hx-c,hy),(-hx+c,hy),(-hx,hy-c),(-hx,-hy+c),(-hx+c,-hy),(hx-c,-hy),(hx,-hy+c)]
for s, k in ((1,'l'), (-1,'r')):
    X = Matrix.Rotation(radians(90*s),4,'Y'); UA, LA, H = 'upperarm.'+k, 'lowerarm.'+k, 'hand.'+k
    lathe('sleeve', [(.105,.16),(.135,.26),(.128,.44),(.105,.52)], 'navy', UA, 12, at=(0,0,1.107), rot=X, angle=70)
    # blocky faceted pale steel pauldron standing clear of chest with crisp flat planes
    pv, pf = [], []
    rp = [(rsq(.252,.252,.042),-.150),(rsq(.278,.268,.044),-.015),(rsq(.242,.236,.042),.120),(rsq(.175,.170,.032),.175)]
    for pts, z in rp: pv += [(s*x, y, z) for x, y in pts]
    for r in range(len(rp)-1):
        a, b = r*8, (r+1)*8; pf += [(a+i, a+(i+1)%8, b+(i+1)%8, b+i) for i in range(8)]
    pf += [tuple(range(7,-1,-1)), tuple(range(24,32))]
    solid('plate', pv, pf, 'psteel', UA, Matrix.Translation((s*.435,0,1.185)) @ Matrix.Rotation(radians(s*14),4,'Y'), bevel=.009, angle=18)
    lathe('fore', [(.10,.44),(.175,.48),(.200,.57),(.175,.67),(.12,.71)], 'capeb', LA, 14, at=(0,0,1.107), rot=X, angle=70)
    lathe('cuff', [(.10,.66),(.15,.675),(.155,.73),(.12,.75)], 'silver', LA, 14, at=(0,0,1.107), rot=X, bevel=.012)
    ball('fist', (s*.825,.0,1.085), (.125,.115,.115), 'silver', H, 14, 9); ball('thumb', (s*.775,-.095,1.11), (.055,.06,.05), 'silver', H, 9, 6); 
    ball('knuckle', (s*.85,-.075,1.035), (.095,.065,.06), 'silver', H, 10, 6)
    x = s*.171
    lathe('leg', [(.155,-.02),(.172,.10),(.158,.28)], 'navy', 'upperleg.'+k, 12, at=(x,.0,.285), angle=70)
    lathe('boot', [(.152,.02),(.178,.10),(.172,.20),(.192,.31),(.152,.34)], 'boots', 'lowerleg.'+k, 14, at=(x,.01,0), angle=55)
    ball('foot', (x,-.085,.095), (.165,.235,.118), 'boots', 'foot.'+k, 14, 9)
# --- sword: broad pale blue blade with a ridge and curved tip, silver guard
G = slot
lathe('grip', [(.036,-.12),(.040,0),(.036,.13)], 'leather', 'handslot.r', 8, rot=G); ball('pommel', (0,0,0), (.06,.06,.055), 'silver', 'handslot.r', 10, 6, rot=G @ Matrix.Translation((0,0,-.16)))
tube('guard', [G @ Vector(p) for p in ((-.23,0,.24),(-.13,0,.17),(0,0,.155),(.13,0,.17),(.23,0,.24))], (.035,.05,.058,.05,.035), 'silver', 'handslot.r', 10, 1, 3, (G.to_3x3() @ Vector((0,1,0))).normalized())
st = [(.150,.17),(.165,.42),(.175,.70),(.155,.92),(.095,1.08),(.0,1.19)]; bv, bf = [], []
for w, z in st:
    c = .02*(z/1.19)**3; bv += [(-w+c,0,z),(c,-.070*min(1,w*8),z),(w+c,0,z),(c,.070*min(1,w*8),z)]
for i in range(len(st)-1):
    a = 4*i; bf += [(a+j, a+(j+1)%4, a+4+(j+1)%4, a+4+j) for j in range(4)]
solid('blade', bv, bf+[(3,2,1,0)], 'bsteel', 'handslot.r', G, .0, 16)
LITE = os.environ.get('IMS_LITE') == '1'
knight = join('IceKnight', rig, max_tris=4500 if LITE else None, protect=('shade', 'eye', 'glint') if LITE else None)
# --- round base: flatter grass with NO tufts over feet, thicker stone ring with fewer stones
lathe('soil', [(.55,-.02),(.58,-.02),(.59,.055),(.55,.075),(.28,.078),(0,.078)], 'grass', None, 24, angle=80, wob=lambda a, z: 1+.015*sin(6*a))
N = 6; edge = [2*pi*(i+.10*random.uniform(-1,1))/N for i in range(N)]
for i in range(N):
    a0, a1 = edge[i]+.026, (edge[(i+1)%N]+(2*pi if i == N-1 else 0))-.026; h = .088+.010*random.random(); r1 = .73+.012*random.random(); v = []; q = 4
    for t in range(q+1):
        a = mixf(a0, a1, t/q)
        for r, z in ((.54,-.105),(r1,-.105),(r1-.015,h-.022),(.55,h)): v.append((r*cos(a), r*sin(a), z))
    f = [(0,1,2,3), (4*q+3,4*q+2,4*q+1,4*q)]
    for t in range(q):
        for j in range(4): f.append((4*t+j, 4*t+4+j, 4*t+4+(j+1)%4, 4*t+(j+1)%4))
    solid('stone', v, f, 'castle2', None, bevel=.026, angle=25)
base = join('Base', max_tris=500 if LITE else None)
tris = lambda o: len(o.data.polygons)
print('TRIS', tris(knight), tris(base))
os.makedirs(OUT, exist_ok=True)
base.hide_render = True; bake(knight, OUT+'/IceKnight.png'); base.hide_render = False
bake(base, OUT+'/Base.png', 512); outline(knight, .017); outline(base, .014)
# --- battle stance: the pack's Idle breathing, with feet apart, sword raised, fist at the hip
def stance(src, name, step=2):
    ad = rig.animation_data_create(); A = bpy.data.actions[src]; ad.action = A
    if A.slots: ad.action_slot = A.slots[0]
    P = rig.pose.bones; up = bpy.context.view_layer.update; poses = []; blade = (hb.matrix_local.inverted() @ rig.matrix_world.inverted() @ G).to_3x3() @ Vector((0,0,1))
    def turn(b, q):
        h = P[b].matrix.translation.copy(); P[b].matrix = Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ P[b].matrix; up()
    def aim(b, d): turn(b, (P[b].matrix.to_3x3() @ Vector((0,1,0))).rotation_difference(Vector(d)))
    f0, f1 = (int(x) for x in A.frame_range); fr = list(range(f0, f1+1, step))
    for f in fr:
        bpy.context.scene.frame_set(f); up(); s = math.sin(2*pi*(f-f0)/(f1-f0))
        m = P['hips'].matrix.copy(); m.translation.z -= .13; P['hips'].matrix = m; up()
        for k, sg, fwd in (('l',1,-12),('r',-1,14)):
            q = Matrix.Rotation(radians(-41*sg),3,'Y') @ Matrix.Rotation(radians(fwd),3,'X'); q = q.to_quaternion()
            turn('upperleg.'+k, q); turn('foot.'+k, (Matrix.Rotation(radians(20*sg),3,'Z').to_quaternion() @ q.inverted()))
        turn('chest', Matrix.Rotation(radians(26),3,'X').to_quaternion()); turn('head', Matrix.Rotation(radians(-24),3,'X').to_quaternion())
        aim('upperarm.r', (-.60,-.38,-.70+.02*s)); aim('lowerarm.r', (-.22,-.95,.10+.04*s)); aim('hand.r', (-.22,-.95,.10))
        d = P['handslot.r'].matrix.to_3x3() @ blade; turn('hand.r', d.rotation_difference(Vector((-.70,-.10,.75+.03*s))))
        aim('upperarm.l', (.70,.10,-.70+.02*s)); aim('lowerarm.l', (.22,-.55,-.80)); aim('hand.l', (.10,-.70,-.70))
        poses.append({b.name: b.matrix_basis.copy() for b in P})
    N = bpy.data.actions.new(name); ad.action = N
    for f, ps in zip(fr, poses):
        for b in P:
            b.matrix_basis = ps[b.name]; b.keyframe_insert('location', frame=f); b.keyframe_insert('rotation_quaternion', frame=f)
    N.use_fake_user = True
stance('Idle', 'IMS_Stance')
bpy.ops.wm.save_as_mainfile(filepath=OUT+'/ice_knight.blend'); print('SAVED')
