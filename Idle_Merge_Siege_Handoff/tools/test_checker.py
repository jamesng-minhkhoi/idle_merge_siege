#!/usr/bin/env python3
"""Tests the checker itself. Fills copies of the template like finished games of different kinds, expects them to pass,
then breaks one thing at a time and expects the right complaint. Run after every change to the template."""
import csv, datetime, pathlib, re, shutil, subprocess, sys, tempfile
SRC = pathlib.Path(__file__).resolve().parents[1]
TODAY = datetime.date.today().isoformat()
LATER = (datetime.date.today() + datetime.timedelta(days=60)).isoformat()
SHOP = {"MN1", "MN2", "MN3", "MN4"}
CHOICE = {"DP1", "DP2", "DP3", "DP4", "DP5"}
# kind of game: rows it makes meaningless, modules, extra options
KINDS = {
    "action game, free with purchases and adverts": (set(), "adverts", {}),
    "calm paid word puzzle, offline, no failure": (SHOP | CHOICE | {"CF2", "CH1", "ST1", "RT3", "RT4", "RT5"}, "paid_once", dict(offline=True)),
    "idle game": ({"CF2", "CH1", "DP6", "MK4"}, "adverts", {}),
    "story game to finish once": (SHOP | {"CF2", "CF3", "DP3", "DP4", "RT1", "RT2", "RT3", "RT4", "RT5"}, "paid_once", {}),
    "racing game with adverts": ({"ST1", "DP3"}, "adverts", {}),
    "online card game, purchases only": ({"ST1", "MN2"}, "online", {}),
    "endless arcade game, adverts only": ({"MN1", "MN3", "MN4", "ST1", "CH1", "DP4", "RT2"}, "adverts", {}),
    "drawing toy for children, no goals, silent": (SHOP | CHOICE | {"FM4", "CF2", "CF3", "CH1", "DP6", "DP7", "ST1", "RT1", "RT2", "RT3", "RT4", "RT5", "MK4", "AU1", "AU2", "AU3"}, "children, user_content", dict(offline=True, silent=True)),
}
MODULES = dict(online="Online with other people", children="Children are likely players", user_content="Players make things others can see", paid_once="Costs money to download", adverts="Shows adverts")
VIDEO = b"\0\0\0\x18ftypmp42" + b"x" * 300_000
def head(p): return next(csv.reader(p.open(newline="")))
def put(root, name, rows):
    p = root / name; h = head(p)
    for r in rows: assert set(r) <= set(h), (name, set(r) - set(h))
    with p.open("w", newline="") as f:
        w = csv.DictWriter(f, h, restval=""); w.writeheader(); w.writerows(rows)
def get(root, name): return list(csv.DictReader((root / name).open(newline="")))
def fill_text(path):
    """Fill a form the way a person would: every TBD, every empty cell."""
    out = []
    for line in path.read_text().replace("Status: TEMPLATE", "Status: FILLED").split("\n"):
        if line.startswith("|") and not set(line) <= set("|-: "):
            line = "| " + " | ".join(c.strip() or "decided" for c in line.strip().strip("|").split("|")) + " |"
        out.append(line)
    path.write_text("\n".join(out).replace("TBD", "decided"))
