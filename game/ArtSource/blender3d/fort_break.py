"""Real collapse: every stone is a rigid body. blender -b fort.blend -P fort_break.py -- <out> [first last step]"""
import bpy, sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils import Vector
import fort_shots as fs
random.seed(2); sc = bpy.context.scene; END = 190; sc.frame_end = END; sc.render.fps = 30
bpy.ops.rigidbody.world_add(); w = sc.rigidbody_world; w.substeps_per_frame = 12; w.solver_iterations = 20; w.point_cache.frame_end = END; w.time_scale = 1.0
col = bpy.data.collections.new('rb'); sc.collection.children.link(col); w.collection = col
def body(o, kind, shape='CONVEX_HULL'):
    col.objects.link(o); r = o.rigid_body; r.type = kind; r.collision_shape = shape; r.friction = .75; r.restitution = .08; r.use_margin = True; r.collision_margin = .001; return r
def rel(o):   # when each stone lets go, by which hit reaches it
    g, c = o['group'], o.location
    if g in ('still', 'flame'): return None
    if g.startswith('tl_') or (g == 'tl' and c.z > .95): return 24
    if g.startswith('door'): return 64
    if g in ('arch',) and c.z > 1.0: return 104
    if g == 'gate' and c.z > 1.75 - .5*(c.x > 0): return 104
    if g.startswith('keep') and (g != 'keep' or c.z > 1.0): return 104
    return None
def hide(o, at):
    for h, fr in ((False,1),(True,at)): o.hide_render = h; o.keyframe_insert('hide_render', frame=fr)
for o in [o for o in bpy.data.objects if o.type == 'MESH']:
    f = rel(o); fill = o['mat'] == 'dark'
    if o['group'] in ('still', 'flame'):
        if fill: hide(o, 104)
        continue
    if fill:
        if f: hide(o, f)
        continue
    # the physics uses a slightly smaller copy, so neighbours rest without pushing each other apart
    k = .80 if '_roof' in o['group'] else .90; me = o.data.copy(); me.transform(__import__('mathutils').Matrix.Scale(k, 4)); p = bpy.data.objects.new('p'+o.name, me); p.location = o.location; sc.collection.objects.link(p); p.hide_render = True
    r = body(p, 'ACTIVE'); r.mass = max(.05, o.dimensions.x*o.dimensions.y*o.dimensions.z*20); r.linear_damping = .12; r.angular_damping = .3; r.kinematic = True; p.keyframe_insert('rigid_body.kinematic', frame=1)
    if f: p.keyframe_insert('rigid_body.kinematic', frame=f-1); r.kinematic = False; p.keyframe_insert('rigid_body.kinematic', frame=f)
    o.parent = p; o.location = (0,0,0)
# the island is the floor: what misses it falls out of sight
bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=1, depth=1, location=(0,-.35,-.54)); g = bpy.context.object; bpy.ops.object.transform_apply(location=False); g.scale = (4.5,2.52,1); g.hide_render = True; body(g, 'PASSIVE', 'CONVEX_HULL')
def flat(name, c, a=1):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c,1); b.inputs['Roughness'].default_value = 1; b.inputs['Emission Color'].default_value = (*c,1); b.inputs['Emission Strength'].default_value = a; return m
ice, dust = flat('ice', (.25,.65,1), .7), flat('dust', (.52,.40,.27), .22)
def hit(f, a, b, r, puffs=11):
    """a frost bolt that flies from a to b and pushes through"""
    a, b = Vector(a), Vector(b); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=r, location=a); o = bpy.context.object; o.data.materials.append(ice); rb = body(o, 'ACTIVE', 'SPHERE'); rb.kinematic = True
    for fr, p, s in ((1,a,1), (f-13,a,1), (f,b,1), (f+7, b+(b-a).normalized()*.55, 1), (f+8,(0,0,-9),1)): o.location = p; o.keyframe_insert('location', frame=fr)
    for hide, fr in ((True,1),(False,f-13),(True,f+2)): o.hide_render = hide; o.keyframe_insert('hide_render', frame=fr)
    for i in range(puffs):
        t = i*2.4; bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=.30+.16*random.random(), location=b); p = bpy.context.object; bpy.ops.object.shade_smooth(); p.data.materials.append(dust); d = Vector((math.cos(t), -.35, .5*math.sin(t)+.15))
        for fr, s, k in ((f-1,0,0), (f+4,1,.6), (f+14,.8,1.05), (f+26,0,1.3)): p.scale = (s,)*3; p.location = b+d*k; p.keyframe_insert('scale', frame=fr); p.keyframe_insert('location', frame=fr)
hit(24, (-3.4,-5.5,1.6), (-2.5,-.40,1.75), .26)
hit(64, (.5,-5.5,.9), (0,-.55,.80), .36)
hit(104, (-.8,-5.5,2.2), (-.25,.05,2.25), .36, 14); hit(108, (1.4,-5.5,1.6), (.55,-.45,1.75), .30)
for fc in [o for o in bpy.data.objects if o.animation_data and o.type == 'MESH' and o.rigid_body and o.rigid_body.collision_shape == 'SPHERE']:
    for c in fc.animation_data.action.layers[0].strips[0].channelbags[0].fcurves:
        for k in c.keyframe_points: k.interpolation = 'LINEAR'
bpy.ops.object.select_all(action='DESELECT'); bpy.ops.ptcache.bake_all(bake=True)
a = sys.argv[sys.argv.index('--')+1:]; bpy.ops.wm.save_as_mainfile(filepath=a[0]+'/fort_break.blend'); print('BAKED')
