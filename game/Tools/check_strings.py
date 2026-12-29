#!/usr/bin/env python3
"""Checks content/strings/<lang>.csv against STRINGS_EN.csv: same keys and order, placeholders, length, leftovers. Exit 1 on any fault."""
import csv,re,sys,os
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Idle_Merge_Siege_Handoff/content')
L='es pt-BR fr de it ru pl tr id vi ja ko zh-Hans zh-Hant'.split(); en=list(csv.DictReader(open(f'{R}/STRINGS_EN.csv',encoding='utf-8'))); bad=0
def say(*a):
    global bad; bad+=1; print(*a)
for l in L:
    p=f'{R}/strings/{l}.csv'
    if not os.path.exists(p): say(l,'missing file'); continue
    t=list(csv.DictReader(open(p,encoding='utf-8')))
    if [r['key'] for r in t]!=[r['key'] for r in en]: say(l,'keys differ',set(r['key'] for r in en)^set(r['key'] for r in t)); continue
    wide=l in('ja','ko','zh-Hans','zh-Hant'); same=0
    for a,b in zip(en,t):
        x=b['text']; m=int(a['max_chars']); 
        if wide: m=max(6,round(m*.62))
        if not x or x!=x.strip() or '\n' in x: say(l,a['key'],'empty or loose spaces')
        if sorted(re.findall(r'\{\d\}',x))!=sorted(re.findall(r'\{\d\}',a['en'])): say(l,a['key'],'placeholder',x)
        if len(x)>m: say(l,a['key'],f'{len(x)}>{m}',x)
        if re.search('[—–]',x): say(l,a['key'],'dash',x)
        same+=x==a['en']
    if same>14: say(l,same,'lines identical to English')
print(len(L),'languages,',len(en),'lines,',bad,'faults'); sys.exit(bool(bad))
