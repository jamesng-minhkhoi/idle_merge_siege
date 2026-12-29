"""Ember expansion unit builders (T05).

  - E04 Phoenix (bird perched on stone base, spread layered coral/orange/gold
                 wings as armL/armR, tall crest, curved fan tail feathers)

Same rig-free hierarchy as units.py:
  root -> base, body, head, armL, armR, weapon (child of armR), cape
plus hidden Tier 2 / Tier 3 upgrade objects:
  tier2_trim, tier2_cape, tier3_crest, tier3_laurel
"""

from __future__ import annotations

import math
from typing import List

import bpy

from kit import (
    PartBuilder,
    finalize_model,
    make_bevel_box,
    make_cylinder,
    make_extruded_plate,
    make_flame_tongue,
    make_icosphere,
    make_lathe,
    make_sphere,
    make_tapered_tube,
    xform,
)
from units import BASE_TOP_Z, _add_eyes, _add_laurel_arc, _add_unit_base


def _sample_polyline(pts, t: float):
    t = max(0.0, min(1.0, t))
    scaled = t * (len(pts) - 1)
    idx = min(int(scaled), len(pts) - 2)
    frac = scaled - idx
    p0, p1 = pts[idx], pts[idx + 1]
    return (
        p0[0] + (p1[0] - p0[0]) * frac,
        p0[1] + (p1[1] - p0[1]) * frac,
        p0[2] + (p1[2] - p0[2]) * frac,
    )


def _add_phoenix_wing(pb: PartBuilder, side: float) -> None:
    """Build one readable fan phoenix wing (side=+1 for armL/+X, -1 for armR/-X).

    Short curved arm bone from the shoulder outwards and up, 7 long overlapping
    primary feathers (orange shaft, gold tips) all rooted directly inside the bone
    and fanned from pointing sideways-down at the body to pointing up at the tip,
    plus a front row of 5 shorter coral covert feathers covering the roots.
    Total wingspan stays <= 1.26 units (limit: 1.35).
    """
    # Short curved arm bone arching outwards and up from the shoulder
    bone_pts = [
        (0.14, 0.02, 0.80),
        (0.24, 0.03, 0.90),
        (0.34, 0.05, 0.99),
        (0.42, 0.06, 1.06),
    ]
    pb.add(
        make_tapered_tube(
            [(side * x, y, z) for x, y, z in bone_pts],
            [0.048, 0.042, 0.034, 0.022],
            segments=6,
            smooth=True,
        ),
        "coral_dark",
    )

    # 7 long overlapping primary feathers: (bone_t, angle_deg_from_up, length, half_width, half_thick)
    primary_specs = [
        (0.06, 148.0, 0.30, 0.052, 0.012),
        (0.21, 125.0, 0.33, 0.054, 0.012),
        (0.37, 102.0, 0.35, 0.056, 0.012),
        (0.52,  78.0, 0.33, 0.056, 0.012),
        (0.67,  56.0, 0.34, 0.056, 0.012),
        (0.83,  34.0, 0.36, 0.054, 0.012),
        (0.98,  12.0, 0.37, 0.052, 0.012),
    ]
    for i, (t, ang_deg, length, hw, ht) in enumerate(primary_specs):
        bx, by, bz = _sample_polyline(bone_pts, t)
        y_off = 0.002 + (6 - i) * 0.003
        mat = xform((side * bx, by + y_off, bz), (0.0, side * ang_deg, 0.0))
        # Orange shaft rooted inside the bone (-0.04)
        pb.add(
            make_tapered_tube(
                [(0.0, 0.0, -0.04), (0.0, 0.0, length * 0.58)],
                [(hw * 0.86, ht * 1.02), (hw, ht)],
                segments=6,
                cap_start=False,
                cap_end=False,
                mat=mat,
                smooth=True,
            ),
            "ember_orange",
        )
        # Gold tip overlapping cleanly into the orange shaft (zero gap, zero Z-fight)
        pb.add(
            make_tapered_tube(
                [(0.0, 0.0, length * 0.56), (0.0, 0.0, length * 0.82), (0.0, 0.0, length)],
                [(hw * 0.96, ht * 0.90), (hw * 0.72, ht * 0.72), (hw * 0.14, 0.007)],
                segments=6,
                cap_start=False,
                cap_end=True,
                mat=mat,
                smooth=True,
            ),
            "feather_gold",
        )

    # Second front row of 5 shorter coral covert feathers covering all primary roots
    covert_specs = [
        (0.10, 140.0, 0.15, 0.062, 0.014),
        (0.29, 114.0, 0.16, 0.064, 0.014),
        (0.48,  88.0, 0.17, 0.064, 0.014),
        (0.67,  60.0, 0.16, 0.062, 0.014),
        (0.86,  32.0, 0.15, 0.058, 0.014),
    ]
    for j, (t, ang_deg, length, hw, ht) in enumerate(covert_specs):
        bx, by, bz = _sample_polyline(bone_pts, t)
        y_off = -0.022 - (4 - j) * 0.003
        mat = xform((side * bx, by + y_off, bz), (0.0, side * ang_deg, 0.0))
        pb.add(
            make_tapered_tube(
                [(0.0, 0.0, -0.025), (0.0, 0.0, length)],
                [(hw, ht), (hw * 0.48, ht * 0.55)],
                segments=6,
                cap_start=False,
                cap_end=True,
                mat=mat,
                smooth=True,
            ),
            "coral",
        )


