"""E02. Author volumes in the first stance, bake in place, then inverse-bind.
blender -b --factory-startup -t 2 -P e02_flame_knight.py -- kaykit/Knight.glb OUT
"""
import json
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import troop
from troop import *

kit3d.PAINT.update({
    'iron': ('#1b1216','#42383a','#796e70','#e0c8b0','portrait_metal'),
    'rim': ('#1e1414','#382e2e','#706160','#c7a68e','metal'),
    'gold': ('#371509','#874412','#db8b25','#ffe196','portrait_metal'),
    'horn': ('#30080d','#931c13','#d53d20','#fe8f51','strand'),
    'silk': ('#33070a','#8c1810','#d53720','#ff6844','cloth'),
    'lining': ('#230910','#5d1216','#a5261a','#de4228','cloth'),
    'hide': ('#1a1011','#3f251c','#80472c','#c58251','leather'),
    'glove': ('#120d10','#392626','#715149','#af8e7b','leather'),
    'dark': ('#090404','#120806','#180c09','#22100b','plain'),
    'sun': ('#938b88','#e4dacf','#fffaf7','#ffffff','clean'),
    'shade': ('#3c363e','#736f76','#b5adb0','#ede0d7','clean'),
    'edge': ('#a39891','#efe8de','#ffffff','#ffffff','clean'),
    'portraitStone': ('#443230','#987762','#c8a687','#f2dabc','stone'),
    'grass': ('#2c2906','#636219','#849123','#d7bf49','grass')
})
T = start(seed=75)
sc = bpy.context.scene
sc.render.threads_mode = 'FIXED'
sc.render.threads = 2

# Retain V32e's bone lengths, rolls, and exact keyframes.
def map_z(z):
    if z <= .665: return z*1.29
    if z < 1.51: return z+.19285-.063*(z-.665)/.845
    return z+.12985

rig=T.rig
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active=rig
mw=rig.matrix_world.copy(); inv=mw.inverted()
def map_world(vec):
    v=mw@vec; v.z=map_z(v.z); return inv@v
bpy.ops.object.mode_set(mode='EDIT')
# Set all head/tail coordinates together; connected bones are detached only for
# editing so Blender cannot propagate a head adjustment twice.
old=[]
for b in rig.data.edit_bones:
    old.append((b.name,b.head.copy(),b.tail.copy(),b.roll,b.use_connect))
    b.use_connect=False
for name,h,t,roll,connected in old:
    b=rig.data.edit_bones[name]
    if name=='root': continue
    b.head=map_world(h); b.tail=map_world(t); b.roll=roll
for name,h,t,roll,connected in old:
    if connected: rig.data.edit_bones[name].use_connect=True
bpy.ops.object.mode_set(mode='OBJECT')
rig.select_set(False)
pose=dict(drop=.018,legs=(33,-5,7),chest=5,head=-5,weapon=(-.61,-.20,.79),aims=[
    ('upperarm.r',(-.615,-.23,-.755),.02),('lowerarm.r',(.06,-.91,.055),.025),('hand.r',(.03,-.91,.08),0),
    ('upperarm.l',(.74,.04,-.68),.02),('lowerarm.l',(.42,-.49,-.71),.0),('hand.l',(.20,-.67,-.62),0)])
troop._stance(T, pose)
sc.frame_set(int(bpy.data.actions['IMS_Stance'].frame_range[0]))
bpy.context.view_layer.update()

# One modeling unit = one portrait pixel. X right, Y receding, Z vertical.
# 630px plinth, bottom at row 1011. The 11 degree pitch is for comparison only.
AZ, EL = radians(35), radians(11)
PX, ORIGIN, EXPORT = 427., 906., .79
X, Y, Z = Vector((1,0,0)), Vector((0,1,0)), Vector((0,0,1))
def P(x, row, depth):
    return Vector((x, depth, (ORIGIN-row-depth*sin(EL))/cos(EL)))

def axis(direction, guide=Y):
    z = direction.normalized()
    x = guide.cross(z).normalized()
    return x, z.cross(x), z

def circle(c, x, y, n):
    return [c + x*cos(i*2*pi/n) + y*sin(i*2*pi/n) for i in range(n)]

