#!/usr/bin/env python3
"""Packs the solver's winning moves for the public levels into the game: build_solutions.py SOLVER_CSV
Line: level|packs|moves. Run again after every change of levels, units or rules; an EditMode test replays every line."""
import csv, pathlib, sys
out = pathlib.Path(__file__).resolve().parents[1] / "Assets/Resources/Content/solutions.txt"
lines = [f"{r['node']}|{r['packs']}|{r['example_actions']}" for r in csv.DictReader(open(sys.argv[1])) if int(r['node'][1:]) <= 200]
out.write_text("\n".join(lines) + "\n"); print(len(lines), "solutions,", out.stat().st_size // 1024, "KB")
