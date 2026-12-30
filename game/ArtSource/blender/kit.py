"""Shared low-poly hand-painted miniature modeling kit for Blender 4.x / 5.x (5.3).

All geometry is built via bmesh (no context-fragile bpy.ops), shaded smooth with
crisp edges achieved through real bevels and explicit edge splits (no use_auto_smooth),
and coloured exclusively through vertex colour attributes (`mesh.color_attributes`)
using a painterly shader pass:
  - rich base colour per material style
  - normal-driven sunlit top / warm-or-cool shadow bottom gradient
  - whole-asset height gradient
  - deterministic BVHTree ambient occlusion baked into crevices
  - convex bevel edge dry-brush highlights & concave crease darkening
  - subtle smooth trigonometric variation (never flat, never speckle noise)
"""

from __future__ import annotations

import math
from dataclasses import dataclass
from typing import Iterable, List, Optional, Sequence, Tuple

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector
from mathutils.bvhtree import BVHTree


# ---------------------------------------------------------------------------
# Colour utilities & palette (sampled from approved Concept A boards)
# ---------------------------------------------------------------------------

RGB = Tuple[float, float, float]


def hex_to_srgb(h: str) -> RGB:
    h = h.lstrip("#")
    return (int(h[0:2], 16) / 255.0, int(h[2:4], 16) / 255.0, int(h[4:6], 16) / 255.0)


def srgb_to_linear_channel(c: float) -> float:
    c = max(0.0, min(1.0, c))
    if c <= 0.04045:
        return c / 12.92
    return ((c + 0.055) / 1.055) ** 2.4


def srgb_to_linear(rgb: RGB) -> RGB:
    return (
        srgb_to_linear_channel(rgb[0]),
        srgb_to_linear_channel(rgb[1]),
        srgb_to_linear_channel(rgb[2]),
    )


def clamp01(x: float) -> float:
    return 0.0 if x < 0.0 else (1.0 if x > 1.0 else x)


def lerp(a: float, b: float, t: float) -> float:
    return a + (b - a) * t


def lerp_rgb(a: RGB, b: RGB, t: float) -> RGB:
    t = clamp01(t)
    return (
        a[0] + (b[0] - a[0]) * t,
        a[1] + (b[1] - a[1]) * t,
        a[2] + (b[2] - a[2]) * t,
    )


def scale_rgb(c: RGB, s: float) -> RGB:
    return (clamp01(c[0] * s), clamp01(c[1] * s), clamp01(c[2] * s))


def mix_tint(base: RGB, tint: RGB, amt: float) -> RGB:
    return lerp_rgb(base, tint, amt)


@dataclass(frozen=True)
class PaintStyle:
    """Hand-painted colour ramp parameters (all colours in sRGB [0..1])."""

    base: RGB
    top_tint: RGB
    bottom_tint: RGB
    edge_tint: RGB
    crease_tint: RGB
    top_strength: float = 0.28
    bottom_strength: float = 0.30
    edge_strength: float = 0.28
    crease_strength: float = 0.44
    height_strength: float = 0.14
    variation: float = 0.032
    ao_strength: float = 0.55
    emissive: bool = False


def make_style(
    base: RGB,
    *,
    warm_shadow: bool = True,
    top_shift: float = 0.28,
    edge_shift: float = 0.34,
    bottom_dark: float = 0.58,
    crease_dark: float = 0.36,
    ao_strength: float = 0.55,
    height_strength: float = 0.14,
    variation: float = 0.030,
    emissive: bool = False,
) -> PaintStyle:
    if emissive:
        top = lerp_rgb(base, (1.0, 0.98, 0.86), 0.32)
        bot = lerp_rgb(base, (0.95, 0.36, 0.12), 0.22)
        edge = lerp_rgb(base, (1.0, 0.99, 0.90), 0.42)
        crease = lerp_rgb(base, (0.72, 0.20, 0.12), 0.20)
        return PaintStyle(
            base=base,
            top_tint=top,
            bottom_tint=bot,
            edge_tint=edge,
            crease_tint=crease,
            top_strength=0.22,
            bottom_strength=0.18,
            edge_strength=0.24,
            crease_strength=0.12,
            height_strength=0.12,
            variation=0.020,
            ao_strength=0.08,
            emissive=True,
        )
    sun_ivory = (1.00, 0.95, 0.83)
    if warm_shadow:
        shadow_hue = (base[0] * bottom_dark * 1.06, base[1] * bottom_dark * 0.86, base[2] * bottom_dark * 0.78)
        crease_hue = (base[0] * crease_dark * 1.08, base[1] * crease_dark * 0.76, base[2] * crease_dark * 0.68)
    else:
        shadow_hue = (base[0] * bottom_dark * 0.84, base[1] * bottom_dark * 0.92, min(1.0, base[2] * bottom_dark * 1.12))
        crease_hue = (base[0] * crease_dark * 0.72, base[1] * crease_dark * 0.84, min(1.0, base[2] * crease_dark * 1.14))
    top = lerp_rgb(base, sun_ivory, top_shift)
    edge = lerp_rgb(base, sun_ivory, edge_shift)
    return PaintStyle(
        base=base,
        top_tint=top,
        bottom_tint=tuple(clamp01(x) for x in shadow_hue),
        edge_tint=edge,
        crease_tint=tuple(clamp01(x) for x in crease_hue),
        ao_strength=ao_strength,
        height_strength=height_strength,
        variation=variation,
        emissive=False,
    )