def loft(name, rows, mat, bone, bands=(), angle=44):
    """Closed sections. Extra rings are bevels, reveals and inset trim."""
    n = len(rows[0])
    assert all(len(r)==n for r in rows)
    faces = []
    for i in range(len(rows)-1):
        for j in range(n):
            a, b = i*n+j, i*n+(j+1)%n
            faces.append((a,b,b+n,a+n))
    k = (len(rows)-1)*n
    faces += [tuple(range(n)),tuple(range(k,k+n))]
    ob = solid(name, sum(rows, []), faces, mat, bone, angle=angle)
    for band, paint in bands:
        ob.data.materials.append(material(paint))
        for j in range(n):
            ob.data.polygons[band*n+j].material_index = len(ob.data.materials)-1
    return ob

def turn(name, a, b, profile, mat, bone, bands=(), n=10, oval=1., angle=44):
    u,v,w = axis(b-a)
    rows = [circle(a.lerp(b,t), u*r, v*(r*oval), n) for t,r in profile]
    return loft(name,rows,mat,bone,bands,angle)

def panel(name, path, outward, mat, bone, angle=32):
    # A convex forged plate, with a raised central ridge and chamfered perimeter.
    c = sum(path,Vector())/len(path)
    rows = [[p-outward*.45 for p in path],path,
            [p.lerp(c,.16)+outward*.38 for p in path],
            [p.lerp(c,.85)+outward for p in path]]
    return loft(name,rows,mat,bone,angle=angle)

def block(name, c, axes, sizes, mat, bone):
    x,y,z = [d*s for d,s in zip(axes,sizes)]
    octagon = [(-.68,-1),(.68,-1),(1,-.6),(1,.6),(.68,1),(-.68,1),(-1,.6),(-1,-.6)]
    return loft(name,[[c+z*h+(x*i+y*j)*w for i,j in octagon]
                      for h,w in [(-1,.78),(-.53,1),(.42,1),(1,.68)]],mat,bone,angle=38)

# Great helm. Broad cheek walls transition to a swept dome, with a recessed
# central face and a raised band that runs over the crown and down the nape.
H = 'head'
C = P(526,365,-9)
R = Matrix.Rotation(radians(32),3,'Z')
U,V = R@X,R@Y
section = [(0,-112),(25,-108),(61,-98),(86,-80),(107,-48),(114,0),
           (107,51),(82,84),(45,105),(0,111)]
section += [(-x,y) for x,y in section[-2:0:-1]]
dome = [(-106,.85),(-98,.95),(-78,.97),(5,1),(40,.965),(69,.86),
        (91,.69),(107,.46),(115,.21),(116,.08)]
loft('Sallet',[[C+(U*x+V*y)*r+Z*(z+(11*abs(x)/114 if z<-78 else 0))
                for x,y in section] for z,r in dome],'iron',H,[(0,'rim')],55)
def crest(u,v):
    a = .10+4.06*u
    return C+U*((.5-v)*35)+(-V*cos(a)+Z*sin(a))*122
patch('Crown rib',crest,16,2,12,'gold',H,angle=48)

# Recessed T and continuous raised frame. Each rail bends in depth around
# the temple. Dimensions here are the outer/inner contours of the gold lip.
def face(x,z,offset):
    return C+U*x-V*(121-.0048*x*x+offset)+Z*z

for s in (-1,1):
    shadow = [(0,1),(76,16),(76,-21),(19,-48),(19,-107),(0,-107)]
    path = [face(x*s,z,1) for x,z in shadow]
    # Fan across the curved opening to avoid a flat floating visor.
    for i in range(1,len(path)-1):
        loft('Eye well',[[p-V*depth for p in (path[0],path[i],path[i+1])]
                         for depth in (-12,1)],'dark',H,angle=18)
    outer = [(0,69),(26,31),(88,37),(88,7),(87,-27),(38,-60),(37,-100)]
    inner = [(0,-10),(22,-4),(67,9),(67,-4),(66,-19),(17,-43),(17,-106)]
    rails=[]
    for (x,z),(i,j) in zip(outer,inner):
        a,b=face(s*x,z,7),face(s*i,j,8)
        # Keep the brow peak standing proud of the curved shell.
        rails.append([a+V*16,a,a.lerp(b,.11)-V*4,a.lerp(b,.90)-V*4,b,b+V*16])
    loft('Crest and jaw rail',rails,'gold',H,angle=28)

