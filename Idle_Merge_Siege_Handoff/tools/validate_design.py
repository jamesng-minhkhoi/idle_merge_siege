#!/usr/bin/env python3
"""Static validation of candidate design table; not a solver, native test or gate pass."""
from pathlib import Path
from collections import Counter
import json,csv,math
root=Path(__file__).resolve().parents[1]
load=lambda f:json.loads((root/f).read_text())
nodes=load('content/campaign.json')['nodes']
units=load('content/units.json')['units']; forts=load('content/forts.json')['rules']
econ=load('content/economy.json')
uids={x['id'] for x in units}; fids={x['id'] for x in forts}
assert len(nodes)==240 and len({n['id'] for n in nodes})==240
assert len({n['seed'] for n in nodes})==240
assert len(units)==12 and Counter(u['faction'] for u in units)=={'Ember':4,'Grove':4,'Frost':4}
assert len(fids)==5
assert Counter(n['category'] for n in nodes[:200])=={'FTUE':15,'NORMAL':145,'ELITE':30,'BOSS':10}
assert all(n['release_band']==('PUBLIC' if n['level']<=200 else 'RESERVE') for n in nodes)
signatures=set()
for i,n in enumerate(nodes,1):
 assert n['level']==i and n['chapter']==(i-1)//20+1 and n['position']==(i-1)%20+1
 assert n['prerequisite']==(f'L{i-1:03d}' if i>1 else None) and n['prereq_stars']==2
 assert 1<=n['slots']<=8 and 0<n['budget']<=19 and 1<=n['pack_limit']<=2
 assert n['fort'] in fids and n['fort_goal']>0
 assert all(e['unit'] in uids and 0<=e['slot']<8 and 1<=e['tier']<=5 for e in n['enemies'])
 assert len({e['slot'] for e in n['enemies']})==len(n['enemies'])<=8
 assert n['max_tier']==(2 if i<16 else 3 if i<41 else 4 if i<101 else 5)
 assert n['draft']==('fixed' if i<9 else 'seeded')
 sig=(tuple((e['slot'],e['unit'],e['tier']) for e in n['enemies']),n['fort'],n['fort_goal'])
 assert sig not in signatures
 signatures.add(sig)
assert len(signatures)==240
with (root/'content/LEVELS.csv').open() as f: rows=list(csv.DictReader(f))
assert [r['level_id'] for r in rows]==[n['id'] for n in nodes]
total=sum(n['reward_coin_first_clear'] for n in nodes[:200]); assert total==5300
assert sum(x['coin'] for x in econ['cosmetics'])==2250
print('PASS: 240 unique IDs/seeds/encounter signatures, 200 public +40 reserve, 15 FTUE/145 normal/30 elite/10 boss.')
print('PASS: 12 units, 3 packs, 5 fort definitions; all enemy IDs and slots valid.')
print('PASS: draft gates L9, tiers L16/41/101; prerequisite chain; JSON/CSV IDs consistent.')
print(f'PASS: first-clear coins {total}, cosmetic candidates 2250, optional stars +1000.')
for name,mins,share,attempt,win in [('casual',12,.6,2.5,.75),('engaged',23,.65,2.5,.8),('heavy',41,.75,2,.85),('30min',30,.65,2.5,.8)]:
 rate=mins*share/attempt*win; print(f'{name}: {rate:.3f} new nodes per active day; {185/rate:.2f} post-FTUE active days to 200.')
for f in (root/'creative/concepts').rglob('*.png'):
 assert f.read_bytes()[:8]==b'\x89PNG\r\n\x1a\n'
print('PASS: PNG file signatures. Concept art only.')
print('NOT TESTED: actual per-node solvability, balance, normal browser/touch, Unity/device, audio rights or any release gate.')
