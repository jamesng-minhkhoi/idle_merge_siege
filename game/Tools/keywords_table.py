#!/usr/bin/env python3
"""Writes release/KEYWORDS.csv from the saved searches. Numbers are what the store returned; the chance is our reading of them."""
import json,csv,statistics as st,os
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Idle_Merge_Siege_Handoff'); E='research/evidence/keywords/'
WHY=[('looks for joining troops, our main action',3),('looks for merge games in general',2),('looks for battles between armies',3),('looks for castle sieges, our theme',3),('looks for strategy without internet, which this game offers',3),('looks for idle games; ours pays a small income only',1)]
WHY_AUTO=('looks for battles that fight by themselves',3)
rows=[];n={}
for f in('kw_ios.json','kw_android.json'):
    for r in json.load(open(os.path.join(R,E+f))):
        k=(r['store'],r['language']); i=n.get(k,0); n[k]=i+1
        why,fit=WHY[i]
        if r['language']=='en': why,fit=[WHY[0],WHY[1],WHY[4],WHY[3],WHY_AUTO,WHY[5]][i]
        if r['language'] in('ja','ko','zh-Hans','zh-Hant'): why,fit=[WHY[0],WHY[1],WHY_AUTO,WHY[3],WHY[4],WHY[5]][i]
        g=r['games']
        if r['store']=='android' and r['country']=='cn':
            chance='NOT_SEARCHED: Google Play is not offered in mainland China'; seen=''; status='NOT_USED'
        elif not g: chance='no app returned: nobody competes, or nobody searches'; seen=''; status='REJECTED'
        else:
            seen='; '.join(a[0].replace(';',',') for a in g[:5])
            if r['store']=='ios':
                m=int(st.median(a[1] for a in g)); c='good' if m<500 else 'fair' if m<5000 else 'low'
                chance=f'{c}: median {m} ratings among the first {len(g)}'
            else: chance=f'UNMEASURED: {len(g)} apps read, the page shows no counts here'; c=''
            status='CANDIDATE' if fit==3 and c!='low' else 'SECONDARY' if fit>=2 else 'REJECTED'
        rows.append([r['store'],r['language'],r['country'].upper(),r['phrase'],why,seen,fit,chance,E+f,'2026-12-30','',status])
with open(os.path.join(R,'release/KEYWORDS.csv'),'w',newline='') as o:
    w=csv.writer(o); w.writerow('store,language,country_searched,phrase,why_players_type_it,games_seen,fit_0_3,chance_to_be_seen,evidence_ids,searched_date,used_in,status'.split(',')); w.writerows(rows)
from collections import Counter; print(len(rows),Counter((r[0],r[-1]) for r in rows))