# Asymmetric hooked flame horns. Rings turn with the centreline and taper
# after the broad root. Each root seats in a stepped bronze ferrule.
for side,points in [
    (-1,[(442,345,-66,41),(407,341,-79,44),(386,321,-85,42),(383,292,-81,39),
         (391,268,-76,36),(414,247,-68,29),(429,223,-61,19),(430,201,-57,13),(420,177,-53,1)]),
    (1,[(609,334,35,40),(643,328,44,41),(651,304,49,36),(650,282,52,32),
        (639,257,55,29),(622,235,53,23),(618,214,49,16),(622,196,46,10),(632,182,42,1)])]:
    centers=[P(x,y,d) for x,y,d,r in points]
    tube('Fire horn',centers,[r for *_,r in points],'horn',H,seg=14,sub=2,up=Y)
    w=(centers[1]-centers[0]).normalized()
    turn('Horn socket',centers[0]-w*24,centers[0]+w*11,
         [(0,39),(.3,50),(.78,50),(1,44)],'gold',H,[(0,'rim')],12)

# Breastplate, articulated fauld, wrapped collar and belt.
B='chest'
def cuirass(name, profile, paint, bone, bands=(), n=16):
    rows=[]
    for row,w,d,ridge in profile:
        points=[]
        for i in range(n):
            a=2*pi*i/n
            k=max(0,cos(a))**6
            points.append(P(515,row,0)+U*(w*sin(a))-V*(d*cos(a)+ridge*k)+Z*(k*ridge*-.52))
        rows.append(points)
    loft(name,rows,paint,bone,bands,angle=48)

cuirass('Breastplate',[(449,89,66,0),(474,124,89,5),(520,132,100,18),
                       (555,126,103,19),(578,109,90,11),(588,101,89,8)],
         'iron',B,[(4,'rim')])
cuirass('Gambeson',[(550,101,83,0),(609,110,90,0),(668,117,88,0),(710,96,76,0)],'rim','spine',n=12)
cuirass('Belt',[(577,105,93,0),(581,114,100,0),(617,118,103,0),(623,110,96,0)],'hide','spine')
for j in range(3):
    def collar(u,v):
        a=-2*pi*u
        f=max(0,cos(a+.15))**4
        r=111-5*j+6*sin(pi*v)+5*f
        return P(516,443+j*14+v*21+f*(24+j*3)+sin(2*a+j)*4,0)+(U*sin(a)-V*cos(a))*r
    patch('Rolled scarf',collar,16,2,12,'silk',B,closed=True,angle=55)

# Rectangular hollow belt buckle, dark reveal and pin.
bc=P(558,619,-106)
def buckle_loop(w,h,t):
    return [bc+U*(x*w)+Z*(y*h)-V*t for x,y in
            [(-.8,-1),(.8,-1),(1,-.74),(1,.74),(.8,1),(-.8,1),(-1,.74),(-1,-.74)]]
rings=[buckle_loop(*r) for r in [(37,27,-7),(37,27,5),(33,24,10),(24,16,10),(22,15,-7)]]
solid('Buckle',sum(rings,[]),[(i*8+j,i*8+(j+1)%8,((i+1)%5)*8+(j+1)%8,((i+1)%5)*8+j)
                             for i in range(5) for j in range(8)],'gold','spine')
turn('Tongue',bc-U*30-V*10,bc-U*4-V*10,[(0,5),(.8,6),(1,4)],'gold','spine',n=6)

# Cut cloth. The hem blows behind the free arm and curls forward at the
# outside edge. The folds fan out from the two shoulder fastenings.
def cape(u,v):
    wave=2*pi*(3.65*u+.17*v+.12*sin(5*u+3*v))
    extent=(1-(1-v)**2)
    x=365+252*u-(236-189*u)*extent+34*v**7+14*sin(wave)*v
    x+=(1-u)**2*(35*math.exp(-((v-.32)/.13)**2)-36*math.exp(-((v-.70)/.24)**2))
    d=3+130*u+128*extent-78*v**4+sin(wave)*(16+32*v)-52*math.exp(-16*u)*v
    row=459+v*(288+30*sin(pi*u)-9*sin(4*pi*u))+8*sin(wave)*v**3
    row-=v**10*(29 if round(24*u) in (2,6,15,21) else 0)
    return P(x,row,d)
