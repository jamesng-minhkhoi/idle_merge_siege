"""Shapes, painted materials and baking for the 3D troops (D38).
Bodies are our own shapes; skeleton and movements come from KayKit Adventurers 1.0 (CC0)."""
import bpy, bmesh, math, random
from math import sin, cos, pi, radians
from mathutils import Vector, Matrix, noise

PARTS = []   # (object, {bone: weight} or function(vertex)->{bone: weight})

def _obj(name, bm, mat, bone, smooth=True, bevel=0.0, angle=40):
    me = bpy.data.meshes.new(name); bm.normal_update(); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    me.materials.append(material(mat))
    if bevel:
        m = o.modifiers.new('b', 'BEVEL'); m.width = bevel; m.segments = 1; m.limit_method = 'ANGLE'; m.angle_limit = radians(35)
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
    if smooth: bpy.ops.object.shade_smooth_by_angle(angle=radians(angle))
    o.select_set(False)
    PARTS.append((o, bone)); return o

def lathe(name, prof, mat, bone, seg=16, sx=1, sy=1, at=(0,0,0), rot=None, bevel=0, wob=None, angle=40, cap=True):
    """prof = [(radius, height)], turned round Z."""
    bm = bmesh.new(); rows = []
    for r, z in prof:
        if r < 1e-4: rows.append([bm.verts.new((0,0,z))]); continue
        row = []
        for i in range(seg):
            a = 2*pi*i/seg; k = wob(a, z) if wob else 1
            row.append(bm.verts.new((r*k*sx*cos(a), r*k*sy*sin(a), z)))
        rows.append(row)
    for A, B in zip(rows, rows[1:]):
        for i in range(seg):
            j = (i+1) % seg
            if len(A) == 1 and len(B) == 1: continue
            if len(A) == 1: bm.faces.new((A[0], B[j], B[i]))
            elif len(B) == 1: bm.faces.new((A[i], A[j], B[0]))
            else: bm.faces.new((A[i], A[j], B[j], B[i]))
    if cap:
        for r in (rows[0], rows[-1]):
            if len(r) > 1: bm.faces.new(r)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    M = Matrix.Translation(at) @ (rot if rot else Matrix())
    bm.transform(M); return _obj(name, bm, mat, bone, bevel=bevel, angle=angle)

def ball(name, c, r, mat, bone, seg=14, rings=9, rot=None):
    prof = [(sin(pi*i/rings), -cos(pi*i/rings)) for i in range(rings+1)]
    M = Matrix.Diagonal((*r, 1)); return lathe(name, prof, mat, bone, seg, at=c, rot=(rot @ M) if rot else M, angle=80)

def patch(name, f, nu, nv, thick, mat, bone, bevel=0.0, angle=45, closed=False):
    """f(u,v) in 0..1 gives the outer surface; thickness goes inward."""
    bm = bmesh.new()
    g = [[bm.verts.new(f(i/nu, j/nv)) for j in range(nv+1)] for i in range(nu + (0 if closed else 1))]
    n = len(g)
    for i in range(nu):
        for j in range(nv):
            q = (g[i][j], g[(i+1) % n][j], g[(i+1) % n][j+1], g[i][j+1])
            q = tuple(dict.fromkeys(q))
            if len(q) > 2: bm.faces.new(q)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); bm.normal_update()
    base = list(bm.verts); ns = {v: v.normal.copy() for v in base}; faces = list(bm.faces)
    inner = {v: bm.verts.new(v.co - ns[v]*thick) for v in base}
    edges = [e for e in bm.edges if len(e.link_faces) == 1]
    for e in edges:
        l = e.link_loops[0]; a, b = l.vert, l.link_loop_next.vert
        bm.faces.new((b, a, inner[a], inner[b]))
    for fc in faces: bm.faces.new([inner[v] for v in reversed(fc.verts)])
    return _obj(name, bm, mat, bone, bevel=bevel, angle=angle)

