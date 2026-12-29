"""Modelled UI parts & scene miniatures renderer for T06 (Gate GU).

Usage (Blender 5.3 headless):
    blender -b --factory-startup -P game/ArtSource/ui/parts.py -- --out DIR [--only a,b] [--samples 24]

Reuses game/ArtSource/blender/kit.py (without editing it), plus units.py and env.py
for unit/fort portrait cutouts. Every part follows Nia's war-table material rule:
    - Linen cloth (#F4E7CB) tells
    - Painted wood (#387A72 deep teal, #6B4A32 walnut) is for pressing
    - Bronze (#C49350) only holds

Light matches _scene_reference.png (upper-left front sun key, soft warm fill).
Renders transparent RGBA PNGs at 3x scale (1 dp = 3 px) with generous padding
for drop shadows. Writes manifest.json listing every rendered asset.
"""

from __future__ import annotations

import json
import math
import os
import sys
import traceback
from typing import Callable, Dict, List, Optional, Sequence, Tuple

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
BLENDER_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "blender"))
if BLENDER_DIR not in sys.path:
    sys.path.insert(0, BLENDER_DIR)

import kit  # noqa: E402
import units  # noqa: E402
import units_ember2  # noqa: E402
import units_grove  # noqa: E402
import units_frost2  # noqa: E402
import env  # noqa: E402
import forts  # noqa: E402


# ---------------------------------------------------------------------------
# UI Palette registration (extends kit.PALETTE at runtime; kit.py untouched)
# ---------------------------------------------------------------------------

def _ms(hex_col: str, **kw) -> kit.PaintStyle:
    return kit.make_style(kit.hex_to_srgb(hex_col), **kw)


UI_STYLES: Dict[str, kit.PaintStyle] = {
    # Cloth / linen (tells)
    "ui_linen": _ms("#F4E7CB", warm_shadow=True, top_shift=0.14, edge_shift=0.18, bottom_dark=0.82, crease_dark=0.66, ao_strength=0.32, height_strength=0.06, variation=0.018),
    "ui_linen_warm": _ms("#E8D6B2", warm_shadow=True, top_shift=0.14, edge_shift=0.18, bottom_dark=0.78, crease_dark=0.62, ao_strength=0.36, height_strength=0.07, variation=0.022),
    "ui_linen_tag": _ms("#F7EED9", warm_shadow=True, top_shift=0.10, edge_shift=0.14, bottom_dark=0.84, crease_dark=0.68, ao_strength=0.28, height_strength=0.05, variation=0.012),
    "ui_cloth_cream": _ms("#EFE2C4", warm_shadow=True, top_shift=0.12, edge_shift=0.16, bottom_dark=0.80, crease_dark=0.64, ao_strength=0.34, height_strength=0.06, variation=0.018),
    "ui_linen_edge": _ms("#CBB58A", warm_shadow=True, top_shift=0.16, edge_shift=0.20, bottom_dark=0.74, crease_dark=0.58, ao_strength=0.40, height_strength=0.08, variation=0.022),

    # Pressed wood (deep teal for main action; walnut for secondary / containers)
    "ui_teal": _ms("#34736B", warm_shadow=False, top_shift=0.18, edge_shift=0.24, bottom_dark=0.72, crease_dark=0.52, ao_strength=0.42, height_strength=0.08, variation=0.018),
    "ui_teal_pressed": _ms("#2B615A", warm_shadow=False, top_shift=0.12, edge_shift=0.14, bottom_dark=0.70, crease_dark=0.48, ao_strength=0.50, height_strength=0.06, variation=0.014),
    "ui_teal_groove": _ms("#1E4641", warm_shadow=False, top_shift=0.08, edge_shift=0.10, bottom_dark=0.66, crease_dark=0.44, ao_strength=0.60, height_strength=0.05, variation=0.010),
    "ui_teal_bright": _ms("#488E85", warm_shadow=False, top_shift=0.20, edge_shift=0.26, bottom_dark=0.74, crease_dark=0.54, ao_strength=0.38, height_strength=0.08, variation=0.018),
    "ui_walnut": _ms("#6B4A32", warm_shadow=True, top_shift=0.18, edge_shift=0.24, bottom_dark=0.68, crease_dark=0.48, ao_strength=0.44, height_strength=0.09, variation=0.030),
    "ui_walnut_dark": _ms("#46301F", warm_shadow=True, top_shift=0.14, edge_shift=0.18, bottom_dark=0.64, crease_dark=0.42, ao_strength=0.52, height_strength=0.08, variation=0.024),
    "ui_walnut_warm": _ms("#825B3E", warm_shadow=True, top_shift=0.20, edge_shift=0.26, bottom_dark=0.70, crease_dark=0.50, ao_strength=0.40, height_strength=0.09, variation=0.028),
    "ui_wood_bare": _ms("#BFA98E", warm_shadow=True, top_shift=0.16, edge_shift=0.20, bottom_dark=0.78, crease_dark=0.60, ao_strength=0.36, height_strength=0.07, variation=0.022),
    "ui_crate": _ms("#A47F52", warm_shadow=True, top_shift=0.18, edge_shift=0.24, bottom_dark=0.70, crease_dark=0.50, ao_strength=0.42, height_strength=0.09, variation=0.034),
    "ui_crate_dark": _ms("#755633", warm_shadow=True, top_shift=0.14, edge_shift=0.18, bottom_dark=0.64, crease_dark=0.44, ao_strength=0.48, height_strength=0.08, variation=0.026),

    # Bronze (only holds) & gold accents
    "ui_bronze": _ms("#C49350", warm_shadow=True, top_shift=0.30, edge_shift=0.38, bottom_dark=0.62, crease_dark=0.40, ao_strength=0.42, height_strength=0.10, variation=0.022),
    "ui_bronze_dark": _ms("#866130", warm_shadow=True, top_shift=0.20, edge_shift=0.26, bottom_dark=0.58, crease_dark=0.36, ao_strength=0.50, height_strength=0.09, variation=0.020),
    "ui_gold_leaf": _ms("#E0B65E", warm_shadow=True, top_shift=0.26, edge_shift=0.34, bottom_dark=0.72, crease_dark=0.52, ao_strength=0.32, height_strength=0.08, variation=0.014),
    "ui_amber": _ms("#E89E22", warm_shadow=True, top_shift=0.34, edge_shift=0.44, bottom_dark=0.66, crease_dark=0.42, ao_strength=0.32, height_strength=0.08, variation=0.016),
    "ui_coin": _ms("#DFAC45", warm_shadow=True, top_shift=0.32, edge_shift=0.40, bottom_dark=0.64, crease_dark=0.42, ao_strength=0.38, height_strength=0.09, variation=0.018),
    "ui_credit_silver": _ms("#D7CFC0", warm_shadow=True, top_shift=0.22, edge_shift=0.28, bottom_dark=0.72, crease_dark=0.52, ao_strength=0.38, height_strength=0.08, variation=0.014),

    # Ink, slate, chalk, leather, felt, wax, twine, straw, sand
    "ui_ink": _ms("#28383A", warm_shadow=False, top_shift=0.10, edge_shift=0.12, bottom_dark=0.72, crease_dark=0.55, ao_strength=0.30, height_strength=0.05, variation=0.008),
    "ui_slate": _ms("#314143", warm_shadow=False, top_shift=0.10, edge_shift=0.14, bottom_dark=0.76, crease_dark=0.60, ao_strength=0.32, height_strength=0.05, variation=0.014),
    "ui_chalk": _ms("#F2EBDA", warm_shadow=True, top_shift=0.10, edge_shift=0.12, bottom_dark=0.84, crease_dark=0.70, ao_strength=0.22, height_strength=0.04, variation=0.010),
    "ui_leather": _ms("#744A2C", warm_shadow=True, top_shift=0.18, edge_shift=0.24, bottom_dark=0.68, crease_dark=0.46, ao_strength=0.44, height_strength=0.09, variation=0.026),
    "ui_leather_dark": _ms("#4E301B", warm_shadow=True, top_shift=0.14, edge_shift=0.18, bottom_dark=0.64, crease_dark=0.42, ao_strength=0.50, height_strength=0.08, variation=0.020),
    "ui_leather_soft": _ms("#8E5D38", warm_shadow=True, top_shift=0.20, edge_shift=0.26, bottom_dark=0.70, crease_dark=0.48, ao_strength=0.40, height_strength=0.09, variation=0.026),
    "ui_felt": _ms("#486B58", warm_shadow=False, top_shift=0.12, edge_shift=0.14, bottom_dark=0.72, crease_dark=0.54, ao_strength=0.40, height_strength=0.06, variation=0.018),
    "ui_felt_recess": _ms("#3B5C4B", warm_shadow=False, top_shift=0.10, edge_shift=0.12, bottom_dark=0.70, crease_dark=0.50, ao_strength=0.44, height_strength=0.04, variation=0.014),
    "ui_felt_on": _ms("#3D7452", warm_shadow=False, top_shift=0.16, edge_shift=0.20, bottom_dark=0.74, crease_dark=0.54, ao_strength=0.38, height_strength=0.06, variation=0.018),
    "ui_wax_red": _ms("#A64236", warm_shadow=True, top_shift=0.20, edge_shift=0.26, bottom_dark=0.66, crease_dark=0.44, ao_strength=0.42, height_strength=0.08, variation=0.020),
    "ui_wax_dark": _ms("#762B22", warm_shadow=True, top_shift=0.14, edge_shift=0.18, bottom_dark=0.62, crease_dark=0.40, ao_strength=0.48, height_strength=0.07, variation=0.016),
    "ui_thread_red": _ms("#B83E30", warm_shadow=True, top_shift=0.18, edge_shift=0.22, bottom_dark=0.70, crease_dark=0.50, ao_strength=0.32, height_strength=0.06, variation=0.010),
    "ui_twine": _ms("#C2AA7E", warm_shadow=True, top_shift=0.16, edge_shift=0.20, bottom_dark=0.74, crease_dark=0.54, ao_strength=0.36, height_strength=0.06, variation=0.020),
    "ui_straw": _ms("#DCBF72", warm_shadow=True, top_shift=0.22, edge_shift=0.28, bottom_dark=0.72, crease_dark=0.52, ao_strength=0.40, height_strength=0.08, variation=0.028),
    "ui_sand": _ms("#DFC68E", warm_shadow=True, top_shift=0.18, edge_shift=0.22, bottom_dark=0.78, crease_dark=0.60, ao_strength=0.34, height_strength=0.07, variation=0.024),
    "ui_sand_warm": _ms("#EFC24A", warm_shadow=True, top_shift=0.22, edge_shift=0.26, bottom_dark=0.78, crease_dark=0.60, ao_strength=0.28, height_strength=0.06, variation=0.018),
    "ui_iron": _ms("#5E6668", warm_shadow=False, top_shift=0.26, edge_shift=0.34, bottom_dark=0.60, crease_dark=0.40, ao_strength=0.42, height_strength=0.09, variation=0.020),
    "ui_prop_iron": _ms("#484F52", warm_shadow=False, top_shift=0.12, edge_shift=0.16, bottom_dark=0.68, crease_dark=0.48, ao_strength=0.44, height_strength=0.06, variation=0.018),
    "ui_prop_bronze": _ms("#8F6C3E", warm_shadow=True, top_shift=0.14, edge_shift=0.18, bottom_dark=0.68, crease_dark=0.48, ao_strength=0.42, height_strength=0.06, variation=0.018),

    # Faction colours (exact spec hexes)
    "ui_ember": _ms("#C85B46", warm_shadow=True, top_shift=0.22, edge_shift=0.30, bottom_dark=0.68, crease_dark=0.46, ao_strength=0.38, height_strength=0.08, variation=0.018),
    "ui_ember_inner": _ms("#E58A54", warm_shadow=True, top_shift=0.26, edge_shift=0.32, bottom_dark=0.74, crease_dark=0.54, ao_strength=0.28, height_strength=0.08, variation=0.016),
    "ui_grove": _ms("#5E8950", warm_shadow=False, top_shift=0.24, edge_shift=0.32, bottom_dark=0.66, crease_dark=0.44, ao_strength=0.38, height_strength=0.08, variation=0.020),
    "ui_grove_dark": _ms("#426438", warm_shadow=False, top_shift=0.18, edge_shift=0.24, bottom_dark=0.62, crease_dark=0.40, ao_strength=0.44, height_strength=0.08, variation=0.016),
    "ui_frost": _ms("#559CC0", warm_shadow=False, top_shift=0.26, edge_shift=0.34, bottom_dark=0.68, crease_dark=0.48, ao_strength=0.36, height_strength=0.08, variation=0.018),
    "ui_frost_light": _ms("#8EC4DE", warm_shadow=False, top_shift=0.28, edge_shift=0.36, bottom_dark=0.76, crease_dark=0.56, ao_strength=0.28, height_strength=0.07, variation=0.014),
    "ui_orb_matte": _ms("#4A8F88", warm_shadow=False, top_shift=0.30, edge_shift=0.36, bottom_dark=0.64, crease_dark=0.44, ao_strength=0.34, height_strength=0.09, variation=0.018),
    "ui_heart_coral": _ms("#C85B46", warm_shadow=True, top_shift=0.22, edge_shift=0.28, bottom_dark=0.70, crease_dark=0.50, ao_strength=0.36, height_strength=0.08, variation=0.016),
    "ui_coin_groove": _ms("#3A2618", warm_shadow=True, top_shift=0.08, edge_shift=0.10, bottom_dark=0.62, crease_dark=0.40, ao_strength=0.62, height_strength=0.04, variation=0.012),

    # Round-2 additions: calm walnut war-table planks, health bar, pale stone seal track, brighter wax red
    "ui_table_a": _ms("#5E422C", warm_shadow=True, top_shift=0.08, edge_shift=0.10, bottom_dark=0.86, crease_dark=0.72, ao_strength=0.24, height_strength=0.03, variation=0.018),
    "ui_table_b": _ms("#583E29", warm_shadow=True, top_shift=0.08, edge_shift=0.10, bottom_dark=0.86, crease_dark=0.72, ao_strength=0.24, height_strength=0.03, variation=0.016),
    "ui_table_c": _ms("#634630", warm_shadow=True, top_shift=0.08, edge_shift=0.10, bottom_dark=0.86, crease_dark=0.72, ao_strength=0.24, height_strength=0.03, variation=0.018),
    "ui_table_seam": _ms("#3E2B1C", warm_shadow=True, top_shift=0.05, edge_shift=0.06, bottom_dark=0.82, crease_dark=0.68, ao_strength=0.30, height_strength=0.02, variation=0.010),
    "ui_table_worn": _ms("#78583E", warm_shadow=True, top_shift=0.12, edge_shift=0.14, bottom_dark=0.80, crease_dark=0.66, ao_strength=0.26, height_strength=0.04, variation=0.024),
    "ui_pencil_cedar": _ms("#C48C54", warm_shadow=True, top_shift=0.18, edge_shift=0.22, bottom_dark=0.74, crease_dark=0.56, ao_strength=0.34, height_strength=0.06, variation=0.018),
    "ui_graphite": _ms("#343738", warm_shadow=False, top_shift=0.14, edge_shift=0.18, bottom_dark=0.70, crease_dark=0.54, ao_strength=0.32, height_strength=0.04, variation=0.010),
    "ui_stone_pale": _ms("#DDD3C0", warm_shadow=True, top_shift=0.12, edge_shift=0.16, bottom_dark=0.86, crease_dark=0.72, ao_strength=0.24, height_strength=0.04, variation=0.014),
    "ui_wax_bright": _ms("#C24536", warm_shadow=True, top_shift=0.18, edge_shift=0.24, bottom_dark=0.72, crease_dark=0.52, ao_strength=0.34, height_strength=0.07, variation=0.018),
    "ui_health_track": _ms("#2B1D12", warm_shadow=True, top_shift=0.06, edge_shift=0.08, bottom_dark=0.78, crease_dark=0.64, ao_strength=0.36, height_strength=0.02, variation=0.008),
}


def register_ui_styles() -> None:
    for name, style in UI_STYLES.items():
        if name not in kit.PALETTE:
            kit.PALETTE[name] = style
            kit.STYLE_INDEX[name] = len(kit.STYLE_NAMES)
            kit.STYLE_NAMES.append(name)
        else:
            kit.PALETTE[name] = style


# ---------------------------------------------------------------------------
# Small geometry helpers (pure bmesh, Blender 5.3 safe)
# ---------------------------------------------------------------------------

def _star_points(n: int = 5, r_out: float = 0.24, r_in: float = 0.105, rot_deg: float = 90.0) -> List[Tuple[float, float]]:
    pts: List[Tuple[float, float]] = []
    for i in range(n * 2):
        ang = math.radians(rot_deg + i * (180.0 / n))
        r = r_out if i % 2 == 0 else r_in
        pts.append((math.cos(ang) * r, math.sin(ang) * r))
    return pts


def _project_to_rect(angle_rad: float, half_w: float, half_h: float) -> Tuple[float, float]:
    dx = math.cos(angle_rad)
    dy = math.sin(angle_rad)
    tx = half_w / max(1e-6, abs(dx)) if abs(dx) > 1e-6 else 1e9
    ty = half_h / max(1e-6, abs(dy)) if abs(dy) > 1e-6 else 1e9
    t = min(tx, ty)
    return (dx * t, dy * t)


def _make_rect_with_star_hole(
    half_w: float,
    half_h: float,
    thickness: float,
    r_out: float,
    r_in: float,
    center: Tuple[float, float] = (0.0, 0.0),
    skip_left_wall: bool = False,
    skip_right_wall: bool = False,
) -> bmesh.types.BMesh:
    """Clean flat cloth slab facing -Y with a real 5-point star cut-out.

    Includes a tight radial buffer ring around the star so rim edge shading and
    AO never streak diagonally across the flat linen face.
    """
    bm = bmesh.new()
    cx, cz = center
    half_t = thickness * 0.5
    inner_pts = _star_points(5, r_out, r_in, rot_deg=90.0)
    buf_scale = 1.13
    buf_pts = [(u * buf_scale, v * buf_scale) for (u, v) in inner_pts]

    # Outer perimeter = 10 ray-projected points + the 4 exact corners sorted CCW by angle
    outer_entries: List[Tuple[float, Tuple[float, float], Optional[int]]] = []
    for i in range(10):
        ang = math.radians(90.0 + i * 36.0)
        px, py = _project_to_rect(ang, half_w, half_h)
        outer_entries.append((math.atan2(py, px), (px, py), i))
    for cx_s, cz_s in ((half_w, half_h), (-half_w, half_h), (-half_w, -half_h), (half_w, -half_h)):
        outer_entries.append((math.atan2(cz_s, cx_s), (cx_s, cz_s), None))
    outer_entries.sort(key=lambda e: e[0])

    # Keep inner and buffer vertices sorted CCW matching angular order
    inner_angles = [(math.atan2(v, u), i, (u, v), buf_pts[i]) for i, (u, v) in enumerate(inner_pts)]
    inner_angles.sort(key=lambda e: e[0])
    i_map = {orig_i: new_i for new_i, (_, orig_i, _, _) in enumerate(inner_angles)}

    fi = [bm.verts.new(Vector((cx + u, -half_t, cz + v))) for (_, _, (u, v), _) in inner_angles]
    bi = [bm.verts.new(Vector((cx + u, half_t, cz + v))) for (_, _, (u, v), _) in inner_angles]
    fbuf = [bm.verts.new(Vector((cx + u, -half_t, cz + v))) for (_, _, _, (u, v)) in inner_angles]
    bbuf = [bm.verts.new(Vector((cx + u, half_t, cz + v))) for (_, _, _, (u, v)) in inner_angles]
    fo = [bm.verts.new(Vector((cx + px, -half_t, cz + pz))) for (_, (px, pz), _) in outer_entries]
    bo = [bm.verts.new(Vector((cx + px, half_t, cz + pz))) for (_, (px, pz), _) in outer_entries]

    n_in = len(fi)
    n_out = len(fo)

    # Narrow buffer ring right around the star rim (isolates rim highlights/AO from flat cloth!)
    for i in range(n_in):
        ni = (i + 1) % n_in
        bm.faces.new([fbuf[i], fbuf[ni], fi[ni], fi[i]])
        bm.faces.new([bbuf[ni], bbuf[i], bi[i], bi[ni]])
        # Inner star cut-out wall
        bm.faces.new([fi[i], fi[ni], bi[ni], bi[i]])

    # Broad flat annular linen connecting outer perimeter to buffer ring
    for k in range(n_out):
        nk = (k + 1) % n_out
        ang_k, p_k, idx_k = outer_entries[k]
        ang_nk, p_nk, idx_nk = outer_entries[nk]
        if idx_k is not None:
            ik = i_map[idx_k]
        else:
            ik = min(range(n_in), key=lambda ii: abs(math.atan2(math.sin(inner_angles[ii][0] - ang_k), math.cos(inner_angles[ii][0] - ang_k))))
        if idx_nk is not None:
            ink = i_map[idx_nk]
        else:
            ink = min(range(n_in), key=lambda ii: abs(math.atan2(math.sin(inner_angles[ii][0] - ang_nk), math.cos(inner_angles[ii][0] - ang_nk))))

        # Outer perimeter wall (skip internal seam walls between adjacent cells)
        is_left = abs(p_k[0] + half_w) < 1e-4 and abs(p_nk[0] + half_w) < 1e-4
        is_right = abs(p_k[0] - half_w) < 1e-4 and abs(p_nk[0] - half_w) < 1e-4
        if not ((skip_left_wall and is_left) or (skip_right_wall and is_right)):
            bm.faces.new([fo[nk], fo[k], bo[k], bo[nk]])

        if ik == ink:
            bm.faces.new([fo[k], fo[nk], fbuf[ik]])
            bm.faces.new([bo[nk], bo[k], bbuf[ik]])
        else:
            bm.faces.new([fo[k], fo[nk], fbuf[ink], fbuf[ik]])
            bm.faces.new([bo[nk], bo[k], bbuf[ik], bbuf[ink]])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = False
    return bm


