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
import random
from typing import Callable, List, Sequence, Tuple

import bmesh
import bpy
from mathutils import Vector

from kit import (
    RGB,
    PartBuilder,
    clamp01,
    finalize_model,
    get_or_create_materials,
    lerp,
    lerp_rgb,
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
    srgb_to_linear,
    xform,
)


# ---------------------------------------------------------------------------
# Cooler, lower-saturation meadow & worn earth palette (separates Grove greens)
# ---------------------------------------------------------------------------

MEADOW_MID: RGB = (0.47, 0.58, 0.35)
MEADOW_LIGHT: RGB = (0.57, 0.66, 0.39)
MEADOW_DARK: RGB = (0.38, 0.50, 0.32)
MEADOW_RIM: RGB = (0.37, 0.47, 0.32)
MEADOW_TRAMPLED: RGB = (0.60, 0.60, 0.38)
MEADOW_TUFT_BASE: RGB = (0.35, 0.47, 0.28)
MEADOW_TUFT_TIP: RGB = (0.60, 0.70, 0.40)
MEADOW_CLOVER: RGB = (0.38, 0.55, 0.32)
PATH_EARTH: RGB = (0.72, 0.60, 0.42)
PATH_CROWN: RGB = (0.79, 0.67, 0.48)
PATH_RUT: RGB = (0.58, 0.47, 0.32)
PEBBLE_LIGHT: RGB = (0.68, 0.64, 0.57)
PEBBLE_DARK: RGB = (0.50, 0.48, 0.44)
DAISY_PETAL: RGB = (0.95, 0.93, 0.85)
DAISY_CENTER: RGB = (0.90, 0.72, 0.24)
STONE_CRACK_DARK: RGB = (0.60, 0.53, 0.42)
CRATE_WOOD: RGB = (0.56, 0.37, 0.22)
CRATE_DARK: RGB = (0.38, 0.24, 0.14)
ROPE_HEMP: RGB = (0.74, 0.64, 0.44)
SACK_BURLAP: RGB = (0.72, 0.63, 0.46)


def _smoothstep(edge0: float, edge1: float, x: float) -> float:
    if edge1 <= edge0:
        return 1.0 if x >= edge1 else 0.0
    t = clamp01((x - edge0) / (edge1 - edge0))
    return t * t * (3.0 - 2.0 * t)


def _build_single_mesh_root(
    root_name: str,
    bmesh_entries: Sequence[Tuple[bmesh.types.BMesh, Callable[[Vector, Vector, Vector], RGB], bool]],
) -> bpy.types.Object:
    """Combine tagged (bmesh, color_fn(co, normal, face_center) -> sRGB, free_flag) into one mesh."""
    painted_mat, _emissive_mat = get_or_create_materials()

    all_verts: List[Tuple[float, float, float]] = []
    all_faces: List[Tuple[int, ...]] = []
    all_smooth: List[bool] = []
    rgba_flat: List[float] = []

    for bm, color_fn, _unused in bmesh_entries:
        bm.normal_update()
        bm.verts.index_update()
        base_idx = len(all_verts)
        for v in bm.verts:
            all_verts.append((v.co.x, v.co.y, v.co.z))
        for f in bm.faces:
            if len(f.verts) < 3:
                continue
            fn = f.normal.normalized() if f.normal.length_squared > 1e-8 else Vector((0.0, 0.0, 1.0))
            fc = f.calc_center_median()
            all_faces.append(tuple(base_idx + v.index for v in f.verts))
            all_smooth.append(bool(f.smooth))
            for loop in f.loops:
                v = loop.vert
                vn = v.normal.normalized() if v.normal.length_squared > 1e-8 else fn
                n = vn * 0.65 + fn * 0.35
                n = n.normalized() if n.length_squared > 1e-8 else fn
                srgb = color_fn(v.co, n, fc)
                lin = srgb_to_linear(srgb)
                rgba_flat.extend((lin[0], lin[1], lin[2], 1.0))
        bm.free()

    mesh = bpy.data.meshes.new(f"{root_name}_mesh")
    mesh.from_pydata(all_verts, [], all_faces)
    if all_smooth:
        mesh.polygons.foreach_set("use_smooth", all_smooth)
    mesh.materials.append(painted_mat)

    attr = mesh.color_attributes.new(name="Color", type="BYTE_COLOR", domain="CORNER")
    expected = len(attr.data) * 4
    if len(rgba_flat) == expected:
        attr.data.foreach_set("color", rgba_flat)
    else:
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

    col = bpy.context.scene.collection
    root = bpy.data.objects.new(root_name, None)
    root.empty_display_type = "PLAIN_AXES"
    root.empty_display_size = 0.25
    col.objects.link(root)

    obj = bpy.data.objects.new("mesh", mesh)
    obj.parent = root
    obj.location = Vector((0.0, 0.0, 0.0))
    col.objects.link(obj)
    return root


