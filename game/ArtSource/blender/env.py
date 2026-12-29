"""Environment & setting builders for T04 art exemplar (hand-painted miniature).

Builds modular tabletop castle setting pieces (all facing -Y in Blender -> +Z in Unity):
  - GroundCell_A / GroundCell_B  (1x1m stone tiles, two warm stone tints)
  - GrassGround                  (6x10m tabletop diorama board with central sandy path)
  - GateFort                     (two towers w/ red conical roofs, crenellated wall,
                                  radial arch, separate openable door_left/door_right, flag)
  - RuneSeal                     (separate arch seal disc w/ glowing diamond rune)
  - Wall                         (modular crenellated stone wall w/ mini banner)
  - PineTree                     (4-tier scalloped conifer on mossy mound)
  - Bush                         (clustered rounded foliage puffs + cream blossoms)
  - Rocks                        (3 chunky faceted boulders w/ moss cap)
  - Brazier                      (stone/bronze bowl w/ glowing coal bed + layered flames)
  - Banner                       (wooden pole w/ billowing red pennant & gold diamond)
"""

from __future__ import annotations

import math
from typing import List, Tuple

import bmesh
import bpy
from mathutils import Vector

from kit import (
    PartBuilder,
    finalize_model,
    make_bevel_box,
    make_bent_ribbon,
    make_cylinder,
    make_extruded_plate,
    make_flame_tongue,
    make_icosphere,
    make_lathe,
    make_sphere,
    make_tapered_tube,
    make_wedge_arch,
    xform,
)


# ---------------------------------------------------------------------------
# Ground Cells (1.0 x 1.0 m stone slab, two warm tints; ~180 tris each)
# ---------------------------------------------------------------------------

def _build_ground_cell(root_name: str, top_style: str, rim_style: str) -> bpy.types.Object:
    parts: List[PartBuilder] = []
    pb = PartBuilder("mesh", pivot=(0.0, 0.0, 0.0))

    # Main chunky bevelled stone tile (0.94m so subtle tabletop gaps appear in a 2x4 grid)
    pb.add(
        make_bevel_box((0.94, 0.94, 0.14), bevel=0.032, segments=1, taper_bottom=(1.04, 1.04), mat=xform((0.0, 0.0, 0.07))),
        rim_style,
    )
    # Slightly raised smooth inner sandstone face cushion
    pb.add(
        make_bevel_box((0.80, 0.80, 0.045), bevel=0.018, segments=1, mat=xform((0.0, 0.0, 0.142))),
        top_style,
    )
    # Two subtle inlaid stone accent studs / corner bevel chips for painterly variation
    pb.add(
        make_bevel_box((0.18, 0.09, 0.02), bevel=0.008, segments=1, mat=xform((0.26, -0.34, 0.148))),
        rim_style,
    )
    pb.add(
        make_bevel_box((0.14, 0.11, 0.02), bevel=0.008, segments=1, mat=xform((-0.28, 0.30, 0.148))),
        rim_style,
    )
    parts.append(pb)
    return finalize_model(root_name, parts, ao_dist=0.22, ao_rays=10, single_mesh_join=True)


def build_ground_cell_a() -> bpy.types.Object:
    return _build_ground_cell("IMS_Env_GroundCell_A", "stone_tile_a", "stone_base")


def build_ground_cell_b() -> bpy.types.Object:
    return _build_ground_cell("IMS_Env_GroundCell_B", "stone_tile_b", "stone_ivory_alt")


# ---------------------------------------------------------------------------
# Grass Ground Piece (6 x 10 m diorama slab with central sandy path; ~320 tris)
# ---------------------------------------------------------------------------

