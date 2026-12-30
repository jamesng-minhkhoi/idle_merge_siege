#!/usr/bin/env python3
"""Structural check only; never claims real device/store/quality validation."""
import argparse, csv, datetime, json, pathlib, re, sys
root=pathlib.Path(__file__).resolve().parents[1]
p=argparse.ArgumentParser()
p.add_argument("--stage", choices=["template","concept","handoff","art","ui","content","release","live"], default="template")
stage=p.parse_args().stage
SPEC=["PRODUCT_BRIEF","GAME_PROFILE","GAME_DESIGN","GAME_FEEL","HUD_UI_BIBLE","ART_ASSET_BIBLE","SOUND_MUSIC_BIBLE","ECONOMY_MONETIZATION","TECH_ARCHITECTURE","OWNER_INTAKE","PLAN_BUDGET"]
required=["START_HERE.md","AGENTS.md","CLAUDE.md","CLAUDE_START_PROMPT.md",*[f"spec/{s}.md" for s in SPEC],
 "research/RESEARCH_PROTOCOL.md","research/RESEARCH_LOOP.md","research/QUESTIONS.csv","research/BENCHMARK.csv","research/DECISIONS.csv","research/SOURCE_CATALOG.md","research/LESSONS.md","research/UI_CRAFT.md","research/ART_CRAFT.md","research/FIRST_MINUTES.md","research/WEBSITE_CRAFT.md","research/NAMING.md","tools/name_check.py",
 "creative/CREATIVE_PACK.md","creative/ASSET_MANIFEST.csv","creative/AUDIO_CUE_MANIFEST.csv","creative/STORYBOARD.csv","creative/SOCIAL_COPY.md",
 "release/STORE_RUNBOOK.md","release/LIVE_LOOP.md","release/LIVE_PLAN.csv","release/ASO_LOCALIZATION.md","release/KEYWORDS.csv","release/LISTINGS.csv","release/STORE_PLAN.md","release/STORE_PLAN.csv","release/WEBSITE.md","release/WEBSITE_PAGES.csv","release/SITE_BRIEF.csv",
 "qa/QA_GATES.md","qa/CONCEPT_GATE.md","qa/UI_LOOK_GATE.md","qa/ART_LOOK_GATE.md","qa/FIRST_LEVEL_GATE.md","qa/MATURITY_LOOP.md","qa/RELEASE_CANDIDATE_GATE.md","qa/MATURITY_SCORECARD.csv","qa/MODULE_ROWS.csv","qa/ROUND_LOG.csv","qa/GATE_REPORT.csv","tools/form_labels.json","spec/OFFERS.csv","spec/UI_MOMENTS.csv","spec/MATERIALS.csv","spec/FIRST_STEPS.csv"]
master=["FM1","FM2","FM3","FM4","FM5","CF1","CF2","CF3","DP1","DP2","DP3","DP4","DP5","DP6","DP7","RT1","RT2","RT3","RT4","RT5","ST1","CH1","VA1","VA2","VA3","VA4","VA5","FX1","FX2","FX3","UI1","UI2","UI3","UI4","UI5","UI6","UI7","AU1","AU2","AU3","MN1","MN2","MN3","MN4","LC1","LC2","AC1","PF1","PF2","MK1","MK2","MK3","MK4","MK5","MK6","GAP1"]
# Rows that a kind of game can make meaningless. Keep the same list in spec/GAME_PROFILE.md.
NA_OK={"FM4","CF2","CF3","CH1","DP1","DP2","DP3","DP4","DP5","DP6","DP7","ST1","RT1","RT2","RT3","RT4","RT5","MK4","MN1","MN2","MN3","MN4"}
PROCESS={"VA5","AU3","MN1","MN2","FM3","FM5","FX1","UI1","UI4","UI5","UI6","UI7","LC2","PF1","PF2","MK2","MK4","GAP1"}
SCORED_SLICE={"VA1","VA4","FX2","UI2","AU2"}
GR_CHECKS=["CHANGES_SINCE_ROUND","CLEAN_INSTALL","OFFLINE_START","SLOW_SERVICES","UPDATE_KEEPS","INTERRUPT","BUY_AND_RESTORE","ADS_SAFE","ALL_LANGUAGES","LANGUAGE_CHOICE","LOOK_MATCH","STORE_MATCH","MEASURES_ARRIVE","WAY_BACK"]
GR_NA={"SLOW_SERVICES","BUY_AND_RESTORE","ADS_SAFE","ALL_LANGUAGES","LANGUAGE_CHOICE","MEASURES_ARRIVE"}
KINDS={"game","official","talk","review","own_test"}
TODAY=datetime.date.today()
errors=[]
def bad(text):
    if text not in errors: errors.append(text)
for path in required:
    f=root/path
    if not f.is_file() or not f.stat().st_size: bad("Missing/empty "+path)

# ---------- small helpers ----------
def rows(path):
    f=root/path
    if not f.is_file(): return []
    with f.open(newline="",encoding="utf-8") as inp: return [{k:(v or "").strip() for k,v in r.items() if k} for r in csv.DictReader(inp)]
def ids(text): return [e.strip() for e in text.replace(";",",").split(",") if e.strip()]
def date(text):
    try: return datetime.date.fromisoformat(text)
    except ValueError: return None
def number(text):
    """Reads 40, 40%, 4.5 and 1,000. Anything else is None."""
    text=text.strip().rstrip("%").strip()
    if re.fullmatch(r"\d{1,3}(,\d{3})+(\.\d+)?",text): text=text.replace(",","")
    try: return float(text)
    except ValueError: return None
def inside(path,folder):
    """A real path strictly inside folder, or None."""
    if not path: return None
    f,top=(root/path).resolve(),(root/folder).resolve()
    return f if top in f.parents and f.exists() else None
SIGNS={".png":b"\x89PNG",".jpg":b"\xff\xd8",".jpeg":b"\xff\xd8",".wav":b"RIFF",".ogg":b"OggS",".mp4":b"ftyp",".mov":b"ftyp",".m4a":b"ftyp"}
def genuine(f):
    """Not empty, and pictures, sounds and videos really are what their name says."""
    if not f.is_file() or not f.stat().st_size: return False
    sign=SIGNS.get(f.suffix.lower())
    with f.open("rb") as inp: start=inp.read(16)
    return not sign or sign in start[:12]
def evidence(path):
    f=inside(path,"qa/evidence")
    if not f: return False
    return genuine(f) if f.is_file() else any(genuine(x) for x in f.rglob("*") if x.is_file())
