"""Unit builders for T04 art exemplar (hand-painted miniature low-poly).

Builds four distinct units facing -Y in Blender (so +Z in Unity):
  - E01 Ember Guard  (Ember Tank: wide heavy armour, anvil shield w/ flame, dome helmet + crest)
  - E02 Flame Knight (Ember Melee: broad shoulders, short flame crest, diagonal broadsword)
  - E03 Fire Mage    (Ember Mage: pointed amber hood, crimson robe, tall staff w/ round flame orb)
  - F01 Ice Knight   (Frost Tank: steel armour, tall sweeping blue plume, ice wedge shield)

Every unit has a rig-free child hierarchy under `root`:
  root -> base, body, head, armL, armR, weapon (child of armR), cape
plus hidden Tier 2 / Tier 3 upgrade objects:
  tier2_trim, tier2_cape, tier3_crest, tier3_laurel
"""

from __future__ import annotations

import math
from typing import List, Tuple

import bpy

from mathutils import Matrix, Vector

from kit import (
    PartBuilder,
    finalize_model,
    make_bevel_box,
    make_bent_ribbon,
    make_crystal,
    make_cylinder,
    make_extruded_plate,
    make_flame_tongue,
    make_icosphere,
    make_lathe,
    make_leaf,
    make_sphere,
    make_tapered_tube,
    xform,
)


# ---------------------------------------------------------------------------
# Shared round stone miniature base with grass rim (~190 tris)
# ---------------------------------------------------------------------------

BASE_TOP_Z = 0.135


def _add_unit_base(pb: PartBuilder, *, frost_tint: bool = False) -> None:
    stone_style = "stone_rock" if frost_tint else "stone_base"
    # Chunky bevelled stone pedestal with subtle flared skirt (~0.94m wide)
    stone_prof = [
        (0.0, 0.0),
        (0.45, 0.0),
        (0.49, 0.03),
        (0.47, 0.10),
        (0.44, 0.125),
        (0.0, 0.125),
    ]
    pb.add(make_lathe(stone_prof, segments=10, smooth=True, sharp_angle_deg=55.0), stone_style)

    # Raised rounded grass cushion disc sitting inside the stone lip
    grass_prof = [
        (0.0, 0.115),
        (0.415, 0.118),
        (0.43, 0.138),
        (0.35, 0.150),
        (0.0, 0.148),
    ]
    pb.add(
        make_lathe(grass_prof, segments=10, smooth=True, scallop_amp=0.025, scallop_freq=5),
        "grass_sage" if not frost_tint else "grass_deep",
    )

    # Two small grass tufts/pebbles to break circular outline gently
    tuft_specs = [
        (0.34, -0.22, 0.135, 25.0, 0.055),
        (-0.36, 0.18, 0.132, -40.0, 0.050),
    ]
    for tx, ty, tz, ang, sc in tuft_specs:
        pb.add(
            make_icosphere(sc, subdivisions=1, scale=(1.2, 0.85, 0.55), mat=xform((tx, ty, tz), (0.0, 0.0, ang))),
            "stone_trim" if frost_tint else "grass_deep",
        )


def _add_boots_and_legs(
    pb: PartBuilder,
    *,
    hip_x: float = 0.135,
    boot_y: float = -0.04,
    boot_style: str = "leather",
    greave_style: str = "ember_red",
    trim_style: str = "gold",
    boot_scale: float = 1.0,
) -> None:
    """Chunky overlapping miniature boots + rounded shin greaves (mirrored L/R)."""
    # Boot foot (rounded heavy toe pointing -Y)
    foot_mat = xform((hip_x, boot_y - 0.045 * boot_scale, BASE_TOP_Z + 0.070 * boot_scale), (0.0, 0.0, -8.0))
    pb.add(
        make_bevel_box(
            (0.185 * boot_scale, 0.27 * boot_scale, 0.14 * boot_scale),
            bevel=0.048 * boot_scale,
            segments=1,
            taper_top=(0.86, 0.82),
            mat=foot_mat,
        ),
        boot_style,
        mirror_x=True,
    )
    # Chunky ankle cuff ring / folded boot lip
    cuff_mat = xform((hip_x, boot_y, BASE_TOP_Z + 0.165 * boot_scale), (0.0, 0.0, 0.0))
    pb.add(
        make_cylinder(
            0.098 * boot_scale,
            0.110 * boot_scale,
            0.075 * boot_scale,
            segments=7,
            bevel=0.0,
            mat=cuff_mat,
        ),
        trim_style,
        mirror_x=True,
    )
    # Short sturdy shin greave connecting cuff into tunic/pelvis
    leg_mat = xform((hip_x, 0.0, BASE_TOP_Z + 0.255 * boot_scale), (0.0, 0.0, 0.0))
    pb.add(
        make_cylinder(
            0.088 * boot_scale,
            0.105 * boot_scale,
            0.18 * boot_scale,
            segments=7,
            mat=leg_mat,
        ),
        greave_style,
        mirror_x=True,
    )


def _add_arm_limb(
    pb: PartBuilder,
    *,
    side: float,
    shoulder: Tuple[float, float, float],
    elbow: Tuple[float, float, float],
    hand: Tuple[float, float, float],
    sleeve_style: str,
    bracer_style: str,
    hand_style: str,
    upper_r: float = 0.088,
    bracer_r: float = 0.092,
    hand_r: float = 0.105,
    wide_cuff: bool = False,
) -> None:
    """Chunky curved miniature arm + cuff/bracer + oversized fist."""
    pb.add(
        make_tapered_tube(
            [shoulder, elbow, hand],
            [upper_r, upper_r * 0.96, upper_r * 0.88],
            segments=8,
        ),
        sleeve_style,
    )
    # Flared bracer / sleeve cuff
    ex, ey, ez = elbow
    hx, hy, hz = hand
    mx, my, mz = (ex + hx) * 0.5, (ey + hy) * 0.5, (ez + hz) * 0.5
    if wide_cuff:
        pb.add(
            make_tapered_tube(
                [(ex, ey, ez), (hx, hy, hz)],
                [upper_r * 1.15, bracer_r * 1.48],
                segments=8,
            ),
            bracer_style,
        )
    else:
        pb.add(
            make_tapered_tube(
                [(mx, my, mz), (hx, hy, hz)],
                [bracer_r * 1.05, bracer_r * 1.18],
                segments=8,
            ),
            bracer_style,
        )
    # Big chunky miniature gauntlet/fist
    pb.add(
        make_sphere(hand_r, u_segments=8, v_segments=5, scale=(1.05, 0.96, 0.96), mat=xform(hand, (0.0, 0.0, 0.0))),
        hand_style,
    )