def _make_banner_band_with_3_stars(
    total_half_w: float,
    half_h: float,
    thickness: float,
    r_out: float,
    r_in: float,
    cell_half_w: float,
    band_z: float,
) -> bmesh.types.BMesh:
    """Single seamless flat cloth band with 3 clean star cut-outs (zero seam creases)."""
    bm = bmesh.new()
    half_t = thickness * 0.5
    centers_x = (-cell_half_w * 2.0, 0.0, cell_half_w * 2.0)

    def _merge_bm(src: bmesh.types.BMesh) -> None:
        src.verts.index_update()
        vmap = [bm.verts.new(v.co) for v in src.verts]
        for f in src.faces:
            try:
                nf = bm.faces.new([vmap[v.index] for v in f.verts])
                nf.smooth = False
            except ValueError:
                pass
        src.free()

    for idx, cx in enumerate(centers_x):
        cell = _make_rect_with_star_hole(
            cell_half_w,
            half_h,
            thickness,
            r_out,
            r_in,
            center=(cx, band_z),
            skip_left_wall=(idx > 0),
            skip_right_wall=(idx < 2),
        )
        _merge_bm(cell)

    # Matching flanking side border strips sharing exact seam Z values so remove_doubles welds cleanly!
    seam_z = (half_h, cell_half_w * math.tan(math.radians(18.0)), -cell_half_w * math.tan(math.radians(18.0)), -half_h)
    inner_edge = cell_half_w * 3.0
    for side in (-1.0, 1.0):
        x_in = side * inner_edge
        x_out = side * total_half_w
        if abs(x_out - x_in) < 1e-4:
            continue
        fi = [bm.verts.new(Vector((x_in, -half_t, band_z + zz))) for zz in seam_z]
        fo = [bm.verts.new(Vector((x_out, -half_t, band_z + zz))) for zz in seam_z]
        bi = [bm.verts.new(Vector((x_in, half_t, band_z + zz))) for zz in seam_z]
        bo = [bm.verts.new(Vector((x_out, half_t, band_z + zz))) for zz in seam_z]
        for i in range(len(seam_z) - 1):
            if side > 0:
                bm.faces.new([fi[i], fi[i + 1], fo[i + 1], fo[i]])
                bm.faces.new([bo[i], bo[i + 1], bi[i + 1], bi[i]])
                bm.faces.new([fo[i], fo[i + 1], bo[i + 1], bo[i]])
            else:
                bm.faces.new([fo[i], fo[i + 1], fi[i + 1], fi[i]])
                bm.faces.new([bi[i], bi[i + 1], bo[i + 1], bo[i]])
                bm.faces.new([bo[i], bo[i + 1], fo[i + 1], fo[i]])
        # Top and bottom edges of side strip
        if side > 0:
            bm.faces.new([fi[0], fo[0], bo[0], bi[0]])
            bm.faces.new([fo[-1], fi[-1], bi[-1], bo[-1]])
        else:
            bm.faces.new([fo[0], fi[0], bi[0], bo[0]])
            bm.faces.new([fi[-1], fo[-1], bo[-1], bi[-1]])

    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-3)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = False
    return bm


def _make_torus_ring(
    major_r: float,
    minor_r: float,
    major_segs: int = 28,
    minor_segs: int = 10,
    scale_y: float = 1.0,
    mat: Optional[Matrix] = None,
    normal_axis: str = "Y",
) -> bmesh.types.BMesh:
    """Chunky circular ring facing -Y (or Z)."""
    bm = bmesh.new()
    rings: List[List[bmesh.types.BMVert]] = []
    for i in range(major_segs):
        theta = (2.0 * math.pi * i) / major_segs
        ct, st = math.cos(theta), math.sin(theta)
        ring: List[bmesh.types.BMVert] = []
        for j in range(minor_segs):
            phi = (2.0 * math.pi * j) / minor_segs
            cp, sp = math.cos(phi), math.sin(phi)
            rr = major_r + minor_r * cp
            off = minor_r * sp * scale_y
            if normal_axis == "Y":
                co = Vector((rr * ct, off, rr * st))
            else:
                co = Vector((rr * ct, rr * st, off))
            ring.append(bm.verts.new(co))
        rings.append(ring)

    for i in range(major_segs):
        ni = (i + 1) % major_segs
        for j in range(minor_segs):
            nj = (j + 1) % minor_segs
            bm.faces.new([rings[i][j], rings[ni][j], rings[ni][nj], rings[i][nj]])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if mat is not None:
        bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    for f in bm.faces:
        f.smooth = True
    return bm


def _make_arc_segment(
    inner_r: float,
    outer_r: float,
    depth: float,
    ang_start_deg: float,
    ang_end_deg: float,
    segs: int = 8,
    bevel: float = 0.015,
    mat: Optional[Matrix] = None,
) -> bmesh.types.BMesh:
    """Clean quad-strip curved wedge segment lying in XZ plane, thickness along Y (faces -Y)."""
    bm = bmesh.new()
    half = depth * 0.5
    fi: List[bmesh.types.BMVert] = []
    fo: List[bmesh.types.BMVert] = []
    bi: List[bmesh.types.BMVert] = []
    bo: List[bmesh.types.BMVert] = []
    for i in range(segs + 1):
        a = math.radians(ang_start_deg + (ang_end_deg - ang_start_deg) * (i / segs))
        ca, sa = math.cos(a), math.sin(a)
        fi.append(bm.verts.new(Vector((ca * inner_r, -half, sa * inner_r))))
        fo.append(bm.verts.new(Vector((ca * outer_r, -half, sa * outer_r))))
        bi.append(bm.verts.new(Vector((ca * inner_r, half, sa * inner_r))))
        bo.append(bm.verts.new(Vector((ca * outer_r, half, sa * outer_r))))

    for i in range(segs):
        bm.faces.new([fo[i], fo[i + 1], fi[i + 1], fi[i]])
        bm.faces.new([bo[i + 1], bo[i], bi[i], bi[i + 1]])
        bm.faces.new([fo[i + 1], fo[i], bo[i], bo[i + 1]])
        bm.faces.new([fi[i], fi[i + 1], bi[i + 1], bi[i]])
    bm.faces.new([fi[0], fo[0], bo[0], bi[0]])
    bm.faces.new([fo[-1], fi[-1], bi[-1], bo[-1]])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bevel > 0.0:
        sharp = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > math.radians(40.0)]
        if sharp:
            bmesh.ops.bevel(
                bm,
                geom=sharp,
                offset=min(bevel, depth * 0.30),
                offset_type="OFFSET",
                segments=1,
                profile=0.5,
                affect="EDGES",
                clamp_overlap=True,
            )
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if mat is not None:
        bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    for f in bm.faces:
        f.smooth = True
    return bm


def _make_sand_bulb_half(
    x_dir: float,
    x_neck: float,
    x_end: float,
    r_neck: float,
    r_bulb: float,
    sand_z_frac: float = -0.18,
    segs: int = 16,
) -> bmesh.types.BMesh:
    """Horizontal glass half-bulb volume (for translucent material) or level sand bed inside it."""
    # Glass bulb profile along X from neck to end
    bm = bmesh.new()
    steps = [
        (0.0, r_neck),
        (0.18, r_neck * 1.45),
        (0.45, r_bulb * 0.88),
        (0.75, r_bulb),
        (0.95, r_bulb * 0.94),
        (1.0, r_bulb * 0.80),
    ]
    rings: List[List[bmesh.types.BMVert]] = []
    for t, r in steps:
        xx = x_dir * (x_neck + (x_end - x_neck) * t)
        ring: List[bmesh.types.BMVert] = []
        for s in range(segs):
            a = (2.0 * math.pi * s) / segs
            ring.append(bm.verts.new(Vector((xx, math.cos(a) * r, math.sin(a) * r))))
        rings.append(ring)
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for s in range(segs):
            ns = (s + 1) % segs
            if x_dir > 0:
                bm.faces.new([r0[s], r1[s], r1[ns], r0[ns]])
            else:
                bm.faces.new([r0[s], r0[ns], r1[ns], r1[s]])
    # Cap outer end
    end_c = bm.verts.new(Vector((x_dir * x_end, 0.0, 0.0)))
    for s in range(segs):
        ns = (s + 1) % segs
        if x_dir > 0:
            bm.faces.new([rings[-1][s], end_c, rings[-1][ns]])
        else:
            bm.faces.new([rings[-1][s], rings[-1][ns], end_c])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = True
    return bm


def _make_level_sand(
    x_dir: float,
    x_neck: float,
    x_end: float,
    r_bulb: float,
    level_z: float = -0.11,
) -> bmesh.types.BMesh:
    """Flat-topped horizontal golden sand resting evenly along the bottom half of a horizontal bulb."""
    bm = bmesh.new()
    # Cross-section spans along Y inside bulb radius at height z <= level_z
    n_x = 8
    n_arc = 9
    rings: List[List[bmesh.types.BMVert]] = []
    for ix in range(n_x):
        t = ix / (n_x - 1)
        xx = x_dir * (x_neck + (x_end - x_neck) * t)
        # Approximate bulb radius matching _make_sand_bulb_half
        rr = r_bulb * (0.28 + 0.66 * math.sin(min(1.0, t * 1.15) * math.pi * 0.62))
        rr = max(0.06, min(rr * 0.90, r_bulb * 0.88))
        lz = min(level_z, -0.02)
        if abs(lz) >= rr * 0.92:
            lz = -rr * 0.55
        half_ang = math.acos(max(-0.98, min(0.98, lz / rr)))
        # Arc runs along bottom from (-pi/2 - half_ang_from_bot) to (-pi/2 + half_ang_from_bot)
        ang_bot = math.pi - half_ang  # half_ang measured from +Z down to level_z
        a0 = -math.pi * 0.5 - ang_bot
        a1 = -math.pi * 0.5 + ang_bot
        ring: List[bmesh.types.BMVert] = []
        for ia in range(n_arc):
            u = ia / (n_arc - 1)
            a = a0 + (a1 - a0) * u
            ring.append(bm.verts.new(Vector((xx, math.cos(a) * rr, math.sin(a) * rr))))
        rings.append(ring)

    for ix in range(n_x - 1):
        r0, r1 = rings[ix], rings[ix + 1]
        for ia in range(n_arc - 1):
            bm.faces.new([r0[ia], r0[ia + 1], r1[ia + 1], r1[ia]])
        # Top flat horizontal sand surface!
        bm.faces.new([r0[-1], r0[0], r1[0], r1[-1]])
    # Cap both X ends
    try:
        bm.faces.new(rings[0])
    except ValueError:
        pass
    try:
        bm.faces.new(list(reversed(rings[-1])))
    except ValueError:
        pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = False
    return bm


def _make_glass_material() -> bpy.types.Material:
    """Semi-transparent frosted glass so warm yellow standing sand reads clearly inside."""
    name = "UI_Mat_Glass"
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
    if mat.node_tree is None:
        mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (0.95, 0.96, 0.94, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.16
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.45
    if "Alpha" in bsdf.inputs:
        bsdf.inputs["Alpha"].default_value = 0.24
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


# ---------------------------------------------------------------------------
# Rendering helpers
# ---------------------------------------------------------------------------

def _configure_render(scene: bpy.types.Scene, width: int, height: int, samples: int, engine: str) -> None:
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.color_depth = "8"

    scene.display_settings.display_device = "sRGB"
    try:
        scene.view_settings.view_transform = "Standard"
    except Exception:
        pass
    try:
        scene.view_settings.look = "None"
    except Exception:
        pass
    scene.view_settings.exposure = 0.0
    scene.view_settings.gamma = 1.0

    engines = list(bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items.keys())
    chosen = engine.upper()
    if chosen == "EEVEE":
        if "BLENDER_EEVEE" in engines:
            scene.render.engine = "BLENDER_EEVEE"
        elif "BLENDER_EEVEE_NEXT" in engines:
            scene.render.engine = "BLENDER_EEVEE_NEXT"
        else:
            scene.render.engine = "CYCLES"
    else:
        scene.render.engine = "CYCLES"

    if scene.render.engine == "CYCLES":
        scene.cycles.device = "CPU"
        scene.cycles.samples = samples
        scene.cycles.use_adaptive_sampling = True
        scene.cycles.adaptive_threshold = 0.025
        scene.cycles.use_denoising = False
        scene.cycles.max_bounces = 3
        scene.cycles.diffuse_bounces = 2
        scene.cycles.glossy_bounces = 1
        scene.cycles.transparent_max_bounces = 4
        scene.cycles.transmission_bounces = 2


def _setup_lighting(scene: bpy.types.Scene) -> None:
    """Upper-left front warm sun + soft cool-warm fill matching _scene_reference.png."""
    world = bpy.data.worlds.new("UI_World")
    scene.world = world
    if world.node_tree is None:
        world.use_nodes = True
    wn = world.node_tree.nodes
    wl = world.node_tree.links
    wn.clear()
    w_out = wn.new("ShaderNodeOutputWorld")
    w_bg = wn.new("ShaderNodeBackground")
    w_bg.inputs["Color"].default_value = (0.90, 0.89, 0.86, 1.0)
    w_bg.inputs["Strength"].default_value = 0.58
    wl.new(w_bg.outputs["Background"], w_out.inputs["Surface"])

    # Key sun from upper-left front (-X, -Y, +Z) -> shadows fall lower-right!
    sun_data = bpy.data.lights.new("UI_SunKey", type="SUN")
    sun_data.energy = 2.6
    sun_data.color = (1.0, 0.96, 0.89)
    sun_data.angle = math.radians(11.0)
    sun_obj = bpy.data.objects.new("UI_SunKey", sun_data)
    scene.collection.objects.link(sun_obj)
    sun_from = Vector((-0.52, -0.60, 0.72)).normalized()
    sun_obj.location = sun_from * 10.0
    sun_obj.rotation_euler = (-sun_from).to_track_quat("-Z", "Y").to_euler()

    # Gentle cool fill from upper-right front so creases stay luminous & clean
    fill_data = bpy.data.lights.new("UI_Fill", type="AREA")
    fill_data.energy = 85.0
    fill_data.color = (0.86, 0.92, 1.0)
    fill_data.size = 6.0
    fill_obj = bpy.data.objects.new("UI_Fill", fill_data)
    scene.collection.objects.link(fill_obj)
    fill_from = Vector((0.68, -0.72, 0.35)).normalized()
    fill_obj.location = fill_from * 8.0
    fill_obj.rotation_euler = (-fill_from).to_track_quat("-Z", "Y").to_euler()


def _visible_world_bbox(root: bpy.types.Object, extra_objs: Sequence[bpy.types.Object] = ()) -> Tuple[Vector, Vector]:
    bpy.context.view_layer.update()
    pts: List[Vector] = []
    stack = [root] + list(extra_objs)
    while stack:
        obj = stack.pop()
        if obj.type == "MESH" and not obj.hide_render:
            for corner in obj.bound_box:
                pts.append(obj.matrix_world @ Vector(corner))
        stack.extend(obj.children)
    if not pts:
        return Vector((-0.5, -0.5, -0.5)), Vector((0.5, 0.5, 0.5))
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def _create_ortho_camera(
    scene: bpy.types.Scene,
    bbox_min: Vector,
    bbox_max: Vector,
    width: int,
    height: int,
    tilt_x_deg: float = 0.0,
    yaw_z_deg: float = 0.0,
    margin: float = 1.18,
) -> bpy.types.Object:
    center = (bbox_min + bbox_max) * 0.5
    corners = [
        Vector((x, y, z))
        for x in (bbox_min.x, bbox_max.x)
        for y in (bbox_min.y, bbox_max.y)
        for z in (bbox_min.z, bbox_max.z)
    ]

    el = math.radians(tilt_x_deg)
    az = math.radians(yaw_z_deg)
    cam_dir = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el))).normalized()
    rot_mat = (-cam_dir).to_track_quat("-Z", "Y").to_matrix()

    cam_data = bpy.data.cameras.new("UI_Cam")
    cam_data.type = "ORTHO"
    cam_data.clip_start = 0.1
    cam_data.clip_end = 100.0
    cam_obj = bpy.data.objects.new("UI_Cam", cam_data)
    scene.collection.objects.link(cam_obj)

    span = (bbox_max - bbox_min).length
    dist = max(span * 2.5, 6.0)
    cam_mat = Matrix.Translation(center + cam_dir * dist) @ rot_mat.to_4x4()
    inv_cam = cam_mat.inverted()
    local_pts = [inv_cam @ c for c in corners]
    min_lx = min(p.x for p in local_pts)
    max_lx = max(p.x for p in local_pts)
    min_ly = min(p.y for p in local_pts)
    max_ly = max(p.y for p in local_pts)

    off_x = 0.5 * (min_lx + max_lx)
    off_y = 0.5 * (min_ly + max_ly)
    world_offset = rot_mat @ Vector((off_x, off_y, 0.0))
    cam_obj.location = center + world_offset + cam_dir * dist
    cam_obj.rotation_euler = rot_mat.to_euler()

    ext_x = (max_lx - min_lx) * margin
    ext_y = (max_ly - min_ly) * margin
    aspect = width / max(1.0, float(height))
    if aspect >= 1.0:
        cam_data.ortho_scale = max(ext_x, ext_y * aspect)
    else:
        cam_data.ortho_scale = max(ext_y, ext_x / aspect)

    scene.camera = cam_obj
    return cam_obj


def _render_to(scene: bpy.types.Scene, out_path: str) -> None:
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)


# ---------------------------------------------------------------------------
# Part Builders
# ---------------------------------------------------------------------------

def _add_rivets(pb: kit.PartBuilder, pts_xz: Sequence[Tuple[float, float]], y: float, r: float = 0.032, style: str = "ui_bronze_dark") -> None:
    for rx, rz in pts_xz:
        pb.add(kit.make_sphere(r, u_segments=8, v_segments=5, scale=(1.0, 0.55, 1.0), mat=kit.xform((rx, y, rz))), style)


