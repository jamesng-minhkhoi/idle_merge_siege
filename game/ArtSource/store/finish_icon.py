"""Run from repo root after icon.py. Pass final to export the selected render."""
import math
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageOps, ImageEnhance

work = Path(".worker/icon")
assets = Path("game/Assets/IMS/Icon")
resize = Image.Resampling.LANCZOS

def backdrop(n):
    glow = Image.radial_gradient("L").resize((n,n)).transform(
        (n,n), Image.Transform.AFFINE, (1,0,0,0,1,n*.14),Image.Resampling.BICUBIC,fillcolor=255)
    bg = ImageOps.colorize(glow,"#fffeb0","#006273","#ffb042",blackpoint=45,midpoint=94,whitepoint=162)
    rays = Image.new("L",bg.size)
    draw = ImageDraw.Draw(rays)
    for i in range(13):
        a = i*math.tau/13
        draw.polygon([(n*.5,n*.36)]+[(n*(.5+math.cos(t)),n*(.36+math.sin(t))) for t in (a,a+.16)],38)
    bg.paste("#ffdd84",mask=rays.filter(ImageFilter.GaussianBlur(n*.024)))
    draw = ImageDraw.Draw(bg)
    for side in (0,1):
        draw.polygon([(abs(side-x)*n,y*n) for x,y in [
            (0,.39),(.05,.4),(.06,.46),(.1,.45),(.09,.37),(.16,.38),(.18,.56),
            (.27,.61),(.29,.71),(.21,.7),(.2,1),(0,1)]],"#052336")
    for x,y,s in [(.08,.24,1),(.22,.15,.65),(.82,.21,1.2),(.92,.31,.6),
                  (.86,.86,1),(.15,.84,.8),(.09,.72,1.3),(.73,.11,.55)]:
        draw.polygon([((x+u*s)*n,(y+v*s)*n) for u,v in
                      [(.01,-.024),(.008,.006),(-.01,.022),(-.008,-.005)]],"#ffdc71")
    return bg

def finish(name):
    src = Image.open(work/(name+".png")).convert("RGBA")
    n = src.width
    alpha = src.getchannel("A")
    ink = Image.new("RGBA",src.size,"#180f23")
    ink.putalpha(alpha.filter(ImageFilter.MaxFilter(2*round(n*.009)+1)))
    ink.alpha_composite(ImageEnhance.Color(src).enhance(1.28))
    shine = Image.new("L",src.size)
    shine.paste(src.getchannel("R").point(lambda x: 210 if x>242 else 0),mask=alpha)
    halo = Image.new("RGBA",src.size,"#ff8112")
    halo.putalpha(shine.filter(ImageFilter.GaussianBlur(n*.035)))
    fg = Image.alpha_composite(halo,ink)
    bg = backdrop(n)
    full = bg.copy()
    full.paste(fg,mask=fg)
    return full,fg,bg

def sheet():
    row = Image.open(work/"row.png").convert("RGB")
    icons = [row.crop((x,15,x+140,155)) for x in (20,172,476,628,780,932,1084)]
    icons[2:2] = [finish(k)[0] for k in "ABC"]
    out = Image.new("RGB",(1520,560),"white")
    draw = ImageDraw.Draw(out)
    draw.rectangle((0,280,1520,560),fill="#111116")
    for i,icon in enumerate(icons):
        x = 6+i*152
        for offset in (0,280):
            draw.text((x+65,offset+153),"12ABC45678"[i],fill="grey")
            for n,y in [(140,10),(60,174),(29,242)]:
                mask = Image.new("L",(560,560))
                ImageDraw.Draw(mask).rounded_rectangle((0,0,559,559),128,fill=255)
                out.paste(icon.resize((n,n),resize),(x,offset+y),mask.resize((n,n),resize))
    out.save(work/"variants.png")

if "final" in sys.argv:
    full,fg,bg = finish("final")
    assert full.size == (1024,1024) and full.mode == "RGB"
    full.save(assets/"icon_1024.png")
    play = Path("release_out/store_pictures/play_icon_512.png")
    play.parent.mkdir(parents=True,exist_ok=True)
    full.resize((512,512),resize).save(play)
    bg.resize((432,432),resize).save(assets/"android_bg_432.png")
    adaptive = Image.new("RGBA",(432,432))
    adaptive.alpha_composite(fg.resize((236,236),resize),(98,98))
    circle = Image.new("L",adaptive.size)
    ImageDraw.Draw(circle).ellipse((74,74,357,357),fill=255)
    adaptive.paste((0,0,0,0),mask=ImageOps.invert(circle))
    adaptive.save(assets/"android_fg_432.png")
else:
    sheet()