def fill(root, skip=frozenset(), modules="adverts", offline=False, silent=False):
    for f in [*root.glob("spec/*.md"), *root.glob("creative/*.md"), *root.glob("release/*.md")]: fill_text(f)
    p = root / "spec/GAME_PROFILE.md"
    p.write_text(p.read_text().replace("**Platforms at launch:** decided", "**Platforms at launch:** iOS, Android").replace("**Launch languages:** decided", "**Launch languages:** en, pt-BR"))
    for name, question in MODULES.items(): p.write_text(p.read_text().replace(f"**{question}:** decided", f"**{question}:** " + ("yes" if name in modules else "no, not here")))
    for n in (1, 2, 3):
        d = root / f"qa/evidence/round-{n}"; d.mkdir(parents=True); (d / "a.txt").write_text("log")
    (root / "qa/evidence/slice.mp4").write_bytes(VIDEO); (root / "icon.png").write_bytes(b"\x89PNG....."); (root / "tap.wav").write_bytes(b"RIFF....WAVE")
    ev = "qa/evidence/round-3/a.txt"; days = lambda n: (datetime.date.today() - datetime.timedelta(days=n)).isoformat()
    put(root, "research/BENCHMARK.csv", [dict(evidence_id=f"E{i}", kind="game" if i < 20 else "official", title=f"Title {i}", studio="S", observed_date=TODAY, decision_family="design;market;monetization;ux", source_url="u", observation="o", limitation="l") for i in range(22)])
    dec = lambda id, family, value, why: dict(decision_id=id, decision_family=family, chosen_value=value, alternatives="b", evidence_ids="E1;E2", reasoning=why, acceptance_check="c", status="LOCKED")
    put(root, "research/DECISIONS.csv", [dec("D1", "design", "a", "r"), dec("D2", "design", "a", "r"), dec("D5", "monetization", "a", "r"), dec("D6", "ux", "a", "r"), dec("D3", "owner", "a", f"OWNER {TODAY}: yes please"), dec("D7", "owner", "LANGUAGES en, pt-BR", f"OWNER {TODAY}: these two only")] + ([dec("D4", "owner", "SILENT", f"OWNER {TODAY}: no sound")] if silent else []))
    q = lambda i: dict(question_id=f"Q{i}", loop=f"R{i}", type="judgement", decision_family="design", question="q", decision_at_stake="d", what_would_change_it="w", evidence_for="E1", evidence_against="E2" if i % 2 else "NONE_FOUND: searched ten games and two talks", sources_checked="6", last_changed_at_source="4", answer="a", confidence="HIGH", decision_id="D1", test_in_game="t", test_result="r", last_looked=TODAY, review_by=LATER, status="CONFIRMED")
    earn = dict(q(1), question_id="Q8", decision_family="monetization", decision_id="D5")
    aso = dict(q(4), question_id="Q7", decision_family="aso")
    fact = dict(question_id="Q9", loop="R4", type="fact", question="q", decision_at_stake="d", evidence_for="E20", answer="1024", decision_id="D1", last_looked=TODAY, review_by=LATER, status="ANSWERED")
    put(root, "research/QUESTIONS.csv", [q(i) for i in range(6)] + [fact, earn, aso])
    used = [m.strip() for m in modules.split(",")]
    cards = get(root, "qa/MATURITY_SCORECARD.csv") + [dict(check_id=x, area="Own", question="q", floor="f") for x in ("X1", "X2")]
    cards += [{k: r[k] for k in ("check_id", "area", "question", "floor")} for r in get(root, "qa/MODULE_ROWS.csv") if r["module"] in used]
    for r in cards:
        r.update(reference_value="1", reference_evidence_ids="E1", our_value="1", evidence_path=ev, builder="A", reviewer="B", reviewer_score="8.5", status="PASS", round="3")
        if r["check_id"] in skip: r.update(status="NOT_APPLICABLE", open_finding="D2: no meaning in this kind of game")
    put(root, "qa/MATURITY_SCORECARD.csv", cards)
    put(root, "qa/ROUND_LOG.csv", [dict(round=str(n), date=days(9 - n), build=str(n), captures_path=f"qa/evidence/round-{n}", games_compared="a;b;c", sources_read="s", question_ids="Q3", independent_reviewer="B", new_critical="0", new_high="0", worst_gaps="w", player_visible_change="p") for n in (1, 2, 3)])
    g = lambda gate, check, **k: dict(dict(gate_id=gate, check_id=check, build="10", device_or_environment="phone", observed_date=TODAY, observed="GO ok", evidence_path=ev, status="PASS"), **k)
    gates = [g("GC", c) for c in ("PROMISE", "CORE_TEST", "APPEAL", "OWNER_GO")]
    # honest history: the owner first said no, and build 9 failed; both rows stay
    gates += [g("GS", "OWNER_YES", observed="no, too plain", status="FAIL"), g("GS", "OWNER_YES", evidence_path="qa/evidence/slice.mp4")]
    gates += [g(x, "ALL") for x in ("G0", "G1", "G2", "G4", "G5", "GM")] + [g("G3", c) for c in ("BUY_ONCE", "CANCEL_PENDING", "RESTORE_REFUND", "AD_PAYS_ONCE", "NO_AD", "CONSENT")] + [g("G6", "ALL", platform=x) for x in ("iOS", "Android")]
    gates.append(g("G5", "STORE_ART_YES"))
    # honest history: the first stranger named two parts
    gates += [g("GU", "COLD_LOOK", status="FAIL"), g("GU", "COLD_LOOK"), g("GU", "SWAP_TEST")] + [g("GU", c, evidence_path="qa/evidence/look.png") for c in ("BUTTON_STATES", "OWNER_PICK")]
    (root / "qa/evidence/look.png").write_bytes(b"\x89PNG....."); (root / "qa/evidence/beside.png").write_bytes(b"\x89PNG.....")
    # honest history: the first finish was refused
    gates += [g("GA", "OWNER_FINISH", observed="too clean", status="FAIL"), g("GA", "COLD_LOOK"), g("GA", "APPROVED_PICTURE", evidence_path="qa/evidence/look.png")] + [g("GA", c, evidence_path="qa/evidence/beside.png") for c in ("SIDE_BY_SIDE", "SURFACE_ZOOM", "OWNER_FINISH")]
    put(root, "spec/MATERIALS.csv", [dict(material_id=f"M{i}", material=m, where_seen="w", own_mark=k, amount=a, light="matt", varies_how="tone and corners", sample_path="qa/evidence/beside.png", status="PASS") for i, (m, k, a) in enumerate((("stone", "broad chisel planes, pits in groups", "rough"), ("cloth", "large folds, weave in the light", "few"), ("sky", "none: air stays calm", "smooth")))])
    put(root, "spec/UI_MOMENTS.csv", [dict(moment_id=f"U{i}", kind=k, screen="s", player_must_know="k", player_must_feel="f", container_thing="drawer of the counter", own_detail=f"holds thing {i}", picture="the thing", main_action="Keep", danger_action="Delete" if i == 4 else "none", removed="double outline", made_by="drawn", reference_ids="E1;E2", drawing_path="qa/evidence/look.png", status="PASS") for i, k in enumerate(("hud", "screen", "popup", "popup", "popup"))])
    put(root, "spec/FIRST_STEPS.csv", [dict(step_id=f"F{i}", unit="1", player_does="drags the piece", new_here="dragging" if i == 1 else "nothing", shown_without_words="a hand drags the real piece", forgives="lands from twice the distance", stuck_when="8 s without progress or 3 misses", help_grows="hand, then an offer", way_on="the piece is placed for the player, free", event_name=f"first_{i}" if not offline else "none: no measures", reference_ids="E1") for i in (1, 2, 3)])
    for platform in ("iOS", "Android"):
        gates.append(g("GR", "OFFLINE_START", platform=platform, build="9", status="FAIL"))
        for c in ("CHANGES_SINCE_ROUND", "CLEAN_INSTALL", "OFFLINE_START", "SLOW_SERVICES", "UPDATE_KEEPS", "INTERRUPT", "BUY_AND_RESTORE", "ADS_SAFE", "ALL_LANGUAGES", "LANGUAGE_CHOICE", "LOOK_MATCH", "STORE_MATCH", "MEASURES_ARRIVE", "WAY_BACK"):
            na = (c in ("BUY_AND_RESTORE", "ADS_SAFE") and "MN2" in skip) or (offline and c in ("SLOW_SERVICES", "MEASURES_ARRIVE"))
            gates.append(g("GR", c, platform=platform, status="NOT_APPLICABLE", blocker="D2") if na else g("GR", c, platform=platform))
    if {"MN1", "MN2"} <= skip: gates = [dict(r, status="NOT_APPLICABLE", blocker="D2 nothing sold") if r["gate_id"] == "G3" else r for r in gates]
    put(root, "qa/GATE_REPORT.csv", gates)
    offer = lambda k: dict(offer_id=k, kind=k, name="n", what_player_gets="g", why_they_want_it="w", first_seen_when="f", price_or_reward="p", limit="l", free_way="none: a look only", reference_ids="E1;E2", decision_id="D5", store_ids="id", status="PASS")
    put(root, "spec/OFFERS.csv", [offer(k) for k, on in (("purchase", "MN1" not in skip), ("advert", "adverts" in modules)) if on])
    (root / "text.txt").write_text("You swap, race or draw.")
    plan = get(root, "release/STORE_PLAN.csv")
    for r in plan: r.update(who="A", state="DONE", done_date=TODAY, evidence_path=ev)
    put(root, "release/STORE_PLAN.csv", plan)
    p.write_text(p.read_text().replace("**Players have accounts:** decided", "**Players have accounts:** " + ("no" if offline else "yes, to keep progress")))
    site = ["home", "privacy", "support"] + (["terms"] if not offline or "MN1" not in skip else []) + ([] if offline else ["delete"]) + (["app-ads"] if "adverts" in modules else [])
    put(root, "release/WEBSITE_PAGES.csv", [dict(page=x, address="https://quiet-rivers.pages.dev/" + ("app-ads.txt" if x == "app-ads" else x), languages="en;pt-BR", used_in_stores_and_game="both", checked_date=TODAY, evidence_path=ev, owner_approved_date=TODAY, status="PASS") for x in site])
    brief = get(root, "release/SITE_BRIEF.csv")
    for r in brief: r.update(answer={"STUDIED": " ".join(f"https://game{i}.example/" for i in range(5)), "SCORE": "8.5, the river is the page"}.get(r["item_id"], "answer " + r["item_id"]), answered_by="B" if r["needed_from"] == "release" else "A", answered_date=TODAY, evidence_path=ev)
    put(root, "release/SITE_BRIEF.csv", brief)
    places = [(s, l) for s in ("ios", "android") for l in ("en", "pt-BR")]
    put(root, "release/KEYWORDS.csv", [dict(store=s, language=l, phrase=f"phrase {i}", why_players_type_it="w", games_seen="a;b", searched_date=TODAY) for s, l in places for i in range(5)])
    put(root, "release/LISTINGS.csv", [dict(store=s, language=l, store_locale=l, app_name="Quiet Rivers", subtitle_or_short="Calm little journeys", search_words="relax,boat,water" if s == "ios" else "", description_path="text.txt", pictures_in_language="yes", written_by="A", checked_by="B", checked_date=TODAY, status="PASS") for s, l in places])
    put(root, "release/LIVE_PLAN.csv", [dict(area="earning" if m == "L1" else "discovery", measure_id=m, stage="A", measure="m", definition="d", go_value="40", stop_value="20", min_players="300", target_source="Q1", observed_date=TODAY, observed_value="45", players_counted="400", decision="GO", evidence_path=ev) for m in ("L1", "L2")])
    art = [(c, p, 0, "icon.png") for c, p in (("icon", "ios"), ("icon", "android"), ("feature_graphic", "android"), ("logo", "all"), ("key_art", "all"))]
    art += [("screenshot", p, i, f"shot{i}.png") for p in ("ios", "android") for i in range(4)] + [("promo_video", "youtube", 0, "qa/evidence/slice.mp4")]
    for i in range(4): (root / f"shot{i}.png").write_bytes(b"\x89PNG.....")
    put(root, "creative/ASSET_MANIFEST.csv", [dict(asset_id=f"{c}-{p}-{i}", category=c, platform_or_screen=p, license_or_provenance="own", output_path=f, review_evidence="r", status="PASS") for c, p, i, f in art])
    put(root, "creative/STORYBOARD.csv", [dict(video_id="v", scene_id="1", status="PASS")])
    put(root, "creative/AUDIO_CUE_MANIFEST.csv", [] if silent else [dict(cue_id="c", source_type="recorded", source_url="https://example.org", license_or_provenance="CC0", runtime_asset_path="tap.wav", device_test_evidence="d", status="PASS")])