PALETTE = {
    # Ember faction
    "ember_red": make_style((0.77, 0.22, 0.16), warm_shadow=True),
    "ember_red_bright": make_style((0.89, 0.30, 0.17), warm_shadow=True, top_shift=0.32, edge_shift=0.40),
    "ember_red_dark": make_style((0.49, 0.13, 0.11), warm_shadow=True),
    "ember_orange": make_style((0.93, 0.52, 0.17), warm_shadow=True, top_shift=0.34),
    "amber_hood": make_style((0.85, 0.42, 0.14), warm_shadow=True, top_shift=0.34, edge_shift=0.42),
    "robe_crimson": make_style((0.72, 0.20, 0.16), warm_shadow=True, top_shift=0.26),
    "gold": make_style((0.89, 0.68, 0.23), warm_shadow=True, top_shift=0.42, edge_shift=0.52, bottom_dark=0.56, crease_dark=0.34),
    "bronze": make_style((0.63, 0.44, 0.22), warm_shadow=True, top_shift=0.32, edge_shift=0.40),
    "iron_dark": make_style((0.30, 0.27, 0.26), warm_shadow=False, top_shift=0.28, edge_shift=0.38, bottom_dark=0.52, crease_dark=0.30),
    "steel_warm": make_style((0.66, 0.63, 0.59), warm_shadow=False, top_shift=0.38, edge_shift=0.48),
    "leather": make_style((0.46, 0.28, 0.16), warm_shadow=True),
    "leather_dark": make_style((0.30, 0.18, 0.11), warm_shadow=True),
    "wood": make_style((0.55, 0.34, 0.19), warm_shadow=True, variation=0.042),
    "wood_dark": make_style((0.35, 0.21, 0.12), warm_shadow=True),
    "skin": make_style((0.94, 0.74, 0.57), warm_shadow=True, top_shift=0.22, edge_shift=0.14, bottom_dark=0.72, crease_dark=0.56, ao_strength=0.32, variation=0.016),
    "eye_dark": make_style((0.12, 0.08, 0.07), warm_shadow=True, top_shift=0.08, edge_shift=0.04, ao_strength=0.0, variation=0.0),
    "cream_trim": make_style((0.92, 0.86, 0.72), warm_shadow=True, top_shift=0.26, edge_shift=0.30),
    # Emissives
    "flame_core": make_style((1.00, 0.92, 0.44), emissive=True),
    "flame_mid": make_style((0.98, 0.54, 0.12), emissive=True),
    "flame_tip": make_style((0.92, 0.25, 0.13), emissive=True),
    "eye_glow": make_style((1.00, 0.82, 0.32), emissive=True),
    "rune_glow": make_style((1.00, 0.77, 0.24), emissive=True),
    "ice_glow": make_style((0.76, 0.95, 1.00), emissive=True),
    # Frost faction
    "frost_steel": make_style((0.63, 0.69, 0.77), warm_shadow=False, top_shift=0.38, edge_shift=0.48),
    "frost_steel_dark": make_style((0.32, 0.39, 0.50), warm_shadow=False, top_shift=0.26, edge_shift=0.36),
    "frost_blue": make_style((0.20, 0.47, 0.86), warm_shadow=False, top_shift=0.34, edge_shift=0.42),
    "frost_blue_dark": make_style((0.14, 0.31, 0.62), warm_shadow=False),
    "ice_outer": make_style((0.32, 0.70, 0.96), warm_shadow=False, top_shift=0.44, edge_shift=0.56, bottom_dark=0.58, crease_dark=0.36),
    "ice_blade": make_style((0.62, 0.86, 0.98), warm_shadow=False, top_shift=0.46, edge_shift=0.58),
    # Environment
    "stone_ivory": make_style((0.83, 0.76, 0.63), warm_shadow=True, top_shift=0.26, edge_shift=0.36, bottom_dark=0.60, crease_dark=0.38, variation=0.042),
    "stone_ivory_alt": make_style((0.76, 0.69, 0.57), warm_shadow=True, top_shift=0.24, edge_shift=0.34, bottom_dark=0.58, crease_dark=0.36, variation=0.040),
    "stone_trim": make_style((0.88, 0.82, 0.70), warm_shadow=True, top_shift=0.30, edge_shift=0.38, variation=0.032),
    "stone_tile_a": make_style((0.79, 0.72, 0.60), warm_shadow=True, top_shift=0.22, edge_shift=0.34, variation=0.030),
    "stone_tile_b": make_style((0.86, 0.80, 0.68), warm_shadow=True, top_shift=0.24, edge_shift=0.36, variation=0.030),
    "stone_base": make_style((0.74, 0.67, 0.56), warm_shadow=True, top_shift=0.22, edge_shift=0.34, variation=0.036),
    "stone_rock": make_style((0.44, 0.44, 0.40), warm_shadow=False, top_shift=0.26, edge_shift=0.36, variation=0.045),
    "earth_walnut": make_style((0.46, 0.34, 0.22), warm_shadow=True, variation=0.038),
    "path_sand": make_style((0.81, 0.72, 0.54), warm_shadow=True, top_shift=0.22, edge_shift=0.26, variation=0.032),
    "grass_sage": make_style((0.51, 0.65, 0.31), warm_shadow=True, top_shift=0.32, edge_shift=0.30, bottom_dark=0.56, crease_dark=0.38, variation=0.044),
    "grass_deep": make_style((0.29, 0.44, 0.22), warm_shadow=False, top_shift=0.30, edge_shift=0.26, bottom_dark=0.52, crease_dark=0.34, variation=0.040),
    "pine_top": make_style((0.39, 0.56, 0.29), warm_shadow=False, top_shift=0.34, edge_shift=0.36, bottom_dark=0.50, crease_dark=0.32, variation=0.044),
    "roof_terracotta": make_style((0.79, 0.31, 0.21), warm_shadow=True, top_shift=0.30, edge_shift=0.38, bottom_dark=0.56, crease_dark=0.34, variation=0.038),
    "banner_red": make_style((0.76, 0.21, 0.16), warm_shadow=True, top_shift=0.26, edge_shift=0.32, variation=0.028),
    "flower_cream": make_style((0.96, 0.91, 0.70), warm_shadow=True, top_shift=0.22, edge_shift=0.20, ao_strength=0.18),
    "coal_dark": make_style((0.25, 0.16, 0.13), warm_shadow=True, variation=0.03),
    # Ember coral accent (E02 Flame Knight & E04 Phoenix)
    "coral": make_style((0.92, 0.39, 0.29), warm_shadow=True, top_shift=0.34, edge_shift=0.42),
    "coral_dark": make_style((0.68, 0.23, 0.18), warm_shadow=True, top_shift=0.26, edge_shift=0.34),
    "feather_gold": make_style((0.96, 0.78, 0.26), warm_shadow=True, top_shift=0.40, edge_shift=0.48),
    # Figure stands
    "base_slate": make_style((0.47, 0.45, 0.45), warm_shadow=False, top_shift=0.24, edge_shift=0.40, variation=0.030),
    "base_sand": make_style((0.72, 0.66, 0.57), warm_shadow=True, top_shift=0.22, edge_shift=0.30, variation=0.026),
    "base_pale": make_style((0.78, 0.76, 0.69), warm_shadow=True, top_shift=0.22, edge_shift=0.30, variation=0.026),
    "base_snow": make_style((0.80, 0.86, 0.91), warm_shadow=False, top_shift=0.24, edge_shift=0.30, variation=0.022),
    "archer_teal": make_style((0.13, 0.42, 0.40), warm_shadow=False, top_shift=0.32, edge_shift=0.42, variation=0.034),
    "roof_violet": make_style((0.38, 0.29, 0.55), warm_shadow=False, top_shift=0.34, edge_shift=0.44, variation=0.036),
    "stone_dusk": make_style((0.56, 0.52, 0.57), warm_shadow=False, top_shift=0.28, edge_shift=0.38, variation=0.040),
    # Grove faction
    "bark_brown": make_style((0.47, 0.31, 0.19), warm_shadow=True, top_shift=0.24, edge_shift=0.34, variation=0.048),
    "bark_dark": make_style((0.30, 0.19, 0.12), warm_shadow=True, top_shift=0.20, edge_shift=0.28, variation=0.040),
    "leaf_bright": make_style((0.48, 0.74, 0.26), warm_shadow=True, top_shift=0.34, edge_shift=0.40, variation=0.040),
    "leaf_mid": make_style((0.32, 0.58, 0.24), warm_shadow=False, top_shift=0.30, edge_shift=0.36, variation=0.042),
    "leaf_dark": make_style((0.20, 0.40, 0.19), warm_shadow=False, top_shift=0.26, edge_shift=0.30, variation=0.038),
    "moss_green": make_style((0.44, 0.64, 0.25), warm_shadow=True, top_shift=0.30, edge_shift=0.34, variation=0.048),
    "petal_pink": make_style((0.96, 0.68, 0.76), warm_shadow=True, top_shift=0.32, edge_shift=0.38, variation=0.020),
    "petal_cream": make_style((0.98, 0.94, 0.80), warm_shadow=True, top_shift=0.24, edge_shift=0.28, variation=0.018),
    "grove_glow": make_style((0.56, 0.96, 0.44), emissive=True),
    "core_glow": make_style((0.92, 0.98, 0.46), emissive=True),
    # Frost expanded (Witch, Snow Golem, Winter Spirit)
    "snow_white": make_style((0.94, 0.97, 1.00), warm_shadow=False, top_shift=0.22, edge_shift=0.28, bottom_dark=0.72, crease_dark=0.52, variation=0.022),
    "witch_robe": make_style((0.18, 0.36, 0.72), warm_shadow=False, top_shift=0.30, edge_shift=0.38, variation=0.030),
    "witch_fur": make_style((0.93, 0.94, 0.97), warm_shadow=False, top_shift=0.22, edge_shift=0.28, bottom_dark=0.72, crease_dark=0.52, variation=0.024),
    "spirit_mist": make_style((0.76, 0.90, 0.99), warm_shadow=False, top_shift=0.32, edge_shift=0.40, bottom_dark=0.68, crease_dark=0.48, ao_strength=0.28, variation=0.022),
    "frost_teal": make_style((0.22, 0.66, 0.84), warm_shadow=False, top_shift=0.36, edge_shift=0.44),
    "crystal_ember": make_style((1.00, 0.48, 0.22), emissive=True),
    "crystal_grove": make_style((0.36, 0.92, 0.48), emissive=True),
    "crystal_frost": make_style((0.46, 0.86, 1.00), emissive=True),
    "stone_slate": make_style((0.50, 0.54, 0.60), warm_shadow=False, top_shift=0.26, edge_shift=0.36, variation=0.038),
    "roof_slate": make_style((0.24, 0.42, 0.66), warm_shadow=False, top_shift=0.32, edge_shift=0.40, variation=0.036),
}

