"""G01 Treant, portrait-matched authored bark/leaf geometry.
Same KayKit rig and unchanged clips/stance; bake the sculpted first-stance mesh
then inverse bind as E02. Build only G01, compare against g01_1.png before export.
"""
import os, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import troop
from woodland import *

T=start(29)
kit3d.PAINT.update({
    'bark': ('#3b2012','#83502e','#b98549','#e3b574','plank'),
    'wood': ('#3a2113','#704626','#ae7240','#d5a768','plank'),
    'bark_rim': ('#653b1f','#aa7039','#d39b59','#efc17e','strand'),
    'ivy': ('#2b4015','#567321','#90b148','#c6d96f','clean'),
    'lime': ('#475d1a','#8da72d','#c5d75e','#e9ee94','clean'),
    'bush2': ('#273b16','#506b27','#799a3d','#adcb6c','clean'),
    'heart_edge': ('#3f5a19','#759829','#b9d44d','#ecf49c','clean'),
    'heart_well': ('#253812','#587624','#85a836','#a3be55','plain'),
    'heart': ('#c4e248','#e2ff74','#f7ffcb','#ffffee','glow'),
})
# Rounded, overlapping oak leaves with a raised center ridge, specific to Treant.
def leaf(p,q,width,mat,bone,normal=(0,-1,0)):
    p,q=Vector(p),Vector(q);d=q-p
    w=d.cross(Vector(normal)).normalized()*width
    n=w.cross(d).normalized()*width
    def surface(u,v):
        taper=max(.025,sin(pi*u)**.78)
        return p+d*u+w*((2*v-1)*taper)+n*(.23*sin(pi*u)+.32*taper*(1-(2*v-1)**2)+.15*u*u)
    patch('oak_leaf',surface,8,4,.016,mat,bone,angle=72)
lathe('trunk',[(.318,.314),(.455,.443),(.515,.696),(.626,.971),(.565,1.148),(.343,1.32)],
      'bark','spine',16,sy=.84,wob=lambda a,z:1+.048*sin(a*7+z*5))
lathe('stump',[(.258,1.168),(.401,1.231),(.438,1.488),(.397,1.655),(.246,1.73)],
      'wood','head',13,sy=.87,wob=lambda a,z:1+.044*sin(a*6+z*3))
