"""Additional forts for T05 (same footprint and front line as GateFort).

Each fort fits between the flanking walls at x = ±3.65, grounds at z = 0.0,
places its door hinge pivots at (±0.76, -0.18, 0.0), faces -Y in Blender
(+Z in Unity), stays well under 6,000 triangles, and exposes separately
animatable child objects:

  - RuneCitadel      (`seal`, `gem_ember` [flame], `gem_grove` [leaf],
                      `gem_frost` [snowflake], `door_left`, `door_right`, `flag`)
  - TwinSpires       (`seal_l`, `seal_r`, `door_left`, `door_right`, `flag`, `flag_r`)
  - LivingFortress   (`core`, `door_left`, `door_right`, `flag`)
  - CrystalSanctuary (`crystal_0`, `crystal_1`, `crystal_2`,
                      `door_left`, `door_right`, `flag`, `flag_r`)
"""

from __future__ import annotations

import math
import random
from typing import List, Tuple

import bpy

from env import _add_banner_drape, _add_fort_door_leaf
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
    make_wedge_arch,
    xform,
)


def _add_flag_part(name: str, x: float, y: float, z_base: float, color_style: str = "banner_red") -> PartBuilder:
    pb = PartBuilder(name, pivot=(x, y, z_base))
    pb.add(make_cylinder(0.032, 0.026, 0.78, segments=6, mat=xform((x, y, z_base + 0.36))), "wood_dark")
    pb.add(make_sphere(0.050, u_segments=6, v_segments=4, mat=xform((x, y, z_base + 0.77))), "gold")
    rows = [
        [(x + 0.02, y, z_base + 0.70), (x + 0.24, y + 0.06, z_base + 0.67), (x + 0.48, y - 0.02, z_base + 0.64), (x + 0.68, y + 0.05, z_base + 0.60)],
        [(x + 0.02, y, z_base + 0.48), (x + 0.24, y + 0.07, z_base + 0.46), (x + 0.48, y - 0.01, z_base + 0.47), (x + 0.68, y + 0.06, z_base + 0.50)],
        [(x + 0.02, y, z_base + 0.26), (x + 0.24, y + 0.06, z_base + 0.28), (x + 0.48, y - 0.02, z_base + 0.33), (x + 0.68, y + 0.05, z_base + 0.40)],
    ]
    pb.add(make_bent_ribbon(rows, thickness=0.028), color_style)
    return pb


def _add_seal_disc(pb: PartBuilder, cx: float, cy: float, cz: float, radius: float = 0.48, glow_style: str = "rune_glow") -> None:
    """Round ornate bronze-and-slate seal disc facing -Y."""
    ring_prof = [
        (0.0, -0.06),
        (radius * 0.92, -0.06),
        (radius, -0.02),
        (radius, 0.06),
        (radius * 0.92, 0.10),
        (0.0, 0.10),
    ]
    pb.add(
        make_lathe(ring_prof, segments=14, smooth=True, sharp_angle_deg=45.0, mat=xform((cx, cy, cz), (90.0, 0.0, 0.0))),
        "gold",
    )
    pb.add(
        make_cylinder(radius * 0.76, radius * 0.76, 0.09, segments=14, bevel=0.012, mat=xform((cx, cy - 0.045, cz), (90.0, 0.0, 0.0))),
        "iron_dark",
    )
    # Glowing carved diamond rune center
    dr = radius * 0.54
    diamond = [(0.0, dr), (dr * 0.68, 0.0), (0.0, -dr), (-dr * 0.68, 0.0)]
    pb.add(
        make_extruded_plate(diamond, thickness=0.055, bevel=0.010, normal_axis="Y", mat=xform((cx, cy - 0.095, cz))),
        glow_style,
    )
    for ang in (0.0, 90.0, 180.0, 270.0):
        rad = math.radians(ang)
        pb.add(
            make_bevel_box(
                (radius * 0.16, 0.05, radius * 0.22),
                bevel=0.01,
                segments=1,
                mat=xform((cx + math.sin(rad) * radius * 0.85, cy - 0.075, cz + math.cos(rad) * radius * 0.85), (0.0, ang, 0.0)),
            ),
            "bronze",
        )


def _add_arch_voussoirs(pb: PartBuilder, y_pos: float, z_center: float, style_a: str = "stone_trim", style_b: str = "stone_ivory_alt") -> None:
    n_v = 7
    step = 180.0 / n_v
    for i in range(n_v):
        a0 = i * step + 1.5
        a1 = (i + 1) * step - 1.5
        outer = 1.16 if i == 3 else 1.08
        depth = 0.38 if i == 3 else 0.30
        pb.add(
            make_wedge_arch(0.76, outer, depth=depth, angle_start_deg=a0, angle_end_deg=a1, bevel=0.022, mat=xform((0.0, y_pos, z_center))),
            style_a if i % 2 == 0 else style_b,
        )