def build_main_button(state: str = "rest") -> bpy.types.Object:
    """Stretchable main button: bronze seat holds painted teal wood slab.
    Ends carry the detail (bevels, notches, rivets, coin groove); middle is plain.
    States: rest, pressed, chosen, disabled, expensive.
    """
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("button", pivot=(0.0, 0.0, 0.0))

    bw, bh = 3.20, 0.86
    seat_depth = 0.22

    # Outer bronze seat frame as a TRUE hollow 4-rail seat (so pressed teal slab stays visible inside!)
    frame_d = 0.24
    frame_y = 0.04
    rail_t = 0.11
    for sz in (-1.0, 1.0):
        pb.add(
            kit.make_bevel_box((bw + 0.18, frame_d, rail_t), bevel=0.028, segments=2, mat=kit.xform((0.0, frame_y, sz * (bh * 0.5 + rail_t * 0.5 - 0.01)))),
            "ui_bronze",
        )
    # Recessed inner bronze bed sitting behind the pressed wood slab (front face at y = +0.06)
    pb.add(
        kit.make_bevel_box((bw + 0.04, 0.08, bh + 0.04), bevel=0.012, segments=1, mat=kit.xform((0.0, 0.10, 0.0))),
        "ui_bronze_dark",
    )
    # End bronze brackets & rivets (detail belongs at the ENDS so middle stretches cleanly!)
    for side in (-1.0, 1.0):
        ex = side * (bw * 0.5 + 0.04)
        pb.add(
            kit.make_bevel_box((0.18, frame_d + 0.04, bh + 0.22), bevel=0.032, segments=2, mat=kit.xform((ex, frame_y, 0.0))),
            "ui_bronze",
        )
        _add_rivets(pb, [(ex, 0.28), (ex, -0.28)], y=-0.105, r=0.036, style="ui_gold_leaf")

    # Pressed slab sinks 4 dp into its bronze seat frame (frame front face = -0.08; pressed face = -0.045, teal stays visible!)
    if state == "pressed":
        slab_y = 0.010
        slab_z = -0.012
        slab_style = "ui_teal_pressed"
        slab_depth = 0.11
    elif state == "disabled":
        slab_y = -0.055
        slab_z = 0.012
        slab_style = "ui_wood_bare"
        slab_depth = 0.15
    elif state == "chosen":
        slab_y = -0.072
        slab_z = 0.020
        slab_style = "ui_teal_bright"
        slab_depth = 0.17
    else:
        slab_y = -0.068
        slab_z = 0.018
        slab_style = "ui_teal"
        slab_depth = 0.165

    # Main plain wood block face (stretchable middle!)
    pb.add(
        kit.make_bevel_box((bw - 0.10, slab_depth, bh - 0.02), bevel=0.040, segments=2, mat=kit.xform((0.0, slab_y, slab_z))),
        slab_style,
    )

    # Pressed inner shadow strip along the top edge inside the bronze seat lip
    if state == "pressed":
        pb.add(
            kit.make_bevel_box((bw - 0.10, 0.05, 0.075), bevel=0.012, segments=1, mat=kit.xform((0.0, slab_y - slab_depth * 0.5 + 0.004, bh * 0.5 - 0.038))),
            "ui_teal_groove",
        )

    # Subtle lower wood skirt lip visible when raised, gone when pressed!
    if state != "pressed":
        skirt_style = "ui_walnut_dark" if state == "disabled" else "ui_teal_groove"
        pb.add(
            kit.make_bevel_box((bw - 0.14, 0.07, 0.075), bevel=0.015, segments=1, mat=kit.xform((0.0, slab_y + 0.03, slab_z - bh * 0.5 + 0.01))),
            skirt_style,
        )

    # Subtle carved wood end-notches (left/right ends ONLY, never center)
    for side in (-1.0, 1.0):
        nx = side * (bw * 0.5 - 0.24)
        notch_style = "ui_bronze" if state == "chosen" else ("ui_walnut_dark" if state == "disabled" else "ui_teal_groove")
        pb.add(
            kit.make_bevel_box((0.035, 0.04, bh * 0.58), bevel=0.008, segments=1, mat=kit.xform((nx, slab_y - slab_depth * 0.5 + 0.008, slab_z))),
            notch_style,
        )

    if state == "chosen":
        # Raised bronze corner clasps + tiny carved check pip at left end
        for sx in (-1.0, 1.0):
            for sz in (-1.0, 1.0):
                pb.add(
                    kit.make_bevel_box((0.20, 0.06, 0.09), bevel=0.016, segments=1, mat=kit.xform((sx * (bw * 0.5 - 0.16), slab_y - slab_depth * 0.5 - 0.008, slab_z + sz * (bh * 0.5 - 0.05)))),
                    "ui_gold_leaf",
                )
        # Clean right-facing tick mark carved at left end (short \ leg, long / leg)
        vx = -bw * 0.5 + 0.39
        vz = slab_z - 0.065
        chk1 = kit.make_bevel_box((0.14, 0.045, 0.046), bevel=0.008, segments=1, mat=kit.xform((vx - 0.042, slab_y - slab_depth * 0.5 - 0.018, vz + 0.042), (0.0, 45.0, 0.0)))
        chk2 = kit.make_bevel_box((0.25, 0.045, 0.046), bevel=0.008, segments=1, mat=kit.xform((vx + 0.080, slab_y - slab_depth * 0.5 - 0.020, vz + 0.080), (0.0, -45.0, 0.0)))
        pb.add(chk1, "ui_linen_tag")
        pb.add(chk2, "ui_linen_tag")

    if state == "expensive":
        # Empty carved coin groove recessed into right end of the wood slab!
        gx = bw * 0.5 - 0.42
        pb.add(
            kit.make_cylinder(0.20, 0.20, 0.055, segments=18, bevel=0.01, mat=kit.xform((gx, slab_y - slab_depth * 0.5 + 0.005, slab_z), (90.0, 0.0, 0.0))),
            "ui_bronze_dark",
        )
        pb.add(
            kit.make_cylinder(0.165, 0.165, 0.068, segments=18, bevel=0.006, mat=kit.xform((gx, slab_y - slab_depth * 0.5 + 0.015, slab_z), (90.0, 0.0, 0.0))),
            "ui_coin_groove",
        )

    parts.append(pb)
    return kit.finalize_model(f"UI_Btn_Main_{state}", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_round_button(kind: str = "pause") -> bpy.types.Object:
    """Round bronze collar holding a pressed walnut wood disc."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("round_btn", pivot=(0.0, 0.0, 0.0))

    # Bronze outer ring seat
    pb.add(_make_torus_ring(0.46, 0.075, major_segs=28, minor_segs=10, normal_axis="Y"), "ui_bronze")
    # Pressed walnut disc
    pb.add(
        kit.make_cylinder(0.44, 0.42, 0.14, segments=28, bevel=0.028, bevel_segments=2, mat=kit.xform((0.0, -0.02, 0.0), (90.0, 0.0, 0.0))),
        "ui_walnut",
    )
    if kind == "pause":
        for sx in (-0.115, 0.115):
            pb.add(
                kit.make_bevel_box((0.105, 0.06, 0.34), bevel=0.016, segments=1, mat=kit.xform((sx, -0.095, 0.0))),
                "ui_linen",
            )
    else:
        # Back chevron pointing LEFT (<)
        pb.add(
            kit.make_bevel_box((0.28, 0.06, 0.085), bevel=0.014, segments=1, mat=kit.xform((-0.01, -0.095, 0.085), (0.0, -42.0, 0.0))),
            "ui_linen",
        )
        pb.add(
            kit.make_bevel_box((0.28, 0.06, 0.085), bevel=0.014, segments=1, mat=kit.xform((-0.01, -0.097, -0.085), (0.0, 42.0, 0.0))),
            "ui_linen",
        )
    parts.append(pb)
    return kit.finalize_model(f"UI_Btn_{kind}", parts, ao_dist=0.16, ao_rays=16, single_mesh_join=True)


def build_linen_tag_button() -> bpy.types.Object:
    """Small linen shipping tag (danger/secondary button, NEVER teal)."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("tag_btn", pivot=(0.0, 0.0, 0.0))

    outline = [
        (-1.12, 0.0),
        (-0.84, 0.34),
        (1.06, 0.34),
        (1.12, 0.28),
        (1.12, -0.28),
        (1.06, -0.34),
        (-0.84, -0.34),
    ]
    pb.add(kit.make_extruded_plate(outline, thickness=0.065, bevel=0.016, normal_axis="Y", smooth=True), "ui_linen_tag")
    # Small bronze eyelet grommet near pointed left end
    pb.add(_make_torus_ring(0.085, 0.028, major_segs=18, minor_segs=8, normal_axis="Y", mat=kit.xform((-0.84, -0.032, 0.0))), "ui_bronze")
    pb.add(kit.make_cylinder(0.062, 0.062, 0.085, segments=14, mat=kit.xform((-0.84, 0.0, 0.0), (90.0, 0.0, 0.0))), "ui_walnut_dark")
    # Soft rounded twine loop trailing left (20 smooth points, natural cotton drape)
    twine_pts: List[Tuple[float, float, float]] = []
    twine_rads: List[float] = []
    n_tw = 20
    for i in range(n_tw + 1):
        t = i / n_tw
        ang = math.radians(-28.0 + t * (360.0 + 56.0))
        # Teardrop loop anchored at eyelet (-0.88, 0.0), sweeping softly left & slightly down
        rx = 0.19 * (1.0 - 0.18 * math.cos(ang))
        rz = 0.115 * math.sin(ang) - 0.025 * (1.0 - math.cos(ang)) * 0.5
        tx = -1.06 + math.cos(ang) * rx
        ty = -0.015 - 0.008 * math.sin(ang * 2.0)
        tz = rz
        twine_pts.append((tx, ty, tz))
        twine_rads.append(0.019)
    pb.add(kit.make_tapered_tube(twine_pts, twine_rads, segments=8, cap_start=True, cap_end=True), "ui_twine")
    parts.append(pb)
    return kit.finalize_model("UI_Btn_TagLinen", parts, ao_dist=0.14, ao_rays=16, single_mesh_join=True)


def build_strap_switch(on: bool = True) -> bpy.types.Object:
    """Leather strap toggle: buckled taut = ON, unbuckled loose = OFF."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("strap_switch", pivot=(0.0, 0.0, 0.0))

    # Bronze mounting frame plate on trunk wood
    pb.add(kit.make_bevel_box((1.56, 0.08, 0.46), bevel=0.024, segments=2, mat=kit.xform((0.0, 0.04, 0.0))), "ui_bronze")
    # Distinct inlaid surface: green felt when ON, bare wood when OFF!
    pb.add(
        kit.make_bevel_box((1.38, 0.07, 0.34), bevel=0.014, segments=1, mat=kit.xform((0.0, 0.008, 0.0))),
        "ui_felt_on" if on else "ui_wood_bare",
    )
    _add_rivets(pb, [(-0.68, 0.13), (-0.68, -0.13), (0.68, 0.13), (0.68, -0.13)], y=-0.01, r=0.026, style="ui_bronze_dark")

    if on:
        # Taut leather strap buckled cleanly on right
        pb.add(kit.make_bevel_box((1.22, 0.075, 0.25), bevel=0.020, segments=2, mat=kit.xform((-0.02, -0.04, 0.0))), "ui_leather")
        # Bronze square buckle framing right end + tongue pin
        for bx in (0.28, 0.56):
            pb.add(kit.make_bevel_box((0.055, 0.11, 0.34), bevel=0.012, segments=1, mat=kit.xform((bx, -0.06, 0.0))), "ui_gold_leaf")
        for bz in (0.145, -0.145):
            pb.add(kit.make_bevel_box((0.32, 0.11, 0.055), bevel=0.012, segments=1, mat=kit.xform((0.42, -0.06, bz))), "ui_gold_leaf")
        pb.add(kit.make_cylinder(0.020, 0.016, 0.22, segments=8, mat=kit.xform((0.39, -0.09, 0.0), (0.0, 90.0, 0.0))), "ui_gold_leaf")
        # Keeper leather loop
        pb.add(kit.make_bevel_box((0.075, 0.105, 0.29), bevel=0.012, segments=1, mat=kit.xform((0.04, -0.05, 0.0))), "ui_leather_dark")
        # Brass notch holes on left
        for hx in (-0.38, -0.22):
            pb.add(kit.make_cylinder(0.028, 0.028, 0.09, segments=10, mat=kit.xform((hx, -0.045, 0.0), (90.0, 0.0, 0.0))), "ui_walnut_dark")
    else:
        # Fixed left strap anchor + loose unbuckled strap drooping down-left!
        pb.add(kit.make_bevel_box((0.42, 0.075, 0.25), bevel=0.020, segments=2, mat=kit.xform((-0.44, -0.04, 0.0))), "ui_leather")
        pts = [
            (-0.24, -0.04, 0.0),
            (-0.02, -0.08, -0.05),
            (0.14, -0.13, -0.17),
            (0.20, -0.16, -0.32),
        ]
        pb.add(kit.make_tapered_tube(pts, [(0.115, 0.038), (0.112, 0.036), (0.108, 0.035), (0.095, 0.032)], segments=8), "ui_leather_soft")
        # Open empty bronze buckle resting right
        for bx in (0.28, 0.56):
            pb.add(kit.make_bevel_box((0.055, 0.10, 0.34), bevel=0.012, segments=1, mat=kit.xform((bx, -0.055, 0.0))), "ui_bronze")
        for bz in (0.145, -0.145):
            pb.add(kit.make_bevel_box((0.32, 0.10, 0.055), bevel=0.012, segments=1, mat=kit.xform((0.42, -0.055, bz))), "ui_bronze")
        pb.add(kit.make_cylinder(0.018, 0.014, 0.20, segments=8, mat=kit.xform((0.36, -0.09, -0.05), (0.0, 118.0, 0.0))), "ui_bronze_dark")
    parts.append(pb)
    return kit.finalize_model(f"UI_Switch_Strap_{'on' if on else 'off'}", parts, ao_dist=0.14, ao_rays=16, single_mesh_join=True)


def build_wax_tag(back_gold: bool = False) -> bpy.types.Object:
    """Hanging travel seal wax tag (3:1 wide): red wax front, gold leaf back when chosen."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("wax_tag", pivot=(0.0, 0.0, 0.0))

    # Wide rounded hexagonal wax slab sized for one-line "Português (Brasil)" at 13 dp
    pts = [
        (-1.02, 0.20),
        (-0.82, 0.34),
        (0.82, 0.34),
        (1.02, 0.20),
        (1.02, -0.20),
        (0.82, -0.34),
        (-0.82, -0.34),
        (-1.02, -0.20),
    ]
    main_style = "ui_gold_leaf" if back_gold else "ui_wax_red"
    rim_style = "ui_bronze" if back_gold else "ui_wax_dark"
    pb.add(kit.make_extruded_plate(pts, thickness=0.09, bevel=0.026, normal_axis="Y", smooth=True), rim_style)
    inner_pts = [(x * 0.90, y * 0.84) for x, y in pts]
    pb.add(kit.make_extruded_plate(inner_pts, thickness=0.055, bevel=0.016, normal_axis="Y", smooth=True, mat=kit.xform((0.0, -0.032, 0.0))), main_style)
    # Small bronze ring loop at top
    pb.add(_make_torus_ring(0.075, 0.022, major_segs=16, minor_segs=8, normal_axis="Y", mat=kit.xform((0.0, -0.01, 0.38))), "ui_bronze")
    parts.append(pb)
    return kit.finalize_model(f"UI_WaxTag_{'back' if back_gold else 'front'}", parts, ao_dist=0.12, ao_rays=16, single_mesh_join=True)


def build_health_bar() -> bpy.types.Object:
    """54 x 8 dp modelled health bar track: dark walnut trough with thin crisp linen rim."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("health_bar", pivot=(0.0, 0.0, 0.0))

    bw, bh = 2.70, 0.40
    # Outer thin crisp linen edge rim (ensures >3:1 contrast on grass, stone tile, and base!)
    pb.add(kit.make_bevel_box((bw, 0.07, bh), bevel=0.032, segments=1, mat=kit.xform((0.0, 0.02, 0.0))), "ui_linen_tag")
    # Dark walnut recessed inner track (fill cream/wax red overlays inside this track in HTML)
    pb.add(kit.make_bevel_box((bw - 0.12, 0.08, bh - 0.11), bevel=0.018, segments=1, mat=kit.xform((0.0, -0.015, 0.0))), "ui_health_track")
    parts.append(pb)
    return kit.finalize_model("UI_HealthBar", parts, ao_dist=0.08, ao_rays=12, single_mesh_join=True)


def build_scene_table() -> bpy.types.Object:
    """1080 x 2340 full-bleed walnut war table seen from above (XZ plane facing -Y).

    Pure calm low-contrast walnut planks with no loose shared props (each screen
    places its own single border prop_* part).
    """
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("scene_table", pivot=(0.0, 0.0, 0.0))

    tw, th = 4.60, 9.967
    # Oversized backing plank layer so zero gap shows at frame edges
    pb.add(kit.make_bevel_box((tw + 0.60, 0.20, th + 0.60), bevel=0.0, segments=0, mat=kit.xform((0.0, 0.12, 0.0)), smooth=False), "ui_table_seam")

    # 5 long vertical walnut planks with subtle low-contrast hue steps & crisp plank seams
    plank_defs = [
        (-1.86, 0.88, "ui_table_b"),
        (-0.94, 0.90, "ui_table_a"),
        (0.00, 0.92, "ui_table_c"),
        (0.94, 0.90, "ui_table_a"),
        (1.86, 0.88, "ui_table_b"),
    ]
    for px, pw, style in plank_defs:
        pb.add(
            kit.make_bevel_box((pw, 0.14, th + 0.40), bevel=0.018, segments=1, mat=kit.xform((px, 0.04, 0.0)), smooth=False),
            style,
        )

    # Subtle worn lighter chamfered edge along the very bottom of the table
    pb.add(
        kit.make_bevel_box((tw + 0.30, 0.16, 0.30), bevel=0.055, segments=2, mat=kit.xform((0.0, 0.02, -th * 0.5 + 0.10)), smooth=True),
        "ui_table_worn",
    )

    parts.append(pb)
    return kit.finalize_model("UI_Scene_Table", parts, ao_dist=0.18, ao_rays=12, single_mesh_join=True)


# ---------------------------------------------------------------------------
# Per-screen matte border props (Item 3: not tappable-looking)
# ---------------------------------------------------------------------------

def build_prop(name: str) -> bpy.types.Object:
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder(f"prop_{name}", pivot=(0.0, 0.0, 0.0))

    if name == "compass":
        # Small aged matte pocket compass
        pb.add(kit.make_cylinder(0.46, 0.46, 0.12, segments=24, bevel=0.02, mat=kit.xform((0.0, 0.0, 0.0), (90.0, 0.0, 0.0))), "ui_prop_bronze")
        pb.add(kit.make_cylinder(0.36, 0.36, 0.13, segments=24, mat=kit.xform((0.0, -0.01, 0.0), (90.0, 0.0, 0.0))), "ui_linen_warm")
        pb.add(kit.make_extruded_plate([(0.0, 0.28), (0.065, 0.0), (-0.065, 0.0)], thickness=0.025, bevel=0.004, normal_axis="Y", mat=kit.xform((0.0, -0.085, 0.0), (0.0, -34.0, 0.0))), "ui_wax_dark")
        pb.add(kit.make_extruded_plate([(0.0, -0.28), (0.065, 0.0), (-0.065, 0.0)], thickness=0.025, bevel=0.004, normal_axis="Y", mat=kit.xform((0.0, -0.085, 0.0), (0.0, -34.0, 0.0))), "ui_ink")
        pb.add(kit.make_sphere(0.052, u_segments=8, v_segments=5, mat=kit.xform((0.0, -0.095, 0.0))), "ui_prop_bronze")
        pb.add(_make_torus_ring(0.10, 0.024, major_segs=16, minor_segs=6, normal_axis="Y", mat=kit.xform((0.0, 0.0, 0.54))), "ui_prop_bronze")

    elif name == "spyglass":
        # Folding matte leather-and-bronze spyglass lying diagonally
        rot = kit.xform((0.0, 0.0, 0.0), (0.0, -14.0, 0.0))
        pb.add(kit.make_cylinder(0.18, 0.15, 0.72, segments=16, bevel=0.016, mat=rot @ kit.xform((0.46, 0.0, 0.0), (0.0, 90.0, 0.0))), "ui_leather_dark")
        pb.add(kit.make_cylinder(0.20, 0.20, 0.10, segments=16, bevel=0.012, mat=rot @ kit.xform((0.84, 0.0, 0.0), (0.0, 90.0, 0.0))), "ui_prop_bronze")
        pb.add(kit.make_cylinder(0.14, 0.12, 0.62, segments=16, bevel=0.014, mat=rot @ kit.xform((-0.14, 0.0, 0.0), (0.0, 90.0, 0.0))), "ui_prop_bronze")
        pb.add(kit.make_cylinder(0.10, 0.085, 0.50, segments=16, bevel=0.012, mat=rot @ kit.xform((-0.64, 0.0, 0.0), (0.0, 90.0, 0.0))), "ui_leather_dark")
        pb.add(kit.make_cylinder(0.115, 0.115, 0.08, segments=16, mat=rot @ kit.xform((-0.90, 0.0, 0.0), (0.0, 90.0, 0.0))), "ui_prop_bronze")
        pb.add(kit.make_cylinder(0.15, 0.15, 0.04, segments=14, mat=rot @ kit.xform((0.89, 0.0, 0.0), (0.0, 90.0, 0.0))), "ui_slate")

    elif name == "felt_cloth":
        # Small softly folded square of matte green felt cloth
        pb.add(kit.make_bevel_box((1.16, 0.06, 0.86), bevel=0.024, segments=2, mat=kit.xform((0.0, 0.03, 0.0), (0.0, 8.0, 0.0))), "ui_felt_recess")
        pb.add(kit.make_bevel_box((1.06, 0.055, 0.72), bevel=0.022, segments=2, mat=kit.xform((-0.05, -0.025, 0.06), (0.0, 14.0, 0.0))), "ui_felt")
        # Subtle turned corner fold
        fold = [(0.18, 0.36), (0.48, 0.36), (0.48, 0.08)]
        pb.add(kit.make_extruded_plate(fold, thickness=0.045, bevel=0.012, normal_axis="Y", mat=kit.xform((-0.05, -0.068, 0.06), (0.0, 14.0, 0.0))), "ui_table_worn")

    elif name == "oil_can":
        # Tiny matte iron thumb oil can with long tapered spout
        body_prof = [
            (0.0, -0.34),
            (0.38, -0.34),
            (0.40, -0.26),
            (0.34, 0.02),
            (0.14, 0.14),
            (0.11, 0.22),
            (0.0, 0.22),
        ]
        pb.add(kit.make_lathe(body_prof, segments=20, smooth=True, sharp_angle_deg=50.0, mat=kit.xform((-0.14, 0.0, -0.04))), "ui_prop_iron")
        pb.add(kit.make_cylinder(0.125, 0.125, 0.07, segments=14, mat=kit.xform((-0.14, 0.0, 0.20))), "ui_prop_bronze")
        spout_pts = [(-0.14, 0.0, 0.24), (-0.02, 0.0, 0.42), (0.28, 0.0, 0.62), (0.48, 0.0, 0.72)]
        pb.add(kit.make_tapered_tube(spout_pts, [0.068, 0.048, 0.028, 0.016], segments=10), "ui_prop_bronze")
        # Small curved ear handle on left side
        hdl_pts = [(-0.46, 0.0, 0.02), (-0.64, 0.0, -0.04), (-0.64, 0.0, -0.24), (-0.50, 0.0, -0.30)]
        pb.add(kit.make_tapered_tube(hdl_pts, [0.032, 0.030, 0.030, 0.032], segments=8), "ui_prop_iron")

    elif name == "quill_ink":
        # Small matte ceramic ink pot + resting feather quill
        pot_prof = [
            (0.0, -0.38),
            (0.34, -0.38),
            (0.38, -0.20),
            (0.34, 0.02),
            (0.20, 0.10),
            (0.22, 0.20),
            (0.17, 0.22),
            (0.14, 0.14),
            (0.0, 0.14),
        ]
        pb.add(kit.make_lathe(pot_prof, segments=20, smooth=True, sharp_angle_deg=48.0, mat=kit.xform((-0.26, 0.0, -0.06))), "ui_slate")
        pb.add(kit.make_cylinder(0.14, 0.14, 0.05, segments=14, mat=kit.xform((-0.26, 0.0, 0.12))), "ui_ink")
        # Quill shaft leaning diagonally up-right out of the ink pot
        shaft = [(-0.24, -0.02, 0.12), (-0.02, -0.04, 0.36), (0.28, -0.02, 0.62), (0.58, 0.0, 0.80)]
        pb.add(kit.make_tapered_tube(shaft, [0.018, 0.024, 0.020, 0.010], segments=7), "ui_walnut_dark")
        feather_pts = [
            (-0.02, 0.0), (0.14, 0.20), (0.38, 0.30), (0.58, 0.22), (0.48, 0.06), (0.24, -0.04)
        ]
        pb.add(kit.make_extruded_plate(feather_pts, thickness=0.032, bevel=0.008, normal_axis="Y", mat=kit.xform((0.02, -0.02, 0.42), (0.0, -28.0, 0.0))), "ui_linen_warm")

    elif name == "coins":
        # 4 matte scattered worn coins lying flat on the walnut table
        specs = [
            ((-0.34, 0.0, 0.16), 0.22, (88.0, 0.0, 0.0), "ui_prop_bronze"),
            ((0.12, -0.02, 0.24), 0.20, (88.0, 0.0, 0.0), "ui_coin"),
            ((-0.02, -0.04, -0.18), 0.22, (84.0, 6.0, 0.0), "ui_prop_bronze"),
            ((0.34, -0.08, -0.08), 0.21, (82.0, -8.0, 0.0), "ui_coin"),
        ]
        for loc, r, rot, st in specs:
            pb.add(kit.make_cylinder(r, r, 0.055, segments=20, bevel=0.01, mat=kit.xform(loc, rot)), st)

    elif name == "crowbar":
        # Matte iron flat crate pry-bar with forked curved claw
        bar_pts = [
            (-0.78, 0.0, -0.18),
            (-0.20, 0.0, -0.04),
            (0.46, 0.0, 0.12),
            (0.72, -0.04, 0.26),
            (0.78, -0.08, 0.44),
        ]
        pb.add(kit.make_tapered_tube(bar_pts, [(0.068, 0.040), (0.064, 0.040), (0.062, 0.042), (0.072, 0.038), (0.092, 0.026)], segments=8), "ui_prop_iron")
        # Forked claw notches
        pb.add(kit.make_bevel_box((0.12, 0.05, 0.16), bevel=0.01, segments=1, mat=kit.xform((-0.82, -0.01, -0.22), (0.0, 68.0, 0.0))), "ui_prop_iron")

    elif name == "weights":
        # Pair of matte bronze apothecary balance weights with knob tops
        for wx, wz, rad, h in ((-0.26, -0.06, 0.26, 0.44), (0.28, -0.12, 0.19, 0.34)):
            prof = [
                (0.0, -h * 0.5),
                (rad, -h * 0.5),
                (rad * 0.94, h * 0.32),
                (rad * 0.58, h * 0.40),
                (rad * 0.32, h * 0.46),
                (rad * 0.42, h * 0.62),
                (rad * 0.28, h * 0.74),
                (0.0, h * 0.76),
            ]
            pb.add(kit.make_lathe(prof, segments=20, smooth=True, sharp_angle_deg=48.0, mat=kit.xform((wx, 0.0, wz))), "ui_prop_bronze")
    else:
        raise ValueError(f"Unknown prop: {name}")

    parts.append(pb)
    return kit.finalize_model(f"UI_Prop_{name}", parts, ao_dist=0.14, ao_rays=12, single_mesh_join=True)


# ---------------------------------------------------------------------------
# Scout cloth pennants & bronze holder (Item 2)
# ---------------------------------------------------------------------------

def _make_swallowtail_cloth(width: float, height: float, notch: float, thickness: float = 0.048) -> bmesh.types.BMesh:
    n_rows = 7
    n_cols = 9
    rows = []
    for r in range(n_rows):
        v = r / (n_rows - 1)  # 0 top -> 1 bottom
        row = []
        for c in range(n_cols):
            u = (c / (n_cols - 1)) * 2.0 - 1.0
            x = u * (width * 0.5)
            z_bot = -height + (1.0 - abs(u)) * notch
            z = v * z_bot
            # Gentle cloth ripples fading down from crossbar (real hanging fabric!)
            wave = math.sin(u * math.pi * 2.0) * 0.045 * (0.25 + 0.75 * v) + math.cos(u * math.pi * 1.0) * 0.03 * v
            row.append((x, -wave, z))
        rows.append(row)
    return kit.make_bent_ribbon(rows, thickness=thickness, smooth=True)


def build_pennant(faction: str = "ember") -> bpy.types.Object:
    """Real rippled cloth scout pennant with wooden staff, bronze crossbar, and sculpted cream emblem."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder(f"pennant_{faction}", pivot=(0.0, 0.0, 0.0))

    cloth_style = {"ember": "ui_ember", "frost": "ui_frost", "grove": "ui_grove"}[faction]
    # Vertical wooden staff pole + bronze finial
    pb.add(kit.make_cylinder(0.068, 0.058, 2.48, segments=12, mat=kit.xform((0.0, 0.06, -0.02))), "ui_walnut")
    pb.add(kit.make_cylinder(0.088, 0.088, 0.09, segments=12, bevel=0.014, mat=kit.xform((0.0, 0.06, 1.18))), "ui_bronze")
    pb.add(kit.make_sphere(0.115, u_segments=12, v_segments=8, mat=kit.xform((0.0, 0.06, 1.32))), "ui_gold_leaf")

    # Bronze horizontal crossbar + finials + hanging rings
    pb.add(kit.make_cylinder(0.056, 0.056, 1.62, segments=12, mat=kit.xform((0.0, 0.0, 0.96), (0.0, 90.0, 0.0))), "ui_bronze")
    for sx in (-0.84, 0.84):
        pb.add(kit.make_sphere(0.082, u_segments=10, v_segments=6, mat=kit.xform((sx, 0.0, 0.96))), "ui_gold_leaf")
    for rx in (-0.54, 0.0, 0.54):
        pb.add(_make_torus_ring(0.072, 0.020, major_segs=14, minor_segs=8, normal_axis="Y", mat=kit.xform((rx, -0.01, 0.93))), "ui_gold_leaf")

    # Rippled hanging swallowtail cloth attached directly under crossbar
    cloth_bm = _make_swallowtail_cloth(1.36, 1.56, 0.42, thickness=0.052)
    bmesh.ops.transform(cloth_bm, matrix=kit.xform((0.0, 0.0, 0.90)), verts=cloth_bm.verts)
    pb.add(cloth_bm, cloth_style)
    # Stitched top hem sleeve
    pb.add(kit.make_bevel_box((1.38, 0.095, 0.11), bevel=0.018, segments=1, mat=kit.xform((0.0, 0.0, 0.88))), cloth_style)

    # Raised cream sculpted faction emblem on the front face
    ey = -0.068
    ez = 0.24
    if faction == "ember":
        flame_out = [(0.0, 0.36), (0.16, 0.10), (0.24, -0.08), (0.16, -0.28), (0.0, -0.32), (-0.16, -0.28), (-0.24, -0.08), (-0.16, 0.10)]
        pb.add(kit.make_extruded_plate(flame_out, thickness=0.048, bevel=0.012, normal_axis="Y", smooth=True, mat=kit.xform((0.0, ey, ez))), "ui_linen_tag")
    elif faction == "frost":
        for i in range(3):
            pb.add(kit.make_bevel_box((0.095, 0.046 + i * 0.004, 0.68), bevel=0.012, segments=1, mat=kit.xform((0.0, ey, ez), (0.0, i * 60.0, 0.0))), "ui_linen_tag")
        pb.add(kit.make_extruded_plate([(0.0, 0.18), (0.13, 0.0), (0.0, -0.18), (-0.13, 0.0)], thickness=0.056, bevel=0.010, normal_axis="Y", mat=kit.xform((0.0, ey - 0.01, ez))), "ui_linen_tag")
    else:
        pb.add(kit.make_leaf(length=0.64, width=0.38, thickness=0.048, arch=0.02, mat=kit.xform((0.0, ey, ez - 0.30))), "ui_linen_tag")
        pb.add(kit.make_cylinder(0.020, 0.012, 0.44, segments=6, mat=kit.xform((0.0, ey - 0.028, ez - 0.06))), "ui_grove_dark")

    parts.append(pb)
    return kit.finalize_model(f"UI_Pennant_{faction}", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_pennant_furled() -> bpy.types.Object:
    """Furled locked Grove cloth pennant wrapped tightly around its wooden staff with twine cord."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("pennant_furled", pivot=(0.0, 0.0, 0.0))

    pb.add(kit.make_cylinder(0.064, 0.056, 2.38, segments=12, mat=kit.xform((0.0, 0.0, 0.0))), "ui_walnut")
    pb.add(kit.make_sphere(0.10, u_segments=10, v_segments=6, mat=kit.xform((0.0, 0.0, 1.24))), "ui_bronze")
    # Pleated furled cloth cylinder wrapped loosely around pole
    prof = [
        (0.0, -0.66),
        (0.16, -0.66),
        (0.24, -0.44),
        (0.22, -0.06),
        (0.14, 0.06),  # cinch waist where twine binds it!
        (0.25, 0.24),
        (0.28, 0.64),
        (0.20, 0.90),
        (0.08, 0.98),
    ]
    pb.add(kit.make_lathe(prof, segments=24, smooth=True, scallop_amp=0.075, scallop_freq=6, mat=kit.xform((0.0, 0.0, 0.0))), "ui_grove")
    # Double twine cord cinching the furled pennant cleanly at z = 0.06
    for dz in (0.04, 0.09):
        pb.add(_make_torus_ring(0.155, 0.028, major_segs=20, minor_segs=8, normal_axis="Z", mat=kit.xform((0.0, 0.0, dz))), "ui_twine")
    # Small twine tie tails drooping right
    pb.add(kit.make_tapered_tube([(0.12, -0.11, 0.06), (0.20, -0.16, -0.08), (0.22, -0.18, -0.26)], [0.024, 0.020, 0.015], segments=6), "ui_twine")
    pb.add(kit.make_tapered_tube([(0.10, -0.13, 0.06), (0.14, -0.18, -0.12), (0.12, -0.20, -0.30)], [0.024, 0.020, 0.015], segments=6), "ui_twine")
    parts.append(pb)
    return kit.finalize_model("UI_Pennant_furled", parts, ao_dist=0.16, ao_rays=16, single_mesh_join=True)


def build_pennant_holder() -> bpy.types.Object:
    """Heavy cast-bronze pedestal socket stand holding the chosen scout pennant."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("pennant_holder", pivot=(0.0, 0.0, 0.0))

    prof = [
        (0.0, 0.0),
        (0.70, 0.0),
        (0.74, 0.08),
        (0.62, 0.22),
        (0.36, 0.28),
        (0.28, 0.44),
        (0.24, 0.56),
        (0.16, 0.56),
        (0.14, 0.34),
        (0.0, 0.34),
    ]
    pb.add(kit.make_lathe(prof, segments=24, smooth=True, sharp_angle_deg=50.0), "ui_bronze")
    pb.add(_make_torus_ring(0.25, 0.042, major_segs=24, minor_segs=8, normal_axis="Z", mat=kit.xform((0.0, 0.0, 0.54))), "ui_gold_leaf")
    for ang_deg in (30.0, 150.0, 270.0):
        ang = math.radians(ang_deg)
        pb.add(kit.make_sphere(0.055, u_segments=8, v_segments=5, mat=kit.xform((math.cos(ang) * 0.56, math.sin(ang) * 0.56, 0.22))), "ui_bronze_dark")
    parts.append(pb)
    return kit.finalize_model("UI_Pennant_holder", parts, ao_dist=0.16, ao_rays=16, single_mesh_join=True)


# ---------------------------------------------------------------------------
# 16 Containers of UI_MOMENTS.csv
# ---------------------------------------------------------------------------

def build_container_tray_drawer() -> bpy.types.Object:
    """hud_draft: slim walnut quartermaster drawer sitting below the two bench tiles.
    Top rail is plain walnut so drawings.html fits a closed-end groove exactly to the coin count.
    """
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("tray_drawer", pivot=(0.0, 0.0, 0.0))

    w, h, d = 5.60, 1.56, 0.38
    # Main walnut tray box
    pb.add(kit.make_bevel_box((w, d, h), bevel=0.055, segments=2, mat=kit.xform((0.0, 0.12, 0.0))), "ui_walnut")
    # Dark interior recessed well
    pb.add(kit.make_bevel_box((w - 0.28, 0.22, h - 0.22), bevel=0.036, segments=1, mat=kit.xform((0.0, 0.02, 0.03))), "ui_walnut_dark")
    # Thick bottom front drawer lip
    pb.add(kit.make_bevel_box((w + 0.06, 0.20, 0.22), bevel=0.030, segments=2, mat=kit.xform((0.0, -0.02, -h * 0.5 + 0.10))), "ui_walnut_warm")
    # Closed solid bronze corner clamps
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            pb.add(
                kit.make_bevel_box((0.38, 0.44, 0.14), bevel=0.020, segments=1, mat=kit.xform((sx * (w * 0.5 - 0.12), 0.06, sz * (h * 0.5 - 0.04)))),
                "ui_bronze",
            )
            pb.add(
                kit.make_bevel_box((0.14, 0.44, 0.36), bevel=0.020, segments=1, mat=kit.xform((sx * (w * 0.5 - 0.04), 0.06, sz * (h * 0.5 - 0.11)))),
                "ui_bronze",
            )
            pb.add(
                kit.make_bevel_box((0.24, 0.46, 0.24), bevel=0.020, segments=1, mat=kit.xform((sx * (w * 0.5 - 0.06), 0.06, sz * (h * 0.5 - 0.06)))),
                "ui_bronze",
            )
            _add_rivets(pb, [(sx * (w * 0.5 - 0.08), sz * (h * 0.5 - 0.08))], y=-0.175, r=0.030, style="ui_gold_leaf")
    # 3 linen recruit pad recesses inside drawer (quiet plain surface for models)
    for px in (-1.70, 0.0, 1.70):
        pb.add(kit.make_bevel_box((1.48, 0.065, 0.90), bevel=0.024, segments=2, mat=kit.xform((px, -0.04, -0.10))), "ui_linen_warm")
    # Thin wooden dividers between pads
    for dx in (-0.85, 0.85):
        pb.add(kit.make_bevel_box((0.09, 0.22, 0.94), bevel=0.018, segments=1, mat=kit.xform((dx, -0.02, -0.10))), "ui_walnut")
    parts.append(pb)
    return kit.finalize_model("UI_Container_TrayDrawer", parts, ao_dist=0.20, ao_rays=16, single_mesh_join=True)


def build_container_battle_banner() -> bpy.types.Object:
    """hud_field: linen banner strung between two wooden poles with round notches at tips."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("battle_banner", pivot=(0.0, 0.0, 0.0))

    # Two sturdy vertical wooden poles at left & right with carved tip notches
    for side in (-1.0, 1.0):
        px = side * 2.28
        pb.add(kit.make_cylinder(0.085, 0.075, 1.56, segments=10, mat=kit.xform((px, 0.0, -0.06))), "ui_walnut")
        # Bronze spear collar holding rope
        pb.add(kit.make_cylinder(0.105, 0.105, 0.12, segments=10, mat=kit.xform((px, 0.0, 0.30))), "ui_bronze")
        pb.add(kit.make_cylinder(0.105, 0.105, 0.12, segments=10, mat=kit.xform((px, 0.0, -0.34))), "ui_bronze")
        # 3 carved notch rings near pole tip (one falls away each round!)
        for nz in (0.48, 0.60, 0.72):
            pb.add(kit.make_cylinder(0.095, 0.095, 0.065, segments=10, bevel=0.01, mat=kit.xform((px, 0.0, nz))), "ui_gold_leaf")
        pb.add(kit.make_sphere(0.105, u_segments=10, v_segments=6, mat=kit.xform((px, 0.0, 0.84))), "ui_bronze")

    # Tension cord ropes connecting poles to linen banner
    for sz in (0.30, -0.34):
        pb.add(kit.make_cylinder(0.025, 0.025, 0.44, segments=8, mat=kit.xform((-2.06, 0.0, sz), (0.0, 90.0, 0.0))), "ui_twine")
        pb.add(kit.make_cylinder(0.025, 0.025, 0.44, segments=8, mat=kit.xform((2.06, 0.0, sz), (0.0, 90.0, 0.0))), "ui_twine")

    # Gently curved horizontal linen cloth banner (plain middle for readable text!)
    rows = []
    for r in range(3):
        z = 0.38 - r * 0.40
        row = []
        for c in range(7):
            u = (c / 6.0) * 2.0 - 1.0
            x = u * 1.92
            y = -0.04 + 0.07 * math.sin(u * math.pi * 0.5) * 0.0 + 0.04 * (u * u)
            sag = -0.03 * (1.0 - u * u) if r == 0 else (0.02 * (1.0 - u * u) if r == 2 else 0.0)
            row.append((x, y, z + sag))
        rows.append(row)
    pb.add(kit.make_bent_ribbon(rows, thickness=0.055), "ui_linen")

    # Bronze grommet rings holding the banner corners
    for sx in (-1.82, 1.82):
        for sz in (0.30, -0.34):
            pb.add(_make_torus_ring(0.062, 0.020, major_segs=14, minor_segs=8, normal_axis="Y", mat=kit.xform((sx, -0.015, sz))), "ui_bronze")
    parts.append(pb)
    return kit.finalize_model("UI_Container_BattleBanner", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_container_seal_ring_and_segments(part: str = "ring") -> bpy.types.Object:
    """hud_siege: bronze seal ring on the gate + 8 separate wax segments aligned identically."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("seal", pivot=(0.0, 0.0, 0.0))

    # Build ring (visible when part == 'ring'; hidden placeholder when rendering segments so bbox aligns!)
    ring_hidden = (part != "ring")
    if not ring_hidden:
        # Outer chunky bronze ring
        pb.add(_make_torus_ring(1.06, 0.095, major_segs=32, minor_segs=12, normal_axis="Y"), "ui_bronze")
        # Inner bronze bezel holding central linen disc
        pb.add(_make_torus_ring(0.62, 0.065, major_segs=28, minor_segs=10, normal_axis="Y"), "ui_bronze_dark")
        # Plain linen emblem disc inside ring
        pb.add(kit.make_cylinder(0.60, 0.60, 0.075, segments=28, bevel=0.012, mat=kit.xform((0.0, 0.02, 0.0), (90.0, 0.0, 0.0))), "ui_linen")
        # Pale stone recessed backing behind wax segment track (strong contrast vs wax red!)
        pb.add(kit.make_cylinder(1.03, 1.03, 0.065, segments=32, bevel=0.008, mat=kit.xform((0.0, 0.055, 0.0), (90.0, 0.0, 0.0))), "ui_stone_pale")
        # 8 tiny bronze divider fins between wax sockets
        for i in range(8):
            ang = math.radians(i * 45.0)
            cx = math.cos(ang) * 0.84
            cz = math.sin(ang) * 0.84
            pb.add(
                kit.make_bevel_box((0.36, 0.14, 0.036), bevel=0.008, segments=1, mat=kit.xform((cx, -0.02, cz), (0.0, -i * 45.0, 0.0))),
                "ui_bronze",
            )
    else:
        idx = int(part.split("_")[-1])
        a0 = idx * 45.0 + 3.2
        a1 = (idx + 1) * 45.0 - 3.2
        pb.add(_make_arc_segment(0.68, 0.99, 0.135, a0, a1, segs=7, bevel=0.022, mat=kit.xform((0.0, -0.045, 0.0))), "ui_wax_bright")

    parts.append(pb)
    return kit.finalize_model(f"UI_Seal_{part}", parts, ao_dist=0.16, ao_rays=16, single_mesh_join=True)


def build_container_map_cloth() -> bpy.types.Object:
    """map: Nia's full-width rolled-out linen campaign map cloth with wooden rollers & bronze nails."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("map_cloth", pivot=(0.0, 0.0, 0.0))

    # Full-width flat rolled-out linen cloth sheet (soft undulating edges, plain center for thread + forts)
    rows = []
    for r in range(7):
        v = (r / 6.0) * 2.0 - 1.0
        z = v * 3.12
        row = []
        for c in range(7):
            u = (c / 6.0) * 2.0 - 1.0
            x = u * 2.22
            y = 0.025 * math.cos(u * 2.2) * math.cos(v * 1.4)
            row.append((x, y, z))
        rows.append(row)
    pb.add(kit.make_bent_ribbon(rows, thickness=0.045), "ui_linen")

    # Top wooden scroll dowel + bronze end caps (bottom hangs as a stitched hem over the table edge!)
    pb.add(kit.make_cylinder(0.155, 0.155, 4.52, segments=16, mat=kit.xform((0.0, -0.04, 3.14), (0.0, 90.0, 0.0))), "ui_linen_warm")
    pb.add(kit.make_cylinder(0.080, 0.080, 4.74, segments=12, mat=kit.xform((0.0, -0.04, 3.14), (0.0, 90.0, 0.0))), "ui_walnut")
    for sx in (-2.38, 2.38):
        pb.add(kit.make_sphere(0.10, u_segments=10, v_segments=6, mat=kit.xform((sx, -0.04, 3.14))), "ui_bronze")

    # Hanging stitched bottom cloth hem draping over the walnut table edge
    pb.add(kit.make_bevel_box((4.48, 0.095, 0.24), bevel=0.024, segments=1, mat=kit.xform((0.0, -0.025, -3.14))), "ui_linen_warm")
    pb.add(kit.make_bevel_box((4.46, 0.105, 0.055), bevel=0.010, segments=1, mat=kit.xform((0.0, -0.032, -3.06))), "ui_teal")

    # 2 bronze top corner map nails holding the cloth flat (bottom corners drape freely)
    for sx in (-2.04, 2.04):
        pb.add(kit.make_cylinder(0.075, 0.064, 0.058, segments=12, bevel=0.012, mat=kit.xform((sx, -0.055, 2.76), (90.0, 0.0, 0.0))), "ui_bronze")
        pb.add(kit.make_sphere(0.042, u_segments=8, v_segments=5, mat=kit.xform((sx, -0.086, 2.76))), "ui_gold_leaf")
    parts.append(pb)
    return kit.finalize_model("UI_Container_MapCloth", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_container_field_report() -> bpy.types.Object:
    """scout: linen field report held by a chunky cast-bronze spring clip breaking the top edge."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("field_report", pivot=(0.0, 0.0, 0.0))

    # Thin walnut backing board peeking slightly around edges
    pb.add(kit.make_bevel_box((3.22, 0.12, 4.24), bevel=0.045, segments=2, mat=kit.xform((0.0, 0.07, -0.08))), "ui_walnut")
    # Clean linen field report sheet
    pb.add(kit.make_bevel_box((2.96, 0.055, 3.96), bevel=0.018, segments=1, mat=kit.xform((0.0, -0.01, -0.10))), "ui_linen")
    # Corner curl / secondary tacked note edge at bottom right
    pb.add(kit.make_bevel_box((2.88, 0.04, 0.08), bevel=0.008, segments=1, mat=kit.xform((0.0, 0.02, -2.02))), "ui_linen_warm")

    # Chunky cast-bronze clipboard clip breaking the TOP EDGE!
    pb.add(kit.make_bevel_box((1.28, 0.14, 0.34), bevel=0.028, segments=2, mat=kit.xform((0.0, -0.06, 1.98))), "ui_bronze")
    pb.add(kit.make_bevel_box((0.92, 0.18, 0.28), bevel=0.032, segments=2, mat=kit.xform((0.0, -0.09, 2.22))), "ui_bronze")
    # Raised spring bar & bronze ring loop
    pb.add(kit.make_cylinder(0.06, 0.06, 1.12, segments=12, mat=kit.xform((0.0, -0.14, 1.94), (0.0, 90.0, 0.0))), "ui_gold_leaf")
    pb.add(_make_torus_ring(0.16, 0.036, major_segs=18, minor_segs=8, normal_axis="Y", mat=kit.xform((0.0, -0.08, 2.40))), "ui_bronze_dark")
    _add_rivets(pb, [(-0.46, 1.98), (0.46, 1.98)], y=-0.135, r=0.035, style="ui_bronze_dark")
    parts.append(pb)
    return kit.finalize_model("UI_Container_FieldReport", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def _build_mini_case(cols: int = 3, rows: int = 4, name: str = "UI_Container_MiniCase") -> bpy.types.Object:
    """book: hinged wooden miniature collector's case with clean dark felt nests."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("mini_case", pivot=(0.0, 0.0, 0.0))

    if cols == 3 and rows == 4:
        cw, ch = 3.80, 4.48
        nest_cols = (-1.10, 0.0, 1.10)
        nest_rows = (0.96, -0.06, -1.08, -2.10)
        nw, nh = 0.94, 0.88
        body_z = -0.58
        lid_z = 2.36
        hinge_z = 1.68
        clasp_z = -2.82
    else:
        cw, ch = 3.60, 2.84
        nest_cols = (-0.82, 0.82)
        nest_rows = (0.34, -0.94)
        nw, nh = 1.38, 1.08
        body_z = -0.34
        lid_z = 1.72
        hinge_z = 1.10
        clasp_z = -1.78

    cd = 0.40
    # Lower walnut case body
    pb.add(kit.make_bevel_box((cw, cd, ch), bevel=0.055, segments=2, mat=kit.xform((0.0, 0.18, body_z))), "ui_walnut")

    # Open hinged lid tilted behind top edge (calmer warm linen tone matching scout report!)
    lid_mat = kit.xform((0.0, 0.36, lid_z), (-18.0, 0.0, 0.0))
    pb.add(kit.make_bevel_box((cw, 0.22, 1.28), bevel=0.048, segments=2, mat=lid_mat), "ui_walnut_warm")
    pb.add(kit.make_bevel_box((cw - 0.36, 0.07, 0.96), bevel=0.020, segments=1, mat=lid_mat @ kit.xform((0.0, -0.11, 0.0))), "ui_linen_warm")

    # Brass hinges along seam + front clasp
    for hx in (-cw * 0.30, cw * 0.30):
        pb.add(kit.make_bevel_box((0.46, 0.16, 0.12), bevel=0.018, segments=1, mat=kit.xform((hx, 0.0, hinge_z))), "ui_bronze")
    pb.add(kit.make_bevel_box((0.44, 0.14, 0.22), bevel=0.022, segments=1, mat=kit.xform((0.0, -0.05, clasp_z))), "ui_bronze")

    # Dark felt interior sheet (proud of walnut body front face y = -0.02)
    pb.add(kit.make_bevel_box((cw - 0.32, 0.12, ch - 0.32), bevel=0.024, segments=1, mat=kit.xform((0.0, -0.04, body_z))), "ui_felt")

    # Recessed felt nests (missing squads draw pressed dark felt silhouettes from real renders in drawings.html!)
    for nz in nest_rows:
        for nx in nest_cols:
            pb.add(kit.make_bevel_box((nw, 0.08, nh), bevel=0.022, segments=1, mat=kit.xform((nx, -0.11, nz))), "ui_felt_recess")

    parts.append(pb)
    return kit.finalize_model(name, parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_container_mini_case() -> bpy.types.Object:
    return _build_mini_case(cols=3, rows=4, name="UI_Container_MiniCase")


def build_container_mini_case_looks() -> bpy.types.Object:
    return _build_mini_case(cols=2, rows=2, name="UI_Container_MiniCaseLooks")


def build_container_victory_banner() -> bpy.types.Object:
    """result_win: solid linen victory banner (NO star holes; missing star is stitched in HTML)."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("victory_banner", pivot=(0.0, 0.0, 0.0))

    # Top bronze hanging crossbar + finials + hanging cord
    pb.add(kit.make_cylinder(0.085, 0.085, 4.02, segments=12, mat=kit.xform((0.0, -0.02, 2.12), (0.0, 90.0, 0.0))), "ui_bronze")
    for sx in (-2.06, 2.06):
        pb.add(kit.make_sphere(0.14, u_segments=10, v_segments=6, mat=kit.xform((sx, -0.02, 2.12))), "ui_gold_leaf")
    # Hanging rope triangle up above crossbar
    pb.add(kit.make_tapered_tube([(-1.26, -0.02, 2.14), (0.0, -0.02, 2.60), (1.26, -0.02, 2.14)], [0.028, 0.030, 0.028], segments=7), "ui_twine")

    # Top hem wrapping crossbar
    pb.add(kit.make_bevel_box((3.62, 0.16, 0.22), bevel=0.035, segments=2, mat=kit.xform((0.0, -0.01, 2.00))), "ui_teal")

    # Single continuous solid linen banner body + swallowtail point (shorter so tip clears player troops!)
    body_pts = [
        (-1.80, 1.90),
        (1.80, 1.90),
        (1.80, -1.42),
        (0.0, -1.92),
        (-1.80, -1.42),
    ]
    pb.add(kit.make_extruded_plate(body_pts, thickness=0.072, bevel=0.018, normal_axis="Y", smooth=True), "ui_linen")
    # Subtle warm upper band behind the 3 stars (seamless cloth, zero holes!)
    pb.add(kit.make_bevel_box((3.56, 0.078, 0.92), bevel=0.012, segments=1, mat=kit.xform((0.0, -0.004, 1.44))), "ui_linen_warm")
    # Single fitted bronze hem rod following the exact swallowtail bottom edge
    hem_pts = [(-1.80, -0.008, -1.42), (0.0, -0.008, -1.92), (1.80, -0.008, -1.42)]
    pb.add(kit.make_tapered_tube(hem_pts, [0.048, 0.048, 0.048], segments=8), "ui_bronze")
    for hx, hz in ((-1.80, -1.42), (0.0, -1.92), (1.80, -1.42)):
        pb.add(kit.make_sphere(0.060, u_segments=8, v_segments=5, mat=kit.xform((hx, -0.008, hz))), "ui_gold_leaf")
    # Hanging bronze rings along top crossbar
    for rx in (-1.34, -0.44, 0.44, 1.34):
        pb.add(_make_torus_ring(0.095, 0.025, major_segs=14, minor_segs=8, normal_axis="Y", mat=kit.xform((rx, -0.06, 2.08))), "ui_gold_leaf")
    parts.append(pb)
    return kit.finalize_model("UI_Container_VictoryBanner", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_container_torn_pennant() -> bpy.types.Object:
    """result_loss: torn pennant planted in a small textured heap of sand with pebbles; no splinter."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("torn_pennant", pivot=(0.0, 0.0, 0.0))

    # Small faceted sand heap + scattered pebbles grounding the lance foot
    pb.add(kit.make_icosphere(0.32, subdivisions=1, scale=(1.22, 0.90, 0.46), facet=True, mat=kit.xform((-1.52, 0.0, -1.88))), "ui_sand")
    pebbles = [
        ((-1.78, -0.14, -1.90), 0.10, (1.2, 0.9, 0.6), "stone_rock"),
        ((-1.24, -0.16, -1.92), 0.09, (1.1, 1.0, 0.55), "stone_ivory_alt"),
        ((-1.64, -0.22, -1.96), 0.075, (1.0, 0.9, 0.65), "ui_walnut_warm"),
        ((-1.36, -0.20, -1.88), 0.065, (1.3, 0.8, 0.6), "stone_rock"),
        ((-1.86, -0.02, -1.96), 0.06, (1.1, 0.9, 0.5), "stone_ivory_alt"),
    ]
    for loc, rad, scl, st in pebbles:
        pb.add(kit.make_icosphere(rad, subdivisions=1, scale=scl, facet=True, mat=kit.xform(loc)), st)

    # Vertical wooden lance tilted very slightly
    lance_mat = kit.xform((-1.52, 0.0, 0.24), (0.0, -2.5, 0.0))
    pb.add(kit.make_cylinder(0.092, 0.072, 4.30, segments=10, mat=lance_mat), "ui_walnut")
    pb.add(kit.make_cylinder(0.105, 0.105, 0.16, segments=10, mat=lance_mat @ kit.xform((0.0, 0.0, 1.88))), "ui_bronze")
    pb.add(kit.make_sphere(0.12, u_segments=10, v_segments=6, mat=lance_mat @ kit.xform((0.0, 0.0, 2.22))), "ui_bronze")

    # Larger linen pennant cloth: clean level top band for title, jagged tear on lower-right edge (no splinter!)
    pennant_pts = [
        (-1.42, 2.04),
        (1.70, 1.94),
        (1.66, 1.18),
        (1.26, 0.86),
        (1.54, 0.48),
        (1.06, 0.14),
        (1.38, -0.26),
        (0.92, -0.62),
        (1.14, -0.96),
        (0.62, -1.16),
        (-1.42, -1.24),
    ]
    pb.add(kit.make_extruded_plate(pennant_pts, thickness=0.068, bevel=0.015, curve_x=0.0, normal_axis="Y", smooth=True), "ui_linen")
    # Dark muted wax stripe along pole side
    pb.add(kit.make_bevel_box((0.24, 0.082, 3.24), bevel=0.014, segments=1, mat=kit.xform((-1.26, -0.005, 0.40))), "ui_wax_red")
    parts.append(pb)
    return kit.finalize_model("UI_Container_TornPennant", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_container_sand_timer() -> bpy.types.Object:
    """pause: wooden & bronze sand timer resting on a small walnut tray with clear warm yellow sand."""
    parts: List[kit.PartBuilder] = []
    pb_solid = kit.PartBuilder("timer_solid", pivot=(0.0, 0.0, 0.0))

    # Small walnut backing tray covering battle details directly behind the timer
    pb_solid.add(kit.make_bevel_box((4.46, 0.16, 2.26), bevel=0.055, segments=2, mat=kit.xform((0.0, 0.96, 0.0))), "ui_walnut")
    pb_solid.add(kit.make_bevel_box((4.08, 0.12, 1.88), bevel=0.032, segments=1, mat=kit.xform((0.0, 0.88, 0.0))), "ui_walnut_dark")
    for sx in (-2.04, 2.04):
        for sz in (-0.94, 0.94):
            pb_solid.add(kit.make_bevel_box((0.26, 0.22, 0.22), bevel=0.024, segments=1, mat=kit.xform((sx, 0.90, sz))), "ui_bronze")

    # Left and right hexagonal walnut end caps along X axis
    for side in (-1.0, 1.0):
        ex = side * 1.88
        pb_solid.add(kit.make_cylinder(0.92, 0.92, 0.24, segments=10, bevel=0.035, bevel_segments=2, mat=kit.xform((ex, 0.0, 0.0), (0.0, 90.0, 0.0))), "ui_walnut")
        pb_solid.add(kit.make_cylinder(0.76, 0.76, 0.09, segments=10, bevel=0.015, mat=kit.xform((side * 1.72, 0.0, 0.0), (0.0, 90.0, 0.0))), "ui_bronze")

    # 4 bronze tie rods holding the wooden end caps together
    for ang_deg in (42.0, 138.0, 222.0, 318.0):
        ang = math.radians(ang_deg)
        ry = math.cos(ang) * 0.76
        rz = math.sin(ang) * 0.76
        pb_solid.add(kit.make_cylinder(0.055, 0.055, 3.68, segments=10, mat=kit.xform((0.0, ry, rz), (0.0, 90.0, 0.0))), "ui_bronze")
        for sx in (-1.94, 1.94):
            pb_solid.add(kit.make_sphere(0.075, u_segments=8, v_segments=5, mat=kit.xform((sx, ry, rz))), "ui_gold_leaf")

    # Central bronze collar around waist
    pb_solid.add(kit.make_cylinder(0.24, 0.24, 0.26, segments=16, bevel=0.02, mat=kit.xform((0.0, 0.0, 0.0), (0.0, 90.0, 0.0))), "ui_bronze")

    # Prominent level warm yellow sand resting clearly along bottom half of BOTH glass bulbs!
    pb_solid.add(_make_level_sand(1.0, 0.24, 1.64, 0.58, level_z=-0.02), "ui_sand_warm")
    pb_solid.add(_make_level_sand(-1.0, 0.24, 1.64, 0.58, level_z=-0.02), "ui_sand_warm")
    parts.append(pb_solid)

    root = kit.finalize_model("UI_Container_SandTimer", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)

    # Translucent glass bulbs added separately so warm yellow sand reads unmistakably inside!
    glass_mat = _make_glass_material()
    for side, tag in ((-1.0, "L"), (1.0, "R")):
        bm_g = _make_sand_bulb_half(side, 0.14, 1.70, 0.16, 0.62, segs=24)
        m_g = bpy.data.meshes.new(f"UI_SandTimer_Glass_{tag}")
        bm_g.to_mesh(m_g)
        bm_g.free()
        m_g.materials.append(glass_mat)
        m_g.update()
        obj_g = bpy.data.objects.new(f"Glass_{tag}", m_g)
        bpy.context.scene.collection.objects.link(obj_g)
        obj_g.parent = root

    return root


def build_container_trunk() -> bpy.types.Object:
    """settings: walnut campaign trunk with lid hinged open (~30% shorter, calmer warm linen)."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("trunk", pivot=(0.0, 0.0, 0.0))

    tw, th, td = 3.56, 3.00, 0.85
    # Open lid tilted up behind trunk body — 30% lower height and calmer warm linen tone!
    lid_mat = kit.xform((0.0, 0.36, 1.66), (-18.0, 0.0, 0.0))
    pb.add(kit.make_bevel_box((tw, 0.28, 0.88), bevel=0.055, segments=2, mat=lid_mat), "ui_walnut_warm")
    pb.add(kit.make_bevel_box((tw - 0.58, 0.08, 0.64), bevel=0.020, segments=1, mat=lid_mat @ kit.xform((0.0, -0.14, 0.0))), "ui_linen_warm")

    # Main walnut trunk body (front face at y = 0.26 - 0.425 = -0.165)
    pb.add(kit.make_bevel_box((tw, td, th), bevel=0.065, segments=2, mat=kit.xform((0.0, 0.26, -0.22))), "ui_walnut")
    # Bright linen interior lining panel PROUD of walnut front face (front face at y = -0.25) -> 9:1 ink contrast!
    pb.add(kit.make_bevel_box((tw - 0.62, 0.10, th - 0.42), bevel=0.024, segments=1, mat=kit.xform((0.0, -0.20, -0.22))), "ui_linen")

    # Bronze straps placed cleanly OUTSIDE the linen/text/icon area (inner edge ±1.51 vs linen ±1.47)
    for sx in (-1.60, 1.60):
        pb.add(kit.make_bevel_box((0.18, td + 0.12, th + 0.06), bevel=0.024, segments=1, mat=kit.xform((sx, 0.22, -0.22))), "ui_bronze")
        pb.add(kit.make_bevel_box((0.18, 0.36, 0.90), bevel=0.024, segments=1, mat=lid_mat @ kit.xform((sx, -0.02, 0.0))), "ui_bronze")
    # Center brass latch plate at bottom front
    pb.add(kit.make_bevel_box((0.46, 0.18, 0.26), bevel=0.025, segments=1, mat=kit.xform((0.0, -0.16, -1.68))), "ui_bronze")
    # Side leather carry handles
    for side in (-1.0, 1.0):
        pts = [
            (side * (tw * 0.5), 0.16, 0.18),
            (side * (tw * 0.5 + 0.24), 0.16, 0.08),
            (side * (tw * 0.5 + 0.24), 0.16, -0.48),
            (side * (tw * 0.5), 0.16, -0.58),
        ]
        pb.add(kit.make_tapered_tube(pts, [0.055, 0.052, 0.052, 0.055], segments=8), "ui_leather")
    parts.append(pb)
    return kit.finalize_model("UI_Container_Trunk", parts, ao_dist=0.22, ao_rays=16, single_mesh_join=True)


def build_container_seal_rail() -> bpy.types.Object:
    """language: tall bronze seal rail rack holding 16 wide tags (2 cols x 8 rows) + linen header."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("seal_rail", pivot=(0.0, 0.0, 0.0))

    # Top bronze hanging crossbar + finials
    pb.add(kit.make_cylinder(0.095, 0.095, 5.56, segments=12, mat=kit.xform((0.0, -0.02, 4.72), (0.0, 90.0, 0.0))), "ui_bronze")
    for sx in (-2.80, 2.80):
        pb.add(kit.make_sphere(0.145, u_segments=10, v_segments=6, mat=kit.xform((sx, -0.02, 4.72))), "ui_gold_leaf")
    # Plain linen title header hanging cleanly from the top bronze rail + carved speech bubble!
    pb.add(kit.make_bevel_box((4.46, 0.075, 0.78), bevel=0.022, segments=1, mat=kit.xform((0.0, -0.02, 4.18))), "ui_linen")
    # Carved speech-bubble outline recessed on the left of the linen title sheet
    sb_pts = [
        (-1.60, 4.38), (-1.10, 4.38), (-1.02, 4.30), (-1.02, 4.06),
        (-1.10, 3.98), (-1.40, 3.98), (-1.54, 3.84), (-1.52, 3.98),
        (-1.60, 3.98), (-1.68, 4.06), (-1.68, 4.30),
    ]
    pb.add(kit.make_extruded_plate(sb_pts, thickness=0.036, bevel=0.008, normal_axis="Y", mat=kit.xform((0.0, -0.052, 0.0))), "ui_linen_edge")
    for dx in (-1.48, -1.35, -1.22):
        pb.add(kit.make_sphere(0.036, u_segments=8, v_segments=5, scale=(1.0, 0.5, 1.0), mat=kit.xform((dx, -0.072, 4.18))), "ui_walnut")
    for rx in (-1.80, 0.0, 1.80):
        pb.add(_make_torus_ring(0.085, 0.024, major_segs=14, minor_segs=8, normal_axis="Y", mat=kit.xform((rx, -0.06, 4.66))), "ui_gold_leaf")

    # Side vertical bronze stanchions holding 8 horizontal wax-tag rods
    for sx in (-2.62, 2.62):
        pb.add(kit.make_cylinder(0.072, 0.072, 9.48, segments=10, mat=kit.xform((sx, 0.02, -0.02))), "ui_bronze")
        pb.add(kit.make_sphere(0.10, u_segments=8, v_segments=5, mat=kit.xform((sx, 0.02, -4.76))), "ui_bronze_dark")

    # 8 horizontal bronze hanging rods matching 8 rows of wide wax tags
    for ri in range(8):
        rz = 3.22 - ri * 1.02
        pb.add(kit.make_cylinder(0.036, 0.036, 5.24, segments=8, mat=kit.xform((0.0, 0.02, rz), (0.0, 90.0, 0.0))), "ui_bronze_dark")
    # Bottom bronze stabilizer bar
    pb.add(kit.make_cylinder(0.068, 0.068, 5.32, segments=10, mat=kit.xform((0.0, 0.02, -4.76), (0.0, 90.0, 0.0))), "ui_bronze")
    parts.append(pb)
    return kit.finalize_model("UI_Container_SealRail", parts, ao_dist=0.14, ao_rays=16, single_mesh_join=True)


def build_title_plaque_linen() -> bpy.types.Object:
    """Plain bevelled linen title plaque with bronze end caps (for Paused title, never bare on scene)."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("title_plaque", pivot=(0.0, 0.0, 0.0))

    pb.add(kit.make_bevel_box((2.68, 0.085, 0.72), bevel=0.022, segments=1, mat=kit.xform((0.0, 0.0, 0.0))), "ui_linen")
    for sx in (-1.34, 1.34):
        pb.add(kit.make_bevel_box((0.14, 0.125, 0.80), bevel=0.022, segments=1, mat=kit.xform((sx, 0.0, 0.0))), "ui_bronze")
        _add_rivets(pb, [(sx, 0.24), (sx, -0.24)], y=-0.068, r=0.030, style="ui_gold_leaf")
    parts.append(pb)
    return kit.finalize_model("UI_TitlePlaque_Linen", parts, ao_dist=0.12, ao_rays=16, single_mesh_join=True)


def build_container_seal_ring_tags() -> bpy.types.Object:
    """language: circular bronze traveler's hoop ring that holds hanging wax tags."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("seal_ring_tags", pivot=(0.0, 0.0, 0.0))

    pb.add(_make_torus_ring(1.48, 0.088, major_segs=36, minor_segs=12, normal_axis="Y"), "ui_bronze")
    # Clasp barrel at the top of the key-ring
    pb.add(kit.make_cylinder(0.145, 0.145, 0.42, segments=12, bevel=0.02, mat=kit.xform((0.0, 0.0, 1.48), (0.0, 90.0, 0.0))), "ui_gold_leaf")
    # Subtle brass hanger loop above clasp
    pb.add(_make_torus_ring(0.18, 0.042, major_segs=18, minor_segs=8, normal_axis="Y", mat=kit.xform((0.0, 0.0, 1.72))), "ui_bronze_dark")
    # Inner quiet linen centerpiece medallion backing (tiny compass ring motif only, no text)
    pb.add(kit.make_cylinder(0.54, 0.54, 0.06, segments=24, bevel=0.014, mat=kit.xform((0.0, 0.04, 0.0), (90.0, 0.0, 0.0))), "ui_linen")
    pb.add(_make_torus_ring(0.54, 0.036, major_segs=24, minor_segs=8, normal_axis="Y", mat=kit.xform((0.0, 0.02, 0.0))), "ui_bronze")
    parts.append(pb)
    return kit.finalize_model("UI_Container_SealRingTags", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_container_marching_order() -> bpy.types.Object:
    """leave_run: tighter folded dispatch with torn-off upper-right corner, string wrapped around + bow."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("marching_order", pivot=(0.0, 0.0, 0.0))

    # Height hugs content snugly (2.24 instead of 2.90); jagged tear across upper-right corner!
    paper_pts = [
        (-1.64, 1.12),
        (0.96, 1.12),
        (1.08, 0.90),
        (1.24, 0.96),
        (1.36, 0.74),
        (1.52, 0.78),
        (1.64, 0.56),
        (1.64, -1.12),
        (-1.64, -1.12),
    ]
    pb.add(kit.make_extruded_plate(paper_pts, thickness=0.11, bevel=0.026, normal_axis="Y", smooth=True, mat=kit.xform((0.0, 0.04, 0.0))), "ui_linen")
    # Thin torn backing edge line giving paper thickness feel along the jagged tear
    tear_edge = [
        (0.96, -0.02, 1.12),
        (1.08, -0.02, 0.90),
        (1.24, -0.02, 0.96),
        (1.36, -0.02, 0.74),
        (1.52, -0.02, 0.78),
        (1.64, -0.02, 0.56),
    ]
    pb.add(kit.make_tapered_tube(tear_edge, [0.022] * len(tear_edge), segments=6), "ui_linen_edge")

    # Twine goes ALL THE WAY ROUND the paper (curving backward over BOTH outer side edges!)
    wrap_pts = [
        (-1.64, 0.14, -0.10),
        (-1.70, 0.02, -0.10),
        (-1.64, -0.055, -0.10),
        (-0.80, -0.058, -0.10),
        (0.0, -0.058, -0.10),
        (0.82, -0.058, -0.10),
        (1.64, -0.055, -0.10),
        (1.70, 0.02, -0.10),
        (1.64, 0.14, -0.10),
    ]
    pb.add(kit.make_tapered_tube(wrap_pts, [0.032] * len(wrap_pts), segments=8), "ui_twine")

    # Neat tied twine bow centered on the front-right knot (two soft rounded loops + two curled tails)
    kx, ky, kz = 0.86, -0.088, -0.10
    for side in (-1.0, 1.0):
        loop_pts = []
        for i in range(13):
            t = i / 12.0
            ang = math.radians(t * 360.0)
            lx = kx + side * (0.14 + 0.12 * math.cos(ang))
            lz = kz + 0.085 * math.sin(ang) + side * 0.015 * math.cos(ang)
            ly = ky - 0.024 * abs(math.sin(ang))
            loop_pts.append((lx, ly, lz))
        pb.add(kit.make_tapered_tube(loop_pts, [0.026] * len(loop_pts), segments=7), "ui_twine")
    # Two soft short hanging bow tails resting flat on the paper
    tail_l = [(kx - 0.02, ky, kz - 0.02), (kx - 0.14, ky - 0.008, kz - 0.18), (kx - 0.22, ky - 0.004, kz - 0.34)]
    tail_r = [(kx + 0.03, ky, kz - 0.02), (kx + 0.16, ky - 0.008, kz - 0.17), (kx + 0.28, ky - 0.004, kz - 0.32)]
    pb.add(kit.make_tapered_tube(tail_l, [0.026, 0.022, 0.016], segments=7), "ui_twine")
    pb.add(kit.make_tapered_tube(tail_r, [0.026, 0.022, 0.016], segments=7), "ui_twine")
    # Center knot / tiny red wax dot holding bow
    pb.add(kit.make_cylinder(0.115, 0.105, 0.068, segments=14, bevel=0.018, mat=kit.xform((kx, ky - 0.01, kz), (90.0, 0.0, 0.0))), "ui_wax_red")
    parts.append(pb)
    return kit.finalize_model("UI_Container_MarchingOrder", parts, ao_dist=0.16, ao_rays=16, single_mesh_join=True)


def _make_purse_body(
    profile: Sequence[Tuple[float, float]],
    segments: int = 48,
    scale_xy: Tuple[float, float] = (1.0, 1.0),
    cap_top: bool = True,
) -> bmesh.types.BMesh:
    """Smooth high-segment leather pouch lathe with soft pleated folds concentrated near the neck."""
    bm = bmesh.new()
    rings: List[Optional[List[bmesh.types.BMVert]]] = []
    poles: List[Optional[bmesh.types.BMVert]] = []
    sx, sy = scale_xy

    for r, z in profile:
        if r <= 1e-4:
            rings.append(None)
            poles.append(bm.verts.new(Vector((0.0, 0.0, z))))
        else:
            # Soft folds ramp smoothly up near the gathered neck (z > 0.10)
            gather = max(0.0, min(1.0, (z - 0.05) / 0.55))
            amp_body = 0.012 * (1.0 - gather)
            amp_neck = 0.072 * gather
            ring_verts: List[bmesh.types.BMVert] = []
            for i in range(segments):
                ang = (2.0 * math.pi * i) / segments
                mod = 1.0 + amp_body * math.cos(ang * 5.0 + z * 1.4) + amp_neck * math.cos(ang * 7.0)
                # Slight organic pouch asymmetry
                rr = r * mod
                ring_verts.append(bm.verts.new(Vector((math.cos(ang) * rr * sx, math.sin(ang) * rr * sy, z))))
            rings.append(ring_verts)
            poles.append(None)

    for idx in range(len(profile) - 1):
        r0, r1 = rings[idx], rings[idx + 1]
        p0, p1 = poles[idx], poles[idx + 1]
        if r0 is None and r1 is not None:
            for i in range(segments):
                ni = (i + 1) % segments
                bm.faces.new([p0, r1[ni], r1[i]])
        elif r0 is not None and r1 is None:
            for i in range(segments):
                ni = (i + 1) % segments
                bm.faces.new([r0[i], r0[ni], p1])
        elif r0 is not None and r1 is not None:
            for i in range(segments):
                ni = (i + 1) % segments
                bm.faces.new([r0[i], r0[ni], r1[ni], r1[i]])

    if cap_top and rings[-1] is not None:
        bm.faces.new(list(rings[-1]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = True
    return bm


def build_container_purse(fill: int = 1) -> bpy.types.Object:
    """idle_claim: smooth 48-segment leather purse, soft folds, drawstring, side seam, coins heaped."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("purse", pivot=(0.0, 0.0, 0.0))

    belly_sx = {1: 0.68, 2: 0.84, 3: 0.98, 4: 1.12}[fill]
    belly_sy = {1: 0.42, 2: 0.62, 3: 0.80, 4: 0.94}[fill]
    neck_r = {1: 0.24, 2: 0.28, 3: 0.34, 4: 0.56}[fill]
    lip_r = {1: 0.36, 2: 0.42, 3: 0.48, 4: 0.80}[fill]

    prof = [
        (0.0, -0.82),
        (0.38, -0.81),
        (0.64, -0.74),
        (0.84, -0.58),
        (0.95, -0.36),
        (0.98, -0.14),
        (0.92, 0.08),
        (0.76, 0.28),
        (0.54, 0.42),
        (neck_r * 1.16, 0.50),
        (neck_r, 0.58),
        (neck_r * 1.18, 0.70),
        (lip_r * 0.86, 0.82),
        (lip_r, 0.94),
    ]
    pb.add(_make_purse_body(prof, segments=48, scale_xy=(belly_sx, belly_sy), cap_top=(fill < 4)), "ui_leather")

    # Subtle stitched vertical side seams along left & right edges (no bead in the middle!)
    for side in (-1.0, 1.0):
        seam_pts = [
            (side * 0.66 * belly_sx, 0.0, -0.72),
            (side * 0.95 * belly_sx, 0.0, -0.36),
            (side * 0.98 * belly_sx, 0.0, -0.12),
            (side * 0.80 * belly_sx, 0.0, 0.22),
            (side * neck_r * 1.06 * belly_sx, 0.0, 0.54),
        ]
        pb.add(kit.make_tapered_tube(seam_pts, [0.022, 0.024, 0.024, 0.022, 0.020], segments=6), "ui_leather_dark")

    # Double-wrapped drawstring cord around gathered neck + soft knot & tails
    for dz in (0.55, 0.605):
        pb.add(
            _make_torus_ring(
                neck_r * 1.03,
                0.036,
                major_segs=36,
                minor_segs=10,
                normal_axis="Z",
                mat=kit.xform((0.0, 0.0, dz), (0.0, 0.0, 0.0), (belly_sx * 0.99, belly_sy * 0.99, 1.0)),
            ),
            "ui_twine",
        )
    ny = -neck_r * belly_sy * 1.08
    pb.add(kit.make_sphere(0.056, u_segments=10, v_segments=6, mat=kit.xform((0.08, ny, 0.57))), "ui_twine")
    pb.add(kit.make_tapered_tube([(0.08, ny, 0.57), (0.20, ny - 0.08, 0.36), (0.24, ny - 0.11, 0.14)], [0.026, 0.022, 0.018], segments=7), "ui_twine")
    pb.add(kit.make_tapered_tube([(0.05, ny, 0.57), (-0.06, ny - 0.09, 0.34), (-0.08, ny - 0.13, 0.12)], [0.026, 0.022, 0.018], segments=7), "ui_twine")
    # Tiny turned wooden aglet toggles at drawstring tips
    pb.add(kit.make_sphere(0.036, u_segments=8, v_segments=5, mat=kit.xform((0.24, ny - 0.11, 0.12))), "ui_walnut_warm")
    pb.add(kit.make_sphere(0.036, u_segments=8, v_segments=5, mat=kit.xform((-0.08, ny - 0.13, 0.10))), "ui_walnut_warm")

    if fill == 4:
        # Deep dark inner opening lining tucked below heaped coins
        pb.add(
            kit.make_cylinder(lip_r * 0.86, lip_r * 0.72, 0.24, segments=28, mat=kit.xform((0.0, 0.0, 0.76), (0.0, 0.0, 0.0), (belly_sx, belly_sy, 1.0))),
            "ui_leather_dark",
        )
        # Generous heaped mound of overlapping tilted gold coins spilling out of the mouth!
        coin_specs = [
            ((-0.44, -0.18, 0.86), (22.0, -24.0, 0.0), "ui_coin"),
            ((-0.20, -0.28, 0.90), (26.0, 12.0, 0.0), "ui_gold_leaf"),
            ((0.08, -0.30, 0.92), (18.0, -14.0, 0.0), "ui_coin"),
            ((0.36, -0.22, 0.88), (24.0, 22.0, 0.0), "ui_coin"),
            ((-0.52, 0.06, 0.88), (12.0, -30.0, 0.0), "ui_gold_leaf"),
            ((-0.26, 0.02, 1.02), (14.0, 18.0, 0.0), "ui_coin"),
            ((0.00, -0.06, 1.12), (8.0, -10.0, 0.0), "ui_gold_leaf"),
            ((0.28, 0.00, 1.04), (16.0, 20.0, 0.0), "ui_coin"),
            ((0.50, 0.10, 0.88), (10.0, 28.0, 0.0), "ui_coin"),
            ((-0.34, 0.24, 0.96), (-14.0, -16.0, 0.0), "ui_coin"),
            ((-0.06, 0.22, 1.08), (-10.0, 12.0, 0.0), "ui_gold_leaf"),
            ((0.22, 0.24, 0.98), (-16.0, 18.0, 0.0), "ui_coin"),
            ((-0.14, -0.14, 1.18), (20.0, 26.0, 0.0), "ui_gold_leaf"),
            ((0.14, -0.08, 1.20), (-12.0, -22.0, 0.0), "ui_coin"),
            ((0.02, 0.08, 1.26), (10.0, 8.0, 0.0), "ui_gold_leaf"),
        ]
        for loc, rot, st in coin_specs:
            pb.add(kit.make_cylinder(0.20, 0.20, 0.068, segments=18, bevel=0.012, mat=kit.xform(loc, rot)), st)

    parts.append(pb)
    return kit.finalize_model(f"UI_Container_Purse_{fill}", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_container_crate() -> bpy.types.Object:
    """unlock: parcel crate with lid pried crookedly off and golden straw peeking out."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("crate", pivot=(0.0, 0.0, 0.0))

    cw, ch, cd = 2.86, 2.24, 1.38
    # Open hollow interior dark box
    pb.add(kit.make_bevel_box((cw - 0.16, cd - 0.16, ch - 0.10), bevel=0.03, segments=1, mat=kit.xform((0.0, 0.08, -0.20))), "ui_crate_dark")
    # Slatted front pine boards (clean plain center area for tag + unit preview!)
    for sz in (-1.02, -0.52, -0.02, 0.48):
        pb.add(kit.make_bevel_box((cw, 0.12, 0.44), bevel=0.024, segments=1, mat=kit.xform((0.0, -cd * 0.5 + 0.06, sz))), "ui_crate")
    # Left & right vertical corner posts + bottom brace
    for sx in (-cw * 0.5 + 0.14, cw * 0.5 - 0.14):
        pb.add(kit.make_bevel_box((0.28, cd, ch), bevel=0.032, segments=1, mat=kit.xform((sx, 0.06, -0.26))), "ui_walnut_warm")
    # Bronze corner straps holding slats together
    for sx in (-1.34, 1.34):
        for sz in (-1.14, 0.62):
            pb.add(kit.make_bevel_box((0.24, cd + 0.06, 0.12), bevel=0.014, segments=1, mat=kit.xform((sx, 0.06, sz))), "ui_bronze")

    # Pried-off crate lid tilted crookedly behind top-right edge!
    pb.add(kit.make_bevel_box((cw + 0.10, cd * 0.90, 0.14), bevel=0.028, segments=1, mat=kit.xform((0.32, 0.34, 1.24), (-34.0, -14.0, 8.0))), "ui_crate")

    # Golden packing straw poking out of open top edge!
    straw_specs = [
        ((-1.04, -0.24, 0.84), (16.0, -34.0, 12.0), 0.72),
        ((-0.66, -0.32, 0.88), (-10.0, -18.0, -18.0), 0.62),
        ((-0.34, -0.20, 0.86), (12.0, 22.0, 8.0), 0.58),
        ((0.42, -0.28, 0.86), (18.0, -24.0, -12.0), 0.64),
        ((0.88, -0.22, 0.88), (-8.0, 32.0, 14.0), 0.76),
        ((1.06, -0.38, 0.76), (28.0, 48.0, -10.0), 0.58),
        ((-0.88, -0.44, 0.74), (30.0, -46.0, 8.0), 0.54),
    ]
    for loc, rot, length in straw_specs:
        pb.add(kit.make_bevel_box((0.085, 0.045, length), bevel=0.008, segments=1, mat=kit.xform(loc, rot)), "ui_straw")

    parts.append(pb)
    return kit.finalize_model("UI_Container_Crate", parts, ao_dist=0.22, ao_rays=16, single_mesh_join=True)


def build_container_chalk_slate() -> bpy.types.Object:
    """help_offer: Nia's chalk slate framed in walnut with a stub of white chalk on the ledge."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("chalk_slate", pivot=(0.0, 0.0, 0.0))

    sw, sh = 3.20, 3.60
    # Walnut outer frame rails
    pb.add(kit.make_bevel_box((sw, 0.22, sh), bevel=0.048, segments=2, mat=kit.xform((0.0, 0.08, 0.0))), "ui_walnut")
    # Dark matte green-grey slate face (plain writing surface for chalk diagram & text!)
    pb.add(kit.make_bevel_box((sw - 0.42, 0.08, sh - 0.46), bevel=0.015, segments=1, mat=kit.xform((0.0, -0.02, 0.02))), "ui_slate")
    # Bottom chalk tray ledge protruding slightly forward
    pb.add(kit.make_bevel_box((sw - 0.16, 0.34, 0.14), bevel=0.022, segments=1, mat=kit.xform((0.0, -0.14, -sh * 0.5 + 0.14))), "ui_walnut_warm")
    # Short stick of white chalk resting on ledge!
    pb.add(kit.make_cylinder(0.055, 0.052, 0.54, segments=10, mat=kit.xform((0.78, -0.20, -sh * 0.5 + 0.25), (0.0, 86.0, 12.0))), "ui_chalk")
    # Small bronze corner pins holding walnut joints
    _add_rivets(pb, [(-1.46, 1.66), (1.46, 1.66), (-1.46, -1.66), (1.46, -1.66)], y=-0.045, r=0.042, style="ui_bronze")
    parts.append(pb)
    return kit.finalize_model("UI_Container_ChalkSlate", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_container_scales(balanced: bool = False, front_chains_only: bool = False) -> bpy.types.Object:
    """buy_look: bronze merchant balance scales (level when enough coins, tilted when short).

    When `front_chains_only=True`, builds only the left pan's two front chains on the
    exact same coordinate space so drawings.html sandwiches the fort cleanly between back/front strings!
    """
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("scales", pivot=(0.0, 0.0, 0.0))

    tilt_deg = 0.0 if balanced else -4.8
    tilt = math.radians(tilt_deg)
    beam_len = 3.32
    pan_r = 0.72

    if front_chains_only:
        hx = -(beam_len * 0.5 - 0.12)
        attach_x = hx * math.cos(tilt)
        attach_z = 1.18 - hx * math.sin(tilt)
        pan_z = attach_z - 1.56
        # Two front chains (angles 210 deg = front-left, 330 deg = front-right, since -Y is camera front!)
        for ang_deg in (210.0, 330.0):
            a = math.radians(ang_deg)
            rx = attach_x + math.cos(a) * (pan_r - 0.04)
            ry = math.sin(a) * (pan_r - 0.04)
            pb.add(
                kit.make_tapered_tube([(attach_x, 0.0, attach_z), (rx, ry, pan_z + 0.07)], [0.022, 0.020], segments=6),
                "ui_bronze_dark",
            )
        parts.append(pb)
        tag = "Level" if balanced else "Tilted"
        return kit.finalize_model(f"UI_Container_Scales_{tag}_FrontChains", parts, ao_dist=0.0, ao_rays=10, single_mesh_join=True)

    # Walnut plinth base
    pb.add(kit.make_bevel_box((2.40, 0.90, 0.28), bevel=0.045, segments=2, mat=kit.xform((0.0, 0.0, -1.48))), "ui_walnut")
    pb.add(kit.make_bevel_box((1.90, 0.72, 0.14), bevel=0.028, segments=1, mat=kit.xform((0.0, 0.0, -1.28))), "ui_walnut_warm")
    # Upright bronze column + finial
    pb.add(kit.make_cylinder(0.11, 0.08, 2.55, segments=14, mat=kit.xform((0.0, 0.0, 0.06))), "ui_bronze")
    pb.add(kit.make_sphere(0.16, u_segments=10, v_segments=6, mat=kit.xform((0.0, 0.0, 1.44))), "ui_gold_leaf")

    # Beam: 0.0 deg LEVEL when player has enough coins, -4.8 deg tilted (left lower) when short
    pb.add(
        kit.make_bevel_box((beam_len, 0.14, 0.14), bevel=0.032, segments=2, mat=kit.xform((0.0, 0.0, 1.18), (0.0, tilt_deg, 0.0))),
        "ui_bronze",
    )
    # Two hanging bronze pans suspended straight down from beam ends (wider for miniature fort!)
    for side in (-1.0, 1.0):
        hx = side * (beam_len * 0.5 - 0.12)
        attach_x = hx * math.cos(tilt)
        attach_z = 1.18 - hx * math.sin(tilt)
        pan_z = attach_z - 1.56
        # Back chain at 90 deg (+Y = behind fort), front chains at 210/330 deg (-Y = in front!)
        for ang_deg in (90.0, 210.0, 330.0):
            a = math.radians(ang_deg)
            rx = attach_x + math.cos(a) * (pan_r - 0.04)
            ry = math.sin(a) * (pan_r - 0.04)
            pb.add(
                kit.make_tapered_tube([(attach_x, 0.0, attach_z), (rx, ry, pan_z + 0.07)], [0.022, 0.020], segments=6),
                "ui_bronze_dark",
            )
        # Shallow bronze weighing pan (wider rim)
        pan_prof = [
            (0.0, -0.10),
            (pan_r * 0.78, -0.075),
            (pan_r, 0.07),
            (pan_r - 0.045, 0.09),
            (pan_r * 0.72, -0.01),
            (0.0, -0.02),
        ]
        pb.add(kit.make_lathe(pan_prof, segments=28, smooth=True, mat=kit.xform((attach_x, 0.0, pan_z))), "ui_bronze")
        if side > 0:
            # Larger stack of gold coins in right pan (tall matching stack when balanced, short when short)
            n_coins = 8 if balanced else 3
            for ci in range(n_coins):
                pb.add(
                    kit.make_cylinder(0.24, 0.24, 0.072, segments=16, bevel=0.012, mat=kit.xform((attach_x, 0.0, pan_z + 0.02 + ci * 0.074))),
                    "ui_coin",
                )

    parts.append(pb)
    tag = "Level" if balanced else "Tilted"
    return kit.finalize_model(f"UI_Container_Scales_{tag}", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


# ---------------------------------------------------------------------------
# Icons (small modelled tokens/emblems, orthographic front)
# ---------------------------------------------------------------------------

def build_icon(name: str) -> bpy.types.Object:
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("icon", pivot=(0.0, 0.0, 0.0))

    if name == "coin":
        pb.add(kit.make_cylinder(0.48, 0.48, 0.13, segments=24, bevel=0.028, bevel_segments=2, mat=kit.xform((0.0, 0.0, 0.0), (90.0, 0.0, 0.0))), "ui_coin")
        pb.add(_make_torus_ring(0.42, 0.036, major_segs=24, minor_segs=8, normal_axis="Y", mat=kit.xform((0.0, -0.055, 0.0))), "ui_bronze")
        pb.add(kit.make_extruded_plate([(0.0, 0.24), (0.16, 0.0), (0.0, -0.24), (-0.16, 0.0)], thickness=0.05, bevel=0.012, normal_axis="Y", mat=kit.xform((0.0, -0.07, 0.0))), "ui_gold_leaf")

    elif name == "credit":
        # Octagonal bronze-rimmed ivory recruit token carrying a small carved helmet (no play arrow!)
        pb.add(kit.make_cylinder(0.48, 0.48, 0.12, segments=8, bevel=0.026, bevel_segments=2, mat=kit.xform((0.0, 0.0, 0.0), (90.0, 0.0, 22.5))), "ui_bronze")
        pb.add(kit.make_cylinder(0.37, 0.37, 0.14, segments=8, bevel=0.018, mat=kit.xform((0.0, -0.01, 0.0), (90.0, 0.0, 22.5))), "ui_credit_silver")
        # Small teal recruit helmet silhouette: dome + brow band + nasal bar + crest plume
        pb.add(kit.make_sphere(0.175, u_segments=12, v_segments=6, scale=(1.05, 0.42, 0.96), mat=kit.xform((0.0, -0.085, 0.01))), "ui_teal")
        pb.add(kit.make_bevel_box((0.39, 0.065, 0.075), bevel=0.012, segments=1, mat=kit.xform((0.0, -0.095, -0.06))), "ui_teal")
        pb.add(kit.make_bevel_box((0.065, 0.070, 0.15), bevel=0.010, segments=1, mat=kit.xform((0.0, -0.102, -0.11))), "ui_teal")
        # Helmet visor cheeks framing dark eye slit
        for sx in (-0.115, 0.115):
            pb.add(kit.make_bevel_box((0.105, 0.065, 0.13), bevel=0.012, segments=1, mat=kit.xform((sx, -0.095, -0.13))), "ui_teal")
        # Top crest plume
        pb.add(kit.make_bevel_box((0.08, 0.06, 0.13), bevel=0.014, segments=1, mat=kit.xform((0.0, -0.092, 0.21))), "ui_teal")

    elif name == "star_full":
        pts = _star_points(5, 0.52, 0.23, rot_deg=90.0)
        pb.add(kit.make_extruded_plate(pts, thickness=0.14, bevel=0.036, normal_axis="Y", smooth=False), "ui_gold_leaf")
        inner = _star_points(5, 0.36, 0.16, rot_deg=90.0)
        pb.add(kit.make_extruded_plate(inner, thickness=0.07, bevel=0.018, normal_axis="Y", smooth=False, mat=kit.xform((0.0, -0.065, 0.0))), "ui_coin")

    elif name == "star_empty":
        pts_out = _star_points(5, 0.52, 0.23, rot_deg=90.0)
        pb.add(kit.make_extruded_plate(pts_out, thickness=0.10, bevel=0.024, normal_axis="Y", smooth=False), "ui_walnut_dark")
        # Thin bronze star rim
        for i in range(10):
            p0 = pts_out[i]
            p1 = pts_out[(i + 1) % 10]
            pb.add(kit.make_tapered_tube([(p0[0], -0.05, p0[1]), (p1[0], -0.05, p1[1])], [0.038, 0.038], segments=6), "ui_bronze")

    elif name == "faction_ember":
        # Coral flame triangle emblem
        flame_out = [
            (0.0, 0.54),
            (0.24, 0.16),
            (0.38, -0.10),
            (0.26, -0.44),
            (0.0, -0.50),
            (-0.26, -0.44),
            (-0.38, -0.10),
            (-0.24, 0.16),
        ]
        pb.add(kit.make_extruded_plate(flame_out, thickness=0.14, bevel=0.032, normal_axis="Y", smooth=True), "ui_ember")
        flame_in = [(x * 0.54, y * 0.54 - 0.10) for x, y in flame_out]
        pb.add(kit.make_extruded_plate(flame_in, thickness=0.08, bevel=0.018, normal_axis="Y", smooth=True, mat=kit.xform((0.0, -0.06, 0.0))), "ui_ember_inner")

    elif name == "faction_grove":
        # Leaf-green double-lobed carved leaf emblem
        pb.add(kit.make_leaf(length=0.96, width=0.52, thickness=0.13, arch=0.05, mat=kit.xform((0.0, 0.0, -0.48))), "ui_grove")
        pb.add(kit.make_cylinder(0.036, 0.022, 0.72, segments=6, mat=kit.xform((0.0, -0.065, -0.10))), "ui_grove_dark")
        pb.add(kit.make_cylinder(0.032, 0.028, 0.24, segments=6, mat=kit.xform((0.0, -0.02, -0.48), (0.0, 12.0, 0.0))), "ui_walnut")

    elif name == "faction_frost":
        # Ice-blue 6-point snowflake diamond emblem (staggered depths prevent Z-fighting)
        for i in range(3):
            ang = i * 60.0
            pb.add(kit.make_bevel_box((0.15, 0.116 + i * 0.008, 1.02), bevel=0.024, segments=1, mat=kit.xform((0.0, 0.0, 0.0), (0.0, ang, 0.0))), "ui_frost")
        pb.add(kit.make_extruded_plate([(0.0, 0.26), (0.20, 0.0), (0.0, -0.26), (-0.20, 0.0)], thickness=0.16, bevel=0.025, normal_axis="Y", mat=kit.xform((0.0, -0.03, 0.0))), "ui_frost_light")

    elif name == "role_shield":
        sh_pts = [(-0.40, 0.44), (0.40, 0.44), (0.38, -0.02), (0.0, -0.50), (-0.38, -0.02)]
        pb.add(kit.make_extruded_plate(sh_pts, thickness=0.13, bevel=0.028, normal_axis="Y"), "ui_bronze")
        sh_in = [(x * 0.78, y * 0.78 + 0.02) for x, y in sh_pts]
        pb.add(kit.make_extruded_plate(sh_in, thickness=0.08, bevel=0.018, normal_axis="Y", mat=kit.xform((0.0, -0.05, 0.0))), "ui_ink")

    elif name == "role_sword":
        blade_pts = [(-0.11, -0.18), (0.11, -0.18), (0.10, 0.30), (0.0, 0.56), (-0.10, 0.30)]
        pb.add(kit.make_extruded_plate(blade_pts, thickness=0.08, bevel=0.018, normal_axis="Y", smooth=False, mat=kit.xform((0.0, 0.0, 0.02))), "ui_credit_silver")
        pb.add(kit.make_bevel_box((0.48, 0.12, 0.10), bevel=0.02, segments=1, mat=kit.xform((0.0, 0.0, -0.18))), "ui_bronze")
        pb.add(kit.make_cylinder(0.055, 0.055, 0.28, segments=8, mat=kit.xform((0.0, 0.0, -0.34))), "ui_walnut")
        pb.add(kit.make_sphere(0.085, u_segments=8, v_segments=5, mat=kit.xform((0.0, 0.0, -0.50))), "ui_gold_leaf")

    elif name == "role_bow":
        bow_pts = [(-0.18, 0.48), (0.10, 0.32), (0.24, 0.0), (0.10, -0.32), (-0.18, -0.48)]
        pb.add(kit.make_tapered_tube([(x, 0.0, z) for x, z in bow_pts], [0.036, 0.056, 0.068, 0.056, 0.036], segments=8), "ui_walnut")
        pb.add(kit.make_tapered_tube([(-0.18, 0.0, 0.48), (-0.18, 0.0, -0.48)], [0.018, 0.018], segments=6), "ui_twine")
        # Arrow shaft across bow
        pb.add(kit.make_cylinder(0.024, 0.024, 0.86, segments=6, mat=kit.xform((0.04, -0.02, 0.0), (0.0, 90.0, 0.0))), "ui_linen_warm")
        pb.add(kit.make_extruded_plate([(0.34, 0.10), (0.52, 0.0), (0.34, -0.10)], thickness=0.04, bevel=0.008, normal_axis="Y", mat=kit.xform((0.0, -0.02, 0.0))), "ui_iron")

    elif name == "role_orb":
        # Matte teal glass orb in bronze claw cradle (zero glow!)
        pb.add(kit.make_sphere(0.32, u_segments=16, v_segments=10, mat=kit.xform((0.0, 0.0, 0.08))), "ui_orb_matte")
        pb.add(kit.make_cylinder(0.24, 0.18, 0.14, segments=14, bevel=0.02, mat=kit.xform((0.0, 0.0, -0.30))), "ui_bronze")
        for side in (-1.0, 1.0):
            pb.add(kit.make_tapered_tube([(side * 0.14, 0.0, -0.24), (side * 0.36, 0.0, 0.0), (side * 0.32, 0.0, 0.24)], [0.042, 0.036, 0.020], segments=6), "ui_bronze")

    elif name == "role_heart":
        h_pts = [
            (0.0, -0.46),
            (0.34, -0.12),
            (0.46, 0.18),
            (0.34, 0.42),
            (0.14, 0.42),
            (0.0, 0.24),
            (-0.14, 0.42),
            (-0.34, 0.42),
            (-0.46, 0.18),
            (-0.34, -0.12),
        ]
        pb.add(kit.make_extruded_plate(h_pts, thickness=0.14, bevel=0.036, normal_axis="Y", smooth=True), "ui_heart_coral")

    elif name == "horn":
        # Marching brass horn (Sound icon)
        pts = [(-0.46, 0.0, -0.06), (-0.18, 0.0, -0.16), (0.14, 0.0, 0.02), (0.36, 0.0, 0.18)]
        pb.add(kit.make_tapered_tube(pts, [0.045, 0.085, 0.16, 0.28], segments=12), "ui_bronze")
        pb.add(_make_torus_ring(0.27, 0.038, major_segs=18, minor_segs=8, normal_axis="Y", mat=kit.xform((0.36, 0.0, 0.18), (0.0, 56.0, 0.0))), "ui_gold_leaf")

    elif name == "lute":
        # Pear-shaped walnut lute (Music icon) — +rot_y tilts +Z toward +X (up-right toward pegbox!)
        pb.add(kit.make_sphere(0.32, u_segments=14, v_segments=10, scale=(0.95, 0.45, 1.15), mat=kit.xform((-0.10, 0.0, -0.16))), "ui_walnut_warm")
        pb.add(kit.make_cylinder(0.10, 0.10, 0.06, segments=14, mat=kit.xform((-0.10, -0.14, -0.12), (90.0, 0.0, 0.0))), "ui_walnut_dark")
        pb.add(kit.make_bevel_box((0.12, 0.09, 0.56), bevel=0.016, segments=1, mat=kit.xform((0.16, 0.0, 0.22), (0.0, 32.0, 0.0))), "ui_walnut")
        pb.add(kit.make_bevel_box((0.18, 0.10, 0.16), bevel=0.018, segments=1, mat=kit.xform((0.35, 0.0, 0.46), (0.0, 58.0, 0.0))), "ui_bronze")

    elif name == "bell":
        # Small tilted shaking hand-bell (Vibration icon) with walnut handle & two motion strokes
        bm_rot = kit.xform((0.0, 0.0, -0.02), (0.0, 20.0, 0.0))
        prof = [
            (0.0, 0.18),
            (0.11, 0.16),
            (0.18, 0.05),
            (0.24, -0.18),
            (0.35, -0.34),
            (0.36, -0.37),
            (0.0, -0.37),
        ]
        pb.add(kit.make_lathe(prof, segments=18, smooth=True, mat=bm_rot), "ui_bronze")
        # Swinging golden clapper ball peeking out below rim
        pb.add(kit.make_sphere(0.075, u_segments=10, v_segments=6, mat=bm_rot @ kit.xform((0.04, 0.0, -0.40))), "ui_gold_leaf")
        # Turned walnut handle at top of hand-bell
        pb.add(kit.make_cylinder(0.058, 0.068, 0.26, segments=10, mat=bm_rot @ kit.xform((0.0, 0.0, 0.30))), "ui_walnut")
        pb.add(kit.make_sphere(0.072, u_segments=10, v_segments=6, mat=bm_rot @ kit.xform((0.0, 0.0, 0.44))), "ui_walnut_dark")
        # Two crisp curved motion strokes flanking the shaking bell
        stroke_l = [(-0.39, -0.02, 0.20), (-0.49, -0.02, 0.02), (-0.47, -0.02, -0.18)]
        stroke_r = [(0.34, -0.02, 0.22), (0.48, -0.02, 0.06), (0.49, -0.02, -0.14)]
        pb.add(kit.make_tapered_tube(stroke_l, [0.026, 0.032, 0.026], segments=6), "ui_ink")
        pb.add(kit.make_tapered_tube(stroke_r, [0.026, 0.032, 0.026], segments=6), "ui_ink")

    elif name == "check":
        # Clean right-facing tick mark (short \ left leg, long / right leg meeting at bottom elbow)
        pb.add(kit.make_bevel_box((0.40, 0.12, 0.13), bevel=0.025, segments=1, mat=kit.xform((-0.26, -0.004, -0.08), (0.0, 45.0, 0.0))), "ui_teal")
        pb.add(kit.make_bevel_box((0.76, 0.12, 0.13), bevel=0.025, segments=1, mat=kit.xform((0.11, 0.0, 0.05), (0.0, -45.0, 0.0))), "ui_teal")

    elif name == "fort_node":
        # Tiny miniature fort keep token for map cloth!
        pb.add(kit.make_cylinder(0.46, 0.48, 0.14, segments=12, bevel=0.02, mat=kit.xform((0.0, 0.0, -0.28))), "ui_bronze")
        pb.add(kit.make_bevel_box((0.54, 0.44, 0.42), bevel=0.04, segments=1, mat=kit.xform((0.0, 0.0, -0.02))), "stone_ivory")
        for sx in (-0.26, 0.26):
            pb.add(kit.make_cylinder(0.14, 0.15, 0.48, segments=10, mat=kit.xform((sx, -0.04, 0.04))), "stone_ivory_alt")
            pb.add(kit.make_cylinder(0.19, 0.0, 0.30, segments=10, mat=kit.xform((sx, -0.04, 0.42))), "roof_terracotta")
        pb.add(kit.make_bevel_box((0.18, 0.10, 0.22), bevel=0.02, segments=1, mat=kit.xform((0.0, -0.20, -0.08))), "ui_walnut_dark")

    else:
        raise ValueError(f"Unknown icon: {name}")

    parts.append(pb)
    return kit.finalize_model(f"UI_Icon_{name}", parts, ao_dist=0.14, ao_rays=16, single_mesh_join=True)


# ---------------------------------------------------------------------------
# Look miniatures (T13: frame_amber, banner_grove, champion_skin)
# ---------------------------------------------------------------------------

def build_look_frame_amber() -> bpy.types.Object:
    """Stone unit base whose rim is a thick amber and bronze ring, empty in the middle."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("look_frame_amber", pivot=(0.0, 0.0, 0.0))

    # Chunky bevelled stone unit base with a clean recessed empty flat middle
    stone_prof = [
        (0.0, 0.0),
        (0.49, 0.0),
        (0.54, 0.035),
        (0.52, 0.125),
        (0.47, 0.155),
        (0.365, 0.155),
        (0.350, 0.120),
        (0.0, 0.120),
    ]
    pb.add(kit.make_lathe(stone_prof, segments=16, smooth=True, sharp_angle_deg=55.0), "stone_base")

    # Outer bronze collar ring framing the stone lip
    pb.add(
        _make_torus_ring(0.465, 0.064, major_segs=32, minor_segs=12, normal_axis="Z", mat=kit.xform((0.0, 0.0, 0.155))),
        "ui_bronze",
    )
    # Thick amber upper rim ring enclosing the empty stone centre
    pb.add(
        _make_torus_ring(0.415, 0.072, major_segs=28, minor_segs=12, normal_axis="Z", mat=kit.xform((0.0, 0.0, 0.215))),
        "ui_amber",
    )
    # Four bronze rim clasps with gold studs to break the circular silhouette cleanly at 100 px
    for ang_deg in (45.0, 135.0, 225.0, 315.0):
        ang = math.radians(ang_deg)
        cx = math.cos(ang) * 0.440
        cy = math.sin(ang) * 0.440
        pb.add(
            kit.make_bevel_box(
                (0.095, 0.165, 0.155),
                bevel=0.020,
                segments=1,
                mat=kit.xform((cx, cy, 0.195), (0.0, 0.0, ang_deg - 90.0)),
            ),
            "ui_bronze",
        )
        pb.add(
            kit.make_sphere(
                0.030,
                u_segments=8,
                v_segments=5,
                scale=(1.0, 1.0, 0.65),
                mat=kit.xform((cx, cy, 0.282)),
            ),
            "ui_gold_leaf",
        )

    parts.append(pb)
    return kit.finalize_model("UI_Look_FrameAmber", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_look_banner_grove() -> bpy.types.Object:
    """Standing campaign banner: green cloth with a cream leaf, bronze pole foot."""
    parts: List[kit.PartBuilder] = []
    pb = kit.PartBuilder("look_banner_grove", pivot=(0.0, 0.0, 0.0))

    # Heavy stepped bronze pole foot pedestal
    foot_prof = [
        (0.0, 0.0),
        (0.32, 0.0),
        (0.35, 0.03),
        (0.30, 0.09),
        (0.18, 0.12),
        (0.13, 0.20),
        (0.085, 0.24),
        (0.0, 0.24),
    ]
    pb.add(kit.make_lathe(foot_prof, segments=16, smooth=True, sharp_angle_deg=55.0), "ui_bronze")
    pb.add(
        kit.make_cylinder(0.098, 0.098, 0.06, segments=12, bevel=0.012, mat=kit.xform((0.0, 0.0, 0.255))),
        "ui_gold_leaf",
    )
    for ang_deg in (30.0, 150.0, 270.0):
        ang = math.radians(ang_deg)
        pb.add(
            kit.make_sphere(0.036, u_segments=8, v_segments=5, mat=kit.xform((math.cos(ang) * 0.26, math.sin(ang) * 0.26, 0.095))),
            "ui_bronze_dark",
        )

    # Vertical wooden pole standing in the foot, offset slightly behind the cloth
    pb.add(kit.make_cylinder(0.058, 0.050, 1.38, segments=10, mat=kit.xform((0.0, 0.055, 0.86))), "ui_walnut")
    pb.add(kit.make_cylinder(0.072, 0.072, 0.055, segments=12, bevel=0.01, mat=kit.xform((0.0, 0.055, 1.50))), "ui_gold_leaf")
    pb.add(kit.make_sphere(0.098, u_segments=12, v_segments=8, scale=(1.0, 1.0, 1.18), mat=kit.xform((0.0, 0.055, 1.62))), "ui_bronze")

    # Horizontal bronze crossbar + finials + hanging rings
    pb.add(kit.make_cylinder(0.048, 0.048, 1.08, segments=12, mat=kit.xform((0.0, 0.0, 1.40), (0.0, 90.0, 0.0))), "ui_bronze")
    pb.add(kit.make_bevel_box((0.12, 0.14, 0.12), bevel=0.02, segments=1, mat=kit.xform((0.0, 0.03, 1.40))), "ui_bronze_dark")
    for sx in (-0.56, 0.56):
        pb.add(kit.make_sphere(0.072, u_segments=10, v_segments=6, mat=kit.xform((sx, 0.0, 1.40))), "ui_gold_leaf")
    for rx in (-0.34, 0.0, 0.34):
        pb.add(
            _make_torus_ring(0.068, 0.020, major_segs=14, minor_segs=8, normal_axis="Y", mat=kit.xform((rx, -0.008, 1.38))),
            "ui_gold_leaf",
        )

    # Green swallowtail cloth hanging clearly above the bronze pole foot
    cloth_pts = [
        (-0.43, 1.34),
        (0.43, 1.34),
        (0.45, 0.44),
        (0.0, 0.66),
        (-0.45, 0.44),
    ]
    pb.add(
        kit.make_extruded_plate(cloth_pts, thickness=0.068, bevel=0.018, normal_axis="Y", smooth=True),
        "ui_grove",
    )
    # Dark green top hem sleeve along the crossbar
    pb.add(
        kit.make_bevel_box((0.88, 0.092, 0.11), bevel=0.018, segments=1, mat=kit.xform((0.0, 0.0, 1.31))),
        "ui_grove_dark",
    )
    # Bold cream leaf emblem centred on the front face of the green cloth
    pb.add(
        kit.make_leaf(length=0.52, width=0.34, thickness=0.048, arch=0.0, mat=kit.xform((0.0, -0.052, 0.71))),
        "ui_linen_tag",
    )
    # Dark green central leaf stem/vein for crisp silhouette readability at 100 px
    pb.add(
        kit.make_cylinder(0.020, 0.012, 0.40, segments=6, mat=kit.xform((0.0, -0.074, 0.88))),
        "ui_grove_dark",
    )

    parts.append(pb)
    return kit.finalize_model("UI_Look_BannerGrove", parts, ao_dist=0.18, ao_rays=16, single_mesh_join=True)


def build_look_champion() -> bpy.types.Object:
    """Ember Guard recoloured in deep teal and cream armour with bronze trim."""
    overrides = {
        "ember_red": _ms("#2F6E68", warm_shadow=False, top_shift=0.22, edge_shift=0.30, bottom_dark=0.66, crease_dark=0.46, ao_strength=0.44, height_strength=0.12, variation=0.020),
        "ember_red_dark": _ms("#1F4F4A", warm_shadow=False, top_shift=0.18, edge_shift=0.24, bottom_dark=0.62, crease_dark=0.42, ao_strength=0.48, height_strength=0.10, variation=0.018),
        "ember_red_bright": _ms("#F3E6CA", warm_shadow=True, top_shift=0.18, edge_shift=0.24, bottom_dark=0.76, crease_dark=0.58, ao_strength=0.36, height_strength=0.10, variation=0.016),
        "gold": _ms("#C49350", warm_shadow=True, top_shift=0.30, edge_shift=0.38, bottom_dark=0.62, crease_dark=0.40, ao_strength=0.42, height_strength=0.10, variation=0.022),
        "bronze": _ms("#B07F42", warm_shadow=True, top_shift=0.26, edge_shift=0.34, bottom_dark=0.60, crease_dark=0.38, ao_strength=0.44, height_strength=0.10, variation=0.022),
        "flame_core": _ms("#2F6E68", warm_shadow=False, top_shift=0.22, edge_shift=0.30, bottom_dark=0.66, crease_dark=0.46, ao_strength=0.36, height_strength=0.10, variation=0.016),
    }
    saved = {k: kit.PALETTE[k] for k in overrides}
    kit.PALETTE.update(overrides)
    try:
        return units.build_e01_ember_guard()
    finally:
        kit.PALETTE.update(saved)


# ---------------------------------------------------------------------------
# Asset Registry (exact filename, resolution, tilt/yaw, margin, builder)
# ---------------------------------------------------------------------------

def _build_scene_fort(open_doors: bool = False) -> bpy.types.Object:
    root = env.build_gate_fort()
    if open_doors:
        for ch in root.children:
            if ch.name == "door_left":
                ch.rotation_euler = Euler((0.0, 0.0, math.radians(-58.0)), "XYZ")
            elif ch.name == "door_right":
                ch.rotation_euler = Euler((0.0, 0.0, math.radians(58.0)), "XYZ")
    return root


def _build_asset_list() -> List[Tuple[str, int, int, float, float, float, Callable[[], bpy.types.Object]]]:
    # Tuple: (stem_name, width, height, tilt_x_deg, yaw_z_deg, margin, builder_fn)
    items: List[Tuple[str, int, int, float, float, float, Callable[[], bpy.types.Object]]] = []

    # 1. Main button — 5 states (identical framing!)
    for st in ("rest", "pressed", "chosen", "disabled", "expensive"):
        items.append((f"btn_main_{st}", 760, 240, 12.0, 0.0, 1.18, lambda s=st: build_main_button(s)))

    # 2. Core controls
    items.append(("btn_pause", 168, 168, 12.0, 0.0, 1.18, lambda: build_round_button("pause")))
    items.append(("btn_back", 168, 168, 12.0, 0.0, 1.18, lambda: build_round_button("back")))
    items.append(("btn_tag_linen", 540, 180, 10.0, 0.0, 1.18, build_linen_tag_button))
    items.append(("switch_strap_on", 330, 132, 10.0, 0.0, 1.18, lambda: build_strap_switch(True)))
    items.append(("switch_strap_off", 330, 132, 10.0, 0.0, 1.18, lambda: build_strap_switch(False)))
    items.append(("wax_tag_front", 360, 120, 8.0, 0.0, 1.14, lambda: build_wax_tag(False)))
    items.append(("wax_tag_back", 360, 120, 8.0, 0.0, 1.14, lambda: build_wax_tag(True)))
    items.append(("health_bar", 162, 24, 0.0, 0.0, 1.04, build_health_bar))

    # 3. The 16 containers of UI_MOMENTS.csv + title plaque & level scales variant
    items.append(("container_tray_drawer", 1080, 324, 14.0, 0.0, 1.10, build_container_tray_drawer))
    items.append(("container_battle_banner", 980, 340, 8.0, 0.0, 1.14, build_container_battle_banner))
    items.append(("container_map_cloth", 1080, 1540, 6.0, 0.0, 1.04, build_container_map_cloth))
    items.append(("container_field_report", 900, 1240, 10.0, 0.0, 1.12, build_container_field_report))
    items.append(("container_mini_case", 780, 1220, 10.0, 0.0, 1.08, build_container_mini_case))
    items.append(("container_mini_case_looks", 920, 1080, 12.0, 0.0, 1.10, build_container_mini_case_looks))
    items.append(("container_victory_banner", 900, 1060, 8.0, 0.0, 1.10, build_container_victory_banner))
    items.append(("container_torn_pennant", 920, 1140, 8.0, 0.0, 1.10, build_container_torn_pennant))
    items.append(("container_sand_timer", 920, 560, 18.0, -8.0, 1.16, build_container_sand_timer))
    items.append(("container_trunk", 980, 1040, 14.0, 0.0, 1.12, build_container_trunk))
    items.append(("container_seal_rail", 900, 1560, 6.0, 0.0, 1.06, build_container_seal_rail))
    items.append(("container_seal_ring_tags", 880, 960, 8.0, 0.0, 1.12, build_container_seal_ring_tags))
    items.append(("title_plaque_linen", 760, 240, 8.0, 0.0, 1.14, build_title_plaque_linen))
    items.append(("container_marching_order", 960, 680, 10.0, 0.0, 1.12, build_container_marching_order))
    for fill in (1, 2, 3, 4):
        items.append((f"container_purse_{fill}", 520, 520, 18.0, 0.0, 1.18, lambda f=fill: build_container_purse(f)))
    items.append(("container_crate", 920, 860, 18.0, -8.0, 1.14, build_container_crate))
    items.append(("container_chalk_slate", 900, 1040, 10.0, 0.0, 1.14, build_container_chalk_slate))

    # 3b. Scout cloth pennants & bronze holder (Item 2)
    items.append(("pennant_ember", 360, 460, 10.0, -6.0, 1.14, lambda: build_pennant("ember")))
    items.append(("pennant_frost", 360, 460, 10.0, -6.0, 1.14, lambda: build_pennant("frost")))
    items.append(("pennant_grove", 360, 460, 10.0, -6.0, 1.14, lambda: build_pennant("grove")))
    items.append(("pennant_furled", 280, 420, 10.0, -6.0, 1.14, build_pennant_furled))
    items.append(("pennant_holder", 240, 160, 16.0, 0.0, 1.16, build_pennant_holder))

    # 3c. Per-screen matte border table props (Item 3)
    for pn, pw, ph, ptx in (
        ("compass", 200, 200, 4.0),
        ("spyglass", 260, 140, 8.0),
        ("felt_cloth", 240, 200, 6.0),
        ("oil_can", 220, 220, 14.0),
        ("quill_ink", 240, 220, 10.0),
        ("coins", 220, 200, 6.0),
        ("crowbar", 260, 180, 8.0),
        ("weights", 220, 200, 16.0),
    ):
        items.append((f"prop_{pn}", pw, ph, ptx, 0.0, 1.18, lambda n=pn: build_prop(n)))

    # 4. Small modelled icons
    icon_names = (
        "coin", "credit", "star_full", "star_empty",
        "faction_ember", "faction_grove", "faction_frost",
        "role_shield", "role_sword", "role_bow", "role_orb", "role_heart",
        "horn", "lute", "bell", "check", "fort_node",
    )
    for ic in icon_names:
        items.append((f"icon_{ic}", 168, 168, 10.0, 0.0, 1.22, lambda n=ic: build_icon(n)))

    # 5. Real units (all 12 across units.py, units_ember2.py, units_grove.py, units_frost2.py)
    unit_builders = [
        ("unit_E01", units.build_e01_ember_guard),
        ("unit_E02", units.build_e02_flame_knight),
        ("unit_E03", units.build_e03_fire_mage),
        ("unit_E04", units_ember2.build_e04_phoenix),
        ("unit_G01", units_grove.build_g01_treant),
        ("unit_G02", units_grove.build_g02_thorn_archer),
        ("unit_G03", units_grove.build_g03_fairy),
        ("unit_G04", units_grove.build_g04_moss_guardian),
        ("unit_F01", units.build_f01_ice_knight),
        ("unit_F02", units_frost2.build_f02_frost_witch),
        ("unit_F03", units_frost2.build_f03_snow_golem),
        ("unit_F04", units_frost2.build_f04_winter_spirit),
    ]
    for stem, bfn in unit_builders:
        items.append((stem, 420, 460, 16.0, -18.0, 1.16, bfn))

    # 6. All 5 forts (env.py + forts.py) & setting prop
    items.append(("fort_gate", 640, 560, 18.0, -12.0, 1.14, lambda: _build_scene_fort(False)))
    items.append(("fort_gate_captured", 640, 560, 18.0, -12.0, 1.14, lambda: _build_scene_fort(True)))
    items.append(("fort_mini", 240, 220, 30.0, -18.0, 1.16, lambda: _build_scene_fort(False)))
    items.append(("fort_rune_citadel", 640, 560, 18.0, -12.0, 1.14, forts.build_rune_citadel))
    items.append(("fort_twin_spires", 640, 560, 18.0, -12.0, 1.14, forts.build_twin_spires))
    items.append(("fort_living_fortress", 640, 560, 18.0, -12.0, 1.14, forts.build_living_fortress))
    items.append(("fort_crystal_sanctuary", 640, 560, 18.0, -12.0, 1.14, forts.build_crystal_sanctuary))
    items.append(("env_brazier", 240, 300, 18.0, -12.0, 1.20, env.build_brazier))

    # 7. Cosmetic looks (T13)
    items.append(("look_frame_amber", 420, 380, 28.0, -15.0, 1.16, build_look_frame_amber))
    items.append(("look_banner_grove", 420, 460, 16.0, -15.0, 1.16, build_look_banner_grove))
    items.append(("look_champion", 420, 460, 16.0, -18.0, 1.16, build_look_champion))

    return items


def _render_seal_family(out_dir: str, samples: int, engine: str, only_set: Optional[set], manifest: Dict[str, dict]) -> None:
    """Renders container_seal_ring.png and seal_seg_0..7.png on one locked orthographic frame."""
    names = ["container_seal_ring"] + [f"seal_seg_{i}" for i in range(8)]
    if only_set is not None and not any(n in only_set for n in names):
        return

    w, h = 420, 420
    # Compute shared bounding box from full ring first
    kit.clear_scene()
    scene = bpy.context.scene
    _configure_render(scene, w, h, samples, engine)
    _setup_lighting(scene)
    ring = build_container_seal_ring_and_segments("ring")
    bmin, bmax = _visible_world_bbox(ring)
    _create_ortho_camera(scene, bmin, bmax, w, h, tilt_x_deg=12.0, yaw_z_deg=0.0, margin=1.18)

    if only_set is None or "container_seal_ring" in only_set:
        p = os.path.join(out_dir, "container_seal_ring.png")
        _render_to(scene, p)
        manifest["container_seal_ring"] = {"file": "container_seal_ring.png", "width": w, "height": h}

    # Render each segment independently on the EXACT SAME camera/bbox so they overlay cleanly!
    for i in range(8):
        key = f"seal_seg_{i}"
        if only_set is not None and key not in only_set:
            continue
        kit.clear_scene()
        scene = bpy.context.scene
        _configure_render(scene, w, h, samples, engine)
        _setup_lighting(scene)
        build_container_seal_ring_and_segments(f"seg_{i}")
        _create_ortho_camera(scene, bmin, bmax, w, h, tilt_x_deg=12.0, yaw_z_deg=0.0, margin=1.18)
        p = os.path.join(out_dir, f"{key}.png")
        _render_to(scene, p)
        manifest[key] = {"file": f"{key}.png", "width": w, "height": h}


def _render_scales_family(out_dir: str, samples: int, engine: str, only_set: Optional[set], manifest: Dict[str, dict]) -> None:
    """Renders scales and their left-pan front chains on one locked orthographic frame per state."""
    w, h = 940, 860
    configs = [
        ("container_scales_level", "scales_front_chains_level", True),
        ("container_scales", "scales_front_chains_tilted", False),
    ]
    for main_key, chains_key, balanced in configs:
        if only_set is not None and main_key not in only_set and chains_key not in only_set:
            continue
        kit.clear_scene()
        scene = bpy.context.scene
        _configure_render(scene, w, h, samples, engine)
        _setup_lighting(scene)
        root = build_container_scales(balanced=balanced, front_chains_only=False)
        bmin, bmax = _visible_world_bbox(root)
        _create_ortho_camera(scene, bmin, bmax, w, h, tilt_x_deg=10.0, yaw_z_deg=0.0, margin=1.14)
        if only_set is None or main_key in only_set:
            p = os.path.join(out_dir, f"{main_key}.png")
            _render_to(scene, p)
            manifest[main_key] = {"file": f"{main_key}.png", "width": w, "height": h}
            print(f"[parts] rendered {main_key}.png ({w}x{h})", flush=True)

        if only_set is None or chains_key in only_set:
            kit.clear_scene()
            scene = bpy.context.scene
            _configure_render(scene, w, h, samples, engine)
            _setup_lighting(scene)
            build_container_scales(balanced=balanced, front_chains_only=True)
            _create_ortho_camera(scene, bmin, bmax, w, h, tilt_x_deg=10.0, yaw_z_deg=0.0, margin=1.14)
            p = os.path.join(out_dir, f"{chains_key}.png")
            _render_to(scene, p)
            manifest[chains_key] = {"file": f"{chains_key}.png", "width": w, "height": h}
            print(f"[parts] rendered {chains_key}.png ({w}x{h})", flush=True)


def _render_scene_table(out_dir: str, samples: int, engine: str, only_set: Optional[set], manifest: Dict[str, dict]) -> None:
    """Renders scene_table.png full-bleed 1080x2340 (opaque walnut table top seen from above)."""
    if only_set is not None and "scene_table" not in only_set:
        return
    w, h = 1080, 2340
    kit.clear_scene()
    scene = bpy.context.scene
    _configure_render(scene, w, h, samples, engine)
    scene.render.film_transparent = False
    _setup_lighting(scene)
    build_scene_table()

    # Exact full-bleed front ortho camera framed strictly to (-2.30..+2.30, -4.9835..+4.9835)
    cam_data = bpy.data.cameras.new("UI_Cam_Table")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 9.967
    cam_data.clip_start = 0.1
    cam_data.clip_end = 50.0
    cam_obj = bpy.data.objects.new("UI_Cam_Table", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = Vector((0.0, -10.0, 0.0))
    cam_obj.rotation_euler = Vector((0.0, 1.0, 0.0)).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam_obj

    p = os.path.join(out_dir, "scene_table.png")
    _render_to(scene, p)
    manifest["scene_table"] = {"file": "scene_table.png", "width": w, "height": h}
    print(f"[parts] rendered scene_table.png ({w}x{h})", flush=True)


def _parse_args() -> Tuple[str, Optional[set], int, str]:
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1:]
    else:
        argv = []
    out_dir = os.path.join(SCRIPT_DIR, "_parts")
    only_set: Optional[set] = None
    samples = 24
    engine = "CYCLES"
    i = 0
    while i < len(argv):
        tok = argv[i]
        if tok == "--out" and i + 1 < len(argv):
            out_dir = os.path.abspath(argv[i + 1])
            i += 2
        elif tok == "--only" and i + 1 < len(argv):
            only_set = {s.strip() for s in argv[i + 1].split(",") if s.strip()}
            i += 2
        elif tok == "--samples" and i + 1 < len(argv):
            samples = max(4, int(argv[i + 1]))
            i += 2
        elif tok == "--engine" and i + 1 < len(argv):
            engine = argv[i + 1].strip()
            i += 2
        else:
            i += 1
    return out_dir, only_set, samples, engine


def main() -> None:
    register_ui_styles()
    out_dir, only_set, samples, engine = _parse_args()
    os.makedirs(out_dir, exist_ok=True)

    manifest_path = os.path.join(out_dir, "manifest.json")
    manifest: Dict[str, dict] = {}
    if os.path.exists(manifest_path) and only_set is not None:
        try:
            with open(manifest_path, "r", encoding="utf-8") as fh:
                manifest = json.load(fh)
        except Exception:
            manifest = {}

    _render_seal_family(out_dir, samples, engine, only_set, manifest)
    _render_scales_family(out_dir, samples, engine, only_set, manifest)
    _render_scene_table(out_dir, samples, engine, only_set, manifest)

    for stem, w, h, tilt_x, yaw_z, margin, builder in _build_asset_list():
        if only_set is not None and stem not in only_set:
            continue
        kit.clear_scene()
        scene = bpy.context.scene
        _configure_render(scene, w, h, samples, engine)
        _setup_lighting(scene)
        root = builder()
        bmin, bmax = _visible_world_bbox(root)
        _create_ortho_camera(scene, bmin, bmax, w, h, tilt_x_deg=tilt_x, yaw_z_deg=yaw_z, margin=margin)
        out_path = os.path.join(out_dir, f"{stem}.png")
        _render_to(scene, out_path)
        manifest[stem] = {"file": f"{stem}.png", "width": w, "height": h}
        print(f"[parts] rendered {stem}.png ({w}x{h})", flush=True)

    with open(manifest_path, "w", encoding="utf-8") as fh:
        json.dump(manifest, fh, indent=2, sort_keys=True)
    print(f"[parts] DONE: {len(manifest)} entries in {out_dir}", flush=True)


if __name__ == "__main__":
    try:
        main()
    except Exception:
        traceback.print_exc()
        sys.exit(1)