def profile_answer(name):
    f=root/"spec/GAME_PROFILE.md"
    found=re.search(r"\*\*"+re.escape(name)+r":\*\*(.*)",f.read_text(encoding="utf-8") if f.is_file() else "")
    return found.group(1).replace("`","").strip().rstrip(".").casefold() if found else ""
MODULES={"online":"Online with other people","children":"Children are likely players","user_content":"Players make things others can see","paid_once":"Costs money to download","adverts":"Shows adverts"}
ACCOUNTS="Players have accounts"
def uses(module): return bool(re.match(r"yes\b",profile_answer(MODULES[module])))
def platforms(): return [w.strip() for w in re.split(r"[,;/&+]|\band\b",profile_answer("Platforms at launch")) if w.strip()]
def languages(): return [w.strip() for w in re.split(r"[,;/&+]|\band\b",profile_answer("Launch languages")) if w.strip()]
# Every game speaks these from its first release, unless the owner decided otherwise (release/ASO_LOCALIZATION.md).
USUAL_LANGUAGES=["en","es","pt-BR","fr","de","it","ru","pl","tr","id","vi","ja","ko","zh-Hans","zh-Hant"]
def check_profile():
    check_filled("spec/GAME_PROFILE.md")
    if not platforms() or any(x not in {"ios","android"} for x in platforms()): bad("Platforms at launch must be iOS, Android or both; found: "+(", ".join(platforms()) or "nothing"))
    if not languages() or any(not re.fullmatch(r"[a-z]{2,3}(-[a-z0-9]{2,4})*",x) for x in languages()): bad("Launch languages must be codes such as en, ja, pt-BR")
    absent=[x for x in USUAL_LANGUAGES if x.casefold() not in languages()]
    if absent and not any(d["status"]=="LOCKED" and d["decision_family"].casefold()=="owner" and d["chosen_value"].startswith("LANGUAGES") for d in decisions): bad("Launch languages left out without a LOCKED owner decision whose value begins with LANGUAGES: "+", ".join(absent))
    for question in [*MODULES.values(),ACCOUNTS]:
        if not re.match(r"(yes|no)\b",profile_answer(question)): bad("Answer yes or no in GAME_PROFILE: "+question)

cards=rows("qa/MATURITY_SCORECARD.csv")
questions=rows("research/QUESTIONS.csv")
decisions=rows("research/DECISIONS.csv")
bench=rows("research/BENCHMARK.csv")
rounds=rows("qa/ROUND_LOG.csv")
plan=rows("release/LIVE_PLAN.csv")
module_rows=rows("qa/MODULE_ROWS.csv")
kind={r["evidence_id"]:r["kind"] for r in bench}
locked={d["decision_id"] for d in decisions if d["status"]=="LOCKED" and d["decision_id"]}
silent=any(d["status"]=="LOCKED" and d["decision_family"].casefold()=="owner" and d["chosen_value"].startswith("SILENT") for d in decisions)
def names_locked(text): return bool(locked & set(re.findall(r"[\w-]+",text)))
for c in master:
    if c not in {r["check_id"] for r in cards}: bad("Maturity row removed: "+c)

# ---------- gate report: rows are only ever added; the newest row of a check counts ----------
def latest(gate):
    newest={}
    for r in rows("qa/GATE_REPORT.csv"):
        if r["gate_id"]==gate: newest[(r["check_id"],r["platform"].casefold())]=r
    return list(newest.values())
def passed(r): return r["status"]=="PASS" and bool(date(r["observed_date"])) and evidence(r["evidence_path"])

# ---------- filled documents ----------
FORMS=json.loads((root/"tools/form_labels.json").read_text(encoding="utf-8")) if (root/"tools/form_labels.json").is_file() else {}
def cells_of(line): return [c.strip() for c in line.strip().strip("|").split("|")]
def check_filled(path,late=False):
    """Every question of the blank form is still there and has an answer. What people add freely is not judged."""
    f=root/path
    data=f.read_text(encoding="utf-8") if f.is_file() else "TBD"
    if "Status: TEMPLATE" in data or "TBD" in data: bad("Unfilled template "+path); return
    form=FORMS.get(path,{"prompts":[],"tables":[]}); lines=data.split("\n")
    for prompt in form["prompts"]:
        at=next((n for n,l in enumerate(lines) if prompt in l),None)
        if at is None: bad("Question removed from "+path+": "+prompt[:60]); continue
        if re.search(r"\w{2}",lines[at].split(prompt,1)[1]): continue
        after=next((l for l in lines[at+1:] if l.strip()),"")
        same_level=re.match(r"\s*[-*] ",after) and len(after)-len(after.lstrip())<=len(lines[at])-len(lines[at].lstrip()) and lines[at].lstrip().startswith(("- ","* "))
        if not after or re.match(r"##? ",after) or same_level or any(x in after for x in form["prompts"]): bad("Nothing written after \""+prompt[-60:]+"\" in "+path)
    for table in form["tables"]:
        at=next((n for n,l in enumerate(lines) if l.startswith("|") and cells_of(l)==table["header"]),None)
        if at is None: bad("Table removed from "+path+": "+table["header"][0]); continue
        body=[]
        for l in lines[at+2:]:
            if not l.startswith("|"): break
            body.append(cells_of(l))
        gone=[x for x in table["rows"] if x not in {c[0] for c in body}]
        if table["free"]: gone=[f"at least {len(table['rows'])} rows are needed"] if len(body)<len(table["rows"]) else []
        for x in gone: bad("Question removed from "+path+": "+x[:60])
        for c in body:
            if any(re.match(r"none\b\W*\w.{3}",x,re.I) for x in c): continue # "none: why" explains the whole row
            c+= [""]*(len(table["header"])-len(c))
            empty=[h for h,x in zip(table["header"],c) if not x and (late or h!="Capture")]
            if empty: bad("Empty cells in "+path+": "+c[0][:40]+" ("+", ".join(empty)+")")