for s,k in [(-1,'r'),(1,'l')]:
    # Recessed eyes and carved green leaf-mask, no protruding spheres or wooden teeth.
    # Angular deep shadow and almond-shaped luminous inset, not round eyes.
    def eye_patch(name, outline, depth, paint, thickness):
        points=[(s*x, depth+.13*x*x, z) for x,z in outline]
        solid(name,points+[(x,y+thickness,z) for x,y,z in points],
              [tuple(range(len(points))),tuple(range(len(points),len(points)*2))]+[(i,(i+1)%len(points),(i+1)%len(points)+len(points),i+len(points)) for i in range(len(points))],paint,'head',bevel=.006,angle=28)
    eye_patch('eye_socket',[(.045,1.483),(.12,1.40),(.24,1.397),(.327,1.502),(.25,1.572),(.09,1.548)],-.463,'dark',.10)
    eye_patch('eye',[(.084,1.489),(.132,1.434),(.217,1.445),(.280,1.518),(.193,1.541)],-.503,'heart',.043)
    # Overlap pointed segmented leaf brows to give the mask its silhouette.
    leaf((s*.035,-.423,1.548),(s*.305,-.360,1.725),.054,'lime','head')
    leaf((s*.055,-.422,1.596),(s*.365,-.26,1.765),.068,'ivy','head')
    leaf((s*.142,-.42,1.411),(s*.29,-.34,1.267),.059,'ivy','head')
    leaf((s*.053,-.452,1.43),(s*.137,-.38,1.217),.056,'lime','head')
    tube('branch',[(s*.316,-.04,1.503),(s*.547,.009,1.664),(s*.657,.032,1.903)],
         [.124,.089,.023],'bark','head',7,sub=2)
    tube('fork',[(s*.573,.019,1.704),(s*.759,.023,1.811)],[.067,.012],'bark','head',6,sub=1)
    ball('root',(.191*s,0,.183),(.245,.255,.184),'wood','foot.'+k,10,6)
    for i in (-1,0,1):
        x=s*.189+.117*i
        tube('toe',[(s*.19+.058*i,0,.212),(x,-.154,.145),(x+.056*i,-.302,.083)],
             [.099,.094,.024],'bark','foot.'+k,6,sub=2)
    for z,b in [(.305,'lowerleg.'),(.479,'upperleg.')]:
        ball('log',(s*.18,0,z),(.238,.218,.224),'bark',b+k,9,5)
    for i in range(3):
        leaf((s*.177,-.177,.266),(s*.182+.105*(i-1),-.201,.417-.022*i),.053,'ivy','lowerleg.'+k)
    arm,fore,hand='upperarm.'+k,'lowerarm.'+k,'hand.'+k
    ball('shoulder',(s*.506,0,1.109),(.365,.315,.295),'wood','chest',11,6)
    ball('limb',(s*.450,0,1.107),(.303,.250,.243),'bark',arm,9,5)
    lathe('fist',[(.194,.427),(.288,.59),(.301,.799),(.245,.846)],'wood',fore,9,
          at=(0,0,1.107),rot=Matrix.Rotation(s*pi/2,4,'Y'))
    for i in range(7):
        a=i*pi*2/7
        tube('ridge',[(s*x,r*cos(a),1.107+r*sin(a)) for x,r in [(.472,.186),(.615,.254),(.834,.268)]],
             [.058,.075,.068],'bark',fore,6,sub=1)
    ball('hand',(s*.865,0,1.107),(.223,.251,.246),'wood',hand,8,5)
    for i in (-1,0,1):
        lathe('digit',[(.067,-.108),(.103,-.065),(.102,.052),(.075,.104)],'bark_rim',hand,6,sy=.82,at=(s*.980,i*.106,1.131),rot=Matrix.Rotation(s*pi/2,4,'Y'),angle=30)
        leaf((s*.692,-.19,1.114+i*.064),(s*.472,-.292,1.14+i*.165),.069,'ivy' if i else 'lime',fore)
    for j in range(2):
        for i in range(8):
            a=(i+j*.51)*pi/4
            leaf((s*.474,0,1.478-j*.086),(s*.557+.391*cos(a),.371*sin(a),1.205-j*.106+.041*sin(7*a)),
                 .126,'ivy' if (i+j)%3 else 'lime','chest',(0,0,1))
    for i in range(3):
        tube('grain',[(s*.488,-.262,1.154-i*.127),(s*.361,-.408,1.067-i*.134),
                      (s*.094,-.448,.918-i*.121)],[.071,.086,.023],'bark_rim','spine',6,sub=2)
# Tapered raised bark ridges wrapping the unobserved rear volume, not a flat
# texture-only stump. Small cuts preserve the established body silhouette.
for i in range(-2,3):
    x=.139*i
    tube('rear_grain',[(x,.339,.47),(x*1.19,.412,.67),(x*1.32,.451,.91),(x*.94,.356,1.18)],
         [.022,.033,.034,.012],'bark_rim','spine',5,flat=.74,sub=2,up=Vector((1,0,0)))
for i in range(-2,3):
    x=.105*i
    tube('rear_head_grain',[(x,.29,1.25),(x*1.26,.345,1.44),(x*.97,.31,1.67)],
         [.016,.023,.01],'bark_rim','head',5,flat=.75,sub=2,up=Vector((1,0,0)))
ball('mouth_hollow',(0,-.344,1.255),(.068,.027,.093),'dark','head',16,10)
leaf((0,-.399,1.64),(0,-.402,1.275),.053,'ivy','head')
for i in range(11):
    a=2*pi*i/11
    leaf((.063*sin(a),.064*cos(a),1.623),(.429*sin(a),.422*cos(a),1.882+.048*sin(3*a)),
         .15,'ivy' if i%3 else 'lime','head',(sin(a),cos(a),.1))
