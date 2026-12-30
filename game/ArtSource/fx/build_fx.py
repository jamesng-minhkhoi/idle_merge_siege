# Draws the effects atlas: 4x4 cells of 256 px, white shapes with painted edges. Colour comes from the game.
import math,random,sys
from PIL import Image,ImageDraw,ImageFilter,ImageChops
S=256;K=4;N=S*K;random.seed(7)
def cell(): return Image.new('L',(N,N),0)
def fin(m,blur=0,shade=None):
    if blur: m=m.filter(ImageFilter.GaussianBlur(blur*K))
    m=m.resize((S,S),Image.LANCZOS)
    col=shade.resize((S,S),Image.LANCZOS) if shade else Image.new('L',(S,S),255)
    return Image.merge('RGBA',(col,col,col,m))
def radial(f):
    m=Image.new('L',(S,S));p=m.load()
    for y in range(S):
        for x in range(S):
            r=math.hypot(x-S/2+.5,y-S/2+.5)/(S/2-4);p[x,y]=int(255*max(0,min(1,f(r))))
    w=Image.new('L',(S,S),255);return Image.merge('RGBA',(w,w,w,m))
def blob(pts,d,v=255): d.polygon(pts,fill=v)
def glow(): return radial(lambda r:max(0,1-r)**2.2)
def ring(): return radial(lambda r:0 if r>1 else (max(0,(r-.62)/.3)**2 if r<.92 else (1-r)/.08))
def disc(): return radial(lambda r:(1-r)/.12)
def star(n,inner,rot=0):
    m=cell();d=ImageDraw.Draw(m);c=N/2;R=N/2-8*K
    d.polygon([(c+math.sin(rot+i*math.pi/n)*(R if i%2==0 else R*inner),c-math.cos(rot+i*math.pi/n)*(R if i%2==0 else R*inner)) for i in range(2*n)],fill=255);return m
def puff():
    m=cell();sh=Image.new('L',(N,N),205);d=ImageDraw.Draw(m);e=ImageDraw.Draw(sh);c=N/2
    L=[(0,0,.56)]+[(math.cos(a)*.42,math.sin(a)*.42,.36+.10*random.random()) for a in [i*math.tau/7 for i in range(7)]]
    for x,y,r in L:
        r*=N/2*.98;d.ellipse([c+x*N/2-r,c+y*N/2-r,c+x*N/2+r,c+y*N/2+r],fill=255)
    for x,y,r in L:
        r*=N/2*.80;q=.10*N/2;e.ellipse([c+x*N/2-r-q,c+y*N/2-r-q*1.4,c+x*N/2+r-q,c+y*N/2+r-q*1.4],fill=255)
    return fin(m,1.5,sh.filter(ImageFilter.GaussianBlur(7*K)))
def slash():
    m=cell();d=ImageDraw.Draw(m);d.ellipse([8*K,8*K,N-8*K,N-8*K],fill=255);d.ellipse([-30*K,34*K,N-52*K,N+16*K],fill=0);return fin(m,1)
def streak():
    m=cell();d=ImageDraw.Draw(m);c=N/2;d.polygon([(c-26*K,40*K),(c,8*K),(c+26*K,40*K),(c+3*K,N-6*K),(c-3*K,N-6*K)],fill=255);return fin(m,2)
def ray():
    m=Image.new('L',(S,S));p=m.load()
    for y in range(S):
        t=1-y/S
        for x in range(S):
            w=.10+.36*(1-t);p[x,y]=int(255*max(0,1-abs(x/S-.5)/w)**1.1*(math.sin(math.pi*min(1,t*1.02))**.8 if t<1 else 0))
    w=Image.new('L',(S,S),255);return Image.merge('RGBA',(w,w,w,m))
def flame():
    m=cell();sh=Image.new('L',(N,N),190);d=ImageDraw.Draw(m);e=ImageDraw.Draw(sh)
    P=[(.5,.03),(.62,.22),(.78,.36),(.88,.6),(.8,.84),(.6,.96),(.4,.96),(.2,.84),(.12,.6),(.2,.42),(.3,.5),(.36,.3)]
    d.polygon([(x*N,y*N) for x,y in P],fill=255);e.ellipse([.3*N,.5*N,.7*N,.94*N],fill=255);return fin(m,3,sh.filter(ImageFilter.GaussianBlur(10*K)))
