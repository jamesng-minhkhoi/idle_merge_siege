"""3D fort built from separate stones, so it can really break (D38).
blender -b --factory-startup -P fort.py -- <out>     shapes: A_Detailed_Unit_Fort_HUD_Concept.png + Concept_A (fort)"""
import bpy, sys, os, random, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from math import sqrt
from kit3d import *
import kit3d
OUT = sys.argv[sys.argv.index('--')+1]; random.seed(4)
bpy.ops.wm.read_factory_settings(use_empty=True)
R = random.random; PIECES = []     # (object, group, centre)
def keep(group, *obs):
    for o in obs: PIECES.append((o, group))
    return obs[0]
def last(): return kit3d.PARTS[-1][0]
def block(group, x, y, z, w, d, h, mat='castle', rz=0, bevel=.014, j=.008):
    """one cut stone, slightly uneven"""
    c = [Vector((sx*w/2+j*(R()-.5)*2, sy*d/2+j*(R()-.5)*2, sz*h/2+j*(R()-.5)*2)) for sz in (-1,1) for sy in (-1,1) for sx in (-1,1)]
    o = solid('b', c, [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)], mat, None, Matrix.Translation((x,y,z)) @ Matrix.Rotation(rz,4,'Z'), bevel=bevel); return keep(group, o)
def wedge(group, cx, cy, r0, r1, a0, a1, z0, z1, mat='castle', t0=None, t1=None, bevel=.015, n=2):
    """curved stone of a round tower; t0,t1 = outer radius at the bottom and top"""
    t0 = t0 or r1; t1 = t1 or r1; v = []
    for i in range(n+1):
        a = a0+(a1-a0)*i/n; e = Vector((cos(a), sin(a), 0)); c = Vector((cx, cy, 0)); q = .010*(R()-.5)
        v += [c+e*(r0*t0/r1)+Vector((0,0,z0)), c+e*(t0+q)+Vector((0,0,z0)), c+e*(t1+q)+Vector((0,0,z1)), c+e*(r0*t1/r1)+Vector((0,0,z1))]
    f = [(3,2,1,0), tuple(4*n+i for i in range(4))]+[(4*i+j, 4*i+(j+1)%4, 4*i+4+(j+1)%4, 4*i+4+j) for i in range(n) for j in range(4)]
    return keep(group, solid('w', v, f, mat, None, None, bevel=bevel))
def flag(group, x, y, z, s=1):
    keep(group, lathe('pole', [(.035*s,0),(.03*s,.62*s)], 'pole', None, 8, at=(x,y,z))); keep(group, ball('knob', (x,y,z+.66*s), (.06*s,)*3, 'trim', None, 8, 5))
    f = lambda u, v: Vector((x+.03+u*.50*s, y+.05*s*sin(u*6.5), z+.58*s-v*.30*s*(1-.25*u)-.05*u*s+.03*sin(u*6)*s))
    keep(group, patch('flag', f, 8, 2, .02, 'flag', None))
def roof(group, cx, cy, r, z, h, rows=4, n=14):
    """overlapping tiles; slightly concave roof line, thick lower lip, two brick-red tones"""
    for k in range(rows):
        a, b = k/rows, (k+1)/rows; ra, rb = r*(1-a)**1.32, r*(1-b)**1.32; za, zb = z+h*a, z+h*b; m = max(5, n-2*k)
        for i in range(m):
            mat = 'tile' if (i+k) % 2 == 0 else 'tile2'
            wedge(group, cx, cy, ra*.78, ra, 2*pi*(i+.5*(k%2))/m+.01, 2*pi*(i+1+.5*(k%2))/m-.01, za-.055, zb+.040, mat, ra+.068, max(rb, .02)+.024, bevel=.018, n=1)
def tower(g, cx, cy, r, h, flagsize=1.):
    """footing, courses, wider flared crown with visible dark window gaps, concave roof"""
    zs = 0; k = 0
    while zs < h-.01:
        hh = (h-.40)/3 if k else .40; rr = r*1.14 if k == 0 else r*(1.03-.05*zs/h); m = 7
        for i in range(m):
            a = 2*pi*(i+.5*(k%2))/m; wedge(g, cx, cy, rr*.62, rr, a+.003, a+2*pi/m-.003, zs, zs+hh-.002, 'castle' if R() > .15 else 'castle2', None, None, .011, 2)
        zs += hh; k += 1
    for i in range(9):
        a = 2*pi*i/9; wedge(g+'_top', cx, cy, r*.6, r*1.32, a+.006, a+2*pi/9-.006, zs, zs+.22, 'castle2', r*1.0, r*1.34, .014, 1); wedge(g+'_top', cx, cy, r*.7, r*1.34, a+.006, a+2*pi/9-.006, zs+.22, zs+.42, 'castle', None, None, .014, 1)
        wedge(g+'_top', cx, cy, r*.96, r*1.36, a+.20, a+2*pi/9-.20, zs+.42, zs+.88, 'castle', None, None, .014, 1)
    keep(g+'_top', lathe('dark', [(r*1.02,zs+.40),(r*1.02,zs+.90)], 'dark', None, 16, at=(cx,cy,0)))
    roof(g+'_roof', cx, cy, r*1.54, zs+.88, r*1.30); flag(g+'_roof', cx, cy, zs+.88+r*1.22, flagsize)
    for z in (h*.54,): # window
        keep(g, prism('win', [(-.07,0),(.07,0),(.07,.20),(.04,.27),(-.04,.27),(-.07,.20)], cy-r*1.04, cy-r*.78, 'dark', None, Matrix.Translation((cx,0,z)), .0))
