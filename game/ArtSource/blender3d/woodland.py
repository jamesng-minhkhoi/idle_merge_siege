"""Shared sculpt details for the portrait troops, in Knight bind coordinates."""
from troop import *

kit3d.PAINT.update({
    'ember': ('#751b1b','#d03a23','#f5693c','#ffae60','cloth'),
    'pine': ('#29401b','#5b772c','#97b746','#d3e986','cloth'),
    'lime': ('#54691e','#a2b732','#d7eb69','#ffffa3','clean'),
    'ivy': ('#304716','#688c27','#add445','#e8ef84','clean'),
    'chestnut': ('#411e19','#7a3f24','#b56735','#e5a05c','strand'),
    'spark': ('#fff7cc','#ffffff','#ffffff','#ffffff','glow'),
    'peach': ('#c8794f','#f4b17c','#ffdaa7','#fff0cf','clean'),
})


def leaf(p,q,width,mat,bone,normal=(0,-1,0)):
    # Fold around a raised midrib and curve away at the tip.
    p,q=Vector(p),Vector(q)
    d=q-p
    w=d.cross(Vector(normal)).normalized()*width
    n=w.cross(d).normalized()*width
    v=[p,q+n*.22]
    for t,r in [(.36,1),(.71,.74)]:
        c=p+t*d+n*(.44 if t<.5 else .31)
        v.extend([c+w*r,c+n*.38,c-w*r,c-n*.36])
    f=[]
    for i in range(4):
        a,b=2+i,2+(i+1)%4
        f.extend([(0,a,b),(a,a+4,b+4,b),(1,b+4,a+4)])
    solid('leaf',v,f,mat,bone,angle=36)


def face(hair,stern=False):
    ball('hair',(0,.026,1.558),(.369,.337,.361),hair,'head',16,10)
    ball('face',(0,-.132,1.476),(.315,.299,.316),'peach','head',28,18)
    for s in [-1,1]:
        ball('eye',(.128*s,-.42,1.479),(.050,.023,.075),'eye','head',16,10)
        ball('light',(.128*s-.009,-.439,1.507),(.015,.007,.019),'spark','head',8,5)
        if stern:
            tube('brow',[(s*.063,-.435,1.567),(s*.184,-.391,1.62)],
                 [.02,.014],'eye','head',7,sub=1)
        tube('lock',[(.027,-.261,1.795),(.184*s,-.333,1.713),(.299*s,-.249,1.553),
                     (.322*s,-.197,1.339)],[.073,.089,.065,.009],hair,'head',8,sub=3)
    tube('mouth',[(-.043,-.416,1.371),(0,-.418,1.37 if stern else 1.349),(.044,-.416,1.371)],
         [.006,.01,.006],'chestnut','head',6,sub=2,up=Vector((0,1,0)))