def _add_grass_tuft(bm: bmesh.types.BMesh, x: float, y: float, z: float, scale: float, yaw_rad: float, rng: random.Random) -> None:
    """3-blade tapered triangular grass tuft (9 tris total)."""
    for i in range(3):
        ang = yaw_rad + i * (2.0 * math.pi / 3.0) + rng.uniform(-0.28, 0.28)
        ca, sa = math.cos(ang), math.sin(ang)
        px, py = -sa, ca
        lean = rng.uniform(0.055, 0.105) * scale
        h = rng.uniform(0.10, 0.17) * scale
        hw = 0.026 * scale
        ox = ca * 0.018 * scale
        oy = sa * 0.018 * scale

        v0 = bm.verts.new(Vector((x + ox - px * hw, y + oy - py * hw, z)))
        v1 = bm.verts.new(Vector((x + ox + px * hw, y + oy + py * hw, z)))
        v2 = bm.verts.new(Vector((x + ox + ca * 0.015 * scale, y + oy + sa * 0.015 * scale, z + h * 0.08)))
        vt = bm.verts.new(Vector((x + ox + ca * lean, y + oy + sa * lean, z + h)))
        for tri in ((v0, v1, vt), (v1, v2, vt), (v2, v0, vt)):
            try:
                f = bm.faces.new(tri)
                f.smooth = True
            except ValueError:
                pass


def _add_daisy(bm_petals: bmesh.types.BMesh, bm_centers: bmesh.types.BMesh, x: float, y: float, z: float, scale: float, yaw_rad: float) -> None:
    """Low 5-petal daisy star + yellow center pyramid (9 tris total)."""
    r_out = 0.068 * scale
    r_mid = 0.020 * scale
    h_p = z + 0.022 * scale
    for i in range(5):
        a = yaw_rad + i * (2.0 * math.pi / 5.0)
        al = a - 0.30
        ar = a + 0.30
        vl = bm_petals.verts.new(Vector((x + math.cos(al) * r_mid, y + math.sin(al) * r_mid, h_p)))
        vr = bm_petals.verts.new(Vector((x + math.cos(ar) * r_mid, y + math.sin(ar) * r_mid, h_p)))
        vt = bm_petals.verts.new(Vector((x + math.cos(a) * r_out, y + math.sin(a) * r_out, h_p + 0.010 * scale)))
        try:
            bm_petals.faces.new((vl, vr, vt)).smooth = False
        except ValueError:
            pass
    # Center bud (4-sided pyramid)
    rb = 0.024 * scale
    top_v = bm_centers.verts.new(Vector((x, y, h_p + 0.024 * scale)))
    ring = [
        bm_centers.verts.new(Vector((x + math.cos(yaw_rad + j * 1.5708) * rb, y + math.sin(yaw_rad + j * 1.5708) * rb, h_p + 0.002 * scale)))
        for j in range(4)
    ]
    for j in range(4):
        try:
            bm_centers.faces.new((ring[j], ring[(j + 1) % 4], top_v)).smooth = True
        except ValueError:
            pass


def _add_clover(bm: bmesh.types.BMesh, x: float, y: float, z: float, scale: float, yaw_rad: float) -> None:
    """3-leaf flat clover patch (6 tris total)."""
    h = z + 0.020 * scale
    for i in range(3):
        a = yaw_rad + i * (2.0 * math.pi / 3.0)
        ca, sa = math.cos(a), math.sin(a)
        px, py = -sa, ca
        l_len = 0.062 * scale
        l_w = 0.028 * scale
        v0 = bm.verts.new(Vector((x + ca * 0.012 * scale, y + sa * 0.012 * scale, h)))
        vl = bm.verts.new(Vector((x + ca * l_len * 0.65 - px * l_w, y + sa * l_len * 0.65 - py * l_w, h + 0.008 * scale)))
        vr = bm.verts.new(Vector((x + ca * l_len * 0.65 + px * l_w, y + sa * l_len * 0.65 + py * l_w, h + 0.008 * scale)))
        vt = bm.verts.new(Vector((x + ca * l_len, y + sa * l_len, h + 0.004 * scale)))
        try:
            bm.faces.new((v0, vr, vt, vl)).smooth = False
        except ValueError:
            pass