def build_grass_ground() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    pb = PartBuilder("mesh", pivot=(0.0, 0.0, 0.0))

    # Thick walnut diorama plinth slab (6 x 10 m, top surface at z = 0.0)
    pb.add(
        make_bevel_box((6.0, 10.0, 0.56), bevel=0.10, segments=1, taper_bottom=(0.985, 0.99), mat=xform((0.0, 0.0, -0.30))),
        "earth_walnut",
    )

    # Sculpted sage-green grass top grid (subtle undulating borders, clean flat center for cells)
    bm_top = bmesh.new()
    nx, ny = 6, 8
    w, d = 5.92, 9.92
    verts = []
    for iy in range(ny + 1):
        row = []
        v = (iy / ny) * 2.0 - 1.0
        y = v * (d * 0.5)
        for ix in range(nx + 1):
            u = (ix / nx) * 2.0 - 1.0
            x = u * (w * 0.5)
            # Slight raised grassy embankment along outer edges only
            edge_dist = max(abs(u) - 0.72, 0.0)
            z = 0.015 + 0.08 * edge_dist + 0.015 * math.sin(u * 3.0) * math.cos(v * 2.5) * edge_dist
            # Gently dip center battle path slightly
            if abs(x) < 1.25 and abs(y) < 3.6:
                z = -0.008
            # Clean tapered lip at very perimeter
            if ix == 0 or ix == nx or iy == 0 or iy == ny:
                z -= 0.035
            row.append(bm_top.verts.new(Vector((x, y, z))))
        verts.append(row)
    for iy in range(ny):
        for ix in range(nx):
            f = bm_top.faces.new([verts[iy][ix], verts[iy][ix + 1], verts[iy + 1][ix + 1], verts[iy + 1][ix]])
            f.smooth = True
    bmesh.ops.recalc_face_normals(bm_top, faces=bm_top.faces)
    pb.add(bm_top, "grass_sage")

    # Warm recessed sandy path running from Gate Fort (+Y) down center aisle
    pb.add(
        make_bevel_box((1.55, 8.2, 0.04), bevel=0.015, segments=1, mat=xform((0.0, 0.25, -0.005))),
        "path_sand",
    )
    # Cross-border sandy clash strip separating enemy 2x4 & player 2x4 rows
    pb.add(
        make_bevel_box((4.45, 0.85, 0.035), bevel=0.014, segments=1, mat=xform((0.0, -0.35, -0.003))),
        "path_sand",
    )
    # Two subtle border stone edging slabs flanking the top approach toward the gate
    pb.add(
        make_bevel_box((0.28, 1.85, 0.09), bevel=0.024, segments=1, mat=xform((1.02, 3.25, 0.02))),
        "stone_base",
        mirror_x=True,
    )
    parts.append(pb)
    return finalize_model("IMS_Env_GrassGround", parts, ao_dist=0.55, ao_rays=10, single_mesh_join=True)


# ---------------------------------------------------------------------------
# Gate Fort (two towers w/ red conical roofs, arch, openable double doors, flag)
# Target budget: ~3,800 - 4,900 tris (max 6,000!)
# ---------------------------------------------------------------------------

def _add_tower(pb: PartBuilder, side_x: float) -> None:
    """Single flanking round castle tower with battered skirt, parapet & red conical roof."""
    cx = side_x
    cy = 0.02

    # Flared battered stone tower drum
    drum_prof = [
        (0.0, 0.0),
        (0.92, 0.0),
        (0.86, 0.42),
        (0.70, 0.62),
        (0.68, 1.72),
        (0.77, 1.82),
        (0.80, 2.15),
        (0.72, 2.15),
        (0.72, 1.98),
        (0.0, 1.98),
    ]
    pb.add(make_lathe(drum_prof, segments=12, smooth=True, sharp_angle_deg=48.0, mat=xform((cx, cy, 0.0))), "stone_ivory")

    # Lower stone accent course belt
    pb.add(
        make_lathe([(0.70, 1.24), (0.75, 1.24), (0.75, 1.36), (0.70, 1.36)], segments=12, cap_bottom=False, cap_top=False, mat=xform((cx, cy, 0.0))),
        "stone_trim",
    )

    # Dark arched narrow arrow-slit window on front face (-Y)
    pb.add(
        make_bevel_box((0.20, 0.14, 0.36), bevel=0.03, segments=1, mat=xform((cx, cy - 0.66, 1.12))),
        "wood_dark",
    )
    pb.add(
        make_bevel_box((0.28, 0.10, 0.07), bevel=0.015, segments=1, mat=xform((cx, cy - 0.69, 0.92))),
        "stone_trim",
    )

    # 6 chunky bevelled parapet merlons around tower collar
    for i in range(6):
        ang = math.radians(i * 60.0 + 30.0)
        mx = cx + math.cos(ang) * 0.72
        my = cy + math.sin(ang) * 0.72
        pb.add(
            make_bevel_box((0.30, 0.22, 0.28), bevel=0.03, segments=1, mat=xform((mx, my, 2.24), (0.0, 0.0, i * 60.0 + 30.0 + 90.0))),
            "stone_ivory_alt" if i % 2 else "stone_ivory",
        )

    # Terracotta red conical shingle-ringed roof (stepped profile catches painted rim light!)
    roof_prof = [
        (0.0, 2.12),
        (1.00, 2.12),
        (0.84, 2.38),
        (0.88, 2.40),
        (0.64, 2.74),
        (0.67, 2.76),
        (0.41, 3.12),
        (0.43, 3.14),
        (0.16, 3.48),
        (0.0, 3.68),
    ]
    pb.add(make_lathe(roof_prof, segments=12, smooth=True, sharp_angle_deg=35.0, mat=xform((cx, cy, 0.0))), "roof_terracotta")

    # Gold roof finial collar & orb
    pb.add(make_sphere(0.105, u_segments=8, v_segments=5, mat=xform((cx, cy, 3.70))), "gold")

    # Base grass tuft + flanking rock hugging the battered skirt
    pb.add(
        make_icosphere(0.24, subdivisions=1, scale=(1.2, 0.85, 0.62), mat=xform((cx + (0.62 if side_x > 0 else -0.62), cy - 0.56, 0.14), (0.0, 0.0, 25.0))),
        "stone_rock",
    )
    pb.add(
        make_icosphere(0.20, subdivisions=1, scale=(1.25, 0.9, 0.52), mat=xform((cx + (0.28 if side_x > 0 else -0.28), cy - 0.78, 0.10))),
        "grass_sage",
    )