for i in range(-2,3):
    leaf((.092*i,-.333,1.578+.038*abs(i)),(.164*i,-.335,1.94-.045*abs(i)),
         .107,'lime' if i%2==0 else 'ivy','head')
for i in range(6):
    a=pi*i/3
    leaf((0,0,1.73),(.169*sin(a),.167*cos(a),1.953+.024*cos(a)),
         .116,'ivy' if i%2 else 'lime','head',(sin(a),cos(a),0))
# Overlapping crown leaves hide the old flat stump top and read as the portrait's crest.
for row in range(2):
    for i in range(9):
        a=(i+row*.43)*2*pi/9
        root=(.10*sin(a),.12*cos(a),1.72+row*.055)
        tip=( (.38-row*.10)*sin(a),(.35-row*.09)*cos(a),1.88+.085*row+.035*sin(3*a) )
        leaf(root,tip,.113 if row==0 else .086,'bush2' if i%3 else 'lime','head',(sin(a),cos(a),.10))
for i in (-2,-1,0,1,2):
    a=i*.35
    leaf((.07*i,-.34,1.69),(.13*i,-.36,1.94-.035*abs(i)),.10,'lime' if i%2==0 else 'bush2','head')
# Chest: thick organic frame on broad trunk, recessed dark well and narrow luminous rings.
# Layers are flat/beveled in depth, not a pile of outward domed discs.
for i in range(10):
    a=2*pi*i/10
    leaf((.272*sin(a),-.488,.86+.272*cos(a)),(.377*sin(a),-.487,.86+.377*cos(a)),
         .078,'ivy','spine')
rot=Matrix.Rotation(pi/2,4,'X')
for r,y,m in [(.342,-.465,'wood'),(.308,-.501,'heart_edge'),(.265,-.517,'heart_well'),
              (.239,-.529,'heart'),(.196,-.533,'heart_well'),(.139,-.542,'heart'),(.099,-.548,'heart_well'),(.056,-.560,'heart'),(.027,-.569,'heart_well')]:
    lathe('heart_ring',[(r,-.022),(r,0),(r*.965,.012),(0,.012)],m,'spine',28,at=(0,y,.86),rot=rot,angle=40)