def bannerflag(g, x, y, z, w, h):
    keep(g, tube('rod', [(x-w*.62,y,z),(x+w*.62,y,z)], (.028,.028), 'pole', None, 8, 1, 1, Vector((0,1,0))))
    o = [(-w/2,0),(w/2,0),(w/2,-h*.74),(0,-h),(-w/2,-h*.74)]
    keep(g, prism('cloth', o, y-.03, y+.0, 'trim', None, Matrix.Translation((x,0,z)), .008)); q = .84; keep(g, prism('cloth2', [(a*q, b*q-.05) for a, b in o], y-.045, y-.01, 'flag', None, Matrix.Translation((x,0,z)), .006))
    keep(g, prism('mark', [(a*w*.80, b*h*.56-h*.43) for a, b in FLAME], y-.064, y-.030, 'trim', None, Matrix.Translation((x,0,z)), .008))
    dw, dh, dy = w*.145, h*.135, -h*.47
    keep(g, prism('hole', [(0, dy-dh), (dw, dy), (0, dy+dh), (-dw, dy)], y-.076, y-.056, 'flag', None, Matrix.Translation((x,0,z)), .004))
FLAME = [(0,-.48),(.26,-.40),(.41,-.16),(.38,.08),(.27,.26),(.18,.04),(.12,.34),(0,.58),(-.12,.34),(-.18,.04),(-.27,.26),(-.38,.08),(-.41,-.16),(-.26,-.40)]
def torch(x, y):
    keep('still', lathe('stand', [(.23,0),(.23,.10),(.13,.17),(.12,.52),(.24,.62),(.27,.76),(.18,.77)], 'pole', None, 12, at=(x,y,0), bevel=.01))
    # stylised 3-tongue flame: orange outside, glowing yellow core visible front & back
    keep('flame', tube('fl_c', [(x,y,.72),(x,y,.92),(x-.02,y,1.16),(x+.03,y,1.38),(x+.01,y,1.50)], (.11,.20,.14,.065,.006), 'flame_o', None, 8, .82, 2, Vector((0,1,0))))
    keep('flame', tube('fl_l', [(x-.08,y,.74),(x-.19,y-.01,.92),(x-.24,y-.01,1.08),(x-.18,y,1.24)], (.065,.115,.065,.006), 'flame_o', None, 6, .78, 2, Vector((0,1,0))))
    keep('flame', tube('fl_r', [(x+.08,y,.74),(x+.19,y+.01,.94),(x+.24,y+.01,1.11),(x+.17,y,1.27)], (.065,.115,.065,.006), 'flame_o', None, 6, .78, 2, Vector((0,1,0))))
    keep('flame', lathe('fl_core', [(.04,.74),(.14,.86),(.13,1.00),(.07,1.14),(.0,1.24)], 'flame_y', None, 8, sx=1.0, sy=.72, at=(x,y-.095,0), angle=80))
    keep('flame', lathe('fl_core_b', [(.035,.74),(.12,.86),(.11,.98),(.05,1.10),(.0,1.18)], 'flame_y', None, 6, sx=1.0, sy=.65, at=(x,y+.095,0), angle=80))
