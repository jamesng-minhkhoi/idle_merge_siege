#!/usr/bin/env python3
"""build_text.py FULL_FONT_DIR : copies the texts into the game and cuts the fonts to the letters the game uses.
FULL_FONT_DIR holds NotoSans{JP,KR,SC,TC}.ttf from github.com/google/fonts (OFL). Run again after every text change."""
import csv,os,sys
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
from fontTools import subset
R=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../..')); C=R+'/Idle_Merge_Siege_Handoff/content'; O=R+'/game/Assets/Resources'
own='EnglishEspañolPortuguês (Brasil)FrançaisDeutschItalianoРусскийPolskiTürkçeBahasa IndonesiaTiếng Việt日本語한국어简体中文繁體中文'
def load(l):
    if l=='en': return [(r['key'],r['en']) for r in csv.DictReader(open(C+'/STRINGS_EN.csv',encoding='utf-8'))]
    return [(r['key'],r['text']) for r in csv.DictReader(open(f'{C}/strings/{l}.csv',encoding='utf-8'))]
L='en es pt-BR fr de it ru pl tr id vi ja ko zh-Hans zh-Hant'.split(); used={}
for l in L:
    t=load(l); used[l]=set(''.join(x for _,x in t))
    with open(f'{O}/Strings/{l}.csv','w',newline='',encoding='utf-8') as f:
        w=csv.writer(f,lineterminator='\n'); w.writerow(['key','text']); w.writerows(t)
base=set(map(chr,range(0x20,0x7f)))|set('×·…%+-/{}')
latin=base|set(map(chr,list(range(0xA0,0x250))+list(range(0x300,0x330))+list(range(0x400,0x460))+list(range(0x1EA0,0x1EFA))+list(range(0x2010,0x2027))+[0x20AB,0x20AC,0x202F]))
def cut(src,chars,out,wght=None):
    f=TTFont(src); order=set(f.getGlyphOrder())
    for t in f['cmap'].tables: # tabular lining figures instead of old-style ones
        for d in range(0x30,0x3A):
            if t.cmap.get(d) and t.cmap[d]+'.tf' in order: t.cmap[d]=t.cmap[d]+'.tf'
    if 'fvar' in f:
        ax={a.axisTag:(a.defaultValue if a.axisTag!='wght' else wght) for a in f['fvar'].axes}; f=instancer.instantiateVariableFont(f,ax)
    have=set(f.getBestCmap()); miss=[c for c in chars if ord(c) not in have and not c.isspace()]
    o=subset.Options(); o.layout_features=['*']; o.hinting=False; o.name_IDs=['*']; s=subset.Subsetter(o); s.populate(unicodes=[ord(c) for c in chars]); s.subset(f); f.save(f'{O}/Fonts/{out}.ttf')
    return miss
A=R+'/game/ArtSource/fonts'; D=sys.argv[1]
print('title font lacks',''.join(sorted(set(cut(A+'/AlegreyaSans-ExtraBold.ttf',latin,'Title'))&set().union(*(used[l] for l in L[:11])))) or 'nothing')
print('body font lacks',''.join(sorted(set(cut(A+'/AlegreyaSans-Bold.ttf',latin,'Body'))&set().union(*(used[l] for l in L[:11])))) or 'nothing')
for l,s,out in(('ja','JP','Japanese'),('ko','KR','Korean'),('zh-Hans','SC','ChineseSimplified'),('zh-Hant','TC','ChineseTraditional')):
    m=cut(f'{D}/NotoSans{s}.ttf',used[l]|base|set(own),out,800); print(out,'lacks',''.join(c for c in m if c in used[l]) or 'nothing')
for f in sorted(os.listdir(O+'/Fonts')):
    if f.endswith('.ttf'): print(f,os.path.getsize(O+'/Fonts/'+f))