def run(root, stage):
    r = subprocess.run([sys.executable, str(root / "tools/check_handoff.py"), "--stage", stage], capture_output=True, text=True)
    return r.returncode, r.stdout + r.stderr
def change(name, pick, **new):
    def do(root):
        rows = get(root, name); hit = [r for r in rows if all(r[k] == v for k, v in pick.items())]
        assert hit, (name, pick)
        for r in hit: r.update(new)
        put(root, name, rows)
    return do
def drop(name, pick):
    return lambda root: put(root, name, [r for r in get(root, name) if not all(r[k] == v for k, v in pick.items())])
def blank_forms(root):
    for f in root.glob("spec/*.md"): f.write_text((SRC / "spec" / f.name).read_text().replace("TBD", "").replace("Status: TEMPLATE", ""))
def text(name, old, new):
    def do(root):
        p = root / name; s = p.read_text(); assert old in s, (name, old); p.write_text(s.replace(old, new))
    return do
def both(*steps):
    def do(root):
        for step in steps: step(root)
    return do
def cut_questions(root):
    for f in root.glob("spec/*.md"):
        keep = [a for a, b in zip((root / "spec" / f.name).read_text().split("\n"), (SRC / "spec" / f.name).read_text().split("\n")) if "TBD" not in b or "Platforms at" in b or re.search("yes|no, not here", a)]
        f.write_text("\n".join(keep))
