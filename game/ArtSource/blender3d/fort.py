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
def block(group, x, y, z, w, d, h, mat='castle', rz=0, bevel=.028, j=.010):
    """one cut stone, slightly uneven"""
    c = [Vector((sx*w/2+j*(R()-.5)*2, sy*d/2+j*(R()-.5)*2, sz*h/2+j*(R()-.5)*2)) for sz in (-1,1) for sy in (-1,1) for sx in (-1,1)]
    o = solid('b', c, [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)], mat, None, Matrix.Translation((x,y,z)) @ Matrix.Rotation(rz,4,'Z'), bevel=bevel); return keep(group, o)
def wedge(group, cx, cy, r0, r1, a0, a1, z0, z1, mat='castle', t0=None, t1=None, bevel=.03, n=2):
    """curved stone of a round tower; t0,t1 = outer radius at the bottom and top"""
    t0 = t0 or r1; t1 = t1 or r1; v = []
    for i in range(n+1):
        a = a0+(a1-a0)*i/n; e = Vector((cos(a), sin(a), 0)); c = Vector((cx, cy, 0)); q = .010*(R()-.5)
        v += [c+e*(r0*t0/r1)+Vector((0,0,z0)), c+e*(t0+q)+Vector((0,0,z0)), c+e*(t1+q)+Vector((0,0,z1)), c+e*(r0*t1/r1)+Vector((0,0,z1))]
    f = [(3,2,1,0), tuple(4*n+i for i in range(4))]+[(4*i+j, 4*i+(j+1)%4, 4*i+4+(j+1)%4, 4*i+4+j) for i in range(n) for j in range(4)]
    return keep(group, solid('w', v, f, mat, None, None, bevel=bevel))
def flag(group, x, y, z, s=1):
    keep(group, lathe('pole', [(.035*s,0),(.03*s,.62*s)], 'pole', None, 8, at=(x,y,z))); keep(group, ball('knob', (x,y,z+.66*s), (.06*s,)*3, 'trim', None, 10, 7))
    f = lambda u, v: Vector((x+.03+u*.50*s, y+.05*s*sin(u*6.5), z+.58*s-v*.30*s*(1-.25*u)-.05*u*s+.03*sin(u*6)*s))
    keep(group, patch('flag', f, 10, 3, .02, 'flag', None))
def roof(group, cx, cy, r, z, h, rows=4, n=14):
    """overlapping tiles; each row a little steeper"""
    for k in range(rows):
        a, b = k/rows, (k+1)/rows; ra, rb = r*(1-a)**1.08, r*(1-b)**1.08; za, zb = z+h*a**1.02, z+h*b**1.02; m = max(5, n-2*k)
        for i in range(m):
            wedge(group, cx, cy, ra*.80, ra, 2*pi*(i+.5*(k%2))/m+.01, 2*pi*(i+1+.5*(k%2))/m-.01, za-.05, zb+.045, 'tile', ra+.035, max(rb, .02)+.035, bevel=.016, n=1)
def tower(g, cx, cy, r, h, flagsize=1.):
    """footing, courses, flared crown with battlements, pointed roof"""
    zs = 0; k = 0
    while zs < h-.01:
        hh = (h-.40)/3 if k else .40; rr = r*1.14 if k == 0 else r*(1.03-.05*zs/h); m = 7
        for i in range(m):
            a = 2*pi*(i+.5*(k%2))/m; wedge(g, cx, cy, rr*.62, rr, a+.005, a+2*pi/m-.005, zs, zs+hh-.003, 'castle' if R() > .15 else 'castle2', None, None, .018, 3)
        zs += hh; k += 1
    for i in range(9):
        a = 2*pi*i/9; wedge(g+'_top', cx, cy, r*.6, r*1.22, a+.01, a+2*pi/9-.01, zs, zs+.20, 'castle2', r*1.0, r*1.24); wedge(g+'_top', cx, cy, r*.7, r*1.24, a+.01, a+2*pi/9-.01, zs+.20, zs+.42, 'castle')
        wedge(g+'_top', cx, cy, r*.86, r*1.26, a+.15, a+2*pi/9-.15, zs+.42, zs+.80, 'castle')
    keep(g+'_top', lathe('dark', [(r*.85,zs+.40),(r*.85,zs+.84)], 'dark', None, 14, at=(cx,cy,0)))
    roof(g+'_roof', cx, cy, r*1.40, zs+.80, r*1.22); flag(g+'_roof', cx, cy, zs+.80+r*1.17, flagsize)
    for z in (h*.52,): # window
        keep(g, prism('win', [(-.07,0),(.07,0),(.07,.20),(.04,.27),(-.04,.27),(-.07,.20)], cy-r*1.03, cy-r*.8, 'dark', None, Matrix.Translation((cx,0,z)), .0))