def _add_masonry(pb: PartBuilder, x0: float, x1: float, z0: float, z1: float, y: float, styles: Sequence[str], seed: int, keep: float = 0.24) -> None:
    """A few raised blocks in staggered courses, so a wall reads as built stone."""
    rng = random.Random(seed)
    row_h, row, z = 0.27, 0, z0 + 0.14
    while z < z1 - 0.08:
        x = x0 + (0.0 if row % 2 else 0.22)
        while x < x1 - 0.20:
            w = min(rng.uniform(0.34, 0.50), x1 - x)
            if rng.random() < keep and w > 0.2:
                pb.add(make_bevel_box((w - 0.04, 0.07, row_h - 0.05), bevel=0.018, segments=1, mat=xform((x + w / 2, y, z))), styles[rng.randrange(len(styles))])
            x += w
        z += row_h
        row += 1


def _add_round_tower(pb: PartBuilder, cx: float, cy: float, r: float, top: float, roof_h: float, stone: str, trim: str, roof: str) -> None:
    pb.add(
        make_lathe([(0.0, 0.0), (r * 1.30, 0.0), (r * 1.22, 0.35), (r, 0.62), (r * 0.96, top - 0.45), (r * 1.16, top - 0.22), (r * 1.18, top), (0.0, top)], segments=14, smooth=True, sharp_angle_deg=46.0, mat=xform((cx, cy, 0.0))),
        stone,
    )
    pb.add(make_lathe([(r * 0.97, top * 0.56), (r * 1.09, top * 0.56), (r * 1.09, top * 0.56 + 0.11), (r * 0.97, top * 0.56 + 0.11)], segments=14, cap_bottom=False, cap_top=False, mat=xform((cx, cy, 0.0))), trim)
    pb.add(
        make_lathe([(0.0, top - 0.02), (r * 1.46, top - 0.02), (r * 1.22, top + roof_h * 0.26), (r * 1.27, top + roof_h * 0.28), (r * 0.86, top + roof_h * 0.56), (r * 0.90, top + roof_h * 0.58), (r * 0.36, top + roof_h * 0.86), (0.0, top + roof_h)], segments=16, smooth=True, sharp_angle_deg=35.0, mat=xform((cx, cy, 0.0))),
        roof,
    )
    pb.add(make_sphere(r * 0.15, u_segments=8, v_segments=5, mat=xform((cx, cy, top + roof_h + r * 0.06))), "gold")
    pb.add(make_bevel_box((0.17, 0.12, 0.40), bevel=0.03, segments=1, mat=xform((cx, cy - r * 0.94, top * 0.76))), "rune_glow")


# ---------------------------------------------------------------------------
# 1. RuneCitadel — single broad keep, large round `seal`, 3 shaped affinity gems
# ---------------------------------------------------------------------------

