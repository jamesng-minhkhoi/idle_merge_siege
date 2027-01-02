"""Export IMS3D v1 binary files for Unity.
Usage:
  blender -b <ice_knight.blend> -P export_ims3d.py -- unit <UnitId> <outdir>
  blender -b <fort_break.blend> -P export_ims3d.py -- fort <outdir>
  blender -b <field.blend> -P export_ims3d.py -- field <outdir>
  blender -b <field.blend> -P export_ims3d.py -- field_shots <outdir>
"""
import bpy
import os
import sys
import struct
import json
import math
import shutil
from mathutils import Vector

VERSION = 1

UNIT_CLIPS = (
    ('Stance', 'IMS_Stance', 1),
    ('Walk', 'Walking_A', 1),
    ('Attack', '1H_Melee_Attack_Slice_Diagonal', 0),
    ('Hit', 'Hit_A', 0),
    ('Fall', 'Death_A', 0),
)

FORT_HITS = (
    (24, 'Tower', 'Break1'),
    (64, 'Doors', 'Break2'),
    (104, 'Keep', 'Break3'),
)


MIRROR = False   # troops only: flips left and right so the weapon is seen in the hand of the approved picture

# Portrait comparison at equal pedestal width: shape/height ratios measured on actual Unity
# candidate and approved original. Preserve the board pedestal footprint, rig rotations,
# animation timings and the root transform. Scale body vertices and child-local translations
# together; only separately textured, portrait-rebuilt units opt into this export transform.
PORTRAIT_BODY_SCALE = {'E02': .79, 'G01': .77}

def approved_portrait_base(unit_id, sc):
    return unit_id in PORTRAIT_BODY_SCALE and sc.get('ims_base_tex') == 'Base_' + unit_id


def portrait_body_scale(unit_id, sc, bones, meshes, clips):
    # Only approved portrait assets opt into separate base and body scaling.
    if not approved_portrait_base(unit_id, sc): return bones, meshes, clips
    factor = PORTRAIT_BODY_SCALE[unit_id]
    def scaled(p): return tuple(v * factor for v in p)
    assert len(bones) > 1 and bones[0][0] == 'root' and all(abs(v) < 1e-5 for v in bones[0][2])
    rest = [(name, parent, scaled(pos) if parent >= 0 else pos, quat) for name,parent,pos,quat in bones]
    body = dict(meshes[0]); assert body['name'] == 'Body' and meshes[1]['name'] == 'Base'
    body['verts'] = [(scaled(pos), norm, uv, ids, weights) for pos,norm,uv,ids,weights in body['verts']]
    animation = [(name, loop, fps, frames, [(idx, [(scaled(pos) if bones[idx][1] >= 0 else pos, rot)
         for pos,rot in samples]) for idx,samples in tracks]) for name,loop,fps,frames,tracks in clips]
    print(f'PORTRAIT_BODY_SCALE {unit_id} {factor}: body + child transforms, unchanged base and root')
    return rest, [body, meshes[1]], animation


def bpos(v):
    """Blender (x, y, z) -> Unity (x, z, y)."""
    return (float(-v.x if MIRROR else v.x), float(v.z), float(v.y))


def bquat(q):
    """Blender quaternion (w, x, y, z) -> Unity (x, y, z, w) = (-x, -z, -y, w)."""
    q = q.normalized()
    if MIRROR:
        return (float(-q.x), float(q.z), float(q.y), float(q.w))
    return (float(-q.x), float(-q.z), float(-q.y), float(q.w))


def w_str(f, s):
    b = s.encode('utf-8')
    f.write(struct.pack('<H', len(b)))
    f.write(b)


def align_quat(q, prev_q):
    if prev_q is not None and (prev_q[0]*q[0] + prev_q[1]*q[1] + prev_q[2]*q[2] + prev_q[3]*q[3]) < 0.0:
        return (-q[0], -q[1], -q[2], -q[3])
    return q