def hooded(mage):
    cloth='ember' if mage else 'pine'
    face('chestnut',not mage)
    tube('hood',[(0,-.074,1.555),(0,.181,1.602),(.123,.404,1.656),(.295,.599,1.541),
                 (.429,.709,1.604)],[.436,.411,.259,.114,.009],cloth,'head',18,sub=3)
    def rim(a):
        return (.386*sin(a),-.256-.17*max(cos(a),0),1.526+.391*cos(a)-.052*abs(sin(a)))
    pts=[rim(i*pi/12) for i in range(-10,11)]
    tube('hem',[(x,y+.085,z) for x,y,z in pts],[.109]*21,cloth,'head',9,sub=1,up=Vector((0,1,0)))
    tube('border',pts,[.045]*21,'trim','head',12,sub=2,up=Vector((0,1,0)))
    def cape(u,v):
        x=2*u-1
        return Vector((x*(.28+.39*v)+.179*v,.193+.363*v-.125*x*x+.069*cos(16*u)*v,
                       1.155-.691*v+.065*sin(u*15)*v))
    patch('cape',cape,23,8,.039,cloth,'chest',angle=68)
    for pos in (.16,.40,.68,.84):
        tube('cloak_fold',[cape(pos,t)+Vector((0,.013,0)) for t in (0,.33,.65,1)],[.011,.022,.025,.007],cloth,'chest',8,sub=3)
    for s,k in [(-1,'r'),(1,'l')]:
        if mage:
            # Tuck the upper boot below the hem to avoid a dark penetration in the robe.
            ball('boot',(s*.171,-.040,.082),(.112,.143,.071),'leather','foot.'+k,13,8)
        else:
            ball('boot',(s*.173,-.078,.138),(.136,.213,.129),'leather','foot.'+k,11,6)
        for z,b in [(.282,'lowerleg.'),(.489,'upperleg.')]:
            ball('leg',(s*.176,0,z),(.127,.129,.188),'under',b+k,9,5)
        for x,b,r in [(.342,'upperarm.',.157),(.585,'lowerarm.',.141)]:
            ball('sleeve',(s*x,0,1.107),(.206,r,r),cloth if mage else 'pole',b+k,11,6)
        for x,m,r in [(.661,cloth,.167),(.724,'trim' if mage else 'leather',.172)]:
            lathe('cuff',[(r*.84,-.082),(r,0),(r*.93,.037)],m,'lowerarm.'+k,11,
                  at=(s*x,0,1.107),rot=Matrix.Rotation(s*pi/2,4,'Y'))
        m='peach' if mage else 'leather'
        ball('hand',(s*.844,-.022,1.097),(.117,.109,.115),m,'hand.'+k,11,7)
        ball('thumb',(s*.837,-.108,1.148),(.082,.059,.053),m,'hand.'+k,8,5)
    z=.151 if mage else .461
    r=.445 if mage else .351
    lathe('coat',[(r,z),(r-.004,z+.079),(.254,.767),(.319,1.041),(.238,1.168)],
          cloth,'spine',24,sy=.859,wob=lambda a,z:1+.06*sin(a*8))
    lathe('edge',[(r+.011,z-.017),(r+.017,z+.046),(r-.007,z+.057)],
          'trim' if mage else 'bush2','spine',28,sy=.86)
    for h,m,w in [(.746,'leather',.291),(1.085,cloth,.356),(1.163,cloth,.352)]:
        lathe('collar',[(w-.035,h-.073),(w,h-.034),(w,h+.045),(w-.05,h+.066)],m,'spine',16,sy=.913)
    if mage:
        # Raised central placket follows the bell silhouette; distinct warm fabric
        # and broader gold piping reproduce the original painted robe, not a flat stripe.
        def placket(u,v):
            z=mixf(.193,.740,v)
            r=mixf(.448,.268,v)+.019
            a=mixf(-1,1,u)*mixf(.385,.27,v)
            return Vector((r*sin(a),-.859*r*cos(a)-.012,z))
        patch('robe_placket',placket,8,12,.018,'robe_placket','spine',angle=72)
        for side in (0,1):
            pts=[placket(side,t)+Vector((0,-.017,0)) for t in (0,.18,.38,.58,.8,1)]
            tube('gold_placket_edge',pts,[.039,.038,.035,.032,.029,.027],'trim','spine',10,sub=2,up=Vector((0,1,0)))
            side_sign=2*side-1
            tube('gold_bodice_edge',[(side_sign*.073,-.263,.751),(side_sign*.052,-.296,.918),(side_sign*.039,-.311,1.134)],
                 [.027,.031,.033],'trim','spine',9,sub=3,up=Vector((0,1,0)))
        ball('belt_buckle',(0,-.29,.746),(.061,.034,.054),'trim','spine',10,6)
    for y,w,m in [(-.331,.113,'trim'),(-.382,.069,'gold' if mage else 'leather')]:
        ball('clasp',(0,y if mage else y+.077,1.112 if mage else .749),(w,.057,w),m,'spine',11,6)