# ---------- research ----------
def check_questions(loops):
    measures={r["measure_id"] for r in plan if r["measure_id"]}
    for loop in loops:
        if loop not in {q["loop"] for q in questions}: bad("No research questions for loop "+loop)
    for q in questions:
        id=q["question_id"] or "(no id)"
        if q["loop"] not in {"R0","R1","R2","R3","R4","R5"}: bad("Unknown research loop in "+id)
        if q["status"] not in {"ANSWERED","TESTING","CONFIRMED","REFUTED","RETIRED"}: bad("Research question still open: "+id); continue
        if q["status"]=="RETIRED":
            if not all(q[k] for k in ["question","answer","what_changed"]): bad("Retired question without its answer and the reason: "+id)
            continue
        fact=q["type"]=="fact"
        if q["type"] not in {"fact","judgement"}: bad("Question type must be fact or judgement: "+id)
        if not all(q[k] for k in ["question","decision_at_stake","evidence_for","answer"]) or (not fact and not all(q[k] for k in ["what_would_change_it","test_in_game"])): bad("Incomplete research question "+id)
        plus,minus=ids(q["evidence_for"]),ids(q["evidence_against"])
        for e in plus:
            if e not in kind: bad("Unknown evidence "+e+" in "+id)
        if fact:
            if not any(kind.get(e) in {"official","own_test"} for e in plus): bad("A fact needs an official source or an own measurement: "+id)
        else:
            against=q["evidence_against"]
            if against.startswith("NONE_FOUND:"):
                if len(against)<25: bad("Say where you looked for the opposite: "+id)
            elif not minus or any(e not in kind for e in minus): bad("No search for the opposite: "+id)
            elif set(plus)&set(minus): bad("Same evidence for and against: "+id)
            checked,last=number(q["sources_checked"]),number(q["last_changed_at_source"])
            if q["confidence"] not in {"HIGH","MEDIUM","LOW"}: bad("No confidence given: "+id)
            elif checked is None or last is None or last<1 or checked<last: bad("Source counts missing or impossible: "+id)
            elif q["confidence"]!="LOW" and checked-last<2: bad("Stopped looking too early, or confidence must be LOW: "+id)
            if q["status"] in {"CONFIRMED","REFUTED"} and not q["test_result"]: bad("Closed without a test result: "+id)
            if stage in {"release","live"} and q["status"] in {"ANSWERED","TESTING"} and not (q["test_in_game"].startswith("LIVE:") and measures & set(re.findall(r"[\w-]+",q["test_in_game"][5:]))): bad("Answer never tested in the game, and no LIVE: measure from LIVE_PLAN named: "+id)
        if q["status"]=="REFUTED" and not q["what_changed"]: bad("Refuted answer, but nothing changed because of it: "+id)
        if stage!="concept" and q["decision_id"] not in {d["decision_id"] for d in decisions}: bad("Research question without a decision: "+id)
        looked,again=date(q["last_looked"]),date(q["review_by"])
        if not looked or looked>TODAY: bad("No real date of the last look: "+id)
        if not again: bad("No date to look again: "+id)
        elif stage=="live" and q["loop"]!="R5" and not q["test_in_game"].startswith("LIVE:"): pass # settled before release
        elif again<TODAY: bad("Answer is out of date, look again: "+id)
        elif looked and (again-looked).days>180: bad("Look again within 180 days: "+id)

# ---------- gates ----------
def check_concept():
    got={r["check_id"]:r for r in latest("GC")}
    for c in ["PROMISE","CORE_TEST","APPEAL","OWNER_GO"]:
        r=got.get(c)
        if not r: bad("Idea gate: missing check "+c); continue
        if not passed(r): bad("Idea gate: no passing evidence for "+c)
        if c=="OWNER_GO" and not r["observed"]: bad("Idea gate: the owner's own words are missing")
        if c!="OWNER_GO" and not re.match(r"GO\b",r["observed"]): bad("Idea gate: result of "+c+" is not GO; only the owner may go on, with GO by owner and the risk")
def check_scope():
    if len([r for r in cards if r["check_id"].startswith("X")])<2: bad("Fewer than two scorecard rows (X...) for what this kind of game needs")
    check_profile()
    for r in module_rows:
        if r["module"] in MODULES and uses(r["module"]) and r["check_id"] not in {c["check_id"] for c in cards}: bad("Scorecard lacks module row "+r["check_id"]+" ("+r["module"]+")")
    advert_row=any(r["check_id"]=="MN2" and r["status"]!="NOT_APPLICABLE" for r in cards)
    if advert_row!=uses("adverts"): bad("Row MN2 and the answer to \"Shows adverts\" in GAME_PROFILE do not agree")
    process=PROCESS|{r["check_id"] for r in module_rows if r["process"]=="yes"}
    allowed=NA_OK|{r["check_id"] for r in module_rows}|({"AU1","AU2","AU3"} if silent else set())
    for r in cards:
        id=r["check_id"]
        if r["status"]=="NOT_APPLICABLE":
            if id not in allowed: bad("This row can never be NOT_APPLICABLE: "+id)
            elif not names_locked(r["open_finding"]): bad("NOT_APPLICABLE needs the ID of a LOCKED decision: "+id)
            continue
        if (id in process or id.startswith("X")) and r["reference_value"]=="PROCESS" and r["floor"]: continue
        for e in ids(r["reference_evidence_ids"]):
            if e not in kind: bad("Unknown evidence "+e+" in "+id)
        if not all(r[k] for k in ["floor","reference_value","reference_evidence_ids"]): bad("Maturity target not set from references: "+id)
def sells(): return any(r["check_id"]=="MN1" and r["status"]!="NOT_APPLICABLE" for r in cards)
def check_earning():
    """How the game earns is researched like everything else, and every offer has a reason."""
    money=[d for d in decisions if d["decision_family"].casefold()=="monetization" and d["status"]=="LOCKED"]
    if not money: bad("No LOCKED decision of the family monetization (how the game earns, or why it does not)")
    if not any(q["type"]=="judgement" and q["decision_family"].casefold()=="monetization" and q["decision_id"] in {d["decision_id"] for d in money} for q in questions): bad("No research question of the family monetization behind that decision")
    offers=[r for r in rows("spec/OFFERS.csv") if r["status"]!="DROPPED"]
    for kind_needed,on in (("purchase",sells()),("advert",uses("adverts"))):
        have=any(r["kind"]==kind_needed for r in offers)
        if on and not have: bad("OFFERS has no "+kind_needed+", but the game uses them")
        if have and not on: bad("OFFERS has a "+kind_needed+", but the scorecard or profile says the game has none")
    games={r["evidence_id"] for r in bench if r["kind"]=="game"}
    for r in offers:
        id=r["offer_id"] or "(no id)"
        if r["kind"] not in {"purchase","advert"} or not all(r[k] for k in ["offer_id","name","what_player_gets","why_they_want_it","first_seen_when","price_or_reward","limit","free_way"]): bad("Offer incomplete: "+id)
        if len(set(ids(r["reference_ids"]))&games)<2: bad("Offer needs at least two games that do something similar: "+id)
        if r["decision_id"] not in locked: bad("Offer without a LOCKED decision: "+id)
        if stage=="release" and (r["status"]!="PASS" or not r["store_ids"]): bad("Offer not tested, or without its store or advert unit name: "+id)
