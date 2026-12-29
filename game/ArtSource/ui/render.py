"""Headless Chrome renderer for T06 UI drawings, button states, outline test, and options B/C.

Usage:
    python3 game/ArtSource/ui/render.py --parts DIR --out DIR [--only ID]

Invokes /Applications/Google Chrome.app/Contents/MacOS/Google Chrome at 3x scale
(360 x 780 dp -> 1080 x 2340 px) for every moment in UI_MOMENTS.csv, plus:
  - button_states.png  (five button states in a row at real size, with labels)
  - outline.png        (all 10 popups filled black side by side)
  - options_B_{hud_draft,result_win,map}.png
  - options_C_{hud_draft,result_win,map}.png
"""

from __future__ import annotations

import argparse
import os
import pathlib
import subprocess
import sys
import traceback
import urllib.parse
from typing import List, Tuple

CHROME_PATH = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
SCRIPT_DIR = pathlib.Path(__file__).resolve().parent
REPO_ROOT = SCRIPT_DIR.parent.parent.parent
DEFAULT_SCENE = REPO_ROOT / "Idle_Merge_Siege_Handoff" / "creative" / "ui_drawings" / "_scene_reference.png"
DEFAULT_SCENES_DIR = REPO_ROOT / "Idle_Merge_Siege_Handoff" / "creative" / "ui_drawings" / "scene"

MOMENT_IDS = [
    "hud_draft",
    "hud_field",
    "hud_siege",
    "map",
    "scout",
    "book",
    "book_looks",
    "result_win",
    "result_loss",
    "pause",
    "settings",
    "language",
    "leave_run",
    "idle_claim",
    "unlock",
    "help_offer",
    "buy_look",
]

STRESS_IDS = ["hud_draft", "settings", "result_win", "leave_run"]

OPTION_MOMENTS = ["hud_draft", "result_win", "map"]


def _build_jobs(parts_uri: str, scene_uri: str, scenes_uri: str) -> List[Tuple[str, str, int, int, int]]:
    """Returns list of (job_id, url, win_w, win_h, dsf)."""
    drawings_uri = (SCRIPT_DIR / "drawings.html").as_uri()
    options_uri = (SCRIPT_DIR / "options.html").as_uri()
    q_parts = urllib.parse.quote(parts_uri, safe="")
    q_scene = urllib.parse.quote(scene_uri, safe="")
    q_scenes = urllib.parse.quote(scenes_uri, safe="")

    jobs: List[Tuple[str, str, int, int, int]] = []
    for mid in MOMENT_IDS:
        url = f"{drawings_uri}?mode=moment&id={mid}&parts={q_parts}&scene={q_scene}&scenes={q_scenes}"
        jobs.append((mid, url, 360, 780, 3))

    # Tilted-beam state for buy_look (when player is short on coins)
    jobs.append((
        "buy_look_short",
        f"{drawings_uri}?mode=moment&id=buy_look&short=1&parts={q_parts}&scene={q_scene}&scenes={q_scenes}",
        360, 780, 3,
    ))

    # German (+35%) and 130% text stress renders
    for sid in STRESS_IDS:
        jobs.append((
            f"{sid}_de",
            f"{drawings_uri}?mode=moment&id={sid}&lang=de&parts={q_parts}&scene={q_scene}&scenes={q_scenes}",
            360, 780, 3,
        ))
        jobs.append((
            f"{sid}_large",
            f"{drawings_uri}?mode=moment&id={sid}&scale=1.3&parts={q_parts}&scene={q_scene}&scenes={q_scenes}",
            360, 780, 3,
        ))

    jobs.append((
        "button_states",
        f"{drawings_uri}?mode=button_states&parts={q_parts}&scene={q_scene}&scenes={q_scenes}",
        1200, 240, 2,
    ))
    jobs.append((
        "outline",
        f"{drawings_uri}?mode=outline&parts={q_parts}&scene={q_scene}&scenes={q_scenes}",
        1180, 680, 2,
    ))

    for opt in ("B", "C"):
        for mid in OPTION_MOMENTS:
            jid = f"options_{opt}_{mid}"
            url = f"{options_uri}?option={opt}&id={mid}&parts={q_parts}&scene={q_scene}"
            jobs.append((jid, url, 360, 780, 3))

    return jobs


def _capture(url: str, out_png: pathlib.Path, win_w: int, win_h: int, dsf: int) -> None:
    out_png.parent.mkdir(parents=True, exist_ok=True)
    cmd = [
        CHROME_PATH,
        "--headless=new",
        "--disable-gpu",
        "--no-sandbox",
        "--disable-dev-shm-usage",
        "--hide-scrollbars",
        "--allow-file-access-from-files",
        f"--force-device-scale-factor={dsf}",
        f"--window-size={win_w},{win_h}",
        "--virtual-time-budget=5000",
        f"--screenshot={str(out_png)}",
        url,
    ]
    res = subprocess.run(cmd, capture_output=True, text=True, timeout=120)
    if res.returncode != 0 or not out_png.exists() or out_png.stat().st_size == 0:
        raise RuntimeError(
            f"Chrome capture failed for {out_png.name} (rc={res.returncode}):\n"
            f"STDOUT: {res.stdout[-500:]}\nSTDERR: {res.stderr[-500:]}"
        )


def main() -> None:
    parser = argparse.ArgumentParser(description="Render T06 UI drawings via headless Chrome.")
    parser.add_argument("--parts", required=True, help="Directory containing rendered PNG parts from parts.py")
    parser.add_argument("--out", required=True, help="Output directory for rendered UI drawings")
    parser.add_argument("--only", default="", help="Optional single ID or comma-separated IDs to render")
    parser.add_argument("--scene", default=str(DEFAULT_SCENE), help="Path to _scene_reference.png (fallback)")
    parser.add_argument("--scenes", default=str(DEFAULT_SCENES_DIR), help="Directory containing {draft,field,siege}.png")
    args = parser.parse_args()

    parts_dir = pathlib.Path(args.parts).resolve()
    out_dir = pathlib.Path(args.out).resolve()
    scene_path = pathlib.Path(args.scene).resolve()
    scenes_dir = pathlib.Path(args.scenes).resolve()

    if not pathlib.Path(CHROME_PATH).exists():
        raise FileNotFoundError(f"Google Chrome not found at {CHROME_PATH}")
    if not parts_dir.is_dir():
        raise FileNotFoundError(f"Parts directory not found: {parts_dir}")
    if not scenes_dir.is_dir() and not scene_path.exists():
        raise FileNotFoundError(f"Neither scenes directory ({scenes_dir}) nor scene reference ({scene_path}) found")

    only_set = {s.strip() for s in args.only.split(",") if s.strip()} if args.only else None
    jobs = _build_jobs(parts_dir.as_uri(), scene_path.as_uri(), scenes_dir.as_uri())

    ran = 0
    for jid, url, win_w, win_h, dsf in jobs:
        if only_set is not None and jid not in only_set:
            continue
        out_png = out_dir / f"{jid}.png"
        _capture(url, out_png, win_w, win_h, dsf)
        size_kb = out_png.stat().st_size // 1024
        print(f"[render] {out_png.name} ({win_w * dsf}x{win_h * dsf}px, {size_kb} KB)", flush=True)
        ran += 1

    if only_set is not None and ran == 0:
        raise ValueError(f"No matching drawing IDs for --only {args.only!r}")
    print(f"[render] DONE: {ran} images saved to {out_dir}", flush=True)


if __name__ == "__main__":
    try:
        main()
    except Exception:
        traceback.print_exc()
        sys.exit(1)