# ---- gatehouse
AW, AH, AP = .78, 1.12, .18   # half width, spring height, and gentle point lift of the arch
def arch_pt(a, r): return (cos(a)*r, AH+sin(a)*r+AP*(1.0-abs(cos(a)))**1.3)
Y0, D = -.30, .62
for s in (-1, 1):
    z = 0; k = 0
    while z < 2.30:       # stone piers beside the door, two stones to a course
        h = .44 if k == 0 else .40; w = .62 if k == 0 else .54
        cut = (.5, .36, .62)[k%3]; x0 = AW+.30
        for a, b in ((0, cut), (cut, 1)): block('gate', s*(x0+w*(a+b)/2), Y0, z+h/2, w*(b-a)-.003, D+(.10 if k == 0 else 0), h-.003, 'castle' if R() > .25 else 'castle2')
        if z+h/2 < AH: block('arch', s*(AW+.14), Y0-.03, z+h/2, .28, D+.06, h-.003, 'castle2')
        z += h; k += 1
    TOP = z
    block('gate', s*(AW+.57), Y0, TOP+.09, .70, D+.14, .18, 'castle2')
    for dx in (-.23, .23): block('gate', s*(AW+.57)+dx, Y0-.16, TOP+.30, .24, .30, .24); block('gate', s*(AW+.57)+dx, Y0+.22, TOP+.30, .24, .26, .24)
    bannerflag('gate', s*(AW+.60), Y0-D/2-.05, TOP-.16, .50, 1.12); torch(s*(AW+.34), Y0-D/2-.50)
N = 9
for i in range(N):       # slightly pointed arch stones, middle one is the keystone
    a0, a1 = pi*i/N, pi*(i+1)/N; mid = i == N//2; r0, r1 = AW, AW+(.36 if mid else .28); y0, y1 = Y0-D/2-(.14 if mid else .06), Y0+D/2
    w = .0 if not mid else .05; pts = [arch_pt(a, r) for a, r in ((a0-w+.004, r0), (a0-w, r1), ((a0+a1)/2, r1+.01), (a1+w, r1), (a1+w-.004, r0), ((a0+a1)/2, r0))]
    keep('arch', prism('vous', pts, y0, y1, 'castle' if mid else 'castle2', None, None, .014))
for r in range(4):       # wall over the arch
    z0 = AH+.24+r*.27
    for i in range(6):
        x = -.90+.36*i+(.18 if r % 2 else 0); xe = max(0, abs(x)-.17)
        arch_top = AH + (math.sqrt(max(0, (AW+.24)**2-xe*xe)) + AP*(1.0-min(1.0, xe/(AW+.24)))**1.3)
        if z0 > arch_top and abs(x) < 1.0: block('arch', x, Y0+.04, z0+.13, .356, D-.10, .267, 'castle' if R() > .3 else 'castle2')
for i in range(5): block('arch', -.80+.40*i, Y0-.08, AH+1.45, .26, .34, .24)
# ---- doors made of planks
for s in (-1, 1):
    n = 4; w = AW/n
    for i in range(n):
        x0, x1 = s*(i*w+.012), s*((i+1)*w-.004); t = lambda x: AH+math.sqrt(max(0, (AW-.01)**2-x*x))+AP*(1.0-min(1.0, abs(x)/AW))**1.3
        lo, hi = sorted((x0, x1)); keep('door_l' if s < 0 else 'door_r', prism('plank', [(lo,.02),(hi,.02),(hi,t(hi)),((lo+hi)/2,t((lo+hi)/2)),(lo,t(lo))], Y0-.10, Y0+.02, 'wood', None, None, .014))
    for z in (.30, 1.10): keep('door_l' if s < 0 else 'door_r', prism('bar', [(min(s*.04,s*(AW-.04)),z),(max(s*.04,s*(AW-.04)),z),(max(s*.04,s*(AW-.04)),z+.12),(min(s*.04,s*(AW-.04)),z+.12)], Y0-.14, Y0-.09, 'pole', None, None, .010))
bannerflag('door_c', 0, Y0-.17, 1.62, .70, 1.25)
in_pts = [(-AW,0),(AW,0)] + [arch_pt(pi*i/8, AW) for i in range(9)]
keep('still', prism('inside', in_pts, Y0+.28, Y0+.30, 'dark', None, None, 0))
# ---- keep behind the gate, towers, side walls
tower('keep', 0, .75, .80, 2.12, .9)
tower('tl', -2.42, .05, .55, 1.96); tower('tr', 2.42, .05, .55, 1.96)
for s, g in ((-1, 'wl'), (1, 'wr')):
    for r in range(3):
        for i in range(2): block(g, s*(3.24+.62*i+(.12 if r % 2 else 0)), .10+.06*i, .21+.42*r, .616, .46, .417, 'castle' if R() > .25 else 'castle2')
    for i in range(3): block(g, s*(3.10+.48*i), .05+.05*i, 1.40, .30, .44, .28)
# ---- ground, path, bushes, loose rocks (these stay)
keep('still', lathe('island', [(0,-.02),(4.35,-.02),(4.45,-.08),(4.5,-.20),(4.3,-.34),(0,-.36)][::-1], 'grass', None, 48, sy=.56, at=(0,-.35,0), bevel=0, angle=30, wob=lambda a, z: 1+.02*sin(7*a)+.015*sin(11*a+1)))
for i in range(34):
    a = 2*pi*i/34; rr = 4.42; k = 1+.02*sin(7*a)+.015*sin(11*a+1); block('still', rr*k*cos(a), -.35+rr*k*.56*sin(a), -.24, .62, .34, .34, 'castle2', math.atan2(.56*cos(a), -sin(a)), .025, .025)