def build_rune_citadel() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    body = PartBuilder("fort_body", pivot=(0.0, 0.0, 0.0))

    # Dusk-stone wings and a proud keep, with a round tower at each corner
    body.add(make_bevel_box((1.92, 1.10, 1.96), bevel=0.05, segments=1, taper_top=(0.96, 0.92), mat=xform((1.60, 0.10, 0.98))), "stone_dusk", mirror_x=True)
    body.add(make_bevel_box((2.60, 1.30, 1.90), bevel=0.06, segments=1, taper_top=(0.95, 0.92), mat=xform((0.0, 0.14, 2.80))), "stone_dusk")
    _add_round_tower(body, -2.30, -0.02, 0.60, 2.55, 1.25, "stone_ivory", "stone_trim", "roof_violet")
    _add_round_tower(body, 2.30, -0.02, 0.60, 2.55, 1.25, "stone_ivory", "stone_trim", "roof_violet")
    _add_round_tower(body, -1.30, 0.42, 0.40, 4.00, 1.05, "stone_ivory_alt", "stone_trim", "roof_violet")
    _add_round_tower(body, 1.30, 0.42, 0.40, 4.00, 1.05, "stone_ivory_alt", "stone_trim", "roof_violet")
    _add_masonry(body, -1.12, 1.12, 2.10, 3.60, -0.50, ("stone_ivory_alt", "stone_dusk", "stone_base"), 11)
    _add_masonry(body, 0.98, 1.78, 0.10, 1.80, -0.47, ("stone_ivory_alt", "stone_base"), 12)
    _add_masonry(body, -1.78, -0.98, 0.10, 1.80, -0.47, ("stone_ivory_alt", "stone_base"), 13)
    # Dark interior backing behind doors
    body.add(make_bevel_box((1.62, 0.16, 1.88), bevel=0.02, segments=1, mat=xform((0.0, 0.34, 0.94))), "wood_dark")
    # Threshold step & flanking plinths
    body.add(make_bevel_box((2.00, 0.58, 0.12), bevel=0.028, segments=1, mat=xform((0.0, -0.34, 0.05))), "stone_base")
    body.add(make_bevel_box((0.46, 0.46, 0.16), bevel=0.028, segments=1, mat=xform((1.16, -0.78, 0.08))), "stone_base", mirror_x=True)

    # Cornices, battlements and a tall violet keep roof with a gold ridge
    body.add(make_bevel_box((3.90, 1.20, 0.14), bevel=0.03, segments=1, mat=xform((0.0, 0.08, 2.02))), "stone_trim")
    body.add(make_bevel_box((2.78, 1.42, 0.16), bevel=0.03, segments=1, mat=xform((0.0, 0.12, 3.78))), "stone_trim")
    body.add(make_bevel_box((2.30, 1.16, 0.86), bevel=0.05, segments=1, taper_top=(0.40, 0.30), mat=xform((0.0, 0.16, 4.28))), "roof_violet")
    body.add(make_bevel_box((1.02, 0.20, 0.12), bevel=0.03, segments=1, mat=xform((0.0, 0.16, 4.74))), "gold")
    for mx in (-0.96, -0.48, 0.0, 0.48, 0.96):
        body.add(make_bevel_box((0.30, 0.26, 0.28), bevel=0.03, segments=1, mat=xform((mx, -0.46, 3.98))), "stone_ivory")

    # Recessed stone socket bezels framing the 3 affinity gems in front! (Zero overlap w/ seal)
    socket_specs = [(-1.36, -0.60, 1.54, 0.30), (0.0, -0.68, 3.52, 0.30), (1.36, -0.60, 1.54, 0.30)]
    for sx, sy, sz, sr in socket_specs:
        body.add(
            make_lathe([(0.0, -0.05), (sr, -0.05), (sr + 0.04, 0.04), (0.0, 0.04)], segments=8, mat=xform((sx, sy, sz), (90.0, 0.0, 0.0))),
            "bronze",
        )
        body.add(
            make_cylinder(sr * 0.82, sr * 0.82, 0.06, segments=8, mat=xform((sx, sy - 0.03, sz), (90.0, 0.0, 0.0))),
            "iron_dark",
        )

    # Central gatehouse arch & hanging banners
    _add_arch_voussoirs(body, -0.38, 0.92, "gold", "stone_trim")
    _add_banner_drape(body, 2.30, -0.74, 2.02)
    _add_banner_drape(body, -2.30, -0.74, 2.02)
    # Corner boulders/grass grounding base
    body.add(make_icosphere(0.24, subdivisions=1, scale=(1.2, 0.85, 0.56), mat=xform((2.58, -0.64, 0.13))), "stone_rock", mirror_x=True)
    parts.append(body)

    # Animatable LARGE round rune seal disc prominently centered on the broad keep face!
    seal = PartBuilder("seal", pivot=(0.0, -0.72, 2.64))
    _add_seal_disc(seal, 0.0, -0.72, 2.64, radius=0.52, glow_style="rune_glow")
    parts.append(seal)

    # Three DISTINCTLY SHAPED affinity gems: FLAME, LEAF, SNOWFLAKE!
    gem_ember = PartBuilder("gem_ember", pivot=(-1.36, -0.69, 1.54))
    gem_ember.add(
        make_flame_tongue(height=0.40, width=0.14, curve_x=0.04, curve_y=0.0, segments=6, mat=xform((-1.36, -0.70, 1.36), (0.0, 0.0, 0.0), (1.0, 0.45, 1.0))),
        "crystal_ember",
    )
    parts.append(gem_ember)

    gem_grove = PartBuilder("gem_grove", pivot=(0.0, -0.77, 3.52))
    gem_grove.add(
        make_leaf(length=0.34, width=0.20, thickness=0.052, arch=0.02, mat=xform((0.0, -0.77, 3.35))),
        "crystal_grove",
    )
    parts.append(gem_grove)

    gem_frost = PartBuilder("gem_frost", pivot=(1.36, -0.69, 1.54))
    for i in range(6):
        ang = i * 60.0
        gem_frost.add(
            make_bevel_box((0.068, 0.052, 0.36), bevel=0.010, segments=1, mat=xform((1.36, -0.70, 1.54), (0.0, ang, 0.0))),
            "crystal_frost",
        )
    gem_frost.add(make_icosphere(0.08, subdivisions=0, mat=xform((1.36, -0.72, 1.54))), "ice_glow")
    parts.append(gem_frost)

    door_left = PartBuilder("door_left", pivot=(0.76, -0.18, 0.0))
    _add_fort_door_leaf(door_left, +1.0)
    parts.append(door_left)

    door_right = PartBuilder("door_right", pivot=(-0.76, -0.18, 0.0))
    _add_fort_door_leaf(door_right, -1.0)
    parts.append(door_right)

    parts.append(_add_flag_part("flag", 0.0, 0.16, 4.80, "banner_red"))

    return finalize_model("IMS_Env_RuneCitadel", parts, ao_dist=0.65, ao_rays=16)