def _add_fort_door_leaf(pb: PartBuilder, side_sign: float) -> None:
    """One half of the wooden arched double door.

    `side_sign = +1.0` for left door (viewer's right, hinged at x=+0.76),
    `side_sign = -1.0` for right door (viewer's left, hinged at x=-0.76).
    """
    hinge_x = side_sign * 0.76
    door_y = -0.18
    # Arched outer silhouette matching the stone arch curve
    # Local outline spans u from 0 (center seam) to 0.75 (hinge edge)
    pts = [
        (0.0, 0.0),
        (side_sign * 0.75, 0.0),
        (side_sign * 0.75, 1.18),
        (side_sign * 0.58, 1.46),
        (side_sign * 0.30, 1.64),
        (0.0, 1.70),
    ]
    if side_sign < 0.0:
        pts = list(reversed(pts))
    pb.add(
        make_extruded_plate(pts, thickness=0.11, bevel=0.015, normal_axis="Y", smooth=True, mat=xform((0.0, door_y, 0.02))),
        "wood",
    )
    # Recessed dark plank divider grooves (2 slim vertical strips per leaf)
    for frac in (0.25, 0.52):
        px = side_sign * frac * 0.75
        h = 1.62 if frac < 0.4 else 1.46
        pb.add(
            make_bevel_box((0.032, 0.125, h), bevel=0.005, segments=1, mat=xform((px, door_y - 0.006, h * 0.5 + 0.03))),
            "wood_dark",
        )
    # Two horizontal bronze/iron hinge straps + studs
    for sz in (0.42, 1.06):
        pb.add(
            make_bevel_box((0.68, 0.05, 0.095), bevel=0.012, segments=1, mat=xform((side_sign * 0.39, door_y - 0.06, sz))),
            "iron_dark",
        )
        pb.add(
            make_sphere(0.036, u_segments=6, v_segments=4, mat=xform((hinge_x - side_sign * 0.10, door_y - 0.085, sz))),
            "gold",
        )
    # Gold diamond door knocker / emblem near center seam
    pb.add(
        make_bevel_box((0.17, 0.055, 0.22), bevel=0.014, segments=1, mat=xform((side_sign * 0.28, door_y - 0.075, 0.80), (0.0, 45.0, 0.0))),
        "gold",
    )