# Moss nuggets and small faceted leaf sprays interrupt grain across shoulder, knees and forearms.
for s,k in [(-1,'r'),(1,'l')]:
    for j in range(5):
        dx=(j%3-1)*.055; dz=(j//3)*.047
        ball('moss_cluster',(s*.492+dx,-.262,1.35+dz),(.076,.042,.059),'bush2','chest',8,5)
        ball('knee_moss',(s*.183+dx,-.211,.37+dz*.56),(.055,.033,.046),'ivy','lowerleg.'+k,7,4)
    for j in range(3):
        ball('forearm_moss',(s*(.62+j*.058),-.274,1.22+.026*(j%2)),(.048,.038,.053),'bush2','lowerarm.'+k,8,4)
    # Distinct split end-grain plates and narrow winding channels sharpen wooden fists.
    for j in (-1,0,1):
        tube('log_grain',[(s*.56,-.245,1.08+j*.116),(s*.69,-.307,1.105+j*.111),(s*.80,-.26,1.07+j*.11)],
             [.015,.024,.013],'bark_rim','lowerarm.'+k,5,sub=1,up=Vector((0,1,0)))

# Material/bone validation before baking. Keep a fail-fast check rather than hiding errors
# behind a generated screenshot. All material names map to the explicit palette.
for obj,bone in PARTS:
    assert bone in T.rig.data.bones, (obj.name,bone)
    assert obj.data.materials and all(m.name.split('.')[0] in kit3d.PAINT for m in obj.data.materials), obj.name
    assert all(math.isfinite(c) for v in obj.data.vertices for c in v.co), obj.name

# E02's first-stance bake + inverse bind, without altering any imported bone or
# animation data. The added volumes were authored in bind coordinates above;
# expand only the pose-space silhouette laterally (no base/height scaling).
pose=dict(drop=.048,legs=(31,-8,9),weapon=None,chest=6,head=-6,
          aims=[(b+'.'+k,(s*x,y,z),.019) for s,k in [(-1,'r'),(1,'l')]
                for b,x,y,z in [('upperarm',.96,-.1,-.28),('lowerarm',.538,-.38,-.79),
                                ('hand',.214,-.44,-.9)]])
rig=T.rig
sc=bpy.context.scene
sc.render.threads_mode='FIXED'; sc.render.threads=2
rig.data.pose_position='REST'
body=join('Body',rig,max_tris=9000 if troop.LITE else None,
          protect=('eye','eye_socket','mouth_hollow','heart_ring','branch','fork','grain','log_grain') if troop.LITE else None)
body.data.calc_loop_triangles()
print('G01 authored body triangles',len(body.data.loop_triangles))
if troop.LITE: assert len(body.data.loop_triangles)<=9000
base=troop.stone_base(portrait=True)
rig.data.pose_position='POSE'
troop._stance(T,pose)
sc.frame_set(int(bpy.data.actions['IMS_Stance'].frame_range[0]))
bpy.context.view_layer.update()
forward={b.name:b.matrix @ b.bone.matrix_local.inverted() for b in rig.pose.bones}
undo={k:m.inverted() for k,m in forward.items()}
# Preserve body transform and convert each rig-local coordinate precisely.
# Body is parented to the unchanged rig; normal asset convention is identity
# authored local model transform, but the world conversion handles nonidentity.
mesh_to_rig=rig.matrix_world.inverted() @ body.matrix_world
rig_to_mesh=mesh_to_rig.inverted()
ids=[]
posed=[]
for v in body.data.vertices:
    valid=[g for g in v.groups if g.weight>1.e-6]
    assert len(valid)==1 and abs(valid[0].weight-1)<1.e-6, (v.index,valid)
    name=body.vertex_groups[valid[0].group].name
    point=rig.matrix_world @ forward[name] @ mesh_to_rig @ v.co
    # Width expansion follows screen-plane left/right, spreading legs and
    # fists relative to the base but leaving their height and depth intact.
    # Broader authored shoulder/forearm parts above supply most of the change.
    point.x*=1.13
    posed.append(body.matrix_world.inverted() @ point)
    ids.append(name)
# Portrait-space anatomy correction using actual clay's projected part bounds.
# Same pedestal normalization/camera as the established native portrait comparison.
from collections import defaultdict
import export_ims3d
EXPORT=.77; AZ=-35; EL=11
rad_a,rad_e=radians(AZ),radians(EL)
cam_dir=Vector((sin(rad_a)*cos(rad_e),-cos(rad_a)*cos(rad_e),sin(rad_e)))
cam_q=(-cam_dir).to_track_quat('-Z','Y')
right,up=cam_q@Vector((1,0,0)),cam_q@Vector((0,1,0))
base_points=[base.matrix_world@v.co for v in base.data.vertices]
xx=[v.dot(right) for v in base_points]
scale=(max(xx)-min(xx))*1024/630
origin=min(v.dot(up) for v in base_points)+scale*499/1024
center=(max(xx)+min(xx))/2

def projected(world):
    p=world*EXPORT
    return Vector(((p.dot(right)-center)*1024/scale+512,512-(p.dot(up)-origin)*1024/scale,-p.dot(cam_dir)*1024/scale))

def unproject(q):
    x,row,depth=q
    return (right*(center+(x-512)*scale/1024)+up*(origin+(512-row)*scale/1024)-cam_dir*(depth*scale/1024))/EXPORT

# Target extents traced from the owner's Treant reference; separate log joints
# and broad shoulders provide sculpted overlap, not a billboarding texture.
target_extents={
 'head':(304,217,721,500),'chest':(158,349,821,592),'spine':(303,430,730,781),
 'upperarm.r':(190,458,409,645),'lowerarm.r':(112,522,333,747),'hand.r':(133,656,339,808),
 'upperarm.l':(626,453,838,650),'lowerarm.l':(717,515,906,746),'hand.l':(740,651,907,803),
 'upperleg.r':(326,692,497,829),'lowerleg.r':(307,748,483,884),'foot.r':(295,799,477,897),
 'upperleg.l':(570,690,731,817),'lowerleg.l':(570,736,717,873),'foot.l':(558,795,747,884),
}
mesh_world=body.matrix_world.copy(); world_mesh=mesh_world.inverted()
regions=defaultdict(list)
for n,v in zip(ids,posed): regions[n].append(projected(mesh_world@v))
bounds={n:(min(v.x for v in vs),min(v.y for v in vs),max(v.x for v in vs),max(v.y for v in vs)) for n,vs in regions.items()}
assert set(target_extents)==set(regions), sorted(regions)
def remap(n,q):
    a,b,c,d=bounds[n]; A,B,C,D=target_extents[n]
    return Vector((mixf(A,C,(q.x-a)/(c-a)),mixf(B,D,(q.y-b)/(d-b)),q.z))
new_world=[unproject(remap(n,projected(mesh_world@v))) for n,v in zip(ids,posed)]
# Preserve each original foot's contact height exactly. This avoids hovering
# or clipping the grass when the frontal orthographic targets change depth.
for n in ('foot.r','foot.l'):
    idx=[i for i,k in enumerate(ids) if k==n]
    dz=min((mesh_world@posed[i]).z for i in idx)-min(new_world[i].z for i in idx)
    for i in idx: new_world[i].z+=dz
posed=[world_mesh@v for v in new_world]

# Anatomy-aware rig fit: same semantic bone names/hierarchy, same animation
# frames and local rotations. Only constant position offsets within each clip
# are changed, using G02 V5's proven local-translation method.
mw=rig.matrix_world.copy()
order=[]
def visit(b):
    order.append(b.name)
    for c in b.children: visit(c)
for b in rig.data.bones:
    if not b.parent: visit(b)
parents={n:(rig.data.bones[n].parent.name if rig.data.bones[n].parent else None) for n in order}
def local_pose():
    return {n:(rig.pose.bones[parents[n]].matrix.inverted()@rig.pose.bones[n].matrix if parents[n] else rig.pose.bones[n].matrix.copy()) for n in order}
def local_rest():
    return {n:(rig.data.bones[parents[n]].matrix_local.inverted()@rig.data.bones[n].matrix_local if parents[n] else rig.data.bones[n].matrix_local.copy()) for n in order}
# Anatomically distinct shoulders, elbows, wrists, pelvis and knees. Existing
# control depths are retained. Foot translations are minimal to retain contact.
fit_xy={
 'hips':(512,734),'spine':(520,674),'chest':(527,550),'head':(530,448),
 'upperarm.r':(347,492),'lowerarm.r':(262,592),'wrist.r':(237,681),'hand.r':(236,723),
 'upperarm.l':(687,496),'lowerarm.l':(792,594),'wrist.l':(827,681),'hand.l':(831,724),
 'upperleg.r':(430,738),'lowerleg.r':(392,800),'foot.r':(370,852),
 'upperleg.l':(583,738),'lowerleg.l':(637,790),'foot.l':(663,833),
}
fit_target={}
for n,xy in fit_xy.items():
    q=projected(mw@rig.pose.bones[n].matrix.translation)
    point=Vector((*xy,q.z))
    fit_target[n]=mw.inverted()@unproject(point)
original_actions={}; samples={}
for name in ('IMS_Stance','Walking_C','Unarmed_Melee_Attack_Punch_A','Hit_A','Death_A'):
    action=bpy.data.actions[name];original_actions[name]=action;export_ims3d.assign_action(rig,action)
    f0,f1=[int(round(x)) for x in action.frame_range]; poses={}
    for frame in range(f0,f1+1):
        sc.frame_set(frame);bpy.context.view_layer.update();poses[frame]=local_pose()
    samples[name]=(f0,f1,poses)
old_rest=local_rest(); stance_start,_,stance_poses=samples['IMS_Stance'];baseline=stance_poses[stance_start]
new_stance={};offsets={}
for n in order:
    par=parents[n]; old=baseline[n].copy()
    if n in fit_target:
        dest=new_stance[par].inverted()@fit_target[n] if par else fit_target[n]
        offsets[n]=dest-old.translation
    else: offsets[n]=Vector((0,0,0))
    old.translation+=offsets[n];new_stance[n]=new_stance[par]@old if par else old
    if n in fit_target: assert (new_stance[n].translation-fit_target[n]).length<1.e-5
assert offsets['root'].length<1.e-6
new_rest={}
for n in order:
    local=old_rest[n].copy();local.translation+=offsets[n];par=parents[n]
    new_rest[n]=new_rest[par]@local if par else local
rig.animation_data.action=None
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
former={b.name:(b.tail-b.head,b.roll) for b in rig.data.edit_bones}
for b in rig.data.edit_bones:b.use_connect=False
for n in order:
    b=rig.data.edit_bones[n];direction,roll=former[n];b.head=new_rest[n].translation;b.tail=b.head+direction;b.roll=roll
bpy.ops.object.mode_set(mode='OBJECT');bpy.context.view_layer.update()
for n in order:
    actual=rig.data.bones[n].matrix_local
    assert (actual.translation-new_rest[n].translation).length<1.e-5
    assert abs(actual.to_quaternion().dot(new_rest[n].to_quaternion()))>.99999
for name,(f0,f1,poses) in samples.items():
    original_actions[name].name='G01_unfitted_'+name
    action=bpy.data.actions.new(name);action.use_fake_user=True;export_ims3d.assign_action(rig,action)
    for n in order:rig.pose.bones[n].rotation_mode='QUATERNION'
    for frame,local in poses.items():
        sc.frame_set(frame);expected={}
        for n in order:
            m=local[n].copy();m.translation+=offsets[n];par=parents[n]
            expected[n]=expected[par]@m if par else m;pb=rig.pose.bones[n];pb.matrix=expected[n];bpy.context.view_layer.update()
        for n in order:
            pb=rig.pose.bones[n];pb.keyframe_insert('location',frame=frame,group=n);pb.keyframe_insert('rotation_quaternion',frame=frame,group=n);pb.keyframe_insert('scale',frame=frame,group=n)
    assert tuple(round(v) for v in action.frame_range)==(f0,f1)
    for frame in (f0,(f0+f1)//2,f1):
        sc.frame_set(frame);bpy.context.view_layer.update();now=local_pose()
        for n in order:
            want=poses[frame][n].copy();want.translation+=offsets[n]
            assert (now[n].translation-want.translation).length<1.e-4,(name,frame,n)
            assert abs(now[n].to_quaternion().dot(want.to_quaternion()))>.99999,(name,frame,n)
    print('G01 retargeted',name,f0,f1)
export_ims3d.assign_action(rig,bpy.data.actions['IMS_Stance']);sc.frame_set(stance_start);bpy.context.view_layer.update()
for n,q in fit_target.items(): assert (rig.pose.bones[n].matrix.translation-q).length<1.e-4
with open(T.out+'/retarget-fit.json','w') as f:json.dump({'targets_px':fit_xy,'offsets':{n:list(v) for n,v in offsets.items()},'actions':{n:[v[0],v[1]] for n,v in samples.items()}},f,indent=2)
forward={b.name:b.matrix@b.bone.matrix_local.inverted() for b in rig.pose.bones}
undo={n:m.inverted() for n,m in forward.items()}
rig.data.pose_position='REST'
bpy.context.view_layer.update()
for v,pos in zip(body.data.vertices,posed): v.co=pos
body.data.update()
def transfer(ob, path, resolution):
    """Bake kit3d first, then sample the portrait only on visible atlas texels."""
    import numpy as np
    from mathutils.bvhtree import BVHTree
    me=ob.data
    names=[m.name.split('.')[0] for m in me.materials]
    families=[names[p.material_index] for p in me.polygons]
    bake(ob,path,size=resolution,samples=12)
    img=bpy.data.images[ob.name+'_tex']
    ref=bpy.data.images.load(os.environ.get('IMS_G01_PORTRAIT',os.path.join(os.path.dirname(__file__),'../../Assets/Resources/Painted/Units/g01_1.png')),check_existing=False)
    assert tuple(ref.size)==(1024,1024)
    def pixels(image):
        data=np.empty(len(image.pixels),dtype=np.float32)
        image.pixels.foreach_get(data)
        return data.reshape(image.size[1],image.size[0],4)
    atlas=pixels(img)
    src=pixels(ref)[::-1]
    rgb=np.clip(src[:,:,:3],0,1)
    # Work in display space for hue/value selection, linear for the blend.
    r,g,b=np.moveaxis(np.where(rgb<.0031308,rgb*12.92,1.055*rgb**(1/2.4)-.055),2,0)
    val=np.maximum.reduce([r,g,b])
    sat=1-np.minimum.reduce([r,g,b])/np.maximum(val,.01)
    y,x=np.ogrid[:1024,:1024]
    # Separate true bark gold/brown from leaf greens; luminous texture is accepted
    # only over eye sockets and the chest medallion, avoiding accidental spill.
    wood=(r>g*1.08)&(g>b*1.13)&(sat>.20)&(val>.10)
    green=(g>r*.84)&(g>b*1.20)&(sat>.19)&(val>.12)
    chest=(x>470)&(x<737)&(y>498)&(y<739)
    eyes=(x>475)&(x<690)&(y>345)&(y<468)
    bright=green&(val>.56)&(chest|eyes)
    dark=(val<.36)&eyes
    masks={'bark':wood,'wood':wood,'bark_rim':wood,'ivy':green&(val<.8),'lime':green,
           'bush2':green&(val<.76),'bush':green,'heart_edge':green&chest,
           'heart_well':green&chest&(val<.68),'dark':dark}
    # Erode at paint/alpha boundaries and feather toward the procedural paint.
    confidence={}
    for key,mask in masks.items():
        ok=mask&(src[:,:,3]>.97)
        weight=np.zeros_like(val)
        for radius in range(1,6):
            ok=ok & np.roll(ok,1,0) & np.roll(ok,-1,0) & np.roll(ok,1,1) & np.roll(ok,-1,1)
            if radius==2: masks[key]=ok
            if radius>=2: weight+=ok*.25
        confidence[key]=weight
    pts=[v.co.copy() for v in me.vertices]
    faces=[tuple(p.vertices) for p in me.polygons]
    off=len(pts)
    pts.extend(mesh_world.inverted()@((base.matrix_world@v.co)/EXPORT) for v in base.data.vertices)
    faces.extend(tuple(off+i for i in p.vertices) for p in base.data.polygons)
    bvh=BVHTree.FromPolygons(pts,faces,all_triangles=True)
    view=(mesh_world.inverted().to_3x3()@cam_dir).normalized()
    uv=me.uv_layers.active.data
    screen_xy=[]
    for v in me.vertices:
        p=projected(mesh_world@v.co)
        screen_xy.append((p.x,p.y))
    accepted=0
    for poly,family in zip(me.polygons,families):
        dot=poly.normal.dot(view)
        if dot<=.35 or family not in masks: continue
        a,b,c=[uv[i].uv*resolution for i in poly.loop_indices]
        i,j,k=poly.vertices
        ab,ac=b-a,c-a
        det=ab.x*ac.y-ab.y*ac.x
        if abs(det)<1.e-6: continue
        yy,xx=np.mgrid[max(0,int(min(a.y,b.y,c.y))):min(resolution,int(max(a.y,b.y,c.y))+1),
                       max(0,int(min(a.x,b.x,c.x))):min(resolution,int(max(a.x,b.x,c.x))+1)]
        dx,dy=xx+.5-a.x,yy+.5-a.y
        u=(dx*ac.y-dy*ac.x)/det
        v=(dy*ab.x-dx*ab.y)/det
        valid=(u>=0)&(v>=0)&(u+v<=1)
        if not valid.any(): continue
        u,v,xx,yy=[q[valid] for q in (u,v,xx,yy)]
        a,b,c=np.array([screen_xy[idx] for idx in (i,j,k)])
        sx,sy=np.floor(a[:,None]+(b-a)[:,None]*u+(c-a)[:,None]*v).astype(int)
        valid=(sx>2)&(sx<1021)&(sy>2)&(sy<1021)
        valid &= masks[family][sy.clip(0,1023),sx.clip(0,1023)]
        # A first-hit triangle match rejects occlusion by any part, even if
        # it is the same material. No interpolation across hidden surfaces.
        ab,ac=pts[j]-pts[i],pts[k]-pts[i]
        for n in np.flatnonzero(valid):
            p=pts[i]+ab*float(u[n])+ac*float(v[n])
            if bvh.ray_cast(p+view*4,-view,4.001)[2]!=poly.index: valid[n]=False
        if not valid.any(): continue
        accepted+=int(valid.sum())
        dest=yy[valid],xx[valid]
        strength=.73 if family in ('bark','wood','bark_rim') else .86
        w=strength*min(1.,(dot-.35)/.30)*confidence[family][sy[valid],sx[valid],None]
        atlas[dest[0],dest[1],:3]=(1-w)*atlas[dest[0],dest[1],:3]+w*rgb[sy[valid],sx[valid]]
    print('G01 visible material-matched texels',accepted)
    assert accepted>10000
    # A fine warm scumble breaks up broad planes on the unobserved sides, too.
    rng=np.random.default_rng(29)
    grain=rng.normal(0,.038,(resolution,resolution)).astype(np.float32)
    atlas[:,:,:3]*=(1+grain[:,:,None])
    img.pixels.foreach_set(atlas.ravel())
    img.update()
    img.scale(1024,1024)
    img.save()
    bpy.data.images.remove(ref)

clay=os.environ.get('IMS_G01_CLAY')=='1'
if not clay:
    base.hide_render=True
    transfer(body,T.out+'/G01.png',2048)
    base.hide_render=False
    rig.matrix_world=Matrix.Diagonal((EXPORT,EXPORT,EXPORT,1))@mw
    bpy.context.view_layer.update()
    bake(base,T.out+'/Base_G01.png',size=512,samples=16)
    rig.matrix_world=mw
    bpy.context.view_layer.update()
    outline(base,.014)
for v,name,pos in zip(body.data.vertices,ids,posed):
    v.co=rig_to_mesh @ undo[name] @ mesh_to_rig @ pos
body.data.update()
rig.data.pose_position='POSE'
bpy.context.view_layer.update()
ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get())
assert len(ev.data.vertices)==len(posed)
error=max((v.co-p).length for v,p in zip(ev.data.vertices,posed))
print('G01 inverse bind maximum stance error',error)
assert error<1.e-4
sc['ims_tex']='G01.png'; sc['ims_base_tex']='Base_G01'; sc['ims_mirror']=False
sc['ims_clips']=json.dumps(dict(Attack='Unarmed_Melee_Attack_Punch_A',Walk='Walking_C'))
bpy.ops.wm.save_as_mainfile(filepath=T.out+('/clay.blend' if clay else '/unit.blend'))