def _add_eyes(pb: PartBuilder, y_pos: float, z_pos: float, x_sep: float = 0.078, radius: float = 0.028, style: str = "eye_dark") -> None:
    pb.add(
        make_sphere(radius, u_segments=6, v_segments=4, scale=(0.85, 0.55, 1.12), mat=xform((x_sep, y_pos, z_pos))),
        style,
        mirror_x=True,
    )


def _add_laurel_arc(pb: PartBuilder, center: Tuple[float, float, float], radius: float, n_pairs: int = 4, mat_rot: Tuple[float, float, float] = (0.0, 0.0, 0.0)) -> None:
    """Golden laurel wreath arc crafted from chunky overlapping leaves."""
    cx, cy, cz = center
    for side in (-1.0, 1.0):
        for i in range(n_pairs):
            t = i / max(1, n_pairs - 1)
            ang = math.radians(-115.0 + t * 80.0)
            lx = cx + side * math.cos(ang) * radius
            lz = cz + math.sin(ang) * radius
            tilt = side * (35.0 + t * 38.0)
            m = xform((lx, cy - 0.015, lz), (mat_rot[0], tilt, mat_rot[2]))
            pb.add(make_leaf(length=0.145, width=0.068, thickness=0.020, arch=0.025, mat=m), "gold")


def _add_cape_ribbon(
    pb: PartBuilder,
    *,
    top_y: float,
    top_z: float,
    top_w: float,
    bot_w: float,
    length: float,
    flare_y: float,
    main_style: str,
    trim_style: str = "gold",
    with_trim_band: bool = False,
) -> None:
    """Draped sculpted cape curving gracefully outward along +Y (behind character)."""
    rows = []
    n_rows = 4
    n_cols = 4
    for r in range(n_rows):
        t = r / (n_rows - 1)
        w = top_w + (bot_w - top_w) * t
        z = top_z - length * t
        y = top_y + flare_y * (t ** 1.35)
        row = []
        for c in range(n_cols):
            u = (c / (n_cols - 1)) * 2.0 - 1.0
            # Gentle concave wrap around shoulders & soft wave near bottom
            curl = -0.055 * (1.0 - t * 0.5) * (u * u) + 0.020 * t * math.cos(u * math.pi)
            row.append((u * w * 0.5, y + curl, z))
        rows.append(row)
    pb.add(make_bent_ribbon(rows, thickness=0.036), main_style)
    if with_trim_band:
        # Gold bottom hem ribbon
        hem_rows = [rows[-2], rows[-1]]
        hem_adj = [[(p[0] * 1.03, p[1] + 0.012, p[2] - 0.008) for p in hem_rows[0]],
                   [(p[0] * 1.04, p[1] + 0.016, p[2] - 0.018) for p in hem_rows[1]]]
        pb.add(make_bent_ribbon(hem_adj, thickness=0.044), trim_style)


# ---------------------------------------------------------------------------
# E01 — Ember Guard (heavy tank, anvil shield w/ flame, dome helmet + crest)
# ---------------------------------------------------------------------------