def _add_banner_drape(pb: PartBuilder, x_pos: float, y_pos: float, z_top: float) -> None:
    """Hanging red castle wall banner with gold trim & diamond emblem."""
    # Gold mounting crossbar
    pb.add(make_cylinder(0.042, 0.042, 0.60, segments=7, mat=xform((x_pos, y_pos - 0.02, z_top), (0.0, 90.0, 0.0))), "gold")
    # Swallowtail banner cloth
    outline = [
        (-0.24, 0.0),
        (0.24, 0.0),
        (0.24, -0.78),
        (0.0, -0.96),
        (-0.24, -0.78),
    ]
    pb.add(
        make_extruded_plate(outline, thickness=0.042, bevel=0.010, normal_axis="Y", mat=xform((x_pos, y_pos, z_top - 0.02))),
        "banner_red",
    )
    # Gold diamond emblem
    pb.add(
        make_bevel_box((0.16, 0.035, 0.21), bevel=0.010, segments=1, mat=xform((x_pos, y_pos - 0.028, z_top - 0.42), (0.0, 45.0, 0.0))),
        "gold",
    )


def build_gate_fort() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    body = PartBuilder("fort_body", pivot=(0.0, 0.0, 0.0))

    # Flanking round towers
    _add_tower(body, -2.02)
    _add_tower(body, +2.02)

    # Central wall flanking jambs (leaves real arch opening at x ∈ [-0.76, +0.76])
    body.add(
        make_bevel_box((0.76, 0.96, 2.22), bevel=0.048, segments=1, taper_bottom=(1.04, 1.05), mat=xform((1.14, 0.0, 1.11))),
        "stone_ivory",
        mirror_x=True,
    )
    # Upper wall lintel bridging the gatehouse
    body.add(
        make_bevel_box((3.04, 0.96, 0.72), bevel=0.045, segments=1, mat=xform((0.0, 0.0, 1.98))),
        "stone_ivory",
    )
    # Dark interior backing behind double doors so open doors reveal a shadowy gatehouse
    body.add(
        make_bevel_box((1.62, 0.16, 1.88), bevel=0.02, segments=1, mat=xform((0.0, 0.34, 0.94))),
        "wood_dark",
    )
    # Stone threshold step flush at ground
    body.add(
        make_bevel_box((1.96, 0.56, 0.12), bevel=0.028, segments=1, mat=xform((0.0, -0.34, 0.05))),
        "stone_base",
    )
    # Top cornice trim ledge along central wall
    body.add(
        make_bevel_box((3.12, 1.08, 0.16), bevel=0.03, segments=1, mat=xform((0.0, -0.02, 2.34))),
        "stone_trim",
    )
    # Central wall parapet merlons (5 chunky merlons)
    for mx in (-1.12, -0.56, 0.0, 0.56, 1.12):
        body.add(
            make_bevel_box((0.36, 0.30, 0.32), bevel=0.036, segments=1, mat=xform((mx, -0.32, 2.54))),
            "stone_ivory_alt" if mx == 0.0 else "stone_ivory",
        )
    # Slight decorative step-up pediment crest behind center merlon (frames the arch heroically!)
    body.add(
        make_bevel_box((1.54, 0.44, 0.28), bevel=0.032, segments=1, taper_top=(0.76, 0.90), mat=xform((0.0, -0.22, 2.52))),
        "stone_trim",
    )

    # Radial arch voussoirs (7 chunky bevelled wedge stones framing the doorway)
    n_v = 7
    step = 180.0 / n_v
    for i in range(n_v):
        a0 = i * step + 1.5
        a1 = (i + 1) * step - 1.5
        outer = 1.16 if i == 3 else 1.08  # slightly taller keystone at apex!
        depth = 0.38 if i == 3 else 0.30
        style = "stone_trim" if i % 2 == 0 else "stone_ivory_alt"
        body.add(
            make_wedge_arch(0.76, outer, depth=depth, angle_start_deg=a0, angle_end_deg=a1, bevel=0.022, mat=xform((0.0, -0.38, 0.92))),
            style,
        )

    # Flanking front buttress banners
    _add_banner_drape(body, 1.16, -0.52, 2.08)
    _add_banner_drape(body, -1.16, -0.52, 2.08)

    # Stone pedestal plinths flanking the archway (braziers can sit on or next to them)
    body.add(
        make_bevel_box((0.46, 0.46, 0.16), bevel=0.03, segments=1, mat=xform((1.16, -0.78, 0.08))),
        "stone_base",
        mirror_x=True,
    )

    parts.append(body)

    # Separate openable wooden double doors with hinge pivots on outer edges!
    door_left = PartBuilder("door_left", pivot=(0.76, -0.18, 0.0))
    _add_fort_door_leaf(door_left, +1.0)
    parts.append(door_left)

    door_right = PartBuilder("door_right", pivot=(-0.76, -0.18, 0.0))
    _add_fort_door_leaf(door_right, -1.0)
    parts.append(door_right)

    # Separate waving pennant flags atop BOTH towers (pivot right at each flagpole)
    flag = PartBuilder("flag", pivot=(-2.02, 0.02, 3.92))
    flag.add(make_cylinder(0.032, 0.026, 0.72, segments=6, mat=xform((-2.02, 0.02, 4.02))), "wood_dark")
    flag.add(make_sphere(0.048, u_segments=6, v_segments=4, mat=xform((-2.02, 0.02, 4.38))), "gold")
    flag_rows = [
        [(-2.00, 0.02, 4.32), (-1.78, 0.07, 4.29), (-1.54, -0.02, 4.26), (-1.34, 0.05, 4.22)],
        [(-2.00, 0.02, 4.10), (-1.78, 0.08, 4.08), (-1.54, -0.01, 4.09), (-1.34, 0.06, 4.12)],
        [(-2.00, 0.02, 3.88), (-1.78, 0.07, 3.90), (-1.54, -0.02, 3.95), (-1.34, 0.05, 4.02)],
    ]
    flag.add(make_bent_ribbon(flag_rows, thickness=0.028), "banner_red")
    parts.append(flag)

    flag_r = PartBuilder("flag_r", pivot=(2.02, 0.02, 3.92))
    flag_r.add(make_cylinder(0.032, 0.026, 0.72, segments=6, mat=xform((2.02, 0.02, 4.02))), "wood_dark")
    flag_r.add(make_sphere(0.048, u_segments=6, v_segments=4, mat=xform((2.02, 0.02, 4.38))), "gold")
    flag_r_rows = [
        [(2.04, 0.02, 4.32), (2.26, 0.07, 4.29), (2.50, -0.02, 4.26), (2.70, 0.05, 4.22)],
        [(2.04, 0.02, 4.10), (2.26, 0.08, 4.08), (2.50, -0.01, 4.09), (2.70, 0.06, 4.12)],
        [(2.04, 0.02, 3.88), (2.26, 0.07, 3.90), (2.50, -0.02, 3.95), (2.70, 0.05, 4.02)],
    ]
    flag_r.add(make_bent_ribbon(flag_r_rows, thickness=0.028), "banner_red")
    parts.append(flag_r)

    return finalize_model("IMS_Env_GateFort", parts, ao_dist=0.65, ao_rays=16)


