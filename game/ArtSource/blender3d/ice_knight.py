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
# --- head
ball('face', (0,-.01,1.67), (.345,.335,.36), 'skin', 'head', 14, 8)
for s in (-1, 1): ball('eye', (s*.118,-.336,1.645), (.040,.020,.080), 'eye', 'head', 8, 6)
patch('dome', lambda u, v: sph(u*360, mixf(10, 90, v), .435), 20, 5, .03, 'steel', 'head', closed=True)
patch('jawback', lambda u, v: sph(mixf(62, 298, u), mixf(-52, 12, v), mixf(.40, .43, v)), 12, 3, .03, 'steel', 'head')
def chin(u, v):
    az = mixf(-66, 66, u); k = 1-abs(az)/66; return sph(az, mixf(-46, -13-5*k, v), mixf(.40, .440, v)+.055*k**1.5)
patch('chin', chin, 8, 2, .035, 'steel', 'head')
def brow(u, v):
    az = mixf(-74, 74, u); k = max(0, 1-abs(az)/42); lo = 14-6*k; hi = 29+12*k**1.4
    return sph(az, mixf(lo, hi, v), .455+.05*k)
patch('brow', brow, 12, 2, .045, 'gold', 'head', bevel=.008)
for s in (-1, 1): patch('cheek', lambda u, v, s=s: sph(s*mixf(50+4*(1-v), 73, u), mixf(-32, 17, v), .452), 2, 3, .04, 'gold', 'head', bevel=.008)
# raised crest over the helmet
n = 9; cv, cf = [], []
for i in range(n):
    t = i/(n-1); el = mixf(34, 158, t); h = .05+.085*sin(pi*min(1, t*1.15+.05)); w = .035+.055*sin(pi*t)
    b = sph(0, el, .425); p = sph(0, el, .43+h); cv += [(-w, b.y, b.z), (0, p.y, p.z), (w, b.y, b.z)]
for i in range(n-1):
    a = i*3; cf += [(a, a+1, a+4, a+3), (a+1, a+2, a+5, a+4)]
cf += [(0,2,1), (3*n-3, 3*n-2, 3*n-1)]
solid('crest', cv, cf, 'steel', 'head', bevel=.008)
# plume: a sheaf of locks curling back
lathe('socket', [(.05,0),(.085,.02),(.075,.09),(.05,.10)], 'gold', 'head', 10, at=(0,.13,2.115), rot=Matrix.Rotation(radians(-16),4,'X'))
main = [(0,.14,2.10),(0,.17,2.27),(0,.36,2.40),(0,.62,2.34),(0,.80,2.12),(0,.99,2.00)]
for i in range(13):
    a = 2.4*i; q = math.sqrt((i+.3)/13); ox, oz = cos(a)*q, sin(a)*q; L = 1-.10*random.random()
    pts = []
    for k, p in enumerate(main):
        s = (.03,.13,.19,.20,.16,.09)[k]; pts.append((p[0]+ox*s, .10+(p[1]-.10)*L+oz*s*.35, p[2]+oz*s+(.05+.07*random.random())*(k == 5)))
    pts = [(a, b, c+.07) for a, b, c in pts]; tube('lock', pts, (.04,.075,.10,.10,.07,.006), 'plume', 'head', 6, .8, 3)