for r in range(6):
    for i in range(3+r%2): block('still', (i-(1+.5*(r%2)))*.46+.03*(R()-.5), -.86-r*.33, .0, .43, .30, .09, 'castle2' if R() > .4 else 'castle', 0, .016, .02)
def bush(x, y, s):
    """leafy clump: fewer, larger, rounder overlapping leaves in two greens"""
    for i in range(3):
        cx, cy, cz, r = x+(i-1)*.24*s, y+.05*s*(i%2), (.17+.10*(i == 1))*s, (.20+.05*(i == 1))*s; keep('still', ball('core', (cx,cy,cz), (r,r*.92,r*.95), 'bush', None, 7, 4))
        for k in range(7):
            z = 1.0 - 1.32*(k+.4)/7.0; a = k*2.399 + i*1.1; n = Vector((sqrt(max(0,1-z*z))*cos(a), sqrt(max(0,1-z*z))*sin(a), z)); q = n.to_track_quat('Z', 'X').to_matrix() @ Matrix.Rotation(R()*6,3,'Z'); L = .16*s*(.9+.22*R())
            mat = 'bush2' if (z > .15 or k % 2 == 0) else 'bush'
            keep('still', ball('leaf', Vector((cx,cy,cz))+n*r*.88, (L*1.08, L*.90, L*.52), mat, None, 5, 3, rot=q.to_4x4()))
for x, y, s in ((-3.05,-.62,1.2),(3.10,-.60,1.15),(-1.86,-.62,.8),(1.88,-.60,.85),(-3.9,-.15,1.1),(3.95,-.1,1.),(-2.3,-.95,.7),(2.55,-.92,.7)): bush(x, y, s)
for x, y, s in ((-2.65,-.80,.30),(2.75,-.78,.32),(-3.55,-.60,.26),(3.55,-.66,.24)): keep('still', lathe('rock', [(0,-.05),(s,-.02),(s*1.05,s*.45),(s*.55,s*.95),(0,s)], 'castle2', None, 7, at=(x,y,0), bevel=.03, angle=20, wob=lambda a, z: 1+.12*sin(2*a+x)))
# ---- one texture for everything, then back to separate stones
obs = [o for o, g in PIECES]; GROUPS = [g for o, g in PIECES]; MATS = [o.data.materials[0].name for o in obs]; print('PIECES', len(obs))
bpy.ops.object.select_all(action='DESELECT')
for n, (o, g) in enumerate(PIECES):
    at = o.data.attributes.new('piece', 'INT', 'FACE'); at.data.foreach_set('value', [n]*len(o.data.polygons)); o.select_set(True)
bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); fort = obs[0]; fort.name = 'Fort'; kit3d.PARTS.clear()
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=radians(66), island_margin=.0008, area_weight=.2); bpy.ops.object.mode_set(mode='OBJECT')
fort.data.calc_loop_triangles(); print('TRIS', len(fort.data.loop_triangles)); m = bake(fort, OUT+'/Fort.png', 2048, 12); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .85
ids = [0]*len(fort.data.polygons); fort.data.attributes['piece'].data.foreach_get('value', ids); src = fort.data; import numpy as np
co = np.empty(len(src.vertices)*3); src.vertices.foreach_get('co', co); co = co.reshape(-1,3); uvl = src.uv_layers.active.data
by = {}
for p in src.polygons: by.setdefault(ids[p.index], []).append(p)
for n, ps in by.items():
    vi = {}; 
    for p in ps:
        for v in p.vertices: vi.setdefault(v, len(vi))
    pts = co[list(vi)]; c = (pts.min(0)+pts.max(0))/2; me = bpy.data.meshes.new(f's{n}'); me.from_pydata((pts-c).tolist(), [], [[vi[v] for v in p.vertices] for p in ps]); uv = me.uv_layers.new(name='UVMap')
    uv.data.foreach_set('uv', [x for p in ps for l in p.loop_indices for x in uvl[l].uv]); me.materials.append(m); me.polygons.foreach_set('use_smooth', [p.use_smooth for p in ps]); me.update()
    o = bpy.data.objects.new(f'{GROUPS[n]}.{n:03d}', me); o['group'] = GROUPS[n]; o['mat'] = MATS[n]; o.location = c; bpy.context.collection.objects.link(o)
bpy.data.objects.remove(fort); bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=OUT+'/fort.blend'); print('SAVED')