# ---------------------------------------------------------------------------
# Rune Seal (separate disc for arch keystone; ~250 tris)
# ---------------------------------------------------------------------------

def build_rune_seal() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    pb = PartBuilder("mesh", pivot=(0.0, 0.0, 0.0))

    # Outer bevelled bronze-stone ring (centered on origin, facing -Y)
    ring_prof = [
        (0.0, -0.06),
        (0.42, -0.06),
        (0.46, -0.02),
        (0.46, 0.06),
        (0.42, 0.10),
        (0.0, 0.10),
    ]
    pb.add(make_lathe(ring_prof, segments=14, smooth=True, sharp_angle_deg=45.0, mat=xform((0.0, 0.0, 0.0), (90.0, 0.0, 0.0))), "gold")

    # Recessed warm slate-stone inner medallion
    pb.add(
        make_cylinder(0.35, 0.35, 0.09, segments=14, bevel=0.012, mat=xform((0.0, -0.045, 0.0), (90.0, 0.0, 0.0))),
        "iron_dark",
    )
    # Raised glowing diamond rune emblem
    diamond = [(0.0, 0.25), (0.17, 0.0), (0.0, -0.25), (-0.17, 0.0)]
    pb.add(
        make_extruded_plate(diamond, thickness=0.055, bevel=0.012, normal_axis="Y", mat=xform((0.0, -0.095, 0.0))),
        "rune_glow",
    )
    # 4 cardinal rune notch ticks on rim
    for ang in (0.0, 90.0, 180.0, 270.0):
        rad = math.radians(ang)
        pb.add(
            make_bevel_box((0.08, 0.05, 0.11), bevel=0.01, segments=1, mat=xform((math.sin(rad) * 0.39, -0.075, math.cos(rad) * 0.39), (0.0, ang, 0.0))),
            "bronze",
        )
    parts.append(pb)
    return finalize_model("IMS_Env_RuneSeal", parts, ao_dist=0.20, ao_rays=10, single_mesh_join=True)


