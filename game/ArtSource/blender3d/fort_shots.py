"""blender -b fort.blend -P fort_shots.py -- <out> still"""
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]; out = a[0]; sc = bpy.context.scene
def setup(w=1000, h=800, scale=10.2, samples=24):
    sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = samples; sc.view_settings.view_transform = 'Standard'; sc.render.film_transparent = True; sc.render.resolution_x = w; sc.render.resolution_y = h
    sc.world = sc.world or bpy.data.worlds.new('w'); sc.world.use_nodes = True; b = sc.world.node_tree.nodes['Background']; b.inputs[0].default_value = (.80,.86,1,1); b.inputs[1].default_value = .55
    s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sc.collection.objects.link(s); s.data.energy = 3.0; s.data.color = (1,.94,.82); s.data.angle = .12; s.rotation_euler = (math.radians(48), 0, math.radians(-32))
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; c.data.type = 'ORTHO'; c.data.ortho_scale = scale; return c
def cam(c, az, el=26, z=1.75):
    e, t = math.radians(el), math.radians(az); d = Vector((math.sin(t)*math.cos(e), -math.cos(t)*math.cos(e), math.sin(e))); c.location = Vector((0,0,z))+d*20; c.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
if __name__ == '__main__' and a[1] == 'still':
    c = setup()
    for n, z in (('fort_front', 0), ('fort_side', 38)): cam(c, z, 15 if z == 0 else 24); sc.render.filepath = f'{out}/{n}.png'; bpy.ops.render.render(write_still=True)