def next_update(root): put(root, "qa/GATE_REPORT.csv", get(root, "qa/GATE_REPORT.csv") + [dict(gate_id="GR", check_id="CLEAN_INSTALL", platform="iOS", build="11", status="FAIL")])
def old_question(**new): return change("research/QUESTIONS.csv", dict(question_id="Q9"), last_looked="2020-01-01", review_by="2020-01-20", **new)
never_released = lambda root: put(root, "qa/GATE_REPORT.csv", [])
M = "spec/MATERIALS.csv"; FS = "spec/FIRST_STEPS.csv"; SP = "release/STORE_PLAN.csv"; U = "spec/UI_MOMENTS.csv"; P = "release/LISTINGS.csv"; W = "release/WEBSITE_PAGES.csv"; SB = "release/SITE_BRIEF.csv"
Q, C, G, L = "research/QUESTIONS.csv", "qa/MATURITY_SCORECARD.csv", "qa/GATE_REPORT.csv", "release/LIVE_PLAN.csv"
BREAKS = [  # stage, what is wrong, how, expected complaint
    ("content", "first steps not planned", lambda root: put(root, FS, []), "FIRST_STEPS needs every step"),
    ("content", "stuck player is only told to try again", change(FS, dict(step_id="F2"), way_on="Try again"), "without a way on for a stuck player: F2"),
    ("content", "no way on and no decision", change(FS, dict(step_id="F2"), way_on="none: it is a hard game"), "without a way on for a stuck player: F2"),
    ("content", "stuck player has to watch an advert", change(FS, dict(step_id="F2"), way_on="watch an advert and skip"), "must cost nothing: F2"),
    ("content", "first step explained in words only", change(FS, dict(step_id="F1"), shown_without_words="text on a card"), "only in words: F1"),
    ("content", "steps cannot be told apart in the measures", change(FS, dict(step_id="F2"), event_name="first_1"), "share the same event_name"),
    ("content", "newcomers never played it", change(C, dict(check_id="FM5"), status="OPEN"), "First slice: not passed: FM5"),
    ("content", "row about newcomers removed", drop(C, dict(check_id="FM5")), "Maturity row removed: FM5"),
    ("concept", "profile not filled", lambda r: (r / "spec/GAME_PROFILE.md").write_text("TBD"), "Unfilled template spec/GAME_PROFILE.md"),
    ("concept", "nobody tried the core action", drop(G, dict(check_id="CORE_TEST")), "missing check CORE_TEST"),
    ("concept", "test said stop", change(G, dict(check_id="APPEAL"), observed="STOP weak"), "APPEAL is not GO"),
    ("concept", "no idea questions", drop(Q, dict(loop="R0")), "loop R0"),
    ("handoff", "no search for the opposite", change(Q, dict(question_id="Q1"), evidence_against=""), "No search for the opposite: Q1"),
    ("handoff", "same evidence on both sides", change(Q, dict(question_id="Q1"), evidence_against="E1"), "Same evidence for and against"),
    ("handoff", "look-again date far away", change(Q, dict(question_id="Q1"), review_by="2099-01-01"), "within 180 days"),
    ("handoff", "refuted answer ignored", change(Q, dict(question_id="Q1"), status="REFUTED"), "nothing changed because of it"),
    ("handoff", "fact without an official source", change(Q, dict(question_id="Q9"), evidence_for="E1"), "official source"),
    ("handoff", "empty excuse", change(Q, dict(question_id="Q1"), evidence_against="NONE_FOUND: no"), "Say where you looked"),
    ("handoff", "stopped too early", change(Q, dict(question_id="Q1"), last_changed_at_source="6"), "Stopped looking too early"),
    ("handoff", "impossible source count", change(Q, dict(question_id="Q1"), last_changed_at_source="0"), "Source counts missing or impossible"),
    ("handoff", "answer out of date", change(Q, dict(question_id="Q1"), review_by="2020-01-01", last_looked="2019-12-01"), "out of date"),
    ("handoff", "question open", change(Q, dict(question_id="Q1"), status="OPEN"), "still open: Q1"),
    ("handoff", "question changes nothing", change(Q, dict(question_id="Q1"), decision_id=""), "without a decision: Q1"),
    ("handoff", "no rows for this kind of game", drop(C, dict(check_id="X1")), "Fewer than two scorecard rows"),
    ("handoff", "row skipped without a decision", change(C, dict(check_id="ST1"), status="NOT_APPLICABLE", open_finding="too hard"), "LOCKED decision: ST1"),
    ("handoff", "core row skipped", change(C, dict(check_id="CF1"), status="NOT_APPLICABLE", open_finding="D2"), "can never be NOT_APPLICABLE: CF1"),
    ("handoff", "row deleted", drop(C, dict(check_id="MN4")), "Maturity row removed: MN4"),
    ("handoff", "adverts not admitted", text("spec/GAME_PROFILE.md", "**Shows adverts:** yes", "**Shows adverts:** no"), "do not agree"),
    ("handoff", "questions deleted", cut_questions, "Question removed from spec/GAME_DESIGN.md"),
    ("handoff", "feel table shortened", cut_questions, "at least 10 rows"),
    ("handoff", "design called a platform decision", change("research/DECISIONS.csv", dict(decision_id="D1"), decision_family="platform"), "needs an official source"),
    ("concept", "unknown platform", text("spec/GAME_PROFILE.md", "iOS, Android", "phones"), "Platforms at launch must be"),
    ("content", "silence without the owner", both(change("research/DECISIONS.csv", dict(decision_id="D2"), decision_family="technical", evidence_ids="E20", chosen_value="SILENT"), change(C, dict(check_id="AU2"), status="NOT_APPLICABLE", open_finding="D2")), "can never be NOT_APPLICABLE: AU2"),
    ("handoff", "forms emptied instead of filled", blank_forms, "Nothing written after"),
    ("handoff", "empty table cells", blank_forms, "Empty cells in spec/GAME_DESIGN.md"),
    ("handoff", "rules counted as games", change("research/BENCHMARK.csv", dict(evidence_id="E3"), kind="official"), "Fewer than 20 distinct benchmark games"),
    ("handoff", "design called an owner decision", change("research/DECISIONS.csv", dict(decision_id="D1"), decision_family="owner"), "owner's words"),
    ("handoff", "nothing decided", change("research/DECISIONS.csv", {}, status="HYPOTHESIS"), "No design decision is LOCKED"),
    ("handoff", "module rows left out", text("spec/GAME_PROFILE.md", "**Online with other people:** no", "**Online with other people:** yes"), "lacks module row ONL1"),
    ("handoff", "too few games studied", change("research/DECISIONS.csv", dict(decision_id="D1"), decision_family="audio"), "Fewer than five games"),
    ("content", "score below 8", change(C, dict(check_id="VA1"), reviewer_score="7.9"), "to 10): VA1"),
    ("content", "builder scored own work", change(C, dict(check_id="VA1"), reviewer="A"), "not the builder: VA1"),
    ("content", "score of 99", change(C, dict(check_id="VA1"), reviewer_score="99"), "below 8 (or not from 0 to 10): VA1"),
    ("content", "core action is dull", change(C, dict(check_id="CF1"), status="FAIL"), "not passed: CF1"),
    ("content", "owner said no last", change(G, dict(gate_id="GS"), status="FAIL"), "owner's yes needs"),
    ("content", "text file as the video", lambda root: (root / "qa/evidence/slice.mp4").write_text("x"), "video file the owner saw"),
    ("content", "all sound waved away", change("creative/AUDIO_CUE_MANIFEST.csv", {}, status="NOT_APPLICABLE"), "NOT_APPLICABLE without the ID"),
    ("content", "no owner yes", drop(G, dict(gate_id="GS")), "no OWNER_YES"),
    ("content", "sound made by script", change("creative/AUDIO_CUE_MANIFEST.csv", {}, source_type="synthesized"), "not a real recording"),
    ("ui", "interface never planned", lambda root: put(root, "spec/UI_MOMENTS.csv", []), "UI_MOMENTS has no popup"),
    ("art", "materials not planned", lambda root: put(root, M, []), "MATERIALS needs every material"),
    ("art", "one texture for two materials", change(M, dict(material_id="M1"), own_mark="Broad chisel planes, pits in groups"), "share the same mark: M0, M1"),
    ("art", "just add texture", change(M, dict(material_id="M0"), own_mark="Subtle painted texture"), "fits any material, say what only this one has: M0"),
    ("art", "everything equally clean", change(M, {}, own_mark="none: kept calm", amount="smooth"), "same amount of texture"),
    ("art", "smooth without a reason", change(M, dict(material_id="M2"), own_mark="none"), "no reason why: M2"),
    ("art", "material nobody enlarged", change(M, dict(material_id="M0"), sample_path=""), "No enlarged picture of this material: M0"),
    ("art", "no approved picture", drop(G, dict(gate_id="GA", check_id="APPROVED_PICTURE")), "missing check APPROVED_PICTURE"),
    ("art", "game never put beside the picture", drop(G, dict(check_id="SIDE_BY_SIDE")), "missing check SIDE_BY_SIDE"),
    ("art", "picture compared with itself", change(G, dict(check_id="SIDE_BY_SIDE"), evidence_path="qa/evidence/look.png"), "compared with itself"),
    ("art", "differences not written down", change(G, dict(check_id="SIDE_BY_SIDE"), observed=""), "must list the differences"),
    ("art", "owner refused the finish", change(G, dict(check_id="OWNER_FINISH"), status="FAIL"), "no passing evidence for OWNER_FINISH"),
    ("art", "surface described, not shown", change(G, dict(check_id="SURFACE_ZOOM"), evidence_path="qa/evidence/round-3/a.txt"), "the picture itself: SURFACE_ZOOM"),
    ("art", "maker decided on one finish", both(change("research/DECISIONS.csv", dict(decision_id="D2"), chosen_value="ART_FINISH one flat finish"), lambda root: put(root, M, [])), "MATERIALS needs every material"),
    ("art", "owner's finish does not excuse the comparison", both(change("research/DECISIONS.csv", dict(decision_id="D3"), chosen_value="ART_FINISH one flat finish"), drop(G, dict(check_id="SIDE_BY_SIDE"))), "missing check SIDE_BY_SIDE"),
    ("content", "set made before the art passed", drop(G, dict(gate_id="GA")), "missing check OWNER_FINISH"),
    ("content", "match row still open", change(C, dict(check_id="VA5"), status="OPEN"), "First slice: not passed: VA5"),
    ("release", "final build not put beside the picture", drop(G, dict(check_id="LOOK_MATCH")), "missing check LOOK_MATCH"),
    ("ui", "popup is just a box", change(U, dict(moment_id="U2"), container_thing="Rounded parchment panel"), "not a thing from this game's world: U2"),
    ("ui", "same popup with other text", change(U, dict(kind="popup"), own_detail="title and buttons"), "differ in nothing but text: U2, U3, U4"),
    ("ui", "delete is the loudest button", change(U, dict(moment_id="U4"), main_action="Delete"), "also the loudest one: U4"),
    ("ui", "parts from a picture generator", change(U, dict(moment_id="U0"), made_by="generated"), "never generated: U0"),
    ("ui", "no similar games", change(U, dict(moment_id="U1"), reference_ids="E1"), "at least two games that solve it: U1"),
    ("ui", "reward without a picture", change(U, dict(moment_id="U3"), picture="none"), "no reason why: U3"),
    ("ui", "none with an empty reason", change(U, dict(moment_id="U3"), picture="none: tbd"), "no reason why: U3"),
    ("ui", "described, never drawn", change(U, dict(moment_id="U3"), drawing_path=""), "No drawing of this moment: U3"),
    ("ui", "look only assumed", change("research/DECISIONS.csv", dict(decision_id="D6"), status="HYPOTHESIS"), "family ux"),
    ("ui", "a stranger still names parts", change(G, dict(gate_id="GU", check_id="COLD_LOOK"), status="FAIL"), "no passing evidence for COLD_LOOK"),
    ("ui", "owner never picked", drop(G, dict(check_id="OWNER_PICK")), "missing check OWNER_PICK"),
    ("ui", "owner saw a description", change(G, dict(check_id="OWNER_PICK"), evidence_path="qa/evidence/round-3/a.txt"), "the picture itself: OWNER_PICK"),
    ("content", "slice built before the look passed", drop(G, dict(gate_id="GU")), "missing check COLD_LOOK"),
    ("release", "answer never tested", change(Q, dict(question_id="Q1"), status="TESTING"), "named: Q1"),
    ("release", "offline start not tried", drop(G, dict(check_id="OFFLINE_START")), "missing check OFFLINE_START"),
    ("release", "language cannot be changed in the game", drop(G, dict(check_id="LANGUAGE_CHOICE")), "missing check LANGUAGE_CHOICE"),
    ("release", "language choice excused with two languages", change(G, dict(check_id="LANGUAGE_CHOICE"), status="NOT_APPLICABLE", blocker="D2"), "no passing evidence for LANGUAGE_CHOICE"),
    ("release", "offline start excused", change(G, dict(check_id="OFFLINE_START"), status="NOT_APPLICABLE", blocker="D2"), "no passing evidence for OFFLINE_START"),
    ("release", "checks on different builds", change(G, dict(check_id="INTERRUPT"), build="8"), "missing check INTERRUPT"),
    ("release", "one platform not tried", drop(G, dict(platform="Android")), "no checks for android"),
    ("release", "tested on a simulator", change(G, dict(check_id="INTERRUPT"), device_or_environment="iOS Simulator"), "needs a real phone"),
    ("release", "whole project as evidence", change(G, dict(gate_id="G4"), evidence_path="."), "passing evidence: G4"),
    ("release", "store art waved away", change("creative/ASSET_MANIFEST.csv", {}, status="NOT_APPLICABLE", review_evidence="later"), "Asset set to NOT_APPLICABLE without"),
    ("release", "no store pictures for one store", drop("creative/ASSET_MANIFEST.csv", dict(category="screenshot", platform_or_screen="android")), "Store art missing: screenshot android"),
    ("release", "one picture used four times", change("creative/ASSET_MANIFEST.csv", dict(category="screenshot"), output_path="icon.png"), "screenshot ios (1 of 4)"),
    ("release", "no promo video", drop("creative/ASSET_MANIFEST.csv", dict(category="promo_video")), "Store art missing: promo_video"),
    ("release", "video without a storyboard", lambda root: put(root, "creative/STORYBOARD.csv", []), "without a storyboard"),
    ("release", "owner never saw the store art", drop(G, dict(check_id="STORE_ART_YES")), "STORE_ART_YES"),
    ("release", "text file as a picture", lambda root: (root / "icon.png").write_text("x"), "not the kind of file"),
    ("release", "same build in every round", change("qa/ROUND_LOG.csv", {}, build="1"), "share the same build"),
    ("release", "builder reviewed the round", change("qa/ROUND_LOG.csv", {}, independent_reviewer="A"), "also built the work"),
    ("release", "guess with no plan to test it", change("research/DECISIONS.csv", dict(decision_id="D2"), status="HYPOTHESIS"), "Still a guess at release"),
    ("release", "test postponed to nowhere", change(Q, dict(question_id="Q1"), status="TESTING", test_in_game="LIVE: later"), "never tested in the game"),
    ("release", "another build submitted", change(G, dict(gate_id="G5"), build="11"), "another build"),
    ("handoff", "earning never researched", drop(Q, dict(question_id="Q8")), "No research question of the family monetization"),
    ("handoff", "earning never decided", drop("research/DECISIONS.csv", dict(decision_id="D5")), "No LOCKED decision of the family monetization"),
    ("handoff", "nothing listed for sale", drop("spec/OFFERS.csv", dict(kind="purchase")), "OFFERS has no purchase"),
    ("handoff", "offer nobody can explain", change("spec/OFFERS.csv", dict(kind="purchase"), why_they_want_it=""), "Offer incomplete: purchase"),
    ("handoff", "advert without similar games", change("spec/OFFERS.csv", dict(kind="advert"), reference_ids="E1"), "at least two games"),
    ("release", "refund never tried", drop(G, dict(check_id="RESTORE_REFUND")), "missing check RESTORE_REFUND"),
    ("release", "no earning measure", change(L, {}, area="return"), "area earning"),
    ("handoff", "languages left out without asking", drop("research/DECISIONS.csv", dict(decision_id="D7")), "Launch languages left out without a LOCKED owner decision"),
    ("handoff", "languages left out by a mere idea", change("research/DECISIONS.csv", dict(decision_id="D7"), status="HYPOTHESIS"), "Launch languages left out without a LOCKED owner decision"),
    ("release", "one language without a page", drop(P, dict(store="android", language="pt-BR")), "No store page text for android pt-br"),
    ("release", "nobody searched in one language", drop("release/KEYWORDS.csv", dict(language="pt-BR")), "five searched phrases for ios pt-br (0)"),
    ("release", "name too long", change(P, dict(store="ios"), app_name="Q" * 31), "name has 31 of 30"),
    ("release", "search word already in the name", change(P, dict(store="ios"), search_words="relax,rivers"), "Search words repeated for ios en: rivers"),
    ("release", "writer checked own text", change(P, {}, checked_by="A"), "not read by a second person"),
    ("release", "search never researched", drop(Q, dict(question_id="Q7")), "family aso"),
    ("release", "no page that presents the game", drop(W, dict(page="home")), "Website lacks the page home"),
    ("content", "website without its own idea", change(SB, dict(item_id="ONLY_OURS"), answer=""), "Website brief not answered: ONLY_OURS"),
    ("content", "website brief thrown away", lambda root: put(root, SB, []), "Website brief not answered: PICK"),
    ("content", "one page studied five times", change(SB, dict(item_id="STUDIED"), answer="https://a.example https://a.example/ https://A.example, https://a.example; https://a.example."), "fewer than five pages"),
    ("content", "one idea written twice", change(SB, dict(item_id="IDEA_2"), answer="answer IDEA_1"), "the two ideas are the same"),
    ("release", "placeholder home page", change(SB, dict(item_id="SCORE"), answer="3, a heading and links"), "needs a score of 8"),
    ("release", "home page scored by its maker", change(SB, dict(item_id="SCORE"), answered_by="A"), "scored by its own maker"),
    ("release", "nobody new saw the home page", change(SB, dict(item_id="FIVE_SECONDS"), evidence_path=""), "Website brief lacks evidence: FIVE_SECONDS"),
    ("release", "accounts without a deletion page", drop(W, dict(page="delete")), "Website lacks the page delete"),
    ("release", "privacy page only on this computer", change(W, dict(page="privacy"), address="http://localhost/privacy"), "no public https address: privacy"),
    ("release", "advert file in a sub-folder", change(W, dict(page="app-ads"), address="https://quiet-rivers.pages.dev/x/app-ads.txt"), "top of the site"),
    ("release", "owner never saw the legal text", change(W, dict(page="privacy"), owner_approved_date=""), "not approved by the owner: privacy"),
    ("release", "money gate skipped with a shop", change(G, dict(gate_id="G3"), status="NOT_APPLICABLE", blocker="later"), "passing evidence: G3"),
    ("release", "round without research", change("qa/ROUND_LOG.csv", dict(round="2"), question_ids=""), "without a known research question: round 2"),
    ("release", "no go and stop numbers", change(L, {}, stop_value=""), "LIVE_PLAN row incomplete"),
    ("release", "gap found in last round", change("qa/ROUND_LOG.csv", dict(round="3"), new_high="1"), "still found critical or high"),
    ("template", "store work deleted from the plan", drop(SP, dict(item_id="SCREENSHOTS")), "row removed: SCREENSHOTS"),
    ("template", "store date moved to later", change(SP, dict(item_id="ACCOUNTS"), done_by="live"), "dates were moved: ACCOUNTS"),
    ("template", "vague state", change(SP, dict(item_id="VIDEO"), state="nearly"), "unknown state: VIDEO"),
    ("handoff", "store work forgotten at the start", change(SP, dict(item_id="SEARCH_RESEARCH"), state="NOT_STARTED"), "started by --stage handoff: SEARCH_RESEARCH"),
    ("handoff", "nobody does the video", change(SP, dict(item_id="VIDEO"), who=""), "nobody is named for VIDEO"),
    ("handoff", "owner blamed but never asked", change(SP, dict(item_id="ACCOUNTS"), state="WAITING_OWNER"), "what the owner was asked"),
    ("content", "blocked without a reason", change(SP, dict(item_id="WEBSITE"), state="BLOCKED"), "BLOCKED without a reason: WEBSITE"),
    ("content", "accounts still open", change(SP, dict(item_id="ACCOUNTS"), state="WAITING_OWNER", waiting_for="sign in", asked_owner_date=TODAY), "done by --stage content: ACCOUNTS"),
    ("release", "store pictures only a draft", change(SP, dict(item_id="SCREENSHOTS"), state="WORKING"), "done by --stage release: SCREENSHOTS"),
    ("release", "done without proof", change(SP, dict(item_id="DATA_FORMS"), evidence_path=""), "without a date and evidence: DATA_FORMS"),
    ("release", "done on a day to come", change(SP, dict(item_id="DATA_FORMS"), done_date=LATER), "without a date and evidence: DATA_FORMS"),
    ("release", "pictures called not needed", change(SP, dict(item_id="SCREENSHOTS"), state="NOT_APPLICABLE", waiting_for="D2"), "NOT_APPLICABLE is not allowed"),
    ("live", "never sent", change(SP, dict(item_id="SUBMISSION"), state="WORKING"), "done by --stage live: SUBMISSION"),
    ("live", "game was never released", never_released, "Gate lacks passing evidence: G6"),
    ("live", "go against percentages", change(L, dict(measure_id="L1"), observed_value="3%", go_value="40%", stop_value="20%"), "go number was not reached: L1"),
    ("live", "words instead of numbers", change(L, dict(measure_id="L1"), observed_value="good"), "Not a plain number"),
    ("live", "go against the numbers", change(L, dict(measure_id="L1"), observed_value="10"), "go number was not reached: L1"),
    ("live", "bad result left out", change(L, dict(measure_id="L2"), observed_value=""), "has no result for L2"),
    ("live", "too few players", change(L, {}, players_counted="20"), "too few players"),
    ("live", "no decision", change(L, {}, decision=""), "no decision for L1"),
]
T = "spec/TECH_ARCHITECTURE.md"; ARCH = "Architecture diagram, version matrix, API/schema, config paths and acceptance tests: decided"
HONEST = [  # stage, what a careful person might do, how: must pass
    ("release", "owner asked for one flat finish", both(change("research/DECISIONS.csv", dict(decision_id="D3"), chosen_value="ART_FINISH one flat finish everywhere"), lambda root: put(root, M, []), drop(G, dict(check_id="SURFACE_ZOOM")))),
    ("art", "mark that uses a common word in a full answer", change(M, dict(material_id="M1"), own_mark="loose weave, visible only in the light")),
    ("release", "flat game without a world", change("spec/UI_MOMENTS.csv", {}, container_thing="TYPE_ONLY: large numerals, wide margins and one colour", made_by="type")),
    ("release", "none that starts with a short word", change("spec/UI_MOMENTS.csv", dict(moment_id="U3"), picture="none: a plain list is faster to read")),
    ("release", "popup that needs no picture", change("spec/UI_MOMENTS.csv", dict(moment_id="U3"), picture="none: settings are read, not looked at")),
    ("release", "a real sheet of paper", change("spec/UI_MOMENTS.csv", dict(moment_id="U2"), container_thing="sheet of order paper under a clip")),
    ("release", "reviewer also made one picture they did not score", change("qa/MATURITY_SCORECARD.csv", dict(check_id="VA1"), builder="B", reviewer="C")),
    ("release", "own rows have no value in other games", change("qa/MATURITY_SCORECARD.csv", dict(check_id="X1"), reference_value="PROCESS", reference_evidence_ids="")),
    ("release", "answer as a diagram", text(T, ARCH, ARCH[:-7] + "\n```mermaid\ngraph LR\n  a --> b\n```")),
    ("release", "answer as a paragraph below", text(T, ARCH, ARCH[:-7] + "\n\nThe game talks to one server.")),
    ("release", "answer under a sub-heading", text(T, ARCH, ARCH[:-7] + "\n### Tests\nTen of them.")),
    ("release", "own table with blank cells, own list with stars", text(T, ARCH, ARCH + "\n\n| Screen | Offline | Loading |\n|---|---|---|\n| Home | yes | |\n\nLanguages:\n* one\n* two")),
    ("release", "short none with a capital", text("spec/GAME_FEEL.md", "| Setback: small, nearly lost, lost | decided | decided | decided | decided | decided | decided | decided |", "| Setback: small, nearly lost, lost | None: calm | | | | | | |")),
    ("release", "platforms in other words", text("spec/GAME_PROFILE.md", "iOS, Android", "`iOS` and `Android`.")),
    ("release", "owner decision without evidence rows", change("research/DECISIONS.csv", dict(decision_id="D3"), evidence_ids="")),
    ("release", "no promo video, by decision", change("creative/ASSET_MANIFEST.csv", dict(category="promo_video"), status="NOT_APPLICABLE", output_path="", review_evidence="D2")),
    ("handoff", "store pictures wait for the final look", change("release/STORE_PLAN.csv", dict(done_by="release"), state="NOT_STARTED", done_date="", evidence_path="")),
    ("handoff", "owner asked for the accounts", change("release/STORE_PLAN.csv", dict(item_id="ACCOUNTS"), state="WAITING_OWNER", waiting_for="sign in", asked_owner_date=TODAY, done_date="", evidence_path="")),
    ("release", "ready but not sent yet", change("release/STORE_PLAN.csv", dict(done_by="live"), state="NOT_STARTED", done_date="", evidence_path="")),
    ("content", "a game that is hard on purpose", both(change("research/DECISIONS.csv", dict(decision_id="D2"), chosen_value="HARD_START: losing teaches"), change(FS, dict(step_id="F2"), way_on="none: D2, back in at once after a loss"))),
    ("release", "video left out by decision", change("release/STORE_PLAN.csv", dict(item_id="VIDEO"), state="NOT_APPLICABLE", waiting_for="D2")),
    ("release", "question retired", old_question(status="RETIRED", what_changed="pictures are uploaded")),
    ("release", "live test in words", change("research/QUESTIONS.csv", dict(question_id="Q1"), status="TESTING", test_in_game="LIVE: L1 on day 7")),
    ("live", "settled store fact is old after release", old_question()),
    ("live", "next update is being tested", next_update),
    ("live", "percent and thousands", change("release/LIVE_PLAN.csv", {}, go_value="40%", stop_value="20%", observed_value="41.5%", min_players="1,000", players_counted="1,200")),
]
def main():
    bad = 0
    with tempfile.TemporaryDirectory() as tmp:
        def fresh(name, *how, **options):
            root = pathlib.Path(tmp) / name
            shutil.copytree(SRC, root, ignore=shutil.ignore_patterns(".git", "__pycache__")); fill(root, *how, **options); return root
        for n, (kind, (skip, modules, options)) in enumerate(KINDS.items()):
            root = fresh(f"k{n}", skip, modules, **options)
            for stage in ("template", "concept", "handoff", "art", "ui", "content", "release", "live"):
                code, out = run(root, stage)
                if code: bad += 1; print(f"FAIL {kind}, stage {stage} should pass:\n{out}")
        print(f"{len(KINDS)} kinds of game checked through 8 stages")
        for n, (stage, what, how, expect) in enumerate(BREAKS):
            root = fresh(f"b{n}"); how(root); code, out = run(root, stage)
            if not code or not re.search(re.escape(expect), out): bad += 1; print(f"FAIL {what}: expected '{expect}', got:\n{out}")
        print(f"{len(BREAKS)} shortcuts tried")
        for n, (stage, what, how) in enumerate(HONEST):
            root = fresh(f"h{n}"); how(root); code, out = run(root, stage)
            if code: bad += 1; print(f"FAIL {what} should pass:\n{out}")
        print(f"{len(HONEST)} honest variations tried")
    print("FAILED: %d" % bad if bad else "ALL PASSED"); sys.exit(bool(bad))
main()