# ---------------------------------------------------------------------------
# Modular Wall Piece (~320 tris)
# ---------------------------------------------------------------------------

def build_wall() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    pb = PartBuilder("mesh", pivot=(0.0, 0.0, 0.0))

    # Battered foundation plinth
    pb.add(
        make_bevel_box((2.04, 0.88, 0.34), bevel=0.036, segments=1, taper_top=(0.96, 0.90), mat=xform((0.0, 0.0, 0.17))),
        "stone_base",
    )
    # Main stone wall body
    pb.add(
        make_bevel_box((1.98, 0.72, 1.02), bevel=0.04, segments=1, mat=xform((0.0, 0.0, 0.78))),
        "stone_ivory",
    )
    # Top cornice stone lip
    pb.add(
        make_bevel_box((2.04, 0.82, 0.12), bevel=0.025, segments=1, mat=xform((0.0, 0.0, 1.32))),
        "stone_trim",
    )
    # 3 chunky bevelled merlons
    for mx in (-0.64, 0.0, 0.64):
        pb.add(
            make_bevel_box((0.44, 0.32, 0.30), bevel=0.032, segments=1, mat=xform((mx, -0.22, 1.50))),
            "stone_ivory_alt" if mx == 0.0 else "stone_ivory",
        )
    # Hanging mini red/gold banner on front
    _add_banner_drape(pb, 0.0, -0.40, 1.18)
    # Tiny moss/grass tufts hugging wall foot
    pb.add(make_icosphere(0.16, subdivisions=0, scale=(1.4, 0.8, 0.55), mat=xform((0.68, -0.42, 0.08))), "grass_sage", mirror_x=True)
    parts.append(pb)
    return finalize_model("IMS_Env_Wall", parts, ao_dist=0.45, ao_rays=10, single_mesh_join=True)


# ---------------------------------------------------------------------------
# Pine Tree (4-tier scalloped conifer; ~360 tris)
# ---------------------------------------------------------------------------

def build_pine_tree() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    pb = PartBuilder("mesh", pivot=(0.0, 0.0, 0.0))

    # Mossy base mound
    pb.add(
        make_icosphere(0.32, subdivisions=1, scale=(1.15, 1.10, 0.42), mat=xform((0.0, 0.0, 0.04))),
        "grass_sage",
    )
    # Thick slightly curved trunk flaring at base
    pb.add(
        make_tapered_tube(
            [(0.0, 0.0, 0.0), (0.01, -0.01, 0.30), (-0.01, 0.01, 0.62)],
            [0.18, 0.125, 0.095],
            segments=7,
        ),
        "wood_dark",
    )
    # 4 tiered scalloped drooping pine foliage skirts (exact 2 segments per lobe!)
    tiers = [
        (0.42, 0.62, 0.56, 5, "grass_deep"),
        (0.80, 0.52, 0.52, 5, "pine_top"),
        (1.16, 0.40, 0.48, 4, "pine_top"),
        (1.48, 0.27, 0.46, 4, "grass_sage"),
    ]
    for z0, r, h, freq, st in tiers:
        prof = [
            (0.0, z0 + 0.08),
            (r * 0.72, z0 + 0.04),
            (r, z0),
            (r * 0.62, z0 + h * 0.48),
            (0.0, z0 + h),
        ]
        pb.add(
            make_lathe(
                prof,
                segments=freq * 2,
                smooth=True,
                scallop_amp=0.14,
                scallop_freq=freq,
                sharp_angle_deg=48.0,
            ),
            st,
        )
    parts.append(pb)
    return finalize_model("IMS_Env_PineTree", parts, ao_dist=0.38, ao_rays=10, single_mesh_join=True)


# ---------------------------------------------------------------------------
# Bush (clustered chunky foliage puffs + flower buds; ~250 tris)
# ---------------------------------------------------------------------------