def build_mesh(name, tex_name, outline_flag, items):
    """items = list of (obj, model_matrix, weight_fn(vert) -> (bones4, weights4))."""
    verts = []
    indices = []
    vmap = {}
    for ob, mw, weight_fn in items:
        me = ob.data
        me.calc_loop_triangles()
        uv_layer = me.uv_layers.active
        uv_data = uv_layer.data if uv_layer else None
        has_cn = hasattr(me, 'corner_normals') and len(me.corner_normals) == len(me.loops)
        nm = mw.to_3x3().inverted_safe().transposed()
        v_pos = [bpos(mw @ v.co) for v in me.vertices]
        v_wts = [weight_fn(v) for v in me.vertices]
        oid = id(ob)
        for tri in me.loop_triangles:
            tri_idx = []
            for li, vi in zip(tri.loops, tri.vertices):
                pos_u = v_pos[vi]
                n_b = nm @ (me.corner_normals[li].vector if has_cn else me.vertices[vi].normal)
                if n_b.length_squared > 1e-12:
                    n_b.normalize()
                else:
                    n_b = Vector((0.0, 0.0, 1.0))
                norm_u = bpos(n_b)
                if uv_data is not None:
                    uv_raw = uv_data[li].uv
                    uv = (float(uv_raw[0]), float(uv_raw[1]))
                else:
                    uv = (0.0, 0.0)
                key = (oid, vi, round(norm_u[0], 4), round(norm_u[1], 4), round(norm_u[2], 4), round(uv[0], 5), round(uv[1], 5))
                idx = vmap.get(key)
                if idx is None:
                    bones4, weights4 = v_wts[vi]
                    idx = len(verts)
                    vmap[key] = idx
                    verts.append((pos_u, norm_u, uv, bones4, weights4))
                tri_idx.append(idx)
            # Reverse winding for Unity left-handed space
            indices.extend(tri_idx if MIRROR else (tri_idx[0], tri_idx[2], tri_idx[1]))
    return {
        'name': name,
        'texture': tex_name,
        'outline': 1 if outline_flag else 0,
        'verts': verts,
        'indices': indices,
    }


