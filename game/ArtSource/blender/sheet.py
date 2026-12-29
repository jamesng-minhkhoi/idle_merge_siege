"""Render T04 review sheets with EEVEE (Blender 4.x / 5.x / 5.3).

Usage:
    blender -b --factory-startup -P game/ArtSource/blender/sheet.py -- --out DIR

Outputs:
  - <out>/contact_sheet.png     (1600x1000: all 4 units front 3/4, pitch 35 deg,
                                 warm key + cool fill, cream bg, plus row of
                                 exact 60 px tall pure black silhouettes at bottom)
  - <out>/silhouettes_60px.png  (standalone 60px-tall silhouette strip on cream)
  - <out>/scene_portrait.png    (1080x2340: ortho 35 deg diorama scene w/ gate fort,
                                 rune seal, 2x4 enemy cells, 2x4 player cells, grass,
                                 walls, trees, bushes, rocks, braziers, banners, units)
"""

from __future__ import annotations

import argparse
import math
import os
import sys
from typing import List, Sequence, Tuple

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import env  # noqa: E402
import kit  # noqa: E402
import units  # noqa: E402


CREAM_BG_SRGB = (0.960, 0.930, 0.875)
SILHOUETTE_H = 60


def _parse_args() -> argparse.Namespace:
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []
    parser = argparse.ArgumentParser(description="Render T04 EEVEE contact & scene sheets.")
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
    # Soft warm key light from front-left 3/4 high
    _add_sun("Key_Warm", (42.0, 0.0, 32.0), (1.00, 0.92, 0.80), energy=key_energy, angle_deg=11.0)
    # Cool sky fill light from opposite right side
    _add_area("Fill_Cool", (tx + 5.2 * scale, ty - 3.6 * scale, tz + 3.4 * scale), target, (0.72, 0.85, 1.00), energy=fill_energy, size=5.0 * scale)
    # Gentle warm rim separating crests/plumes/roofs cleanly from background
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


def _add_cream_floor(size: float = 24.0, z: float = -0.002) -> bpy.types.Object:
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


def _composite_silhouettes(hero_path: str, sil_path: str, out_path: str, strip_path: str, n_units: int = 4) -> None:
    """Composite exact 60 px tall pure black silhouettes onto the lower band of the contact sheet."""
    hero = _load_rgba_array(hero_path)
    sil_rgba = _load_rgba_array(sil_path)
    hh, hw, _ = hero.shape
    sh, sw, _ = sil_rgba.shape
    alpha = sil_rgba[:, :, 3]

    # Subtle cream strip background (Blender pixels are bottom-to-top: row 0 = bottom!)
    band_h = 152
    bg_lin = np.array(kit.srgb_to_linear(CREAM_BG_SRGB), dtype=np.float32)
    strip_lin = np.array(kit.srgb_to_linear((0.935, 0.900, 0.840)), dtype=np.float32)
    out = hero.copy()
    out[:band_h, :, :3] = strip_lin
    out[:band_h, :, 3] = 1.0
    # Crisp subtle divider line separating hero row from 60px silhouette check row
    div_lin = np.array(kit.srgb_to_linear((0.76, 0.70, 0.60)), dtype=np.float32)
    out[band_h : band_h + 2, 120 : hw - 120, :3] = div_lin

    sil_out = np.ones((100, n_units * 140, 4), dtype=np.float32)
    sil_out[:, :, :3] = bg_lin
    ink_lin = np.array(kit.srgb_to_linear((0.04, 0.03, 0.03)), dtype=np.float32)

    slot_w = sw // n_units
    hero_slot_w = hw // n_units
    for i in range(n_units):
        sub = alpha[:, i * slot_w : (i + 1) * slot_w]
        ys, xs = np.where(sub > 0.20)
        if ys.size == 0:
            continue
        y0, y1 = int(ys.min()), int(ys.max()) + 1
        x0, x1 = int(xs.min()), int(xs.max()) + 1
        crop = sub[y0:y1, x0:x1]
        ch, cw = crop.shape
        target_h = SILHOUETTE_H
        target_w = max(8, int(round(cw * (target_h / max(1, ch)))))
        resized = _resize_mask_bilinear(crop, target_h, target_w)
        # Hard-edged crisp miniature silhouette
        cov = np.clip((resized - 0.15) / 0.70, 0.0, 1.0)[:, :, None]

        # Center inside contact sheet lower band
        cy = (band_h - target_h) // 2
        cx = i * hero_slot_w + (hero_slot_w - target_w) // 2
        cx = max(0, min(hw - target_w, cx))
        patch = out[cy : cy + target_h, cx : cx + target_w, :3]
        out[cy : cy + target_h, cx : cx + target_w, :3] = patch * (1.0 - cov) + ink_lin * cov

        # Center inside standalone 60px silhouette strip PNG
        sy = (100 - target_h) // 2
        sx = i * 140 + (140 - target_w) // 2
        spatch = sil_out[sy : sy + target_h, sx : sx + target_w, :3]
        sil_out[sy : sy + target_h, sx : sx + target_w, :3] = spatch * (1.0 - cov) + ink_lin * cov

    _save_rgb_image(out_path, out)
    _save_rgb_image(strip_path, sil_out)