def build_bush() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    pb = PartBuilder("mesh", pivot=(0.0, 0.0, 0.0))

    puffs = [
        ((0.0, 0.0, 0.24), 0.30, (1.15, 1.0, 0.88), "grass_sage", 1),
        ((0.25, -0.06, 0.19), 0.23, (1.05, 0.95, 0.84), "grass_deep", 1),
        ((-0.24, 0.05, 0.20), 0.24, (1.08, 0.96, 0.86), "pine_top", 1),
        ((0.05, 0.20, 0.21), 0.22, (1.0, 1.0, 0.88), "grass_deep", 0),
        ((-0.08, -0.18, 0.17), 0.20, (1.1, 0.92, 0.82), "grass_sage", 0),
    ]
    for pos, r, sc, st, subd in puffs:
        if subd == 1:
            pb.add(make_icosphere(r, subdivisions=1, scale=sc, mat=xform(pos)), st)
        else:
            pb.add(make_sphere(r, u_segments=7, v_segments=4, scale=sc, mat=xform(pos)), st)

    # Three tiny cream flower dots
    for fx, fy, fz in ((0.14, -0.22, 0.33), (-0.18, -0.14, 0.30), (0.04, -0.04, 0.48)):
        pb.add(make_icosphere(0.042, subdivisions=0, mat=xform((fx, fy, fz))), "flower_cream")
    parts.append(pb)
    return finalize_model("IMS_Env_Bush", parts, ao_dist=0.28, ao_rays=10, single_mesh_join=True)


# ---------------------------------------------------------------------------
# Rocks (cluster of 3 faceted boulders + moss cap; ~220 tris)
# ---------------------------------------------------------------------------

def build_rocks() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    pb = PartBuilder("mesh", pivot=(0.0, 0.0, 0.0))

    # Hero central boulder
    pb.add(
        make_bevel_box((0.56, 0.48, 0.46), bevel=0.11, segments=1, taper_top=(0.68, 0.72), mat=xform((0.0, 0.0, 0.20), (4.0, -6.0, 18.0)), smooth=False),
        "stone_rock",
    )
    # Soft moss cap hugging hero rock top
    pb.add(
        make_icosphere(0.24, subdivisions=1, scale=(1.1, 0.95, 0.44), mat=xform((-0.04, -0.02, 0.41), (0.0, 8.0, 12.0))),
        "grass_sage",
    )
    # Two flanking angular stones
    pb.add(
        make_bevel_box((0.36, 0.30, 0.28), bevel=0.075, segments=1, taper_top=(0.72, 0.65), mat=xform((0.34, -0.16, 0.12), (-6.0, 10.0, -28.0)), smooth=False),
        "stone_base",
    )
    pb.add(
        make_bevel_box((0.28, 0.26, 0.22), bevel=0.06, segments=1, taper_top=(0.74, 0.74), mat=xform((-0.30, -0.18, 0.09), (8.0, -8.0, 34.0)), smooth=False),
        "stone_rock",
    )
    # Tiny grass tuft between rocks
    pb.add(make_icosphere(0.14, subdivisions=1, scale=(1.2, 0.9, 0.5), mat=xform((0.18, -0.26, 0.05))), "grass_deep")
    parts.append(pb)
    return finalize_model("IMS_Env_Rocks", parts, ao_dist=0.30, ao_rays=10, single_mesh_join=True)


# ---------------------------------------------------------------------------
# Brazier with Flame (stone/bronze bowl + glowing coals + layered flames; ~310 tris)
# ---------------------------------------------------------------------------

