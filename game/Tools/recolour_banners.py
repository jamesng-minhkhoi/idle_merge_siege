"""Banners of other factions, made from the painted cloth of a land picture itself.
usage: recolour_banners.py field.png out_prefix     (needs numpy)
Writes <prefix>_<grove|frost>_<left|gate|right>.png: only the cloth. Prints where each belongs in the picture (0..1)."""
import sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
BOX=(0.15,0.05,0.85,0.27)                       # left, top, right, bottom of the picture
im=Image.open(sys.argv[1]).convert('RGB'); W,H=im.size
x0,y0,x1,y1=[int(v) for v in (BOX[0]*W,BOX[1]*H,BOX[2]*W,BOX[3]*H)]
a=np.asarray(im.crop((x0,y0,x1,y1))).astype(float)
h,w=a.shape[:2]
areas=[(174,134,236,232),(316,110,406,250),(494,134,552,232)]        # side, gate, side
centres=[(205.5,175,17),(361,174,25),(525,175,17)]
r,g,b=a[...,0],a[...,1],a[...,2]
cloth=np.zeros((h,w),bool)
for k,(l,t,rr,bb) in enumerate(areas):
    part=np.zeros((h,w),bool); part[t:bb,l:rr]=True
    red=(r>62)&(r-g>38)&(r-b>30)&(g<r*.5)
    if k!=1: red&=~((np.arange(h)[:,None]<137))
    cx,cy,s_=centres[k]; yy,xx=np.mgrid[0:h,0:w]
    red|=part&(abs(xx-cx)<s_*1.1)&(abs(yy-cy)<s_*1.5)
    lone=Image.fromarray((red*255).astype("uint8")).copy(); ImageDraw.floodfill(lone,(int(cx),int(cy)),128); red=np.asarray(lone)==128   # only what hangs together
    cloth|=part&red
m=Image.fromarray((cloth*255).astype('uint8')).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MedianFilter(3))
gold=(g>95)&(r>150)&(b<110)
fill=a.copy()
for (cx,cy,s) in centres:                         # cloth where the flame was: colours from left and right of it
    l,rr,t,bb=int(cx-s*1.05),int(cx+s*1.05),int(cy-s*1.45),int(cy+s*1.95)
    rng=np.random.default_rng(3)
    for y in range(t,bb):
        L=a[y,l-4:l].mean(0); R=a[y,rr:rr+4].mean(0)
        t_=np.linspace(0,1,rr-l)[:,None]
        fill[y,l:rr]=L*(1-t_)+R*t_+rng.normal(0,2.5,(rr-l,1))
sm=Image.fromarray(fill.clip(0,255).astype('uint8'))
v=np.asarray(sm).astype(float).max(2)/200.0
def emblem(kind):
    K=6; e=Image.new('L',(w*K,h*K),0); d=ImageDraw.Draw(e)
    for (cx,cy,s) in centres:
        P=lambda x,y:((cx+x*s)*K,(cy+y*s)*K)
        if kind=='grove':
            pts=[]
            for i in range(41):
                t=i/40; pts.append((0.62*math.sin(math.pi*t)**0.85,-1.15+2.0*t))
            d.polygon([P(x,y) for x,y in pts]+[P(-x,y) for x,y in reversed(pts)],fill=255)
            d.line([P(0,-0.6),P(0,0.8)],fill=0,width=int(.10*s*K)); d.line([P(0,0.78),P(0,1.35)],fill=255,width=int(.14*s*K))
            for y in(-.2,.2,.55):
                for sx in(-1,1): d.line([P(0,y),P(.38*sx,y-.32)],fill=0,width=int(.075*s*K))
        else:
            for k in range(6):
                q=math.radians(60*k+30); ux,uy=math.cos(q),math.sin(q)
                d.line([P(0,0),P(ux*1.05,uy*1.05)],fill=255,width=int(.17*s*K))
                for sg in(-1,1):
                    z=q+sg*math.radians(55)
                    d.line([P(ux*.6,uy*.6),P(ux*.6+math.cos(z)*.38,uy*.6+math.sin(z)*.38)],fill=255,width=int(.13*s*K))
    return np.asarray(e.resize((w,h),Image.LANCZOS)).astype(float)[...,None]/255
for kind,col in(('grove',(74,140,62)),('frost',(48,112,190))):
    out=np.array(col)[None,None]*v[...,None]
    e=emblem(kind); light=np.array((246,190,72))[None,None]*(0.82+0.22*np.clip(v[...,None],0,1.2))
    out=out*(1-e)+light*e
    al=np.asarray(m.filter(ImageFilter.GaussianBlur(.6)))
    pic=Image.fromarray(np.dstack([out.clip(0,255),al]).astype('uint8'))
    for part,box in(('left',(170,133,240,235)),('gate',(312,106,410,252)),('right',(490,133,560,235))):
        pic.crop(box).save(sys.argv[2]+'_'+kind+'_'+part+'.png')
        if kind=='grove': print(part,'centre',(round((x0+(box[0]+box[2])/2)/W,5),round((y0+(box[1]+box[3])/2)/H,5)),'size',(round((box[2]-box[0])/W,5),round((box[3]-box[1])/H,5)))
