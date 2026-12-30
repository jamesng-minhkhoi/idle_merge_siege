"""App icon, direction A of STORE_ART_DIRECTION: the Ember Guard on plain teal wood. Rendered from the game's own model.
Usage: blender -b --factory-startup -P icon.py -- OUT_DIR [samples]
Writes icon_full.png (1024, opaque) and icon_fg.png (transparent foreground, for the Android adaptive icon)."""
import math, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "ui"))
import bpy
from mathutils import Vector
import parts, kit, units
args = sys.argv[sys.argv.index("--") + 1:]
out, samples = os.path.abspath(args[0]), int(args[1]) if len(args) > 1 else 96
parts.register_ui_styles()

def scene_setup():
    kit.clear_scene(); sc = bpy.context.scene
    parts._configure_render(sc, 1024, 1024, samples, "CYCLES"); parts._setup_lighting(sc)
    sc.cycles.use_denoising = True
    return sc, units.build_e01_ember_guard()

def camera(sc, root, zoom, up):
    lo, hi = parts._visible_world_bbox(root); mid = (lo + hi) * .5; h = hi.z - lo.z
    data = bpy.data.cameras.new("Icon"); data.lens = 70
    cam = bpy.data.objects.new("Icon", data); sc.collection.objects.link(cam); sc.camera = cam
    look = Vector((mid.x, mid.y, lo.z + h * up)); a, e = math.radians(-9), math.radians(12)
    d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    cam.location = look + d * (h * zoom * data.lens / 36.0); cam.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    return lo, hi, h

def wood(name, rgb):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    lin = [(c / 255 / 12.92) if c / 255 <= .04045 else ((c / 255 + .055) / 1.055) ** 2.4 for c in rgb]
    b.inputs["Base Color"].default_value = (*lin, 1); b.inputs["Roughness"].default_value = .8
    return m

def box(size, at, mat):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at); o = bpy.context.object
    o.scale = size; bpy.ops.object.transform_apply(scale=True)
    v = o.modifiers.new("b", "BEVEL"); v.width = .03; v.segments = 2; o.data.materials.append(mat)

sc, root = scene_setup()
lo, hi, h = camera(sc, root, 1.05, .54)
sc.render.film_transparent = False
teal = [wood("t%d" % i, c) for i, c in enumerate(((74, 166, 154), (66, 154, 143), (81, 174, 161)))]
w = h * .56
for i in range(-5, 6):  # wall planks behind, floor planks below
    box((w - .025, .12, h * 5), (i * w, hi.y + h * .55, lo.z + h * 2), teal[i % 3])
    box((w - .025, h * 5, .12), (i * w, hi.y - h * 1.9, lo.z - .06), teal[(i + 1) % 3])
seam = wood("seam", (34, 88, 82))  # dark backing, so no light shows between the planks
box((h * 8, .1, h * 6), (0, hi.y + h * .55 + .12, lo.z + h * 2), seam); box((h * 8, h * 6, .1), (0, hi.y - h * 1.9, lo.z - .18), seam)
lamp = bpy.data.lights.new("Halo", "AREA"); lamp.energy = 14 * h; lamp.size = h * .9; lamp.color = (1, .95, .8)  # lit wall behind the helmet
lo_ = bpy.data.objects.new("Halo", lamp); sc.collection.objects.link(lo_); lo_.location = (0, hi.y + h * .02, lo.z + h * .72)
lo_.rotation_euler = (math.radians(90), 0, 0)
parts._render_to(sc, os.path.join(out, "icon_full.png"))

sc, root = scene_setup()
camera(sc, root, 1.62, .5)
parts._render_to(sc, os.path.join(out, "icon_fg.png"))