# --- body
def spine(co): t = max(0, min(1, (co.z-.62)/.25)); return {'hips': 1-t, 'chest': t}
lathe('under', [(.20,.44),(.29,.50),(.29,.66),(.27,.80)], 'under', 'hips', 14, 1, .82)
lathe('breast', [(.255,.68),(.30,.76),(.355,.92),(.35,1.06),(.27,1.17),(.17,1.22)], 'steel', 'chest', 16, 1, .84, wob=lambda a, z: 1+.07*max(0, cos(a+pi/2))**6)
lathe('belt', [(.30,.60),(.325,.61),(.325,.70),(.30,.71)], 'leather', 'hips', 16, 1, .86, bevel=.008)
hexa = [(.10*cos(pi/3*i+pi/6), .655+.10*sin(pi/3*i+pi/6)) for i in range(6)]
prism('buckle', hexa, -.36, -.27, 'gold', 'hips', bevel=.02)
# skirt plates with gold hems, front opening for the tabard
for c0, c1 in ((22,78),(82,138),(142,218),(222,278),(282,338)):
    def sk(u, v, c0=c0, c1=c1, a=0., b=1., r=0.):
        v = mixf(a, b, v); az = mixf(c0, c1, u); bul = .02*sin(pi*u); k = mixf(.315, .435, v)+bul+r
        return Vector((k*sin(radians(az)), -k*.9*cos(radians(az)), mixf(.635, .415, v)+.03*abs(u-.5)*2*v))
    bn = (lambda co: {'hips': .55, 'upperleg.l': .45}) if 20 < c0 < 100 else (lambda co: {'hips': .55, 'upperleg.r': .45}) if c0 > 220 else 'hips'
    patch('plate', lambda u, v: sk(1-u, v), 4, 2, .025, 'steel', bn)
    patch('hem', lambda u, v: sk(1-u, v, a=.76, b=1.06, r=.012), 4, 1, .045, 'gold', bn, bevel=.006)
def shield_shape(s): return [(-.105*s,.62),(.105*s,.62),(.115*s,.44+.02*(1-s)),(0,.31+.05*(1-s)),(-.115*s,.44+.02*(1-s))]
T = Matrix.Translation((0,-.345,0)) @ Matrix.Translation((0,0,.62)) @ Matrix.Rotation(radians(-14),4,'X') @ Matrix.Translation((0,0,-.62))
prism('tab_gold', shield_shape(1), -.02, .02, 'gold', 'hips', T, .008); prism('tab_blue', shield_shape(.72), -.032, 0, 'blue', 'hips', T, .004)
prism('tab_mark', [(0,.55),(.038,.485),(0,.42),(-.038,.485)], -.042, 0, 'emblem', 'hips', T, .004); prism('tab_mark2', [(0,.512),(.016,.485),(0,.458),(-.016,.485)], -.046, 0, 'blue', 'hips', T, .002)
# scarf, clasps, cape
fold = lambda a, z: 1+.035*sin(5*a+z*14)+.03*sin(9*a-z*30)
lathe('scarf', [(.22,1.10),(.325,1.12),(.365,1.18),(.35,1.245),(.30,1.285),(.24,1.27)], 'blue', 'chest', 22, 1, .92, wob=fold, angle=80)
patch('bib', lambda u, v: Vector((mixf(-.24,.24,1-u)*(1-.82*v), -.30-.055*sin(pi*(.25+.6*v))-.03*cos((u-.5)*pi), 1.17-.20*v+.02*sin(u*14))), 8, 4, .03, 'blue', 'chest', angle=80)
for s in (-1, 1): lathe('clasp', [(.0,.03),(.045,.028),(.066,.012),(.07,-.02)], 'gold', 'chest', 12, at=(s*.235,-.262,1.10), rot=Matrix.Rotation(radians(s*38),4,'Z') @ Matrix.Rotation(radians(78),4,'X'))
def cape(u, v):
    x = mixf(-1, 1, u); w = mixf(.30, .60, v**.8); f = sin(u*pi*5+.6)*.055*v+.02*sin(u*17)*v
    return Vector((x*w, .24+.10*(1-x*x)+.32*v**1.5+f-.10*abs(x)**3*(1-v), 1.20-.86*v-.05*v*abs(sin(u*11.3))+.05*x*x*v))
