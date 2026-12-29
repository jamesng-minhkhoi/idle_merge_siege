#!/usr/bin/env python3
"""Moves each level toward a target win rate of the solver's "normal" player.
Levers: credits, one enemy's tier, fort goal. Keeps a change only if it helps. Works on a copy of the content.
  tune.py WORKDIR ROUNDS     continue from WORKDIR/Content/campaign.json (WORKDIR = copy of the solver's build folder)"""
import csv, json, random, subprocess, sys, copy
from pathlib import Path
from statistics import mean
W=Path(sys.argv[1]); rounds=int(sys.argv[2]); C=W/'Content/campaign.json'; S=W/'state.json'

def target(n):
    l,cat=n['level'],n['category']
    if l<=15: return None                      # guided levels are set by hand
    t=.95-.02*(l-16) if l<20 else .90-.22*min(l-20,180)/180-.04*((l-1)%20)/19
    return t-{'ELITE':.08,'BOSS':.15}.get(cat,0)+(.0 if l>=20 else 0)

def run(doc):
    C.write_text(json.dumps(doc,indent=2,ensure_ascii=False)); out=W/'q.csv'
    subprocess.run(['dotnet',str(W/'Solver.dll'),'--from','16','--budget','1','--out',str(out)],check=True,stdout=subprocess.DEVNULL)
    r={}
    for x in csv.DictReader(out.open()): r.setdefault(x['node'],[]).append(float(x['normal_win']))
    return r

def loss(n,v): return abs(mean(v)-target(n))+2*max(0,.5-max(v))+max(0,.15-min(v))
def sig(n): return (tuple((e['slot'],e['unit'],e['tier']) for e in n['enemies']),n['fort'],n['fort_goal'])

def change(n,v,rng,sigs):
    m=copy.deepcopy(n); harder=mean(v)>target(n); gap=abs(mean(v)-target(n)); opts=['tier','goal','tier']
    if gap>.12 or max(v)<.5: opts+=['budget','budget']
    k=rng.choice(opts); d=1 if harder else -1
    if k=='budget':
        m['budget']-=d
        if not max(4,m['slots']-1)<=m['budget']<=19: return None
    elif k=='goal':
        m['fort_goal']+=2*d
        if not 10<=m['fort_goal']<=48: return None
    else:
        es=[e for e in m['enemies'] if 1<=e['tier']+d<=min(m['max_tier'],4)]
        if not es: return None
        rng.choice(es)['tier']+=d
    return None if sig(m) in sigs else m

doc=json.loads(C.read_text())
st=json.loads(S.read_text()) if S.exists() else {'round':0,'res':run(doc)}
for _ in range(rounds):
    st['round']+=1; rng=random.Random(st['round']); trial=copy.deepcopy(doc); sigs={sig(n) for n in doc['nodes']}
    for i,n in enumerate(doc['nodes']):
        if target(n) is None or loss(n,st['res'][n['id']])<.06: continue
        m=change(n,st['res'][n['id']],rng,sigs)
        if m: trial['nodes'][i]=m; sigs.add(sig(m))
    r=run(trial); kept=0
    for i,m in enumerate(trial['nodes']):
        n=doc['nodes'][i]
        if m!=n and loss(m,r[m['id']])<loss(n,st['res'][n['id']]): doc['nodes'][i]=m; st['res'][m['id']]=r[m['id']]; kept+=1
    L=[loss(n,st['res'][n['id']]) for n in doc['nodes'] if target(n) is not None]
    print(st['round'],'kept',kept,'mean loss %.3f'%mean(L),'over .12:',sum(x>.12 for x in L),flush=True)
C.write_text(json.dumps(doc,indent=2,ensure_ascii=False)); S.write_text(json.dumps(st))
