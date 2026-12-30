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
WHO = os.environ.get("ICON_WHO", "guard")
ZOOM, UP, TURN, TILT, SIDE = [float(x) for x in os.environ.get("ICON_VIEW", "0.80 0.66 -16 3 0.03").split()]

def scene_setup():
    kit.clear_scene(); sc = bpy.context.scene
    parts._configure_render(sc, 1024, 1024, samples, "CYCLES"); parts._setup_lighting(sc)
    sc.cycles.use_denoising = True
    return sc, (units.build_e01_ember_guard() if WHO == "guard" else getattr(__import__(WHO.split(":")[0]), WHO.split(":")[1])())

def camera(sc, root, zoom, up):
    lo, hi = parts._visible_world_bbox(root); mid = (lo + hi) * .5; h = hi.z - lo.z
    data = bpy.data.cameras.new("Icon"); data.lens = 70
    cam = bpy.data.objects.new("Icon", data); sc.collection.objects.link(cam); sc.camera = cam
    look = Vector((mid.x + h * SIDE, mid.y, lo.z + h * up)); a, e = math.radians(TURN), math.radians(TILT)
    d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    cam.location = look + d * (h * zoom * data.lens / 36.0); cam.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    return lo, hi, h

def mid_x(lo, hi): return (lo.x + hi.x) * .5

def wood(name, rgb):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    lin = [(c / 255 / 12.92) if c / 255 <= .04045 else ((c / 255 + .055) / 1.055) ** 2.4 for c in rgb]
    b.inputs["Base Color"].default_value = (*lin, 1); b.inputs["Roughness"].default_value = .8
    return m

def eyes(sc, root):
    """Larger eyes on the model's own ones, so the look still reads at 40 px."""
    m = bpy.data.materials.new("eye"); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (1, .80, .25, 1); b.inputs["Emission Color"].default_value = (1, .74, .20, 1); b.inputs["Emission Strength"].default_value = 1.3
    for side in (-1, 1):
        # a drop shape, the inner end low: stern but friendly
        shape = [(-.052 * side, -.020), (-.020 * side, -.036), (.034 * side, -.028), (.058 * side, .012), (.044 * side, .040), (-.050 * side, .008)]
        me = bpy.data.meshes.new("eye"); n = len(shape); vs = [(x, y, z) for y in (-.03, .06) for x, z in shape]
        me.from_pydata(vs, [], [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)]); me.materials.append(m)
        o = bpy.data.objects.new("eye", me); sc.collection.objects.link(o); o.location = (side * .078, -.205, 1.008)

def box(size, at, mat):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at); o = bpy.context.object
    o.scale = size; bpy.ops.object.transform_apply(scale=True)
    v = o.modifiers.new("b", "BEVEL"); v.width = .03; v.segments = 2; o.data.materials.append(mat)

sc, root = scene_setup()
lo, hi, h = camera(sc, root, ZOOM, UP)
if WHO == "guard": eyes(sc, root)
sc.render.film_transparent = False
teal = [wood("t%d" % i, c) for i, c in enumerate(((22, 96, 100), (18, 86, 91), (27, 106, 109)))]
w = h * .56
for i in range(-5, 6):  # wall planks behind, floor planks below
    box((w - .025, .12, h * 5), (i * w, hi.y + h * .55, lo.z + h * 2), teal[i % 3])
    box((w - .025, h * 5, .12), (i * w, hi.y - h * 1.9, lo.z - .06), teal[(i + 1) % 3])
seam = wood("seam", (8, 40, 44))  # dark backing, so no light shows between the planks
box((h * 8, .1, h * 6), (0, hi.y + h * .55 + .12, lo.z + h * 2), seam); box((h * 8, h * 6, .1), (0, hi.y - h * 1.9, lo.z - .18), seam)
lamp = bpy.data.lights.new("Halo", "AREA"); lamp.energy = 14 * h; lamp.size = h * .9; lamp.color = (1, .95, .8)  # lit wall behind the helmet
lo_ = bpy.data.objects.new("Halo", lamp); sc.collection.objects.link(lo_); lo_.location = (0, hi.y + h * .02, lo.z + h * .72)
lo_.rotation_euler = (math.radians(90), 0, 0)
face = bpy.data.lights.new("Face", "AREA"); face.energy = 22 * h * h; face.size = h * .8; face.color = (1, .93, .82)  # the face must read at 40 px
fo = bpy.data.objects.new("Face", face); sc.collection.objects.link(fo); fo.location = (mid_x(lo, hi) - h * 1.1, lo.y - h * 1.2, lo.z + h * 1.05)
fo.rotation_euler = (Vector((mid_x(lo, hi), 0, lo.z + h * .7)) - fo.location).to_track_quat("-Z", "Y").to_euler()
parts._render_to(sc, os.path.join(out, "icon_full.png"))
if os.environ.get("ICON_TRY"): sys.exit(0)

sc, root = scene_setup()
camera(sc, root, 1.34, .60)
if WHO == "guard": eyes(sc, root)
parts._render_to(sc, os.path.join(out, "icon_fg.png"))