def render_contact_sheet(out_dir: str) -> None:
    kit.clear_scene()
    scene = bpy.context.scene
    _configure_render(scene, 1600, 1000, transparent=False, samples=32)
    _setup_world(scene, CREAM_BG_SRGB, ambient_strength=0.65)
    _add_lighting_rig(target=(0.0, 0.0, 0.62), key_energy=2.5, fill_energy=125.0, scale=1.0)

    floor = _add_cream_floor(size=30.0, z=-0.002)

    builders = [
        units.build_e01_ember_guard,
        units.build_e02_flame_knight,
        units.build_e03_fire_mage,
        units.build_f01_ice_knight,
    ]
    xs = [-2.16, -0.72, 0.72, 2.16]
    for x_pos, fn in zip(xs, builders):
        root = fn()
        root.location = Vector((x_pos, 0.0, 0.0))
        # Slight front 3/4 turn matching approved concept display angle
        root.rotation_euler = (0.0, 0.0, math.radians(-18.0))

    # Hero camera: front three-quarter, exact 35 deg pitch, wide enough to frame all 4 units cleanly
    _create_camera(
        "HeroCam",
        target=(0.0, 0.0, 0.44),
        dist=9.8,
        pitch_deg=35.0,
        yaw_deg=0.0,
        ortho=False,
        lens=52.0,
    )
    hero_tmp = os.path.join(out_dir, "_tmp_hero.png")
    scene.render.filepath = hero_tmp
    bpy.ops.render.render(write_still=True)

    # Silhouette mask pass (transparent bg, same 35 deg pitch, ortho aligned to exact quarter slots)
    floor.hide_render = True
    _configure_render(scene, 1600, 520, transparent=True, samples=16)
    _create_camera(
        "SilCam",
        target=(0.0, 0.0, 0.68),
        dist=10.0,
        pitch_deg=35.0,
        yaw_deg=0.0,
        ortho=True,
        ortho_scale=5.76,
        sensor_fit="HORIZONTAL",
    )
    sil_tmp = os.path.join(out_dir, "_tmp_sil.png")
    scene.render.filepath = sil_tmp
    bpy.ops.render.render(write_still=True)

    out_path = os.path.join(out_dir, "contact_sheet.png")
    strip_path = os.path.join(out_dir, "silhouettes_60px.png")
    _composite_silhouettes(hero_tmp, sil_tmp, out_path, strip_path, n_units=4)

    for tmp in (hero_tmp, sil_tmp):
        try:
            os.remove(tmp)
        except OSError:
            pass
    print(f"[T04] Rendered {out_path} and {strip_path}")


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
    # Soft sunlit valley sky tint matching Concept A gameplay diorama backdrop
    _setup_world(scene, (0.83, 0.89, 0.92), ambient_strength=0.68)
    _add_lighting_rig(target=(0.0, 0.0, 0.6), key_energy=2.7, fill_energy=145.0, scale=1.45)

    # Tabletop 6 x 10 grass diorama board
    _place(env.build_grass_ground, (0.0, 0.0, 0.0))

    # Gate Fort at top edge + rune seal mounted on keystone + flanking walls + braziers
    _place(env.build_gate_fort, (0.0, 3.65, 0.0))
    _place(env.build_rune_seal, (0.0, 3.04, 1.88), scale=0.92)
    _place(env.build_wall, (-3.65, 3.65, 0.0))
    _place(env.build_wall, (3.65, 3.65, 0.0))
    _place(env.build_brazier, (-1.16, 2.87, 0.16), scale=0.82)
    _place(env.build_brazier, (1.16, 2.87, 0.16), scale=0.82)

    # 2x4 Enemy stone cells (top half)
    enemy_ys = (1.65, 0.58)
    cols = (-1.52, -0.51, 0.51, 1.52)
    for r, y in enumerate(enemy_ys):
        for c, x in enumerate(cols):
            fn = env.build_ground_cell_a if (r + c) % 2 == 0 else env.build_ground_cell_b
            _place(fn, (x, y, 0.0))

    # 2x4 Player stone cells (bottom half)
    player_ys = (-1.28, -2.35)
    for r, y in enumerate(player_ys):
        for c, x in enumerate(cols):
            fn = env.build_ground_cell_b if (r + c) % 2 == 0 else env.build_ground_cell_a
            _place(fn, (x, y, 0.0))

    # Place miniature units cleanly atop stone cells (cell top z ~= 0.16)
    cell_top = 0.16
    _place(units.build_e01_ember_guard, (-1.52, 0.58, cell_top), rot_z_deg=-8.0)
    _place(units.build_e02_flame_knight, (-0.51, 0.58, cell_top), rot_z_deg=6.0)
    _place(units.build_e03_fire_mage, (1.52, 0.58, cell_top), rot_z_deg=-10.0)
    _place(units.build_e01_ember_guard, (-0.51, 1.65, cell_top), rot_z_deg=4.0)
    _place(units.build_e02_flame_knight, (0.51, 1.65, cell_top), rot_z_deg=-6.0)

    # Player knights facing +Y toward the fort & enemy squad
    _place(units.build_f01_ice_knight, (-0.51, -1.28, cell_top), rot_z_deg=172.0)
    _place(units.build_f01_ice_knight, (0.51, -1.28, cell_top), rot_z_deg=186.0)

    # Flanking banners along the clash divider
    _place(env.build_banner, (-2.55, -0.35, 0.0), rot_z_deg=18.0, scale=0.92)
    _place(env.build_banner, (2.55, -0.35, 0.0), rot_z_deg=-18.0, scale=0.92)

    # Scenic pines, bushes & rocks along outer diorama borders (never occluding cells)
    pines = [
        (-2.55, 2.35, 0.0, 12.0, 0.96),
        (2.58, 2.25, 0.0, -24.0, 1.04),
        (-2.62, -3.55, 0.0, 32.0, 0.92),
        (2.55, -3.45, 0.0, -18.0, 1.02),
        (-3.15, 4.45, 0.0, 8.0, 1.15),
        (3.12, 4.35, 0.0, -35.0, 1.12),
    ]
    for px, py, pz, rz, sc in pines:
        _place(env.build_pine_tree, (px, py, pz), rot_z_deg=rz, scale=sc)

    bushes = [
        (-2.58, 1.05, 0.0, 18.0, 0.92),
        (2.58, 1.10, 0.0, -30.0, 0.95),
        (-2.48, -2.05, 0.0, 40.0, 0.88),
        (2.48, -2.00, 0.0, -22.0, 0.90),
        (-1.72, 2.95, 0.0, 15.0, 0.78),
        (1.72, 2.95, 0.0, -12.0, 0.78),
    ]
    for bx, by, bz, rz, sc in bushes:
        _place(env.build_bush, (bx, by, bz), rot_z_deg=rz, scale=sc)

    rocks = [
        (-2.52, -0.95, 0.0, 22.0, 0.86),
        (2.50, -0.90, 0.0, -28.0, 0.84),
        (-2.12, -4.12, 0.0, 14.0, 0.96),
        (2.15, -4.05, 0.0, -42.0, 0.94),
    ]
    for rx, ry, rz_pos, rz, sc in rocks:
        _place(env.build_rocks, (rx, ry, rz_pos), rot_z_deg=rz, scale=sc)

    # Orthographic portrait camera at exact 35 deg pitch
    _create_camera(
        "SceneCam",
        target=(0.0, 0.35, 0.35),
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
    print(f"[T04] Rendered {out_path}")


def main() -> None:
    args = _parse_args()
    out_dir = os.path.abspath(args.out)
    os.makedirs(out_dir, exist_ok=True)
    render_contact_sheet(out_dir)
    render_scene_portrait(out_dir)


if __name__ == "__main__":
    main()
