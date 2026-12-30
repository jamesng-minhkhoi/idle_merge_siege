"""From repo root run blender -b --factory-startup -P game/ArtSource/store/icon.py -- A B C
Use -- final for the master, then run finish_icon.py with Python and Pillow.
"""
import math, sys
from pathlib import Path
sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "ui"))
import bpy
from mathutils import Vector, Euler
import parts, kit, units

def angles(*xyz):
    return Euler(tuple(map(math.radians, xyz)))

def render(name):
    final = name == "final"
    size = 1024 if final else 512
    kit.clear_scene()
    sc = bpy.context.scene
    parts._configure_render(sc, size, size, 48 if final else 8, "CYCLES")
    sc.cycles.use_denoising = True
    sc.world = bpy.data.worlds.new("Dusk")
    sc.world.color = (.16,.17,.26)
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.look = "AgX - High Contrast"
    root = units.build_e01_ember_guard()
    bpy.context.view_layer.update()
    obj = {o.name:o for o in root.children_recursive}
    for key,o in obj.items():
        o.hide_render = key.startswith("tier") or key == "base"
    yaw, lean, roll, tilt = {
        "A":(-24,-10,-12,-12), "B":(20,9,14,10),
        "C":(-12,12,-20,18), "final":(-18,-9,-10,-9)
    }[name]
    body = obj["body"]
    body.rotation_euler = angles(16,lean,yaw)
    head = obj["head"]
    head.location = (.025 if final else 0,-.18,.92)
    head.rotation_euler = angles(5,lean,yaw)
    head.scale = (1.48 if final else 1.42,)*3
    arm = obj["armL"]
    arm.location = (.39,-.29,.94)
    arm.rotation_euler = angles(-6,roll,-12)
    arm.scale = (.92,)*3
    fist = obj["armR"]
    fist.location = (-.36,-.14,.79)
    fist.rotation_euler = angles(-69,0,-12)
    bpy.context.view_layer.update()
    mace = obj["weapon"]
    grip = mace.matrix_world.translation
    mace.parent = None
    mace.location = grip
    mace.rotation_euler = angles(0,tilt,0)
    mace.scale = (1.67,1.67,2.25)
    # Straighten the baton in the fist before setting its attack angle.
    for v in mace.data.vertices:
        v.co = angles(52,0,-10).to_matrix().transposed() @ (v.co - Vector((-.02,-.06,.02)))
    painted = head.data.materials[0]
    shader = next(n for n in painted.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Metallic"].default_value = .38
    shader.inputs["Roughness"].default_value = .27
    for label,color,power in [("Hot",(1,.18,.004,1),2),("Glare",(1,.78,.24,1),7)]:
        mat = bpy.data.materials.new(label)
        mat.use_nodes = True
        bs = mat.node_tree.nodes.get("Principled BSDF")
        bs.inputs["Emission Color"].default_value = color
        bs.inputs["Emission Strength"].default_value = power
        if label == "Hot":
            mace.data.materials.append(mat)
            for p in mace.data.polygons:
                if p.center.z > .08 and (not final or abs(p.normal.z) < .2):
                    p.material_index = 1
    for side in (-1,1):
        mesh = bpy.data.meshes.new("Glare")
        mesh.from_pydata([(side*x*(.88 if final else 1),-.218,z-(.009 if final else 0)) for x,z in
                          [(.029,.145),(.157,.196),(.135,.128),(.087,.104),(.048,.109)]],[],[(0,1,2,3,4)])
        mesh.materials.append(mat)
        eye = bpy.data.objects.new("Glare",mesh)
        sc.collection.objects.link(eye)
        eye.parent = head
    target = Vector((0,0,1.04))
    for label,pos,color,energy,width in [
        ("Fill",(.8,-2,.65),(1,.73,.55),48,1.8),
        ("Key",(-1,-1.7,3),(1,.83,.62),105,1.2),
        ("Fire",(-1.4,.65,1.7),(1,.29,.04),180,.8),
        ("Ice",(1.4,.2 if final else .5,2.1),(.14,.72,1),220,.7)]:
        light = bpy.data.lights.new(label,"AREA")
        light.color, light.energy, light.size = color,energy,width
        o = bpy.data.objects.new(label,light)
        sc.collection.objects.link(o)
        o.location = pos
        o.rotation_euler = (target-o.location).to_track_quat("-Z","Y").to_euler()
    cam = bpy.data.cameras.new("Icon")
    cam.type,cam.ortho_scale = "ORTHO",1.48
    sc.camera = bpy.data.objects.new("Icon",cam)
    sc.collection.objects.link(sc.camera)
    sc.camera.location = target + Vector((0,-5,0))
    sc.camera.rotation_euler = angles(90,0,0)
    parts._render_to(sc,str(Path(".worker/icon",name+".png").resolve()))

parts.register_ui_styles()
for variant in sys.argv[sys.argv.index("--")+1:]:
    render(variant)
print('AGENT_OK {"rendered":true}')