def check_research_base():
    games=[r for r in bench if r["kind"]=="game"]
    if len({r["title"].casefold() for r in games if r["title"]})<20: bad("Fewer than 20 distinct benchmark games; verify relevant coverage per decision manually")
    for r in bench:
        if r["kind"] not in KINDS: bad("Evidence kind must be game, official, talk, review or own_test: "+r["evidence_id"])
        if not all(r[k] for k in ["evidence_id","title","studio","observed_date","decision_family","source_url","observation","limitation"]): bad("Incomplete benchmark row "+r["evidence_id"])
    breadth={}
    for r in games:
        for f in ids(r["decision_family"]): breadth.setdefault(f.casefold(),set()).add(r["title"].casefold())
    if not decisions: bad("No material decisions")
    if decisions and not any(d["status"]=="LOCKED" and d["decision_family"].casefold() not in {"technical","legal","platform","owner"} for d in decisions): bad("No design decision is LOCKED on evidence")
    for d in decisions:
        id,fam=d["decision_id"],d["decision_family"].casefold()
        if d["status"] not in {"LOCKED","HYPOTHESIS","REPLACED"}: bad("Unresolved decision "+id)
        if not all(d[k] for k in ["decision_id","chosen_value","alternatives","reasoning","acceptance_check"]) or (fam!="owner" and not d["evidence_ids"]): bad("Incomplete decision "+id)
        for e in ids(d["evidence_ids"]):
            if e not in kind: bad("Unknown evidence "+e+" in "+id)
        if d["status"]=="HYPOTHESIS" and stage=="release" and not any(q["decision_id"]==id and q["test_in_game"].startswith("LIVE:") for q in questions): bad("Still a guess at release, with no LIVE: question to test it: "+id)
        if d["status"]!="LOCKED": continue
        if fam in {"technical","legal","platform"}:
            if not any(kind.get(e) in {"official","own_test"} for e in ids(d["evidence_ids"])): bad("A technical, legal or platform decision needs an official source or an own test: "+id)
            continue
        if fam=="owner":
            if not re.search(r"OWNER \d{4}-\d\d-\d\d: *\S{2}",d["reasoning"]): bad("Owner decision needs the owner's words as OWNER YYYY-MM-DD: words: "+id)
        elif len(breadth.get(fam,()))<5 and "COVERAGE_GAP:" not in d["reasoning"]: bad("Fewer than five games studied for decision "+id+"; write COVERAGE_GAP: and why, if fewer exist")
REAL={"recorded","licensed_music","commissioned","ai_licensed"}
def check_manifest(path,name,id_key):
    """Returns the rows in use. NOT_APPLICABLE needs a decision, and something must be left."""
    all_rows=rows(path); used=[]
    for r in all_rows:
        if r["status"]!="NOT_APPLICABLE": used.append(r)
        elif not any(names_locked(v) for v in r.values()): bad(name+" set to NOT_APPLICABLE without the ID of a LOCKED decision: "+r[id_key])
    if not used and not (name=="Sound" and silent): bad("No "+name.lower()+" rows in use in "+path)
    return used
def check_sources(cues):
    live=any(d["status"]=="LOCKED" and d["decision_family"].casefold()=="owner" and "LIVE_SOUND" in d["chosen_value"] for d in decisions)
    for r in cues:
        id=r["cue_id"]
        if r["source_type"]=="live_play" and live: continue # sound the player makes, allowed by the owner
        if r["source_type"] not in REAL: bad("Sound is not a real recording or licensed music: "+id)
        page=r["source_url"]
        if not r["license_or_provenance"] or not (page.startswith("http") or (page and (root/page).is_file())): bad("Sound without licence, or without source page or contract file: "+id)
def check_score(r):
    id,score=r["check_id"],number(r["reviewer_score"])
    if not r["reviewer"] or not r["builder"] or r["reviewer"].casefold()==r["builder"].casefold(): bad("Score must come from a named reviewer who is not the builder: "+id)
    if score is None or not 8<=score<=10: bad("Independent score below 8 (or not from 0 to 10): "+id)
def check_listings():
    """Every store and launch language has its own searched words and its own page, within the stores' limits (read 2026-12-27)."""
    if not any(q["type"]=="judgement" and q["decision_family"].casefold()=="aso" for q in questions): bad("No research question of the family aso (how players search)")
    if not any(r["area"]=="discovery" for r in plan): bad("LIVE_PLAN has no measure of the area discovery")
    pages,phrases=rows("release/LISTINGS.csv"),rows("release/KEYWORDS.csv")
    for store in platforms():
        for lang in languages():
            here=lambda r: r["store"].casefold()==store and r["language"].casefold()==lang
            where=store+" "+lang
            found={r["phrase"].casefold() for r in phrases if here(r) and r["phrase"] and r["why_players_type_it"] and r["games_seen"] and date(r["searched_date"])}
            if len(found)<5: bad(f"Fewer than five searched phrases for {where} ({len(found)})")
            page=next((r for r in pages if here(r)),None)
            if not page: bad("No store page text for "+where); continue
            if page["status"]!="PASS" or not all(page[k] for k in ["store_locale","app_name","subtitle_or_short","pictures_in_language","written_by"]): bad("Store page incomplete: "+where)
            if not page["checked_by"] or page["checked_by"].casefold()==page["written_by"].casefold() or not date(page["checked_date"]): bad("Store page not read by a second person: "+where)
            f=inside(page["description_path"],"."); text=f.read_text(encoding="utf-8").strip() if f and f.is_file() else ""
            if not text: bad("No description text for "+where)
            for name,value,most in (("name",page["app_name"],30),("second line",page["subtitle_or_short"],30 if store=="ios" else 80),("search words",page["search_words"],100),("promotional text",page["promotional_text"],170),("description",text,4000)):
                if len(value)>most: bad(f"Too long for {where}: {name} has {len(value)} of {most} characters")
            if store=="ios":
                words=[w.casefold() for w in page["search_words"].split(",")]
                if not page["search_words"]: bad("Search words missing for "+where)
                if any(w!=w.strip() for w in words): bad("Search words need commas without spaces: "+where)
                shown=set(re.findall(r"\w+",(page["app_name"]+" "+page["subtitle_or_short"]).casefold()))
                again=sorted({w for w in words if words.count(w)>1}|(set(words)&shown))
                if again: bad(f"Search words repeated for {where}: "+", ".join(again))