def _add_pebble(bm: bmesh.types.BMesh, x: float, y: float, z: float, rx: float, ry: float, rz: float, yaw_rad: float) -> None:
    """6-sided flattened low-poly pebble dome (10 tris total)."""
    ca, sa = math.cos(yaw_rad), math.sin(yaw_rad)
    ring = []
    for i in range(6):
        a = i * (2.0 * math.pi / 6.0)
        lx = math.cos(a) * rx
        ly = math.sin(a) * ry
        wx = x + lx * ca - ly * sa
        wy = y + lx * sa + ly * ca
        ring.append(bm.verts.new(Vector((wx, wy, z - 0.008))))
    top = bm.verts.new(Vector((x, y, z + rz)))
    for i in range(6):
        ni = (i + 1) % 6
        try:
            bm.faces.new((ring[i], ring[ni], top)).smooth = False
        except ValueError:
            pass


def _sun_shade(base: RGB, n: Vector, warm: float = 0.22, dark: float = 0.20) -> RGB:
    sun_dir = Vector((-0.38, -0.52, 0.76)).normalized()
    up_fac = clamp01(n.z * 0.6 + max(0.0, n.dot(sun_dir)) * 0.45)
    dn_fac = clamp01((-n.z) * 0.7 + max(0.0, -n.dot(sun_dir)) * 0.3)
    col = lerp_rgb(base, (0.98, 0.94, 0.84), up_fac * warm)
    col = lerp_rgb(col, (base[0] * 0.62, base[1] * 0.60, base[2] * 0.66), dn_fac * dark)
    return col


def _merge_bm(dst: bmesh.types.BMesh, src: bmesh.types.BMesh) -> None:
    src.verts.index_update()
    vmap = [dst.verts.new(v.co) for v in src.verts]
    for f in src.faces:
        if len(f.verts) < 3:
            continue
        try:
            nf = dst.faces.new([vmap[v.index] for v in f.verts])
            nf.smooth = f.smooth
        except ValueError:
            pass
    src.free()


# ---------------------------------------------------------------------------
# Ground Cells: 5 stone variants (A-E) + overgrown Locked cell
# ---------------------------------------------------------------------------

# Each cell is laid from one to four flagstones (x0, y0, x1, y1 in cell units), so no two neighbours look alike.
FLAGSTONES = [
    [(-0.47, -0.47, 0.47, 0.47)],
    [(-0.47, -0.47, 0.08, 0.47), (0.11, -0.47, 0.47, 0.47)],
    [(-0.47, -0.05, 0.47, 0.47), (-0.47, -0.47, -0.02, -0.08), (0.01, -0.47, 0.47, -0.08)],
    [(-0.47, 0.12, 0.16, 0.47), (0.19, -0.10, 0.47, 0.47), (-0.47, -0.47, -0.10, 0.09), (-0.07, -0.47, 0.47, -0.13)],
    [(-0.47, -0.47, 0.47, -0.02), (-0.47, 0.01, 0.47, 0.47)],
    [(-0.47, -0.47, 0.47, 0.47)],
]


