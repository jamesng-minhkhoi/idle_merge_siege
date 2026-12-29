"""Frost expansion unit builders (T05).

  - F02 Frost Witch   (wide-brim pointed hat bent at tip, long robe, crescent ice moon staff)
  - F03 Snow Golem    (stacked round snow/ice body, ice shards on back, lump fists, crystal/twig brow)
  - F04 Winter Spirit (floating figure w/ tapering cloud tail, crystal halo ring behind head, two shard hands)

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
    make_bent_ribbon,
    make_crystal,
    make_cylinder,
    make_extruded_plate,
    make_icosphere,
    make_lathe,
    make_sphere,
    make_tapered_tube,
    xform,
)
from units import (
    BASE_TOP_Z,
    _add_arm_limb,
    _add_cape_ribbon,
    _add_eyes,
    _add_laurel_arc,
    _add_unit_base,
)


# ---------------------------------------------------------------------------
# F02 — Frost Witch (wide-brim bent pointed hat, long robe, crescent ice moon staff)
# ---------------------------------------------------------------------------

def build_f02_frost_witch() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base, frost_tint=True)
    parts.append(base)

    body = PartBuilder("body", pivot=(0.0, 0.0, 0.50))
    # Tiny peeking frosted boots under robe
    body.add(
        make_bevel_box((0.14, 0.21, 0.11), bevel=0.036, segments=1, mat=xform((0.11, -0.075, BASE_TOP_Z + 0.055), (0.0, 0.0, -8.0))),
        "frost_steel_dark",
        mirror_x=True,
    )
    # Long flared sapphire frost witch robe
    robe_prof = [
        (0.0, 0.175),
        (0.32, 0.185),
        (0.36, 0.22),
        (0.285, 0.38),
        (0.20, 0.56),
        (0.215, 0.72),
        (0.165, 0.82),
        (0.0, 0.83),
    ]
    body.add(make_lathe(robe_prof, segments=12, scale_xy=(1.04, 0.94), smooth=True), "witch_robe")
    # Fluffy white fur hem band around robe bottom
    hem_prof = [(0.325, 0.18), (0.375, 0.185), (0.362, 0.255), (0.312, 0.255)]
    body.add(make_lathe(hem_prof, segments=12, scale_xy=(1.04, 0.94), smooth=True, cap_bottom=False, cap_top=False), "witch_fur")
    # Fluffy scalloped fur shoulder capelet
    collar_prof = [(0.295, 0.675), (0.315, 0.73), (0.245, 0.81), (0.145, 0.845)]
    body.add(
        make_lathe(collar_prof, segments=12, scale_xy=(1.10, 0.96), smooth=True, scallop_amp=0.06, scallop_freq=6, cap_bottom=False, cap_top=False),
        "witch_fur",
    )
    # Waist belt & silver diamond clasp
    sash_prof = [(0.195, 0.52), (0.232, 0.52), (0.234, 0.58), (0.195, 0.58)]
    body.add(make_lathe(sash_prof, segments=10, scale_xy=(1.04, 0.94), smooth=True, cap_bottom=False, cap_top=False), "frost_steel_dark")
    body.add(make_bevel_box((0.095, 0.042, 0.11), bevel=0.012, segments=1, mat=xform((0.0, -0.228, 0.55), (0.0, 45.0, 0.0))), "ice_outer")
    parts.append(body)

    # Head: sweet face + WIDE-BRIM pointed witch hat BENT dramatically at tip!
    head = PartBuilder("head", pivot=(0.0, 0.0, 0.83))
    head.add(make_sphere(0.176, u_segments=8, v_segments=5, scale=(1.0, 0.96, 0.96), mat=xform((0.0, -0.04, 0.985))), "skin")
    _add_eyes(head, y_pos=-0.205, z_pos=0.985, x_sep=0.064, radius=0.025, style="eye_dark")
    # HUGE wide floppy hat brim (radius 0.49m — rotated cleanly about its own center!)
    brim_prof = [
        (0.0, -0.025),
        (0.24, -0.020),
        (0.49, -0.050),
        (0.47, -0.010),
        (0.21, 0.030),
        (0.0, 0.030),
    ]
    head.add(
        make_lathe(brim_prof, segments=14, smooth=True, mat=xform((0.0, 0.0, 1.10), (-8.0, 0.0, 0.0))),
        "witch_robe",
    )
    # Glowing icy hatband collar
    band_prof = [(0.20, 0.00), (0.24, 0.00), (0.225, 0.065), (0.185, 0.065)]
    head.add(
        make_lathe(band_prof, segments=12, smooth=True, cap_bottom=False, cap_top=False, mat=xform((0.0, 0.0, 1.10), (-8.0, 0.0, 0.0))),
        "ice_outer",
    )
    # Tall pointed witch hat crown BENDING sharply sideways (+X) and back (+Y) at the tip!
    hat_pts = [
        (0.0, 0.00, 1.10),
        (0.0, 0.01, 1.24),
        (0.02, 0.04, 1.40),
        (0.08, 0.10, 1.56),
        (0.20, 0.18, 1.66),
        (0.32, 0.24, 1.58),
        (0.38, 0.26, 1.46),
    ]
    hat_radii = [0.22, 0.185, 0.140, 0.095, 0.056, 0.032, 0.014]
    head.add(make_tapered_tube(hat_pts, hat_radii, segments=10, smooth=True), "witch_robe")
    # Tiny glowing ice-drop charm dangling off the bent hat tip!
    head.add(make_crystal(height=0.12, radius=0.034, sides=5, mat=xform((0.38, 0.26, 1.33))), "ice_glow")
    parts.append(head)

    # Left arm (+X) wide fur-cuffed sleeve raised casting chill
    armL = PartBuilder("armL", pivot=(0.22, 0.0, 0.72))
    _add_arm_limb(
        armL,
        side=1.0,
        shoulder=(0.22, 0.0, 0.72),
        elbow=(0.33, -0.06, 0.62),
        hand=(0.36, -0.18, 0.66),
        sleeve_style="witch_robe",
        bracer_style="witch_fur",
        hand_style="skin",
        upper_r=0.072,
        bracer_r=0.084,
        hand_r=0.078,
        wide_cuff=True,
    )
    parts.append(armL)

    # Right arm (-X) holding tall staff topped with LARGE CRESCENT ICE MOON
    armR = PartBuilder("armR", pivot=(-0.22, 0.0, 0.72))
    _add_arm_limb(
        armR,
        side=-1.0,
        shoulder=(-0.22, 0.0, 0.72),
        elbow=(-0.34, -0.08, 0.60),
        hand=(-0.39, -0.18, 0.62),
        sleeve_style="witch_robe",
        bracer_style="witch_fur",
        hand_style="skin",
        upper_r=0.072,
        bracer_r=0.084,
        hand_r=0.078,
        wide_cuff=True,
    )
    parts.append(armR)

    # Weapon (child of armR): tall staff with HUGE CRESCENT ICE MOON!
    weapon = PartBuilder("weapon", pivot=(-0.39, -0.18, 0.62), parent="armR")
    st_pts = [(-0.41, -0.16, 0.14), (-0.39, -0.18, 0.56), (-0.42, -0.19, 0.98), (-0.41, -0.19, 1.24)]
    weapon.add(make_tapered_tube(st_pts, [0.032, 0.034, 0.038, 0.048], segments=6), "frost_steel_dark")
    weapon.add(make_cylinder(0.072, 0.058, 0.070, segments=8, mat=xform((-0.41, -0.19, 1.24))), "frost_steel")
    # Crisp 14-point sculpted crescent ice moon crowning the staff (bold 60px silhouette!)
    crescent = [
        (0.0, -0.22),
        (0.14, -0.19),
        (0.24, -0.08),
        (0.26, 0.07),
        (0.18, 0.21),
        (0.02, 0.26),
        (-0.08, 0.22),
        (0.04, 0.18),
        (0.12, 0.09),
        (0.13, -0.03),
        (0.07, -0.13),
        (-0.04, -0.18),
        (-0.12, -0.16),
        (-0.08, -0.21),
    ]
    weapon.add(
        make_extruded_plate(
            crescent,
            thickness=0.048,
            bevel=0.012,
            normal_axis="Y",
            split_sharp_deg=32.0,
            mat=xform((-0.41, -0.19, 1.48), (0.0, 12.0, 0.0)),
        ),
        "ice_outer",
    )
    # Floating glowing ice star nestled inside crescent cradle
    weapon.add(make_icosphere(0.052, subdivisions=0, mat=xform((-0.40, -0.19, 1.49))), "ice_glow")
    weapon.add(make_crystal(height=0.14, radius=0.028, sides=4, mat=xform((-0.40, -0.19, 1.50))), "ice_glow")
    parts.append(weapon)

    cape = PartBuilder("cape", pivot=(0.0, 0.19, 0.78))
    _add_cape_ribbon(cape, top_y=0.18, top_z=0.77, top_w=0.34, bot_w=0.46, length=0.42, flare_y=0.13, main_style="frost_blue_dark")
    parts.append(cape)

    # Hidden Tier 2 parts
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.50), parent="body", hidden=True)
    tier2_trim.add(make_lathe([(0.30, 0.71), (0.325, 0.71), (0.325, 0.745), (0.30, 0.745)], segments=12, scale_xy=(1.10, 0.96), cap_bottom=False, cap_top=False), "gold")
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.19, 0.78), parent="cape", hidden=True)
    _add_cape_ribbon(tier2_cape, top_y=0.20, top_z=0.78, top_w=0.44, bot_w=0.62, length=0.60, flare_y=0.20, main_style="ice_outer", with_trim_band=True)
    parts.append(tier2_cape)

    # Hidden Tier 3 parts
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, 0.0, 0.83), parent="head", hidden=True)
    for ang in (-32.0, 0.0, 32.0):
        tier3_crest.add(
            make_crystal(height=0.18, radius=0.042, sides=4, mat=xform((math.sin(math.radians(ang)) * 0.18, -0.14, 1.15), (-12.0, ang, 0.0))),
            "gold",
        )
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.0, -0.22, 0.55), parent="body", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.0, -0.23, 0.55), radius=0.19, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Frost_F02_LOD0", parts, ao_dist=0.28, ao_rays=16)


# ---------------------------------------------------------------------------
# F03 — Snow Golem (stacked round snowballs, ice shards on back, lump fists, crystal brow)
# ---------------------------------------------------------------------------

def build_f03_snow_golem() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base, frost_tint=True)
    parts.append(base)

    body = PartBuilder("body", pivot=(0.0, 0.0, 0.52))
    # Stubby snow feet stabilizing the lower snowball
    body.add(
        make_sphere(0.135, u_segments=7, v_segments=5, scale=(1.1, 1.25, 0.65), mat=xform((0.17, -0.06, BASE_TOP_Z + 0.075))),
        "snow_white",
        mirror_x=True,
    )
    # Stacked plump snowball lower body + upper chest snowball!
    body.add(
        make_sphere(0.355, u_segments=10, v_segments=7, scale=(1.08, 0.98, 0.88), mat=xform((0.0, 0.0, 0.42))),
        "snow_white",
    )
    body.add(
        make_sphere(0.285, u_segments=10, v_segments=6, scale=(1.12, 0.96, 0.86), mat=xform((0.0, -0.01, 0.80))),
        "snow_white",
    )
    # Chunky frost-iron buttons running down front belly
    for bz, by in ((0.44, -0.345), (0.62, -0.285), (0.78, -0.285)):
        body.add(make_icosphere(0.044, subdivisions=0, mat=xform((0.0, by, bz))), "frost_steel_dark")
    # Cozy cobalt scarf wrapped snugly between chest & head + dangling tail
    scarf_prof = [(0.23, 0.93), (0.275, 0.93), (0.275, 1.00), (0.23, 1.00)]
    body.add(make_lathe(scarf_prof, segments=10, scale_xy=(1.08, 0.96), smooth=True, cap_bottom=False, cap_top=False), "frost_blue")
    body.add(
        make_bevel_box((0.11, 0.048, 0.25), bevel=0.016, segments=1, mat=xform((0.16, -0.24, 0.82), (-14.0, -10.0, 8.0))),
        "frost_blue",
    )
    # Chunky crystalline ice shoulder armor mounds
    body.add(
        make_icosphere(0.175, subdivisions=1, scale=(1.05, 0.95, 0.82), mat=xform((0.30, 0.0, 0.88), (0.0, 22.0, 0.0))),
        "ice_outer",
        mirror_x=True,
    )
    parts.append(body)

    # Head: round snowball head + coal eyes + crystal spike nose + CRYSTAL & TWIG BROW!
    head = PartBuilder("head", pivot=(0.0, 0.0, 0.96))
    head.add(
        make_sphere(0.225, u_segments=10, v_segments=6, scale=(1.04, 0.96, 0.96), mat=xform((0.0, -0.02, 1.15))),
        "snow_white",
    )
    _add_eyes(head, y_pos=-0.222, z_pos=1.165, x_sep=0.080, radius=0.032, style="eye_dark")
    # Crisp faceted ice-blue nose spike
    head.add(
        make_tapered_tube(
            [(0.0, -0.22, 1.115), (0.0, -0.31, 1.105), (0.0, -0.38, 1.095)],
            [0.040, 0.026, 0.008],
            segments=6,
        ),
        "ice_outer",
    )
    # Sparkling ice crystal brow shards + rustic twig antlers framing head top
    head.add(
        make_crystal(height=0.21, radius=0.048, sides=5, mat=xform((0.11, -0.06, 1.28), (-10.0, 24.0, 0.0))),
        "ice_blade",
        mirror_x=True,
    )
    head.add(
        make_tapered_tube(
            [(0.18, 0.02, 1.26), (0.28, 0.04, 1.38), (0.36, 0.05, 1.46)],
            [0.026, 0.020, 0.010],
            segments=5,
        ),
        "wood_dark",
        mirror_x=True,
    )
    parts.append(head)

    # Left arm (+X): round snow limb + BIG lump snowball fist!
    armL = PartBuilder("armL", pivot=(0.30, 0.0, 0.80))
    armL.add(
        make_tapered_tube([(0.30, 0.0, 0.80), (0.44, -0.06, 0.64), (0.46, -0.18, 0.54)], [0.095, 0.092, 0.088], segments=7),
        "snow_white",
    )
    armL.add(make_cylinder(0.098, 0.105, 0.075, segments=7, mat=xform((0.46, -0.14, 0.59), (32.0, 0.0, 0.0))), "ice_outer")
    armL.add(make_sphere(0.155, u_segments=8, v_segments=6, scale=(1.04, 0.98, 0.96), mat=xform((0.46, -0.22, 0.50))), "snow_white")
    parts.append(armL)

    # Right arm (-X): mirror lump snowball fist
    armR = PartBuilder("armR", pivot=(-0.30, 0.0, 0.80))
    armR.add(
        make_tapered_tube([(-0.30, 0.0, 0.80), (-0.44, -0.06, 0.64), (-0.46, -0.18, 0.54)], [0.095, 0.092, 0.088], segments=7),
        "snow_white",
    )
    armR.add(make_cylinder(0.098, 0.105, 0.075, segments=7, mat=xform((-0.46, -0.14, 0.59), (32.0, 0.0, 0.0))), "ice_outer")
    armR.add(make_sphere(0.155, u_segments=8, v_segments=6, scale=(1.04, 0.98, 0.96), mat=xform((-0.46, -0.22, 0.50))), "snow_white")
    parts.append(armR)

    # Weapon (child of armR): chunky glacier shard mass jutting from lump fist
    weapon = PartBuilder("weapon", pivot=(-0.46, -0.22, 0.50), parent="armR")
    weapon.add(make_icosphere(0.135, subdivisions=1, scale=(1.0, 1.0, 0.92), mat=xform((-0.54, -0.26, 0.52)), facet=True), "ice_outer")
    weapon.add(make_crystal(height=0.28, radius=0.068, sides=5, mat=xform((-0.58, -0.28, 0.56), (18.0, -32.0, 0.0))), "ice_blade")
    weapon.add(make_crystal(height=0.20, radius=0.052, sides=5, mat=xform((-0.50, -0.32, 0.54), (36.0, -18.0, 0.0))), "ice_glow")
    parts.append(weapon)

    # Cape: jagged ice crystal shards erupting dramatically across the golem's back!
    cape = PartBuilder("cape", pivot=(0.0, 0.24, 0.78))
    shard_specs = [
        (0.0, 0.28, 0.90, -24.0, 0.0, 0.44, 0.095, "ice_blade"),
        (0.18, 0.26, 0.84, -22.0, 24.0, 0.36, 0.082, "ice_outer"),
        (-0.18, 0.26, 0.84, -22.0, -24.0, 0.36, 0.082, "ice_outer"),
        (0.26, 0.24, 0.62, -32.0, 38.0, 0.28, 0.072, "ice_blade"),
        (-0.26, 0.24, 0.62, -32.0, -38.0, 0.28, 0.072, "ice_blade"),
    ]
    for sx, sy, sz, rx, ry, h, r, st in shard_specs:
        cape.add(make_crystal(height=h, radius=r, sides=5, mat=xform((sx, sy, sz), (rx, ry, 0.0))), st)
    parts.append(cape)

    # Hidden Tier 2 parts
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.52), parent="body", hidden=True)
    tier2_trim.add(make_lathe([(0.24, 0.91), (0.285, 0.91), (0.285, 0.945), (0.24, 0.945)], segments=10, scale_xy=(1.08, 0.96), cap_bottom=False, cap_top=False), "gold")
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.24, 0.78), parent="cape", hidden=True)
    tier2_cape.add(make_crystal(height=0.58, radius=0.11, sides=5, mat=xform((0.0, 0.30, 0.98), (-20.0, 0.0, 0.0))), "ice_glow")
    parts.append(tier2_cape)

    # Hidden Tier 3 parts
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, 0.0, 0.96), parent="head", hidden=True)
    tier3_crest.add(make_crystal(height=0.28, radius=0.064, sides=5, mat=xform((0.0, -0.02, 1.32))), "gold")
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.0, -0.28, 0.68), parent="body", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.0, -0.32, 0.68), radius=0.22, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Frost_F03_LOD0", parts, ao_dist=0.30, ao_rays=16)


# ---------------------------------------------------------------------------
# F04 — Winter Spirit (floating cloud tail, crystal halo ring, two shard hands)
# ---------------------------------------------------------------------------

def build_f04_winter_spirit() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base, frost_tint=True)
    # Soft frosty swirl ring hovering just above grass base
    swirl_prof = [(0.16, BASE_TOP_Z + 0.05), (0.29, BASE_TOP_Z + 0.05), (0.29, BASE_TOP_Z + 0.09), (0.16, BASE_TOP_Z + 0.09)]
    base.add(make_lathe(swirl_prof, segments=10, smooth=True, cap_bottom=False, cap_top=False), "spirit_mist")
    parts.append(base)

    # Floating body with tapering swirling cloud tail (NO legs!)
    body = PartBuilder("body", pivot=(0.0, 0.0, 0.68))
    tail_pts = [
        (0.0, 0.00, 0.72),
        (0.02, 0.03, 0.58),
        (0.06, 0.09, 0.44),
        (0.02, 0.16, 0.34),
        (-0.08, 0.22, 0.28),
        (-0.14, 0.26, 0.25),
    ]
    tail_radii = [0.20, 0.165, 0.125, 0.082, 0.044, 0.016]
    body.add(make_tapered_tube(tail_pts, tail_radii, segments=10, smooth=True), "spirit_mist")

    # Scalloped billowy cloud skirt collar around waist
    cloud_prof = [(0.0, 0.62), (0.245, 0.64), (0.265, 0.71), (0.185, 0.78), (0.0, 0.80)]
    body.add(make_lathe(cloud_prof, segments=10, smooth=True, scallop_amp=0.14, scallop_freq=5), "snow_white")

    # Slender radiant blue spirit torso + glowing ice heart diamond
    torso_prof = [(0.0, 0.72), (0.165, 0.74), (0.185, 0.86), (0.145, 0.96), (0.0, 0.98)]
    body.add(make_lathe(torso_prof, segments=8, smooth=True), "frost_blue")
    body.add(make_bevel_box((0.088, 0.046, 0.115), bevel=0.012, segments=1, mat=xform((0.0, -0.175, 0.86), (0.0, 45.0, 0.0))), "ice_glow")
    # Small fluffy cloud shoulder wisps
    body.add(
        make_sphere(0.095, u_segments=6, v_segments=4, scale=(1.15, 0.95, 0.75), mat=xform((0.185, 0.0, 0.91))),
        "snow_white",
        mirror_x=True,
    )
    parts.append(body)

    # Head: serene spirit face + swept frost hair + HUGE CRYSTAL HALO RING behind head!
    head = PartBuilder("head", pivot=(0.0, 0.0, 0.98))
    head.add(make_sphere(0.162, u_segments=8, v_segments=5, scale=(0.98, 0.95, 0.98), mat=xform((0.0, -0.02, 1.13))), "snow_white")
    _add_eyes(head, y_pos=-0.168, z_pos=1.132, x_sep=0.060, radius=0.026, style="ice_glow")
    # Flowing frost-blue spirit hair crest
    head.add(
        make_tapered_tube(
            [(0.0, 0.02, 1.24), (0.0, 0.08, 1.32), (0.0, 0.20, 1.24), (0.0, 0.28, 1.06)],
            [0.145, 0.135, 0.112, 0.048],
            segments=8,
        ),
        "frost_blue",
    )
    # 3 small icy diadem spikes
    for ang in (-34.0, 0.0, 34.0):
        head.add(
            make_crystal(height=0.14, radius=0.032, sides=4, mat=xform((math.sin(math.radians(ang)) * 0.10, -0.08, 1.24), (-12.0, ang, 0.0))),
            "ice_blade",
        )

    # HUGE CIRCULAR CRYSTAL HALO RING hovering right behind head (unmistakable 60px icon!)
    halo_cx, halo_cy, halo_cz = 0.0, 0.14, 1.20
    halo_r = 0.38
    n_seg = 12
    halo_pts = [
        (halo_cx + math.cos(2.0 * math.pi * i / n_seg) * halo_r, halo_cy, halo_cz + math.sin(2.0 * math.pi * i / n_seg) * halo_r)
        for i in range(n_seg + 1)
    ]
    head.add(
        make_tapered_tube(halo_pts, [0.028] * (n_seg + 1), segments=5, cap_start=False, cap_end=False, smooth=False),
        "ice_blade",
    )
    # 6 crisp crystal diamond rays fanning radially around the halo ring!
    for i in range(6):
        deg = i * 60.0 + 30.0
        rad = math.radians(deg)
        hx = halo_cx + math.cos(rad) * (halo_r - 0.01)
        hz = halo_cz + math.sin(rad) * (halo_r - 0.01)
        # Rotate crystal so +Z points radially outward in XZ plane
        head.add(
            make_crystal(height=0.16, radius=0.038, sides=4, mat=xform((hx, halo_cy, hz), (0.0, 90.0 - deg, 0.0))),
            "ice_glow" if i % 2 == 0 else "ice_outer",
        )
    parts.append(head)

    # Left arm (+X): DETACHED floating crystal shard hand!
    armL = PartBuilder("armL", pivot=(0.36, -0.10, 0.86))
    armL.add(make_cylinder(0.068, 0.056, 0.048, segments=8, mat=xform((0.36, -0.06, 0.82), (45.0, -25.0, 0.0))), "frost_steel")
    armL.add(make_sphere(0.062, u_segments=6, v_segments=4, mat=xform((0.38, -0.14, 0.86))), "spirit_mist")
    armL.add(make_crystal(height=0.16, radius=0.044, sides=5, mat=xform((0.40, -0.18, 0.86), (-35.0, 22.0, 0.0))), "ice_outer")
    for ox, oz, ry in ((-0.04, 0.08, -14.0), (0.0, 0.11, 0.0), (0.045, 0.075, 18.0)):
        armL.add(make_crystal(height=0.14, radius=0.022, sides=4, mat=xform((0.40 + ox, -0.20, 0.90 + oz), (-18.0, ry, 0.0))), "ice_glow")
    parts.append(armL)

    # Right arm (-X): DETACHED floating crystal shard hand!
    armR = PartBuilder("armR", pivot=(-0.36, -0.10, 0.86))
    armR.add(make_cylinder(0.068, 0.056, 0.048, segments=8, mat=xform((-0.36, -0.06, 0.82), (45.0, 25.0, 0.0))), "frost_steel")
    armR.add(make_sphere(0.062, u_segments=6, v_segments=4, mat=xform((-0.38, -0.14, 0.86))), "spirit_mist")
    armR.add(make_crystal(height=0.16, radius=0.044, sides=5, mat=xform((-0.40, -0.18, 0.86), (-35.0, -22.0, 0.0))), "ice_outer")
    for ox, oz, ry in ((-0.045, 0.075, -18.0), (0.0, 0.11, 0.0), (0.04, 0.08, 14.0)):
        armR.add(make_crystal(height=0.14, radius=0.022, sides=4, mat=xform((-0.40 + ox, -0.20, 0.90 + oz), (-18.0, ry, 0.0))), "ice_glow")
    parts.append(armR)

    # Weapon (child of armR): hovering radiant frost star prism above right shard hand
    weapon = PartBuilder("weapon", pivot=(-0.42, -0.20, 1.18), parent="armR")
    weapon.add(make_icosphere(0.065, subdivisions=0, mat=xform((-0.42, -0.20, 1.18))), "ice_glow")
    weapon.add(make_crystal(height=0.16, radius=0.032, sides=4, mat=xform((-0.42, -0.20, 1.20))), "ice_blade")
    weapon.add(make_crystal(height=0.16, radius=0.032, sides=4, mat=xform((-0.42, -0.20, 1.16), (180.0, 0.0, 0.0))), "ice_blade")
    weapon.add(make_cylinder(0.115, 0.115, 0.024, segments=8, mat=xform((-0.42, -0.20, 1.18), (62.0, 20.0, 0.0))), "frost_steel")
    parts.append(weapon)

    # Cape: two trailing ethereal frost mist ribbons
    cape = PartBuilder("cape", pivot=(0.0, 0.16, 0.88))
    for sx in (-1.0, 1.0):
        rows = [
            [(sx * 0.10, 0.15, 0.88), (sx * 0.16, 0.16, 0.88), (sx * 0.22, 0.17, 0.88)],
            [(sx * 0.13, 0.23, 0.72), (sx * 0.20, 0.25, 0.72), (sx * 0.27, 0.24, 0.72)],
            [(sx * 0.16, 0.30, 0.54), (sx * 0.24, 0.33, 0.54), (sx * 0.30, 0.31, 0.54)],
            [(sx * 0.12, 0.36, 0.38), (sx * 0.18, 0.39, 0.36), (sx * 0.22, 0.38, 0.38)],
        ]
        cape.add(make_bent_ribbon(rows, thickness=0.026), "spirit_mist")
    parts.append(cape)

    # Hidden Tier 2 parts
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.68), parent="body", hidden=True)
    tier2_trim.add(make_lathe([(0.20, 0.74), (0.24, 0.74), (0.24, 0.775), (0.20, 0.775)], segments=10, cap_bottom=False, cap_top=False), "gold")
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.16, 0.88), parent="cape", hidden=True)
    tier2_cape.add(make_crystal(height=0.38, radius=0.068, sides=5, mat=xform((0.28, 0.24, 0.90), (-16.0, 26.0, 0.0))), "ice_glow", mirror_x=True)
    parts.append(tier2_cape)

    # Hidden Tier 3 parts
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, 0.0, 0.98), parent="head", hidden=True)
    tier3_crest.add(make_crystal(height=0.26, radius=0.056, sides=4, mat=xform((0.0, 0.14, 1.56))), "gold")
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.0, -0.18, 0.86), parent="body", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.0, -0.20, 0.86), radius=0.18, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Frost_F04_LOD0", parts, ao_dist=0.28, ao_rays=16)


UNIT_BUILDERS = {
    "F02": ("IMS_Frost_F02_LOD0", build_f02_frost_witch),
    "F03": ("IMS_Frost_F03_LOD0", build_f03_snow_golem),
    "F04": ("IMS_Frost_F04_LOD0", build_f04_winter_spirit),
}