def check_website():
    """The public pages both stores ask for, live and approved. What the pages say needs a reader."""
    accounts=bool(re.match(r"yes\b",profile_answer(ACCOUNTS)))
    pages={r["page"]:r for r in rows("release/WEBSITE_PAGES.csv")}
    needed=["home","privacy","support"]+(["terms"] if accounts or sells() else [])+(["delete"] if accounts else [])+(["app-ads"] if uses("adverts") else [])
    for name in needed:
        r=pages.get(name)
        if not r: bad("Website lacks the page "+name); continue
        if not re.match(r"https://[^/\s]+\.[^/\s]+",r["address"]) or re.search(r"localhost|example\.",r["address"]): bad("Website page has no public https address: "+name)
        if name=="privacy" and r["address"].casefold().endswith(".pdf"): bad("The privacy page may not be a PDF")
        if name=="app-ads" and not re.fullmatch(r"https://[^/]+/app-ads\.txt",r["address"]): bad("app-ads.txt must be at the top of the site")
        if r["status"]!="PASS" or not r["languages"] or not r["used_in_stores_and_game"] or not date(r["checked_date"]) or not evidence(r["evidence_path"]): bad("Website page not checked live: "+name)
        if not date(r["owner_approved_date"]): bad("Website page not approved by the owner: "+name)
BRIEF={"content":["STUDIED","ONLY_OURS","ACTION","VISITOR","IDEA_1","IDEA_2","PICK","NOT_THE_SAME"],"release":["FIVE_SECONDS","LARGEST_GAP","SCORE"]}
def check_site_brief():
    """The home page grows out of this game: pages studied, ideas compared, result judged by someone else. Whether it looks good needs a reader."""
    brief={r["item_id"]:r for r in rows("release/SITE_BRIEF.csv")}
    for id in BRIEF["content"]+(BRIEF["release"] if stage=="release" else []):
        r=brief.get(id)
        if not r or not r["answer"] or r["answer"].upper()=="TBD" or not r["answered_by"] or not date(r["answered_date"]) or date(r["answered_date"])>TODAY: bad("Website brief not answered: "+id); continue
        if id=="STUDIED" and len({u.rstrip("/.,;)").casefold() for u in re.findall(r"https?://[^\s;,]+",r["answer"])})<5: bad("Website brief: fewer than five pages of other games studied")
        if id in BRIEF["release"] and not evidence(r["evidence_path"]): bad("Website brief lacks evidence: "+id)
    answer=lambda id: brief.get(id,{}).get("answer","").casefold()
    if answer("IDEA_1") and answer("IDEA_1")==answer("IDEA_2"): bad("Website brief: the two ideas are the same")
    if stage=="release" and answer("SCORE"):
        found=re.match(r"\d+(\.\d+)?",answer("SCORE"))
        if not found or not 8<=float(found[0])<=10: bad("The home page needs a score of 8 or more")
        if brief["SCORE"]["answered_by"].casefold()==brief.get("PICK",{}).get("answered_by","").casefold(): bad("The home page was scored by its own maker")
PICTURES={".png",".jpg",".jpeg",".webp",".mp4",".mov"}
def check_art():
    """The game's art follows one approved picture, and each material has its own finish, before the set is made."""
    own_finish=any(d["status"]=="LOCKED" and d["decision_family"].casefold()=="owner" and d["chosen_value"].startswith("ART_FINISH") for d in decisions)
    if not own_finish:
        materials=rows("spec/MATERIALS.csv"); marks={}
        if len(materials)<3: bad("MATERIALS needs every material the player sees (at least 3), or a LOCKED owner decision whose value begins with ART_FINISH")
        for r in materials:
            id=r["material_id"] or "(no id)"
            empty=[k for k in ("material","where_seen","own_mark","amount","light","varies_how") if not r[k]]
            if empty: bad("Material incomplete: "+id+" ("+", ".join(empty)+")")
            if r["amount"] and r["amount"] not in {"smooth","few","some","rough"}: bad("Material amount must be smooth, few, some or rough: "+id)
            mark=r["own_mark"].casefold().rstrip(". ")
            if re.match(r"none\b",mark):
                if not re.match(r"none\b\W*\w.{3}",mark): bad("No mark, and no reason why: "+id)
                if r["amount"]!="smooth": bad("A material without a mark is smooth: "+id)
            elif re.fullmatch(r"((some|fine|subtle|light|soft|rough|painted|hand-painted|painterly|small|more|a|few|and|with|visible|surface|brush)[\s,]+)*(textures?|textured|noise|grain|grunge|details?|scratches|strokes|brushwork|marks|wear)",mark): bad("\""+r["own_mark"]+"\" fits any material, say what only this one has: "+id)
            elif mark: marks.setdefault(mark,[]).append(id)
            sample=inside(r["sample_path"],".")
            if not sample or sample.suffix.lower() not in PICTURES or not genuine(sample): bad("No enlarged picture of this material: "+id)
        for same in marks.values():
            if len(same)>1: bad("Materials share the same mark: "+", ".join(same))
        if len(materials)>=3 and len({r["amount"] for r in materials})<2: bad("Every material has the same amount of texture")
    got={r["check_id"]:r for r in latest("GA")}
    for c in ["APPROVED_PICTURE","SIDE_BY_SIDE","SURFACE_ZOOM","COLD_LOOK","OWNER_FINISH"]:
        if c=="SURFACE_ZOOM" and own_finish: continue
        r=got.get(c)
        if not r: bad("Art look: missing check "+c); continue
        if not passed(r): bad("Art look: no passing evidence for "+c)
        if c in {"APPROVED_PICTURE","OWNER_FINISH"} and not r["observed"]: bad("Art look: the owner's own words are missing: "+c)
        if c=="SIDE_BY_SIDE" and not r["observed"]: bad("Art look: SIDE_BY_SIDE must list the differences, or say that there are none")
        if c!="COLD_LOOK" and (root/r["evidence_path"]).suffix.lower() not in PICTURES: bad("Art look: evidence must be the picture itself: "+c)
    if {"APPROVED_PICTURE","SIDE_BY_SIDE"}<=set(got) and got["APPROVED_PICTURE"]["evidence_path"]==got["SIDE_BY_SIDE"]["evidence_path"]: bad("Art look: the approved picture was compared with itself")
