"""Pictures for review. blender -b x.blend -P shots.py -- <out> still|<action> [frames]"""
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]; out, mode = a[0], a[1]; sc = bpy.context.scene
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 24; sc.view_settings.view_transform = 'Standard'; sc.render.film_transparent = True
sc.world = sc.world or bpy.data.worlds.new('w'); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.80,.86,1,1); sc.world.node_tree.nodes['Background'].inputs[1].default_value = .55
s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sc.collection.objects.link(s); s.data.energy = 3.0; s.data.color = (1,.94,.82); s.data.angle = .15; s.rotation_euler = (math.radians(48), 0, math.radians(-32))
c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; c.data.type = 'ORTHO'; c.data.ortho_scale = 2.95
def cam(az, el=18, z=1.10):
    e, t = math.radians(el), math.radians(az); d = Vector((math.sin(t)*math.cos(e), -math.cos(t)*math.cos(e), math.sin(e))); c.location = Vector((0,0,z))+d*10; c.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
def act(n):
    rig.animation_data_create(); rig.animation_data.action = bpy.data.actions[n]
    if hasattr(rig.animation_data, 'action_slot') and bpy.data.actions[n].slots: rig.animation_data.action_slot = bpy.data.actions[n].slots[0]
    return bpy.data.actions[n].frame_range
if mode == 'still':
    sc.render.resolution_x = sc.render.resolution_y = int(a[2]) if len(a) > 2 else 700; act(a[3] if len(a) > 3 else 'IMS_Stance'); sc.frame_set(8)
    for n, z in (('front34', 32), ('front', 0), ('side', 90), ('back', 205)): cam(z); sc.render.filepath = f'{out}/{n}.png'; bpy.ops.render.render(write_still=True)
elif mode == 'turn':
    sc.render.resolution_x = sc.render.resolution_y = 480; act('IMS_Stance'); sc.frame_set(8); c.data.ortho_scale = 3.7
    for i in range(30): cam(32-i*12); sc.render.filepath = f'{out}/turn_{i:03d}.png'; bpy.ops.render.render(write_still=True)
else:
    sc.render.resolution_x = sc.render.resolution_y = 480; f0, f1 = act(mode); cam(32); c.data.ortho_scale = 3.7
    for i, f in enumerate(range(int(f0), int(f1)+1, 2)): sc.frame_set(f); sc.render.filepath = f'{out}/{mode}_{i:03d}.png'; bpy.ops.render.render(write_still=True)
