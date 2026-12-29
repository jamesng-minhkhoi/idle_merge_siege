"""Render T05 review sheets with EEVEE (Blender 4.x / 5.x / 5.3).

Usage:
    blender -b --factory-startup -P game/ArtSource/blender/sheet.py -- --out DIR

Outputs:
  - <out>/contact_sheet.png     (1920x1640: all 12 units in 3 rows by faction
                                 [Ember, Grove, Frost], front 3/4 pitch 35 deg,
                                 plus all 12 exact 60 px pure-black silhouettes
                                 in one row across the bottom)
  - <out>/silhouettes_60px.png  (standalone 12-unit 60px-tall silhouette strip on cream)
  - <out>/forts_sheet.png       (1920x1200: all 5 forts in 2 clean rows at equal scale)
  - <out>/scene_portrait.png    (1080x2340: ortho 35 deg diorama scene w/ gate fort,
                                 rune seal, board rows spaced 1.35 units apart in depth)
"""

from __future__ import annotations

import argparse
import math
import os
import sys
import traceback
from typing import Callable, List, Sequence, Tuple

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import env  # noqa: E402
import forts  # noqa: E402
import kit  # noqa: E402
import units  # noqa: E402
import units_ember2  # noqa: E402
import units_frost2  # noqa: E402
import units_grove  # noqa: E402


CREAM_BG_SRGB = (0.960, 0.930, 0.875)
SILHOUETTE_H = 60


def _parse_args() -> argparse.Namespace:
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []
    parser = argparse.ArgumentParser(description="Render T05 EEVEE contact, fort & scene sheets.")
    parser.add_argument("--out", required=True, help="Output directory for PNG renders.")
    return parser.parse_args(argv)


def _pick_eevee_engine(scene: bpy.types.Scene) -> None:
    enum_ids = set(scene.render.bl_rna.properties["engine"].enum_items.keys())
    if "BLENDER_EEVEE" in enum_ids:
        scene.render.engine = "BLENDER_EEVEE"
    elif "BLENDER_EEVEE_NEXT" in enum_ids:
        scene.render.engine = "BLENDER_EEVEE_NEXT"


def _configure_render(scene: bpy.types.Scene, width: int, height: int, *, transparent: bool = False, samples: int = 32) -> None:
    _pick_eevee_engine(scene)
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = transparent
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA" if transparent else "RGB"
    scene.render.image_settings.color_depth = "8"

    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.0
    scene.view_settings.gamma = 1.0

    eevee = scene.eevee
    if hasattr(eevee, "taa_render_samples"):
        eevee.taa_render_samples = samples


def _setup_world(scene: bpy.types.Scene, bg_srgb: Tuple[float, float, float], ambient_strength: float = 0.62) -> None:
    world = scene.world
    if world is None:
        world = bpy.data.worlds.new("IMS_World")
        scene.world = world
    if world.node_tree is None:
        world.use_nodes = True
    nt = world.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputWorld")
    out.location = (420, 0)

    mix = nt.nodes.new("ShaderNodeMixShader")
    mix.location = (220, 0)

    lp = nt.nodes.new("ShaderNodeLightPath")
    lp.location = (-40, 180)

    bg_cam = nt.nodes.new("ShaderNodeBackground")
    bg_cam.location = (-40, 20)
    lin_bg = kit.srgb_to_linear(bg_srgb)
    bg_cam.inputs["Color"].default_value = (lin_bg[0], lin_bg[1], lin_bg[2], 1.0)
    bg_cam.inputs["Strength"].default_value = 1.0

    bg_env = nt.nodes.new("ShaderNodeBackground")
    bg_env.location = (-40, -140)
    lin_amb = kit.srgb_to_linear((0.92, 0.93, 0.97))
    bg_env.inputs["Color"].default_value = (lin_amb[0], lin_amb[1], lin_amb[2], 1.0)
    bg_env.inputs["Strength"].default_value = ambient_strength

    nt.links.new(lp.outputs["Is Camera Ray"], mix.inputs["Fac"])
    nt.links.new(bg_env.outputs["Background"], mix.inputs[1])
    nt.links.new(bg_cam.outputs["Background"], mix.inputs[2])
    nt.links.new(mix.outputs["Shader"], out.inputs["Surface"])


