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
# --- head: smooth silver helmet, raised lower band, small face opening with a thin gold frame
C = (0,0,1.60); HD = lambda az, el, r: sph(az, el, r, C, (.96,1.06,1.03))
ball('face', (0,-.02,1.58), (.40,.40,.40), 'skin', 'head', 16, 10)
ball('shade', (0,-.040,1.70), (.405,.405,.215), 'dark', 'head', 16, 8)
for s in (-1, 1):
    ball('eye', (s*.125,-.425,1.555), (.060,.020,.050), 'dark', 'head', 10, 8)
    tube('frown', [(s*.02,-.445,1.615),(s*.13,-.432,1.66),(s*.27,-.36,1.71)], (.030,.038,.022), 'dark', 'head', 6, 1, 3, Vector((0,1,0)))
def dome(u, v):
    az = u*360-180; k = max(0, 1-abs(az)/52); lo = 6+(4*(1-k)-3*k if k > 0 else 0)*min(1, k*4)
    e = mixf(lo, 90, v); ridge = .035*math.exp(-(az/15)**2)*max(0, cos(radians(e*1.05)))+(.03*math.exp(-((abs(az)-180)/15)**2))*cos(radians(e)); return HD(az, e, .475+ridge)
patch('dome', dome, 36, 8, .035, 'silver', 'head', closed=True, angle=60)
patch('band', lambda u, v: HD(mixf(43, 317, u), mixf(-44, 9, v), mixf(.455, .50, min(1, v*1.6))), 26, 4, .05, 'silver', 'head', bevel=.012, angle=50)
patch('chin', lambda u, v: HD(mixf(-48, 48, u), mixf(-56, -30-3*(1-abs(2*u-1)), v), mixf(.42, .50, v)+.02*(1-abs(2*u-1))), 10, 2, .05, 'silver', 'head', bevel=.012, angle=50)
fr = [(0,3),(16,6),(32,10),(43,10),(46,0),(45,-14),(39,-28),(20,-33),(0,-35)]
tube('frame', [HD(a, e, .497) for a, e in fr]+[HD(-a, e, .497) for a, e in fr[-2::-1]], [.040]*(2*len(fr)-1), 'trim', 'head', 8, 1, 3, Vector((.1,.9,.3)))
cv, cf, n = [], [], 13   # low ridge that comes to a point on the forehead
for i in range(n):
    t = i/(n-1); e = mixf(14, 128, t); w = .105*sin(pi*min(1, .12+t*.95))**.8+.004; b = HD(0, e, .485); q = HD(0, e, .52+.055*sin(pi*min(1, t*1.05)))
    cv += [(-w, b.y, b.z), (0, q.y, q.z), (w, b.y, b.z)]
for i in range(n-1):
    a = i*3; cf += [(a, a+1, a+4, a+3), (a+1, a+2, a+5, a+4)]
solid('crest', cv, cf+[(0,2,1), (3*n-3, 3*n-2, 3*n-1)], 'silver', 'head', bevel=.01, angle=40)
# plume: one smooth curl made of a few broad strands, tip flicking up
main = [(0,-.02,2.03),(0,-.03,2.22),(0,.17,2.40),(0,.47,2.38),(0,.74,2.12),(0,.95,1.93),(0,1.22,2.02)]
rad = (.10,.17,.225,.225,.18,.11,.008)
for ox, oz, sc, L, dz in ((0,0,1.06,1,0),(.085,.05,.80,.93,.03),(-.085,.05,.80,.90,-.03),(.06,-.10,.72,.80,-.05),(-.06,-.10,.72,.84,.05),(0,.11,.70,.88,.08)):
    tube('plume', [(x+ox*min(1,k*.6)*(1 if k < 5 else .35 if k < 6 else 0), .04+(y-.04)*L, z+oz*min(1,k*.6)*(1 if k < 5 else .3 if k < 6 else 0)+dz*(max(0,k-3) if k < 5 else .3)) for k, (x,y,z) in enumerate(main)], [a*sc for a in rad], 'plumeb', 'head', 12, .72, 5)
# --- body: dark blue tunic, steel chest, simple grey-blue scarf, brown belt
lathe('tunic', [(.18,.40),(.36,.415),(.345,.48),(.29,.62),(.30,.78),(.29,.95)], 'navy', lambda co: {'hips': 1-max(0,min(1,(co.z-.6)/.25)), 'chest': max(0,min(1,(co.z-.6)/.25))}, 20, 1, .86, angle=70, wob=lambda a, z: 1+(.05*sin(6*a+.6) if z < .5 else 0))
lathe('chest', [(.27,.74),(.335,.82),(.37,.96),(.34,1.09),(.22,1.17)], 'navy', 'chest', 20, 1, .84, angle=60, wob=lambda a, z: 1+.09*max(0, cos(a+pi/2))**8)
lathe('belt', [(.29,.585),(.325,.60),(.325,.685),(.29,.70)], 'leather', 'hips', 20, 1, .88, bevel=.01); prism('buckle', [(-.06,.59),(.06,.59),(.06,.695),(-.06,.695)], -.335, -.27, 'trim', 'hips', bevel=.018)
lathe('scarf', [(.24,1.08),(.36,1.10),(.375,1.17),(.30,1.23)], 'bsteel', 'chest', 20, 1, .92, angle=80, wob=lambda a, z: 1+.03*sin(4*a+1))
patch('bib', lambda u, v: Vector((mixf(-.27,.27,1-u)*(1-.93*v), -.325-.075*sin(pi*(.2+.6*v)), 1.15-.27*v)), 8, 4, .035, 'bsteel', 'chest', angle=80)
def cape(u, v):
    x = mixf(-1, 1, u); w = mixf(.31, .56, v**.75); f = .07*v*sin(u*pi*4+.4)
    return Vector((x*w, .25+.09*(1-x*x)+.17*v**1.2+f-.12*abs(x)**3*(1-v), 1.17-.86*v-.05*v*cos(u*pi*4+.4)+.05*x*x*v+.05*v**4))