def capew(co): t = max(0, min(1, (1.15-co.z)/.75)); return {'chest': 1-.55*t, 'hips': .55*t}
patch('cape', cape, 14, 7, .022, 'blue', capew, angle=80)
# --- arms (they point sideways in the rest pose)
for s, k in ((1,'l'), (-1,'r')):
    X = Matrix.Rotation(radians(90*s),4,'Y')   # lathe Z -> outward
    lathe('sleeve', [(.10,.16),(.115,.26),(.105,.42),(.10,.55)], 'under', lambda co, k=k: {('upperarm.' if abs(co.x) < .455 else 'lowerarm.')+k: 1}, 10, at=(0,0,1.107), rot=X)
    def paul(u, v, s=s, r=0., a=0., b=1.):
        v = mixf(a, b, v); th = u*2*pi; e = mixf(90, -12, v); c = cos(radians(e))
        q = Vector((c*cos(th)*(.215+r), c*sin(th)*(.225+r)*1.02, sin(radians(e))*(.20+r)))
        return Matrix.Translation((s*.375,0,1.125)) @ Matrix.Rotation(radians(s*26),4,'Y') @ q
    patch('paul', paul, 14, 4, .025, 'steel', 'upperarm.'+k, closed=True)
    patch('paulrim', lambda u, v: paul(u, v, r=.016, a=.80, b=1.06), 14, 1, .045, 'gold', 'upperarm.'+k, closed=True, bevel=.006)
    lathe('bracer', [(.095,.47),(.145,.48),(.15,.52),(.125,.60),(.12,.69),(.135,.71),(.10,.72)], 'steel', 'lowerarm.'+k, 12, at=(0,0,1.107), rot=X, angle=35)
    H = 'hand.'+k
    ball('palm', (s*.815,.005,1.095), (.105,.092,.095), 'leather', H, 10, 7)
    for j in range(4): ball('finger', (s*(.775+.046*0+.0), -.062, 1.142-.034*j) if False else (s*(.745+.047*j), -.07, 1.062), (.028,.050,.052), 'leather', H, 7, 5)
    ball('thumb', (s*.76,-.062,1.135), (.034,.052,.034), 'leather', H, 7, 5)
    # --- legs
    x = s*.171
    lathe('thigh', [(.13,0),(.14,.10),(.12,.24)], 'under', 'upperleg.'+k, 10, at=(x,.0,.285))
    lathe('boot', [(.125,.03),(.138,.10),(.128,.17),(.155,.24),(.160,.28),(.12,.29)], 'leather', 'lowerleg.'+k, 12, at=(x,.01,0), angle=50)
    ball('foot', (x,-.085,.075), (.135,.215,.100), 'leather', 'foot.'+k, 12, 8); lathe('sole', [(.115,0),(.125,.012),(.12,.04)], 'under', 'foot.'+k, 12, 1, 1.62, at=(x,-.08,-.002))
    patch('knee', lambda u, v, x=x: Vector((x+.135*sin(radians(mixf(-78,78,1-u)))*(1-.18*v), -.005-.155*cos(radians(mixf(-78,78,1-u)))-.04*sin(pi*(1-v)), mixf(.42,.265,v)+.03*cos(radians(mixf(-78,78,u))*1.1)*(1-2*v))), 4, 3, .03, 'steel', 'lowerleg.'+k, bevel=.008, angle=28)
# --- ice sword, held at the pack's grip point
G = slot @ Matrix.Rotation(radians(TILT[0]),4,'X') @ Matrix.Rotation(radians(TILT[1]),4,'Y')
lathe('grip', [(.034,-.13),(.038,0),(.034,.13)], 'leather', 'handslot.r', 8, at=(0,0,0), rot=G); ball('pommel', (0,0,0), (.066,.066,.062), 'gold', 'handslot.r', 10, 6, rot=G @ Matrix.Translation((0,0,-.18)))
prism('guard', [(-.20,.17),(-.215,.235),(-.12,.205),(.12,.205),(.215,.235),(.20,.17),(.10,.13),(-.10,.13)], -.055, .055, 'gold', 'handslot.r', G, .014)
w, d = .150, .062; bl = [(-w*.72,0,.19),(0,-d,.19),(w*.72,0,.19),(0,d,.19), (-w,0,.84),(-.02,-d*1.25,.76),(w,0,.92),(.02,d*1.25,.76), (0,0,1.27)]
solid('blade', bl, [(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,8),(5,6,8),(6,7,8),(7,4,8),(0,3,2,1)], 'ice', 'handslot.r', G, .006, 10)
knight = join('IceKnight', rig)
# --- round base: does not move with the skeleton
lathe('soil', [(.55,.0),(.60,.0),(.60,.06),(.56,.10),(.30,.125),(0,.13)], 'grass', None, 20, angle=80, wob=lambda a, z: 1+.02*sin(7*a))
N = 11; edge = [2*pi*(i+.18*random.uniform(-1,1))/N for i in range(N)]
for i in range(N):
    a0, a1 = edge[i]+.022, (edge[(i+1)%N]+(2*pi if i == N-1 else 0))-.022; h = .125+.02*random.random(); r1 = .70+.02*random.random(); v = []; q = 3
    for t in range(q+1):
        a = mixf(a0, a1, t/q)
        for r, z in ((.55,-.03),(r1,-.03),(r1-.012,h-.02),(.56,h)): v.append((r*cos(a), r*sin(a), z))
    f = [(0,1,2,3), (4*q+3,4*q+2,4*q+1,4*q)]
    for t in range(q):
        for j in range(4): f.append((4*t+j, 4*t+4+j, 4*t+4+(j+1)%4, 4*t+(j+1)%4))
    solid('stone', v, f, 'stone', None, bevel=.014, angle=25)