STYLE_NAMES: List[str] = list(PALETTE.keys())
STYLE_INDEX = {name: idx for idx, name in enumerate(STYLE_NAMES)}


# ---------------------------------------------------------------------------
# Deterministic Fibonacci hemisphere for AO baking (zero noise)
# ---------------------------------------------------------------------------

def _make_hemi_dirs(count: int = 16) -> List[Vector]:
    dirs: List[Vector] = []
    golden = math.pi * (3.0 - math.sqrt(5.0))
    for i in range(count):
        # Cosine-weighted hemisphere around +Z
        z = (i + 0.5) / count
        r = math.sqrt(max(0.0, 1.0 - z * z))
        theta = golden * i
        dirs.append(Vector((math.cos(theta) * r, math.sin(theta) * r, z)))
    return dirs


HEMI_DIRS_16 = _make_hemi_dirs(16)
HEMI_DIRS_10 = _make_hemi_dirs(10)


def _normal_basis(n: Vector) -> Tuple[Vector, Vector, Vector]:
    n = n.normalized() if n.length_squared > 1e-10 else Vector((0.0, 0.0, 1.0))
    ref = Vector((0.0, 0.0, 1.0)) if abs(n.z) < 0.92 else Vector((1.0, 0.0, 0.0))
    t = ref.cross(n).normalized()
    b = n.cross(t).normalized()
    return t, b, n


# ---------------------------------------------------------------------------
# Transform helpers
# ---------------------------------------------------------------------------

def xform(
    loc: Sequence[float] = (0.0, 0.0, 0.0),
    rot_deg: Sequence[float] = (0.0, 0.0, 0.0),
    scale: Sequence[float] = (1.0, 1.0, 1.0),
) -> Matrix:
    mat_t = Matrix.Translation(Vector(loc))
    mat_r = Euler((math.radians(rot_deg[0]), math.radians(rot_deg[1]), math.radians(rot_deg[2])), "XYZ").to_matrix().to_4x4()
    mat_s = Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0))
    return mat_t @ mat_r @ mat_s


# ---------------------------------------------------------------------------
# Geometry primitive builders (return fresh standalone BMesh)
# ---------------------------------------------------------------------------