def build_e01_ember_guard() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base)
    parts.append(base)

    body = PartBuilder("body", pivot=(0.0, 0.0, 0.56))
    _add_boots_and_legs(body, hip_x=0.145, boot_y=-0.045, boot_style="leather", greave_style="ember_red_dark", trim_style="bronze", boot_scale=1.08)

    # Sturdy barrel cuirass / torso (thick chunky silhouette)
    torso_prof = [
        (0.0, 0.42),
        (0.24, 0.43),
        (0.28, 0.56),
        (0.31, 0.72),
        (0.25, 0.85),
        (0.14, 0.89),
        (0.0, 0.89),
    ]
    body.add(make_lathe(torso_prof, segments=10, scale_xy=(1.12, 0.88), smooth=True), "ember_red")

    # Thick overlapping front breastplate bib & collar
    body.add(
        make_bevel_box((0.40, 0.12, 0.28), bevel=0.035, segments=1, taper_top=(0.94, 0.90), taper_bottom=(0.76, 0.95), mat=xform((0.0, -0.215, 0.68), (8.0, 0.0, 0.0))),
        "bronze",
    )
    body.add(
        make_bevel_box((0.12, 0.04, 0.14), bevel=0.014, segments=1, mat=xform((0.0, -0.275, 0.70), (6.0, 45.0, 0.0))),
        "gold",
    )
    # Chunky armored belt + large gold buckle
    belt_prof = [(0.265, 0.47), (0.295, 0.47), (0.298, 0.545), (0.265, 0.545)]
    body.add(make_lathe(belt_prof, segments=10, scale_xy=(1.12, 0.90), smooth=True, sharp_angle_deg=55.0, cap_bottom=False, cap_top=False), "leather_dark")
    body.add(
        make_bevel_box((0.13, 0.06, 0.115), bevel=0.02, segments=1, mat=xform((0.0, -0.275, 0.508))),
        "gold",
    )
    # Overlapping waist tassets (left/right hip armor plates + front tabard)
    body.add(
        make_bevel_box((0.18, 0.22, 0.19), bevel=0.028, segments=1, taper_bottom=(1.18, 1.05), mat=xform((0.22, -0.02, 0.40), (0.0, 14.0, 0.0))),
        "ember_red",
        mirror_x=True,
    )
    body.add(
        make_bevel_box((0.21, 0.06, 0.22), bevel=0.020, segments=1, taper_bottom=(0.82, 1.0), mat=xform((0.0, -0.23, 0.37), (-10.0, 0.0, 0.0))),
        "ember_red_bright",
    )
    # MASSIVE domed layered shoulder pauldrons (signature tank bulk!)
    body.add(
        make_sphere(0.205, u_segments=8, v_segments=5, scale=(1.05, 0.98, 0.86), mat=xform((0.33, 0.0, 0.77), (0.0, 24.0, 0.0))),
        "ember_red",
        mirror_x=True,
    )
    # Gold lower rim arc around each pauldron
    body.add(
        make_cylinder(0.205, 0.195, 0.055, segments=8, bevel=0.0, mat=xform((0.34, 0.0, 0.69), (0.0, 26.0, 0.0))),
        "gold",
        mirror_x=True,
    )
    parts.append(body)

    # Head: round armored dome helmet + gold visor band + sweeping coral flame crest
    head = PartBuilder("head", pivot=(0.0, 0.0, 0.88))
    head.add(make_cylinder(0.11, 0.10, 0.10, segments=7, mat=xform((0.0, 0.0, 0.90))), "iron_dark")
    # Dark shadowed inner helm face + warm glowing eyes
    head.add(make_sphere(0.185, u_segments=8, v_segments=5, scale=(1.0, 0.96, 0.94), mat=xform((0.0, -0.02, 1.03))), "iron_dark")
    _add_eyes(head, y_pos=-0.185, z_pos=1.015, x_sep=0.068, radius=0.030, style="eye_glow")
    # Big rounded helmet dome rotated about head center (0, 0, 1.05) to reveal visor cleanly
    helm_prof = [
        (0.215, -0.07),
        (0.238, 0.00),
        (0.228, 0.10),
        (0.182, 0.19),
        (0.095, 0.24),
        (0.0, 0.255),
    ]
    helm_xform = xform((0.0, 0.01, 1.05), (-12.0, 0.0, 0.0))
    head.add(make_lathe(helm_prof, segments=10, smooth=True, mat=helm_xform), "ember_red")
    # Gold brow rim & nasal guard
    brow_prof = [(0.222, -0.02), (0.248, -0.02), (0.248, 0.03), (0.222, 0.03)]
    head.add(make_lathe(brow_prof, segments=10, smooth=True, cap_bottom=False, cap_top=False, mat=helm_xform), "gold")
    head.add(make_bevel_box((0.065, 0.055, 0.16), bevel=0.015, segments=1, mat=xform((0.0, -0.225, 1.035), (8.0, 0.0, 0.0))), "gold")
    # Low sweeping coral-red crest along crown (distinct from tall F01 plume & spiky E02 horns)
    crest_outline = [
        (-0.08, 0.0),
        (0.02, 0.0),
        (0.14, 0.05),
        (0.22, 0.12),
        (0.16, 0.21),
        (0.04, 0.25),
        (-0.08, 0.21),
        (-0.15, 0.12),
        (-0.18, 0.04),
    ]
    # Rotate outline so crest sweeps front (-Y) to back (+Y)
    head.add(
        make_extruded_plate(
            crest_outline,
            thickness=0.085,
            bevel=0.026,
            normal_axis="Y",
            mat=xform((0.0, 0.03, 1.19), (0.0, 0.0, 90.0)),
        ),
        "ember_red_bright",
    )
    parts.append(head)

    # Left arm (+X = viewer's right) holding HUGE anvil-shaped gold-rimmed shield
    armL = PartBuilder("armL", pivot=(0.32, 0.0, 0.72))
    _add_arm_limb(
        armL,
        side=1.0,
        shoulder=(0.32, 0.0, 0.72),
        elbow=(0.40, -0.10, 0.56),
        hand=(0.36, -0.26, 0.52),
        sleeve_style="ember_red_dark",
        bracer_style="bronze",
        hand_style="leather",
        upper_r=0.092,
        bracer_r=0.096,
        hand_r=0.102,
    )
    # BIG chunky Anvil-Shaped Shield (wide flaring top horns + waist taper + flared heavy base)
    shield_mat = xform((0.35, -0.34, 0.57), (6.0, 0.0, 20.0))
    anvil_outer = [
        (-0.29, 0.27),
        (0.0, 0.31),
        (0.29, 0.27),
        (0.24, 0.08),
        (0.18, -0.06),
        (0.22, -0.19),
        (0.0, -0.33),
        (-0.22, -0.19),
        (-0.18, -0.06),
        (-0.24, 0.08),
    ]
    anvil_inner = [(x * 0.80, y * 0.82) for x, y in anvil_outer]
    armL.add(
        make_extruded_plate(anvil_outer, thickness=0.092, bevel=0.022, curve_x=0.35, normal_axis="Y", mat=shield_mat),
        "gold",
    )
    armL.add(
        make_extruded_plate(anvil_inner, thickness=0.056, bevel=0.012, curve_x=0.30, normal_axis="Y", mat=shield_mat @ xform((0.0, -0.032, 0.0))),
        "ember_red_bright",
    )
    # Raised embossed flame emblem on front of shield
    armL.add(
        make_flame_tongue(height=0.30, width=0.105, curve_x=0.03, curve_y=0.0, segments=6, mat=shield_mat @ xform((0.0, -0.065, -0.13), (0.0, 0.0, 0.0), (1.0, 0.42, 1.0))),
        "flame_core",
    )
    parts.append(armL)

    # Right arm (-X = viewer's left)
    armR = PartBuilder("armR", pivot=(-0.32, 0.0, 0.72))
    _add_arm_limb(
        armR,
        side=-1.0,
        shoulder=(-0.32, 0.0, 0.72),
        elbow=(-0.40, -0.06, 0.56),
        hand=(-0.38, -0.22, 0.50),
        sleeve_style="ember_red_dark",
        bracer_style="bronze",
        hand_style="leather",
        upper_r=0.092,
        bracer_r=0.096,
        hand_r=0.108,
    )
    parts.append(armR)

    # Weapon (child of armR): short stubby bronze-iron guard baton/mace tucked low
    weapon = PartBuilder("weapon", pivot=(-0.38, -0.22, 0.50), parent="armR")
    m_baton = xform((-0.40, -0.28, 0.52), (52.0, 0.0, -10.0))
    weapon.add(make_cylinder(0.036, 0.042, 0.28, segments=6, mat=m_baton), "wood_dark")
    weapon.add(make_bevel_box((0.125, 0.125, 0.115), bevel=0.025, segments=1, mat=m_baton @ xform((0.0, 0.0, 0.145))), "bronze")
    parts.append(weapon)

    # Cape (Tier 1 short back mantle)
    cape = PartBuilder("cape", pivot=(0.0, 0.22, 0.80))
    _add_cape_ribbon(cape, top_y=0.21, top_z=0.79, top_w=0.38, bot_w=0.46, length=0.34, flare_y=0.11, main_style="ember_red_dark")
    parts.append(cape)

    # Hidden Tier 2 parts: gold pauldron trim & fuller cape
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.56), parent="body", hidden=True)
    tier2_trim.add(
        make_bevel_box((0.24, 0.24, 0.075), bevel=0.022, segments=1, mat=xform((0.35, 0.0, 0.86), (0.0, 24.0, 0.0))),
        "gold",
        mirror_x=True,
    )
    tier2_trim.add(make_bevel_box((0.38, 0.08, 0.06), bevel=0.015, segments=1, mat=xform((0.0, -0.25, 0.56))), "gold")
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.22, 0.80), parent="cape", hidden=True)
    _add_cape_ribbon(tier2_cape, top_y=0.23, top_z=0.80, top_w=0.46, bot_w=0.66, length=0.58, flare_y=0.18, main_style="ember_red", with_trim_band=True)
    parts.append(tier2_cape)

    # Hidden Tier 3 parts: grand taller crest & golden laurel wreath around shield
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, 0.0, 0.88), parent="head", hidden=True)
    big_crest = [(-0.10, 0.0), (0.06, 0.0), (0.22, 0.09), (0.28, 0.26), (0.14, 0.36), (-0.02, 0.34), (-0.16, 0.20), (-0.22, 0.06)]
    tier3_crest.add(
        make_extruded_plate(big_crest, thickness=0.09, bevel=0.024, normal_axis="Y", mat=xform((0.0, 0.03, 1.24), (0.0, 0.0, 90.0))),
        "gold",
    )
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.35, -0.34, 0.57), parent="armL", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.35, -0.38, 0.56), radius=0.31, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Ember_E01_LOD0", parts, ao_dist=0.28, ao_rays=16)