def build_e04_phoenix() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base)
    # Small rocky ember perch rising cleanly from the round base
    base.add(
        make_bevel_box((0.50, 0.36, 0.18), bevel=0.052, segments=1, taper_top=(0.78, 0.80), mat=xform((0.0, 0.0, BASE_TOP_Z + 0.085))),
        "stone_rock",
    )
    base.add(
        make_cylinder(0.11, 0.085, 0.32, segments=7, mat=xform((0.0, -0.02, BASE_TOP_Z + 0.22), (0.0, 90.0, 0.0))),
        "coal_dark",
    )
    parts.append(base)

    perch_z = BASE_TOP_Z + 0.285

    body = PartBuilder("body", pivot=(0.0, 0.0, 0.68))
    # Bird legs & gripped golden talons clasping the perch
    for sx in (-1.0, 1.0):
        body.add(
            make_cylinder(0.036, 0.044, 0.22, segments=6, mat=xform((sx * 0.105, -0.01, perch_z + 0.10), (-12.0, 0.0, 0.0))),
            "feather_gold",
        )
        for toe_ang in (-26.0, 0.0, 26.0):
            body.add(
                make_bevel_box(
                    (0.036, 0.115, 0.036),
                    bevel=0.0,
                    segments=0,
                    taper_bottom=(0.72, 0.65),
                    mat=xform((sx * 0.105 + math.sin(math.radians(toe_ang)) * 0.035, -0.07, perch_z + 0.015), (18.0, 0.0, toe_ang)),
                ),
                "gold",
            )

    # Sleek proud bird chest & torso tilted slightly forward
    torso_prof = [
        (0.0, -0.26),
        (0.13, -0.20),
        (0.20, -0.06),
        (0.215, 0.09),
        (0.175, 0.22),
        (0.115, 0.31),
        (0.0, 0.34),
    ]
    body.add(
        make_lathe(torso_prof, segments=10, scale_xy=(0.95, 1.06), smooth=True, mat=xform((0.0, -0.02, 0.72), (-18.0, 0.0, 0.0))),
        "coral",
    )
    # Bright golden-orange breast plumage shield
    body.add(
        make_bevel_box(
            (0.23, 0.11, 0.28),
            bevel=0.036,
            segments=1,
            taper_top=(0.82, 0.85),
            taper_bottom=(0.56, 0.85),
            mat=xform((0.0, -0.175, 0.73), (-16.0, 0.0, 0.0)),
        ),
        "feather_gold",
    )
    parts.append(body)

    # Head: proud bird head, curved golden beak, fierce glowing eyes, TALL 3-feather crest!
    head = PartBuilder("head", pivot=(0.0, -0.06, 0.98))
    head.add(make_sphere(0.158, u_segments=8, v_segments=5, scale=(0.92, 1.05, 0.96), mat=xform((0.0, -0.06, 1.08))), "coral")
    _add_eyes(head, y_pos=-0.195, z_pos=1.10, x_sep=0.072, radius=0.026, style="eye_glow")

    # Curved hooked golden beak facing -Y
    beak_pts = [
        (0.0, -0.19, 1.09),
        (0.0, -0.28, 1.075),
        (0.0, -0.35, 1.025),
        (0.0, -0.37, 0.97),
    ]
    head.add(
        make_tapered_tube(beak_pts, [(0.058, 0.064), (0.044, 0.050), (0.024, 0.028), (0.008, 0.008)], segments=6, smooth=True),
        "feather_gold",
    )
    # Sculpted coral cheek tufts sweeping slightly back
    cheek_pts = [(0.0, 0.0), (0.08, 0.04), (0.14, 0.09), (0.06, 0.14)]
    head.add(
        make_extruded_plate(cheek_pts, thickness=0.032, bevel=0.008, normal_axis="Y", mat=xform((0.12, -0.04, 1.03), (0.0, 18.0, 16.0))),
        "ember_orange",
        mirror_x=True,
    )
    # TALL iconic 3-feather phoenix crest sweeping majestically upward!
    head.add(
        make_flame_tongue(height=0.40, width=0.072, curve_x=0.0, curve_y=0.14, segments=5, mat=xform((0.0, -0.03, 1.20), (-14.0, 0.0, 0.0))),
        "feather_gold",
    )
    head.add(
        make_flame_tongue(height=0.31, width=0.058, curve_x=0.06, curve_y=0.11, segments=5, mat=xform((0.07, -0.01, 1.18), (-18.0, 18.0, 0.0))),
        "ember_orange",
    )
    head.add(
        make_flame_tongue(height=0.31, width=0.058, curve_x=-0.06, curve_y=0.11, segments=5, mat=xform((-0.07, -0.01, 1.18), (-18.0, -18.0, 0.0))),
        "coral",
    )
    parts.append(head)

    # Wings ARE armL and armR (per T05 spec)
    armL = PartBuilder("armL", pivot=(0.15, 0.02, 0.80))
    _add_phoenix_wing(armL, +1.0)
    parts.append(armL)

    armR = PartBuilder("armR", pivot=(-0.15, 0.02, 0.80))
    _add_phoenix_wing(armR, -1.0)
    parts.append(armR)

    # Wingtip flame removed per T07 so wings stay symmetric and clean.

    # Cape: sweeping curved fan tail feathers arching behind & upward!
    cape = PartBuilder("cape", pivot=(0.0, 0.16, 0.62))
    # Central longest golden-coral tail streamer
    cape.add(
        make_tapered_tube(
            [(0.0, 0.16, 0.60), (0.0, 0.34, 0.56), (0.0, 0.54, 0.72), (0.0, 0.68, 1.02), (0.0, 0.62, 1.32)],
            [(0.075, 0.024), (0.095, 0.022), (0.088, 0.020), (0.064, 0.016), (0.016, 0.010)],
            segments=6,
            smooth=True,
        ),
        "feather_gold",
    )
    # Flanking long coral tail ribbons
    for sx in (-1.0, 1.0):
        cape.add(
            make_tapered_tube(
                [
                    (sx * 0.06, 0.16, 0.60),
                    (sx * 0.18, 0.32, 0.52),
                    (sx * 0.30, 0.48, 0.66),
                    (sx * 0.36, 0.56, 0.96),
                    (sx * 0.28, 0.50, 1.18),
                ],
                [(0.062, 0.022), (0.082, 0.020), (0.076, 0.018), (0.052, 0.014), (0.014, 0.010)],
                segments=6,
                smooth=True,
            ),
            "coral",
        )
        # Shorter lower ember curl plumes
        cape.add(
            make_tapered_tube(
                [(sx * 0.08, 0.16, 0.56), (sx * 0.24, 0.29, 0.46), (sx * 0.36, 0.40, 0.56), (sx * 0.40, 0.44, 0.72)],
                [(0.050, 0.020), (0.066, 0.018), (0.048, 0.014), (0.012, 0.008)],
                segments=6,
                smooth=True,
            ),
            "ember_orange",
        )
    parts.append(cape)

    # Hidden Tier 2 parts
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.68), parent="body", hidden=True)
    tier2_trim.add(make_icosphere(0.08, subdivisions=1, scale=(1.2, 0.5, 1.2), mat=xform((0.0, -0.22, 0.78))), "gold")
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.16, 0.62), parent="cape", hidden=True)
    for sx in (-1.0, 1.0):
        tier2_cape.add(
            make_flame_tongue(height=0.52, width=0.075, curve_x=sx * 0.10, curve_y=0.14, segments=5, mat=xform((sx * 0.16, 0.38, 0.74), (-14.0, sx * 24.0, 0.0))),
            "flame_core",
        )
    parts.append(tier2_cape)

    # Hidden Tier 3 parts
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, -0.06, 0.98), parent="head", hidden=True)
    tier3_crest.add(
        make_flame_tongue(height=0.50, width=0.095, curve_x=0.0, curve_y=0.16, segments=6, mat=xform((0.0, -0.02, 1.24), (-14.0, 0.0, 0.0))),
        "gold",
    )
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.0, -0.18, 0.72), parent="body", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.0, -0.20, 0.72), radius=0.22, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Ember_E04_LOD0", parts, ao_dist=0.32, ao_rays=16)


UNIT_BUILDERS = {
    "E04": ("IMS_Ember_E04_LOD0", build_e04_phoenix),
}