def check_look():
    """The look of the interface is planned moment by moment, tried on a stranger and picked by the owner before it is built."""
    if not any(d["status"]=="LOCKED" and d["decision_family"].casefold()=="ux" for d in decisions): bad("No LOCKED decision of the family ux (the look of the interface)")
    games={r["evidence_id"] for r in bench if r["kind"]=="game"}
    moments=rows("spec/UI_MOMENTS.csv"); details={}
    for k in ("hud","screen","popup"):
        if not any(r["kind"]==k for r in moments): bad("UI_MOMENTS has no "+k)
    for r in moments:
        id=r["moment_id"] or "(no id)"
        if r["kind"] not in {"hud","screen","popup"}: bad("Interface kind must be hud, screen or popup: "+id)
        empty=[k for k in ("screen","player_must_know","player_must_feel","container_thing","own_detail","picture","main_action","danger_action","removed","made_by") if not r[k]]
        if empty: bad("Interface moment incomplete: "+id+" ("+", ".join(empty)+")")
        thing=re.sub(r"^(a|an|the)\s+","",r["container_thing"].casefold())
        if thing.startswith("type_only:"):
            if len(thing)<25: bad("Say what carries the look instead of a thing: "+id)
        elif re.fullmatch(r"((simple|plain|rounded|round|cream|dark|light|white|parchment|wooden|styled|small|big|large|standard|default|nine-slice|ui|popup|dialog|modal)\s+)*(panel|box|card|modal|popup|dialog|window|frame|container|rectangle|sheet|overlay)",thing): bad("A \""+r["container_thing"]+"\" is not a thing from this game's world: "+id)
        if re.match(r"none\b",r["picture"],re.I) and not re.match(r"none\b\W*\w.{3}",r["picture"],re.I): bad("No picture, and no reason why: "+id)
        if r["kind"]=="popup" and r["own_detail"]: details.setdefault(r["own_detail"].casefold(),[]).append(id)
        if r["main_action"] and r["main_action"].casefold()==r["danger_action"].casefold()!="none": bad("The dangerous action is also the loudest one: "+id)
        if r["made_by"] and r["made_by"] not in {"modelled","drawn","photographed","type"}: bad("Interface parts must be modelled, drawn, photographed or type, never generated: "+id)
        if len(set(ids(r["reference_ids"]))&games)<2: bad("Interface moment needs at least two games that solve it: "+id)
        drawing=inside(r["drawing_path"],".")
        if not drawing or drawing.suffix.lower() not in PICTURES or not genuine(drawing): bad("No drawing of this moment: "+id)
    for same in details.values():
        if len(same)>1: bad("Popups that differ in nothing but text: "+", ".join(same))
    got={r["check_id"]:r for r in latest("GU")}
    for c in ["BUTTON_STATES","SWAP_TEST","COLD_LOOK","OWNER_PICK"]:
        r=got.get(c)
        if not r: bad("Interface look: missing check "+c); continue
        if not passed(r): bad("Interface look: no passing evidence for "+c)
        if c=="OWNER_PICK" and not r["observed"]: bad("Interface look: the owner's own words are missing")
        if c in {"BUTTON_STATES","OWNER_PICK"} and (root/r["evidence_path"]).suffix.lower() not in PICTURES: bad("Interface look: evidence must be the picture itself: "+c)
def check_first_steps():
    """Every step of the first units is planned, with a way on for a player who is stuck."""
    steps=rows("spec/FIRST_STEPS.csv"); games={r["evidence_id"] for r in bench if r["kind"]=="game"}
    hard={d["decision_id"] for d in decisions if d["status"]=="LOCKED" and d["chosen_value"].startswith("HARD_START")}
    if len(steps)<3: bad("FIRST_STEPS needs every step a new player takes in the first units (at least 3)")
    for r in steps:
        id=r["step_id"] or "(no id)"
        empty=[k for k in ("unit","player_does","new_here","shown_without_words","forgives","stuck_when","help_grows","way_on","event_name") if not r[k]]
        if empty: bad("First step incomplete: "+id+" ("+", ".join(empty)+")")
        if re.match(r"(a\s+)?(text|words?|message|label|tooltip|instructions?|dialog(ue)?)\b[\w\s]*$",r["shown_without_words"],re.I) or re.match(r"none\b",r["shown_without_words"],re.I): bad("First step is explained only in words: "+id)
        if re.match(r"(none|no|not needed|try again|retry|restart|start again|a?\s*hints?|help|wait|later)\b[\s.]*$",r["way_on"],re.I) or re.match(r"none\b",r["way_on"],re.I) and not hard&set(re.findall(r"[\w-]+",r["way_on"])): bad("First step without a way on for a stuck player: "+id)
        if re.search(r"\b(watch(es|ing)?|adverts?|ads?|buys?|pays?|purchases?|coins|gems)\b",r["way_on"],re.I) and not re.search(r"\b(no|without|never)\b",r["way_on"],re.I): bad("The way on in the first units must cost nothing: "+id)
        if len(set(ids(r["reference_ids"]))&games)<1: bad("First step needs a game that solves it well: "+id)
    for k in ("step_id","event_name"):
        given=[r[k] for r in steps if r[k] and not r[k].casefold().startswith("none")]
        if len(set(given))<len(given): bad("Two first steps share the same "+k)
def check_slice():
    check_first_steps()
    yes=[r for r in latest("GS") if r["check_id"]=="OWNER_YES"]
    if not yes: bad("First slice: no OWNER_YES row in GATE_REPORT")
    for r in yes:
        video=inside(r["evidence_path"],"qa/evidence")
        if r["status"]!="PASS" or not r["observed"] or not date(r["observed_date"]): bad("First slice: the owner's yes needs status PASS, date and own words")
        if not video or video.suffix.lower() not in {".mp4",".mov"} or not genuine(video) or video.stat().st_size<200_000: bad("First slice: evidence must be the video file the owner saw")
def check_candidate(released=False):
    """The exact store build (after release: the released one), on a real phone, for every launch platform. Returns the builds."""
    builds=set()
    for platform in platforms():
        mine=[r for r in rows("qa/GATE_REPORT.csv") if r["gate_id"]=="GR" and r["platform"].casefold()==platform]
        if not mine: bad("Release candidate: no checks for "+platform); continue
        build=mine[-1]["build"]
        if released:
            out=[r for r in latest("G6") if r["platform"].casefold()==platform]
            if not out or not out[-1]["build"]: bad("Gate lacks passing evidence: G6, with the released build, for "+platform); continue
            build=out[-1]["build"]
        builds.add(build)
        if not build: bad("Release candidate: build number missing for "+platform)
        newest={r["check_id"]:r for r in mine if r["build"]==build}
        for c in GR_CHECKS:
            r=newest.get(c)
            if not r: bad(f"Release candidate: missing check {c} for {platform} build {build}"); continue
            if r["status"]=="NOT_APPLICABLE" and c in GR_NA and names_locked(r["blocker"]) and not (c=="LANGUAGE_CHOICE" and len(languages())>1): continue
            if not passed(r) or not r["device_or_environment"]: bad(f"Release candidate: no passing evidence for {c} on {platform}")
            elif re.search(r"simulator|emulator",r["device_or_environment"],re.I): bad(f"Release candidate: {c} on {platform} needs a real phone")
    return builds

