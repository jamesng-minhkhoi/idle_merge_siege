#!/usr/bin/env python3
"""Writes tuned levels back: campaign.json, LEVELS.csv and the copy in Resources.  adopt.py TUNED_CAMPAIGN_JSON"""
import csv,io,json,shutil,sys
from pathlib import Path
R=Path(__file__).resolve().parents[3]; H=R/'Idle_Merge_Siege_Handoff/content'
new=json.load(open(sys.argv[1])); J=H/'campaign.json'
end='\n' if J.read_text().endswith('\n') else ''
J.write_text(json.dumps(new,indent=2,ensure_ascii=False)+end)
raw=(H/'LEVELS.csv').read_bytes().decode(); nl='\r\n' if '\r\n' in raw else '\n'
rows=list(csv.DictReader(io.StringIO(raw))); by={n['id']:n for n in new['nodes']}
for r in rows:
    n=by[r['level_id']]; sep=next((s for s in ('; ',';','|',' ') if s in r['enemy_board']),None)
    r['enemy_board']=(sep or ';').join(f"{e['slot']}={e['unit']}:{e['tier']}" for e in n['enemies']); r['fort_goal']=n['fort_goal']; r['budget']=n['budget']
o=io.StringIO(newline=''); w=csv.DictWriter(o,list(rows[0]),lineterminator=nl); w.writeheader(); w.writerows(rows)
(H/'LEVELS.csv').write_bytes(o.getvalue().encode()); shutil.copy(J,R/'game/Assets/Resources/Content/campaign.json')