patch('cape', cape, 24, 9, .035, 'capeb', lambda co: {'chest': 1-.5*max(0,min(1,(1.1-co.z)/.7)), 'hips': .5*max(0,min(1,(1.1-co.z)/.7))}, angle=80)
for s, k in ((1,'l'), (-1,'r')):
    X = Matrix.Rotation(radians(90*s),4,'Y'); UA, LA, H = 'upperarm.'+k, 'lowerarm.'+k, 'hand.'+k
    lathe('sleeve', [(.10,.16),(.125,.26),(.12,.44),(.10,.52)], 'navy', UA, 12, at=(0,0,1.107), rot=X, angle=70)
    # one blocky plate, wide at the bottom, flat on top
    v = [(-.20,-.215,-.12),(.20,-.215,-.12),(.20,.215,-.12),(-.20,.215,-.12),(-.225,-.24,.02),(.215,-.24,.02),(.215,.24,.02),(-.225,.24,.02),(-.13,-.15,.17),(.11,-.15,.17),(.11,.15,.17),(-.13,.15,.17)]
    f = [(3,2,1,0),(8,9,10,11)]+[(a+i, a+(i+1)%4, a+4+(i+1)%4, a+4+i) for a in (0,4) for i in range(4)]
    solid('plate', [(s*x,y,z) for x,y,z in v], f, 'bsteel', UA, Matrix.Translation((s*.385,0,1.165)) @ Matrix.Rotation(radians(s*24),4,'Y'), bevel=.03, angle=25)
    lathe('fore', [(.10,.44),(.175,.48),(.200,.57),(.175,.67),(.12,.71)], 'capeb', LA, 14, at=(0,0,1.107), rot=X, angle=70)
    lathe('cuff', [(.10,.66),(.15,.675),(.155,.73),(.12,.75)], 'silver', LA, 14, at=(0,0,1.107), rot=X, bevel=.012)
    ball('fist', (s*.825,.0,1.085), (.125,.115,.115), 'silver', H, 14, 9); ball('thumb', (s*.775,-.095,1.11), (.055,.06,.05), 'silver', H, 9, 6); 
    ball('knuckle', (s*.85,-.075,1.035), (.095,.065,.06), 'silver', H, 10, 6)
    x = s*.171
    lathe('leg', [(.13,-.02),(.15,.08),(.135,.24)], 'navy', 'upperleg.'+k, 12, at=(x,.0,.285), angle=70)
    lathe('boot', [(.13,.03),(.15,.09),(.145,.17),(.165,.26),(.13,.285)], 'boots', 'lowerleg.'+k, 14, at=(x,.01,0), angle=60)
    ball('foot', (x,-.085,.085), (.150,.225,.110), 'boots', 'foot.'+k, 14, 9)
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
knight = join('IceKnight', rig)
# --- round base: does not move with the skeleton
lathe('soil', [(.55,.0),(.60,.0),(.62,.05),(.58,.09),(.30,.105),(0,.11)], 'grass', None, 20, angle=80, wob=lambda a, z: 1+.02*sin(7*a))
N = 9; edge = [2*pi*(i+.18*random.uniform(-1,1))/N for i in range(N)]
for i in range(N):
    a0, a1 = edge[i]+.022, (edge[(i+1)%N]+(2*pi if i == N-1 else 0))-.022; h = .09+.012*random.random(); r1 = .70+.012*random.random(); v = []; q = 3
    for t in range(q+1):
        a = mixf(a0, a1, t/q)
        for r, z in ((.55,-.07),(r1,-.07),(r1-.012,h-.02),(.56,h)): v.append((r*cos(a), r*sin(a), z))
    f = [(0,1,2,3), (4*q+3,4*q+2,4*q+1,4*q)]
    for t in range(q):
        for j in range(4): f.append((4*t+j, 4*t+4+j, 4*t+4+(j+1)%4, 4*t+(j+1)%4))
    solid('stone', v, f, 'castle2', None, bevel=.022, angle=25)
for a, sz in ((-2.5,1),(-2.75,.8),(-.75,.75),(-.5,1.05),(-.25,.8),(-1.75,.6),(.8,.9),(2.3,.9)):
    for j in range(3):
        b = a+(j-1)*.55; c = Vector((.54*cos(a), .54*sin(a), .11)); o = Vector((cos(b), sin(b), 0)); t = Vector((-sin(b), cos(b), 0)); l = .13*sz
        patch('leaf', lambda u, v, c=c, o=o, t=t, l=l: c+o*l*v+t*(u-.5)*l*.75*sin(pi*(.12+.88*v))+Vector((0,0,l*(.95*v-.45*v*v)+.02*abs(u-.5))), 2, 3, .008, 'leaf', None, angle=80)
base = join('Base')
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
        m = P['hips'].matrix.copy(); m.translation.z -= .085; P['hips'].matrix = m; up()
        for k, sg, fwd in (('l',1,-10),('r',-1,12)):
            q = Matrix.Rotation(radians(-33*sg),3,'Y') @ Matrix.Rotation(radians(fwd),3,'X'); q = q.to_quaternion()
            turn('upperleg.'+k, q); turn('foot.'+k, (Matrix.Rotation(radians(18*sg),3,'Z').to_quaternion() @ q.inverted()))
        turn('chest', Matrix.Rotation(radians(20),3,'X').to_quaternion()); turn('head', Matrix.Rotation(radians(-19),3,'X').to_quaternion())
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