# Store work every game has: item -> (start by, done by). Keep the same list in release/STORE_PLAN.csv.
STORE_ITEMS={"ACCOUNTS":("handoff","content"),
 "NAME_AND_IDS":("handoff","content"),
 "MARKET":("handoff","content"),
 "SEARCH_RESEARCH":("handoff","content"),
 "STORE_ART_DIRECTION":("handoff","content"),
 "STORE_RECORDS":("content","release"),
 "TEST_CHANNELS":("content","release"),
 "WEBSITE":("content","release"),
 "PRODUCTS":("content","release"),
 "ICON":("content","release"),
 "STORE_TEXT":("content","release"),
 "SCREENSHOTS":("release","release"),
 "STORE_BANNER":("release","release"),
 "VIDEO":("release","release"),
 "SOCIAL_AND_PRESS":("release","release"),
 "DATA_FORMS":("release","release"),
 "RATING_FORMS":("release","release"),
 "REVIEW_NOTES":("release","release"),
 "STORE_MATCH_CHECK":("release","release"),
 "SUBMISSION":("live","live"),
 "PAGE_AFTER_RELEASE":("live","live")}
STORE_NA={"PRODUCTS","STORE_BANNER","VIDEO","SOCIAL_AND_PRESS"}
STORE_STATES={"NOT_STARTED","WORKING","WAITING_OWNER","BLOCKED","DONE","NOT_APPLICABLE"}
STORE_ORDER=["handoff","content","release","live"]
def store_rows(): return {r["item_id"]:r for r in rows("release/STORE_PLAN.csv")}
def check_store_plan(now):
    """Store work is on the plan from the first day: started and done on time, dates not moved."""
    late=lambda by: STORE_ORDER.index(by)<=STORE_ORDER.index(now)
    for id,(start,done) in STORE_ITEMS.items():
        r=store_rows().get(id)
        if not r: continue
        state=r["state"]
        if not r["who"]: bad("Store plan: nobody is named for "+id)
        if state=="NOT_APPLICABLE":
            if id not in STORE_NA or not names_locked(r["waiting_for"]): bad("Store plan: NOT_APPLICABLE is not allowed, or lacks the ID of a LOCKED decision: "+id)
            continue
        if state=="DONE":
            if not date(r["done_date"]) or date(r["done_date"])>TODAY or not evidence(r["evidence_path"]): bad("Store plan: DONE without a date and evidence: "+id)
            continue
        if state=="WAITING_OWNER" and not (r["waiting_for"] and date(r["asked_owner_date"])): bad("Store plan: say what the owner was asked, and when: "+id)
        if state=="BLOCKED" and not r["waiting_for"]: bad("Store plan: BLOCKED without a reason: "+id)
        if late(done): bad("Store plan: should be done by --stage "+done+": "+id+" ("+(state or "empty")+")")
        elif late(start) and state=="NOT_STARTED": bad("Store plan: should have started by --stage "+start+": "+id)
def store_line():
    count=lambda s: [i for i in STORE_ITEMS if store_rows().get(i,{}).get("state","NOT_STARTED")==s]
    line="Store work: "+", ".join(f"{len(count(s))} {s.lower().replace('_',' ')}" for s in ["DONE","WORKING","WAITING_OWNER","BLOCKED","NOT_STARTED","NOT_APPLICABLE"])
    return line+("; waiting for the owner: "+", ".join(count("WAITING_OWNER")) if count("WAITING_OWNER") else "")
for id,(start,done) in STORE_ITEMS.items():
    r=store_rows().get(id)
    if not r: bad("Store plan: row removed: "+id); continue
    if (r["start_by"],r["done_by"])!=(start,done): bad("Store plan: dates were moved: "+id)
    if r["state"] not in STORE_STATES: bad("Store plan: unknown state: "+id)

# ---------- stages ----------
if stage in STORE_ORDER: check_store_plan(stage)
if stage=="concept":
    check_profile(); check_questions(["R0"]); check_concept()
if stage in {"art","content","release"}: check_art()
if stage in {"ui","content","release"}: check_look()
if stage in {"handoff","content","release"}:
    check_concept(); check_scope(); check_research_base(); check_earning()
    check_questions({"handoff":["R0","R1"],"content":["R0","R1","R2"],"release":["R0","R1","R2","R3","R4"]}[stage])
    for path in required:
        if path.endswith(".md") and path.startswith("spec/" if stage!="release" else ("spec/","creative/","release/")): check_filled(path,stage=="release")
if stage=="content":
    check_slice(); check_site_brief()
    for r in cards:
        id=r["check_id"]
        if r["status"]=="NOT_APPLICABLE": continue
        if id in SCORED_SLICE: check_score(r)
        if id in SCORED_SLICE|{"CF1","FM3","FM5","AU3","VA5","UI1","UI5","UI6","UI7","MN1","MN2","MN3"}:
            if r["status"]!="PASS": bad("First slice: not passed: "+id)
            if not evidence(r["evidence_path"]): bad("First slice: no evidence file: "+id)
    check_sources(check_manifest("creative/AUDIO_CUE_MANIFEST.csv","Sound","cue_id"))