# ---------------------------------------------------------------------------
# 2. TwinSpires — two tall slender towers w/ arched bridge, `seal_l` & `seal_r`
# ---------------------------------------------------------------------------

def _add_slender_spire(pb: PartBuilder, cx: float) -> None:
    """Tall slender octagonal fantasy spire reaching z ~ 4.65."""
    drum_prof = [
        (0.0, 0.0),
        (0.86, 0.0),
        (0.76, 0.48),
        (0.62, 0.78),
        (0.58, 3.00),
        (0.70, 3.16),
        (0.74, 3.44),
        (0.64, 3.44),
        (0.0, 3.30),
    ]
    pb.add(make_lathe(drum_prof, segments=8, smooth=True, sharp_angle_deg=42.0, mat=xform((cx, 0.02, 0.0))), "stone_ivory")
    # Decorative mid trim belts
    for bz in (1.58, 2.76):
        pb.add(
            make_lathe([(0.59, bz), (0.66, bz), (0.66, bz + 0.12), (0.59, bz + 0.12)], segments=8, cap_bottom=False, cap_top=False, mat=xform((cx, 0.02, 0.0))),
            "stone_trim",
        )
    # 4 slender merlons around spire gallery
    for i in range(4):
        ang = math.radians(i * 90.0 + 45.0)
        pb.add(
            make_bevel_box((0.28, 0.20, 0.26), bevel=0.026, segments=1, mat=xform((cx + math.cos(ang) * 0.66, 0.02 + math.sin(ang) * 0.66, 3.54), (0.0, 0.0, i * 90.0 + 45.0 + 90.0))),
            "stone_ivory_alt",
        )
    # Steep slender pointed spire roof (blue slate w/ gold tip!)
    roof_prof = [
        (0.0, 3.40),
        (0.92, 3.40),
        (0.68, 3.88),
        (0.71, 3.90),
        (0.42, 4.44),
        (0.44, 4.46),
        (0.16, 4.86),
        (0.0, 5.06),
    ]
    pb.add(make_lathe(roof_prof, segments=8, smooth=True, sharp_angle_deg=32.0, mat=xform((cx, 0.02, 0.0))), "roof_slate")
    pb.add(make_sphere(0.095, u_segments=7, v_segments=4, mat=xform((cx, 0.02, 5.08))), "gold")
    # Tall gothic slit window on lower spire shaft
    pb.add(make_bevel_box((0.18, 0.14, 0.48), bevel=0.026, segments=1, mat=xform((cx, -0.56, 1.12))), "wood_dark")
    # Base boulders hugging outer spire flank
    side = 1.0 if cx > 0 else -1.0
    pb.add(make_icosphere(0.24, subdivisions=1, scale=(1.2, 0.85, 0.56), mat=xform((cx + side * 0.58, -0.52, 0.13))), "stone_rock")