def bannerflag(g, x, y, z, w, h):
    keep(g, tube('rod', [(x-w*.62,y,z),(x+w*.62,y,z)], (.028,.028), 'pole', None, 8, 1, 1, Vector((0,1,0))))
    o = [(-w/2,0),(w/2,0),(w/2,-h*.74),(0,-h),(-w/2,-h*.74)]
    keep(g, prism('cloth', o, y-.03, y+.0, 'trim', None, Matrix.Translation((x,0,z)), .008)); q = .84; keep(g, prism('cloth2', [(a*q, b*q-.05) for a, b in o], y-.045, y-.01, 'flag', None, Matrix.Translation((x,0,z)), .006))
    keep(g, prism('mark', [(a*w*.62, b*h*.50-h*.43) for a, b in FLAME], y-.062, y-.03, 'trim', None, Matrix.Translation((x,0,z)), .008))
FLAME = [(0,-.5),(.28,-.38),(.38,-.12),(.26,.16),(.17,.02),(.10,.26),(0,.56),(-.12,.28),(-.17,.04),(-.27,.20),(-.38,-.10),(-.28,-.38)]
def torch(x, y):
    keep('still', lathe('stand', [(.23,0),(.23,.10),(.13,.17),(.12,.52),(.24,.62),(.27,.76),(.18,.77)], 'pole', None, 12, at=(x,y,0), bevel=.01))
    keep('flame', lathe('fl', [(.03,.70),(.19,.83),(.20,.96),(.11,1.17),(.0,1.42)], 'flame', None, 10, at=(x,y,0), angle=80, wob=lambda a, z: 1+.15*sin(3*a+z*9)))
# ---- gatehouse
AW, AH = .78, 1.12        # half width and spring height of the arch
Y0, D = -.30, .62
for s in (-1, 1):
    z = 0; k = 0
    while z < 2.30:       # stone piers beside the door, two stones to a course
        h = .44 if k == 0 else .40; w = .62 if k == 0 else .54
        cut = (.5, .36, .62)[k%3]; x0 = AW+.30
        for a, b in ((0, cut), (cut, 1)): block('gate', s*(x0+w*(a+b)/2), Y0, z+h/2, w*(b-a)-.008, D+(.10 if k == 0 else 0), h-.006, 'castle' if R() > .25 else 'castle2')
        if z+h/2 < AH: block('arch', s*(AW+.14), Y0-.03, z+h/2, .28, D+.06, h-.006, 'castle2')
        z += h; k += 1
    TOP = z
    block('gate', s*(AW+.57), Y0, TOP+.09, .70, D+.14, .18, 'castle2')
    for dx in (-.23, .23): block('gate', s*(AW+.57)+dx, Y0-.16, TOP+.30, .24, .30, .24); block('gate', s*(AW+.57)+dx, Y0+.22, TOP+.30, .24, .26, .24)
    bannerflag('gate', s*(AW+.60), Y0-D/2-.05, TOP-.16, .50, 1.12); torch(s*(AW+.34), Y0-D/2-.50)
N = 9
for i in range(N):       # arch stones, the middle one is the big keystone
    a0, a1 = pi*i/N, pi*(i+1)/N; mid = i == N//2; r0, r1 = AW, AW+(.44 if mid else .28); y0, y1 = Y0-D/2-(.14 if mid else .06), Y0+D/2
    w = .0 if not mid else .05; pts = [(cos(a)*r, AH+sin(a)*r) for a, r in ((a0-w+.008, r0), (a0-w, r1), ((a0+a1)/2, r1+.01), (a1+w, r1), (a1+w-.008, r0), ((a0+a1)/2, r0))]
    keep('arch', prism('vous', pts, y0, y1, 'castle' if mid else 'castle2', None, None, .03))
for r in range(4):       # wall over the arch
    z0 = AH+.24+r*.27
    for i in range(6):
        x = -.90+.36*i+(.18 if r % 2 else 0); xe = min(abs(x)-.17, 9)
        if (max(0, xe))**2+(z0-AH)**2 > (AW+.24)**2 and abs(x) < 1.0: block('arch', x, Y0+.04, z0+.13, .35, D-.10, .264, 'castle' if R() > .3 else 'castle2')
