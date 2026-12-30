"""Build and export all T05 figures, forts, and setting models to FBX (Blender 4.x / 5.x / 5.3).

Usage:
    blender -b --factory-startup -P game/ArtSource/blender/build_all.py -- --out DIR [--only NAME]

`--only` accepts a short name (e.g. `E01`, `G03`, `RuneCitadel`), an export stem
(e.g. `IMS_Ember_E01_LOD0`), or a comma-separated list (e.g. `E02,E04,GateFort`).
"""

from __future__ import annotations

import argparse
import os
import sys
import traceback
from typing import Callable, Dict, List, Tuple

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import bpy  # noqa: E402

import env  # noqa: E402
import forts  # noqa: E402
import kit  # noqa: E402
import lands  # noqa: E402
import units  # noqa: E402
import units_ember2  # noqa: E402
import units_frost2  # noqa: E402
import units_grove  # noqa: E402


# Triangle budgets: (min_tris, max_tris) for visible base mesh.
UNIT_BUDGET = (1200, 2500)
FORT_BUDGET = (1000, 6000)
PROP_BUDGET = (100, 500)


def _registry() -> List[Tuple[str, str, Callable[[], bpy.types.Object], Tuple[int, int]]]:
    items: List[Tuple[str, str, Callable[[], bpy.types.Object], Tuple[int, int]]] = []
    for unit_mod in (units, units_ember2, units_grove, units_frost2):
        for short_name, (export_name, fn) in unit_mod.UNIT_BUILDERS.items():
            items.append((short_name, export_name, fn, UNIT_BUDGET))
    for short_name, (export_name, fn) in env.ENV_BUILDERS.items():
        if short_name == "GateFort":
            budget = FORT_BUDGET
        elif short_name == "Bridge":
            budget = (300, 1200)  # one per scene, in the middle of the picture
        else:
            budget = PROP_BUDGET
        items.append((short_name, export_name, fn, budget))
    for short_name, (export_name, fn) in lands.LAND_BUILDERS.items():
        items.append((short_name, export_name, fn, (100, 1400)))  # at most three of these in one scene
    for short_name, (export_name, fn) in forts.FORT_BUILDERS.items():
        items.append((short_name, export_name, fn, FORT_BUDGET))
    return items


def _parse_args() -> argparse.Namespace:
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []
    parser = argparse.ArgumentParser(description="Build all T05 FBX assets in Blender.")
    parser.add_argument("--out", required=True, help="Output directory for exported .fbx files.")
    parser.add_argument(
        "--only",
        default=None,
        help="Optional asset key(s) or export name(s), comma-separated.",
    )
    return parser.parse_args(argv)


def _check_transforms(root: bpy.types.Object) -> List[str]:
    issues: List[str] = []
    stack = [root]
    while stack:
        obj = stack.pop()
        sx, sy, sz = obj.scale
        if abs(sx - 1.0) > 1e-4 or abs(sy - 1.0) > 1e-4 or abs(sz - 1.0) > 1e-4:
            issues.append(f"{obj.name} has non-unit scale {tuple(round(c, 4) for c in obj.scale)}")
        rx, ry, rz = obj.rotation_euler
        if abs(rx) > 1e-4 or abs(ry) > 1e-4 or abs(rz) > 1e-4:
            issues.append(f"{obj.name} has non-zero rotation {tuple(round(c, 4) for c in obj.rotation_euler)}")
        stack.extend(obj.children)
    return issues


def main() -> None:
    args = _parse_args()
    out_dir = os.path.abspath(args.out)
    os.makedirs(out_dir, exist_ok=True)

    all_items = _registry()
    if args.only:
        wanted = {tok.strip().lower() for tok in args.only.split(",") if tok.strip()}
        selected = [
            it for it in all_items
            if it[0].lower() in wanted or it[1].lower() in wanted
        ]
        if not selected:
            known = ", ".join(it[0] for it in all_items)
            print(f"[T05] ERROR: --only '{args.only}' matched nothing. Known: {known}", file=sys.stderr)
            sys.exit(2)
    else:
        selected = all_items

    results: List[Dict[str, object]] = []
    failures: List[str] = []

    print(f"[T05] Building {len(selected)} asset(s) -> {out_dir}")
    for short_name, export_name, builder_fn, (min_tris, max_tris) in selected:
        kit.clear_scene()
        scene = bpy.context.scene
        scene.unit_settings.system = "METRIC"
        scene.unit_settings.scale_length = 1.0

        root = builder_fn()
        base_tris = kit.count_hierarchy_tris(root, include_hidden=False)
        total_tris = kit.count_hierarchy_tris(root, include_hidden=True)
        tier_tris = total_tris - base_tris

        xform_issues = _check_transforms(root)
        ok = (min_tris <= base_tris <= max_tris) and not xform_issues

        fbx_path = os.path.join(out_dir, f"{export_name}.fbx")
        kit.export_fbx(fbx_path, root)

        status = "PASS" if ok else "FAIL"
        extra = f" (+{tier_tris} tier = {total_tris})" if tier_tris > 0 else ""
        print(f"  [{status}] {export_name:24s}  tris={base_tris:5d}{extra:18s}  budget=[{min_tris}, {max_tris}]")
        for issue in xform_issues:
            print(f"         transform warning: {issue}")
        if base_tris < min_tris:
            failures.append(f"{export_name}: {base_tris} tris below minimum {min_tris}")
        if base_tris > max_tris:
            failures.append(f"{export_name}: {base_tris} tris exceeds maximum {max_tris}")
        for issue in xform_issues:
            failures.append(f"{export_name}: {issue}")

        results.append({"name": export_name, "tris": base_tris, "total": total_tris, "status": status})

    print(f"[T05] Done: {len(results) - len(failures)}/{len(results)} passed checks.")
    if failures:
        print("[T05] FAILURES:", file=sys.stderr)
        for msg in failures:
            print(f"  - {msg}", file=sys.stderr)
        sys.exit(1)


if __name__ == "__main__":
    try:
        main()
    except SystemExit:
        raise
    except Exception:
        traceback.print_exc()
        sys.exit(1)