# ---------------------------------------------------------------------------
# E02 — Flame Knight (slim dark iron & coral armour, open helm w/ tall flame
#        crest, NO shield, huge two-handed wavy flame greatsword overhead)
# ---------------------------------------------------------------------------

def build_e02_flame_knight() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base)
    parts.append(base)

    body = PartBuilder("body", pivot=(0.0, 0.0, 0.56))
    _add_boots_and_legs(
        body,
        hip_x=0.122,
        boot_y=-0.035,
        boot_style="iron_dark",
        greave_style="steel_warm",
        trim_style="coral",
        boot_scale=0.96,
    )

    # Slimmer athletic iron torso with narrow waist (dramatically leaner than E01!)
    torso_prof = [
        (0.0, 0.43),
        (0.155, 0.44),
        (0.165, 0.56),
        (0.240, 0.72),
        (0.205, 0.85),
        (0.115, 0.89),
        (0.0, 0.89),
    ]
    body.add(make_lathe(torso_prof, segments=8, scale_xy=(1.08, 0.82), smooth=True), "iron_dark")
    # Crisp steel front chest chevron plate + glowing ember core diamond
    body.add(
        make_bevel_box(
            (0.30, 0.095, 0.24),
            bevel=0.026,
            segments=1,
            taper_top=(1.08, 0.90),
            taper_bottom=(0.56, 0.95),
            mat=xform((0.0, -0.175, 0.695), (9.0, 0.0, 0.0)),
        ),
        "steel_warm",
    )
    body.add(
        make_bevel_box((0.075, 0.04, 0.11), bevel=0.012, segments=1, mat=xform((0.0, -0.23, 0.70), (6.0, 45.0, 0.0))),
        "coral",
    )
    # Slim dark leather belt + bronze buckle + narrow coral front tabard strip
    belt_prof = [(0.165, 0.475), (0.195, 0.475), (0.198, 0.540), (0.165, 0.540)]
    body.add(
        make_lathe(belt_prof, segments=8, scale_xy=(1.08, 0.84), smooth=True, sharp_angle_deg=55.0, cap_bottom=False, cap_top=False),
        "leather_dark",
    )
    body.add(make_bevel_box((0.095, 0.050, 0.088), bevel=0.014, segments=1, mat=xform((0.0, -0.185, 0.508))), "gold")
    body.add(
        make_bevel_box(
            (0.13, 0.045, 0.25),
            bevel=0.015,
            segments=1,
            taper_bottom=(0.72, 1.0),
            mat=xform((0.0, -0.158, 0.355), (-10.0, 0.0, 0.0)),
        ),
        "coral_dark",
    )
    # Sleek angular iron shoulder pauldrons with thin coral trim (NO big round balls!)
    body.add(
        make_bevel_box(
            (0.18, 0.21, 0.105),
            bevel=0.022,
            segments=1,
            taper_top=(0.82, 0.88),
            mat=xform((0.265, 0.0, 0.79), (0.0, 32.0, 0.0)),
        ),
        "iron_dark",
        mirror_x=True,
    )
    body.add(
        make_bevel_box(
            (0.16, 0.22, 0.042),
            bevel=0.010,
            segments=1,
            mat=xform((0.295, 0.0, 0.745), (0.0, 38.0, 0.0)),
        ),
        "coral",
        mirror_x=True,
    )
    parts.append(body)

    # Head: OPEN-FACE iron helmet revealing cute face + TALL swept flame crest!
    head = PartBuilder("head", pivot=(0.0, 0.0, 0.89))
    head.add(make_cylinder(0.090, 0.085, 0.10, segments=7, mat=xform((0.0, 0.0, 0.90))), "iron_dark")
    head.add(make_sphere(0.168, u_segments=8, v_segments=5, scale=(0.98, 0.96, 0.96), mat=xform((0.0, -0.045, 1.015))), "skin")
    _add_eyes(head, y_pos=-0.198, z_pos=1.012, x_sep=0.062, radius=0.025, style="eye_dark")
    # Open skullcap helmet tilted back (-28 deg X) so eyes & face are completely exposed!
    helm_prof = [
        (0.182, -0.055),
        (0.205, 0.005),
        (0.196, 0.090),
        (0.148, 0.165),
        (0.062, 0.208),
        (0.0, 0.218),
    ]
    helm_xform = xform((0.0, 0.028, 1.072), (-28.0, 0.0, 0.0))
    head.add(make_lathe(helm_prof, segments=8, smooth=True, mat=helm_xform), "iron_dark")
    # Coral brow band along open helmet rim
    brow_prof = [(0.190, -0.028), (0.215, -0.028), (0.215, 0.018), (0.190, 0.018)]
    head.add(
        make_lathe(brow_prof, segments=8, smooth=True, cap_bottom=False, cap_top=False, mat=helm_xform),
        "coral",
    )
    # Slim iron cheek guards framing the open face
    head.add(
        make_bevel_box((0.048, 0.095, 0.15), bevel=0.0, segments=0, taper_bottom=(0.75, 0.72), mat=xform((0.152, -0.065, 0.98), (8.0, 8.0, -10.0))),
        "iron_dark",
        mirror_x=True,
    )
    # TALL blazing 3-tongue crest sweeping boldly above the helmet!
    head.add(
        make_flame_tongue(height=0.40, width=0.090, curve_x=0.04, curve_y=0.09, segments=6, mat=xform((0.0, 0.01, 1.24), (-16.0, 0.0, 0.0))),
        "coral",
    )
    head.add(
        make_flame_tongue(height=0.33, width=0.068, curve_x=0.02, curve_y=0.07, segments=5, mat=xform((0.0, -0.01, 1.245), (-10.0, 0.0, 0.0))),
        "flame_mid",
    )
    head.add(
        make_flame_tongue(height=0.22, width=0.048, curve_x=-0.02, curve_y=0.05, segments=5, mat=xform((0.0, -0.02, 1.245), (-6.0, 0.0, 0.0))),
        "flame_core",
    )
    parts.append(head)

    # Exact two-handed hilt anchor positions
    hand_l_pos = (-0.14, -0.27, 0.64)
    hand_r_pos = (-0.32, -0.23, 0.88)

    # Left arm (+X) reaching across front to grip lower hilt of the greatsword (NO shield!)
    armL = PartBuilder("armL", pivot=(0.25, 0.0, 0.72))
    _add_arm_limb(
        armL,
        side=1.0,
        shoulder=(0.25, 0.0, 0.72),
        elbow=(0.14, -0.21, 0.61),
        hand=hand_l_pos,
        sleeve_style="iron_dark",
        bracer_style="coral",
        hand_style="leather_dark",
        upper_r=0.074,
        bracer_r=0.078,
        hand_r=0.088,
    )
    parts.append(armL)

    # Right arm (-X) raised beside shoulder gripping upper hilt
    armR = PartBuilder("armR", pivot=(-0.25, 0.0, 0.72))
    _add_arm_limb(
        armR,
        side=-1.0,
        shoulder=(-0.25, 0.0, 0.72),
        elbow=(-0.36, -0.10, 0.70),
        hand=hand_r_pos,
        sleeve_style="iron_dark",
        bracer_style="coral",
        hand_style="leather_dark",
        upper_r=0.074,
        bracer_r=0.078,
        hand_r=0.088,
    )
    parts.append(armR)

    # Weapon (child of armR): HUGE two-handed flame-shaped greatsword held diagonally overhead!
    p_bot = Vector(hand_l_pos)
    p_top = Vector(hand_r_pos)
    sw_dir = (p_top - p_bot).normalized()
    grip_len = (p_top - p_bot).length
    sw_mat = Matrix.Translation(p_top) @ sw_dir.to_track_quat("Z", "Y").to_matrix().to_4x4()

    weapon = PartBuilder("weapon", pivot=hand_r_pos, parent="armR")
    # Heavy pommel & wrapped two-handed grip spanning both hands
    weapon.add(make_sphere(0.052, u_segments=6, v_segments=4, mat=sw_mat @ xform((0.0, 0.0, -grip_len - 0.065))), "gold")
    weapon.add(make_cylinder(0.032, 0.032, grip_len + 0.14, segments=6, mat=sw_mat @ xform((0.0, 0.0, -grip_len * 0.5 + 0.01))), "leather_dark")
    # Swept winged crossguard
    guard_outline = [
        (-0.22, 0.055),
        (-0.10, 0.018),
        (0.10, 0.018),
        (0.22, 0.055),
        (0.16, -0.028),
        (0.0, -0.042),
        (-0.16, -0.028),
    ]
    weapon.add(
        make_extruded_plate(guard_outline, thickness=0.068, bevel=0.014, normal_axis="Y", mat=sw_mat @ xform((0.0, 0.0, 0.08))),
        "gold",
    )
    # Huge undulating flame-shaped greatsword blade soaring diagonally above shoulder!
    flame_blade = [
        (-0.068, 0.0),
        (-0.105, 0.16),
        (-0.062, 0.32),
        (-0.118, 0.50),
        (-0.058, 0.68),
        (-0.078, 0.82),
        (0.0, 1.00),
        (0.082, 0.80),
        (0.058, 0.66),
        (0.116, 0.48),
        (0.060, 0.30),
        (0.102, 0.14),
        (0.068, 0.0),
    ]
    weapon.add(
        make_extruded_plate(
            flame_blade,
            thickness=0.048,
            bevel=0.014,
            normal_axis="Y",
            split_sharp_deg=35.0,
            mat=sw_mat @ xform((0.0, 0.0, 0.10)),
        ),
        "coral",
    )
    # Glowing inner flame core along blade center
    inner_core = [
        (-0.036, 0.06),
        (-0.052, 0.36),
        (0.0, 0.78),
        (0.052, 0.36),
        (0.036, 0.06),
    ]
    weapon.add(
        make_extruded_plate(
            inner_core,
            thickness=0.060,
            bevel=0.010,
            normal_axis="Y",
            mat=sw_mat @ xform((0.0, 0.0, 0.10)),
        ),
        "flame_core",
    )
    parts.append(weapon)

    # Slim coral-trimmed iron cape trailing behind narrow waist
    cape = PartBuilder("cape", pivot=(0.0, 0.18, 0.80))
    _add_cape_ribbon(cape, top_y=0.17, top_z=0.79, top_w=0.28, bot_w=0.38, length=0.40, flare_y=0.14, main_style="coral_dark")
    parts.append(cape)

    # Hidden Tier 2 parts
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.56), parent="body", hidden=True)
    tier2_trim.add(make_bevel_box((0.20, 0.24, 0.060), bevel=0.016, segments=1, mat=xform((0.30, 0.0, 0.84), (0.0, 32.0, 0.0))), "gold", mirror_x=True)
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.18, 0.80), parent="cape", hidden=True)
    _add_cape_ribbon(tier2_cape, top_y=0.19, top_z=0.80, top_w=0.38, bot_w=0.58, length=0.62, flare_y=0.22, main_style="coral", with_trim_band=True)
    parts.append(tier2_cape)

    # Hidden Tier 3 parts
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, 0.0, 0.89), parent="head", hidden=True)
    tier3_crest.add(make_flame_tongue(height=0.48, width=0.11, curve_x=0.02, curve_y=0.08, segments=6, mat=xform((0.0, 0.02, 1.24), (-14.0, 0.0, 0.0))), "gold")
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.0, -0.20, 0.68), parent="body", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.0, -0.22, 0.68), radius=0.21, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Ember_E02_LOD0", parts, ao_dist=0.28, ao_rays=16)