def _build_ground_cell_variant(root_name: str, variant: int) -> bpy.types.Object:
    rng = random.Random(1010 + variant * 73)
    entries: List[Tuple[bmesh.types.BMesh, Callable[[Vector, Vector, Vector], RGB], bool]] = []

    def stone_colour(shade: float, warm: float) -> Callable[[Vector, Vector, Vector], RGB]:
        base: RGB = (0.745 * shade + warm, 0.705 * shade, 0.615 * shade - warm)

        def fn(co: Vector, n: Vector, _fc: Vector) -> RGB:
            top = clamp01((co.z - 0.05) / 0.09)
            c = lerp_rgb((base[0] * 0.60, base[1] * 0.56, base[2] * 0.56), base, top)
            w = 0.018 * math.sin(co.x * 8.0 + variant) * math.cos(co.y * 7.0 - variant)
            return _sun_shade((clamp01(c[0] + w), clamp01(c[1] + w), clamp01(c[2] + w)), n, warm=0.20, dark=0.26)

        return fn

    for i, (x0, y0, x1, y1) in enumerate(FLAGSTONES[variant]):
        bm = bmesh.new()
        lift = rng.uniform(-0.010, 0.012)
        tilt = (rng.uniform(-0.8, 0.8), rng.uniform(-0.8, 0.8), rng.uniform(-1.2, 1.2) if len(FLAGSTONES[variant]) > 1 else 0.0)
        _merge_bm(
            bm,
            make_bevel_box((x1 - x0, y1 - y0, 0.15), bevel=0.035, segments=2, taper_bottom=(1.03, 1.03), mat=xform(((x0 + x1) / 2, (y0 + y1) / 2, 0.075 + lift), tilt)),
        )
        entries.append((bm, stone_colour(rng.uniform(0.93, 1.05), rng.uniform(-0.012, 0.018)), True))
        if variant == 5 and i == 0:
            # A worn slab: one broken corner with its two pieces beside it.
            chip = bmesh.new()
            _merge_bm(chip, make_bevel_box((0.22, 0.17, 0.10), bevel=0.02, segments=1, mat=xform((0.40, -0.41, 0.115), (4.0, 6.0, 40.0))))
            entries.append((chip, stone_colour(0.80, 0.0), True))

    grass = bmesh.new()
    spots = [(0.47, -0.30), (-0.46, 0.34), (-0.30, -0.48), (0.28, 0.48)]
    rng.shuffle(spots)
    for gx, gy in spots[: 1 + variant % 3]:
        _add_grass_tuft(grass, gx, gy, 0.05, rng.uniform(0.75, 1.0), rng.uniform(0.0, 6.28), rng)

    def col_grass(co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade(lerp_rgb((0.33, 0.47, 0.24), (0.60, 0.73, 0.36), clamp01((co.z - 0.05) / 0.16)), n, warm=0.18, dark=0.18)

    entries.append((grass, col_grass, True))
    return _build_single_mesh_root(root_name, entries)


def build_ground_cell_f() -> bpy.types.Object:
    return _build_ground_cell_variant("IMS_Env_GroundCell_F", 5)


def build_bridge() -> bpy.types.Object:
    """Plank bridge over the brook between the two boards. The way across runs along Y."""
    rng = random.Random(77)
    planks = [bmesh.new(), bmesh.new(), bmesh.new()]
    logs = bmesh.new()
    count = 8
    for i in range(count):
        y = -0.60 + (i + 0.5) * 1.20 / count
        arch = 0.075 * math.cos(y / 0.60 * math.pi * 0.5)
        _merge_bm(
            planks[i % 3],
            make_bevel_box((1.92 + rng.uniform(-0.09, 0.09), 0.138, 0.055), bevel=0.014, segments=1, mat=xform((rng.uniform(-0.03, 0.03), y, 0.10 + arch), (0.0, 0.0, rng.uniform(-1.6, 1.6)))),
        )
    for side in (-1.0, 1.0):
        for i in range(6):
            y = -0.55 + i * 0.22
            arch = 0.075 * math.cos(y / 0.60 * math.pi * 0.5)
            _merge_bm(logs, make_bevel_box((0.12, 0.225, 0.11), bevel=0.03, segments=1, mat=xform((side * 0.88, y, 0.165 + arch), (0.0, 0.0, 0.0))))
        for y in (-0.62, 0.62):
            _merge_bm(logs, make_bevel_box((0.17, 0.17, 0.34), bevel=0.04, segments=1, taper_top=(0.82, 0.82), mat=xform((side * 0.90, y, 0.17), (0.0, 0.0, side * 6.0))))

    def wood(c: RGB) -> Callable[[Vector, Vector, Vector], RGB]:
        return lambda co, n, _fc: _sun_shade(lerp_rgb((c[0] * 0.6, c[1] * 0.56, c[2] * 0.56), c, clamp01(co.z / 0.12)), n, warm=0.20, dark=0.24)

    return _build_single_mesh_root(
        "IMS_Env_Bridge",
        [(planks[0], wood((0.70, 0.50, 0.31)), True), (planks[1], wood((0.63, 0.44, 0.27)), True), (planks[2], wood((0.75, 0.55, 0.35)), True), (logs, wood((0.50, 0.33, 0.20)), True)],
    )


def build_ground_cell_a() -> bpy.types.Object:
    return _build_ground_cell_variant("IMS_Env_GroundCell_A", 0)


def build_ground_cell_b() -> bpy.types.Object:
    return _build_ground_cell_variant("IMS_Env_GroundCell_B", 1)


def build_ground_cell_c() -> bpy.types.Object:
    return _build_ground_cell_variant("IMS_Env_GroundCell_C", 2)


def build_ground_cell_d() -> bpy.types.Object:
    return _build_ground_cell_variant("IMS_Env_GroundCell_D", 3)


def build_ground_cell_e() -> bpy.types.Object:
    return _build_ground_cell_variant("IMS_Env_GroundCell_E", 4)


def build_ground_cell_locked() -> bpy.types.Object:
    """Overgrown meadow ground with only 4 weathered corner stones visible (clearly locked)."""
    rng = random.Random(2026)
    bm_mound = bmesh.new()
    bm_stones = bmesh.new()
    bm_grass = bmesh.new()
    bm_clover = bmesh.new()
    bm_pebble = bmesh.new()

    # Low irregular meadow turf patch blending into the surrounding grass
    _merge_bm(
        bm_mound,
        make_bevel_box((0.92, 0.92, 0.055), bevel=0.02, segments=1, taper_top=(0.94, 0.94), mat=xform((0.0, 0.0, 0.018))),
    )

    # Four weathered half-buried corner marker stones only
    corners = [
        (-0.36, -0.36, 12.0, (0.20, 0.19, 0.11)),
        (0.36, -0.36, -18.0, (0.18, 0.20, 0.10)),
        (-0.36, 0.36, -9.0, (0.19, 0.17, 0.10)),
        (0.36, 0.36, 22.0, (0.20, 0.18, 0.11)),
    ]
    for cx, cy, yaw, sz in corners:
        _merge_bm(
            bm_stones,
            make_bevel_box(sz, bevel=0.028, segments=1, taper_top=(0.76, 0.78), mat=xform((cx, cy, 0.048), (3.0, -4.0, yaw)), smooth=False),
        )

    # Overgrown grass tufts, clover patches, and pebbles filling the middle
    for tx, ty, sc in (
        (-0.14, 0.08, 1.05),
        (0.18, -0.10, 0.95),
        (0.02, 0.24, 0.85),
        (-0.22, -0.18, 0.92),
        (0.10, 0.02, 0.78),
        (0.24, 0.20, 0.80),
        (-0.04, -0.28, 0.88),
    ):
        _add_grass_tuft(bm_grass, tx, ty, 0.036, sc, rng.uniform(0.0, 6.28), rng)

    _add_clover(bm_clover, -0.06, -0.04, 0.042, 1.15, 0.5)
    _add_clover(bm_clover, 0.16, 0.12, 0.042, 1.0, 2.4)
    _add_clover(bm_clover, -0.24, 0.14, 0.042, 0.92, 4.1)

    _add_pebble(bm_pebble, 0.06, -0.16, 0.044, 0.052, 0.040, 0.028, 0.8)
    _add_pebble(bm_pebble, -0.16, 0.24, 0.044, 0.040, 0.034, 0.024, 2.1)

    def col_mound(co: Vector, n: Vector, _fc: Vector) -> RGB:
        patch = 0.5 + 0.5 * math.sin(co.x * 3.8 + co.y * 2.9)
        c = lerp_rgb(MEADOW_DARK, MEADOW_MID, patch * 0.75)
        return _sun_shade(c, n, warm=0.14, dark=0.22)

    def col_stone(co: Vector, n: Vector, _fc: Vector) -> RGB:
        ht = clamp01(co.z / 0.12)
        c = lerp_rgb((0.46, 0.45, 0.40), (0.64, 0.61, 0.54), ht)
        return _sun_shade(c, n, warm=0.20, dark=0.24)

    def col_grass(co: Vector, n: Vector, _fc: Vector) -> RGB:
        ht = clamp01((co.z - 0.035) / 0.16)
        return _sun_shade(lerp_rgb(MEADOW_TUFT_BASE, MEADOW_TUFT_TIP, ht), n, warm=0.16, dark=0.18)

    def col_clover(_co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade(MEADOW_CLOVER, n, warm=0.16, dark=0.18)

    def col_pebble(co: Vector, n: Vector, _fc: Vector) -> RGB:
        t = clamp01(0.5 + 0.5 * math.sin(co.x * 11.0))
        return _sun_shade(lerp_rgb(PEBBLE_DARK, PEBBLE_LIGHT, t), n, warm=0.18, dark=0.22)

    return _build_single_mesh_root(
        "IMS_Env_GroundCell_Locked",
        [
            (bm_mound, col_mound, True),
            (bm_stones, col_stone, True),
            (bm_grass, col_grass, True),
            (bm_clover, col_clover, True),
            (bm_pebble, col_pebble, True),
        ],
    )


# ---------------------------------------------------------------------------
# Camp Foreground Props (low profile so Draft tray is never disturbed)
# ---------------------------------------------------------------------------

def build_supply_cart() -> bpy.types.Object:
    """Small low wooden hand-cart with crate & burlap sack (~370 tris)."""
    bm_wood = bmesh.new()
    bm_dark = bmesh.new()
    bm_sack = bmesh.new()
    bm_iron = bmesh.new()

    # Cart bed + low side rails (no bevels to stay lean & crisp)
    _merge_bm(bm_wood, make_bevel_box((0.88, 0.58, 0.07), bevel=0.0, segments=0, mat=xform((0.0, 0.0, 0.28))))
    for sy in (-0.27, 0.27):
        _merge_bm(bm_wood, make_bevel_box((0.88, 0.05, 0.22), bevel=0.0, segments=0, mat=xform((0.0, sy, 0.42))))
    for sx in (-0.42, 0.42):
        _merge_bm(bm_wood, make_bevel_box((0.05, 0.56, 0.20), bevel=0.0, segments=0, mat=xform((sx, 0.0, 0.41))))

    # Two pull shafts & front crossbar
    for sy in (-0.20, 0.20):
        _merge_bm(bm_dark, make_bevel_box((0.52, 0.05, 0.05), bevel=0.0, segments=0, mat=xform((0.66, sy, 0.28), (0.0, 6.0, 0.0))))
    _merge_bm(bm_dark, make_bevel_box((0.05, 0.46, 0.05), bevel=0.0, segments=0, mat=xform((0.90, 0.0, 0.25))))

    # Two resting stand legs + axle
    for sy in (-0.20, 0.20):
        _merge_bm(bm_dark, make_bevel_box((0.06, 0.06, 0.24), bevel=0.0, segments=0, mat=xform((0.36, sy, 0.12))))
    _merge_bm(bm_dark, make_bevel_box((0.07, 0.78, 0.07), bevel=0.0, segments=0, mat=xform((-0.10, 0.0, 0.22))))

    # Two chunky spoked low-poly wheels
    for sy in (-0.36, 0.36):
        _merge_bm(bm_dark, make_cylinder(0.24, 0.24, 0.08, segments=10, mat=xform((-0.10, sy, 0.24), (90.0, 0.0, 0.0))))
        _merge_bm(bm_iron, make_cylinder(0.065, 0.065, 0.11, segments=6, mat=xform((-0.10, sy, 0.24), (90.0, 0.0, 0.0))))
        _merge_bm(bm_iron, make_bevel_box((0.44, 0.092, 0.04), bevel=0.0, segments=0, mat=xform((-0.10, sy, 0.24))))
        _merge_bm(bm_iron, make_bevel_box((0.04, 0.092, 0.44), bevel=0.0, segments=0, mat=xform((-0.10, sy, 0.24))))

    # Cargo: wooden crate + iron bands + burlap sack
    _merge_bm(bm_wood, make_bevel_box((0.34, 0.34, 0.28), bevel=0.0, segments=0, mat=xform((-0.16, 0.04, 0.45), (0.0, 0.0, 8.0))))
    _merge_bm(bm_iron, make_bevel_box((0.36, 0.36, 0.04), bevel=0.0, segments=0, mat=xform((-0.16, 0.04, 0.52), (0.0, 0.0, 8.0))))
    _merge_bm(bm_iron, make_bevel_box((0.36, 0.36, 0.04), bevel=0.0, segments=0, mat=xform((-0.16, 0.04, 0.38), (0.0, 0.0, 8.0))))
    _merge_bm(bm_sack, make_sphere(0.18, u_segments=6, v_segments=3, scale=(1.1, 0.92, 0.85), mat=xform((0.18, -0.05, 0.44), (0.0, 12.0, -14.0))))

    def col_w(co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade(lerp_rgb(CRATE_DARK, CRATE_WOOD, clamp01(co.z / 0.58 + 0.25)), n, warm=0.22, dark=0.24)

    def col_d(_co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade(CRATE_DARK, n, warm=0.18, dark=0.26)

    def col_s(_co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade(SACK_BURLAP, n, warm=0.22, dark=0.20)

    def col_i(_co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade((0.30, 0.27, 0.26), n, warm=0.16, dark=0.24)

    return _build_single_mesh_root(
        "IMS_Env_SupplyCart",
        [
            (bm_wood, col_w, True),
            (bm_dark, col_d, True),
            (bm_sack, col_s, True),
            (bm_iron, col_i, True),
        ],
    )


def build_supply_crates() -> bpy.types.Object:
    """Two stacked wooden supply crates + burlap sack + coiled rope (~230 tris)."""
    bm_wood = bmesh.new()
    bm_iron = bmesh.new()
    bm_sack = bmesh.new()
    bm_rope = bmesh.new()

    # Lower chunky crate
    _merge_bm(bm_wood, make_bevel_box((0.46, 0.44, 0.38), bevel=0.02, segments=1, mat=xform((-0.10, 0.0, 0.19), (0.0, 0.0, 12.0))))
    _merge_bm(bm_iron, make_bevel_box((0.48, 0.46, 0.045), bevel=0.0, segments=0, mat=xform((-0.10, 0.0, 0.30), (0.0, 0.0, 12.0))))
    _merge_bm(bm_iron, make_bevel_box((0.48, 0.46, 0.045), bevel=0.0, segments=0, mat=xform((-0.10, 0.0, 0.08), (0.0, 0.0, 12.0))))

    # Smaller upper crate rotated slightly askew
    _merge_bm(bm_wood, make_bevel_box((0.32, 0.30, 0.26), bevel=0.02, segments=1, mat=xform((-0.12, 0.02, 0.51), (0.0, 0.0, -18.0))))
    _merge_bm(bm_iron, make_bevel_box((0.34, 0.32, 0.04), bevel=0.0, segments=0, mat=xform((-0.12, 0.02, 0.58), (0.0, 0.0, -18.0))))
    _merge_bm(bm_iron, make_bevel_box((0.34, 0.32, 0.04), bevel=0.0, segments=0, mat=xform((-0.12, 0.02, 0.44), (0.0, 0.0, -18.0))))

    # Burlap sack leaning beside crates + coiled rope
    _merge_bm(bm_sack, make_sphere(0.18, u_segments=6, v_segments=4, scale=(1.05, 0.92, 0.88), mat=xform((0.28, -0.06, 0.15))))
    _merge_bm(bm_sack, make_sphere(0.07, u_segments=5, v_segments=3, mat=xform((0.28, -0.06, 0.30))))
    _merge_bm(bm_rope, make_cylinder(0.14, 0.14, 0.065, segments=8, mat=xform((0.18, 0.22, 0.032))))

    def col_w(co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade(lerp_rgb(CRATE_DARK, CRATE_WOOD, clamp01(co.z / 0.64 + 0.22)), n, warm=0.22, dark=0.24)

    def col_i(_co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade((0.30, 0.27, 0.26), n, warm=0.16, dark=0.24)

    def col_s(_co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade(SACK_BURLAP, n, warm=0.22, dark=0.20)

    def col_r(_co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade(ROPE_HEMP, n, warm=0.20, dark=0.20)

    return _build_single_mesh_root(
        "IMS_Env_SupplyCrates",
        [
            (bm_wood, col_w, True),
            (bm_iron, col_i, True),
            (bm_sack, col_s, True),
            (bm_rope, col_r, True),
        ],
    )


def build_tent_pegs() -> bpy.types.Object:
    """Three angled wooden camp tent stakes & hemp tie-rope (~155 tris)."""
    rng = random.Random(3033)
    bm_pad = bmesh.new()
    bm_wood = bmesh.new()
    bm_rope = bmesh.new()
    bm_grass = bmesh.new()

    _merge_bm(bm_pad, make_cylinder(0.28, 0.24, 0.035, segments=8, mat=xform((0.0, 0.0, 0.015))))

    stakes = [
        (-0.18, -0.06, -24.0, 14.0),
        (0.02, 0.14, 18.0, -22.0),
        (0.20, -0.08, 22.0, 16.0),
    ]
    for sx, sy, rx, ry in stakes:
        _merge_bm(bm_wood, make_cylinder(0.036, 0.026, 0.30, segments=6, mat=xform((sx, sy, 0.12), (rx, ry, 0.0))))

    _merge_bm(
        bm_rope,
        make_tapered_tube([(-0.18, -0.06, 0.18), (-0.08, 0.04, 0.13), (0.02, 0.14, 0.19)], [0.016, 0.014, 0.016], segments=5),
    )
    _merge_bm(
        bm_rope,
        make_tapered_tube([(0.02, 0.14, 0.19), (0.12, 0.03, 0.12), (0.20, -0.08, 0.17)], [0.016, 0.014, 0.016], segments=5),
    )
    _add_grass_tuft(bm_grass, -0.06, -0.14, 0.02, 0.72, 1.1, rng)

    def col_pad(_co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade(MEADOW_TRAMPLED, n, warm=0.14, dark=0.20)

    def col_w(_co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade(CRATE_WOOD, n, warm=0.20, dark=0.22)

    def col_r(_co: Vector, n: Vector, _fc: Vector) -> RGB:
        return _sun_shade(ROPE_HEMP, n, warm=0.18, dark=0.18)

    def col_g(co: Vector, n: Vector, _fc: Vector) -> RGB:
        ht = clamp01((co.z - 0.02) / 0.15)
        return _sun_shade(lerp_rgb(MEADOW_TUFT_BASE, MEADOW_TUFT_TIP, ht), n, warm=0.16, dark=0.18)

    return _build_single_mesh_root(
        "IMS_Env_TentPegs",
        [
            (bm_pad, col_pad, True),
            (bm_wood, col_w, True),
            (bm_rope, col_r, True),
            (bm_grass, col_g, True),
        ],
    )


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
    pb.add(make_lathe(drum_prof, segments=20, smooth=True, sharp_angle_deg=48.0, mat=xform((cx, cy, 0.0))), "stone_ivory")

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
    pb.add(make_lathe(roof_prof, segments=22, smooth=True, sharp_angle_deg=35.0, mat=xform((cx, cy, 0.0))), "roof_terracotta")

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
    "GroundCell_C": ("IMS_Env_GroundCell_C", build_ground_cell_c),
    "GroundCell_D": ("IMS_Env_GroundCell_D", build_ground_cell_d),
    "GroundCell_E": ("IMS_Env_GroundCell_E", build_ground_cell_e),
    "GroundCell_F": ("IMS_Env_GroundCell_F", build_ground_cell_f),
    "Bridge": ("IMS_Env_Bridge", build_bridge),
    "GroundCell_Locked": ("IMS_Env_GroundCell_Locked", build_ground_cell_locked),
    "GateFort": ("IMS_Env_GateFort", build_gate_fort),
    "RuneSeal": ("IMS_Env_RuneSeal", build_rune_seal),
    "Wall": ("IMS_Env_Wall", build_wall),
    "PineTree": ("IMS_Env_PineTree", build_pine_tree),
    "Bush": ("IMS_Env_Bush", build_bush),
    "Rocks": ("IMS_Env_Rocks", build_rocks),
    "Brazier": ("IMS_Env_Brazier", build_brazier),
    "Banner": ("IMS_Env_Banner", build_banner),
    "SupplyCart": ("IMS_Env_SupplyCart", build_supply_cart),
    "SupplyCrates": ("IMS_Env_SupplyCrates", build_supply_crates),
    "TentPegs": ("IMS_Env_TentPegs", build_tent_pegs),
}