def build_twin_spires() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    body = PartBuilder("fort_body", pivot=(0.0, 0.0, 0.0))

    # Two tall slender spires anchoring x = ±1.76
    _add_slender_spire(body, -1.76)
    _add_slender_spire(body, +1.76)

    # Low flanking wing stubs so footprint connects smoothly to outer walls (±2.8m)
    body.add(
        make_bevel_box((0.92, 0.78, 1.48), bevel=0.04, segments=1, taper_top=(0.94, 0.92), mat=xform((2.46, 0.02, 0.74))),
        "stone_ivory_alt",
        mirror_x=True,
    )
    body.add(make_bevel_box((0.98, 0.86, 0.14), bevel=0.025, segments=1, mat=xform((2.46, 0.02, 1.52))), "stone_trim", mirror_x=True)

    # Central lower gatehouse jambs + backing behind doors
    body.add(
        make_bevel_box((0.68, 0.92, 2.02), bevel=0.042, segments=1, mat=xform((1.08, 0.0, 1.01))),
        "stone_ivory",
        mirror_x=True,
    )
    body.add(make_bevel_box((1.62, 0.16, 1.88), bevel=0.02, segments=1, mat=xform((0.0, 0.34, 0.94))), "wood_dark")
    body.add(make_bevel_box((1.96, 0.56, 0.12), bevel=0.028, segments=1, mat=xform((0.0, -0.34, 0.05))), "stone_base")
    _add_arch_voussoirs(body, -0.38, 0.92, "stone_trim", "stone_ivory_alt")

    # HIGH ARCHED SKY-BRIDGE spanning cleanly between the two tall spires!
    body.add(make_bevel_box((2.88, 0.76, 0.34), bevel=0.036, segments=1, mat=xform((0.0, 0.02, 2.48))), "stone_ivory")
    body.add(make_bevel_box((2.92, 0.86, 0.12), bevel=0.024, segments=1, mat=xform((0.0, 0.02, 2.68))), "stone_trim")
    # Parapet railing battlements along top of sky-bridge
    for bx in (-0.88, -0.44, 0.0, 0.44, 0.88):
        body.add(make_bevel_box((0.26, 0.22, 0.28), bevel=0.026, segments=1, mat=xform((bx, -0.32, 2.86))), "stone_ivory_alt" if bx == 0.0 else "stone_ivory")
    # Underside curved arch ribs supporting the bridge
    for i in range(5):
        a0 = i * 36.0 + 2.0
        a1 = (i + 1) * 36.0 - 2.0
        body.add(
            make_wedge_arch(1.02, 1.32, depth=0.68, angle_start_deg=a0, angle_end_deg=a1, bevel=0.020, mat=xform((0.0, 0.02, 1.30))),
            "stone_trim" if i % 2 == 0 else "stone_ivory",
        )
    # Hanging banner centered on the sky-bridge
    _add_banner_drape(body, 0.0, -0.42, 2.60)
    parts.append(body)

    # Two separately animatable seals mounted high on LEFT & RIGHT spires!
    seal_l = PartBuilder("seal_l", pivot=(-1.76, -0.66, 2.24))
    _add_seal_disc(seal_l, -1.76, -0.66, 2.24, radius=0.44, glow_style="crystal_frost")
    parts.append(seal_l)

    seal_r = PartBuilder("seal_r", pivot=(1.76, -0.66, 2.24))
    _add_seal_disc(seal_r, 1.76, -0.66, 2.24, radius=0.44, glow_style="rune_glow")
    parts.append(seal_r)

    door_left = PartBuilder("door_left", pivot=(0.76, -0.18, 0.0))
    _add_fort_door_leaf(door_left, +1.0)
    parts.append(door_left)

    door_right = PartBuilder("door_right", pivot=(-0.76, -0.18, 0.0))
    _add_fort_door_leaf(door_right, -1.0)
    parts.append(door_right)

    parts.append(_add_flag_part("flag", -1.76, 0.02, 5.14, "frost_blue"))
    parts.append(_add_flag_part("flag_r", 1.76, 0.02, 5.14, "banner_red"))

    return finalize_model("IMS_Env_TwinSpires", parts, ao_dist=0.65, ao_rays=16)


# ---------------------------------------------------------------------------
# 3. LivingFortress — stone wall held by giant tree, glowing `core`, root arch
# ---------------------------------------------------------------------------

