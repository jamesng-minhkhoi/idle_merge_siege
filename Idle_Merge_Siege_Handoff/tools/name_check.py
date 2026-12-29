#!/usr/bin/env python3
"""Looks up game names and search phrases in the public App Store search. See research/NAMING.md.
  python3 tools/name_check.py "Name One" "Name Two" [--phrases "antique repair" "cozy shop"] [--country us gb]
It proves a conflict, never the absence of one: also search Google Play, the web and the trademark registers."""
import argparse, json, re, time, urllib.parse, urllib.request
from concurrent.futures import ThreadPoolExecutor

SMALL = {"the", "a", "an", "of", "and", "my", "to"}
def words(s): return set(re.findall(r"\w+", s.lower())) - SMALL

def search(job):
    term, country = job
    url = "https://itunes.apple.com/search?" + urllib.parse.urlencode({"term": term, "country": country, "entity": "software", "limit": 50})
    for wait in (2, 5, 0):
        try:
            with urllib.request.urlopen(url, timeout=20) as r: return json.load(r)["results"]
        except Exception: time.sleep(wait)
    return None  # not the same as "nothing found"

def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("names", nargs="*"); p.add_argument("--phrases", nargs="*", default=[]); p.add_argument("--country", nargs="*", default=["us"])
    a = p.parse_args()
    if not a.names and not a.phrases: p.error("give names or --phrases")
    jobs = [(t, c) for c in a.country for t in a.names + a.phrases]
    with ThreadPoolExecutor(3) as pool: found = dict(zip(jobs, pool.map(search, jobs)))
    show = lambda x: f"{x['trackName']} [{x.get('userRatingCount', 0)} ratings, {x.get('primaryGenreName')}]"
    failed = False
    for (term, country), apps in found.items():
        if apps is None: print(f"NOT CHECKED {country} {term}: the store did not answer"); failed = True; continue
        if term in a.names:
            same = [x for x in apps if words(term) <= words(x["trackName"])]
            print(f"NAME {country} {term} ({len(term)} characters{', TOO LONG' if len(term) > 30 else ''}): " + ("; ".join(map(show, same[:6])) or "no app with these words seen"))
        if term in a.phrases:
            games = [x for x in apps if "Games" in x.get("genres", [])][:10]
            small = sum(x.get("userRatingCount", 0) < 100 for x in games)
            print(f"PHRASE {country} {term}: {small} of the first {len(games)} games have fewer than 100 ratings\n    " + "\n    ".join(map(show, games)))
    return 1 if failed else 0

if __name__ == "__main__": raise SystemExit(main())