def write_ims3d(path, bones, meshes, clips):
    """
    bones: list of (name, parent_idx, pos_u3, rot_u4)
    meshes: list of dicts from build_mesh()
    clips: list of (name, loop_byte, fps, frame_count, tracks) where tracks = [(bone_idx, [(pos_u3, rot_u4), ...])]
    """
    with open(path, 'wb') as f:
        f.write(b'IMS3')
        f.write(struct.pack('<i', VERSION))
        f.write(struct.pack('<i', len(bones)))
        for bname, parent_idx, pos_u, rot_u in bones:
            w_str(f, bname)
            f.write(struct.pack('<i3f4f', parent_idx, pos_u[0], pos_u[1], pos_u[2], rot_u[0], rot_u[1], rot_u[2], rot_u[3]))
        f.write(struct.pack('<i', len(meshes)))
        for m in meshes:
            w_str(f, m['name'])
            w_str(f, m['texture'])
            f.write(struct.pack('<Bi', m['outline'], len(m['verts'])))
            for pos_u, norm_u, uv, b4, w4 in m['verts']:
                f.write(struct.pack(
                    '<3f3f2f4H4f',
                    pos_u[0], pos_u[1], pos_u[2],
                    norm_u[0], norm_u[1], norm_u[2],
                    uv[0], uv[1],
                    b4[0], b4[1], b4[2], b4[3],
                    w4[0], w4[1], w4[2], w4[3],
                ))
            inds = m['indices']
            f.write(struct.pack('<i', len(inds)))
            if inds:
                f.write(struct.pack(f'<{len(inds)}i', *inds))
        f.write(struct.pack('<i', len(clips)))
        for cname, loop_flag, fps, frame_count, tracks in clips:
            w_str(f, cname)
            f.write(struct.pack('<Bfi', 1 if loop_flag else 0, float(fps), int(frame_count)))
            f.write(struct.pack('<i', len(tracks)))
            for bone_idx, samples in tracks:
                assert len(samples) == frame_count, f'{cname} bone {bone_idx}: {len(samples)} != {frame_count}'
                f.write(struct.pack('<i', int(bone_idx)))
                for pos_u, rot_u in samples:
                    f.write(struct.pack('<3f4f', pos_u[0], pos_u[1], pos_u[2], rot_u[0], rot_u[1], rot_u[2], rot_u[3]))
    size = os.path.getsize(path)
    total_tris = sum(len(m['indices']) // 3 for m in meshes)
    total_verts = sum(len(m['verts']) for m in meshes)
    print(f'IMS3D {path}: {size} bytes | bones={len(bones)} verts={total_verts} tris={total_tris} clips={len(clips)}')
    for m in meshes:
        print(f'  mesh {m["name"]} tex={m["texture"]} outline={m["outline"]} verts={len(m["verts"])} tris={len(m["indices"]) // 3}')
    for cname, loop_flag, fps, frame_count, tracks in clips:
        print(f'  clip {cname} loop={loop_flag} fps={fps:g} frames={frame_count} tracks={len(tracks)}')


def copy_texture(blend_dir, src_name, dst_name, outdir, fallback_obj=None):
    dst = os.path.join(outdir, dst_name)
    for cand in (os.path.join(blend_dir, src_name), os.path.join(blend_dir, dst_name)):
        if os.path.isfile(cand):
            if os.path.abspath(cand) != os.path.abspath(dst):
                shutil.copy2(cand, dst)
            print(f'TEX {dst}: {os.path.getsize(dst)} bytes')
            return
    if fallback_obj is not None and fallback_obj.data.materials:
        for m in fallback_obj.data.materials:
            if m and m.use_nodes:
                for n in m.node_tree.nodes:
                    if n.type == 'TEX_IMAGE' and n.image is not None:
                        n.image.filepath_raw = dst
                        n.image.file_format = 'PNG'
                        n.image.save()
                        print(f'TEX {dst}: {os.path.getsize(dst)} bytes (extracted)')
                        return
    print(f'WARN: texture not found for {dst_name} (checked {src_name})')


def assign_action(rig, action):
    ad = rig.animation_data or rig.animation_data_create()
    for pb in rig.pose.bones:
        pb.matrix_basis.identity()
    ad.action = action
    if hasattr(ad, 'action_slot') and getattr(action, 'slots', None):
        slot = next((s for s in action.slots if getattr(s, 'target_id_type', 'OBJECT') == 'OBJECT'), action.slots[0])
        ad.action_slot = slot


def export_unit(unit_id, outdir):
    os.makedirs(outdir, exist_ok=True)
    global MIRROR
    sc = bpy.context.scene
    MIRROR = bool(sc.get('ims_mirror', unit_id == 'F01'))
    own_clips = json.loads(sc.get('ims_clips', '{}'))
    blend_dir = os.path.dirname(os.path.abspath(bpy.data.filepath)) if bpy.data.filepath else os.getcwd()

    rig = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
    if rig is None:
        raise RuntimeError('No armature found in unit blend file')
    knight = bpy.data.objects.get('IceKnight') or bpy.data.objects.get('Body')
    if knight is None:
        knight = next((o for o in bpy.data.objects if o.type == 'MESH' and (o.parent == rig or any(m.type == 'ARMATURE' for m in o.modifiers))), None)
    base = bpy.data.objects.get('Base')
    if knight is None or base is None:
        raise RuntimeError('Expected knight and Base mesh objects in unit blend file')

    # Read rest transforms without pose deformation or Solidify outline
    old_pose = rig.data.pose_position
    rig.data.pose_position = 'REST'
    bpy.context.view_layer.update()

    rig_mw = rig.matrix_world.copy()
    knight_mw = knight.matrix_world.copy()
    base_mw = base.matrix_world.copy()

    # Collect bones carrying non-zero weights on knight + ancestors
    arm_names = {b.name for b in rig.data.bones}
    vg_to_bone = {vg.index: vg.name for vg in knight.vertex_groups if vg.name in arm_names}
    used = set()
    for v in knight.data.vertices:
        for g in v.groups:
            if g.weight > 1e-6 and g.group in vg_to_bone:
                used.add(vg_to_bone[g.group])
    stack = list(used)
    while stack:
        b = rig.data.bones[stack.pop()]
        if b.parent and b.parent.name not in used:
            used.add(b.parent.name)
            stack.append(b.parent.name)
    has_arm_root = 'root' in rig.data.bones
    if has_arm_root:
        used.add('root')

    ordered = []
    def visit(b):
        if b.name in used:
            ordered.append(b.name)
        for ch in b.children:
            visit(ch)
    for b in rig.data.bones:
        if b.parent is None:
            visit(b)

    synth_root = not has_arm_root
    bones = []
    bone_src = []
    name_to_idx = {}
    if synth_root:
        bones.append(('root', -1, (0.0, 0.0, 0.0), (0.0, 0.0, 0.0, 1.0)))
        bone_src.append(None)
        name_to_idx['root'] = 0

    model_rest = {}
    for bname in ordered:
        b = rig.data.bones[bname]
        m = rig_mw @ b.matrix_local
        b_pos = m.to_translation()
        b_rot = m.to_quaternion().normalized()
        model_rest[bname] = (b_pos, b_rot)
        p_name = b.parent.name if (b.parent and b.parent.name in name_to_idx) else ('root' if synth_root else None)
        p_idx = name_to_idx[p_name] if p_name is not None else -1
        if p_name is not None and p_name in model_rest:
            p_pos, p_rot = model_rest[p_name]
            l_pos = p_rot.inverted() @ (b_pos - p_pos)
            l_rot = (p_rot.inverted() @ b_rot).normalized()
        else:
            l_pos = b_pos
            l_rot = b_rot
        name_to_idx[bname] = len(bones)
        bones.append((bname, p_idx, bpos(l_pos), bquat(l_rot)))
        bone_src.append(bname)

    root_idx = name_to_idx['root']

    def knight_weights(v):
        ws = []
        for g in v.groups:
            if g.weight > 1e-6 and g.group in vg_to_bone:
                bname = vg_to_bone[g.group]
                if bname in name_to_idx:
                    ws.append((name_to_idx[bname], float(g.weight)))
        ws.sort(key=lambda x: -x[1])
        ws = ws[:4]
        total = sum(w for _, w in ws)
        if total <= 1e-6:
            return ((root_idx, 0, 0, 0), (1.0, 0.0, 0.0, 0.0))
        ws = [(bi, w / total) for bi, w in ws]
        while len(ws) < 4:
            ws.append((0, 0.0))
        return (tuple(bi for bi, _ in ws), tuple(w for _, w in ws))

    def base_weights(_v):
        return ((root_idx, 0, 0, 0), (1.0, 0.0, 0.0, 0.0))

    # Do NOT apply Solidify modifiers: encode outline byte instead
    body_outline = any(m.type == 'SOLIDIFY' for m in knight.modifiers)
    base_outline = any(m.type == 'SOLIDIFY' for m in base.modifiers)

    meshes = [
        build_mesh('Body', unit_id, body_outline, [(knight, knight_mw, knight_weights)]),
        build_mesh('Base', 'Base_' + unit_id if approved_portrait_base(unit_id, sc) else 'Base', base_outline, [(base, base_mw, base_weights)]),
    ]

    # Sample clips at 30 fps by time in local bone space
    rig.data.pose_position = 'POSE'
    scene_fps = sc.render.fps / (sc.render.fps_base or 1.0)
    out_fps = 30.0
    clips = []
    for clip_name, action_name, loop_flag in UNIT_CLIPS:
        action_name = own_clips.get(clip_name, action_name)
        action = bpy.data.actions.get(action_name)
        if action is None:
            avail = ', '.join(sorted(a.name for a in bpy.data.actions))
            raise RuntimeError(f'Missing action {action_name} (available: {avail})')
        assign_action(rig, action)
        f0, f1 = float(action.frame_range[0]), float(action.frame_range[1])
        duration = max(0.0, (f1 - f0) / scene_fps)
        frame_count = max(1, int(round(duration * out_fps)) + 1)
        sampled = []
        for k in range(frame_count):
            t = min(duration, k / out_fps)
            f = f0 + t * scene_fps
            f_int = int(math.floor(f))
            sub = f - f_int
            if sub >= 1.0:
                f_int += 1
                sub = 0.0
            sc.frame_set(f_int, subframe=sub)
            bpy.context.view_layer.update()
            frame_model = {}
            frame_local = {}
            for idx, src_name in enumerate(bone_src):
                if src_name is None:
                    continue
                pb = rig.pose.bones[src_name]
                m = rig_mw @ pb.matrix
                b_pos = m.to_translation()
                b_rot = m.to_quaternion().normalized()
                frame_model[idx] = (b_pos, b_rot)
                p_idx = bones[idx][1]
                if p_idx >= 0 and p_idx in frame_model:
                    p_pos, p_rot = frame_model[p_idx]
                    l_pos = p_rot.inverted() @ (b_pos - p_pos)
                    l_rot = (p_rot.inverted() @ b_rot).normalized()
                else:
                    l_pos = b_pos
                    l_rot = b_rot
                frame_local[idx] = (bpos(l_pos), bquat(l_rot))
            sampled.append(frame_local)
        tracks = []
        for idx, src_name in enumerate(bone_src):
            if src_name is None:
                continue
            samples = []
            prev_q = None
            for frame_local in sampled:
                pos_u, rot_u = frame_local[idx]
                rot_u = align_quat(rot_u, prev_q)
                prev_q = rot_u
                samples.append((pos_u, rot_u))
            tracks.append((idx, samples))
        clips.append((clip_name, loop_flag, out_fps, frame_count, tracks))

    rig.data.pose_position = old_pose
    bpy.context.view_layer.update()

    out_path = os.path.join(outdir, f'{unit_id}.bytes')
    bones, meshes, clips = portrait_body_scale(unit_id, sc, bones, meshes, clips)
    write_ims3d(out_path, bones, meshes, clips)
    copy_texture(blend_dir, sc.get('ims_tex', 'IceKnight.png'), f'{unit_id}.png', outdir, knight)
    base_texture = 'Base_' + unit_id + '.png' if approved_portrait_base(unit_id, sc) else 'Base.png'
    copy_texture(blend_dir, base_texture, base_texture, outdir, base)


def fort_rel(o, c):
    g = o['group']
    if g in ('still', 'flame'):
        return None
    if g.startswith('tl_') or (g == 'tl' and c.z > .95):
        return 24
    if g.startswith('door'):
        return 64
    if g in ('arch',) and c.z > 1.0:
        return 104
    if g == 'gate' and c.z > 2.0 - .75 * (c.x > 0):
        return 104
    if g.startswith('keep') and (g != 'keep' or c.z > 1.0):
        return 104
    return None


def export_fort(outdir):
    os.makedirs(outdir, exist_ok=True)
    sc = bpy.context.scene
    blend_dir = os.path.dirname(os.path.abspath(bpy.data.filepath)) if bpy.data.filepath else os.getcwd()

    # Start from frame 1 so whole fort rest transforms match the beginning of the physics cache
    sc.frame_set(1)
    bpy.context.view_layer.update()

    pieces = sorted(
        (o for o in bpy.data.objects if o.type == 'MESH' and 'group' in o and 'mat' in o),
        key=lambda o: o.name,
    )
    if not pieces:
        raise RuntimeError('No fort piece meshes found (expected objects with group/mat properties)')

    piece_hit = {}
    piece_dark = {}
    rest_mw = {}
    rest_u = {}
    moving_objs = []
    bones = [('root', -1, (0.0, 0.0, 0.0), (0.0, 0.0, 0.0, 1.0))]
    bone_idx_by_name = {}
    mesh_items = {'Still': [], 'Tower': [], 'Doors': [], 'Keep': []}
    hit_to_mesh = {rel_f: mname for rel_f, mname, _ in FORT_HITS}

    for o in pieces:
        mw1 = o.matrix_world.copy()
        c = mw1.translation.copy()
        is_dark = (o['mat'] == 'dark')
        has_proxy = (o.parent is not None and o.parent.name.startswith('p'))
        if o['group'] in ('still', 'flame'):
            hit = 104 if is_dark else None
        elif is_dark:
            hit = fort_rel(o, c)
        elif has_proxy:
            hit = fort_rel(o, c)
        else:
            hit = None
        piece_hit[o.name] = hit
        piece_dark[o.name] = is_dark
        rest_mw[o.name] = mw1
        if hit is None:
            mesh_items['Still'].append((o, mw1, lambda _v: ((0, 0, 0, 0), (1.0, 0.0, 0.0, 0.0))))
        else:
            pos_u = bpos(mw1.to_translation())
            rot_u = bquat(mw1.to_quaternion().normalized())
            rest_u[o.name] = (pos_u, rot_u)
            bidx = len(bones)
            bone_idx_by_name[o.name] = bidx
            bones.append((o.name, 0, pos_u, rot_u))
            mesh_items[hit_to_mesh[hit]].append((o, mw1, lambda _v, bi=bidx: ((bi, 0, 0, 0), (1.0, 0.0, 0.0, 0.0))))
            if not is_dark:
                moving_objs.append(o)

    # Step frames 1..end in order to read the baked rigid-body cache accurately
    end_frame = int(sc.frame_end)
    rec = {o.name: {} for o in moving_objs}
    for fr in range(1, end_frame + 1):
        sc.frame_set(fr)
        bpy.context.view_layer.update()
        for o in moving_objs:
            mw = o.matrix_world
            rec[o.name][fr] = (mw.to_translation().copy(), mw.to_quaternion().normalized())

    def sample_rec(name, f):
        data = rec[name]
        if f <= 1.0:
            return data[1]
        if f >= end_frame:
            return data[end_frame]
        f0 = int(math.floor(f))
        f1 = min(end_frame, f0 + 1)
        t = f - f0
        if t <= 1e-6 or f0 == f1:
            return data[f0]
        p0, q0 = data[f0]
        p1, q1 = data[f1]
        return (p0.lerp(p1, t), q0.slerp(q1, t).normalized())

    meshes = [
        build_mesh(mname, 'Fort', False, mesh_items[mname])
        for mname in ('Still', 'Tower', 'Doors', 'Keep')
        if mesh_items[mname]
    ]

    scene_fps = sc.render.fps / (sc.render.fps_base or 1.0)
    out_fps = 15.0
    clips = []
    for rel_f, _mesh_name, clip_name in FORT_HITS:
        f_start = rel_f - 1
        f_end = rel_f + 85
        duration = max(0.0, (f_end - f_start) / scene_fps)
        frame_count = max(1, int(round(duration * out_fps)) + 1)
        tracks = []
        for o in pieces:
            if piece_hit[o.name] != rel_f:
                continue
            bidx = bone_idx_by_name[o.name]
            is_dark = piece_dark[o.name]
            rp, rq = rest_u[o.name]
            samples = []
            prev_q = None
            for k in range(frame_count):
                f = min(float(f_end), f_start + (k / out_fps) * scene_fps)
                if is_dark:
                    if f <= rel_f:
                        pos_u, rot_u = rp, rq
                    else:
                        pos_u, rot_u = (rp[0], -50.0, rp[2]), rq
                else:
                    pb, qb = sample_rec(o.name, f)
                    pos_u = bpos(pb)
                    if pos_u[1] < -50.0:
                        pos_u = (pos_u[0], -50.0, pos_u[2])
                    rot_u = bquat(qb)
                rot_u = align_quat(rot_u, prev_q)
                prev_q = rot_u
                samples.append((pos_u, rot_u))
            tracks.append((bidx, samples))
        clips.append((clip_name, 0, out_fps, frame_count, tracks))

    out_path = os.path.join(outdir, 'Fort.bytes')
    write_ims3d(out_path, bones, meshes, clips)
    copy_texture(blend_dir, 'Fort.png', 'Fort.png', outdir, pieces[0])


def export_field(outdir):
    os.makedirs(outdir, exist_ok=True)
    blend_dir = os.path.dirname(os.path.abspath(bpy.data.filepath)) if bpy.data.filepath else os.getcwd()
    req = (
        ('Scene', 26000),
        ('TileEnemy', 300),
        ('TilePlayer', 300),
        ('TileReserve', 300),
    )
    objs = []
    meshes = []
    one_bone = lambda _v: ((0, 0, 0, 0), (1.0, 0.0, 0.0, 0.0))
    for mname, max_tris in req:
        ob = bpy.data.objects.get(mname)
        if ob is None or ob.type != 'MESH':
            raise RuntimeError(f'Missing required field mesh: {mname}')
        ob.data.calc_loop_triangles()
        ntris = len(ob.data.loop_triangles)
        if ntris > max_tris:
            raise RuntimeError(f'Mesh {mname} exceeds budget: {ntris} > {max_tris}')
        objs.append(ob)
        meshes.append(build_mesh(mname, 'Field', False, [(ob, ob.matrix_world.copy(), one_bone)]))
    bones = [('root', -1, (0.0, 0.0, 0.0), (0.0, 0.0, 0.0, 1.0))]
    out_path = os.path.join(outdir, 'Field.bytes')
    write_ims3d(out_path, bones, meshes, [])
    copy_texture(blend_dir, 'Field.png', 'Field.png', outdir, objs[0])


def field_shots(outdir):
    os.makedirs(outdir, exist_ok=True)
    sc = bpy.context.scene
    scene_ob = bpy.data.objects.get('Scene')
    t_enemy = bpy.data.objects.get('TileEnemy')
    t_player = bpy.data.objects.get('TilePlayer')
    t_reserve = bpy.data.objects.get('TileReserve')
    if not all((scene_ob, t_enemy, t_player, t_reserve)):
        raise RuntimeError('Expected Scene, TileEnemy, TilePlayer, TileReserve in field.blend')

    # Hide standalone origin tiles while placing temporary cell instances for shots
    temp_objs = []
    saved_hide = {}
    for ob in (t_enemy, t_player, t_reserve):
        saved_hide[ob.name] = ob.hide_render
        ob.hide_render = True

    cell_xs = (-2.07, -0.69, 0.69, 2.07)
    for y in (2.85, 1.45):
        for x in cell_xs:
            inst = bpy.data.objects.new(f'_shot_e_{x}_{y}', t_enemy.data)
            inst.location = (x, y, 0.0)
            bpy.context.collection.objects.link(inst)
            temp_objs.append(inst)
    for y in (-1.45, -2.85):
        for x in cell_xs:
            inst = bpy.data.objects.new(f'_shot_p_{x}_{y}', t_player.data)
            inst.location = (x, y, 0.0)
            bpy.context.collection.objects.link(inst)
            temp_objs.append(inst)

    # Render settings: Cycles CPU/GPU fallback, Standard color transform for true painted colors
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = 24
    try:
        prefs = bpy.context.preferences.addons['cycles'].preferences
        prefs.compute_device_type = 'METAL'
        prefs.get_devices()
        for d in prefs.devices:
            d.use = True
        sc.cycles.device = 'GPU'
    except Exception as e:
        print('CPU', e)
    sc.view_settings.view_transform = 'Standard'
    sc.view_settings.exposure = 0.0
    sc.render.image_settings.file_format = 'PNG'

    # Soft light sky background + warm sun light
    world = bpy.data.worlds.new('_shot_world')
    world.use_nodes = True
    bg = world.node_tree.nodes.get('Background')
    if bg:
        bg.inputs[0].default_value = (0.68, 0.82, 0.94, 1.0)
        bg.inputs[1].default_value = 1.0
    old_world = sc.world
    sc.world = world

    sun_data = bpy.data.lights.new('_shot_sun', 'SUN')
    sun_data.energy = 2.6
    sun_data.color = (1.0, 0.96, 0.88)
    sun_data.angle = math.radians(8.0)
    sun_ob = bpy.data.objects.new('_shot_sun', sun_data)
    sun_ob.rotation_euler = (math.radians(38.0), math.radians(-14.0), math.radians(-26.0))
    bpy.context.collection.objects.link(sun_ob)
    temp_objs.append(sun_ob)

    cam_data = bpy.data.cameras.new('_shot_cam')
    cam_ob = bpy.data.objects.new('_shot_cam', cam_data)
    bpy.context.collection.objects.link(cam_ob)
    temp_objs.append(cam_ob)
    old_cam = sc.camera
    sc.camera = cam_ob

    def render_50deg(fname, target, dist, lens, res_x, res_y):
        elev = math.radians(50.0)
        tgt = Vector(target)
        pos = tgt + Vector((0.0, -dist * math.cos(elev), dist * math.sin(elev)))
        cam_ob.location = pos
        cam_ob.rotation_euler = (tgt - pos).normalized().to_track_quat('-Z', 'Y').to_euler()
        cam_data.lens = lens
        sc.render.resolution_x = res_x
        sc.render.resolution_y = res_y
        sc.render.filepath = os.path.join(outdir, fname)
        bpy.ops.render.render(write_still=True)
        print(f'SHOT {sc.render.filepath}')

    render_50deg('field_main.png', (0.0, 0.85, 0.15), 12.6, 38.0, 900, 1100)
    render_50deg('field_wide.png', (0.0, 1.55, 0.25), 17.0, 32.0, 1280, 720)

    # Extra shot showing reserve tiles alongside player tiles, wall, shield & banners
    res_insts = []
    for x in cell_xs:
        inst = bpy.data.objects.new(f'_shot_r_{x}', t_reserve.data)
        inst.location = (x, -4.32, 0.0)
        bpy.context.collection.objects.link(inst)
        res_insts.append(inst)
    render_50deg('field_reserve.png', (0.0, -0.55, 0.20), 9.6, 40.0, 960, 720)
    for inst in res_insts:
        bpy.data.objects.remove(inst)

    # Restore scene state cleanly
    sc.camera = old_cam
    sc.world = old_world
    for ob in temp_objs:
        bpy.data.objects.remove(ob)
    bpy.data.worlds.remove(world)
    for ob in (t_enemy, t_player, t_reserve):
        ob.hide_render = saved_hide[ob.name]


def main():
    if '--' not in sys.argv:
        raise RuntimeError('Expected "-- unit <UnitId> <outdir>", "-- fort <outdir>", "-- field <outdir>", or "-- field_shots <outdir>"')
    args = sys.argv[sys.argv.index('--') + 1:]
    if not args:
        raise RuntimeError('Missing export mode (unit, fort, field, or field_shots)')
    mode = args[0]
    if mode == 'unit':
        if len(args) < 3:
            raise RuntimeError('Usage: -- unit <UnitId> <outdir>')
        export_unit(args[1], args[2])
    elif mode == 'fort':
        if len(args) < 2:
            raise RuntimeError('Usage: -- fort <outdir>')
        export_fort(args[1])
    elif mode == 'field':
        if len(args) < 2:
            raise RuntimeError('Usage: -- field <outdir>')
        export_field(args[1])
    elif mode == 'field_shots':
        if len(args) < 2:
            raise RuntimeError('Usage: -- field_shots <outdir>')
        field_shots(args[1])
    else:
        raise RuntimeError(f'Unknown export mode: {mode}')


if __name__ == '__main__':
    main()