def build_living_fortress() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    body = PartBuilder("fort_body", pivot=(0.0, 0.0, 0.0))

    # Ancient mossy stone fortress flank walls embraced by roots
    body.add(
        make_bevel_box((1.92, 1.06, 2.02), bevel=0.052, segments=1, taper_top=(0.94, 0.90), mat=xform((1.72, 0.04, 1.01))),
        "stone_base",
        mirror_x=True,
    )
    body.add(make_bevel_box((5.28, 1.12, 0.16), bevel=0.028, segments=1, mat=xform((0.0, 0.02, 2.06))), "stone_trim")
    # Dark interior backing behind living wood doors
    body.add(make_bevel_box((1.62, 0.16, 1.88), bevel=0.02, segments=1, mat=xform((0.0, 0.34, 0.94))), "bark_dark")
    body.add(make_bevel_box((1.98, 0.56, 0.12), bevel=0.028, segments=1, mat=xform((0.0, -0.34, 0.05))), "stone_base")

    # Merlons softened with lush moss cushions
    for mx in (-2.24, -1.60, 1.60, 2.24):
        body.add(make_bevel_box((0.38, 0.30, 0.28), bevel=0.032, segments=1, mat=xform((mx, -0.36, 2.26))), "stone_ivory_alt")
        body.add(make_icosphere(0.20, subdivisions=1, scale=(1.2, 0.95, 0.48), mat=xform((mx, -0.36, 2.42))), "moss_green")

    # Upper gnarled trunk rising ABOVE the open doorway arch (keeps doors 100% clear)
    trunk_prof = [
        (0.0, 2.00),
        (0.86, 2.00),
        (1.06, 2.18),
        (1.06, 2.85),
        (0.84, 3.35),
        (0.0, 3.40),
    ]
    body.add(
        make_lathe(trunk_prof, segments=10, smooth=True, scallop_amp=0.10, scallop_freq=5, scale_xy=(1.25, 0.78), mat=xform((0.0, 0.32, 0.0))),
        "bark_brown",
    )
    # Solid rear trunk backing behind the doorway cavity so back/side views stay grounded
    rear_trunk_prof = [
        (0.0, 0.0),
        (1.20, 0.0),
        (1.06, 1.05),
        (0.98, 2.15),
        (0.0, 2.15),
    ]
    body.add(
        make_lathe(rear_trunk_prof, segments=8, smooth=True, scale_xy=(1.22, 0.36), mat=xform((0.0, 0.80, 0.0))),
        "bark_brown",
    )

    # Massive twisting wooden ROOTS forming a grand open ARCH framing door_left/door_right!
    for sx in (-1.0, 1.0):
        arch_pts = [
            (sx * 1.54, -0.44, 0.00),
            (sx * 1.24, -0.38, 0.62),
            (sx * 1.06, -0.34, 1.28),
            (sx * 0.74, -0.28, 1.80),
            (sx * 0.32, -0.24, 2.04),
            (0.00, -0.22 + sx * 0.005, 2.10),
        ]
        body.add(
            make_tapered_tube(arch_pts, [0.34, 0.28, 0.25, 0.24, 0.22, 0.21], segments=7, smooth=True),
            "bark_brown",
        )
        # Secondary outer root hugging and binding the stone wall
        wrap_pts = [
            (sx * 2.58, -0.66, 0.02),
            (sx * 2.26, -0.58, 0.68),
            (sx * 1.88, -0.54, 1.44),
            (sx * 1.22, -0.38, 2.18),
            (sx * 0.62, 0.10, 2.48),
        ]
        body.add(
            make_tapered_tube(wrap_pts, [0.18, 0.15, 0.13, 0.12, 0.16], segments=6, smooth=True),
            "bark_dark",
        )
        # Thick upper cradle branch supporting canopy crowns
        br_pts = [(sx * 0.72, 0.24, 2.86), (sx * 1.48, 0.14, 3.24), (sx * 2.02, -0.02, 3.44)]
        body.add(make_tapered_tube(br_pts, [0.24, 0.18, 0.11], segments=6, smooth=True), "bark_brown")

    # Recessed dark heart hollow framed by curved bark collar (front of trunk is y ~ -0.52)
    body.add(
        make_lathe([(0.0, -0.06), (0.60, -0.06), (0.64, 0.08), (0.0, 0.08)], segments=10, mat=xform((0.0, -0.56, 2.56), (90.0, 0.0, 0.0))),
        "bark_dark",
    )

    # Lush towering ancient leafy CANOPY crowning the entire Living Fortress!
    canopy_puffs = [
        ((0.0, 0.18, 3.74), 0.96, (1.42, 0.96, 0.78), "leaf_bright"),
        ((-1.26, 0.12, 3.46), 0.76, (1.28, 0.94, 0.76), "leaf_mid"),
        ((1.26, 0.12, 3.46), 0.76, (1.28, 0.94, 0.76), "leaf_mid"),
        ((-2.04, 0.06, 3.30), 0.56, (1.15, 0.90, 0.72), "leaf_dark"),
        ((2.04, 0.06, 3.30), 0.56, (1.15, 0.90, 0.72), "leaf_dark"),
        ((0.0, -0.22, 3.44), 0.64, (1.35, 0.78, 0.64), "moss_green"),
    ]
    for pos, r, sc, st in canopy_puffs:
        body.add(make_icosphere(r, subdivisions=1, scale=sc, mat=xform(pos)), st)

    # Subtle glowing blossoms scattered across canopy front
    for fx, fy, fz in ((-1.10, -0.46, 3.44), (0.86, -0.48, 3.58), (-0.28, -0.58, 3.82), (1.46, -0.42, 3.32)):
        body.add(make_icosphere(0.11, subdivisions=0, mat=xform((fx, fy, fz))), "petal_cream")

    # Hanging green leaf-themed wall banners
    body.add(make_leaf(length=0.68, width=0.34, thickness=0.045, mat=xform((-1.88, -0.52, 1.38), (180.0, 0.0, 0.0))), "leaf_bright")
    body.add(make_leaf(length=0.68, width=0.34, thickness=0.045, mat=xform((1.88, -0.52, 1.38), (180.0, 0.0, 0.0))), "leaf_bright")
    parts.append(body)

    # Separately animatable glowing HEART CORE nestled prominently in the giant trunk!
    core = PartBuilder("core", pivot=(0.0, -0.64, 2.56))
    heart_outline = [
        (0.0, -0.34),
        (0.26, -0.10),
        (0.32, 0.14),
        (0.18, 0.30),
        (0.0, 0.18),
        (-0.18, 0.30),
        (-0.32, 0.14),
        (-0.26, -0.10),
    ]
    core.add(
        make_extruded_plate(heart_outline, thickness=0.14, bevel=0.032, normal_axis="Y", mat=xform((0.0, -0.65, 2.56))),
        "core_glow",
    )
    core.add(
        make_icosphere(0.18, subdivisions=1, scale=(1.0, 0.72, 1.0), mat=xform((0.0, -0.70, 2.56))),
        "grove_glow",
    )
    parts.append(core)

    door_left = PartBuilder("door_left", pivot=(0.76, -0.18, 0.0))
    _add_fort_door_leaf(door_left, +1.0)
    parts.append(door_left)

    door_right = PartBuilder("door_right", pivot=(-0.76, -0.18, 0.0))
    _add_fort_door_leaf(door_right, -1.0)
    parts.append(door_right)

    parts.append(_add_flag_part("flag", -2.24, -0.36, 2.16, "leaf_bright"))

    return finalize_model("IMS_Env_LivingFortress", parts, ao_dist=0.65, ao_rays=16)


