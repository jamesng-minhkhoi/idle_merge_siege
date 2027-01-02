"""Shared start and end of every 3D troop: skeleton, grip, stone base, battle stance, baking, saving.
A troop file does:  from troop import *;  T = start(seed)  ... shapes ...  finish(T, 'E02', pose=dict(...), clips=dict(...), mirror=True)
Run: blender -b --factory-startup -P e02_flame_knight.py -- <Knight.glb> <out folder>   (IMS_LITE=1 = phone model)"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit3d import *
import kit3d
mixf = lambda a, b, t: a+(b-a)*t
LITE = os.environ.get('IMS_LITE') == '1'

def start(seed=4):
    """Clears the scene, loads the skeleton. T.G = grip matrix at the right hand: local +Z runs along the weapon, away from the hand."""
    class T: pass
    T.src, T.out = sys.argv[sys.argv.index('--')+1:][:2]; os.makedirs(T.out, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 30
    bpy.ops.import_scene.gltf(filepath=T.src)
    T.rig = rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    bpy.context.view_layer.update(); hb = rig.data.bones['handslot.r']
    T.G = rig.matrix_world @ hb.matrix_local @ (rig.matrix_world @ rig.pose.bones['handslot.r'].matrix).inverted() @ bpy.data.objects['1H_Sword'].matrix_world
    # T.SH = shield matrix at the left hand (bone 'handslot.l'): build the shield round the origin, front towards -Y, top towards +Z
    T.SH = Matrix(((-1,0,0,.88),(0,0,-1,-.02),(0,-1,0,1.21),(0,0,0,1)))
    for o in list(bpy.data.objects):
        if o.type != 'ARMATURE': bpy.data.objects.remove(o)
    random.seed(seed); return T

def _g01_portrait_stone_base():
    random.seed(4)
    lathe('soil', [(.55,-.02),(.58,-.02),(.59,.055),(.55,.075),(.28,.078),(0,.078)], 'grass', None, 24, angle=80, wob=lambda a, z: 1+.015*sin(6*a))
    N = 10; edge = [2*pi*(i+.10*random.uniform(-1,1))/N for i in range(N)]
    for i in range(N):
        a0, a1 = edge[i]+.026, (edge[(i+1)%N]+(2*pi if i == N-1 else 0))-.026; h = .108+.035*random.random(); r1 = .73+.012*random.random(); v = []; q = 4
        for t in range(q+1):
            a = mixf(a0, a1, t/q)
            for r, z in ((.54,-.105),(r1,-.105),(r1-.015,h-.022),(.55,h)): v.append((r*cos(a), r*sin(a), z))
        f = [(0,1,2,3), (4*q+3,4*q+2,4*q+1,4*q)]
        for t in range(q):
            for j in range(4): f.append((4*t+j, 4*t+4+j, 4*t+4+(j+1)%4, 4*t+(j+1)%4))
        solid('stone', v, f, 'portraitStone', None, bevel=.025, angle=25)
    for a in (-2.58, -1.05, .4, 2.0):
        for j in range(3):
            angle = a + (j-1)*.23
            root = Vector((.44*cos(a),.44*sin(a),.08))
            end = Vector((.59*cos(angle),.59*sin(angle),.16+.06*(j%2)))
            side = (end-root).cross(Vector((0,0,1))).normalized()*.043
            mid = (root+end)*.5 + Vector((0,0,.025))
            verts=[root,mid+side,end,mid-side,mid+Vector((0,0,.025)),mid-Vector((0,0,.015))]
            faces=[(0,1,4),(1,2,4),(2,3,4),(3,0,4),(0,5,1),(1,5,2),(2,5,3),(3,5,0)]
            solid('base_leaf',verts,faces,'bush2' if j==1 else 'bush',None,angle=45)
    return join('Base', max_tris=950 if LITE else None)

def stone_base(portrait=False):
    if portrait: return _g01_portrait_stone_base()
    random.seed(4)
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
    return join('Base', max_tris=500 if LITE else None)

# drop = hips lowered; legs = (sideways spread, left foot forward, right foot forward) in degrees; chest, head = turn in degrees
# shield = (direction its front faces, direction its top points), or None
# aims = [(bone, direction, small up-down sway)] applied in order; weapon = direction of the weapon (T.G +Z), or None
POSE = dict(drop=.13, legs=(41,-12,14), chest=26, head=-24, weapon=(-.70,-.10,.75), shield=None, aims=[
    ('upperarm.r',(-.60,-.38,-.70),.02), ('lowerarm.r',(-.22,-.95,.10),.04), ('hand.r',(-.22,-.95,.10),0),
    ('upperarm.l',(.70,.10,-.70),.02), ('lowerarm.l',(.22,-.55,-.80),0), ('hand.l',(.10,-.70,-.70),0)])

def _stance(T, pose, step=2):
    c = dict(POSE); c.update(pose or {}); rig = T.rig; hb = rig.data.bones['handslot.r']
    ad = rig.animation_data_create(); A = bpy.data.actions['Idle']; ad.action = A
    if A.slots: ad.action_slot = A.slots[0]
    P = rig.pose.bones; up = bpy.context.view_layer.update; poses = []
    blade = (hb.matrix_local.inverted() @ rig.matrix_world.inverted() @ T.G).to_3x3() @ Vector((0,0,1))
    def turn(b, q):
        h = P[b].matrix.translation.copy(); P[b].matrix = Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ P[b].matrix; up()
    def aim(b, d): turn(b, (P[b].matrix.to_3x3() @ Vector((0,1,0))).rotation_difference(Vector(d)))
    f0, f1 = (int(x) for x in A.frame_range); fr = list(range(f0, f1+1, step)); sp, fl, fr_ = c['legs']
    for f in fr:
        bpy.context.scene.frame_set(f); up(); s = math.sin(2*pi*(f-f0)/(f1-f0))
        m = P['hips'].matrix.copy(); m.translation.z -= c['drop']; P['hips'].matrix = m; up()
        for k, sg, fwd in (('l',1,fl),('r',-1,fr_)):
            q = (Matrix.Rotation(radians(-sp*sg),3,'Y') @ Matrix.Rotation(radians(fwd),3,'X')).to_quaternion()
            turn('upperleg.'+k, q); turn('foot.'+k, (Matrix.Rotation(radians(20*sg),3,'Z').to_quaternion() @ q.inverted()))
        turn('chest', Matrix.Rotation(radians(c['chest']),3,'X').to_quaternion()); turn('head', Matrix.Rotation(radians(c['head']),3,'X').to_quaternion())
        for b, d, sway in c['aims']: aim(b, (d[0], d[1], d[2]+sway*s))
        if c['weapon']:
            d = P['handslot.r'].matrix.to_3x3() @ blade; w = c['weapon']; turn('hand.r', d.rotation_difference(Vector((w[0], w[1], w[2]+.03*s))))
        if c['shield']:
            n = Vector(c['shield'][0]).normalized(); u = Vector(c['shield'][1]); u = (u-n*u.dot(n)).normalized(); y = -n
            want = Matrix((y.cross(u), y, u)).transposed(); h = P['hand.l'].matrix.translation.copy()
            D = want @ T.SH.to_3x3().inverted(); P['hand.l'].matrix = Matrix.Translation(h) @ (D @ rig.data.bones['hand.l'].matrix_local.to_3x3()).to_4x4(); up()
        poses.append({b.name: b.matrix_basis.copy() for b in P})
    N = bpy.data.actions.new('IMS_Stance'); ad.action = N
    for f, ps in zip(fr, poses):
        for b in P:
            b.matrix_basis = ps[b.name]; b.keyframe_insert('location', frame=f); b.keyframe_insert('rotation_quaternion', frame=f)
    N.use_fake_user = True

def finish(T, uid, pose=None, clips=None, mirror=True, protect=(), max_tris=4500):
    """clips: names from the pack for Walk, Attack, Hit, Fall. mirror=True: the game shows the troop flipped left to right, so what is built in the right hand is seen in the left hand."""
    import json
    body = join('Body', T.rig, max_tris=max_tris if LITE else None, protect=tuple(protect) if LITE and protect else None); base = stone_base()
    print('TRIS', len(body.data.polygons), len(base.data.polygons))
    base.hide_render = True; bake(body, T.out+'/'+uid+'.png'); base.hide_render = False
    bake(base, T.out+'/Base.png', 512); outline(body, .017); outline(base, .014); _stance(T, pose)
    sc = bpy.context.scene; sc['ims_tex'] = uid+'.png'; sc['ims_mirror'] = bool(mirror); sc['ims_clips'] = json.dumps(clips or {})
    bpy.ops.wm.save_as_mainfile(filepath=T.out+'/unit.blend'); print('SAVED', uid)