for i in range(5): block('arch', -.80+.40*i, Y0-.08, AH+1.45, .26, .34, .24)
# ---- doors made of planks
for s in (-1, 1):
    n = 4; w = AW/n
    for i in range(n):
        x0, x1 = s*(i*w+.012), s*((i+1)*w-.004); t = lambda x: AH+math.sqrt(max(0, (AW-.01)**2-x*x))
        lo, hi = sorted((x0, x1)); keep('door_l' if s < 0 else 'door_r', prism('plank', [(lo,.02),(hi,.02),(hi,t(hi)),((lo+hi)/2,t((lo+hi)/2)),(lo,t(lo))], Y0-.10, Y0+.02, 'wood', None, None, .016))
    for z in (.30, 1.10): keep('door_l' if s < 0 else 'door_r', prism('bar', [(min(s*.04,s*(AW-.04)),z),(max(s*.04,s*(AW-.04)),z),(max(s*.04,s*(AW-.04)),z+.12),(min(s*.04,s*(AW-.04)),z+.12)], Y0-.14, Y0-.09, 'pole', None, None, .012))
bannerflag('door_c', 0, Y0-.17, 1.62, .70, 1.25)
keep('still', prism('inside', [(-AW,0),(AW,0),(AW,AH),(AW*.7,AH+AW*.7),(0,AH+AW),(-AW*.7,AH+AW*.7),(-AW,AH)], Y0+.28, Y0+.30, 'dark', None, None, 0))
# ---- keep behind the gate, towers, side walls
tower('keep', 0, .75, .80, 2.05, .9)
tower('tl', -2.42, .05, .60, 1.70); tower('tr', 2.42, .05, .60, 1.70)
for s, g in ((-1, 'wl'), (1, 'wr')):
    for r in range(3):
        for i in range(2): block(g, s*(3.24+.62*i+(.12 if r % 2 else 0)), .10+.06*i, .21+.42*r, .61, .46, .415, 'castle' if R() > .25 else 'castle2')
    for i in range(3): block(g, s*(3.10+.48*i), .05+.05*i, 1.40, .30, .44, .28)
# ---- ground, path, bushes, loose rocks (these stay)
keep('still', lathe('island', [(0,-.02),(4.35,-.02),(4.45,-.08),(4.5,-.20),(4.3,-.34),(0,-.36)][::-1], 'grass', None, 48, sy=.56, at=(0,-.35,0), bevel=0, angle=30, wob=lambda a, z: 1+.02*sin(7*a)+.015*sin(11*a+1)))
for i in range(34):
    a = 2*pi*i/34; rr = 4.42; k = 1+.02*sin(7*a)+.015*sin(11*a+1); block('still', rr*k*cos(a), -.35+rr*k*.56*sin(a), -.24, .62, .34, .34, 'castle2', math.atan2(.56*cos(a), -sin(a)), .05, .03)
for r in range(6):
    for i in range(3+r%2): block('still', (i-(1+.5*(r%2)))*.46+.03*(R()-.5), -.86-r*.33, .0, .43, .30, .09, 'castle2' if R() > .4 else 'castle', 0, .03, .03)
def bush(x, y, s):
    """leafy clump: many small pointed leaves round a dark core"""
    for i in range(3):
        cx, cy, cz, r = x+(i-1)*.22*s, y+.05*s*(i%2), (.17+.10*(i == 1))*s, (.20+.05*(i == 1))*s; keep('still', ball('core', (cx,cy,cz), (r,r*.9,r), 'bush', None, 8, 6))
        for k in range(26):
            z = 1-1.45*(k+.5)/26; a = k*2.4; n = Vector((sqrt(max(0,1-z*z))*cos(a), sqrt(max(0,1-z*z))*sin(a), z)); q = n.to_track_quat('Z', 'X').to_matrix() @ Matrix.Rotation(R()*6,3,'Z'); L = .105*s
            v = [Vector((cx,cy,cz))+n*r*1.0+q @ Vector(p)*L for p in ((-1.0,0,-.1),(0,.62,.12),(1.1,0,.32),(0,-.62,.12),(0,0,.42))]
            keep('still', solid('leaf', v, [(0,1,4),(1,2,4),(2,3,4),(3,0,4)], 'bush', None, None, 0, 10))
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