# ---------------------------------------------------------------------------
# 4. CrystalSanctuary — open stone temple w/ 3 big crystals in a row
# ---------------------------------------------------------------------------

def _add_temple_column(pb: PartBuilder, cx: float, cy: float, height: float = 2.60) -> None:
    """Classical carved ivory sanctuary column with square plinth & capital."""
    pb.add(make_bevel_box((0.56, 0.56, 0.24), bevel=0.030, segments=1, mat=xform((cx, cy, 0.12))), "stone_base")
    pb.add(make_cylinder(0.22, 0.19, height - 0.48, segments=8, mat=xform((cx, cy, 0.24 + (height - 0.48) * 0.5))), "stone_trim")
    pb.add(make_bevel_box((0.56, 0.56, 0.24), bevel=0.032, segments=1, taper_bottom=(0.82, 0.82), mat=xform((cx, cy, height - 0.12))), "stone_ivory")


def _add_sanctuary_crystal_part(name: str, cx: float, cy: float, cz: float, main_h: float, main_r: float, style: str, accent_style: str) -> PartBuilder:
    pb = PartBuilder(name, pivot=(cx, cy, cz))
    # Main towering faceted crystal prism
    pb.add(make_crystal(height=main_h, radius=main_r, sides=6, tip_ratio=0.34, mat=xform((cx, cy, cz))), style)
    # Two smaller orbiting side crystal shards hugging its base
    pb.add(
        make_crystal(height=main_h * 0.48, radius=main_r * 0.46, sides=5, mat=xform((cx + main_r * 0.72, cy - 0.08, cz + 0.04), (10.0, 22.0, 0.0))),
        accent_style,
    )
    pb.add(
        make_crystal(height=main_h * 0.40, radius=main_r * 0.40, sides=5, mat=xform((cx - main_r * 0.68, cy + 0.06, cz + 0.04), (-8.0, -24.0, 0.0))),
        accent_style,
    )
    return pb