def _add_sun(name: str, rot_deg: Sequence[float], color_srgb: Tuple[float, float, float], energy: float, angle_deg: float = 9.0) -> bpy.types.Object:
    ldata = bpy.data.lights.new(name=name, type="SUN")
    ldata.color = kit.srgb_to_linear(color_srgb)
    ldata.energy = energy
    if hasattr(ldata, "angle"):
        ldata.angle = math.radians(angle_deg)
    obj = bpy.data.objects.new(name=name, object_data=ldata)
    bpy.context.scene.collection.objects.link(obj)
    obj.rotation_euler = tuple(math.radians(a) for a in rot_deg)
    return obj


def _add_area(
    name: str,
    loc: Sequence[float],
    target: Sequence[float],
    color_srgb: Tuple[float, float, float],
    energy: float,
    size: float = 4.0,
) -> bpy.types.Object:
    ldata = bpy.data.lights.new(name=name, type="AREA")
    ldata.color = kit.srgb_to_linear(color_srgb)
    ldata.energy = energy
    ldata.size = size
    obj = bpy.data.objects.new(name=name, object_data=ldata)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = Vector(loc)
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    return obj


def _add_lighting_rig(target: Tuple[float, float, float], *, key_energy: float = 2.6, fill_energy: float = 115.0, scale: float = 1.0) -> None:
    tx, ty, tz = target
    _add_sun("Key_Warm", (42.0, 0.0, 32.0), (1.00, 0.92, 0.80), energy=key_energy, angle_deg=11.0)
    _add_area("Fill_Cool", (tx + 5.2 * scale, ty - 3.6 * scale, tz + 3.4 * scale), target, (0.72, 0.85, 1.00), energy=fill_energy, size=5.0 * scale)
    _add_sun("Rim_Warm", (-34.0, 0.0, 152.0), (1.00, 0.90, 0.74), energy=0.55, angle_deg=14.0)