def build_brazier() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    pb = PartBuilder("mesh", pivot=(0.0, 0.0, 0.0))

    # Lathed stone & bronze pedestal bowl
    base_prof = [
        (0.0, 0.0),
        (0.24, 0.0),
        (0.22, 0.09),
        (0.13, 0.16),
        (0.11, 0.36),
        (0.16, 0.44),
        (0.0, 0.44),
    ]
    pb.add(make_lathe(base_prof, segments=8, smooth=True, sharp_angle_deg=50.0), "stone_base")

    bowl_prof = [
        (0.0, 0.42),
        (0.22, 0.46),
        (0.30, 0.58),
        (0.28, 0.65),
        (0.22, 0.65),
        (0.20, 0.54),
        (0.0, 0.52),
    ]
    pb.add(make_lathe(bowl_prof, segments=8, smooth=True, sharp_angle_deg=45.0), "bronze")

    # Dark coal bed + glowing orange ember core
    pb.add(make_icosphere(0.20, subdivisions=1, scale=(1.0, 1.0, 0.46), mat=xform((0.0, 0.0, 0.61))), "coal_dark")

    # Layered curved stylized flames
    pb.add(make_flame_tongue(height=0.46, width=0.14, curve_x=0.04, curve_y=0.02, segments=6, mat=xform((0.0, 0.0, 0.58))), "flame_core")
    pb.add(make_flame_tongue(height=0.34, width=0.10, curve_x=-0.05, curve_y=-0.02, segments=5, mat=xform((0.08, -0.02, 0.58), (0.0, 18.0, 20.0))), "flame_mid")
    pb.add(make_flame_tongue(height=0.28, width=0.09, curve_x=0.04, curve_y=0.03, segments=5, mat=xform((-0.07, 0.03, 0.58), (0.0, -16.0, -25.0))), "flame_tip")
    parts.append(pb)
    return finalize_model("IMS_Env_Brazier", parts, ao_dist=0.28, ao_rays=10, single_mesh_join=True)


# ---------------------------------------------------------------------------
# Banner (wooden pole on stone/grass mound + billowing red pennant; ~260 tris)
# ---------------------------------------------------------------------------

def build_banner() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    pb = PartBuilder("mesh", pivot=(0.0, 0.0, 0.0))

    # Stone pebble & grass base mound
    pb.add(make_cylinder(0.22, 0.19, 0.10, segments=8, mat=xform((0.0, 0.0, 0.05))), "stone_base")
    pb.add(make_icosphere(0.18, subdivisions=1, scale=(1.1, 0.95, 0.45), mat=xform((0.08, -0.06, 0.08))), "grass_sage")

    # Wooden pole & gold finial spearhead
    pb.add(make_cylinder(0.042, 0.036, 1.56, segments=7, mat=xform((0.0, 0.0, 0.80))), "wood")
    pb.add(make_cylinder(0.036, 0.036, 0.68, segments=6, mat=xform((0.0, -0.05, 1.44), (0.0, 90.0, 0.0))), "gold")
    pb.add(make_sphere(0.062, u_segments=7, v_segments=4, mat=xform((0.0, 0.0, 1.62))), "gold")

    # Gently billowing red swallowtail banner cloth
    rows = [
        [(-0.24, -0.07, 1.42), (0.0, -0.09, 1.42), (0.24, -0.07, 1.42)],
        [(-0.24, -0.09, 1.06), (0.0, -0.14, 1.06), (0.24, -0.09, 1.06)],
        [(-0.24, -0.06, 0.68), (0.0, -0.12, 0.54), (0.24, -0.06, 0.68)],
    ]
    pb.add(make_bent_ribbon(rows, thickness=0.034), "banner_red")

    # Raised gold diamond emblem on banner front
    pb.add(
        make_bevel_box((0.18, 0.04, 0.23), bevel=0.012, segments=1, mat=xform((0.0, -0.145, 1.06), (0.0, 45.0, 0.0))),
        "gold",
    )
    parts.append(pb)
    return finalize_model("IMS_Env_Banner", parts, ao_dist=0.30, ao_rays=10, single_mesh_join=True)


ENV_BUILDERS = {
    "GroundCell_A": ("IMS_Env_GroundCell_A", build_ground_cell_a),
    "GroundCell_B": ("IMS_Env_GroundCell_B", build_ground_cell_b),
    "GrassGround": ("IMS_Env_GrassGround", build_grass_ground),
    "GateFort": ("IMS_Env_GateFort", build_gate_fort),
    "RuneSeal": ("IMS_Env_RuneSeal", build_rune_seal),
    "Wall": ("IMS_Env_Wall", build_wall),
    "PineTree": ("IMS_Env_PineTree", build_pine_tree),
    "Bush": ("IMS_Env_Bush", build_bush),
    "Rocks": ("IMS_Env_Rocks", build_rocks),
    "Brazier": ("IMS_Env_Brazier", build_brazier),
    "Banner": ("IMS_Env_Banner", build_banner),
}