def make_bevel_box(
    size: Sequence[float],
    bevel: float = 0.02,
    segments: int = 1,
    mat: Optional[Matrix] = None,
    smooth: bool = True,
    taper_top: Sequence[float] = (1.0, 1.0),
    taper_bottom: Sequence[float] = (1.0, 1.0),
    pillow: float = 0.0,
) -> bmesh.types.BMesh:
    """Chunky rounded/bevelled box with optional top/bottom taper and pillowing."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    for v in bm.verts:
        tz = taper_top if v.co.z > 0.0 else taper_bottom
        v.co.x *= sx * tz[0]
        v.co.y *= sy * tz[1]
        v.co.z *= sz
    if bevel > 0.0 and segments > 0:
        max_b = min(sx, sy, sz) * 0.42
        b = min(bevel, max_b)
        edges = [e for e in bm.edges if e.is_valid]
        bmesh.ops.bevel(
            bm,
            geom=edges,
            offset=b,
            offset_type="OFFSET",
            segments=segments,
            profile=0.5,
            affect="EDGES",
            clamp_overlap=True,
        )
    if pillow != 0.0:
        for v in bm.verts:
            nx = v.co.x / max(1e-4, sx * 0.5)
            ny = v.co.y / max(1e-4, sy * 0.5)
            nz = v.co.z / max(1e-4, sz * 0.5)
            bulge = 1.0 + pillow * (1.0 - 0.35 * (nx * nx + ny * ny + nz * nz))
            v.co *= bulge
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if mat is not None:
        bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    for f in bm.faces:
        f.smooth = smooth
    return bm


def make_lathe(
    profile: Sequence[Tuple[float, float]],
    segments: int = 12,
    mat: Optional[Matrix] = None,
    smooth: bool = True,
    cap_bottom: bool = True,
    cap_top: bool = True,
    sharp_angle_deg: float = 0.0,
    scallop_amp: float = 0.0,
    scallop_freq: int = 0,
    scale_xy: Tuple[float, float] = (1.0, 1.0),
) -> bmesh.types.BMesh:
    """Revolve a list of (radius, z) profile points around Z axis.

    Automatically handles pole vertices when radius <= 1e-4.
    Optionally applies scalloped rim modulation or splits sharp profile creases.
    """
    bm = bmesh.new()
    rings: List[Optional[List[bmesh.types.BMVert]]] = []
    poles: List[Optional[bmesh.types.BMVert]] = []
    sx, sy = scale_xy

    for r_idx, (r, z) in enumerate(profile):
        if r <= 1e-4:
            rings.append(None)
            poles.append(bm.verts.new(Vector((0.0, 0.0, z))))
        else:
            ring_verts: List[bmesh.types.BMVert] = []
            for i in range(segments):
                ang = (2.0 * math.pi * i) / segments
                rr = r
                if scallop_amp != 0.0 and scallop_freq > 0:
                    # Stronger modulation at wider rim radii
                    rr *= 1.0 + scallop_amp * math.cos(ang * scallop_freq)
                ring_verts.append(bm.verts.new(Vector((math.cos(ang) * rr * sx, math.sin(ang) * rr * sy, z))))
            rings.append(ring_verts)
            poles.append(None)

    for idx in range(len(profile) - 1):
        r0, r1 = rings[idx], rings[idx + 1]
        p0, p1 = poles[idx], poles[idx + 1]
        if r0 is None and r1 is not None:
            for i in range(segments):
                ni = (i + 1) % segments
                try:
                    bm.faces.new([p0, r1[ni], r1[i]])
                except ValueError:
                    pass
        elif r0 is not None and r1 is None:
            for i in range(segments):
                ni = (i + 1) % segments
                try:
                    bm.faces.new([r0[i], r0[ni], p1])
                except ValueError:
                    pass
        elif r0 is not None and r1 is not None:
            for i in range(segments):
                ni = (i + 1) % segments
                try:
                    bm.faces.new([r0[i], r0[ni], r1[ni], r1[i]])
                except ValueError:
                    pass

    if cap_bottom and rings[0] is not None:
        try:
            bm.faces.new(list(reversed(rings[0])))
        except ValueError:
            pass
    if cap_top and rings[-1] is not None:
        try:
            bm.faces.new(list(rings[-1]))
        except ValueError:
            pass

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if sharp_angle_deg > 0.0:
        thresh = math.radians(sharp_angle_deg)
        sharp = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0.0) >= thresh]
        if sharp:
            bmesh.ops.split_edges(bm, edges=sharp)
    if mat is not None:
        bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    for f in bm.faces:
        f.smooth = smooth
    return bm


def make_cylinder(
    radius1: float,
    radius2: float,
    depth: float,
    segments: int = 10,
    bevel: float = 0.0,
    bevel_segments: int = 1,
    mat: Optional[Matrix] = None,
    smooth: bool = True,
    cap_ends: bool = True,
) -> bmesh.types.BMesh:
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm,
        cap_ends=cap_ends,
        cap_tris=False,
        segments=segments,
        radius1=radius1,
        radius2=radius2,
        depth=depth,
    )
    if bevel > 0.0 and cap_ends:
        cap_edges = [
            e for e in bm.edges
            if len(e.link_faces) == 2 and abs(e.link_faces[0].normal.dot(e.link_faces[1].normal)) < 0.72
        ]
        if cap_edges:
            bmesh.ops.bevel(
                bm,
                geom=cap_edges,
                offset=bevel,
                offset_type="OFFSET",
                segments=bevel_segments,
                profile=0.5,
                affect="EDGES",
                clamp_overlap=True,
            )
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if mat is not None:
        bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    for f in bm.faces:
        f.smooth = smooth
    return bm


def make_sphere(
    radius: float,
    u_segments: int = 10,
    v_segments: int = 6,
    scale: Sequence[float] = (1.0, 1.0, 1.0),
    mat: Optional[Matrix] = None,
    smooth: bool = True,
) -> bmesh.types.BMesh:
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=u_segments, v_segments=v_segments, radius=radius)
    if scale != (1.0, 1.0, 1.0):
        sx, sy, sz = scale
        for v in bm.verts:
            v.co.x *= sx
            v.co.y *= sy
            v.co.z *= sz
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if mat is not None:
        bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    for f in bm.faces:
        f.smooth = smooth
    return bm


def make_icosphere(
    radius: float,
    subdivisions: int = 1,
    scale: Sequence[float] = (1.0, 1.0, 1.0),
    mat: Optional[Matrix] = None,
    smooth: bool = True,
    facet: bool = False,
) -> bmesh.types.BMesh:
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdivisions, radius=radius)
    if scale != (1.0, 1.0, 1.0):
        sx, sy, sz = scale
        for v in bm.verts:
            v.co.x *= sx
            v.co.y *= sy
            v.co.z *= sz
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if facet:
        bmesh.ops.split_edges(bm, edges=list(bm.edges))
    if mat is not None:
        bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    for f in bm.faces:
        f.smooth = False if facet else smooth
    return bm


def make_tapered_tube(
    points: Sequence[Sequence[float]],
    radii: Sequence[Sequence[float] | float],
    segments: int = 8,
    cap_start: bool = True,
    cap_end: bool = True,
    mat: Optional[Matrix] = None,
    smooth: bool = True,
) -> bmesh.types.BMesh:
    """Sweep a circular or elliptical cross-section smoothly along a 3D polyline.

    `radii[i]` may be a float or `(rx, ry)` tuple where `rx` is local-X and `ry` is local-Y.
    """
    bm = bmesh.new()
    pts = [Vector(p) for p in points]
    n_pts = len(pts)
    rings: List[List[bmesh.types.BMVert]] = []

    prev_right: Optional[Vector] = None
    for i, p in enumerate(pts):
        if i == 0:
            tan = (pts[1] - pts[0]).normalized()
        elif i == n_pts - 1:
            tan = (pts[-1] - pts[-2]).normalized()
        else:
            t1 = (pts[i] - pts[i - 1]).normalized()
            t2 = (pts[i + 1] - pts[i]).normalized()
            s = t1 + t2
            tan = s.normalized() if s.length_squared > 1e-6 else t2

        if prev_right is None:
            ref = Vector((0.0, 1.0, 0.0)) if abs(tan.y) < 0.90 else Vector((1.0, 0.0, 0.0))
            right = tan.cross(ref).normalized()
        else:
            # Parallel transport to prevent twist
            proj = prev_right - tan * prev_right.dot(tan)
            if proj.length_squared > 1e-6:
                right = proj.normalized()
            else:
                ref = Vector((0.0, 1.0, 0.0)) if abs(tan.y) < 0.90 else Vector((1.0, 0.0, 0.0))
                right = tan.cross(ref).normalized()
        up = right.cross(tan).normalized()
        prev_right = right

        rr = radii[i]
        rx, ry = (rr, rr) if isinstance(rr, (int, float)) else (rr[0], rr[1])
        ring: List[bmesh.types.BMVert] = []
        for s in range(segments):
            ang = (2.0 * math.pi * s) / segments
            co = p + right * (math.cos(ang) * rx) + up * (math.sin(ang) * ry)
            ring.append(bm.verts.new(co))
        rings.append(ring)

    for i in range(n_pts - 1):
        r0, r1 = rings[i], rings[i + 1]
        for s in range(segments):
            ns = (s + 1) % segments
            try:
                bm.faces.new([r0[s], r0[ns], r1[ns], r1[s]])
            except ValueError:
                pass

    if cap_start:
        c0 = bm.verts.new(pts[0])
        for s in range(segments):
            ns = (s + 1) % segments
            try:
                bm.faces.new([c0, rings[0][ns], rings[0][s]])
            except ValueError:
                pass
    if cap_end:
        c1 = bm.verts.new(pts[-1])
        for s in range(segments):
            ns = (s + 1) % segments
            try:
                bm.faces.new([rings[-1][s], rings[-1][ns], c1])
            except ValueError:
                pass

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if mat is not None:
        bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    for f in bm.faces:
        f.smooth = smooth
    return bm


def make_extruded_plate(
    outline_xy: Sequence[Tuple[float, float]],
    thickness: float,
    bevel: float = 0.015,
    curve_x: float = 0.0,
    curve_y: float = 0.0,
    mat: Optional[Matrix] = None,
    smooth: bool = True,
    split_sharp_deg: float = 0.0,
    normal_axis: str = "Y",
) -> bmesh.types.BMesh:
    """Extrude a 2D polygon into a chunky rounded plate with optional curvature.

    When `normal_axis == 'Y'`, `outline_xy` lies in XZ (x right, y->z up) and
    thickness runs along Y (ideal for shields, emblems, banners facing -Y).
    When `normal_axis == 'Z'`, `outline_xy` lies in XY and thickness runs along Z.
    """
    bm = bmesh.new()
    half = thickness * 0.5
    front_verts: List[bmesh.types.BMVert] = []
    back_verts: List[bmesh.types.BMVert] = []

    for u, v in outline_xy:
        bend = curve_x * (u * u) + curve_y * (v * v)
        if normal_axis == "Y":
            front_verts.append(bm.verts.new(Vector((u, -half + bend, v))))
            back_verts.append(bm.verts.new(Vector((u, half + bend, v))))
        else:
            front_verts.append(bm.verts.new(Vector((u, v, half + bend))))
            back_verts.append(bm.verts.new(Vector((u, v, -half + bend))))

    n = len(outline_xy)
    try:
        bm.faces.new(front_verts)
    except ValueError:
        pass
    try:
        bm.faces.new(list(reversed(back_verts)))
    except ValueError:
        pass
    for i in range(n):
        ni = (i + 1) % n
        try:
            bm.faces.new([front_verts[ni], front_verts[i], back_verts[i], back_verts[ni]])
        except ValueError:
            pass

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bevel > 0.0:
        # Bevel the front/back perimeter rims for chunky painted catch-lights
        rim_edges = [
            e for e in bm.edges
            if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > math.radians(35.0)
        ]
        if rim_edges:
            bmesh.ops.bevel(
                bm,
                geom=rim_edges,
                offset=min(bevel, thickness * 0.36),
                offset_type="OFFSET",
                segments=1,
                profile=0.5,
                affect="EDGES",
                clamp_overlap=True,
            )
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if split_sharp_deg > 0.0:
        thresh = math.radians(split_sharp_deg)
        sharp = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0.0) >= thresh]
        if sharp:
            bmesh.ops.split_edges(bm, edges=sharp)
    if mat is not None:
        bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    for f in bm.faces:
        f.smooth = smooth
    return bm


def make_bent_ribbon(
    rows: Sequence[Sequence[Tuple[float, float, float]]],
    thickness: float = 0.025,
    mat: Optional[Matrix] = None,
    smooth: bool = True,
) -> bmesh.types.BMesh:
    """Solidify a grid of 3D points (capes, banners, shoulder sashes, plumes)."""
    bm = bmesh.new()
    n_rows = len(rows)
    n_cols = len(rows[0])
    # Compute smooth normals per grid vertex
    grid = [[Vector(p) for p in r] for r in rows]
    front_grid: List[List[bmesh.types.BMVert]] = []
    back_grid: List[List[bmesh.types.BMVert]] = []
    half = thickness * 0.5

    for r in range(n_rows):
        fr: List[bmesh.types.BMVert] = []
        bk: List[bmesh.types.BMVert] = []
        for c in range(n_cols):
            p = grid[r][c]
            du = grid[r][min(c + 1, n_cols - 1)] - grid[r][max(c - 1, 0)]
            dv = grid[min(r + 1, n_rows - 1)][c] - grid[max(r - 1, 0)][c]
            n = du.cross(dv)
            n = n.normalized() if n.length_squared > 1e-8 else Vector((0.0, 1.0, 0.0))
            fr.append(bm.verts.new(p + n * half))
            bk.append(bm.verts.new(p - n * half))
        front_grid.append(fr)
        back_grid.append(bk)

    for r in range(n_rows - 1):
        for c in range(n_cols - 1):
            bm.faces.new([front_grid[r][c], front_grid[r][c + 1], front_grid[r + 1][c + 1], front_grid[r + 1][c]])
            bm.faces.new([back_grid[r][c], back_grid[r + 1][c], back_grid[r + 1][c + 1], back_grid[r][c + 1]])

    # Close perimeter edges
    for c in range(n_cols - 1):
        bm.faces.new([front_grid[0][c + 1], front_grid[0][c], back_grid[0][c], back_grid[0][c + 1]])
        bm.faces.new([front_grid[-1][c], front_grid[-1][c + 1], back_grid[-1][c + 1], back_grid[-1][c]])
    for r in range(n_rows - 1):
        bm.faces.new([front_grid[r][0], front_grid[r + 1][0], back_grid[r + 1][0], back_grid[r][0]])
        bm.faces.new([front_grid[r + 1][-1], front_grid[r][-1], back_grid[r][-1], back_grid[r + 1][-1]])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if mat is not None:
        bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    for f in bm.faces:
        f.smooth = smooth
    return bm


def make_flame_tongue(
    height: float = 0.28,
    width: float = 0.09,
    curve_x: float = 0.04,
    curve_y: float = 0.015,
    segments: int = 6,
    mat: Optional[Matrix] = None,
) -> bmesh.types.BMesh:
    """Sculpted curving teardrop flame tongue (works cleanly at low tri counts)."""
    pts = [
        (0.0, 0.0, 0.0),
        (curve_x * 0.25, -curve_y * 0.2, height * 0.26),
        (curve_x * 0.72, curve_y * 0.25, height * 0.56),
        (curve_x * 0.55, curve_y * 0.65, height * 0.80),
        (curve_x * 0.95, curve_y * 0.95, height),
    ]
    radii = [
        (width * 0.48, width * 0.42),
        (width * 0.96, width * 0.78),
        (width * 0.74, width * 0.58),
        (width * 0.34, width * 0.28),
        (width * 0.04, width * 0.04),
    ]
    return make_tapered_tube(pts, radii, segments=segments, mat=mat, smooth=True)


def make_leaf(
    length: float = 0.22,
    width: float = 0.09,
    thickness: float = 0.022,
    arch: float = 0.04,
    mat: Optional[Matrix] = None,
) -> bmesh.types.BMesh:
    """Thick stylized miniature leaf with soft central arch (for laurels & wreaths)."""
    outline = [
        (0.0, 0.0),
        (width * 0.58, length * 0.26),
        (width * 0.64, length * 0.56),
        (width * 0.36, length * 0.82),
        (0.0, length),
        (-width * 0.36, length * 0.82),
        (-width * 0.64, length * 0.56),
        (-width * 0.58, length * 0.26),
    ]
    bm = make_extruded_plate(outline, thickness=thickness, bevel=thickness * 0.32, curve_y=arch, normal_axis="Y", smooth=True)
    if mat is not None:
        bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
    return bm


def make_crystal(
    height: float = 0.34,
    radius: float = 0.09,
    sides: int = 5,
    tip_ratio: float = 0.38,
    mat: Optional[Matrix] = None,
) -> bmesh.types.BMesh:
    """Crisp faceted crystal shard with split edges for sparkling ice catch-lights."""
    h_mid = height * (1.0 - tip_ratio)
    profile = [
        (0.0, 0.0),
        (radius * 0.78, height * 0.14),
        (radius, h_mid),
        (0.0, height),
    ]
    return make_lathe(profile, segments=sides, mat=mat, smooth=False, sharp_angle_deg=20.0)


def make_wedge_arch(
    inner_r: float,
    outer_r: float,
    depth: float,
    angle_start_deg: float,
    angle_end_deg: float,
    bevel: float = 0.02,
    mat: Optional[Matrix] = None,
) -> bmesh.types.BMesh:
    """Single beveled voussoir wedge stone for castle arches."""
    a0 = math.radians(angle_start_deg)
    a1 = math.radians(angle_end_deg)
    am = 0.5 * (a0 + a1)
    pts = [
        (math.cos(a0) * inner_r, math.sin(a0) * inner_r),
        (math.cos(a0) * outer_r, math.sin(a0) * outer_r),
        (math.cos(am) * outer_r, math.sin(am) * outer_r),
        (math.cos(a1) * outer_r, math.sin(a1) * outer_r),
        (math.cos(a1) * inner_r, math.sin(a1) * inner_r),
    ]
    return make_extruded_plate(pts, thickness=depth, bevel=bevel, normal_axis="Y", smooth=True, mat=mat)


# ---------------------------------------------------------------------------
# PartBuilder: collects tagged bmesh pieces for one rig-free animated part
# ---------------------------------------------------------------------------

class PartBuilder:
    """Collects geometry pieces belonging to a single child object/pivot."""

    def __init__(self, name: str, pivot: Sequence[float] = (0.0, 0.0, 0.0), parent: str = "root", hidden: bool = False):
        self.name = name
        self.pivot = Vector(pivot)
        self.parent = parent
        self.hidden = hidden
        self.bm = bmesh.new()
        self.style_layer = self.bm.faces.layers.int.new("style_id")

    def add(self, src: bmesh.types.BMesh, style: str, *, mirror_x: bool = False, keep_src: bool = False) -> None:
        style_id = STYLE_INDEX[style]
        mat_idx = 1 if PALETTE[style].emissive else 0
        self._copy_bm(src, style_id, mat_idx, flip_x=False)
        if mirror_x:
            self._copy_bm(src, style_id, mat_idx, flip_x=True)
        if not keep_src:
            src.free()

    def _copy_bm(self, src: bmesh.types.BMesh, style_id: int, mat_idx: int, flip_x: bool) -> None:
        src.verts.index_update()
        if flip_x:
            vmap = [self.bm.verts.new(Vector((-v.co.x, v.co.y, v.co.z))) for v in src.verts]
        else:
            vmap = [self.bm.verts.new(v.co) for v in src.verts]
        for f in src.faces:
            if len(f.verts) < 3:
                continue
            verts = [vmap[v.index] for v in (reversed(f.verts) if flip_x else f.verts)]
            try:
                nf = self.bm.faces.new(verts)
            except ValueError:
                continue
            nf.smooth = f.smooth
            nf.material_index = mat_idx
            nf[self.style_layer] = style_id

    def tri_count(self) -> int:
        return sum(len(f.verts) - 2 for f in self.bm.faces if len(f.verts) >= 3)

    def free(self) -> None:
        if self.bm.is_valid:
            self.bm.free()


# ---------------------------------------------------------------------------
# Hand-painted material creation (Blender 4.x / 5.x safe)
# ---------------------------------------------------------------------------

def get_or_create_materials() -> Tuple[bpy.types.Material, bpy.types.Material]:
    """Returns (painted_mat, emissive_mat) reading the `"Color"` colour attribute."""

    def _build(name: str, roughness: float, metallic: float, emission_strength: float) -> bpy.types.Material:
        mat = bpy.data.materials.get(name)
        if mat is None:
            mat = bpy.data.materials.new(name=name)
        if mat.node_tree is None:
            mat.use_nodes = True
        nt = mat.node_tree
        nt.nodes.clear()

        out = nt.nodes.new("ShaderNodeOutputMaterial")
        out.location = (360, 0)

        bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
        bsdf.location = (40, 0)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.34
        elif "Specular" in bsdf.inputs:
            bsdf.inputs["Specular"].default_value = 0.34

        attr = nt.nodes.new("ShaderNodeAttribute")
        attr.location = (-260, 40)
        attr.attribute_name = "Color"
        attr.attribute_type = "GEOMETRY"

        nt.links.new(attr.outputs["Color"], bsdf.inputs["Base Color"])
        if emission_strength > 0.0:
            if "Emission Color" in bsdf.inputs:
                nt.links.new(attr.outputs["Color"], bsdf.inputs["Emission Color"])
            if "Emission Strength" in bsdf.inputs:
                bsdf.inputs["Emission Strength"].default_value = emission_strength
        nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
        return mat

    painted = _build("IMS_Mat_Painted", roughness=0.68, metallic=0.06, emission_strength=0.0)
    emissive = _build("IMS_Mat_Emissive", roughness=0.35, metallic=0.0, emission_strength=1.45)
    return painted, emissive


# ---------------------------------------------------------------------------
# Hand-painted vertex-colour baking pass
# ---------------------------------------------------------------------------

def _build_scene_ao_bvh(parts: Sequence[PartBuilder]) -> Optional[BVHTree]:
    """Combine all visible (non-hidden) parts into one world-space BVHTree for AO."""
    tmp = bmesh.new()
    for part in parts:
        if part.hidden:
            continue
        part.bm.verts.index_update()
        vmap = [tmp.verts.new(v.co) for v in part.bm.verts]
        for f in part.bm.faces:
            if len(f.verts) < 3:
                continue
            try:
                tmp.faces.new([vmap[v.index] for v in f.verts])
            except ValueError:
                continue
    if len(tmp.faces) == 0:
        tmp.free()
        return None
    tmp.normal_update()
    bvh = BVHTree.FromBMesh(tmp)
    tmp.free()
    return bvh


def _compute_part_colors(
    part: PartBuilder,
    ao_bvh: Optional[BVHTree],
    z_min: float,
    z_max: float,
    ao_dist: float,
    ao_rays: Sequence[Vector],
) -> List[float]:
    """Return flat linear-RGBA float list matching `part.bm` face/loop order."""
    bm = part.bm
    bm.normal_update()
    style_layer = part.style_layer
    z_span = max(0.05, z_max - z_min)

    # Precompute convex/concave edge cues from dihedral angles
    edge_convex: dict = {}
    edge_concave: dict = {}
    for e in bm.edges:
        if len(e.link_faces) == 2:
            f0, f1 = e.link_faces[0], e.link_faces[1]
            ang = e.calc_face_angle(0.0) if f0.normal.length_squared > 1e-8 and f1.normal.length_squared > 1e-8 else 0.0
            if ang < 0.14:
                edge_convex[e] = 0.0
                edge_concave[e] = 0.0
                continue
            mid = (e.verts[0].co + e.verts[1].co) * 0.5
            # If neighbor face center lies behind f0's tangent plane -> convex ridge
            side = (f1.calc_center_median() - mid).dot(f0.normal)
            strength = clamp01((ang - 0.14) / 1.15)
            if side < -1e-4:
                edge_convex[e] = strength
                edge_concave[e] = 0.0
            elif side > 1e-4:
                edge_convex[e] = 0.0
                edge_concave[e] = strength
            else:
                edge_convex[e] = 0.0
                edge_concave[e] = 0.0
        elif len(e.link_faces) == 1:
            # Open/split edge (sharp faceted crystal or blade seam) -> crisp dry-brush catchlight
            edge_convex[e] = 0.55
            edge_concave[e] = 0.0

    # Cache per-vertex AO so each vertex only ray-casts once
    ao_cache: dict = {}
    if ao_bvh is not None and ao_dist > 0.0:
        for v in bm.verts:
            vn = v.normal.normalized() if v.normal.length_squared > 1e-8 else Vector((0.0, 0.0, 1.0))
            t, b, n = _normal_basis(vn)
            origin = v.co + n * 0.010
            hits = 0.0
            for d in ao_rays:
                world_d = t * d.x + b * d.y + n * d.z
                loc, _norm, _idx, dist = ao_bvh.ray_cast(origin, world_d, ao_dist)
                if loc is not None:
                    # Closer hits darken creases more strongly
                    w = 1.0 - clamp01(dist / ao_dist)
                    hits += 0.35 + 0.65 * w
            occ = clamp01(hits / len(ao_rays))
            ao_cache[v] = occ

    rgba_flat: List[float] = []
    sun_dir = Vector((-0.38, -0.52, 0.76)).normalized()

    for f in bm.faces:
        if len(f.verts) < 3:
            continue
        style = PALETTE[STYLE_NAMES[f[style_layer]]]
        fn = f.normal.normalized() if f.normal.length_squared > 1e-8 else Vector((0.0, 0.0, 1.0))
        fc = f.calc_center_median()

        for loop in f.loops:
            v = loop.vert
            vn = v.normal.normalized() if v.normal.length_squared > 1e-8 else fn
            # Use blend of face and vertex normal for softer miniature painting
            n = (vn * 0.65 + fn * 0.35)
            n = n.normalized() if n.length_squared > 1e-8 else fn
            co = v.co

            # 1) Start with base colour
            col = style.base

            # 2) Subtle smooth painterly variation (never speckle noise)
            if style.variation > 0.0:
                wave = (
                    math.sin(co.x * 7.3 + co.z * 5.1) * 0.45
                    + math.cos(co.y * 6.7 - co.z * 4.3) * 0.35
                    + math.sin((co.x + fc.x) * 3.1 + (co.y + fc.y) * 2.9) * 0.20
                )
                col = (
                    clamp01(col[0] + wave * style.variation),
                    clamp01(col[1] + wave * style.variation * 0.85),
                    clamp01(col[2] + wave * style.variation * 0.65),
                )

            # 3) Normal-driven top sunlit & warm/cool shadow gradient
            up_fac = clamp01(n.z * 0.62 + max(0.0, n.dot(sun_dir)) * 0.48)
            dn_fac = clamp01((-n.z) * 0.78 + max(0.0, -n.dot(sun_dir)) * 0.32)
            col = lerp_rgb(col, style.top_tint, up_fac * style.top_strength)
            col = lerp_rgb(col, style.bottom_tint, dn_fac * style.bottom_strength)

            # 4) Whole-asset height gradient (grounds feet/base, lifts head/roof)
            ht = clamp01((co.z - z_min) / z_span)
            if not style.emissive:
                col = lerp_rgb(col, style.bottom_tint, (1.0 - ht) * style.height_strength)
                col = lerp_rgb(col, style.top_tint, (ht ** 1.35) * style.height_strength * 0.85)
            else:
                # Flames & crystals brighten near core/base or tip subtly
                col = lerp_rgb(col, style.top_tint, ht * style.height_strength)

            # 5) Convex bevel edge dry-brush highlight & concave crease darkening
            max_conv = 0.0
            max_conc = 0.0
            for e in v.link_edges:
                cv = edge_convex.get(e, 0.0)
                cc = edge_concave.get(e, 0.0)
                if cv > max_conv:
                    max_conv = cv
                if cc > max_conc:
                    max_conc = cc
            if max_conv > 0.0:
                col = lerp_rgb(col, style.edge_tint, max_conv * style.edge_strength)
            if max_conc > 0.0:
                col = lerp_rgb(col, style.crease_tint, max_conc * style.crease_strength)

            # 6) Baked ambient occlusion in creases & contact seams
            if not style.emissive and style.ao_strength > 0.0 and v in ao_cache:
                occ = ao_cache[v]
                # Gentle curve keeps crevices rich without muddy black holes
                ao_amt = clamp01((occ ** 0.90) * style.ao_strength)
                col = lerp_rgb(col, style.crease_tint, ao_amt)

            lin = srgb_to_linear(col)
            rgba_flat.extend((lin[0], lin[1], lin[2], 1.0))

    return rgba_flat


def _war_banner(pb: "PartBuilder", x: float, height: float, size: float, lean: float, cloth: str) -> None:
    """A tall pennant on the back. The camera looks down, so height is what shows a rank."""
    base = xform((x, 0.34, 0.30), (-6.0, lean, 0.0))
    pb.add(make_cylinder(0.026, 0.022, height, segments=5, mat=base @ xform((0.0, 0.0, height * 0.5))), "gold")
    pb.add(make_crystal(height=0.20, radius=0.062, sides=4, mat=base @ xform((0.0, 0.0, height - 0.02))), "gold")
    way = 1.0 if x >= 0 else -1.0
    flag = [(0.0, 0.0), (0.0, -0.62 * size), (way * 0.40 * size, -0.74 * size), (way * 0.30 * size, -0.36 * size), (way * 0.46 * size, -0.02 * size)]
    if way < 0:
        flag.reverse()
    pb.add(make_extruded_plate(flag, thickness=0.030, bevel=0.0, normal_axis="Y", mat=base @ xform((0.0, 0.0, height - 0.06))), cloth)
    pb.add(make_bevel_box((0.13 * size, 0.045, 0.13 * size), bevel=0.0, segments=0, mat=base @ xform((way * 0.17 * size, 0.0, height - 0.06 - 0.33 * size), (0.0, 45.0, 0.0))), "gold")


def _rank_parts(cloth: str = "ember_red") -> List["PartBuilder"]:
    """Every figure shows its rank: rank 2 a gold rim and a war banner, rank 3 a second banner and a crown of gold points and gems."""
    rim = PartBuilder("tier2_rim", pivot=(0.0, 0.0, 0.0), hidden=True)
    rim.add(
        make_lathe([(0.555, 0.0), (0.635, 0.0), (0.65, 0.05), (0.62, 0.105), (0.56, 0.105), (0.545, 0.03)], segments=24, smooth=True, sharp_angle_deg=45.0, cap_bottom=False, cap_top=False),
        "gold",
    )
    _war_banner(rim, 0.30, 1.42, 0.88, 5.0, cloth)
    crown = PartBuilder("tier3_crown", pivot=(0.0, 0.0, 0.0), hidden=True)
    for i in range(10):
        ang = math.radians(18.0 + 36.0 * i)
        x, y = math.cos(ang) * 0.61, math.sin(ang) * 0.61
        crown.add(make_crystal(height=0.25 if i % 2 == 0 else 0.17, radius=0.062, sides=4, mat=xform((x, y, 0.07))), "gold")
        if i % 2 == 0:
            crown.add(make_icosphere(0.034, subdivisions=1, mat=xform((math.cos(ang) * 0.675, math.sin(ang) * 0.675, 0.10))), "flame_core")
    _war_banner(crown, -0.30, 1.42, 0.88, -5.0, cloth)
    return [rim, crown]


def finalize_model(
    root_name: str,
    parts: Sequence[PartBuilder],
    *,
    ao_dist: float = 0.28,
    ao_rays: int = 16,
    collection: Optional[bpy.types.Collection] = None,
    single_mesh_join: bool = False,
) -> bpy.types.Object:
    """Bake painterly vertex colours across all parts and instantiate hierarchy in scene.

    Every child object gets its exact pivot location, identity rotation & scale,
    smooth shading (with crisp edges from bevels/splits), and `IMS_Mat_Painted`
    (+ `IMS_Mat_Emissive` only if it actually contains emissive faces).
    """
    col = collection or bpy.context.scene.collection
    painted_mat, emissive_mat = get_or_create_materials()
    if not root_name.startswith("IMS_Env"):
        parts = list(parts) + _rank_parts("ember_red_bright" if "Ember" in root_name else "leaf_bright" if "Grove" in root_name else "ice_outer")

    # Compute world-space height bounds over visible parts
    z_min = 1e9
    z_max = -1e9
    for p in parts:
        if p.hidden:
            continue
        for v in p.bm.verts:
            if v.co.z < z_min:
                z_min = v.co.z
            if v.co.z > z_max:
                z_max = v.co.z
    if z_min >= z_max:
        z_min, z_max = 0.0, 1.0

    bvh = _build_scene_ao_bvh(parts) if ao_dist > 0.0 else None
    rays = HEMI_DIRS_16 if ao_rays >= 14 else HEMI_DIRS_10

    root = bpy.data.objects.new(root_name, None)
    root.empty_display_type = "PLAIN_AXES"
    root.empty_display_size = 0.25
    col.objects.link(root)

    part_map = {p.name: p for p in parts}
    obj_map: dict = {"root": root}

    # Optional: join non-hidden parts for ultra-simple static props (env rocks/bushes)
    if single_mesh_join:
        joined = PartBuilder(root_name + "_mesh", pivot=(0.0, 0.0, 0.0))
        for p in parts:
            if p.hidden:
                continue
            p.bm.verts.index_update()
            vmap = [joined.bm.verts.new(v.co) for v in p.bm.verts]
            for f in p.bm.faces:
                if len(f.verts) < 3:
                    continue
                try:
                    nf = joined.bm.faces.new([vmap[v.index] for v in f.verts])
                except ValueError:
                    continue
                nf.smooth = f.smooth
                nf.material_index = f.material_index
                nf[joined.style_layer] = f[p.style_layer]
            p.free()
        parts_to_build = [joined]
        part_map = {joined.name: joined}
    else:
        parts_to_build = list(parts)

    for part in parts_to_build:
        if len(part.bm.faces) == 0:
            part.free()
            continue

        rgba_flat = _compute_part_colors(part, bvh, z_min, z_max, ao_dist, rays)
        has_emissive = any(f.material_index == 1 for f in part.bm.faces)

        # Shift mesh vertices into part-local pivot space AFTER world-space AO/gradient
        piv = part.pivot
        if piv.length_squared > 1e-10:
            bmesh.ops.transform(part.bm, matrix=Matrix.Translation(-piv), verts=part.bm.verts)

        mesh = bpy.data.meshes.new(f"{root_name}_{part.name}")
        part.bm.to_mesh(mesh)
        part.free()

        # Assign materials cleanly (1 material if no glow, 2 max if glowing)
        mesh.materials.append(painted_mat)
        if has_emissive:
            mesh.materials.append(emissive_mat)
        else:
            for poly in mesh.polygons:
                poly.material_index = 0

        # Attach vertex colour attribute using Blender 4.x / 5.x color_attributes API
        attr = mesh.color_attributes.new(name="Color", type="BYTE_COLOR", domain="CORNER")
        expected = len(attr.data) * 4
        if len(rgba_flat) == expected:
            attr.data.foreach_set("color", rgba_flat)
        else:
            # Fallback if a degenerate face was dropped by to_mesh
            trimmed = rgba_flat[:expected] if len(rgba_flat) > expected else rgba_flat + [1.0] * (expected - len(rgba_flat))
            attr.data.foreach_set("color", trimmed)

        try:
            mesh.color_attributes.active_color = attr
            mesh.color_attributes.active_color_index = 0
        except Exception:
            pass
        if hasattr(mesh.color_attributes, "render_color_index"):
            try:
                mesh.color_attributes.render_color_index = 0
            except Exception:
                pass

        mesh.update()

        obj_name = part.name if single_mesh_join else f"{part.name}"
        obj = bpy.data.objects.new(obj_name, mesh)
        col.objects.link(obj)
        obj_map[part.name] = obj

    # Wire hierarchy and relative pivot offsets
    for part in parts_to_build:
        obj = obj_map.get(part.name)
        if obj is None:
            continue
        parent_name = part.parent if part.parent in obj_map else "root"
        parent_obj = obj_map[parent_name]
        obj.parent = parent_obj
        if parent_name == "root":
            obj.location = part.pivot.copy()
        else:
            parent_piv = part_map[parent_name].pivot
            obj.location = part.pivot - parent_piv
        if part.hidden:
            obj.hide_viewport = True
            obj.hide_render = True

    return root


# ---------------------------------------------------------------------------
# Scene & export helpers
# ---------------------------------------------------------------------------

def clear_scene() -> None:
    """Reset the current scene to empty data blocks cleanly."""
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh, do_unlink=True)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat, do_unlink=True)
    for cam in list(bpy.data.cameras):
        bpy.data.cameras.remove(cam, do_unlink=True)
    for lt in list(bpy.data.lights):
        bpy.data.lights.remove(lt, do_unlink=True)
    for img in list(bpy.data.images):
        if img.users == 0:
            bpy.data.images.remove(img)


def count_hierarchy_tris(root: bpy.types.Object, include_hidden: bool = False) -> int:
    total = 0
    stack = [root]
    while stack:
        obj = stack.pop()
        if obj.type == "MESH" and (include_hidden or not obj.hide_viewport):
            total += sum(len(p.vertices) - 2 for p in obj.data.polygons if len(p.vertices) >= 3)
        stack.extend(obj.children)
    return total


def export_fbx(filepath: str, root: bpy.types.Object) -> None:
    """Export current scene hierarchy to FBX for Unity (1 unit = 1m, -Y fwd -> +Z fwd).

    Colours are written as sRGB (the shader converts). Alpha 0 marks glowing faces, so that
    every mesh has one material slot and one draw call in Unity.
    """
    for mesh in {o.data for o in bpy.data.objects if o.type == "MESH"}:
        colours = mesh.color_attributes["Color"].data
        for poly in mesh.polygons:
            if poly.material_index == 1:
                for li in poly.loop_indices:
                    r, g, b, _ = colours[li].color_srgb
                    colours[li].color_srgb = (r, g, b, 0.0)
                poly.material_index = 0
        while len(mesh.materials) > 1:
            mesh.materials.pop()
    bpy.ops.export_scene.fbx(
        filepath=filepath,
        use_selection=False,
        use_visible=False,
        apply_unit_scale=True,
        global_scale=1.0,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        use_space_transform=True,
        bake_space_transform=False,
        object_types={"MESH", "EMPTY"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        colors_type="SRGB",
        prioritize_active_color=True,
        add_leaf_bones=False,
        bake_anim=False,
    )