# ---------------------------------------------------------------------------
# E03 — Fire Mage (pointed amber hood, wide crimson robe, tall staff w/ flame orb)
# ---------------------------------------------------------------------------

def build_e03_fire_mage() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base)
    parts.append(base)

    body = PartBuilder("body", pivot=(0.0, 0.0, 0.50))
    # Tiny peeking leather boots under robe hem
    body.add(
        make_bevel_box((0.145, 0.21, 0.11), bevel=0.038, segments=1, mat=xform((0.115, -0.075, BASE_TOP_Z + 0.055), (0.0, 0.0, -8.0))),
        "leather",
        mirror_x=True,
    )
    # Flowing flared A-line crimson robe with golden hem band
    robe_prof = [
        (0.0, 0.175),
        (0.32, 0.185),
        (0.35, 0.225),
        (0.28, 0.39),
        (0.215, 0.55),
        (0.225, 0.72),
        (0.17, 0.82),
        (0.0, 0.83),
    ]
    body.add(make_lathe(robe_prof, segments=12, scale_xy=(1.04, 0.94), smooth=True), "robe_crimson")
    # Cream/gold lower hem ring
    hem_prof = [(0.325, 0.18), (0.362, 0.185), (0.352, 0.245), (0.312, 0.245)]
    body.add(make_lathe(hem_prof, segments=12, scale_xy=(1.04, 0.94), smooth=True, cap_bottom=False, cap_top=False), "gold")
    # Front stole strip running vertically down robe
    body.add(
        make_bevel_box((0.13, 0.045, 0.50), bevel=0.012, segments=1, taper_top=(0.76, 1.0), taper_bottom=(1.18, 1.0), mat=xform((0.0, -0.255, 0.44), (-14.0, 0.0, 0.0))),
        "ember_orange",
    )
    # Waist sash belt + round gold sun medallion
    sash_prof = [(0.205, 0.515), (0.245, 0.515), (0.248, 0.58), (0.205, 0.58)]
    body.add(make_lathe(sash_prof, segments=10, scale_xy=(1.04, 0.94), smooth=True, cap_bottom=False, cap_top=False), "leather")
    body.add(make_cylinder(0.068, 0.068, 0.035, segments=8, bevel=0.008, mat=xform((0.0, -0.24, 0.548), (90.0, 0.0, 0.0))), "gold")
    # Draped rounded shoulder shawl/mantle
    shawl_prof = [
        (0.285, 0.675),
        (0.30, 0.725),
        (0.24, 0.805),
        (0.14, 0.845),
    ]
    body.add(make_lathe(shawl_prof, segments=12, scale_xy=(1.10, 0.96), smooth=True, scallop_amp=0.05, scallop_freq=6, cap_bottom=False, cap_top=False), "amber_hood")
    parts.append(body)

    # Head: big cute rounded peach face + dark dot eyes + POINTED CURVED AMBER HOOD
    head = PartBuilder("head", pivot=(0.0, 0.0, 0.83))
    head.add(make_sphere(0.185, u_segments=10, v_segments=6, scale=(1.02, 0.96, 0.96), mat=xform((0.0, -0.05, 0.985))), "skin")
    _add_eyes(head, y_pos=-0.220, z_pos=0.985, x_sep=0.065, radius=0.026, style="eye_dark")
    # Pointed curved amber hood starting cleanly behind the gold brim (no face clipping)
    hood_pts = [
        (0.0, -0.082, 0.990),
        (0.0,  0.035, 0.985),
        (0.0,  0.155, 1.070),
        (0.0,  0.265, 1.205),
        (0.0,  0.370, 1.320),
        (0.0,  0.460, 1.290),
    ]
    hood_radii = [
        (0.216, 0.218),
        (0.238, 0.238),
        (0.212, 0.212),
        (0.145, 0.145),
        (0.068, 0.068),
        (0.018, 0.018),
    ]
    head.add(make_tapered_tube(hood_pts, hood_radii, segments=10, smooth=True), "amber_hood")
    # Short orange beard tucked under the mouth line
    beard_pts = [
        (0.0, -0.195, 0.910),
        (0.0, -0.200, 0.855),
        (0.0, -0.175, 0.785),
    ]
    beard_radii = [
        (0.110, 0.036),
        (0.095, 0.042),
        (0.032, 0.022),
    ]
    head.add(make_tapered_tube(beard_pts, beard_radii, segments=6, smooth=True), "ember_orange")
    # Hollow gold brim ring framing face opening (never occludes face!)
    brim_prof = [
        (0.185, -0.028),
        (0.228, -0.028),
        (0.232, 0.004),
        (0.224, 0.036),
        (0.185, 0.036),
        (0.185, -0.028),
    ]
    head.add(
        make_lathe(brim_prof, segments=12, smooth=True, cap_bottom=False, cap_top=False, mat=xform((0.0, -0.115, 0.99), (74.0, 0.0, 0.0))),
        "gold",
    )
    parts.append(head)

    # Left arm (+X) raised gently in spell-casting gesture with wide sleeve cuff
    armL = PartBuilder("armL", pivot=(0.23, 0.0, 0.72))
    _add_arm_limb(
        armL,
        side=1.0,
        shoulder=(0.23, 0.0, 0.72),
        elbow=(0.33, -0.06, 0.62),
        hand=(0.36, -0.18, 0.66),
        sleeve_style="robe_crimson",
        bracer_style="amber_hood",
        hand_style="skin",
        upper_r=0.075,
        bracer_r=0.088,
        hand_r=0.082,
        wide_cuff=True,
    )
    parts.append(armL)

    # Right arm (-X) holding tall wooden flame-orb staff
    armR = PartBuilder("armR", pivot=(-0.23, 0.0, 0.72))
    _add_arm_limb(
        armR,
        side=-1.0,
        shoulder=(-0.23, 0.0, 0.72),
        elbow=(-0.34, -0.08, 0.60),
        hand=(-0.39, -0.18, 0.62),
        sleeve_style="robe_crimson",
        bracer_style="amber_hood",
        hand_style="skin",
        upper_r=0.075,
        bracer_r=0.088,
        hand_r=0.082,
        wide_cuff=True,
    )
    parts.append(armR)

    # Tall gnarled wooden staff crowned with gold crescent cradle & LARGE ROUND FLAME ORB
    weapon = PartBuilder("weapon", pivot=(-0.39, -0.18, 0.62), parent="armR")
    st_pts = [
        (-0.40, -0.16, 0.14),
        (-0.39, -0.18, 0.56),
        (-0.41, -0.19, 0.96),
        (-0.40, -0.19, 1.18),
    ]
    weapon.add(make_tapered_tube(st_pts, [0.036, 0.038, 0.044, 0.056], segments=7), "wood")
    # Gold collar ring below orb
    weapon.add(make_cylinder(0.082, 0.068, 0.075, segments=8, bevel=0.012, mat=xform((-0.40, -0.19, 1.19))), "gold")
    # Curved cradle prongs cupping the orb
    for side in (-1.0, 1.0):
        prong_pts = [
            (-0.40 + side * 0.055, -0.19, 1.20),
            (-0.40 + side * 0.165, -0.19, 1.30),
            (-0.40 + side * 0.155, -0.19, 1.43),
        ]
        weapon.add(make_tapered_tube(prong_pts, [0.028, 0.024, 0.012], segments=6), "gold")
    # Big glowing ROUND flame orb (signature mage silhouette!)
    weapon.add(
        make_sphere(0.145, u_segments=10, v_segments=7, mat=xform((-0.40, -0.19, 1.355))),
        "flame_core",
    )
    # Two stylized translucent-feel flame licks curling slightly off orb crown
    weapon.add(
        make_flame_tongue(height=0.16, width=0.062, curve_x=-0.03, curve_y=0.02, segments=6, mat=xform((-0.40, -0.19, 1.44))),
        "flame_mid",
    )
    weapon.add(
        make_flame_tongue(height=0.13, width=0.046, curve_x=0.04, curve_y=-0.01, segments=5, mat=xform((-0.34, -0.18, 1.39), (0.0, 16.0, 0.0))),
        "flame_tip",
    )
    parts.append(weapon)

    cape = PartBuilder("cape", pivot=(0.0, 0.18, 0.78))
    _add_cape_ribbon(cape, top_y=0.18, top_z=0.77, top_w=0.34, bot_w=0.44, length=0.36, flare_y=0.11, main_style="ember_red_dark")
    parts.append(cape)

    # Hidden Tier 2 parts
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.50), parent="body", hidden=True)
    tier2_trim.add(make_lathe([(0.29, 0.70), (0.315, 0.70), (0.315, 0.745), (0.29, 0.745)], segments=12, scale_xy=(1.10, 0.96), cap_bottom=False, cap_top=False), "gold")
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.18, 0.78), parent="cape", hidden=True)
    _add_cape_ribbon(tier2_cape, top_y=0.20, top_z=0.78, top_w=0.42, bot_w=0.62, length=0.58, flare_y=0.18, main_style="amber_hood", with_trim_band=True)
    parts.append(tier2_cape)

    # Hidden Tier 3 parts: golden crown halo crest & laurel
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, 0.0, 0.83), parent="head", hidden=True)
    for ang in (-35.0, 0.0, 35.0):
        tier3_crest.add(
            make_crystal(height=0.18, radius=0.042, sides=4, mat=xform((math.sin(math.radians(ang)) * 0.15, -0.09, 1.15), (-12.0, ang, 0.0))),
            "gold",
        )
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.0, -0.22, 0.68), parent="body", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.0, -0.23, 0.56), radius=0.20, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Ember_E03_LOD0", parts, ao_dist=0.28, ao_rays=16)


