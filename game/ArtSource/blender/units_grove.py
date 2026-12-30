"""Grove faction unit builders (T05).

  - G01 Treant        (thick bark-ridged trunk, leafy dome crown, branch arms, root feet, kind face)
  - G02 Thorn Archer  (slim hooded elf in leaf cloak, huge twin-leaf bow taller than figure, quiver)
  - G03 Fairy         (small hovering figure above base, 4 big petal wings, flower hat, seed wand)
  - G04 Moss Guardian (wide squat stone figure, moss on shoulders/head, huge stone fists, no neck)

Same rig-free hierarchy as units.py:
  root -> base, body, head, armL, armR, weapon (child of armR), cape (or wings for G03)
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
    make_leaf,
    make_sphere,
    make_tapered_tube,
    xform,
)
from units import (
    BASE_TOP_Z,
    _add_arm_limb,
    _add_boots_and_legs,
    _add_cape_ribbon,
    _add_eyes,
    _add_laurel_arc,
    _add_unit_base,
)


# ---------------------------------------------------------------------------
# G01 — Treant (thick bark trunk, leafy crown, branch arms, root feet, kind face)
# ---------------------------------------------------------------------------

def build_g01_treant() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base, grove=True)
    parts.append(base)

    body = PartBuilder("body", pivot=(0.0, 0.0, 0.56))
    # Flaring gnarled root feet anchoring the trunk firmly onto the grass base
    root_specs = [
        (0.18, -0.10, 0.30, -0.28, 0.14),
        (0.22, 0.08, 0.36, 0.18, 0.13),
    ]
    for rx0, ry0, rx1, ry1, tz in root_specs:
        body.add(
            make_tapered_tube(
                [(rx0, ry0, BASE_TOP_Z + 0.24), (rx1 * 0.85, ry1 * 0.85, BASE_TOP_Z + 0.10), (rx1, ry1, tz)],
                [0.115, 0.088, 0.056],
                segments=6,
            ),
            "bark_dark",
            mirror_x=True,
        )

    # Thick scalloped bark-ridged trunk body
    trunk_prof = [
        (0.0, BASE_TOP_Z + 0.08),
        (0.32, BASE_TOP_Z + 0.12),
        (0.28, 0.42),
        (0.29, 0.62),
        (0.32, 0.82),
        (0.27, 0.94),
        (0.0, 0.96),
    ]
    body.add(
        make_lathe(trunk_prof, segments=10, scale_xy=(1.08, 0.90), smooth=True, scallop_amp=0.10, scallop_freq=5),
        "bark_brown",
    )
    # Chunky raised vertical bark ridge ribs for bold miniature texture
    body.add(
        make_bevel_box((0.088, 0.085, 0.42), bevel=0.022, segments=1, taper_bottom=(1.2, 1.0), mat=xform((0.18, -0.22, 0.50), (0.0, 6.0, -14.0))),
        "bark_dark",
        mirror_x=True,
    )
    body.add(
        make_bevel_box((0.092, 0.075, 0.34), bevel=0.020, segments=1, mat=xform((0.0, 0.24, 0.54))),
        "bark_dark",
    )
    # Glowing emerald-gold heart knot ringed with moss in chest center
    body.add(
        make_cylinder(0.115, 0.105, 0.055, segments=8, mat=xform((0.0, -0.245, 0.60), (90.0, 0.0, 0.0))),
        "leaf_mid",
    )
    body.add(
        make_sphere(0.072, u_segments=6, v_segments=4, scale=(1.0, 0.65, 1.0), mat=xform((0.0, -0.275, 0.60))),
        "core_glow",
    )
    # Cushiony moss pads resting on broad trunk shoulders
    body.add(
        make_icosphere(0.185, subdivisions=1, scale=(1.18, 0.95, 0.68), mat=xform((0.28, -0.02, 0.87), (0.0, 18.0, 0.0))),
        "moss_green",
        mirror_x=True,
    )
    parts.append(body)

    # Head: carved kind trunk face + HUGE lush leafy domed crown
    head = PartBuilder("head", pivot=(0.0, 0.0, 0.94))
    head_prof = [
        (0.0, 0.88),
        (0.24, 0.90),
        (0.255, 1.06),
        (0.22, 1.22),
        (0.0, 1.24),
    ]
    head.add(make_lathe(head_prof, segments=10, scale_xy=(1.04, 0.92), smooth=True), "bark_brown")
    # Kind dark eyes, stubby wood nose, leafy brows, gentle smile!
    _add_eyes(head, y_pos=-0.222, z_pos=1.065, x_sep=0.078, radius=0.032, style="eye_dark")
    head.add(
        make_bevel_box((0.12, 0.055, 0.048), bevel=0.015, segments=1, mat=xform((0.088, -0.22, 1.125), (0.0, -14.0, 0.0))),
        "leaf_mid",
        mirror_x=True,
    )
    head.add(
        make_sphere(0.052, u_segments=6, v_segments=4, scale=(0.95, 1.15, 0.90), mat=xform((0.0, -0.248, 1.025))),
        "bark_dark",
    )
    head.add(
        make_tapered_tube(
            [(-0.085, -0.225, 0.978), (0.0, -0.242, 0.952), (0.085, -0.225, 0.978)],
            [0.016, 0.020, 0.016],
            segments=5,
        ),
        "bark_dark",
    )
    # Towering lush layered leafy crown puffs (iconic tree silhouette!)
    crown_puffs = [
        ((0.0, 0.02, 1.44), 0.30, (1.28, 1.08, 0.88), "leaf_bright"),
        ((0.26, -0.02, 1.32), 0.22, (1.10, 0.96, 0.86), "leaf_mid"),
        ((-0.26, 0.02, 1.34), 0.23, (1.12, 0.96, 0.86), "leaf_dark"),
        ((0.02, 0.18, 1.30), 0.22, (1.15, 0.95, 0.82), "leaf_mid"),
    ]
    for pos, r, sc, st in crown_puffs:
        head.add(make_icosphere(r, subdivisions=1, scale=sc, mat=xform(pos)), st)
    parts.append(head)

    # Left gnarled branch arm (+X)
    armL = PartBuilder("armL", pivot=(0.30, 0.0, 0.78))
    armL.add(
        make_tapered_tube(
            [(0.30, 0.0, 0.78), (0.46, -0.06, 0.62), (0.48, -0.18, 0.44), (0.44, -0.26, 0.38)],
            [0.105, 0.095, 0.112, 0.120],
            segments=7,
        ),
        "bark_brown",
    )
    armL.add(make_sphere(0.128, u_segments=8, v_segments=5, scale=(1.05, 0.98, 0.95), mat=xform((0.44, -0.28, 0.38))), "bark_dark")
    armL.add(make_leaf(length=0.22, width=0.10, mat=xform((0.48, -0.04, 0.66), (12.0, 42.0, 0.0))), "leaf_bright")
    parts.append(armL)

    # Right gnarled branch arm (-X)
    armR = PartBuilder("armR", pivot=(-0.30, 0.0, 0.78))
    armR.add(
        make_tapered_tube(
            [(-0.30, 0.0, 0.78), (-0.46, -0.08, 0.64), (-0.48, -0.20, 0.48), (-0.44, -0.28, 0.44)],
            [0.105, 0.095, 0.112, 0.120],
            segments=7,
        ),
        "bark_brown",
    )
    armR.add(make_sphere(0.128, u_segments=8, v_segments=5, scale=(1.05, 0.98, 0.95), mat=xform((-0.44, -0.30, 0.44))), "bark_dark")
    armR.add(make_leaf(length=0.22, width=0.10, mat=xform((-0.48, -0.06, 0.68), (12.0, -42.0, 0.0))), "leaf_bright")
    parts.append(armR)

    # Weapon (child of armR): blooming leafy branch club sprout
    weapon = PartBuilder("weapon", pivot=(-0.44, -0.30, 0.44), parent="armR")
    weapon.add(make_cylinder(0.036, 0.052, 0.30, segments=6, mat=xform((-0.47, -0.34, 0.56), (26.0, -18.0, 0.0))), "bark_dark")
    weapon.add(make_leaf(length=0.24, width=0.11, mat=xform((-0.52, -0.38, 0.69), (18.0, -28.0, 0.0))), "leaf_bright")
    parts.append(weapon)

    # Cape: hanging mossy back vine curtain
    cape = PartBuilder("cape", pivot=(0.0, 0.24, 0.86))
    _add_cape_ribbon(cape, top_y=0.24, top_z=0.84, top_w=0.40, bot_w=0.48, length=0.42, flare_y=0.12, main_style="leaf_mid")
    parts.append(cape)

    # Hidden Tier 2 parts
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.56), parent="body", hidden=True)
    tier2_trim.add(make_cylinder(0.325, 0.325, 0.075, segments=10, mat=xform((0.0, 0.0, 0.78))), "gold")
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.24, 0.86), parent="cape", hidden=True)
    _add_cape_ribbon(tier2_cape, top_y=0.26, top_z=0.85, top_w=0.48, bot_w=0.66, length=0.58, flare_y=0.18, main_style="leaf_bright", with_trim_band=True)
    parts.append(tier2_cape)

    # Hidden Tier 3 parts
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, 0.0, 0.94), parent="head", hidden=True)
    for ox, oz in ((-0.16, 1.56), (0.0, 1.66), (0.16, 1.56)):
        tier3_crest.add(make_sphere(0.068, u_segments=6, v_segments=4, mat=xform((ox, -0.06, oz))), "petal_cream")
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.0, -0.24, 0.60), parent="body", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.0, -0.26, 0.60), radius=0.22, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Grove_G01_LOD0", parts, ao_dist=0.30, ao_rays=16)


# ---------------------------------------------------------------------------
# G02 — Thorn Archer (slim hooded elf, leaf cloak, bow taller than figure!)
# ---------------------------------------------------------------------------

def build_g02_thorn_archer() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base, grove=True)
    parts.append(base)

    body = PartBuilder("body", pivot=(0.0, 0.0, 0.54))
    _add_boots_and_legs(body, hip_x=0.118, boot_y=-0.03, boot_style="bark_brown", greave_style="leaf_dark", trim_style="cream_trim", boot_scale=0.92)

    # Slim agile tunic torso
    torso_prof = [
        (0.0, 0.42),
        (0.16, 0.43),
        (0.175, 0.56),
        (0.205, 0.72),
        (0.165, 0.83),
        (0.0, 0.84),
    ]
    body.add(make_lathe(torso_prof, segments=8, scale_xy=(1.04, 0.84), smooth=True), "cream_trim")
    # Leather diagonal chest baldric strap + belt
    body.add(
        make_bevel_box((0.068, 0.045, 0.34), bevel=0.012, segments=1, mat=xform((0.0, -0.165, 0.66), (8.0, 32.0, 0.0))),
        "bark_brown",
    )
    belt_prof = [(0.165, 0.47), (0.195, 0.47), (0.198, 0.535), (0.165, 0.535)]
    body.add(make_lathe(belt_prof, segments=8, scale_xy=(1.04, 0.86), smooth=True, cap_bottom=False, cap_top=False), "bark_dark")
    body.add(make_bevel_box((0.09, 0.048, 0.08), bevel=0.012, segments=1, mat=xform((0.0, -0.185, 0.502))), "gold")
    # Flared split leaf tunic skirt flaps
    body.add(
        make_bevel_box((0.155, 0.055, 0.22), bevel=0.015, segments=1, taper_bottom=(0.74, 1.0), mat=xform((0.095, -0.145, 0.37), (-10.0, 12.0, 0.0))),
        "leaf_bright",
        mirror_x=True,
    )
    parts.append(body)

    # Head: cute elf face + pointed ears + pointed swept green leaf hood
    head = PartBuilder("head", pivot=(0.0, 0.0, 0.84))
    head.add(make_sphere(0.168, u_segments=8, v_segments=5, scale=(0.98, 0.96, 0.96), mat=xform((0.0, -0.05, 0.99))), "skin")
    _add_eyes(head, y_pos=-0.205, z_pos=0.992, x_sep=0.062, radius=0.025, style="eye_dark")
    # Pointed elf ears peeking out beside hood rim
    head.add(
        make_tapered_tube(
            [(0.14, -0.04, 0.99), (0.21, -0.02, 1.02), (0.27, 0.02, 1.055)],
            [0.036, 0.024, 0.008],
            segments=5,
        ),
        "skin",
        mirror_x=True,
    )
    # Pointed trailing forest hood swept back
    hood_pts = [
        (0.0, 0.00, 0.86),
        (0.0, 0.02, 0.99),
        (0.0, 0.07, 1.13),
        (0.0, 0.17, 1.26),
        (0.0, 0.31, 1.32),
        (0.0, 0.42, 1.26),
    ]
    hood_radii = [(0.225, 0.195), (0.232, 0.212), (0.190, 0.186), (0.118, 0.118), (0.052, 0.052), (0.016, 0.016)]
    head.add(make_tapered_tube(hood_pts, hood_radii, segments=8, smooth=True), "archer_teal")
    # Crisp bright feather/leaf accent tucked into side of hood
    head.add(
        make_leaf(length=0.26, width=0.088, thickness=0.020, arch=0.03, mat=xform((0.15, 0.02, 1.14), (10.0, 36.0, -18.0))),
        "leaf_bright",
    )
    parts.append(head)

    # Left arm (+X) raised drawing arrow string near cheek
    armL = PartBuilder("armL", pivot=(0.20, 0.0, 0.72))
    _add_arm_limb(
        armL,
        side=1.0,
        shoulder=(0.20, 0.0, 0.72),
        elbow=(0.30, -0.06, 0.66),
        hand=(0.14, -0.26, 0.72),
        sleeve_style="archer_teal",
        bracer_style="bark_brown",
        hand_style="skin",
        upper_r=0.068,
        bracer_r=0.072,
        hand_r=0.076,
    )
    parts.append(armL)

    # Right arm (-X) extended forward-sideways holding GIANT leaf bow!
    armR = PartBuilder("armR", pivot=(-0.20, 0.0, 0.72))
    _add_arm_limb(
        armR,
        side=-1.0,
        shoulder=(-0.20, 0.0, 0.72),
        elbow=(-0.34, -0.10, 0.70),
        hand=(-0.44, -0.22, 0.74),
        sleeve_style="archer_teal",
        bracer_style="bark_brown",
        hand_style="skin",
        upper_r=0.068,
        bracer_r=0.072,
        hand_r=0.076,
    )
    parts.append(armR)

    # Weapon (child of armR): BOW TALLER THAN THE FIGURE made of TWO sculpted leaves!
    bow_x, bow_y, bow_z = -0.46, -0.24, 0.74
    weapon = PartBuilder("weapon", pivot=(-0.44, -0.22, 0.74), parent="armR")
    # Curved wooden riser grip
    weapon.add(
        make_tapered_tube(
            [
                (bow_x + 0.06, bow_y + 0.02, bow_z - 0.30),
                (bow_x, bow_y, bow_z - 0.14),
                (bow_x - 0.02, bow_y, bow_z),
                (bow_x, bow_y, bow_z + 0.14),
                (bow_x + 0.06, bow_y + 0.02, bow_z + 0.30),
            ],
            [0.028, 0.036, 0.042, 0.036, 0.028],
            segments=6,
        ),
        "bark_brown",
    )
    # Upper sweeping leaf limb reaching z = ~1.62 (taller than archer's head!)
    upper_leaf = [
        (0.0, 0.0),
        (-0.11, 0.18),
        (-0.15, 0.42),
        (-0.08, 0.68),
        (0.14, 0.88),
        (0.06, 0.56),
        (0.08, 0.24),
    ]
    weapon.add(
        make_extruded_plate(upper_leaf, thickness=0.042, bevel=0.012, normal_axis="Y", mat=xform((bow_x + 0.02, bow_y, bow_z + 0.08))),
        "leaf_bright",
    )
    # Lower sweeping leaf limb reaching z = ~0.16 (stays cleanly above base floor!)
    lower_leaf = [
        (0.0, 0.0),
        (0.07, -0.17),
        (0.05, -0.35),
        (0.13, -0.50),
        (-0.07, -0.42),
        (-0.13, -0.25),
        (-0.09, -0.10),
    ]
    weapon.add(
        make_extruded_plate(lower_leaf, thickness=0.042, bevel=0.012, normal_axis="Y", mat=xform((bow_x + 0.02, bow_y, bow_z - 0.08))),
        "leaf_bright",
    )
    # Bowstring linking leaf tips (z = 0.16 -> 1.70)
    weapon.add(
        make_cylinder(0.010, 0.010, 1.52, segments=5, mat=xform((bow_x + 0.15, bow_y + 0.02, bow_z + 0.19))),
        "cream_trim",
    )
    # Ready arrow nocked horizontally forward (-X / -Y)
    ar_mat = xform((bow_x - 0.02, bow_y - 0.06, bow_z), (0.0, 90.0, 22.0))
    weapon.add(make_cylinder(0.015, 0.015, 0.58, segments=5, mat=ar_mat), "wood")
    weapon.add(make_crystal(height=0.14, radius=0.036, sides=4, mat=ar_mat @ xform((0.0, 0.0, -0.38), (180.0, 0.0, 0.0))), "bark_dark")
    # Small thorn spines along outer leaf bow arc
    for tz, ry in ((0.44, -68.0), (0.28, -82.0), (-0.28, -98.0), (-0.44, -112.0)):
        weapon.add(make_crystal(height=0.10, radius=0.022, sides=4, mat=xform((bow_x - 0.10, bow_y, bow_z + tz), (0.0, ry, 0.0))), "bark_dark")
    parts.append(weapon)

    # Cape + quiver strapped diagonally across back!
    cape = PartBuilder("cape", pivot=(0.0, 0.17, 0.78))
    _add_cape_ribbon(cape, top_y=0.16, top_z=0.77, top_w=0.34, bot_w=0.44, length=0.44, flare_y=0.14, main_style="leaf_dark")
    # Leather quiver cylinder + 3 bright arrow fletchings peeking behind shoulder
    q_mat = xform((0.18, 0.22, 0.76), (14.0, 22.0, 0.0))
    cape.add(make_cylinder(0.062, 0.072, 0.40, segments=7, mat=q_mat), "bark_brown")
    for ox in (-0.026, 0.0, 0.026):
        cape.add(
            make_bevel_box((0.018, 0.045, 0.095), bevel=0.0, segments=0, mat=q_mat @ xform((ox, 0.0, 0.24))),
            "cream_trim",
        )
    parts.append(cape)

    # Hidden Tier 2 parts
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.54), parent="body", hidden=True)
    tier2_trim.add(make_bevel_box((0.22, 0.06, 0.06), bevel=0.015, segments=1, mat=xform((0.0, -0.19, 0.76))), "gold")
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.17, 0.78), parent="cape", hidden=True)
    _add_cape_ribbon(tier2_cape, top_y=0.19, top_z=0.78, top_w=0.42, bot_w=0.60, length=0.60, flare_y=0.20, main_style="leaf_bright", with_trim_band=True)
    parts.append(tier2_cape)

    # Hidden Tier 3 parts
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, 0.0, 0.84), parent="head", hidden=True)
    tier3_crest.add(make_sphere(0.062, u_segments=6, v_segments=4, mat=xform((0.0, -0.14, 1.15))), "petal_cream")
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.0, -0.20, 0.68), parent="body", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.0, -0.22, 0.66), radius=0.18, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Grove_G02_LOD0", parts, ao_dist=0.28, ao_rays=16)


# ---------------------------------------------------------------------------
# G03 — Fairy (small hovering figure, 4 big petal wings, flower hat, seed wand)
# ---------------------------------------------------------------------------

def build_g03_fairy() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base, grove=True)
    # Tiny glowing pollen sparkles near base top (body hovers cleanly above them!)
    base.add(make_icosphere(0.042, subdivisions=0, mat=xform((0.18, -0.14, BASE_TOP_Z + 0.08))), "petal_cream")
    base.add(make_icosphere(0.036, subdivisions=0, mat=xform((-0.16, 0.12, BASE_TOP_Z + 0.10))), "core_glow")
    parts.append(base)

    # Hovering small fairy body (feet stop at z~0.36, leaving clear air gap above base!)
    body = PartBuilder("body", pivot=(0.0, 0.0, 0.62))
    # Graceful floating legs trailing slightly back
    body.add(
        make_tapered_tube(
            [(0.065, 0.0, 0.56), (0.075, 0.05, 0.44), (0.068, 0.09, 0.34)],
            [0.046, 0.036, 0.022],
            segments=5,
        ),
        "skin",
        mirror_x=True,
    )
    # Scalloped bright leaf-petal dress skirt
    skirt_prof = [
        (0.0, 0.46),
        (0.24, 0.48),
        (0.21, 0.56),
        (0.135, 0.66),
        (0.0, 0.68),
    ]
    body.add(make_lathe(skirt_prof, segments=10, smooth=True, scallop_amp=0.16, scallop_freq=5), "leaf_bright")
    # Petite bodice torso
    bodice_prof = [(0.115, 0.66), (0.145, 0.74), (0.125, 0.83), (0.0, 0.85)]
    body.add(make_lathe(bodice_prof, segments=8, smooth=True), "leaf_mid")
    # Pink flower-ribbon waist sash
    sash_prof = [(0.122, 0.65), (0.155, 0.65), (0.155, 0.70), (0.122, 0.70)]
    body.add(make_lathe(sash_prof, segments=8, smooth=True, cap_bottom=False, cap_top=False), "petal_pink")
    parts.append(body)

    # Head: sweet oversized fairy face + cupped FLOWER BLOSSOM HAT!
    head = PartBuilder("head", pivot=(0.0, 0.0, 0.85))
    head.add(make_sphere(0.162, u_segments=8, v_segments=5, scale=(1.0, 0.96, 0.96), mat=xform((0.0, -0.02, 0.98))), "skin")
    _add_eyes(head, y_pos=-0.172, z_pos=0.978, x_sep=0.058, radius=0.026, style="eye_dark")
    # Soft leafy bob hair framing cheeks
    head.add(
        make_sphere(0.088, u_segments=6, v_segments=4, scale=(0.82, 0.95, 1.05), mat=xform((0.145, 0.02, 0.96))),
        "leaf_dark",
        mirror_x=True,
    )
    # Inverted scalloped petal flower hat perched cleanly on crown (rotated around local 0!)
    hat_prof = [
        (0.0, -0.06),
        (0.17, -0.05),
        (0.29, 0.01),
        (0.24, 0.08),
        (0.10, 0.14),
        (0.0, 0.15),
    ]
    head.add(
        make_lathe(hat_prof, segments=10, smooth=True, scallop_amp=0.20, scallop_freq=5, mat=xform((0.0, 0.00, 1.11), (-8.0, 0.0, 0.0))),
        "petal_pink",
    )
    # Curled green flower stem atop hat + cream bud
    head.add(
        make_tapered_tube(
            [(0.0, 0.01, 1.24), (0.04, 0.03, 1.32), (0.10, 0.05, 1.36)],
            [0.028, 0.020, 0.012],
            segments=5,
        ),
        "leaf_bright",
    )
    head.add(make_sphere(0.048, u_segments=6, v_segments=4, mat=xform((0.10, 0.05, 1.37))), "petal_cream")
    parts.append(head)

    # Left dainty arm (+X)
    armL = PartBuilder("armL", pivot=(0.14, 0.0, 0.78))
    armL.add(
        make_tapered_tube([(0.14, 0.0, 0.78), (0.24, -0.06, 0.74), (0.28, -0.14, 0.80)], [0.048, 0.042, 0.038], segments=6),
        "leaf_bright",
    )
    armL.add(make_sphere(0.052, u_segments=6, v_segments=4, mat=xform((0.28, -0.14, 0.80))), "skin")
    parts.append(armL)

    # Right dainty arm (-X) holding glowing seed wand
    armR = PartBuilder("armR", pivot=(-0.14, 0.0, 0.78))
    armR.add(
        make_tapered_tube([(-0.14, 0.0, 0.78), (-0.25, -0.08, 0.72), (-0.31, -0.18, 0.74)], [0.048, 0.042, 0.038], segments=6),
        "leaf_bright",
    )
    armR.add(make_sphere(0.052, u_segments=6, v_segments=4, mat=xform((-0.31, -0.18, 0.74))), "skin")
    parts.append(armR)

    # Weapon (child of armR): curved vine SEED WAND with glowing pollen core orb!
    weapon = PartBuilder("weapon", pivot=(-0.31, -0.18, 0.74), parent="armR")
    weapon.add(
        make_tapered_tube(
            [(-0.30, -0.17, 0.56), (-0.32, -0.18, 0.78), (-0.35, -0.20, 0.96), (-0.34, -0.20, 1.06)],
            [0.018, 0.022, 0.024, 0.030],
            segments=6,
        ),
        "bark_brown",
    )
    # Two cupping calyx leaves holding the glowing seed
    calyx_pts = [(0.0, 0.0), (0.06, 0.05), (0.07, 0.12), (0.0, 0.18), (-0.06, 0.12), (-0.05, 0.05)]
    weapon.add(
        make_extruded_plate(calyx_pts, thickness=0.018, bevel=0.006, normal_axis="Y", mat=xform((-0.34, -0.20, 1.04), (0.0, 32.0, 0.0))),
        "leaf_bright",
    )
    weapon.add(
        make_extruded_plate(calyx_pts, thickness=0.018, bevel=0.006, normal_axis="Y", mat=xform((-0.34, -0.20, 1.04), (0.0, -32.0, 0.0))),
        "leaf_bright",
    )
    weapon.add(make_sphere(0.088, u_segments=8, v_segments=5, mat=xform((-0.34, -0.20, 1.155))), "core_glow")
    parts.append(weapon)

    # Wings (4 BIG petal wings — named `wings` per T05 "cape or wings"!)
    wings = PartBuilder("wings", pivot=(0.0, 0.12, 0.78))
    upper_petal = [
        (0.0, 0.0),
        (0.18, 0.12),
        (0.42, 0.28),
        (0.66, 0.44),
        (0.74, 0.58),
        (0.62, 0.68),
        (0.40, 0.64),
        (0.20, 0.46),
        (0.08, 0.24),
        (0.02, 0.08),
    ]
    wings.add(
        make_extruded_plate(upper_petal, thickness=0.026, bevel=0.008, normal_axis="Y", mat=xform((0.06, 0.13, 0.78), (-16.0, 0.0, 14.0))),
        "petal_pink",
        mirror_x=True,
    )
    inner_vein = [(0.06, 0.10), (0.34, 0.28), (0.56, 0.48), (0.48, 0.56), (0.24, 0.40), (0.08, 0.22)]
    wings.add(
        make_extruded_plate(inner_vein, thickness=0.032, bevel=0.006, normal_axis="Y", mat=xform((0.06, 0.12, 0.78), (-16.0, 0.0, 14.0))),
        "petal_cream",
        mirror_x=True,
    )
    lower_petal = [
        (0.0, 0.0),
        (0.18, -0.02),
        (0.42, -0.10),
        (0.50, -0.22),
        (0.42, -0.34),
        (0.22, -0.36),
        (0.08, -0.24),
        (0.02, -0.10),
    ]
    wings.add(
        make_extruded_plate(lower_petal, thickness=0.024, bevel=0.007, normal_axis="Y", mat=xform((0.06, 0.14, 0.72), (-14.0, 0.0, 10.0))),
        "petal_cream",
        mirror_x=True,
    )
    parts.append(wings)

    # Hidden Tier 2 parts
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.62), parent="body", hidden=True)
    tier2_trim.add(make_lathe([(0.22, 0.48), (0.26, 0.48), (0.24, 0.52), (0.21, 0.52)], segments=10, cap_bottom=False, cap_top=False), "gold")
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.12, 0.78), parent="wings", hidden=True)
    tier2_cape.add(
        make_extruded_plate(upper_petal, thickness=0.022, bevel=0.006, normal_axis="Y", mat=xform((0.08, 0.16, 0.80), (-18.0, 0.0, 16.0), (1.16, 1.0, 1.16))),
        "core_glow",
        mirror_x=True,
    )
    parts.append(tier2_cape)

    # Hidden Tier 3 parts
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, 0.0, 0.85), parent="head", hidden=True)
    for ang in (-35.0, 0.0, 35.0):
        tier3_crest.add(
            make_crystal(height=0.14, radius=0.032, sides=4, mat=xform((math.sin(math.radians(ang)) * 0.12, -0.06, 1.18), (-12.0, ang, 0.0))),
            "gold",
        )
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.0, -0.14, 0.66), parent="body", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.0, -0.18, 0.66), radius=0.16, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Grove_G03_LOD0", parts, ao_dist=0.26, ao_rays=16)


# ---------------------------------------------------------------------------
# G04 — Moss Guardian (wide squat stone figure, moss shoulders/head, huge fists, NO neck)
# ---------------------------------------------------------------------------

def build_g04_moss_guardian() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base, grove=True)
    parts.append(base)

    body = PartBuilder("body", pivot=(0.0, 0.0, 0.50))
    # Wide squat chunky stone pillar feet
    body.add(
        make_bevel_box((0.26, 0.30, 0.24), bevel=0.055, segments=1, taper_top=(0.86, 0.86), mat=xform((0.20, -0.02, BASE_TOP_Z + 0.11)), smooth=False),
        "stone_rock",
        mirror_x=True,
    )
    # Massive squat blocky boulder chest
    body.add(
        make_bevel_box((0.68, 0.52, 0.56), bevel=0.09, segments=1, taper_bottom=(0.84, 0.88), mat=xform((0.0, 0.0, 0.62)), smooth=False),
        "stone_rock",
    )
    body.add(
        make_bevel_box((0.46, 0.14, 0.36), bevel=0.036, segments=1, taper_bottom=(0.76, 1.0), mat=xform((0.0, -0.26, 0.64)), smooth=False),
        "stone_base",
    )
    # Glowing emerald moss rune diamond carved in chest
    body.add(
        make_bevel_box((0.14, 0.05, 0.16), bevel=0.014, segments=1, mat=xform((0.0, -0.325, 0.65), (0.0, 45.0, 0.0))),
        "grove_glow",
    )
    # Waist belt stone blocks
    body.add(
        make_bevel_box((0.56, 0.44, 0.14), bevel=0.032, segments=1, mat=xform((0.0, 0.0, 0.34)), smooth=False),
        "stone_base",
    )
    # HUGE boulder shoulder blocks + thick lush moss cushions
    body.add(
        make_bevel_box((0.30, 0.38, 0.30), bevel=0.068, segments=1, mat=xform((0.42, 0.0, 0.78), (0.0, 14.0, 0.0)), smooth=False),
        "stone_rock",
        mirror_x=True,
    )
    body.add(
        make_icosphere(0.22, subdivisions=1, scale=(1.22, 1.05, 0.62), mat=xform((0.43, -0.02, 0.94), (0.0, 14.0, 0.0))),
        "moss_green",
        mirror_x=True,
    )
    parts.append(body)

    # Head: NO NECK — boulder head nestled straight between huge shoulders!
    head = PartBuilder("head", pivot=(0.0, -0.04, 0.88))
    head.add(
        make_bevel_box((0.38, 0.34, 0.28), bevel=0.068, segments=1, taper_top=(0.86, 0.84), mat=xform((0.0, -0.06, 0.94)), smooth=False),
        "stone_base",
    )
    # Overhanging heavy stone brow slab casting fierce mossy shade over eyes
    head.add(
        make_bevel_box((0.40, 0.16, 0.11), bevel=0.028, segments=1, mat=xform((0.0, -0.19, 1.01)), smooth=False),
        "stone_rock",
    )
    _add_eyes(head, y_pos=-0.228, z_pos=0.928, x_sep=0.092, radius=0.032, style="grove_glow")
    # Lush moss dome cap crowning head + cheerful tiny sprout leaf
    head.add(
        make_icosphere(0.22, subdivisions=1, scale=(1.18, 1.02, 0.56), mat=xform((0.0, -0.03, 1.09))),
        "moss_green",
    )
    head.add(
        make_leaf(length=0.20, width=0.095, mat=xform((0.06, -0.04, 1.18), (12.0, 26.0, 0.0))),
        "leaf_bright",
    )
    parts.append(head)

    # Left arm (+X): massive blocky stone limb + HUGE fist hanging low!
    armL = PartBuilder("armL", pivot=(0.46, 0.0, 0.72))
    armL.add(
        make_bevel_box((0.22, 0.24, 0.30), bevel=0.045, segments=1, mat=xform((0.52, -0.02, 0.58), (6.0, 10.0, 0.0)), smooth=False),
        "stone_rock",
    )
    armL.add(
        make_bevel_box((0.27, 0.28, 0.26), bevel=0.052, segments=1, mat=xform((0.56, -0.08, 0.38), (10.0, 4.0, 0.0)), smooth=False),
        "stone_base",
    )
    # Huge low-hanging boulder fist
    armL.add(
        make_bevel_box((0.30, 0.31, 0.26), bevel=0.058, segments=1, mat=xform((0.58, -0.14, 0.22)), smooth=False),
        "stone_rock",
    )
    armL.add(
        make_bevel_box((0.09, 0.10, 0.12), bevel=0.0, segments=0, mat=xform((0.66, -0.28, 0.21))),
        "stone_base",
    )
    armL.add(make_icosphere(0.145, subdivisions=1, scale=(1.15, 1.0, 0.56), mat=xform((0.56, -0.08, 0.52))), "moss_green")
    parts.append(armL)

    # Right arm (-X): mirror huge stone fist
    armR = PartBuilder("armR", pivot=(-0.46, 0.0, 0.72))
    armR.add(
        make_bevel_box((0.22, 0.24, 0.30), bevel=0.045, segments=1, mat=xform((-0.52, -0.02, 0.58), (6.0, -10.0, 0.0)), smooth=False),
        "stone_rock",
    )
    armR.add(
        make_bevel_box((0.27, 0.28, 0.26), bevel=0.052, segments=1, mat=xform((-0.56, -0.08, 0.38), (10.0, -4.0, 0.0)), smooth=False),
        "stone_base",
    )
    armR.add(
        make_bevel_box((0.30, 0.31, 0.26), bevel=0.058, segments=1, mat=xform((-0.58, -0.14, 0.22)), smooth=False),
        "stone_rock",
    )
    armR.add(
        make_bevel_box((0.09, 0.10, 0.12), bevel=0.0, segments=0, mat=xform((-0.66, -0.28, 0.21))),
        "stone_base",
    )
    armR.add(make_icosphere(0.145, subdivisions=1, scale=(1.15, 1.0, 0.56), mat=xform((-0.56, -0.08, 0.52))), "moss_green")
    parts.append(armR)

    # Weapon (child of armR): mossy jagged boulder knuckle ridge
    weapon = PartBuilder("weapon", pivot=(-0.58, -0.14, 0.22), parent="armR")
    weapon.add(make_crystal(height=0.22, radius=0.068, sides=5, mat=xform((-0.68, -0.20, 0.28), (22.0, -46.0, 0.0))), "grove_glow")
    weapon.add(make_crystal(height=0.16, radius=0.052, sides=5, mat=xform((-0.64, -0.14, 0.34), (10.0, -32.0, 0.0))), "stone_trim")
    parts.append(weapon)

    # Cape: chunky mossy boulder hunch on back
    cape = PartBuilder("cape", pivot=(0.0, 0.24, 0.72))
    cape.add(
        make_bevel_box((0.46, 0.26, 0.42), bevel=0.068, segments=1, mat=xform((0.0, 0.30, 0.68)), smooth=False),
        "stone_rock",
    )
    cape.add(
        make_icosphere(0.24, subdivisions=1, scale=(1.22, 0.90, 0.66), mat=xform((0.0, 0.32, 0.88))),
        "moss_green",
    )
    parts.append(cape)

    # Hidden Tier 2 parts
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.50), parent="body", hidden=True)
    tier2_trim.add(make_bevel_box((0.36, 0.40, 0.08), bevel=0.018, segments=1, mat=xform((0.44, 0.0, 0.92), (0.0, 14.0, 0.0))), "gold", mirror_x=True)
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.24, 0.72), parent="cape", hidden=True)
    tier2_cape.add(make_crystal(height=0.34, radius=0.09, sides=5, mat=xform((0.18, 0.34, 0.96), (-14.0, 18.0, 0.0))), "grove_glow", mirror_x=True)
    parts.append(tier2_cape)

    # Hidden Tier 3 parts
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, -0.04, 0.88), parent="head", hidden=True)
    tier3_crest.add(make_crystal(height=0.28, radius=0.072, sides=5, mat=xform((0.0, -0.04, 1.18))), "gold")
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.0, -0.28, 0.65), parent="body", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.0, -0.32, 0.65), radius=0.24, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Grove_G04_LOD0", parts, ao_dist=0.32, ao_rays=16)


UNIT_BUILDERS = {
    "G01": ("IMS_Grove_G01_LOD0", build_g01_treant),
    "G02": ("IMS_Grove_G02_LOD0", build_g02_thorn_archer),
    "G03": ("IMS_Grove_G03_LOD0", build_g03_fairy),
    "G04": ("IMS_Grove_G04_LOD0", build_g04_moss_guardian),
}
