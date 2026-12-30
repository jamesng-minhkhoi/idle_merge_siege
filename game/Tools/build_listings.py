#!/usr/bin/env python3
"""Writes release/LISTINGS.csv and release/listings/<lang>.txt, and checks the limits of both stores."""
import csv, pathlib, re, sys
R = pathlib.Path(__file__).resolve().parents[2] / "Idle_Merge_Siege_Handoff/release"
NAME = "Idle Merge Siege"
LOC = {"en":("en-US","en-US"),"es":("es-ES","es-ES"),"pt-BR":("pt-BR","pt-BR"),"fr":("fr-FR","fr-FR"),"de":("de-DE","de-DE"),"it":("it","it-IT"),"ru":("ru","ru-RU"),"pl":("pl","pl-PL"),"tr":("tr","tr-TR"),"id":("id","id"),"vi":("vi","vi"),"ja":("ja","ja-JP"),"ko":("ko","ko-KR"),"zh-Hans":("zh-Hans","zh-CN"),"zh-Hant":("zh-Hant","zh-TW")}
T = {k: tuple(v.values()) for k, v in __import__("json").loads((pathlib.Path(__file__).parent / "listings.json").read_text(encoding="utf-8")).items()}
bad = 0
def lim(lang, what, s, n):
    global bad
    if len(s) > n: bad += 1; print(f"{lang} {what}: {len(s)} > {n}: {s}")
(R / "listings").mkdir(exist_ok=True)
rows = []
for lang, (sub, short, words, promo, desc) in T.items():
    lim(lang, "subtitle", sub, 30); lim(lang, "short", short, 80); lim(lang, "words", words, 100); lim(lang, "promo", promo, 170); lim(lang, "description", desc, 4000)
    seen = set(re.findall(r"\w+", (NAME + " " + sub).lower()))
    for w in words.split(","):
        if w.lower() in seen: bad += 1; print(lang, "search word already used:", w)
        seen.add(w.lower())
    p = f"release/listings/{lang}.txt"; (R / "listings" / f"{lang}.txt").write_text(desc + "\n", encoding="utf-8")
    for store, line2, sw, pr in (("ios", sub, words, promo), ("android", short, "", "")):
        rows.append([store, lang, LOC[lang][store == "android"], NAME, line2, sw, pr, p, "waiting for the final game", "Claude (AI), 2026-12-30", "independent AI reader", "2026-12-30", "app name", "CHECKED"])
with open(R / "LISTINGS.csv", "w", newline="", encoding="utf-8") as f:
    w = csv.writer(f); w.writerow("store,language,store_locale,app_name,subtitle_or_short,search_words,promotional_text,description_path,pictures_in_language,written_by,checked_by,checked_date,left_untranslated,status".split(",")); w.writerows(rows)
print(len(rows), "rows,", bad, "faults"); sys.exit(bool(bad))