def tube(name, pts, rad, mat, bone, seg=8, flat=1.0, sub=4, up=Vector((1,0,0))):
    """smooth tapered tube through pts; flat squashes it across 'up'."""
    P = [Vector(p) for p in pts]; path = []; R = []
    for i in range(len(P)-1):
        p0, p1, p2, p3 = P[max(i-1,0)], P[i], P[i+1], P[min(i+2,len(P)-1)]
        for k in range(sub):
            t = k/sub
            path.append(.5*((2*p1)+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3)); R.append(rad[i]*(1-t)+rad[i+1]*t)
    path.append(P[-1]); R.append(rad[-1])
    bm = bmesh.new(); rows = []
    for i, p in enumerate(path):
        d = (path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized()
        u = (up - d*up.dot(d)).normalized(); w = d.cross(u)
        rows.append([bm.verts.new(p + (u*cos(2*pi*k/seg)*flat + w*sin(2*pi*k/seg))*R[i]) for k in range(seg)])
    for A, B in zip(rows, rows[1:]):
        for k in range(seg): bm.faces.new((A[k], A[(k+1)%seg], B[(k+1)%seg], B[k]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _obj(name, bm, mat, bone, angle=70)

def solid(name, verts, faces, mat, bone, M=None, bevel=0.0, angle=30):
    bm = bmesh.new(); V = [bm.verts.new(v) for v in verts]
    for f in faces: bm.faces.new([V[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if M: bm.transform(M)
    return _obj(name, bm, mat, bone, bevel=bevel, angle=angle)

def prism(name, outline, y0, y1, mat, bone, M=None, bevel=0.01):
    """outline in X,Z pulled between y0 and y1."""
    n = len(outline); v = [(x,y0,z) for x,z in outline]+[(x,y1,z) for x,z in outline]
    f = [tuple(range(n)), tuple(range(2*n-1,n-1,-1))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]
    return solid(name, v, f, mat, bone, M, bevel)

# ------------------------------------------------------------ painted materials
def lin(h):
    h = h.lstrip('#'); c = [int(h[i:i+2],16)/255 for i in (0,2,4)]
    return tuple(x/12.92 if x <= .04045 else ((x+.055)/1.055)**2.4 for x in c)+(1,)

# name: shadow, middle, light, edge, pattern
PAINT = {
 # colours read from the owner's reference pictures
 'silver': ('#5a6a88','#aab6c8','#e6ecf3','#ffffff','clean'),
 'bsteel': ('#3564a8','#86b2e2','#d6e8fa','#ffffff','clean'),
 'psteel': ('#547eb4','#a8cae9','#ecf4fc','#ffffff','clean'),
 'navy':   ('#10192d','#1c2e54','#2f4975','#5678aa','clean'),
 'capeb':  ('#1646a8','#2f7ce8','#5fa8ff','#9ccbff','clean'),
 'plumeb': ('#0d4fc4','#1f86ff','#62b8ff','#b4deff','strand'),
 'boots':  ('#1f1c26','#3b3743','#57525f','#847d8c','clean'),
 'trim':   ('#a35f14','#e8a233','#ffcf62','#fff0b0','clean'),
 'dark':   ('#120d10','#1d1518','#1d1518','#33272a','clean'),
 'castle': ('#8f7354','#ccb088','#e7d0aa','#f8ebd0','block'),
 'castle2':('#816649','#bea079','#dbc19b','#f0dec0','block'),
 'tile':   ('#742412','#a83f22','#c8502f','#f29058','block'),
 'tile2':  ('#631d10','#96351c','#b64324','#e07f4c','block'),
 'wood':   ('#3a2116','#6b432b','#8a5a3a','#b98352','plank'),
 'pole':   ('#4b2d1a','#80512f','#a8713f','#d8a468','plank'),
 'flag':   ('#8a1c17','#cf3527','#ee5b43','#ffa283','clean'),
 'bush':   ('#284b14','#4f7a22','#769e32','#b0ce5c','clean'),
 'bush2':  ('#426b1a','#6fa02e','#9bc948','#d2ec78','clean'),
 'flame':  ('#f07a12','#ffb52b','#ffe27a','#fffbd0','glow'),
 'flame_o':('#c83c0c','#f06814','#ff9926','#ffc85a','glow'),
 'flame_y':('#ffaa1e','#ffdd44','#fff494','#ffffe0','glow'),
 'steel':  ('#3f3b42','#7d7776','#aaa39c','#efe7da','metal'),
 'steel_d':('#38363d','#6a666b','#8f8a8c','#b9b3ad','metal'),
 'gold':   ('#7a430c','#cf8a1e','#efb53c','#ffe08a','metal'),
 'blue':   ('#0d2c6e','#1a52b4','#3479de','#7db4ff','cloth'),
 'plume':  ('#0f3f9c','#1c68d8','#479aff','#9fd0ff','hair'),
 'leather':('#38221a','#633d2d','#85563f','#b07f5f','leather'),
 'under':  ('#2a201f','#46342f','#5b453d','#75594d','cloth'),
 'skin':   ('#c9825a','#eeb088','#ffcfa8','#ffe0c4','plain'),
 'eye':    ('#1c1210','#2a1a16','#2a1a16','#4a342c','plain'),
 'ice':    ('#3f8cc4','#7cc4ea','#c4ecff','#ffffff','ice'),
 'emblem': ('#2f8fe0','#5cc0ff','#8fdcff','#d4f4ff','plain'),
 'stone':  ('#5d5148','#97897b','#b8aa99','#d9ccb9','stone'),
 'portraitStone': ('#665747','#a4907b','#c3ad96','#edddc8','stone'),
 'soil':   ('#33421a','#4c6424','#5f7a2c','#7d9a3a','grass'),
 'grass':  ('#4b651b','#758f2b','#97b03c','#c3d868','grass'),
 'leaf':   ('#4b7a1f','#7eaf36','#a6d150','#d3ee86','plain'),
}
_mats = {}
def material(name):
    if name in _mats: return _mats[name]
    sh, mid, li, edge, kind = PAINT[name]
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; N = nt.nodes; L = nt.links; N.clear()
    def nd(t, **k):
        n = N.new(t)
        for a, b in k.items(): setattr(n, a, b)
        return n
    def val(s, v): s.default_value = v
    def mix(a, b, f, mode='MIX'):
        n = nd('ShaderNodeMix', data_type='RGBA', blend_type=mode)
        for s, x in ((n.inputs[6], a), (n.inputs[7], b), (n.inputs[0], f)):
            if hasattr(x, 'node'): L.new(x, s)
            else: val(s, x)
        return n.outputs[2]
    def rng(x, a, b, c=0., d=1.):
        n = nd('ShaderNodeMapRange'); L.new(x, n.inputs[0])
        for i, q in enumerate((a, b, c, d)): val(n.inputs[i+1], q)
        return n.outputs[0]
    def mul(a, b):
        n = nd('ShaderNodeMath', operation='MULTIPLY')
        for i, x in enumerate((a, b)):
            if hasattr(x, 'node'): L.new(x, n.inputs[i])
            else: val(n.inputs[i], x)
        return n.outputs[0]
    pos = nd('ShaderNodeTexCoord').outputs['Object']
    def nz(scale, detail=3, stretch=None, dist=0.):
        n = nd('ShaderNodeTexNoise'); val(n.inputs['Scale'], scale); val(n.inputs['Detail'], detail); val(n.inputs['Distortion'], dist)
        if stretch:
            mp = nd('ShaderNodeMapping'); val(mp.inputs['Scale'], stretch); L.new(pos, mp.inputs[0]); L.new(mp.outputs[0], n.inputs[0])
        else: L.new(pos, n.inputs[0])
        return n.outputs[0]
    geo = nd('ShaderNodeNewGeometry'); sep = nd('ShaderNodeSeparateXYZ'); L.new(geo.outputs['Normal'], sep.inputs[0])
    top = rng(sep.outputs[2], -.7, .9)
    S, M, H, E = lin(sh), lin(mid), lin(li), lin(edge)
    col = mix(S, M, rng(top, .08, .62)); col = mix(col, H, rng(top, .60, 1., 0, .85))
    brush = nz(7, 2, dist=1.2); bk = .045 if kind == 'portrait_metal' else (.12 if kind in ('clean', 'strand') else .35); col = mix(col, S, rng(brush, .52, .75, 0, bk)); col = mix(col, H, rng(brush, .46, .28, 0, bk))
    if kind == 'portrait_metal':
        # Smooth, hand-painted warm studio highlights rather than noisy scratch texture.
        dd = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT'); L.new(geo.outputs['Normal'], dd.inputs[0]); val(dd.inputs[1], Vector((.38,-.56,.74)))
        col = mix(col, H, rng(dd.outputs['Value'], .46, .86, 0, .82))
        col = mix(col, E, rng(dd.outputs['Value'], .82, .98, 0, .73))
        # Soft, narrow rim highlights and subtle machine-hammered variation, baked
        # into the atlas so mobile lighting preserves the painted bronze character.
        side = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT')
        L.new(geo.outputs['Normal'], side.inputs[0]); val(side.inputs[1], Vector((-.78,-.24,.58)))
        col = mix(col, H, rng(side.outputs['Value'], .83, .99, 0, .23))
        pat = nz(13, 2, (1.0,1.0,2.8), .18)
        col = mix(col, S, rng(pat,.63,.71,0,.13)); col = mix(col, E, rng(pat,.34,.29,0,.12))
    if kind == 'metal':
        col = mix(col, S, rng(nz(16, 2), .66, .70, 0, .55)); col = mix(col, E, rng(nz(5, 6, (1, 1, 7)), .60, .72, 0, .3))
    if kind == 'cloth': col = mix(col, S, rng(nz(4, 2, (6, 6, .8)), .5, .68, 0, .5)); col = mix(col, H, rng(nz(60, 1), .55, .7, 0, .18))
    if kind == 'hair':
        col = mix(col, S, rng(nz(5, 3, (9, .9, .9)), .5, .62, 0, .8)); col = mix(col, E, rng(nz(6, 3, (10, .8, .8)), .60, .72, 0, .7))
    if kind == 'leather': col = mix(col, S, rng(nz(28, 4), .55, .7, 0, .5)); col = mix(col, E, rng(nz(9, 5), .62, .76, 0, .35))
    if kind in ('stone',): col = mix(col, S, rng(nz(22, 5), .56, .7, 0, .6)); col = mix(col, lin('#8a9a4a'), rng(nz(6, 3), .60, .7, 0, .5))
    if kind == 'grass': col = mix(col, S, rng(nz(38, 2), .5, .62, 0, .7)); col = mix(col, H, rng(nz(46, 2), .56, .68, 0, .8))
    if kind == 'ice':
        v = nd('ShaderNodeTexVoronoi', feature='DISTANCE_TO_EDGE'); val(v.inputs['Scale'], 5.5); L.new(pos, v.inputs[0])
        v2 = nd('ShaderNodeTexVoronoi'); val(v2.inputs['Scale'], 5.5); L.new(pos, v2.inputs[0]); s2 = nd('ShaderNodeSeparateColor'); L.new(v2.outputs['Color'], s2.inputs[0])
        col = mix(col, S, rng(s2.outputs[0], .55, .9, 0, .55)); col = mix(col, E, rng(s2.outputs[1], .6, .9, 0, .5)); col = mix(col, E, rng(v.outputs[0], .035, .0, 0, .75))
    if kind == 'strand': col = mix(col, S, rng(nz(4, 1, (5, .7, .7)), .52, .60, 0, .45)); col = mix(col, E, rng(nz(5, 1, (5, .6, .6)), .60, .68, 0, .45))
    if kind in ('block', 'plank'):
        isl = geo.outputs['Random Per Island']; col = mix(col, S, rng(isl, .55, 1., 0, .14)); col = mix(col, H, rng(isl, .4, 0., 0, .16))
        if kind == 'block': col = mix(col, S, rng(nz(9, 6, dist=.6), .585, .60, 0, .22))
        else: col = mix(col, S, rng(nz(5, 4, (9, 9, .5)), .54, .60, 0, .55))
    if kind in ('clean', 'strand', 'block'):   # painted light from the upper left, as in the pictures
        dd = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT'); L.new(geo.outputs['Normal'], dd.inputs[0]); val(dd.inputs[1], Vector((.38, -.56, .74)))
        col = mix(col, H, rng(dd.outputs['Value'], .55, .85, 0, .55)); col = mix(col, E, rng(dd.outputs['Value'], .90, .955, 0, .55 if kind != 'block' else .15))
    # dark creases, then worn light edges
    ao = nd('ShaderNodeAmbientOcclusion', samples=16); val(ao.inputs['Distance'], .34)
    dark = tuple(a*b for a, b in zip(S[:3], (.42, .36, .48)))+(1,)
    col = mix(dark, col, rng(ao.outputs[1], .10, .92)) if kind not in ('block', 'plank', 'glow', 'portrait_metal') else col
    if kind == 'portrait_metal': col = mix(col, S, rng(ao.outputs[1], .70, .1, 0, .48))
    bv = nd('ShaderNodeBevel', samples=8); val(bv.inputs[0], .016 if kind == 'block' else (.026 if kind != 'plain' else .008))
    d = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT'); L.new(bv.outputs[0], d.inputs[0]); L.new(geo.outputs['Normal'], d.inputs[1])
    wear = mul(rng(d.outputs['Value'], .985, .86), rng(nz(9, 3), .34, .55, .35, 1.)); wear = mul(wear, rng(ao.outputs[1], .45, .8)) if kind not in ('block', 'plank') else wear
    col = mix(col, E, mul(wear, .66 if kind == 'portrait_metal' else (.8 if kind in ('metal', 'stone', 'ice') else .45)))
    em = nd('ShaderNodeEmission'); L.new(col, em.inputs[0]); out = nd('ShaderNodeOutputMaterial'); L.new(em.outputs[0], out.inputs[0])
    _mats[name] = m; return m

# ------------------------------------------------------------ join, weights, bake
def _decimate_to(ob, max_tris, keep_vg=None):
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    def tri_count():
        ob.data.calc_loop_triangles()
        return len(ob.data.loop_triangles)
    has_vg = bool(keep_vg and keep_vg in ob.vertex_groups)
    for attempt in range(5):
        n = tri_count()
        if n <= max_tris:
            break
        use_vg = has_vg and attempt < 2
        m = ob.modifiers.new('dec', 'DECIMATE')
        m.decimate_type = 'COLLAPSE'
        m.use_collapse_triangulate = True
        if use_vg:
            m.vertex_group = keep_vg
            m.invert_vertex_group = True
            m.ratio = max(0.05, min(0.98, (max_tris * 0.96) / n))
        else:
            m.ratio = max(0.05, min(0.98, (max_tris * 0.95) / n))
        bpy.ops.object.modifier_apply(modifier=m.name)
    if keep_vg and keep_vg in ob.vertex_groups:
        ob.vertex_groups.remove(ob.vertex_groups[keep_vg])
    print('DECIMATED', ob.name, tri_count(), '<=', max_tris)

def join(name, rig=None, max_tris=None, protect=None):
    for o, bone in PARTS:
        me = o.data
        for v in me.vertices:
            w = bone(v.co) if callable(bone) else {bone: 1.}
            for b, x in w.items():
                if b and x > 0: (o.vertex_groups.get(b) or o.vertex_groups.new(name=b)).add([v.index], x, 'REPLACE')
        if max_tris and protect and o.name.split('.')[0] in protect:
            vg = o.vertex_groups.get('_ims_keep') or o.vertex_groups.new(name='_ims_keep')
            vg.add(list(range(len(me.vertices))), 1.0, 'REPLACE')
    bpy.ops.object.select_all(action='DESELECT')
    for o, _ in PARTS: o.select_set(True)
    ob = PARTS[0][0]; bpy.context.view_layer.objects.active = ob; bpy.ops.object.join(); ob.name = name; ob.data.name = name
    PARTS.clear()
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.quads_convert_to_tris()
    bpy.ops.object.mode_set(mode='OBJECT')
    if max_tris:
        _decimate_to(ob, max_tris, '_ims_keep' if protect else None)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=radians(60), island_margin=.004, area_weight=.3); bpy.ops.object.mode_set(mode='OBJECT')
    if rig:
        ob.parent = rig; ob.modifiers.new('rig', 'ARMATURE').object = rig
    ob.select_set(False); return ob

def outline(ob, width=.016, colour='#2a1c22'):
    """dark line round the shape: a flipped shell, which the phone can draw the same way"""
    m = bpy.data.materials.get('Outline')
    if not m:
        m = bpy.data.materials.new('Outline'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
        e = nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = lin(colour); o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(e.outputs[0], o.inputs[0])
        m.use_backface_culling = True; m.use_backface_culling_shadow = True
    ob.data.materials.append(m); s = ob.modifiers.new('line', 'SOLIDIFY'); s.thickness = width; s.offset = 1; s.use_flip_normals = True; s.use_rim = False; s.material_offset = 1

def bake(ob, path, size=1024, samples=32):
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = samples
    try:
        p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices()
        for d in p.devices: d.use = True
        sc.cycles.device = 'GPU'
    except Exception as e: print('CPU', e)
    img = bpy.data.images.new(ob.name+'_tex', size, size)
    for m in ob.data.materials:
        n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = img; m.node_tree.nodes.active = n
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.bake(type='EMIT', margin=6); img.filepath_raw = path; img.file_format = 'PNG'; img.save()
    m = bpy.data.materials.new(ob.name+'_mat'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = img; nt.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .48
    ob.data.materials.clear(); ob.data.materials.append(m)
    for p in ob.data.polygons: p.material_index = 0
    return m