if stage=="release":
    check_slice(); check_listings(); check_website(); check_site_brief()
    for r in cards:
        id=r["check_id"]
        if r["status"]=="NOT_APPLICABLE": continue
        if r["status"]!="PASS": bad("Maturity not passed: "+id+" ("+(r["status"] or "empty")+")"); continue
        if not r["our_value"]: bad("Maturity row lacks a measured value: "+id)
        if not r["evidence_path"].startswith("qa/evidence/round-") or not evidence(r["evidence_path"]): bad("Maturity evidence must be captures or logs in qa/evidence/round-N: "+id)
        if id in SCORED_SLICE|{"DP7","MK5"}:
            if not rounds or r["round"]!=rounds[-1]["round"]: bad("Score is not from the latest round: "+id)
            check_score(r)
    if len(rounds)<3: bad("Fewer than three maturity rounds logged")
    builders={r["builder"].casefold() for r in cards if r["builder"]}
    for k in ("build","captures_path"):
        if len({r[k] for r in rounds})<len(rounds): bad("Two maturity rounds share the same "+k)
    when=[date(r["date"]) for r in rounds]
    if None in when or when!=sorted(when): bad("Round dates are missing or not in order")
    for r in rounds:
        if not all(r[k] for k in ["build","sources_read","independent_reviewer","worst_gaps","player_visible_change"]) or len([g for g in r["games_compared"].split(";") if g.strip()])<3 or not evidence(r["captures_path"]): bad("Round log incomplete: round "+r["round"])
        if builders=={r["independent_reviewer"].casefold()}: bad("Reviewer of round "+r["round"]+" also built the work")
        if not ids(r["question_ids"]) or any(q not in {x["question_id"] for x in questions} for q in ids(r["question_ids"])): bad("Round without a known research question: round "+r["round"])
    for r in rounds[-2:]:
        if r["new_critical"]!="0" or r["new_high"]!="0": bad("One of the last two rounds still found critical or high gaps: round "+(r["round"] or "?"))
    # store art: each kind is there for each store, or left out by a LOCKED decision (check_manifest checks its ID)
    art=rows("creative/ASSET_MANIFEST.csv")
    def need(category,platform="",least=1):
        got=[r for r in art if r["category"]==category and platform in r["platform_or_screen"].casefold()]
        if any(r["status"]=="NOT_APPLICABLE" for r in got): return
        files={r["output_path"] for r in got if r["output_path"]}
        if len(files)<least: bad(f"Store art missing: {category} {platform} ({len(files)} of {least})")
    for platform in platforms():
        need("icon",platform); need("screenshot",platform,4)
    if "android" in platforms(): need("feature_graphic","android")
    for category in ["logo","key_art","promo_video"]: need(category)
    if any(r["category"]=="promo_video" and r["status"]!="NOT_APPLICABLE" for r in art) and not rows("creative/STORYBOARD.csv"): bad("Promo video without a storyboard")
    yes=[r for r in latest("G5") if r["check_id"]=="STORE_ART_YES"]
    if not yes or not all(passed(r) and r["observed"] for r in yes): bad("No owner's yes to the store pictures and video (G5, STORE_ART_YES)")
    for r in check_manifest("creative/ASSET_MANIFEST.csv","Asset","asset_id"):
        if r["status"]!="PASS": bad("Asset not passed: "+r["asset_id"])
        f=inside(r["output_path"],".")
        if not f or not genuine(f): bad("Missing actual output, or not the kind of file its name says: "+r["asset_id"])
        if not r["license_or_provenance"] or not r["review_evidence"]: bad("Missing provenance/review: "+r["asset_id"])
    cues=check_manifest("creative/AUDIO_CUE_MANIFEST.csv","Sound","cue_id"); check_sources(cues)
    for r in cues:
        if r["status"]!="PASS" or not r["device_test_evidence"]: bad("Audio cue lacks verified proof: "+r["cue_id"])
        f=inside(r["runtime_asset_path"],".")
        if r["source_type"]!="live_play" and (not f or not genuine(f)): bad("Missing runtime sound file: "+r["cue_id"])
    nothing_sold=all(r["status"]=="NOT_APPLICABLE" for r in cards if r["check_id"] in {"MN1","MN2"})
    for gate in ["G0","G1","GA","GU","GS","G2","GM","G3","G4","G5"]:
        got=latest(gate)
        if gate=="G3" and nothing_sold and got and all(r["status"]=="NOT_APPLICABLE" and names_locked(r["blocker"]) for r in got): continue
        if gate=="G3":
            for c in (["BUY_ONCE","CANCEL_PENDING","RESTORE_REFUND"] if sells() else [])+(["AD_PAYS_ONCE","NO_AD","CONSENT"] if uses("adverts") else []):
                if c not in {r["check_id"] for r in got}: bad("Money gate G3: missing check "+c)
        if not got or not all(passed(r) for r in got): bad("Gate lacks passing evidence: "+gate)
    builds=check_candidate()
    if any(r["build"] not in builds for r in latest("G5")): bad("G5 names another build than the release candidate")
if stage in {"release","live"}:
    if (sells() or uses("adverts") or uses("paid_once")) and not any(r["area"]=="earning" for r in plan): bad("LIVE_PLAN has no measure of the area earning")
    if not plan: bad("LIVE_PLAN is empty")
    for r in plan:
        if not all(r[k] for k in ["measure_id","stage","measure","definition","go_value","stop_value","min_players","target_source"]): bad("LIVE_PLAN row incomplete: "+r["measure_id"])
        for k in ["go_value","stop_value","min_players","observed_value","players_counted"]:
            if r[k] and number(r[k]) is None: bad("Not a plain number in LIVE_PLAN: "+r["measure_id"]+" "+k+" \""+r[k]+"\"")
        if (number(r["min_players"]) or 1)<=0 or number(r["min_players"])==0: bad("LIVE_PLAN needs a least number of players above 0: "+r["measure_id"])
if stage=="live":
    check_questions(["R5"]); check_candidate(released=True)
    if not latest("G6") or not all(passed(r) for r in latest("G6")): bad("Gate lacks passing evidence: G6")
    measured={r["stage"] for r in plan if r["observed_value"]}
    if not measured: bad("Live: no measured results")
    for r in plan:
        id=r["measure_id"]
        if r["stage"] not in measured: continue
        if not r["observed_value"]: bad("Live: stage "+r["stage"]+" has no result for "+id); continue
        need,count=number(r["min_players"]),number(r["players_counted"])
        if r["decision"] not in {"GO","CHANGE","STOP","NOT_KNOWN_YET"}: bad("Live: no decision for "+id)
        if count is None: bad("Live: player count missing for "+id)
        elif need and count<need and r["decision"]!="NOT_KNOWN_YET": bad("Live: too few players to judge "+id)
        go,stop,seen=number(r["go_value"]),number(r["stop_value"]),number(r["observed_value"])
        if r["decision"]=="GO" and None not in (go,stop,seen) and (seen<go if go>=stop else seen>go): bad("Live: GO, but the go number was not reached: "+id)
        if not date(r["observed_date"]) or not evidence(r["evidence_path"]): bad("Live: no date or evidence for "+id)
print(f"Stage: {stage}; required files: {len(required)}; structural errors: {len(errors)}")
print(store_line())
for e in errors: print("- "+e)
print("Structure only. Verify cohort relevance, evidence, quality, real builds and approvals independently.")
sys.exit(bool(errors))
