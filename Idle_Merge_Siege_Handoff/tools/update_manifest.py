#!/usr/bin/env python3
"""Rewrites tools/form_labels.json and PACKAGE_MANIFEST.json after the template changes. Usage: update_manifest.py <version>"""
import hashlib, json, pathlib, sys
root = pathlib.Path(__file__).resolve().parents[1]
files = {}
# The questions of every blank form, so that the checker notices when one is removed. Only run this in the blank template.
labels = {}
for f in sorted([*root.glob("spec/*.md"), *root.glob("creative/*.md"), *root.glob("release/*.md")]):
    lines = f.read_text().split("\n")
    if "Status: TEMPLATE" not in lines: continue
    cells = [[c.strip() for c in l.strip().strip("|").split("|")] if l.startswith("|") else [] for l in lines]
    form = {"prompts": [l.split("TBD")[0].strip().rstrip("`").strip() for l in lines if "TBD" in l and not l.startswith("|") and l.split("TBD")[0].rstrip("` ").endswith((":", ":**"))], "tables": []}
    for n, row in enumerate(cells):
        if row and not cells[n - 1]:
            body = [r[0] for r in cells[n + 2:next((i for i in range(n, len(cells)) if not cells[i]), len(cells))]]
            form["tables"].append({"header": row, "rows": body, "free": f.name == "GAME_FEEL.md"})
    labels[f.relative_to(root).as_posix()] = form
if len(labels) < 10: sys.exit("Not the blank template: nothing written")
(root / "tools/form_labels.json").write_text(json.dumps(labels, indent=1, ensure_ascii=False) + "\n")
for f in sorted(root.rglob("*")):
    name = f.relative_to(root).as_posix()
    if not f.is_file() or name == "PACKAGE_MANIFEST.json" or any(p.startswith(".") or p == "__pycache__" for p in f.relative_to(root).parts): continue
    data = f.read_bytes()
    files[name] = {"bytes": len(data), "sha256": hashlib.sha256(data).hexdigest()}
(root / "PACKAGE_MANIFEST.json").write_text(json.dumps({"version": sys.argv[1], "files": files}, indent=2) + "\n")
print(len(files), "files")