def _create_camera(
    name: str,
    target: Sequence[float],
    dist: float,
    pitch_deg: float = 35.0,
    yaw_deg: float = 0.0,
    *,
    ortho: bool = False,
    ortho_scale: float = 6.0,
    lens: float = 55.0,
    sensor_fit: str = "HORIZONTAL",
) -> bpy.types.Object:
    cdata = bpy.data.cameras.new(name=name)
    cdata.type = "ORTHO" if ortho else "PERSP"
    cdata.sensor_fit = sensor_fit
    cdata.clip_start = 0.05
    cdata.clip_end = 150.0
    if ortho:
        cdata.ortho_scale = ortho_scale
    else:
        cdata.lens = lens
    cam = bpy.data.objects.new(name=name, object_data=cdata)
    bpy.context.scene.collection.objects.link(cam)

    p = math.radians(pitch_deg)
    y = math.radians(yaw_deg)
    t = Vector(target)
    offset = Vector((
        dist * math.cos(p) * math.sin(y),
        -dist * math.cos(p) * math.cos(y),
        dist * math.sin(p),
    ))
    cam.location = t + offset
    cam.rotation_euler = (t - cam.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam
    return cam


def _add_cream_floor(size: float = 40.0, z: float = -0.002) -> bpy.types.Object:
    mesh = bpy.data.meshes.new("CreamFloor")
    s = size * 0.5
    mesh.from_pydata([(-s, -s, z), (s, -s, z), (s, s, z), (-s, s, z)], [], [(0, 1, 2, 3)])
    mesh.update()
    mat = bpy.data.materials.new("CreamFloorMat")
    if mat.node_tree is None:
        mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    lin = kit.srgb_to_linear((0.945, 0.912, 0.854))
    bsdf.inputs["Base Color"].default_value = (lin[0], lin[1], lin[2], 1.0)
    bsdf.inputs["Roughness"].default_value = 0.96
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.08
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    mesh.materials.append(mat)
    obj = bpy.data.objects.new("CreamFloor", mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def _load_rgba_array(path: str) -> np.ndarray:
    img = bpy.data.images.load(path, check_existing=False)
    try:
        w, h = img.size[0], img.size[1]
        buf = np.empty(w * h * 4, dtype=np.float32)
        img.pixels.foreach_get(buf)
        return buf.reshape((h, w, 4))
    finally:
        bpy.data.images.remove(img)


def _save_rgb_image(path: str, arr_rgba: np.ndarray) -> None:
    h, w, _ = arr_rgba.shape
    img = bpy.data.images.new(name="OutSheet", width=w, height=h, alpha=False, float_buffer=False)
    try:
        img.pixels.foreach_set(np.clip(arr_rgba, 0.0, 1.0).astype(np.float32).ravel())
        img.filepath_raw = path
        img.file_format = "PNG"
        img.save()
    finally:
        bpy.data.images.remove(img)


def _resize_mask_bilinear(mask: np.ndarray, out_h: int, out_w: int) -> np.ndarray:
    sh, sw = mask.shape
    ys = np.linspace(0, sh - 1, out_h)
    xs = np.linspace(0, sw - 1, out_w)
    y0 = np.floor(ys).astype(np.int32)
    x0 = np.floor(xs).astype(np.int32)
    y1 = np.minimum(y0 + 1, sh - 1)
    x1 = np.minimum(x0 + 1, sw - 1)
    wy = (ys - y0)[:, None]
    wx = (xs - x0)[None, :]
    top = mask[y0[:, None], x0[None, :]] * (1.0 - wx) + mask[y0[:, None], x1[None, :]] * wx
    bot = mask[y1[:, None], x0[None, :]] * (1.0 - wx) + mask[y1[:, None], x1[None, :]] * wx
    return top * (1.0 - wy) + bot * wy


def _extract_row_silhouettes(sil_rgba: np.ndarray, n_units: int = 4) -> List[np.ndarray]:
    alpha = sil_rgba[:, :, 3]
    _sh, sw = alpha.shape
    slot_w = sw // n_units
    masks: List[np.ndarray] = []
    for i in range(n_units):
        sub = alpha[:, i * slot_w : (i + 1) * slot_w]
        ys, xs = np.where(sub > 0.20)
        if ys.size == 0:
            masks.append(np.zeros((SILHOUETTE_H, 16), dtype=np.float32))
            continue
        y0, y1 = int(ys.min()), int(ys.max()) + 1
        x0, x1 = int(xs.min()), int(xs.max()) + 1
        crop = sub[y0:y1, x0:x1]
        ch, cw = crop.shape
        target_h = SILHOUETTE_H
        target_w = max(8, int(round(cw * (target_h / max(1, ch)))))
        resized = _resize_mask_bilinear(crop, target_h, target_w)
        cov = np.clip((resized - 0.15) / 0.70, 0.0, 1.0)
        masks.append(cov)
    return masks


def _render_unit_row(
    builders: Sequence[Callable[[], bpy.types.Object]],
    hero_path: str,
    sil_path: str,
    *,
    width: int = 1920,
    hero_h: int = 500,
    sil_h: int = 600,
    slot_spacing: float = 2.20,
) -> Tuple[np.ndarray, List[np.ndarray]]:
    kit.clear_scene()
    scene = bpy.context.scene
    _configure_render(scene, width, hero_h, transparent=False, samples=32)
    _setup_world(scene, CREAM_BG_SRGB, ambient_strength=0.65)
    _add_lighting_rig(target=(0.0, 0.0, 0.65), key_energy=2.5, fill_energy=135.0, scale=1.25)

    floor = _add_cream_floor(size=44.0, z=-0.002)

    n = len(builders)
    half = (n - 1) * 0.5
    for idx, fn in enumerate(builders):
        root = fn()
        root.location = Vector(((idx - half) * slot_spacing, 0.0, 0.0))
        root.rotation_euler = (0.0, 0.0, math.radians(-18.0))

    _create_camera(
        "HeroCam",
        target=(0.0, 0.0, 0.56),
        dist=15.0,
        pitch_deg=35.0,
        yaw_deg=0.0,
        ortho=False,
        lens=52.0,
    )
    scene.render.filepath = hero_path
    bpy.ops.render.render(write_still=True)

    floor.hide_render = True
    _configure_render(scene, width, sil_h, transparent=True, samples=16)
    _create_camera(
        "SilCam",
        target=(0.0, 0.0, 0.72),
        dist=12.0,
        pitch_deg=35.0,
        yaw_deg=0.0,
        ortho=True,
        ortho_scale=slot_spacing * n,
        sensor_fit="HORIZONTAL",
    )
    scene.render.filepath = sil_path
    bpy.ops.render.render(write_still=True)

    hero_arr = _load_rgba_array(hero_path)
    sil_arr = _load_rgba_array(sil_path)
    masks = _extract_row_silhouettes(sil_arr, n_units=n)
    return hero_arr, masks


def render_contact_sheet(out_dir: str) -> None:
    rows: List[Tuple[str, Sequence[Callable[[], bpy.types.Object]]]] = [
        (
            "ember",
            [
                units.build_e01_ember_guard,
                units.build_e02_flame_knight,
                units.build_e03_fire_mage,
                units_ember2.build_e04_phoenix,
            ],
        ),
        (
            "grove",
            [
                units_grove.build_g01_treant,
                units_grove.build_g02_thorn_archer,
                units_grove.build_g03_fairy,
                units_grove.build_g04_moss_guardian,
            ],
        ),
        (
            "frost",
            [
                units.build_f01_ice_knight,
                units_frost2.build_f02_frost_witch,
                units_frost2.build_f03_snow_golem,
                units_frost2.build_f04_winter_spirit,
            ],
        ),
    ]

    width = 1920
    row_h = 500
    band_h = 140
    total_h = band_h + row_h * len(rows)

    bg_lin = np.array(kit.srgb_to_linear(CREAM_BG_SRGB), dtype=np.float32)
    strip_lin = np.array(kit.srgb_to_linear((0.935, 0.900, 0.840)), dtype=np.float32)
    div_lin = np.array(kit.srgb_to_linear((0.76, 0.70, 0.60)), dtype=np.float32)
    ink_lin = np.array(kit.srgb_to_linear((0.04, 0.03, 0.03)), dtype=np.float32)

    canvas = np.ones((total_h, width, 4), dtype=np.float32)
    canvas[:, :, :3] = bg_lin
    canvas[:band_h, :, :3] = strip_lin
    canvas[band_h : band_h + 2, 80 : width - 80, :3] = div_lin

    all_masks: List[np.ndarray] = []
    tmps: List[str] = []

    for r_idx, (label, builders) in enumerate(rows):
        hero_tmp = os.path.join(out_dir, f"_tmp_hero_{label}.png")
        sil_tmp = os.path.join(out_dir, f"_tmp_sil_{label}.png")
        tmps.extend((hero_tmp, sil_tmp))
        hero_arr, masks = _render_unit_row(builders, hero_tmp, sil_tmp, width=width, hero_h=row_h, sil_h=600, slot_spacing=2.20)
        # Blender arrays are bottom-to-top: row 0 (Ember) goes at top!
        y_end = total_h - r_idx * row_h
        y_start = y_end - row_h
        canvas[y_start:y_end, :, :] = hero_arr
        if r_idx < len(rows) - 1:
            canvas[y_start : y_start + 2, 80 : width - 80, :3] = div_lin
        all_masks.extend(masks)

    n_total = len(all_masks)
    slot_w = width // n_total
    strip_slot_w = 140
    sil_strip = np.ones((100, n_total * strip_slot_w, 4), dtype=np.float32)
    sil_strip[:, :, :3] = bg_lin

    for i, cov in enumerate(all_masks):
        th, tw = cov.shape
        cov3 = cov[:, :, None]

        # Contact sheet bottom silhouette row (exact 60 px tall!)
        cy = (band_h - th) // 2
        cx = i * slot_w + (slot_w - tw) // 2
        cx = max(0, min(width - tw, cx))
        patch = canvas[cy : cy + th, cx : cx + tw, :3]
        canvas[cy : cy + th, cx : cx + tw, :3] = patch * (1.0 - cov3) + ink_lin * cov3

        # Standalone 60 px silhouette strip
        sy = (100 - th) // 2
        sx = i * strip_slot_w + (strip_slot_w - tw) // 2
        sx = max(0, min(sil_strip.shape[1] - tw, sx))
        spatch = sil_strip[sy : sy + th, sx : sx + tw, :3]
        sil_strip[sy : sy + th, sx : sx + tw, :3] = spatch * (1.0 - cov3) + ink_lin * cov3

    out_path = os.path.join(out_dir, "contact_sheet.png")
    strip_path = os.path.join(out_dir, "silhouettes_60px.png")
    _save_rgb_image(out_path, canvas)
    _save_rgb_image(strip_path, sil_strip)

    for tmp in tmps:
        try:
            os.remove(tmp)
        except OSError:
            pass
    print(f"[T05] Rendered {out_path} and {strip_path}")


def _render_fort_row(
    builders: Sequence[Callable[[], bpy.types.Object]],
    xs: Sequence[float],
    out_path: str,
    *,
    width: int = 1920,
    height: int = 600,
    ortho_scale: float = 21.6,
) -> np.ndarray:
    kit.clear_scene()
    scene = bpy.context.scene
    _configure_render(scene, width, height, transparent=False, samples=32)
    _setup_world(scene, CREAM_BG_SRGB, ambient_strength=0.66)
    _add_lighting_rig(target=(0.0, 0.0, 1.8), key_energy=2.6, fill_energy=185.0, scale=2.8)
    _add_cream_floor(size=80.0, z=-0.002)

    for x_pos, fn in zip(xs, builders):
        root = fn()
        root.location = Vector((x_pos, 0.0, 0.0))

    _create_camera(
        "FortCam",
        target=(0.0, 0.0, 2.35),
        dist=32.0,
        pitch_deg=24.0,
        yaw_deg=0.0,
        ortho=True,
        ortho_scale=ortho_scale,
        sensor_fit="HORIZONTAL",
    )
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    return _load_rgba_array(out_path)


def render_forts_sheet(out_dir: str) -> None:
    width = 1920
    row_h = 600
    tmp_top = os.path.join(out_dir, "_tmp_forts_top.png")
    tmp_bot = os.path.join(out_dir, "_tmp_forts_bot.png")

    top_arr = _render_fort_row(
        [env.build_gate_fort, forts.build_rune_citadel, forts.build_twin_spires],
        [-6.8, 0.0, 6.8],
        tmp_top,
        width=width,
        height=row_h,
        ortho_scale=21.6,
    )
    bot_arr = _render_fort_row(
        [forts.build_living_fortress, forts.build_crystal_sanctuary],
        [-3.6, 3.6],
        tmp_bot,
        width=width,
        height=row_h,
        ortho_scale=21.6,
    )

    canvas = np.empty((row_h * 2, width, 4), dtype=np.float32)
    # Blender pixel rows are bottom-to-top
    canvas[:row_h, :, :] = bot_arr
    canvas[row_h:, :, :] = top_arr
    div_lin = np.array(kit.srgb_to_linear((0.76, 0.70, 0.60)), dtype=np.float32)
    canvas[row_h : row_h + 2, 80 : width - 80, :3] = div_lin

    out_path = os.path.join(out_dir, "forts_sheet.png")
    _save_rgb_image(out_path, canvas)
    for tmp in (tmp_top, tmp_bot):
        try:
            os.remove(tmp)
        except OSError:
            pass
    print(f"[T05] Rendered {out_path}")


def _place(fn, loc: Sequence[float], rot_z_deg: float = 0.0, scale: float = 1.0) -> bpy.types.Object:
    obj = fn()
    obj.location = Vector(loc)
    obj.rotation_euler = (0.0, 0.0, math.radians(rot_z_deg))
    obj.scale = (scale, scale, scale)
    return obj


def render_scene_portrait(out_dir: str) -> None:
    kit.clear_scene()
    scene = bpy.context.scene
    _configure_render(scene, 1080, 2340, transparent=False, samples=32)
    _setup_world(scene, (0.83, 0.89, 0.92), ambient_strength=0.68)
    _add_lighting_rig(target=(0.0, 0.0, 0.6), key_energy=2.7, fill_energy=145.0, scale=1.45)

    # Tabletop 6 x 10 grass diorama board
    _place(env.build_grass_ground, (0.0, 0.0, 0.0))

    # Gate Fort at top edge + rune seal mounted on keystone + flanking walls + braziers
    _place(env.build_gate_fort, (0.0, 4.05, 0.0))
    _place(env.build_rune_seal, (0.0, 3.44, 1.88), scale=0.92)
    _place(env.build_wall, (-3.65, 4.05, 0.0))
    _place(env.build_wall, (3.65, 4.05, 0.0))
    _place(env.build_brazier, (-1.16, 3.27, 0.16), scale=0.82)
    _place(env.build_brazier, (1.16, 3.27, 0.16), scale=0.82)

    # 2x4 Enemy stone cells spaced 1.35 units apart in depth so back-row faces & chests stay visible
    enemy_ys = (1.93, 0.58)
    cols = (-1.52, -0.51, 0.51, 1.52)
    for r, y in enumerate(enemy_ys):
        for c, x in enumerate(cols):
            fn = env.build_ground_cell_a if (r + c) % 2 == 0 else env.build_ground_cell_b
            _place(fn, (x, y, 0.0))

    # 2x4 Player stone cells spaced 1.35 units apart in depth
    player_ys = (-1.28, -2.63)
    for r, y in enumerate(player_ys):
        for c, x in enumerate(cols):
            fn = env.build_ground_cell_b if (r + c) % 2 == 0 else env.build_ground_cell_a
            _place(fn, (x, y, 0.0))

    # Place miniature units cleanly atop stone cells (cell top z ~= 0.16)
    cell_top = 0.16
    _place(units.build_e01_ember_guard, (-1.52, 0.58, cell_top), rot_z_deg=-8.0)
    _place(units.build_e02_flame_knight, (-0.51, 0.58, cell_top), rot_z_deg=6.0)
    _place(units.build_e03_fire_mage, (1.52, 0.58, cell_top), rot_z_deg=-10.0)
    _place(units.build_e01_ember_guard, (-0.51, 1.93, cell_top), rot_z_deg=4.0)
    _place(units_ember2.build_e04_phoenix, (0.51, 1.93, cell_top), rot_z_deg=-6.0)

    # Player squad facing +Y toward the fort & enemy squad
    _place(units.build_f01_ice_knight, (-1.52, -1.28, cell_top), rot_z_deg=172.0)
    _place(units_frost2.build_f03_snow_golem, (-0.51, -1.28, cell_top), rot_z_deg=182.0)
    _place(units_grove.build_g01_treant, (0.51, -1.28, cell_top), rot_z_deg=186.0)
    _place(units_frost2.build_f02_frost_witch, (-0.51, -2.63, cell_top), rot_z_deg=176.0)
    _place(units_grove.build_g02_thorn_archer, (0.51, -2.63, cell_top), rot_z_deg=184.0)

    # Flanking banners along the clash divider
    _place(env.build_banner, (-2.55, -0.35, 0.0), rot_z_deg=18.0, scale=0.92)
    _place(env.build_banner, (2.55, -0.35, 0.0), rot_z_deg=-18.0, scale=0.92)

    # Scenic pines, bushes & rocks along outer diorama borders (never occluding cells)
    pines = [
        (-2.55, 2.55, 0.0, 12.0, 0.96),
        (2.58, 2.45, 0.0, -24.0, 1.04),
        (-2.62, -3.75, 0.0, 32.0, 0.92),
        (2.55, -3.65, 0.0, -18.0, 1.02),
        (-3.15, 4.75, 0.0, 8.0, 1.15),
        (3.12, 4.65, 0.0, -35.0, 1.12),
    ]
    for px, py, pz, rz, sc in pines:
        _place(env.build_pine_tree, (px, py, pz), rot_z_deg=rz, scale=sc)

    bushes = [
        (-2.58, 1.25, 0.0, 18.0, 0.92),
        (2.58, 1.30, 0.0, -30.0, 0.95),
        (-2.48, -2.05, 0.0, 40.0, 0.88),
        (2.48, -2.00, 0.0, -22.0, 0.90),
        (-1.72, 3.35, 0.0, 15.0, 0.78),
        (1.72, 3.35, 0.0, -12.0, 0.78),
    ]
    for bx, by, bz, rz, sc in bushes:
        _place(env.build_bush, (bx, by, bz), rot_z_deg=rz, scale=sc)

    rocks = [
        (-2.52, -0.95, 0.0, 22.0, 0.86),
        (2.50, -0.90, 0.0, -28.0, 0.84),
        (-2.12, -4.22, 0.0, 14.0, 0.96),
        (2.15, -4.15, 0.0, -42.0, 0.94),
    ]
    for rx, ry, rz_pos, rz, sc in rocks:
        _place(env.build_rocks, (rx, ry, rz_pos), rot_z_deg=rz, scale=sc)

    # Orthographic portrait camera at exact 35 deg pitch
    _create_camera(
        "SceneCam",
        target=(0.0, 0.45, 0.35),
        dist=18.0,
        pitch_deg=35.0,
        yaw_deg=0.0,
        ortho=True,
        ortho_scale=6.60,
        sensor_fit="HORIZONTAL",
    )
    out_path = os.path.join(out_dir, "scene_portrait.png")
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    print(f"[T05] Rendered {out_path}")


def main() -> None:
    args = _parse_args()
    out_dir = os.path.abspath(args.out)
    os.makedirs(out_dir, exist_ok=True)
    render_contact_sheet(out_dir)
    render_forts_sheet(out_dir)
    render_scene_portrait(out_dir)


if __name__ == "__main__":
    try:
        main()
    except SystemExit:
        raise
    except Exception:
        traceback.print_exc()
        sys.exit(1)