def leaf():
    m=cell();sh=Image.new('L',(N,N),255);d=ImageDraw.Draw(m);e=ImageDraw.Draw(sh);pts=[]
    for i in range(41): t=i/40;pts.append((N/2+math.sin(math.pi*t)**.8*N*.27,N*.04+t*N*.92))
    for i in range(41): t=1-i/40;pts.append((N/2-math.sin(math.pi*t)**.8*N*.27,N*.04+t*N*.92))
    d.polygon(pts,fill=255);e.rectangle([N/2,0,N,N],fill=205);e.line([(N/2,N*.1),(N/2,N*.95)],fill=160,width=5*K);return fin(m,.6,sh)
def ice():
    m=cell();sh=Image.new('L',(N,N),220);d=ImageDraw.Draw(m);e=ImageDraw.Draw(sh);q=lambda *a:[(x*N,y*N) for x,y in a]
    d.polygon(q((.5,.03),(.74,.34),(.66,.94),(.36,.94),(.26,.34)),fill=255);e.polygon(q((.5,.03),(.55,.4),(.46,.94),(.3,.94),(.26,.34)),fill=255);e.polygon(q((.55,.4),(.74,.34),(.66,.94),(.46,.94)),fill=190);return fin(m,.6,sh)
def plank():
    m=cell();sh=Image.new('L',(N,N),235);d=ImageDraw.Draw(m);e=ImageDraw.Draw(sh);q=lambda *a:[(x*N,y*N) for x,y in a]
    d.polygon(q((.36,.05),(.44,.1),(.52,.03),(.64,.08),(.66,.9),(.58,.97),(.5,.9),(.42,.96),(.35,.9)),fill=255)
    for x in (.42,.5,.58): e.line(q((x,.05),(x+.01,.95)),fill=185,width=4*K)
    e.rectangle([.6*N,0,N,N],fill=200);return fin(m,.6,sh)
def shard():
    m=cell();sh=Image.new('L',(N,N),225);d=ImageDraw.Draw(m);e=ImageDraw.Draw(sh);q=lambda *a:[(x*N,y*N) for x,y in a]
    d.polygon(q((.2,.3),(.55,.08),(.85,.4),(.7,.88),(.3,.8)),fill=255);e.polygon(q((.2,.3),(.55,.08),(.5,.5)),fill=255);e.polygon(q((.85,.4),(.7,.88),(.5,.5)),fill=180);return fin(m,.6,sh)
def paper():
    m=cell();d=ImageDraw.Draw(m);d.rounded_rectangle([.24*N,.12*N,.76*N,.88*N],20*K,fill=255);return fin(m,.6)
def crown():
    m=cell();d=ImageDraw.Draw(m);d.polygon([(x*N,y*N) for x,y in [(.12,.82),(.08,.3),(.3,.52),(.5,.14),(.7,.52),(.92,.3),(.88,.82)]],fill=255);return fin(m,.8)
def crack():
    m=cell();d=ImageDraw.Draw(m);c=N/2
    for i in range(7):
        a=i*math.tau/7+random.uniform(-.2,.2);x=y=c;w=16*K
        for s in range(4):
            a+=random.uniform(-.5,.5);X=x+math.cos(a)*28*K;Y=y+math.sin(a)*28*K;d.line([x,y,X,Y],fill=255,width=int(w));x,y=X,Y;w*=.6
    return fin(m,.6)
A=Image.new('RGBA',(S*4,S*4),(255,255,255,0))
for i,f in enumerate([glow,ring,disc,lambda:fin(star(4,.22),1),lambda:fin(star(9,.5),1),puff,slash,streak,ray,flame,leaf,ice,plank,shard,paper,crown]): A.paste(f(),((i%4)*S,(i//4)*S))
A.save(sys.argv[1]+'/fx_atlas.png')
P=Image.new('RGB',A.size,(90,120,80));P.paste(A,(0,0),A);P.save(sys.argv[2])