# ---------------------------------------------------------------------------
# F01 — Ice Knight (ice wedge shield, tall sweeping blue plume, cool steel armour)
# ---------------------------------------------------------------------------

def build_f01_ice_knight() -> bpy.types.Object:
    parts: List[PartBuilder] = []

    base = PartBuilder("base", pivot=(0.0, 0.0, 0.0))
    _add_unit_base(base, frost_tint=True)
    parts.append(base)

    body = PartBuilder("body", pivot=(0.0, 0.0, 0.56))
    _add_boots_and_legs(body, hip_x=0.135, boot_y=-0.04, boot_style="frost_steel_dark", greave_style="frost_steel", trim_style="frost_blue", boot_scale=1.02)

    torso_prof = [
        (0.0, 0.43),
        (0.21, 0.44),
        (0.24, 0.56),
        (0.275, 0.72),
        (0.23, 0.85),
        (0.13, 0.89),
        (0.0, 0.89),
    ]
    body.add(make_lathe(torso_prof, segments=10, scale_xy=(1.08, 0.88), smooth=True), "frost_steel")
    # Chestplate with blue frost core emblem
    body.add(
        make_bevel_box((0.36, 0.11, 0.26), bevel=0.032, segments=1, taper_top=(0.98, 0.90), taper_bottom=(0.68, 0.95), mat=xform((0.0, -0.20, 0.69), (8.0, 0.0, 0.0))),
        "frost_steel",
    )
    body.add(
        make_bevel_box((0.10, 0.04, 0.13), bevel=0.012, segments=1, mat=xform((0.0, -0.265, 0.695), (6.0, 45.0, 0.0))),
        "ice_outer",
    )
    # Dark leather belt + silver buckle + cobalt tabard
    belt_prof = [(0.215, 0.47), (0.252, 0.47), (0.254, 0.54), (0.215, 0.54)]
    body.add(make_lathe(belt_prof, segments=10, scale_xy=(1.08, 0.90), smooth=True, sharp_angle_deg=55.0, cap_bottom=False, cap_top=False), "frost_steel_dark")
    body.add(make_bevel_box((0.11, 0.055, 0.095), bevel=0.015, segments=1, mat=xform((0.0, -0.235, 0.505))), "cream_trim")
    body.add(
        make_bevel_box((0.19, 0.055, 0.22), bevel=0.018, segments=1, taper_bottom=(0.82, 1.0), mat=xform((0.0, -0.195, 0.365), (-10.0, 0.0, 0.0))),
        "frost_blue",
    )
    # Layered rounded steel-and-blue pauldrons
    body.add(
        make_sphere(0.178, u_segments=8, v_segments=5, scale=(1.04, 0.96, 0.88), mat=xform((0.29, 0.0, 0.76), (0.0, 24.0, 0.0))),
        "frost_steel",
        mirror_x=True,
    )
    body.add(
        make_cylinder(0.180, 0.170, 0.048, segments=8, bevel=0.0, mat=xform((0.30, 0.0, 0.69), (0.0, 26.0, 0.0))),
        "frost_blue",
        mirror_x=True,
    )
    parts.append(body)

    # Head: smooth silver knight helmet + visor slit + TALL ARCHING COBALT-BLUE PLUME!
    head = PartBuilder("head", pivot=(0.0, 0.0, 0.89))
    head.add(make_cylinder(0.10, 0.095, 0.10, segments=7, mat=xform((0.0, 0.0, 0.90))), "frost_steel_dark")
    head.add(make_sphere(0.185, u_segments=8, v_segments=5, scale=(0.98, 0.98, 0.96), mat=xform((0.0, -0.01, 1.03))), "frost_steel_dark")
    _add_eyes(head, y_pos=-0.185, z_pos=1.025, x_sep=0.068, radius=0.025, style="ice_glow")
    helm_prof = [
        (0.21, -0.075),
        (0.232, 0.00),
        (0.220, 0.10),
        (0.172, 0.19),
        (0.08, 0.24),
        (0.0, 0.255),
    ]
    f_helm_xform = xform((0.0, 0.01, 1.05), (-8.0, 0.0, 0.0))
    head.add(make_lathe(helm_prof, segments=10, smooth=True, mat=f_helm_xform), "frost_steel")
    # Crisp visor brim bar
    brow_prof = [(0.215, 0.005), (0.242, 0.005), (0.242, 0.05), (0.215, 0.05)]
    head.add(make_lathe(brow_prof, segments=10, smooth=True, cap_bottom=False, cap_top=False, mat=f_helm_xform), "frost_steel_dark")
    # Small gold/steel plume holder socket on crown
    head.add(make_cylinder(0.055, 0.042, 0.085, segments=8, mat=xform((0.0, 0.02, 1.29))), "frost_blue_dark")
    # TALL ARCHING SWEEPING COBALT-BLUE PLUME (unmistakable 60px silhouette!)
    plume_pts = [
        (0.0, 0.02, 1.30),
        (0.0, 0.05, 1.44),
        (0.0, 0.16, 1.50),
        (0.0, 0.29, 1.42),
        (0.0, 0.35, 1.27),
        (0.0, 0.31, 1.14),
    ]
    plume_radii = [
        (0.048, 0.048),
        (0.095, 0.090),
        (0.118, 0.112),
        (0.105, 0.096),
        (0.068, 0.062),
        (0.022, 0.022),
    ]
    head.add(make_tapered_tube(plume_pts, plume_radii, segments=8, smooth=True), "frost_blue")
    parts.append(head)

    # Left arm (+X) holding FACETED CRYSTALLINE ICE WEDGE SHIELD!
    armL = PartBuilder("armL", pivot=(0.30, 0.0, 0.72))
    _add_arm_limb(
        armL,
        side=1.0,
        shoulder=(0.30, 0.0, 0.72),
        elbow=(0.39, -0.10, 0.56),
        hand=(0.35, -0.25, 0.52),
        sleeve_style="frost_steel_dark",
        bracer_style="frost_steel",
        hand_style="frost_steel_dark",
        upper_r=0.086,
        bracer_r=0.090,
        hand_r=0.098,
    )
    # Sharp downward-pointing faceted ICE WEDGE shield (distinct from E01 curved anvil!)
    sh_mat = xform((0.36, -0.33, 0.58), (6.0, 0.0, 20.0))
    wedge_outer = [
        (0.0, 0.33),
        (0.27, 0.20),
        (0.21, -0.05),
        (0.0, -0.38),
        (-0.21, -0.05),
        (-0.27, 0.20),
    ]
    wedge_mid = [(x * 0.76, y * 0.78) for x, y in wedge_outer]
    wedge_core = [(0.0, 0.145), (0.105, 0.02), (0.0, -0.145), (-0.105, 0.02)]
    armL.add(
        make_extruded_plate(wedge_outer, thickness=0.095, bevel=0.018, normal_axis="Y", smooth=False, split_sharp_deg=25.0, mat=sh_mat),
        "frost_steel",
    )
    armL.add(
        make_extruded_plate(wedge_mid, thickness=0.068, bevel=0.014, normal_axis="Y", smooth=False, split_sharp_deg=25.0, mat=sh_mat @ xform((0.0, -0.036, 0.0))),
        "ice_outer",
    )
    # Glowing inner diamond crystal core
    armL.add(
        make_extruded_plate(wedge_core, thickness=0.044, bevel=0.010, normal_axis="Y", smooth=False, split_sharp_deg=20.0, mat=sh_mat @ xform((0.0, -0.062, 0.01))),
        "ice_glow",
    )
    parts.append(armL)

    # Right arm (-X) holding compact ice short-sword angled low-forward
    armR = PartBuilder("armR", pivot=(-0.30, 0.0, 0.72))
    _add_arm_limb(
        armR,
        side=-1.0,
        shoulder=(-0.30, 0.0, 0.72),
        elbow=(-0.38, -0.08, 0.56),
        hand=(-0.36, -0.22, 0.52),
        sleeve_style="frost_steel_dark",
        bracer_style="frost_steel",
        hand_style="frost_steel_dark",
        upper_r=0.086,
        bracer_r=0.090,
        hand_r=0.098,
    )
    parts.append(armR)

    weapon = PartBuilder("weapon", pivot=(-0.36, -0.22, 0.52), parent="armR")
    sw_mat = xform((-0.36, -0.22, 0.52), (58.0, -10.0, -8.0))
    weapon.add(make_sphere(0.046, u_segments=6, v_segments=4, mat=sw_mat @ xform((0.0, 0.0, -0.10))), "gold")
    weapon.add(make_cylinder(0.030, 0.030, 0.16, segments=6, mat=sw_mat @ xform((0.0, 0.0, 0.0))), "frost_steel_dark")
    weapon.add(make_bevel_box((0.20, 0.065, 0.055), bevel=0.014, segments=1, mat=sw_mat @ xform((0.0, 0.0, 0.085))), "frost_steel")
    ice_blade = [(-0.055, 0.0), (0.055, 0.0), (0.072, 0.30), (0.0, 0.49), (-0.072, 0.30)]
    weapon.add(
        make_extruded_plate(ice_blade, thickness=0.046, bevel=0.014, normal_axis="Y", smooth=False, split_sharp_deg=25.0, mat=sw_mat @ xform((0.0, 0.0, 0.105))),
        "ice_blade",
    )
    parts.append(weapon)

    cape = PartBuilder("cape", pivot=(0.0, 0.20, 0.80))
    _add_cape_ribbon(cape, top_y=0.19, top_z=0.79, top_w=0.36, bot_w=0.46, length=0.36, flare_y=0.12, main_style="frost_blue_dark")
    parts.append(cape)

    # Hidden Tier 2 parts
    tier2_trim = PartBuilder("tier2_trim", pivot=(0.0, 0.0, 0.56), parent="body", hidden=True)
    tier2_trim.add(make_bevel_box((0.20, 0.22, 0.065), bevel=0.018, segments=1, mat=xform((0.32, 0.0, 0.84), (0.0, 24.0, 0.0))), "gold", mirror_x=True)
    parts.append(tier2_trim)

    tier2_cape = PartBuilder("tier2_cape", pivot=(0.0, 0.20, 0.80), parent="cape", hidden=True)
    _add_cape_ribbon(tier2_cape, top_y=0.21, top_z=0.80, top_w=0.46, bot_w=0.66, length=0.60, flare_y=0.19, main_style="frost_blue", with_trim_band=True)
    parts.append(tier2_cape)

    # Hidden Tier 3 parts: crown crest & golden shield laurel
    tier3_crest = PartBuilder("tier3_crest", pivot=(0.0, 0.0, 0.89), parent="head", hidden=True)
    for ang in (-32.0, 0.0, 32.0):
        tier3_crest.add(
            make_crystal(height=0.20, radius=0.044, sides=4, mat=xform((math.sin(math.radians(ang)) * 0.14, -0.07, 1.24), (-12.0, ang, 0.0))),
            "gold",
        )
    parts.append(tier3_crest)

    tier3_laurel = PartBuilder("tier3_laurel", pivot=(0.36, -0.33, 0.58), parent="armL", hidden=True)
    _add_laurel_arc(tier3_laurel, center=(0.36, -0.37, 0.56), radius=0.29, n_pairs=3)
    parts.append(tier3_laurel)

    return finalize_model("IMS_Frost_F01_LOD0", parts, ao_dist=0.28, ao_rays=16)


UNIT_BUILDERS = {
    "E01": ("IMS_Ember_E01_LOD0", build_e01_ember_guard),
    "E02": ("IMS_Ember_E02_LOD0", build_e02_flame_knight),
    "E03": ("IMS_Ember_E03_LOD0", build_e03_fire_mage),
    "F01": ("IMS_Frost_F01_LOD0", build_f01_ice_knight),
}