def build_crystal_sanctuary() -> bpy.types.Object:
    parts: List[PartBuilder] = []
    body = PartBuilder("fort_body", pivot=(0.0, 0.0, 0.0))

    # Wide stepped open marble/ivory sanctuary dais (same footprint as GateFort!)
    body.add(make_bevel_box((5.68, 1.82, 0.24), bevel=0.038, segments=1, mat=xform((0.0, 0.06, 0.12))), "stone_base")
    body.add(make_bevel_box((4.96, 1.48, 0.24), bevel=0.036, segments=1, mat=xform((0.0, 0.12, 0.34))), "stone_ivory_alt")
    # Threshold entry step front
    body.add(make_bevel_box((2.04, 0.54, 0.12), bevel=0.024, segments=1, mat=xform((0.0, -0.44, 0.06))), "stone_trim")

    # Four graceful open temple columns flanking the wide archway & sides (open sky view!)
    for cx in (-2.34, -1.16, 1.16, 2.34):
        _add_temple_column(body, cx, -0.22, height=2.66)

    # Low sculpted rear colonnade wall (keeps upper temple airy & open behind crystals!)
    body.add(make_bevel_box((5.18, 0.48, 1.24), bevel=0.042, segments=1, mat=xform((0.0, 0.66, 0.94))), "stone_ivory")
    body.add(make_bevel_box((5.32, 0.58, 0.14), bevel=0.026, segments=1, mat=xform((0.0, 0.66, 1.60))), "stone_trim")
    # Open flanking lintel beams connecting outer columns to inner columns (center stays OPEN to sky!)
    body.add(
        make_bevel_box((1.72, 0.62, 0.32), bevel=0.032, segments=1, mat=xform((1.76, -0.22, 2.82))),
        "stone_trim",
        mirror_x=True,
    )
    # Curved low sanctuary arch framing door opening
    _add_arch_voussoirs(body, -0.28, 0.92, "stone_trim", "frost_steel")

    # Three carved crystal pedestals arranged in a clean heroic row across the open terrace!
    ped_specs = [
        (-1.62, 0.24, 1.72, 0.40),
        (0.0, 0.24, 1.98, 0.48),
        (1.62, 0.24, 1.72, 0.40),
    ]
    for px, py, top_z, pr in ped_specs:
        body.add(
            make_lathe(
                [(0.0, 0.40), (pr * 1.16, 0.40), (pr * 0.96, 0.72), (pr * 0.88, top_z - 0.16), (pr * 1.10, top_z), (0.0, top_z)],
                segments=8,
                smooth=True,
                sharp_angle_deg=45.0,
                mat=xform((px, py, 0.0)),
            ),
            "stone_slate",
        )
        body.add(
            make_cylinder(pr * 0.96, pr * 0.96, 0.08, segments=8, mat=xform((px, py, top_z + 0.02))),
            "gold",
        )

    # Tiny decorative rocks & glowing frost shards at outer corners
    body.add(make_icosphere(0.22, subdivisions=1, scale=(1.2, 0.85, 0.54), mat=xform((2.64, -0.56, 0.12))), "stone_rock", mirror_x=True)
    parts.append(body)

    # Three BIG separately animatable crystals standing proudly in a row!
    parts.append(_add_sanctuary_crystal_part("crystal_0", -1.62, 0.24, 1.78, main_h=1.82, main_r=0.36, style="crystal_ember", accent_style="coral"))
    parts.append(_add_sanctuary_crystal_part("crystal_1", 0.0, 0.24, 2.04, main_h=2.24, main_r=0.44, style="crystal_grove", accent_style="leaf_bright"))
    parts.append(_add_sanctuary_crystal_part("crystal_2", 1.62, 0.24, 1.78, main_h=1.82, main_r=0.36, style="crystal_frost", accent_style="ice_outer"))

    door_left = PartBuilder("door_left", pivot=(0.76, -0.18, 0.0))
    _add_fort_door_leaf(door_left, +1.0)
    parts.append(door_left)

    door_right = PartBuilder("door_right", pivot=(-0.76, -0.18, 0.0))
    _add_fort_door_leaf(door_right, -1.0)
    parts.append(door_right)

    parts.append(_add_flag_part("flag", -2.34, -0.22, 2.98, "frost_blue"))
    parts.append(_add_flag_part("flag_r", 2.34, -0.22, 2.98, "frost_blue"))

    return finalize_model("IMS_Env_CrystalSanctuary", parts, ao_dist=0.65, ao_rays=16)


FORT_BUILDERS = {
    "RuneCitadel": ("IMS_Env_RuneCitadel", build_rune_citadel),
    "TwinSpires": ("IMS_Env_TwinSpires", build_twin_spires),
    "LivingFortress": ("IMS_Env_LivingFortress", build_living_fortress),
    "CrystalSanctuary": ("IMS_Env_CrystalSanctuary", build_crystal_sanctuary),
}