for a, sz in ((-2.5,1),(-2.75,.8),(-.75,.75),(-.5,1.05),(-.25,.8),(-1.75,.6),(.8,.9),(2.3,.9)):
    for j in range(3):
        b = a+(j-1)*.55; c = Vector((.54*cos(a), .54*sin(a), .11)); o = Vector((cos(b), sin(b), 0)); t = Vector((-sin(b), cos(b), 0)); l = .13*sz
        patch('leaf', lambda u, v, c=c, o=o, t=t, l=l: c+o*l*v+t*(u-.5)*l*.75*sin(pi*(.12+.88*v))+Vector((0,0,l*(.95*v-.45*v*v)+.02*abs(u-.5))), 2, 3, .008, 'leaf', None, angle=80)
base = join('Base')
tris = lambda o: len(o.data.polygons)
print('TRIS', tris(knight), tris(base))
os.makedirs(OUT, exist_ok=True)
base.hide_render = True; bake(knight, OUT+'/IceKnight.png'); base.hide_render = False
bake(base, OUT+'/Base.png', 512)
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
        m = P['hips'].matrix.copy(); m.translation.z -= .045; P['hips'].matrix = m; up()
        for k, sg, fwd in (('l',1,-10),('r',-1,12)):
            q = Matrix.Rotation(radians(-24*sg),3,'Y') @ Matrix.Rotation(radians(fwd),3,'X'); q = q.to_quaternion()
            turn('upperleg.'+k, q); turn('foot.'+k, (Matrix.Rotation(radians(18*sg),3,'Z').to_quaternion() @ q.inverted()))
        turn('chest', Matrix.Rotation(radians(7),3,'X').to_quaternion()); turn('head', Matrix.Rotation(radians(-7),3,'X').to_quaternion())
        aim('upperarm.r', (-.62,-.22,-.75+.02*s)); aim('lowerarm.r', (-.42,-.86,.16+.04*s)); aim('hand.r', (-.42,-.86,.16))
        d = P['handslot.r'].matrix.to_3x3() @ blade; turn('hand.r', d.rotation_difference(Vector((-.62,-.22,.80+.03*s))))
        aim('upperarm.l', (.70,.10,-.70+.02*s)); aim('lowerarm.l', (.22,-.55,-.80)); aim('hand.l', (.10,-.70,-.70))
        poses.append({b.name: b.matrix_basis.copy() for b in P})
    N = bpy.data.actions.new(name); ad.action = N
    for f, ps in zip(fr, poses):
        for b in P:
            b.matrix_basis = ps[b.name]; b.keyframe_insert('location', frame=f); b.keyframe_insert('rotation_quaternion', frame=f)
    N.use_fake_user = True
stance('Idle', 'IMS_Stance')
bpy.ops.wm.save_as_mainfile(filepath=OUT+'/ice_knight.blend'); print('SAVED')