cloak=patch('Windblown mantle',cape,24,10,7,'silk',B,angle=55)
cloak.data.materials.append(material('lining'))
for f in cloak.data.polygons:
    if f.normal.y<-.12: f.material_index=1

def pennant(u,v):
    u=1-u
    t=2*pi*(2*u+.13*v)
    hem=15*sin(3*pi*u+.6)-19*(round(12*u) in (2,9))
    return P(558-9*v+(u-.5)*(68+31*v),633+v*141+hem*v**6,
             -110-v*28+sin(t)*(5+10*v)+13*(u-.5))
patch('Split tabard',pennant,12,5,6,'silk','spine',angle=48)
# Two curved tassets over the thighs. Profile includes the actual gold return.
for s in (-1,1):
    def skirt(u,v):
        v=1-v if s>0 else v
        u=.60*u if u<=1/7 else 1-(1-u)*16/15
        v=v*1.09 if v<=.75 else .8175+(v-.75)*.73
        a=s*(.43+u*1.47+.17*v)
        return (P(513,609+(79-21*u)*v,0)
                +U*((125+47*v)*sin(a))-V*((99+41*v)*cos(a)))
    plate=patch('Skirt plate',skirt,7,4,13,'iron','spine',angle=38)
    plate.data.materials.append(material('gold'))
    for f in plate.data.polygons:
        if f.index<28 and (f.index%4==(0 if s>0 else 3) or f.index//4==0): f.material_index=1

def pauldron(s, bone):
    # Flared, lobed lower edge. The highest point is close to the neck.
    c=P(392,469,-71) if s<0 else P(604,465,56)
    rows=[]
    for radius,h,shift in [(.24,68,-16),(.52,61,-13),(.69,55,-8),(.73,45,-6),
                           (.78,41,-2),(.91,19,8),(.96,-9,16),(1.04,-12,17),
                           (1.055,-29,17),(.96,-35,16),(.84,-25,15)]:
        ring=[]
        for i in range(18):
            a=2*pi*i/18
            drop=(max(0,cos(a+.40))**7*25+10*cos(2*a))*radius**3
            # The inner shoulder ridge follows the slope into the collar.
            drop+=max(0,-sin(a))*min(1,(1.055-radius)*3)*21
            ring.append(c+X*s*(shift+85*radius*sin(a))-Y*90*radius*cos(a)+Z*(h-drop))
        rows.append(ring)
    loft('Lion pauldron',rows,'iron',bone,[(1,'gold'),(2,'gold'),(3,'silk'),
                                          (6,'gold'),(7,'gold'),(8,'gold'),(9,'rim')],48)
    clasp=P(484,504,-133) if s<0 else P(628,508,-47)
    turn('Mantle clasp',clasp+V*18,clasp-V*17,
         [(0,28),(.31,31),(.53,29),(.56,22),(.78,22),(1,15)],
         'gold',B,[(0,'rim'),(2,'hide')],n=12)

for s,key in [(-1,'l'),(1,'r')]:
    near=s<0
    arm,fore,hand=['%s.%s'%(part,key) for part in ('upperarm','lowerarm','hand')]
    pauldron(s,arm)
    shoulder,elbow,wrist,fist=([P(398,487,-65),P(352,557,-96),P(371,630,-148),P(390,646,-159)]
                                if near else [P(611,489,57),P(642,559,42),P(650,588,-51),P(685,579,-94)])
    # Bridges remain underneath the overlapping plates as the elbow flexes.
    turn('Sleeve',shoulder,elbow,[(0,58),(.8,50),(1.34,39)],'rim',arm)
    for j in range(2):
        turn('Upper lame',shoulder,elbow,[(.28+j*.34,53),(.61+j*.34,61-j*5),
             (.73+j*.34,60-j*5),(.76+j*.34,48)],'iron',arm,[(2,'rim')],n=10)
    turn('Vambrace',elbow,wrist,[(-.26,41),(-.06,49),(0,56),(.14,55),(.20,48),
        (.73,43),(.76,49),(.9,49),(.96,41),(1.16,37)],'iron',fore,
        [(0,'rim'),(1,'gold'),(2,'gold'),(3,'gold'),(5,'gold'),(6,'gold'),(7,'gold')],12)
    # Articulated knuckles follow the grip, with an opposing thumb.
    along=(Vector((.69,0,-.72)) if near else Vector((.60,0,.80))).normalized()
    across=Y.cross(along)
    block('Palm',fist,(along,across,Y),(44,39,36),'glove',hand)
    for i in range(4):
        p=fist+along*((i-1.5)*20)-Y*(35-6*abs(i-1.5))
        block('Finger',p,(along,across,Y),(10,23,14),'glove',hand)
        block('Knuckle',p+across*22+Y*10,(along,across,Y),(10,12,17),'rim',hand)
    block('Thumb',fist+along*25-across*29-Y*21,(along,across,Y),(23,16,18),'glove',hand)
    if near:
        block('Hand lining',fist-X*12-Y*27,(along,across,Y),(32,32,22),'glove',hand)
        panel('Gauntlet', [P(x,y,-202) for x,y in
              [(328,644),(356,619),(381,609),(406,645),(361,688),(344,680)]],-Y*15,'iron',hand)

    thigh,shin,foot=['%s.%s'%(part,key) for part in ('upperleg','lowerleg','foot')]
    hip,knee,ankle=([P(447,683,-30),P(400,752,-77),P(357,831,-86)] if near else
                    [P(567,678,34),P(637,748,61),P(637,816,89)])
    turn('Cuisses',hip,knee,[(-.42,55),(.08,59),(.63,50),(.78,52),(1.16,42)],
         'rim',thigh,[(2,'iron'),(3,'hide')])
    # Close the moving hinge behind the knee without widening the front plate.
    pivot=P(399,767,-75) if near else P(625,754,63)
    ball('Knee hinge',pivot,(33,42,35),'rim',shin,seg=9,rings=5)
    turn('Greave',knee,ankle,[(-.29,47),(.09,50),(.50,43),(.77,44),(.81,50),
         (.94,50),(1.02,44),(1.16,42)],'iron',shin,[(3,'rim'),(5,'rim')],n=12,angle=34)
    # Poleyn: six planar facets meet at a raised boss, with a dark rolled edge.
    k=P(403,754,-121) if near else P(644,748,15)
    corners=[k+X*x+Z*z for x,z in [(-53,7),(-35,37),(18,43),(50,7),(38,-25),(-18,-39),(-46,-22)]]
    panel('Poleyn',corners,-Y*36, 'iron',shin,angle=15)
    # Flat sole and overlapping sabatons. Far boot turns out along the X axis.
    toe=Matrix.Rotation(radians(-3 if near else 56),3,'Z')
    side,forward=toe@X,toe@(-Y)
    heel=Vector((ankle.x,ankle.y+34 if near else ankle.y,36))
    def boot(name,profile,paint,bands=()):
        loft(name,[circle(heel+forward*f+Z*z,side*w,forward*l,12)
                   for z,f,w,l in profile],paint,foot,bands,angle=42)
    boot('Sole',[(0,22,49,75),(5,22,54,80),(16,22,54,79),(20,21,50,75)],'rim')
    boot('Sabatons',[(15,21,52,78),(27,22,51,75),(42,16,48,68),(54,6,46,56),
                     (58,5,49,56),(66,2,48,55),(70,0,42,50),(90,0,37,42)],'iron',[(3,'rim'),(5,'rim')])

# The blade is a double-edged diamond with unequal bevels and a sharp break
# to the point. Keep the guard, pommel and grip in the same weapon space.
G='handslot.r'
root=P(727,518,-108)
tip=P(919,264,-122)
W,N,L=axis(tip-root)
turn('Hilt',root-L*148,root,[(0,14),(.05,18),(1,18)],'hide',G,n=8)
turn('Pommel',root-L*163,root-L*119,[(0,13),(.25,24),(.62,28),(.8,23),(1,18)],'gold',G)
guard=[]
for t in (-1,-.95,-.8,-.36,0,.36,.8,.95,1):
    c=root+W*t*68+L*(16*t*t-4)
    r=14 if abs(t)==1 else 19
    guard.append([c+N*22*x+L*r*y for x,y in
                 [(-1,-.68),(-.75,-1),(.75,-1),(1,-.68),(1,.68),(.75,1),(-.75,1),(-1,.68)]])
loft('Quillons',guard,'gold',G,angle=33)
rows=[]
for t,w,h in [(0,35,15),(.1,37,17),(.66,51,23),(.989,.55,.32)]:
    c=root.lerp(tip,t)
    rows.append([c+W*w*x+N*h*y for x,y in
                 [(-1,0),(-.81,-.39),(0,-1),(.83,-.33),(1,0),(.81,.39),(0,1),(-.83,.33)]])
blade=loft('Blade',rows,'shade',G,angle=12)
blade.data.materials.append(material('sun'))
blade.data.materials.append(material('edge'))
for f in blade.data.polygons:
    if f.index<24:
        f.material_index=[2,1,0,2,2,0,1,2][f.index%8]

# Keep the existing export reflection and body multiplier. Flip winding once
# while converting the right-handed sculpt to pre-mirror model coordinates.
to_model=Matrix.Rotation(AZ,3,'Z') @ Matrix.Diagonal((-1.,1.,1.))
def convert(scale):
    total=0
    for ob,bone in PARTS:
        me=ob.data
        for v in me.vertices:
            v.co=to_model @ (v.co-X*512)/(PX*scale)
        me.flip_normals()
        me.update()
        me.calc_loop_triangles()
        total+=len(me.loop_triangles)
        if bone: assert bone in rig.data.bones
    return total

triangles=convert(EXPORT)
print('E02 designed body topology',triangles)
assert 8000<=triangles<=10200, triangles
# The UVs and contact lighting are authored in stance space. The armature
# stays at rest until the final inverse bind, so the pose is never applied twice.
rig.data.pose_position='REST'
body=join('Body',rig)

# Hand-cut masonry. Explicit chipped corners avoid running a collapse modifier
# on the bevels or cutting away the leaves. Shadowing comes from the posed feet.
def plinth():
    random.seed(75)
    lathe('Moss',[(247,-10),(258,8),(247,33),(184,39),(75,39)],'grass',None,32,at=(512,0,0))
    cuts=[2*pi*(i+random.uniform(-.09,.09))/12 for i in range(12)]
    for i,a in enumerate(cuts):
        b=cuts[(i+1)%12]+(2*pi if i==11 else 0)
        rad=random.uniform(307,316)
        h=random.uniform(21,33)
        contour=[(0,249),(.07,228),(.94,228),(1,249),(1,rad-18),(.92,rad-3),
                 (.48,rad),(.08,rad-3),(0,rad-14)]
        rings=[]
        for z,inset in [(-43,10),(-35,0),(h-14,0),(h,10)]:
            ring=[]
            for t,r in contour:
                angle=mixf(a+.007,b-.007,t)+(.5-t)*inset*.005
                radius=r+inset*(1 if r<252 else -1)+random.uniform(-2,2)
                ring.append(Vector((512+radius*sin(angle),-radius*cos(angle),z+random.uniform(-3,3))))
            rings.append(ring)
        loft('Cobble',rings,'portraitStone',None,angle=26)
    for x,y in [(290,-52),(449,-213),(733,44),(609,183)]:
        for j in range(3):
            a=Vector((x,y,34))
            d=Vector(((j-1)*42,-21+14*j,42+23*(j==1)))
            u,v,w=axis(d)
            loft('Leaf',[circle(a+d*t,u*r,v*r*.38,5)
                         for t,r in [(0,3),(.46,18),(.78,13),(1,1)]],
                 'leaf' if j==1 else 'bush2',None,angle=55)
    print('E02 designed base topology',convert(1))
    return join('Base')
base=plinth()
bpy.context.view_layer.update()

def transfer(ob, path, resolution):
    """Bake kit3d first, then sample the portrait only on visible atlas texels."""
    import numpy as np
    from mathutils.bvhtree import BVHTree
    me=ob.data
    names=[m.name.split('.')[0] for m in me.materials]
    families=[names[p.material_index] for p in me.polygons]
    bake(ob,path,size=resolution,samples=12)
    img=bpy.data.images[ob.name+'_tex']
    ref=bpy.data.images.load(os.path.join(os.path.dirname(__file__),
                             '../../Assets/Resources/Painted/Units/e02_1.png'),check_existing=False)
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
    red=(r>g*1.54)&(g<b*1.85)&(r>.18)
    gold=(r>g*1.10)&(g>b*1.62)&(r>.3)&(g>r*.47)
    metal=(sat<.31)&(val>.114)&(r>b*.82)&(y>232)&(x>276)&(x<738)
    leather=(sat>.19)&(sat<.62)&(r>g)&(g>=b*.93)&(val<.53)&(y>495)
    blade_mask=(sat<.27)&(val>.31)&(x>689)&(y<537)&(x+.77*y>1064)
    masks={'iron':metal,'rim':metal&(val<.58),'horn':red&(y<400),
           'gold':gold,'silk':red&(y>=399),'lining':red&(y>=399),
           'glove':leather,'hide':leather,'sun':blade_mask,'shade':blade_mask,'edge':blade_mask}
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
    pts.extend(v.co/EXPORT for v in base.data.vertices)
    faces.extend(tuple(off+i for i in p.vertices) for p in base.data.polygons)
    bvh=BVHTree.FromPolygons(pts,faces,all_triangles=True)
    view=to_model @ Vector((0,-cos(EL),sin(EL)))
    uv=me.uv_layers.active.data
    projected=[]
    for v in me.vertices:
        p=to_model.transposed()@v.co*(PX*EXPORT)
        projected.append((512+p.x,ORIGIN-p.z*cos(EL)-p.y*sin(EL)))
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
        a,b,c=np.array([projected[idx] for idx in (i,j,k)])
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
        strength=.71 if family in ('iron','rim','glove','hide') else .88
        w=strength*min(1.,(dot-.35)/.30)*confidence[family][sy[valid],sx[valid],None]
        atlas[dest[0],dest[1],:3]=(1-w)*atlas[dest[0],dest[1],:3]+w*rgb[sy[valid],sx[valid]]
    print('E02 visible material-matched texels',accepted)
    assert accepted>10000
    # A fine warm scumble breaks up broad planes on the unobserved sides, too.
    rng=np.random.default_rng(75)
    grain=rng.normal(0,.064,(resolution,resolution)).astype(np.float32)
    atlas[:,:,:3]*=(1+grain[:,:,None])
    img.pixels.foreach_set(atlas.ravel())
    img.update()
    img.scale(1024,1024)
    img.save()
    bpy.data.images.remove(ref)

clay=os.environ.get('IMS_E02_CLAY')=='1'
if not clay:
    base.hide_render=True
    transfer(body,T.out+'/E02.png',2048)
    base.hide_render=False
    # Place the body at its exported scale so the feet contact the grass.
    rig.scale*=EXPORT
    bpy.context.view_layer.update()
    bake(base,T.out+'/Base_E02.png',512,samples=16)
    rig.matrix_world=mw
    bpy.context.view_layer.update()

rig.data.pose_position='POSE'
bpy.context.view_layer.update()
undo={b.name:b.bone.matrix_local @ b.matrix.inverted() for b in rig.pose.bones}
original=[v.co.copy() for v in body.data.vertices]
for v in body.data.vertices:
    assert len(v.groups)==1 and v.groups[0].weight==1
    v.co=undo[body.vertex_groups[v.groups[0].group].name] @ v.co
body.data.update()
bpy.context.view_layer.update()
ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get())
error=max((v.co-p).length for v,p in zip(ev.data.vertices,original))
print('E02 inverse bind maximum stance error',error)
assert error<1.e-4
sc['ims_tex']='E02.png'
sc['ims_base_tex']='Base_E02'
sc['ims_mirror']=True
sc['ims_clips']=json.dumps({})
bpy.ops.wm.save_as_mainfile(filepath=T.out+('/clay.blend' if clay else '/unit.blend'))
