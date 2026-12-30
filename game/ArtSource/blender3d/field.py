"""3D battlefield built to match the approved game screen (T67).
blender -b --factory-startup -P field.py -- <out>
Writes <out>/Field.png (2048x2048 baked atlas) and <out>/field.blend containing
exact meshes: Scene, TileEnemy, TilePlayer, TileReserve (all at origin, Z up, ground Z=0).
"""
import bpy
import bmesh
import sys
import os
import random
import math
import numpy as np
from math import sin, cos, pi, radians, sqrt, atan2, hypot
from mathutils import Vector, Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit3d import lin

OUT = sys.argv[sys.argv.index('--') + 1]
random.seed(11)
R = random.random

bpy.ops.wm.read_factory_settings(use_empty=True)

# Exact battlefield grid constants (Blender space: X right, +Y towards fort, Z up)
CELL_XS = (-2.07, -0.69, 0.69, 2.07)
CELL_YS_ENEMY = (2.85, 1.45)
CELL_YS_PLAYER = (-1.45, -2.85)
TILE_W, TILE_D, TILE_H = 1.24, 1.22, 0.10
TILE_TOP_Z = 0.06
TILE_BOT_Z = TILE_TOP_Z - TILE_H  # -0.04

# ------------------------------------------------------------ materials
# Warm, soft, hand-painted Cycles EMIT shaders matching .worker/ref/game_screen.png.
# Every material uses only proven node types/sockets from kit3d.py.
FIELD_PALETTE = {
    'meadow':          ('#557729', '#7f9e39', '#9cb848', '#bed366', 'meadow'),
    'tuft':            ('#3d6220', '#6a9232', '#8fb444', '#b8d464', 'soft'),
    'court':           ('#9c896d', '#cbb896', '#e5d4b4', '#f6ecd6', 'block'),
    'court2':          ('#8f7d62', '#bfa988', '#dac7a6', '#eee1c8', 'block'),
    'wall_stone':      ('#8d775c', '#c8b290', '#e3cfa9', '#f5e8ce', 'block'),
    'wall_stone2':     ('#7f6a50', '#b9a280', '#d6c19e', '#ecdcc0', 'block'),
    'mortar':          ('#6c5c49', '#8a7862', '#9d8a72', '#b09d84', 'block'),
    'boulder':         ('#6c645a', '#a1988c', '#c9c0b2', '#e5ddd0', 'stone'),
    'boulder2':        ('#625b52', '#948c80', '#b9b1a4', '#d8d0c4', 'stone'),
    'bush_d':          ('#284b1e', '#456f2c', '#668f3c', '#8eb658', 'foliage'),
    'bush_m':          ('#355d24', '#588534', '#7ca846', '#a8cc68', 'foliage'),
    'bush_l':          ('#48732a', '#6f9b3e', '#96be54', '#c2e078', 'foliage'),
    'pine_d':          ('#1f402e', '#2f5a40', '#447652', '#64986c', 'pine'),
    'pine_m':          ('#264c34', '#396949', '#52875e', '#76ab7a', 'pine'),
    'pine_l':          ('#305a3c', '#487c54', '#669d6c', '#8fc28e', 'pine'),
    'trunk':           ('#3c2418', '#68422a', '#885838', '#ad7b52', 'plank'),
    'post':            ('#452a19', '#774c2e', '#9b6840', '#c49262', 'plank'),
    'banner_blue':     ('#1a3d73', '#2e66b0', '#4e8ce0', '#89bdf6', 'cloth'),
    'banner_gold':     ('#945c14', '#d6972a', '#f2c452', '#ffeda8', 'metal'),
    'shield_face':     ('#462614', '#764624', '#9b6136', '#c08452', 'plank'),
    'shield_gold':     ('#905812', '#d29326', '#f0c04e', '#ffeba4', 'metal'),
    'sword_blade':     ('#76808e', '#b8c3ce', '#e4eaf0', '#ffffff', 'metal'),
    'laurel_gold':     ('#8f6014', '#cc9628', '#eab94c', '#ffe690', 'metal'),
    'flower_w':        ('#c6c3b6', '#ebeae0', '#f9f8f2', '#ffffff', 'soft'),
    'flower_p':        ('#b56878', '#e59aa8', '#f5c2cc', '#ffe6ec', 'soft'),
    'flower_c':        ('#be7c16', '#f0b22a', '#ffda62', '#fff4b0', 'soft'),
    'hill_near':       ('#58747c', '#749298', '#96b1b6', '#c1d4d8', 'hill'),
    'hill_far':        ('#7894a0', '#96b2bc', '#b6cdd4', '#dbe8ec', 'hill'),
    'tile_enemy':      ('#784846', '#ac706b', '#c68c86', '#dfb2aa', 'tile_stone'),
    'tile_enemy_rim':  ('#966864', '#c99c94', '#e0c2b9', '#f3ded6', 'tile_stone'),
    'tile_player':     ('#8d7d66', '#c0b197', '#d8caaf', '#ece1c9', 'tile_stone'),
    'tile_player_rim': ('#9d8e76', '#cec0a6', '#e4d8be', '#f5ebd6', 'tile_stone'),
    'tile_player_plus':('#564738', '#705e4c', '#84715d', '#9b8772', 'tile_recess'),
    'tile_reserve':    ('#7c5536', '#b88858', '#d4a876', '#e9c89c', 'wood_tile'),
    'tile_rope':       ('#825c2e', '#c09352', '#dcb26e', '#f3d8a4', 'rope'),
}

_fmats = {}


def fmat(name):
    if name in _fmats:
        return _fmats[name]
    sh, mid, li, edge, kind = FIELD_PALETTE[name]
    m = bpy.data.materials.new('f_' + name)
    m.use_nodes = True
    nt = m.node_tree
    N = nt.nodes
    L = nt.links
    N.clear()

    def nd(t, **k):
        n = N.new(t)
        for a, b in k.items():
            setattr(n, a, b)
        return n

    def val(s, v):
        s.default_value = v

    def mix(a, b, f, mode='MIX'):
        n = nd('ShaderNodeMix', data_type='RGBA', blend_type=mode)
        for s, x in ((n.inputs[6], a), (n.inputs[7], b), (n.inputs[0], f)):
            if hasattr(x, 'node'):
                L.new(x, s)
            else:
                val(s, x)
        return n.outputs[2]

    def rng(x, a, b, c=0.0, d=1.0):
        n = nd('ShaderNodeMapRange')
        L.new(x, n.inputs[0])
        for i, q in enumerate((a, b, c, d)):
            val(n.inputs[i + 1], q)
        return n.outputs[0]

    def mul(a, b):
        n = nd('ShaderNodeMath', operation='MULTIPLY')
        for i, x in enumerate((a, b)):
            if hasattr(x, 'node'):
                L.new(x, n.inputs[i])
            else:
                val(n.inputs[i], x)
        return n.outputs[0]

    def add(a, b):
        n = nd('ShaderNodeMath', operation='ADD')
        for i, x in enumerate((a, b)):
            if hasattr(x, 'node'):
                L.new(x, n.inputs[i])
            else:
                val(n.inputs[i], x)
        return n.outputs[0]

    def absv(a):
        n = nd('ShaderNodeMath', operation='ABSOLUTE')
        L.new(a, n.inputs[0])
        return n.outputs[0]

    pos = nd('ShaderNodeTexCoord').outputs['Object']

    def nz(scale, detail=3, stretch=None, dist=0.0):
        n = nd('ShaderNodeTexNoise')
        val(n.inputs['Scale'], scale)
        val(n.inputs['Detail'], detail)
        val(n.inputs['Distortion'], dist)
        if stretch:
            mp = nd('ShaderNodeMapping')
            val(mp.inputs['Scale'], stretch)
            L.new(pos, mp.inputs[0])
            L.new(mp.outputs[0], n.inputs[0])
        else:
            L.new(pos, n.inputs[0])
        return n.outputs[0]

    geo = nd('ShaderNodeNewGeometry')
    sep_n = nd('ShaderNodeSeparateXYZ')
    L.new(geo.outputs['Normal'], sep_n.inputs[0])
    top = rng(sep_n.outputs[2], -0.65, 0.92)

    S, M, H, E = lin(sh), lin(mid), lin(li), lin(edge)
    col = mix(S, M, rng(top, 0.08, 0.60))
    col = mix(col, H, rng(top, 0.56, 1.0, 0.0, 0.85))

    # Painted directional light from upper-left front
    dd = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT')
    L.new(geo.outputs['Normal'], dd.inputs[0])
    val(dd.inputs[1], Vector((0.36, -0.58, 0.73)).normalized())
    sun_dot = dd.outputs['Value']

    if kind == 'meadow':
        sep_p = nd('ShaderNodeSeparateXYZ')
        L.new(pos, sep_p.inputs[0])
        ax = absv(sep_p.outputs[0])
        py = sep_p.outputs[1]
        pz = sep_p.outputs[2]
        # Base warm sunlit green in play area, cooler mossy lush edges
        col = mix(M, H, rng(nz(0.32, 3, dist=0.7), 0.36, 0.68, 0.0, 0.85))
        col = mix(col, E, rng(nz(0.65, 2, dist=0.9), 0.54, 0.74, 0.0, 0.52))
        col = mix(col, S, rng(nz(1.4, 3, dist=0.6), 0.54, 0.76, 0.0, 0.36))
        # Fine painterly grass strokes
        col = mix(col, E, rng(nz(5.5, 2, (1.4, 0.85, 1.0), 0.5), 0.58, 0.78, 0.0, 0.25))
        col = mix(col, S, rng(nz(6.2, 2, (0.9, 1.4, 1.0), 0.5), 0.56, 0.78, 0.0, 0.22))
        # Brighter warm clearing near player & enemy cells, deeper green on side banks & back woods
        side_fade = rng(ax, 2.75, 5.2, 0.0, 0.68)
        elev_fade = rng(pz, 0.08, 0.62, 0.0, 0.42)
        back_fade = rng(py, 5.8, 12.2, 0.0, 0.58)
        col = mix(col, S, side_fade)
        col = mix(col, lin('#3e5f23'), mul(elev_fade, 0.7))
        col = mix(col, lin('#3a5b26'), back_fade)
        # Warm golden-green pool around center battlefield
        front_warm = mul(rng(ax, 3.2, 0.8, 0.0, 1.0), rng(py, 4.2, -2.5, 0.0, 0.45))
        col = mix(col, lin('#a4be4f'), front_warm)
        # Ground contact shadows under wall, boulders, bushes, pines, banners
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.92)
        col = mix(lin('#2a4218'), col, rng(ao.outputs[1], 0.14, 0.94))

    elif kind == 'pine':
        col = mix(col, S, rng(nz(3.2, 3, dist=0.5), 0.50, 0.74, 0.0, 0.42))
        col = mix(col, H, rng(nz(5.5, 2, dist=0.4), 0.48, 0.72, 0.0, 0.35))
        col = mix(col, E, rng(sun_dot, 0.42, 0.88, 0.0, 0.52))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.72)
        col = mix(lin('#13291e'), col, rng(ao.outputs[1], 0.18, 0.90))

    elif kind == 'foliage':
        col = mix(col, S, rng(nz(4.8, 3, dist=0.7), 0.48, 0.74, 0.0, 0.38))
        col = mix(col, E, rng(nz(7.5, 2, dist=0.4), 0.54, 0.78, 0.0, 0.36))
        col = mix(col, E, rng(sun_dot, 0.45, 0.92, 0.0, 0.45))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.46)
        col = mix(lin('#1c3615'), col, rng(ao.outputs[1], 0.14, 0.90))

    elif kind == 'hill':
        sep_p = nd('ShaderNodeSeparateXYZ')
        L.new(pos, sep_p.inputs[0])
        h_fade = rng(sep_p.outputs[2], 0.4, 5.2, 0.0, 0.72)
        col = mix(S, M, h_fade)
        col = mix(col, H, rng(sun_dot, 0.28, 0.82, 0.0, 0.78))
        col = mix(col, E, mul(rng(sep_p.outputs[2], 2.2, 5.8, 0.0, 0.65), rng(sun_dot, 0.35, 0.85, 0.0, 1.0)))
        col = mix(col, S, rng(nz(0.85, 3, (1.8, 1.0, 0.6), 0.6), 0.54, 0.78, 0.0, 0.28))

    elif kind == 'stone':
        col = mix(col, S, rng(nz(4.5, 4, dist=0.5), 0.52, 0.72, 0.0, 0.52))
        col = mix(col, E, rng(nz(7.0, 3, dist=0.4), 0.55, 0.74, 0.0, 0.30))
        col = mix(col, lin('#768e42'), mul(rng(top, 0.55, 0.95, 0.0, 0.36), rng(nz(2.6, 3), 0.52, 0.72)))
        col = mix(col, E, rng(sun_dot, 0.60, 0.94, 0.0, 0.36))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.48)
        col = mix(lin('#3f3a34'), col, rng(ao.outputs[1], 0.16, 0.92))
        bv = nd('ShaderNodeBevel', samples=8)
        val(bv.inputs[0], 0.032)
        d = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT')
        L.new(bv.outputs[0], d.inputs[0])
        L.new(geo.outputs['Normal'], d.inputs[1])
        col = mix(col, E, mul(rng(d.outputs['Value'], 0.985, 0.84), 0.52))

    elif kind in ('block', 'plank'):
        isl = geo.outputs['Random Per Island']
        col = mix(col, S, rng(isl, 0.54, 1.0, 0.0, 0.16))
        col = mix(col, H, rng(isl, 0.42, 0.0, 0.0, 0.16))
        if kind == 'block':
            col = mix(col, S, rng(nz(8.2, 5, dist=0.6), 0.54, 0.70, 0.0, 0.26))
            col = mix(col, E, rng(nz(12.0, 3, dist=0.4), 0.58, 0.74, 0.0, 0.18))
            col = mix(col, H, rng(sun_dot, 0.50, 0.88, 0.0, 0.45))
        else:
            col = mix(col, S, rng(nz(6.0, 4, (8.0, 8.0, 0.7)), 0.52, 0.68, 0.0, 0.48))
            col = mix(col, E, rng(nz(9.0, 3, (9.0, 9.0, 0.6)), 0.58, 0.76, 0.0, 0.24))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.24)
        col = mix(tuple(a * 0.55 for a in S[:3]) + (1.0,), col, rng(ao.outputs[1], 0.12, 0.94))
        bv = nd('ShaderNodeBevel', samples=8)
        val(bv.inputs[0], 0.020)
        d = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT')
        L.new(bv.outputs[0], d.inputs[0])
        L.new(geo.outputs['Normal'], d.inputs[1])
        col = mix(col, E, mul(rng(d.outputs['Value'], 0.985, 0.85), 0.42))

    elif kind == 'metal':
        col = mix(col, S, rng(nz(12.0, 3, dist=0.5), 0.56, 0.72, 0.0, 0.35))
        col = mix(col, H, rng(sun_dot, 0.42, 0.82, 0.0, 0.55))
        col = mix(col, E, rng(sun_dot, 0.82, 0.96, 0.0, 0.68))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.18)
        col = mix(tuple(a * 0.48 for a in S[:3]) + (1.0,), col, rng(ao.outputs[1], 0.14, 0.92))
        bv = nd('ShaderNodeBevel', samples=8)
        val(bv.inputs[0], 0.015)
        d = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT')
        L.new(bv.outputs[0], d.inputs[0])
        L.new(geo.outputs['Normal'], d.inputs[1])
        col = mix(col, E, mul(rng(d.outputs['Value'], 0.985, 0.84), 0.65))

    elif kind == 'cloth':
        col = mix(col, S, rng(nz(6.0, 3, (5.5, 5.5, 0.9)), 0.50, 0.70, 0.0, 0.35))
        col = mix(col, H, rng(sun_dot, 0.40, 0.85, 0.0, 0.45))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.18)
        col = mix(tuple(a * 0.52 for a in S[:3]) + (1.0,), col, rng(ao.outputs[1], 0.14, 0.92))

    elif kind == 'tile_stone':
        col = mix(col, S, rng(nz(5.5, 4, dist=0.7), 0.50, 0.72, 0.0, 0.30))
        col = mix(col, H, rng(nz(8.5, 3, dist=0.5), 0.52, 0.74, 0.0, 0.28))
        col = mix(col, E, rng(sun_dot, 0.55, 0.92, 0.0, 0.32))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.14)
        col = mix(tuple(a * 0.62 for a in S[:3]) + (1.0,), col, rng(ao.outputs[1], 0.18, 0.92))
        bv = nd('ShaderNodeBevel', samples=8)
        val(bv.inputs[0], 0.018)
        d = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT')
        L.new(bv.outputs[0], d.inputs[0])
        L.new(geo.outputs['Normal'], d.inputs[1])
        col = mix(col, E, mul(rng(d.outputs['Value'], 0.985, 0.86), 0.38))

    elif kind == 'tile_recess':
        col = mix(col, S, rng(nz(12.0, 3), 0.48, 0.74, 0.0, 0.35))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.08)
        col = mix(tuple(a * 0.58 for a in S[:3]) + (1.0,), col, rng(ao.outputs[1], 0.18, 0.95))

    elif kind == 'wood_tile':
        # Subtle wood grain and horizontal plank bands stretched along X
        col = mix(col, S, rng(nz(6.0, 4, (1.1, 14.0, 2.0), 0.35), 0.52, 0.72, 0.0, 0.45))
        col = mix(col, H, rng(nz(4.2, 3, (0.9, 10.0, 2.0), 0.3), 0.50, 0.72, 0.0, 0.32))
        col = mix(col, E, rng(sun_dot, 0.52, 0.90, 0.0, 0.28))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.14)
        col = mix(tuple(a * 0.58 for a in S[:3]) + (1.0,), col, rng(ao.outputs[1], 0.18, 0.94))

    elif kind == 'rope':
        # Braided diagonal twist grain along the rope rim
        col = mix(col, S, rng(nz(18.0, 3, (2.2, 2.2, 2.2), 1.4), 0.46, 0.68, 0.0, 0.62))
        col = mix(col, E, rng(nz(20.0, 2, (2.0, 2.0, 2.0), 1.2), 0.56, 0.78, 0.0, 0.48))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.10)
        col = mix(tuple(a * 0.52 for a in S[:3]) + (1.0,), col, rng(ao.outputs[1], 0.16, 0.92))

    else:  # 'soft' (flowers, tufts)
        col = mix(col, S, rng(nz(9.0, 2, dist=0.5), 0.50, 0.75, 0.0, 0.24))
        col = mix(col, E, rng(sun_dot, 0.45, 0.90, 0.0, 0.42))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.14)
        col = mix(tuple(a * 0.62 for a in S[:3]) + (1.0,), col, rng(ao.outputs[1], 0.18, 0.94))

    em = nd('ShaderNodeEmission')
    L.new(col, em.inputs[0])
    out = nd('ShaderNodeOutputMaterial')
    L.new(em.outputs[0], out.inputs[0])
    _fmats[name] = m
    return m


# ------------------------------------------------------------ mesh helpers
PART_OBJS = []  # (object, part_id)  0=Scene, 1=TileEnemy, 2=TilePlayer, 3=TileReserve


def make_obj(name, bm, mat_name, part_id=0, smooth=True, angle=60, mat_list=None):
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    if mat_list is not None:
        for mn in mat_list:
            me.materials.append(fmat(mn))
    else:
        me.materials.append(fmat(mat_name))
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    if smooth:
        bpy.ops.object.shade_smooth_by_angle(angle=radians(angle))
    o.select_set(False)
    PART_OBJS.append((o, part_id))
    return o


def smoothstep(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3.0 - 2.0 * t)


def meadow_z(x, y):
    """Ground elevation function. Strictly 0.0 across the playfield, court, wall and fort pad."""
    # Distance outside the flat playable + court rectangle
    dx_play = max(0.0, abs(x) - 2.95)
    dy_play = max(0.0, -3.75 - y, y - 4.55)
    d_play = hypot(dx_play, dy_play)
    # Distance outside the fort pad
    dx_fort = max(0.0, abs(x) - 3.45)
    dy_fort = max(0.0, 4.30 - y, y - 7.80)
    d_fort = hypot(dx_fort, dy_fort)

    blend = smoothstep(min(d_play, d_fort) / 1.15)
    if blend <= 1e-5:
        return 0.0

    # Gentle rolling meadow banks along both sides and behind the fort
    side_lift = 0.42 * smoothstep((abs(x) - 3.15) / 2.6)
    back_lift = 0.46 * smoothstep((y - 7.8) / 4.8)
    front_dip = -0.14 * smoothstep((-5.4 - y) / 3.4)
    roll = (
        0.14 * sin(0.62 * x + 0.35 * y)
        + 0.10 * sin(0.45 * y - 0.50 * x + 1.1)
        + 0.06 * sin(1.15 * x + 1.05 * y + 2.3)
    )
    return blend * (side_lift + back_lift + front_dip + roll * 0.85)


def chamfer_block(name, cx, cy, z0, z1, w, d, mat_name, rz=0.0, ch=0.025, j=0.010, bottom=False):
    """Hand-cut beveled stone block without wasted bottom face (by default). 24-28 tris."""
    hw, hd = w * 0.5, d * 0.5
    c = min(ch, hw * 0.35, hd * 0.35, (z1 - z0) * 0.42)
    bm = bmesh.new()
    pts_xy = [(-hw, -hd), (hw, -hd), (hw, hd), (-hw, hd)]
    jxy = [(j * (R() - 0.5) * 2, j * (R() - 0.5) * 2) for _ in range(4)]
    r0 = [bm.verts.new((px + jx, py + jy, z0)) for (px, py), (jx, jy) in zip(pts_xy, jxy)]
    r1 = [bm.verts.new((px + jx, py + jy, z1 - c)) for (px, py), (jx, jy) in zip(pts_xy, jxy)]
    r2 = [
        bm.verts.new((px * (1.0 - c / hw) + jx * 0.6, py * (1.0 - c / hd) + jy * 0.6, z1 + j * (R() - 0.5) * 0.5))
        for (px, py), (jx, jy) in zip(pts_xy, jxy)
    ]
    for i in range(4):
        ni = (i + 1) % 4
        bm.faces.new((r0[i], r0[ni], r1[ni], r1[i]))
        bm.faces.new((r1[i], r1[ni], r2[ni], r2[i]))
    bm.faces.new(r2)
    if bottom:
        bm.faces.new(list(reversed(r0)))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.transform(Matrix.Translation((cx, cy, 0.0)) @ Matrix.Rotation(rz, 4, 'Z'))
    return make_obj(name, bm, mat_name, 0, smooth=True, angle=38)


def add_lathe_bm(bm, prof, seg, at, rot=None, sx=1.0, sy=1.0, wob=None, mat_idx=0):
    """Append a revolved profile [(radius, height)] into an existing bmesh."""
    M = Matrix.Translation(at) @ (rot if rot else Matrix())
    rows = []
    for r, z in prof:
        if r < 1e-4:
            rows.append([bm.verts.new(M @ Vector((0.0, 0.0, z)))])
            continue
        row = []
        for i in range(seg):
            a = 2.0 * pi * i / seg
            k = wob(a, z) if wob else 1.0
            row.append(bm.verts.new(M @ Vector((r * k * sx * cos(a), r * k * sy * sin(a), z))))
        rows.append(row)
    created = []
    for A, B in zip(rows, rows[1:]):
        for i in range(seg):
            j = (i + 1) % seg
            if len(A) == 1 and len(B) == 1:
                continue
            if len(A) == 1:
                f = bm.faces.new((A[0], B[j], B[i]))
            elif len(B) == 1:
                f = bm.faces.new((A[i], A[j], B[0]))
            else:
                f = bm.faces.new((A[i], A[j], B[j], B[i]))
            f.material_index = mat_idx
            created.append(f)
    if len(rows[0]) > 1:
        f = bm.faces.new(list(reversed(rows[0])))
        f.material_index = mat_idx
        created.append(f)
    if len(rows[-1]) > 1:
        f = bm.faces.new(rows[-1])
        f.material_index = mat_idx
        created.append(f)
    return created


def rounded_rect_ring(hx, hy, r, n_corner):
    """CCW rounded rectangle points in XY with exact extents [-hx, hx] x [-hy, hy]."""
    r = min(r, hx - 1e-3, hy - 1e-3)
    cx, cy = hx - r, hy - r
    pts = []
    # Corners: NE, NW, SW, SE
    corners = ((cx, cy, 0.0), (-cx, cy, 0.5 * pi), (-cx, -cy, pi), (cx, -cy, 1.5 * pi))
    for ox, oy, a0 in corners:
        for k in range(n_corner + 1):
            a = a0 + 0.5 * pi * k / n_corner
            pts.append((ox + r * cos(a), oy + r * sin(a)))
    return pts


def add_tube_bm(bm, pts, rads, seg=6, mat_idx=0, flat=1.0, up=Vector((0, 1, 0))):
    """Smooth tapered closed-end tube along pts."""
    P = [Vector(p) for p in pts]
    rows = []
    for i, p in enumerate(P):
        d = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized()
        u_raw = up - d * up.dot(d)
        if u_raw.length_squared < 1e-6:
            alt = Vector((1, 0, 0)) if abs(d.x) < 0.8 else Vector((0, 0, 1))
            u_raw = alt - d * alt.dot(d)
        u = u_raw.normalized()
        w = d.cross(u)
        rows.append([
            bm.verts.new(p + (u * cos(2 * pi * k / seg) * flat + w * sin(2 * pi * k / seg)) * rads[i])
            for k in range(seg)
        ])
    for A, B in zip(rows, rows[1:]):
        for k in range(seg):
            kn = (k + 1) % seg
            f = bm.faces.new((A[k], A[kn], B[kn], B[k]))
            f.material_index = mat_idx
    f0 = bm.faces.new(list(reversed(rows[0])))
    f0.material_index = mat_idx
    f1 = bm.faces.new(rows[-1])
    f1.material_index = mat_idx


def add_leaf_bm(bm, pos, direction, normal, length, width, thick, mat_idx=0):
    """Chunky almond-shaped curved leaf (14-16 tris)."""
    d = direction.normalized()
    n = (normal - d * normal.dot(d)).normalized()
    s = d.cross(n).normalized()
    p0 = Vector(pos)
    v_base = bm.verts.new(p0)
    v_l1 = bm.verts.new(p0 + d * length * 0.38 - s * width * 0.52 + n * thick * 0.35)
    v_r1 = bm.verts.new(p0 + d * length * 0.38 + s * width * 0.52 + n * thick * 0.35)
    v_l2 = bm.verts.new(p0 + d * length * 0.72 - s * width * 0.36 + n * thick * 0.15)
    v_r2 = bm.verts.new(p0 + d * length * 0.72 + s * width * 0.36 + n * thick * 0.15)
    v_tip = bm.verts.new(p0 + d * length - n * thick * 0.25)
    v_top = bm.verts.new(p0 + d * length * 0.44 + n * thick * 0.95)
    v_bot = bm.verts.new(p0 + d * length * 0.44 - n * thick * 0.55)
    for tri in (
        (v_base, v_r1, v_top), (v_r1, v_r2, v_top), (v_r2, v_tip, v_top),
        (v_tip, v_l2, v_top), (v_l2, v_l1, v_top), (v_l1, v_base, v_top),
        (v_base, v_bot, v_r1), (v_r1, v_bot, v_r2), (v_r2, v_bot, v_tip),
        (v_tip, v_bot, v_l2), (v_l2, v_bot, v_l1), (v_l1, v_bot, v_base),
    ):
        f = bm.faces.new(tri)
        f.material_index = mat_idx


# ------------------------------------------------------------ 1. Rolling meadow + tufts
def build_meadow():
    nx, ny = 36, 48
    x0, x1 = -7.0, 7.0
    y0, y1 = -9.0, 14.0
    bm = bmesh.new()
    grid = []
    for j in range(ny + 1):
        y = y0 + (y1 - y0) * j / ny
        row = []
        for i in range(nx + 1):
            x = x0 + (x1 - x0) * i / nx
            row.append(bm.verts.new((x, y, meadow_z(x, y))))
        grid.append(row)
    for j in range(ny):
        for i in range(nx):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
    make_obj('meadow', bm, 'meadow', 0, smooth=True, angle=80)

    # Small painted grass tufts strictly along outer edges (|X| > 3.05)
    bm_t = bmesh.new()
    tuft_pts = []
    for side in (-1.0, 1.0):
        for k in range(18):
            y = -4.6 + k * 0.50 + (R() - 0.5) * 0.25
            x = side * (3.16 + R() * 1.45)
            tuft_pts.append((x, y))
    for x, y in tuft_pts:
        z = meadow_z(x, y) - 0.02
        for b_i in range(2):
            ang = R() * 2.0 * pi
            h = 0.14 + R() * 0.11
            w = 0.055 + R() * 0.025
            lean = 0.07 + R() * 0.06
            ox = cos(ang) * w
            oy = sin(ang) * w
            lx = -sin(ang) * lean
            ly = cos(ang) * lean
            v0 = bm_t.verts.new((x - ox, y - oy, z))
            v1 = bm_t.verts.new((x + ox, y + oy, z))
            v2 = bm_t.verts.new((x + lx, y + ly, z + h))
            bm_t.faces.new((v0, v1, v2))
            # Back blade face so visible from all camera angles
            v0b = bm_t.verts.new((x + ox, y + oy, z))
            v1b = bm_t.verts.new((x - ox, y - oy, z))
            v2b = bm_t.verts.new((x + lx + cos(ang) * 0.012, y + ly + sin(ang) * 0.012, z + h))
            bm_t.faces.new((v0b, v1b, v2b))
    make_obj('tufts', bm_t, 'tuft', 0, smooth=False)


# ------------------------------------------------------------ 2. Paved court
def build_court():
    # Y: 3.60 to 4.40, X: -2.90 to +2.90
    rows = 3
    y_min, y_max = 3.60, 4.40
    row_h = (y_max - y_min) / rows
    gap = 0.022
    for r in range(rows):
        yc = y_min + (r + 0.5) * row_h
        n_cols = 9 if r % 2 == 0 else 10
        x_min, x_max = -2.90, 2.90
        for c in range(n_cols):
            if r % 2 == 0:
                xa = x_min + (x_max - x_min) * c / n_cols
                xb = x_min + (x_max - x_min) * (c + 1) / n_cols
            else:
                if c == 0:
                    xa, xb = x_min, x_min + 0.30
                elif c == n_cols - 1:
                    xa, xb = x_max - 0.30, x_max
                else:
                    step = (x_max - x_min - 0.60) / (n_cols - 2)
                    xa = x_min + 0.30 + (c - 1) * step
                    xb = xa + step
            xc = 0.5 * (xa + xb)
            w = max(0.18, (xb - xa) - gap)
            d = row_h - gap
            h_top = 0.042 + (R() - 0.5) * 0.012
            mat = 'court' if (r + c) % 2 == 0 else 'court2'
            chamfer_block(f'court_{r}_{c}', xc, yc, -0.04, h_top, w, d, mat, rz=(R() - 0.5) * 0.015, ch=0.018, j=0.008)


# ------------------------------------------------------------ 3. Low cream wall + shield + banners
def build_wall():
    # Unbroken low cream stone wall at Y=0, X=-3.4..+3.4, height=0.28
    # Inner core guarantees zero light leaks through stone joints
    chamfer_block('wall_core', 0.0, 0.0, -0.05, 0.22, 6.72, 0.24, 'mortar', ch=0.01, j=0.0)

    n_base = 14
    span = 6.80
    bw = span / n_base
    for i in range(n_base):
        xc = -3.40 + (i + 0.5) * bw
        h = 0.195 + (R() - 0.5) * 0.012
        d = 0.33 + (R() - 0.5) * 0.02
        mat = 'wall_stone' if i % 2 == 0 else 'wall_stone2'
        chamfer_block(f'wb_{i}', xc, 0.0, -0.04, h, bw - 0.018, d, mat, ch=0.018, j=0.008)

    n_cap = 13
    cw = span / n_cap
    for i in range(n_cap):
        xc = -3.40 + (i + 0.5) * cw
        h_top = 0.280 + (R() - 0.5) * 0.010
        d = 0.385 + (R() - 0.5) * 0.02
        mat = 'wall_stone2' if i % 2 == 0 else 'wall_stone'
        chamfer_block(f'wc_{i}', xc, 0.0, 0.185, h_top, cw - 0.020, d, mat, ch=0.022, j=0.008)


def shield_outline(scale=1.0):
    """Round-topped heater shield contour in X,Z centered vertically around Z=0."""
    pts = []
    # Top arch (gently rounded like game_screen.png)
    for k in range(7):
        t = -1.0 + 2.0 * k / 6.0  # -1..1 right to left -> go CCW
        x = -0.30 * t * scale
        z = (0.31 + 0.048 * (1.0 - t * t)) * scale
        pts.append((x, z))
    # Left side curving smoothly down to point
    pts += [
        (-0.33 * scale, 0.14 * scale),
        (-0.30 * scale, -0.04 * scale),
        (-0.22 * scale, -0.20 * scale),
        (-0.11 * scale, -0.32 * scale),
        (0.0, -0.39 * scale),
        (0.11 * scale, -0.32 * scale),
        (0.22 * scale, -0.20 * scale),
        (0.30 * scale, -0.04 * scale),
        (0.33 * scale, 0.14 * scale),
    ]
    return pts


def build_shield_emblem():
    # Shield + laurel sits cleanly in front/top of wall centre (~1.08 wide with laurel)
    # Tilted back (-22° around X) so front (-Y) faces upward into the 50° overhead camera.
    M_emb = Matrix.Translation((0.0, -0.22, 0.36)) @ Matrix.Rotation(radians(-22.0), 4, 'X')
    bm = bmesh.new()
    # Materials: 0=shield_gold, 1=shield_face, 2=sword_blade, 3=laurel_gold
    mats = ['shield_gold', 'shield_face', 'sword_blade', 'laurel_gold']

    # Outer gold beveled rim & back plate
    outer = shield_outline(1.0)
    inner = shield_outline(0.80)
    n = len(outer)
    v_back = [bm.verts.new(M_emb @ Vector((x * 0.96, 0.055, z * 0.96))) for x, z in outer]
    v_side = [bm.verts.new(M_emb @ Vector((x, -0.015, z))) for x, z in outer]
    v_rim = [bm.verts.new(M_emb @ Vector((x * 0.95, -0.068, z * 0.95))) for x, z in outer]
    v_in_lip = [bm.verts.new(M_emb @ Vector((x, -0.068, z))) for x, z in inner]
    v_in_dep = [bm.verts.new(M_emb @ Vector((x * 0.96, -0.028, z * 0.96))) for x, z in inner]

    for i in range(n):
        ni = (i + 1) % n
        for q, mi in (
            ((v_back[i], v_back[ni], v_side[ni], v_side[i]), 0),
            ((v_side[i], v_side[ni], v_rim[ni], v_rim[i]), 0),
            ((v_rim[i], v_rim[ni], v_in_lip[ni], v_in_lip[i]), 0),
            ((v_in_lip[i], v_in_lip[ni], v_in_dep[ni], v_in_dep[i]), 1),
        ):
            f = bm.faces.new(q)
            f.material_index = mi
    f_back = bm.faces.new(list(reversed(v_back)))
    f_back.material_index = 0
    f_face = bm.faces.new(v_in_dep)
    f_face.material_index = 1

    # Crossed swords in the center (standing proud in -Y)
    for s_idx, ang_deg in enumerate((-40.0, 40.0)):
        y_off = -0.095 - 0.016 * s_idx
        ms = M_emb @ Matrix.Translation((0.0, y_off, 0.02)) @ Matrix.Rotation(radians(ang_deg), 4, 'Y')
        # Tapered diamond-section blade
        bw0, bw1, blen, tip = 0.044, 0.030, 0.14, 0.23
        bt = 0.018
        va = bm.verts.new(ms @ Vector((-bw0, 0.0, -0.04)))
        vb = bm.verts.new(ms @ Vector((0.0, -bt, -0.04)))
        vc = bm.verts.new(ms @ Vector((bw0, 0.0, -0.04)))
        vd = bm.verts.new(ms @ Vector((0.0, bt, -0.04)))
        ve = bm.verts.new(ms @ Vector((-bw1, 0.0, blen)))
        vf = bm.verts.new(ms @ Vector((0.0, -bt * 0.85, blen)))
        vg = bm.verts.new(ms @ Vector((bw1, 0.0, blen)))
        vh = bm.verts.new(ms @ Vector((0.0, bt * 0.85, blen)))
        vt = bm.verts.new(ms @ Vector((0.0, 0.0, tip)))
        for fc in (
            (va, vb, vf, ve), (vb, vc, vg, vf), (vc, vd, vh, vg), (vd, va, ve, vh),
            (ve, vf, vt), (vf, vg, vt), (vg, vh, vt), (vh, ve, vt),
            (vd, vc, vb, va),
        ):
            f = bm.faces.new(fc)
            f.material_index = 2
        # Gold crossguard
        guard_pts = [
            ms @ Vector((-0.095, 0.0, -0.055)),
            ms @ Vector((0.0, -0.008, -0.050)),
            ms @ Vector((0.095, 0.0, -0.055)),
        ]
        add_tube_bm(bm, guard_pts, (0.018, 0.025, 0.018), seg=6, mat_idx=0, up=Vector((0, 0, 1)))
        # Gold grip + pommel
        grip_pts = [ms @ Vector((0.0, 0.0, -0.055)), ms @ Vector((0.0, 0.0, -0.155))]
        add_tube_bm(bm, grip_pts, (0.020, 0.018), seg=6, mat_idx=0)
        add_lathe_bm(
            bm,
            [(0.0, -0.028), (0.028, -0.010), (0.028, 0.010), (0.0, 0.028)],
            seg=6,
            at=ms @ Vector((0.0, 0.0, -0.168)),
            mat_idx=0,
        )

    # Flanking gold laurel branches (~1.08 total width across both tips)
    for side in (-1.0, 1.0):
        stem_local = [
            Vector((side * 0.16, 0.008, -0.29)),
            Vector((side * 0.34, 0.012, -0.20)),
            Vector((side * 0.44, 0.016, -0.04)),
            Vector((side * 0.46, 0.020, 0.14)),
            Vector((side * 0.40, 0.024, 0.29)),
        ]
        stem_world = [M_emb @ p for p in stem_local]
        add_tube_bm(bm, stem_world, (0.024, 0.022, 0.020, 0.016, 0.010), seg=5, mat_idx=3)
        for k in range(5):
            t = k / 4.0
            i0 = min(3, int(t * 4))
            p = stem_local[i0].lerp(stem_local[i0 + 1], t * 4 - i0) if k < 4 else stem_local[-1]
            # Outward and inward pairs of plump gold laurel leaves
            tang = (stem_local[min(4, i0 + 1)] - stem_local[max(0, i0)]).normalized()
            out_dir = (Vector((side * 0.85, -0.18, 0.45)) + tang * 0.45).normalized()
            in_dir = (Vector((-side * 0.25, -0.24, 0.85)) + tang * 0.55).normalized()
            nrm = (M_emb.to_3x3() @ Vector((0.0, -1.0, 0.1))).normalized()
            wp = M_emb @ p
            add_leaf_bm(bm, wp, M_emb.to_3x3() @ out_dir, nrm, 0.135 - 0.012 * k, 0.072, 0.026, mat_idx=3)
            if k < 4:
                add_leaf_bm(bm, wp, M_emb.to_3x3() @ in_dir, nrm, 0.115 - 0.008 * k, 0.062, 0.022, mat_idx=3)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    make_obj('shield_emblem', bm, None, 0, smooth=True, angle=46, mat_list=mats)


def build_banners():
    """Wooden post with a blue leaf banner at each end of the wall."""
    leaf_pts = [
        (0.0, -0.18), (0.08, -0.11), (0.11, -0.02), (0.08, 0.06),
        (0.04, 0.02), (0.025, 0.11), (0.0, 0.18), (-0.025, 0.11),
        (-0.04, 0.02), (-0.08, 0.06), (-0.11, -0.02), (-0.08, -0.11),
    ]
    mats = ['post', 'banner_gold', 'banner_blue']
    for side in (-1.0, 1.0):
        bx = side * 3.45
        by = -0.02
        M = Matrix.Translation((bx, by, 0.0)) @ Matrix.Rotation(radians(-side * 12.0), 4, 'Z')
        bm = bmesh.new()
        # Post shaft + stone/wood footing collar
        add_lathe_bm(
            bm,
            [(0.11, -0.05), (0.11, 0.10), (0.072, 0.16), (0.058, 1.24), (0.082, 1.28), (0.058, 1.32)],
            seg=8, at=(0, 0, 0), rot=M, mat_idx=0,
        )
        # Pointed golden finial on top
        add_lathe_bm(
            bm,
            [(0.058, 1.30), (0.080, 1.35), (0.048, 1.43), (0.0, 1.50)],
            seg=8, at=(0, 0, 0), rot=M, mat_idx=1,
        )
        # Horizontal crossbar in front (-Y)
        bar_pts = [M @ Vector((-0.29, -0.09, 1.09)), M @ Vector((0.29, -0.09, 1.09))]
        add_tube_bm(bm, bar_pts, (0.032, 0.032), seg=6, mat_idx=0, up=Vector((0, 0, 1)))
        for sx in (-0.30, 0.30):
            add_lathe_bm(
                bm, [(0.0, -0.04), (0.046, -0.015), (0.046, 0.015), (0.0, 0.04)],
                seg=6, at=M @ Vector((sx, -0.09, 1.09)),
                rot=M @ Matrix.Rotation(radians(90), 4, 'Y'), mat_idx=1,
            )

        # Hanging blue banner with gold border & subtle linear forward drape (planar n-gon, exact leaf placement)
        h_top_b, h_bot_b = 1.07, 0.34
        def sway_at(pz):
            return -0.032 * max(0.0, min(1.0, (h_top_b - pz) / (h_top_b - h_bot_b)))

        def add_pennant(hw, h_top, h_bot, y_off, thick, mat_idx):
            outline = [
                (-hw, h_top), (hw, h_top),
                (hw, h_bot + 0.18), (0.0, h_bot), (-hw, h_bot + 0.18),
            ]
            vs_f, vs_b = [], []
            for px, pz in outline:
                sy = sway_at(pz)
                vs_f.append(bm.verts.new(M @ Vector((px, y_off + sy - thick * 0.5, pz))))
                vs_b.append(bm.verts.new(M @ Vector((px, y_off + sy + thick * 0.5, pz))))
            nf = len(outline)
            for i in range(nf):
                ni = (i + 1) % nf
                f = bm.faces.new((vs_f[i], vs_f[ni], vs_b[ni], vs_b[i]))
                f.material_index = mat_idx
            ff = bm.faces.new(vs_f)
            ff.material_index = mat_idx
            fb = bm.faces.new(list(reversed(vs_b)))
            fb.material_index = mat_idx

        # Gold border backing + inner blue cloth
        add_pennant(0.22, h_top_b, h_bot_b, -0.09, 0.026, 1)
        add_pennant(0.185, 1.05, 0.39, -0.09, 0.036, 2)

        # Raised gold leaf emblem sitting proud on both front and back of the planar blue cloth
        for dir_y in (-1.0, 1.0):
            base_off = -0.108 if dir_y < 0 else -0.072
            ext = -0.018 if dir_y < 0 else 0.018
            vf = [
                bm.verts.new(M @ Vector((px * 0.88, base_off + sway_at(0.72 + pz * 0.95) + ext, 0.72 + pz * 0.95)))
                for px, pz in leaf_pts
            ]
            vb = [
                bm.verts.new(M @ Vector((px * 0.88, base_off + sway_at(0.72 + pz * 0.95), 0.72 + pz * 0.95)))
                for px, pz in leaf_pts
            ]
            nl = len(leaf_pts)
            for i in range(nl):
                ni = (i + 1) % nl
                f = bm.faces.new((vf[i], vf[ni], vb[ni], vb[i]))
                f.material_index = 1
            fcap = bm.faces.new(vf if dir_y < 0 else list(reversed(vf)))
            fcap.material_index = 1

        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        make_obj(f'banner_{"l" if side < 0 else "r"}', bm, None, 0, smooth=True, angle=42, mat_list=mats)


# ------------------------------------------------------------ 4. Boulders, bushes, flowers (|X| > 3.0 only)
def build_boulders():
    # (x, y, radius, mat) — verify |x| - radius*1.12 > 3.0 for every boulder!
    specs = [
        (-3.76, -3.55, 0.44, 'boulder'),
        (-4.26, -3.05, 0.34, 'boulder2'),
        (-3.58, -2.05, 0.28, 'boulder2'),
        (-3.98, 1.65, 0.42, 'boulder'),
        (-4.48, 2.25, 0.30, 'boulder2'),
        (-3.72, 3.65, 0.36, 'boulder'),
        (-4.35, -0.75, 0.32, 'boulder'),
        (3.76, -3.45, 0.46, 'boulder'),
        (4.28, -2.92, 0.33, 'boulder2'),
        (3.60, -1.55, 0.27, 'boulder'),
        (4.04, 1.50, 0.40, 'boulder2'),
        (4.52, 2.12, 0.31, 'boulder'),
        (3.74, 3.72, 0.37, 'boulder'),
        (4.32, -0.68, 0.31, 'boulder2'),
    ]
    for idx, (x, y, r, mat) in enumerate(specs):
        assert abs(x) - r * 1.15 > 2.98, f'Boulder {idx} encroaches field: x={x}, r={r}'
        bm = bmesh.new()
        z0 = meadow_z(x, y) - 0.08
        prof = [
            (0.0, 0.0),
            (r * 0.96, 0.06 * r),
            (r * 1.06, 0.36 * r),
            (r * 0.94, 0.68 * r),
            (r * 0.62, 0.90 * r),
            (0.0, 0.98 * r),
        ]
        ph1, ph2 = R() * 6.28, R() * 6.28
        sy = 0.80 + R() * 0.28
        sx = 0.92 + R() * 0.20
        add_lathe_bm(
            bm, prof, seg=9, at=(x, y, z0),
            rot=Matrix.Rotation(R() * 6.28, 4, 'Z'),
            sx=sx, sy=sy,
            wob=lambda a, z, p1=ph1, p2=ph2: 1.0 + 0.11 * sin(2 * a + p1) + 0.07 * sin(3 * a + p2 + z * 2.0),
        )
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        make_obj(f'boulder_{idx}', bm, mat, 0, smooth=True, angle=46)


def build_bushes():
    # (x, y, scale) — leafy multi-puff rounded bushes strictly outside |X| > 3.0
    specs = [
        (-3.92, -4.15, 1.05), (-4.72, -3.55, 1.15), (-3.80, -2.55, 0.88),
        (-4.52, -1.65, 1.08), (-3.95, -0.78, 0.82), (-4.18, 0.68, 0.92),
        (-3.82, 2.38, 0.88), (-4.38, 3.25, 1.04),
        (3.96, -4.05, 1.08), (4.76, -3.48, 1.12), (3.85, -2.42, 0.90),
        (4.56, -1.52, 1.06), (3.92, -0.65, 0.84), (4.22, 0.72, 0.95),
        (3.86, 2.45, 0.90), (4.42, 3.30, 1.02),
    ]
    mats = ['bush_d', 'bush_m', 'bush_l']
    for idx, (x, y, s) in enumerate(specs):
        assert abs(x) - 0.56 * s > 3.0, f'Bush {idx} encroaches field: x={x}, s={s}'
        bm = bmesh.new()
        zb = meadow_z(x, y)
        puffs = [
            (0.0, 0.0, 0.25 * s, 0.34 * s, 0.31 * s, 0),
            (-0.24 * s, -0.06 * s, 0.20 * s, 0.26 * s, 0.24 * s, 1),
            (0.24 * s, 0.05 * s, 0.21 * s, 0.25 * s, 0.23 * s, 1),
            (0.02 * s, -0.05 * s, 0.37 * s, 0.22 * s, 0.19 * s, 2),
        ]
        for px, py, pz, rx, rz, mi in puffs:
            ox = x + px + (R() - 0.5) * 0.04
            oy = y + py + (R() - 0.5) * 0.04
            oz = zb + pz - 0.04
            prof = [
                (sin(pi * k / 5) * rx, -cos(pi * k / 5) * rz)
                for k in range(6)
            ]
            ph = R() * 6.28
            add_lathe_bm(
                bm, prof, seg=10, at=(ox, oy, oz),
                sx=1.0, sy=0.92 + R() * 0.14,
                wob=lambda a, z, p=ph: 1.0 + 0.05 * sin(3 * a + p),
                mat_idx=mi,
            )
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        make_obj(f'bush_{idx}', bm, None, 0, smooth=True, angle=85, mat_list=mats)


def build_flowers():
    # Small white and pink 5-petal flowers along both side edges (|X| > 3.0)
    clusters = [
        (-3.26, -3.12, 'flower_p'), (-3.42, -2.96, 'flower_w'), (-3.22, -2.72, 'flower_w'),
        (-3.52, -1.35, 'flower_p'), (-3.34, -1.16, 'flower_w'), (-3.44, -0.95, 'flower_p'),
        (-3.28, 0.96, 'flower_w'), (-3.48, 1.15, 'flower_p'), (-3.32, 1.38, 'flower_w'),
        (-3.36, 2.75, 'flower_p'), (-3.54, 2.95, 'flower_w'), (-3.28, 3.12, 'flower_p'),
        (-3.32, -3.95, 'flower_w'),
        (3.28, -3.05, 'flower_w'), (3.44, -2.86, 'flower_p'), (3.24, -2.62, 'flower_p'),
        (3.48, -1.25, 'flower_w'), (3.32, -1.06, 'flower_p'), (3.45, -0.85, 'flower_w'),
        (3.30, 1.02, 'flower_p'), (3.48, 1.20, 'flower_w'), (3.34, 1.42, 'flower_p'),
        (3.38, 2.82, 'flower_w'), (3.56, 3.00, 'flower_p'), (3.26, 3.18, 'flower_w'),
        (3.34, -3.88, 'flower_p'),
    ]
    mats = ['flower_w', 'flower_p', 'flower_c']
    bm = bmesh.new()
    for x, y, mname in clusters:
        assert abs(x) > 3.12, f'Flower encroaches field: x={x}'
        mi = 0 if mname == 'flower_w' else 1
        sc = 0.88 + R() * 0.34
        z = meadow_z(x, y) + 0.045 + R() * 0.03
        tilt = Matrix.Rotation(radians((R() - 0.5) * 18.0), 4, 'X') @ Matrix.Rotation(radians((R() - 0.5) * 18.0), 4, 'Y')
        rot0 = R() * 6.28
        for p_i in range(5):
            a = rot0 + 2.0 * pi * p_i / 5.0
            pdir = Vector((cos(a), sin(a), 0.16)).normalized()
            v0 = bm.verts.new(Vector((x, y, z)) + tilt @ (pdir * 0.015 * sc))
            perp = Vector((-sin(a), cos(a), 0.0))
            v1 = bm.verts.new(Vector((x, y, z)) + tilt @ (pdir * 0.068 * sc - perp * 0.038 * sc))
            v2 = bm.verts.new(Vector((x, y, z)) + tilt @ (pdir * 0.105 * sc))
            v3 = bm.verts.new(Vector((x, y, z)) + tilt @ (pdir * 0.068 * sc + perp * 0.038 * sc))
            f = bm.faces.new((v0, v1, v2, v3))
            f.material_index = mi
        # Tiny golden center button
        add_lathe_bm(
            bm,
            [(0.030 * sc, 0.0), (0.026 * sc, 0.022 * sc), (0.0, 0.030 * sc)],
            seg=6, at=(x, y, z), rot=tilt, mat_idx=2,
        )
    make_obj('flowers', bm, None, 0, smooth=True, angle=85, mat_list=mats)


# ------------------------------------------------------------ 5. Rounded layered pines
def build_pines():
    # Pines beside field: strictly |X| > 3.6
    # Pines behind & beside fort: strictly |X| > 3.4 or Y > 7.5
    specs = [
        # Left of field (|X| > 3.6)
        (-4.85, -3.15, 0.92), (-5.45, -1.35, 1.12), (-4.78, 0.55, 0.98),
        (-5.55, 2.35, 1.18), (-4.92, 3.85, 1.05),
        # Right of field (|X| > 3.6)
        (4.88, -3.05, 0.94), (5.52, -1.25, 1.10), (4.82, 0.65, 1.00),
        (5.60, 2.42, 1.16), (4.96, 3.92, 1.08),
        # Left & right beside fort (|X| > 3.4 even at widest bough tips)
        (-4.60, 5.45, 1.15), (-5.95, 5.15, 1.32), (-4.88, 6.85, 1.24), (-6.18, 7.10, 1.38),
        (4.62, 5.52, 1.14), (5.98, 5.20, 1.34), (4.90, 6.92, 1.26), (6.20, 7.15, 1.36),
        # Behind fort (Y > 7.5)
        (-5.65, 9.25, 1.48), (-3.85, 9.05, 1.35), (-2.15, 9.55, 1.44),
        (-0.35, 10.05, 1.56), (1.45, 9.55, 1.46), (3.15, 9.05, 1.36),
        (4.85, 9.20, 1.44), (6.15, 9.85, 1.42),
        (-4.45, 10.95, 1.58), (0.85, 11.35, 1.62),
    ]
    mats = ['trunk', 'pine_d', 'pine_m', 'pine_l']
    for idx, (x, y, s) in enumerate(specs):
        if y < 4.2:
            assert abs(x) > 3.6, f'Field pine {idx} too close: x={x}, y={y}'
        else:
            assert (abs(x) > 3.4 or y > 7.5), f'Fort pine {idx} inside fort pad: x={x}, y={y}'
        bm = bmesh.new()
        zb = meadow_z(x, y) - 0.10
        # Short tapered trunk
        add_lathe_bm(
            bm,
            [(0.18 * s, 0.0), (0.14 * s, 0.56 * s), (0.11 * s, 0.90 * s)],
            seg=7, at=(x, y, zb), mat_idx=0,
        )
        # 3 rounded, softly scalloped, layered dark green tiers (zero sharp cone facets)
        tiers = [
            (0.46 * s, 0.90 * s, 1.04 * s, 1, 0.0),
            (1.12 * s, 0.72 * s, 0.92 * s, 2, 0.39),
            (1.74 * s, 0.50 * s, 0.88 * s, 3, 0.78),
        ]
        for z_off, rad, hh, mi, phase in tiers:
            # Soft rounded convex skirt with smooth bottom tuck
            prof = [
                (0.0, 0.06 * hh),
                (0.92 * rad, 0.02 * hh),
                (1.02 * rad, 0.22 * hh),
                (0.76 * rad, 0.62 * hh),
                (0.0, hh),
            ]
            # Smooth harmonic lobes (8 lobes on 16 radial segments = silky round waves!)
            add_lathe_bm(
                bm, prof, seg=16, at=(x, y, zb + z_off),
                rot=Matrix.Rotation(phase + (R() - 0.5) * 0.25, 4, 'Z'),
                wob=lambda a, z, ph=phase: 1.0 + 0.075 * cos(8.0 * a + ph),
                mat_idx=mi,
            )
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        make_obj(f'pine_{idx}', bm, None, 0, smooth=True, angle=85, mat_list=mats)


# ------------------------------------------------------------ 6. Far blue-grey hills (Y > 12)
def build_hills():
    def hill_ridge(name, y_front, y_back, nx, ny, mat, h_fn):
        bm = bmesh.new()
        x0, x1 = -10.8, 10.8
        grid = []
        for j in range(ny + 1):
            v = j / ny
            y = y_front + (y_back - y_front) * v
            row = []
            for i in range(nx + 1):
                u = i / nx
                x = x0 + (x1 - x0) * u
                z = h_fn(x, v)
                row.append(bm.verts.new((x, y, z)))
            grid.append(row)
        for j in range(ny):
            for i in range(nx):
                bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
        make_obj(name, bm, mat, 0, smooth=True, angle=80)

    def near_h(x, v):
        env = sin(v * pi * 0.92)
        side = 2.6 * smoothstep((abs(x) - 2.2) / 4.2)
        peaks = (
            1.45 * math.exp(-((x + 5.6) / 2.6) ** 2)
            + 1.30 * math.exp(-((x - 5.9) / 2.7) ** 2)
            + 0.70 * math.exp(-((x + 1.8) / 2.4) ** 2)
            + 0.65 * math.exp(-((x - 2.2) / 2.5) ** 2)
        )
        base = 0.25 + (1.35 + side + peaks + 0.30 * sin(x * 0.85)) * env
        return base if v > 0.0 else 0.05

    def far_h(x, v):
        env = sin(v * pi * 0.95)
        peaks = (
            4.5 * math.exp(-((x + 5.4) / 2.5) ** 2)
            + 4.1 * math.exp(-((x - 5.6) / 2.6) ** 2)
            + 2.4 * math.exp(-((x + 9.2) / 2.8) ** 2)
            + 2.3 * math.exp(-((x - 9.4) / 2.9) ** 2)
            + 1.7 * math.exp(-((x - 0.3) / 3.8) ** 2)
        )
        base = 0.40 + (1.65 + peaks + 0.38 * sin(x * 0.7 + 0.8)) * env
        return base if v > 0.0 else 0.15

    hill_ridge('hills_near', 12.15, 14.35, 30, 5, 'hill_near', near_h)
    hill_ridge('hills_far', 13.75, 16.40, 32, 5, 'hill_far', far_h)


# ------------------------------------------------------------ 7. Three tile meshes (<= 300 tris each)
def build_tile_enemy():
    """Rounded-corner soft rose-red slab with raised lighter rim. 1.24x1.22x0.10, top Z=0.06."""
    hx, hy, r = TILE_W * 0.5, TILE_D * 0.5, 0.135
    outer = rounded_rect_ring(hx, hy, r, 3)  # 16 verts
    inner1 = rounded_rect_ring(hx - 0.032, hy - 0.032, max(0.05, r - 0.032), 3)
    inner2 = rounded_rect_ring(hx - 0.092, hy - 0.092, max(0.04, r - 0.088), 3)
    inner3 = rounded_rect_ring(hx - 0.116, hy - 0.116, max(0.03, r - 0.108), 3)
    bm = bmesh.new()
    # Materials: 0=tile_enemy_rim, 1=tile_enemy
    r0 = [bm.verts.new((x, y, TILE_BOT_Z)) for x, y in outer]
    r1 = [bm.verts.new((x * 0.996, y * 0.996, 0.032)) for x, y in outer]
    r2 = [bm.verts.new((x, y, TILE_TOP_Z)) for x, y in inner1]
    r3 = [bm.verts.new((x, y, TILE_TOP_Z)) for x, y in inner2]
    r4 = [bm.verts.new((x, y, TILE_TOP_Z - 0.005)) for x, y in inner3]
    n = len(outer)
    for i in range(n):
        ni = (i + 1) % n
        for q, mi in (
            ((r0[i], r0[ni], r1[ni], r1[i]), 0),
            ((r1[i], r1[ni], r2[ni], r2[i]), 0),
            ((r2[i], r2[ni], r3[ni], r3[i]), 0),
            ((r3[i], r3[ni], r4[ni], r4[i]), 1),
        ):
            f = bm.faces.new(q)
            f.material_index = mi
    f_top = bm.faces.new(r4)
    f_top.material_index = 1
    f_bot = bm.faces.new(list(reversed(r0)))
    f_bot.material_index = 0
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return make_obj('TileEnemy', bm, None, 1, smooth=True, angle=52, mat_list=['tile_enemy_rim', 'tile_enemy'])


def build_tile_player():
    """Warm cream-grey rounded-corner slab with engraved plus. 1.24x1.22x0.10, top Z=0.06. 240 tris."""
    hx, hy, cr = TILE_W * 0.5, TILE_D * 0.5, 0.14
    cx, cy = hx - cr, hy - cr
    L, W = 0.175, 0.052
    mid_lw = 0.5 * (L + W)

    # First quadrant (7 points, 0° to 90°), mirrored cleanly into 24-vertex strictly monotonic rings
    q1_cross = [
        (L, 0.0), (L, W), (mid_lw, W), (W, W), (W, mid_lw), (W, L), (0.0, L)
    ]
    q1_rect = [
        (hx, 0.0),
        (hx, cy),
        (cx + cr * cos(radians(22.5)), cy + cr * sin(radians(22.5))),
        (cx + cr * cos(radians(45.0)), cy + cr * sin(radians(45.0))),
        (cx + cr * cos(radians(67.5)), cy + cr * sin(radians(67.5))),
        (cx, hy),
        (0.0, hy),
    ]

    def expand_ring(q1):
        # 6 pts/quadrant = 24 unique CCW vertices
        pts = []
        pts += [(x, y) for x, y in q1[:6]]               # 0..5 (excludes +Y axis)
        pts += [(-x, y) for x, y in reversed(q1[1:])]    # 6..11 (starts at +Y axis, excludes -X axis)
        pts += [(-x, -y) for x, y in q1[:6]]             # 12..17 (starts at -X axis, excludes -Y axis)
        pts += [(x, -y) for x, y in reversed(q1[1:])]    # 18..23 (starts at -Y axis, excludes +X axis)
        return pts

    outer = expand_ring(q1_rect)
    top_rim = [(x * 0.942, y * 0.940) for x, y in outer]
    cross_lip = expand_ring(q1_cross)
    # Crisp vertical recessed cross walls (no overhang at inner cross corners)
    cross_bot = list(cross_lip)

    bm = bmesh.new()
    # Materials: 0=tile_player_rim, 1=tile_player, 2=tile_player_plus
    r0 = [bm.verts.new((x, y, TILE_BOT_Z)) for x, y in outer]
    r1 = [bm.verts.new((x, y, 0.038)) for x, y in outer]
    r2 = [bm.verts.new((x, y, TILE_TOP_Z)) for x, y in top_rim]
    r3 = [bm.verts.new((x, y, TILE_TOP_Z - 0.001)) for x, y in cross_lip]
    r4 = [bm.verts.new((x, y, TILE_TOP_Z - 0.015)) for x, y in cross_bot]
    n = len(outer)  # 24
    for i in range(n):
        ni = (i + 1) % n
        for q, mi in (
            ((r0[i], r0[ni], r1[ni], r1[i]), 0),
            ((r1[i], r1[ni], r2[ni], r2[i]), 0),
            ((r2[i], r2[ni], r3[ni], r3[i]), 1),
            ((r3[i], r3[ni], r4[ni], r4[i]), 2),
        ):
            f = bm.faces.new(q)
            f.material_index = mi
    v_top_c = bm.verts.new((0.0, 0.0, TILE_TOP_Z - 0.015))
    v_bot_c = bm.verts.new((0.0, 0.0, TILE_BOT_Z))
    for i in range(n):
        ni = (i + 1) % n
        ft = bm.faces.new((r4[i], r4[ni], v_top_c))
        ft.material_index = 2
        fb = bm.faces.new((r0[ni], r0[i], v_bot_c))
        fb.material_index = 0
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return make_obj(
        'TilePlayer', bm, None, 2, smooth=True, angle=46,
        mat_list=['tile_player_rim', 'tile_player', 'tile_player_plus'],
    )


def build_tile_reserve():
    """Light wood rounded-corner slab with braided rope rim. 1.24x1.22x0.10, top Z=0.06. 252 tris."""
    # Inner wood slab (16 verts, slightly inside the rope rim)
    whx, why, wr = TILE_W * 0.5 - 0.036, TILE_D * 0.5 - 0.036, 0.125
    outer = rounded_rect_ring(whx, why, wr, 3)  # 16 verts
    bevel = rounded_rect_ring(whx - 0.025, why - 0.025, max(0.05, wr - 0.025), 3)
    bm = bmesh.new()
    # Materials: 0=tile_reserve (wood), 1=tile_rope
    r0 = [bm.verts.new((x, y, TILE_BOT_Z)) for x, y in outer]
    r1 = [bm.verts.new((x, y, 0.044)) for x, y in outer]
    r2 = [bm.verts.new((x, y, TILE_TOP_Z - 0.008)) for x, y in bevel]
    n = len(outer)
    for i in range(n):
        ni = (i + 1) % n
        for q in ((r0[i], r0[ni], r1[ni], r1[i]), (r1[i], r1[ni], r2[ni], r2[i])):
            f = bm.faces.new(q)
            f.material_index = 0
    ft = bm.faces.new(r2)
    ft.material_index = 0
    fb = bm.faces.new(list(reversed(r0)))
    fb.material_index = 0

    # Closed braided rope loop around perimeter (20 points x 4-seg twisted profile = 160 tris)
    rhx, rhy, rr = TILE_W * 0.5 - 0.038, TILE_D * 0.5 - 0.038, 0.135
    rope_pts = rounded_rect_ring(rhx, rhy, rr, 4)  # 20 verts
    nr = len(rope_pts)
    seg = 4
    rx_t, rz_t = 0.038, 0.036
    z_c = TILE_TOP_Z - rz_t  # top sits at exact Z=0.060
    rings = []
    for i in range(nr):
        p_prev = Vector((rope_pts[(i - 1) % nr][0], rope_pts[(i - 1) % nr][1], z_c))
        p_curr = Vector((rope_pts[i][0], rope_pts[i][1], z_c))
        p_next = Vector((rope_pts[(i + 1) % nr][0], rope_pts[(i + 1) % nr][1], z_c))
        tang = (p_next - p_prev).normalized()
        up = Vector((0.0, 0.0, 1.0))
        out = tang.cross(up).normalized()
        twist = i * 0.7854  # 45° spiral per segment for rope weave silhouette
        row = []
        for k in range(seg):
            a = 2.0 * pi * k / seg + twist
            wob = 1.0 + 0.12 * sin(2.0 * a + twist)
            row.append(bm.verts.new(p_curr + out * (cos(a) * rx_t * wob) + up * (sin(a) * rz_t * wob)))
        rings.append(row)
    for i in range(nr):
        ni = (i + 1) % nr
        for k in range(seg):
            nk = (k + 1) % seg
            f = bm.faces.new((rings[i][k], rings[ni][k], rings[ni][nk], rings[i][nk]))
            f.material_index = 1

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return make_obj('TileReserve', bm, None, 3, smooth=True, angle=85, mat_list=['tile_reserve', 'tile_rope'])


# ------------------------------------------------------------ build & bake atlas
def bake_atlas(joined, path, size=2048, samples=16):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = samples
    try:
        prefs = bpy.context.preferences.addons['cycles'].preferences
        prefs.compute_device_type = 'METAL'
        prefs.get_devices()
        for d in prefs.devices:
            d.use = True
        sc.cycles.device = 'GPU'
    except Exception as e:
        print('CPU', e)
    img = bpy.data.images.new('Field_tex', size, size)
    for m in joined.data.materials:
        n = m.node_tree.nodes.new('ShaderNodeTexImage')
        n.image = img
        m.node_tree.nodes.active = n
    bpy.ops.object.select_all(action='DESELECT')
    joined.select_set(True)
    bpy.context.view_layer.objects.active = joined
    bpy.ops.object.bake(type='EMIT', margin=6)
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()

    mat_out = bpy.data.materials.new('Field_mat')
    mat_out.use_nodes = True
    nt = mat_out.node_tree
    bsdf = nt.nodes['Principled BSDF']
    tex = nt.nodes.new('ShaderNodeTexImage')
    tex.image = img
    nt.links.new(tex.outputs[0], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 0.88
    joined.data.materials.clear()
    joined.data.materials.append(mat_out)
    for p in joined.data.polygons:
        p.material_index = 0
    return mat_out


def main():
    os.makedirs(OUT, exist_ok=True)
    build_meadow()
    build_court()
    build_wall()
    build_shield_emblem()
    build_banners()
    build_boulders()
    build_bushes()
    build_flowers()
    build_pines()
    build_hills()

    t_enemy = build_tile_enemy()
    t_player = build_tile_player()
    t_reserve = build_tile_reserve()

    # Check triangle counts before joining
    names = {0: 'Scene', 1: 'TileEnemy', 2: 'TilePlayer', 3: 'TileReserve'}
    tris_by_part = {0: 0, 1: 0, 2: 0, 3: 0}
    for o, pid in PART_OBJS:
        o.data.calc_loop_triangles()
        tris_by_part[pid] += len(o.data.loop_triangles)
    for pid, total in tris_by_part.items():
        print(f'TRIS {names[pid]}: {total}')
    assert tris_by_part[0] <= 26000, f'Scene exceeds 26000 tris: {tris_by_part[0]}'
    for pid in (1, 2, 3):
        assert tris_by_part[pid] <= 300, f'{names[pid]} exceeds 300 tris: {tris_by_part[pid]}'

    # Move the three tiles high & apart during baking so AO rays stay isolated
    bake_offsets = {
        0: Vector((0.0, 0.0, 0.0)),
        1: Vector((-5.0, 0.0, 28.0)),
        2: Vector((0.0, 0.0, 28.0)),
        3: Vector((5.0, 0.0, 28.0)),
    }
    t_enemy.location = bake_offsets[1]
    t_player.location = bake_offsets[2]
    t_reserve.location = bake_offsets[3]
    bpy.context.view_layer.update()

    # Tag each object's faces with its target part_id and join for a single 2048 UV atlas
    bpy.ops.object.select_all(action='DESELECT')
    for o, pid in PART_OBJS:
        at = o.data.attributes.new('part_id', 'INT', 'FACE')
        at.data.foreach_set('value', [pid] * len(o.data.polygons))
        o.select_set(True)
    joined = PART_OBJS[0][0]
    bpy.context.view_layer.objects.active = joined
    bpy.ops.object.join()
    joined.name = 'FieldAtlas'

    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.quads_convert_to_tris()
    bpy.ops.uv.smart_project(angle_limit=radians(66), island_margin=0.0028, area_weight=0.25)
    bpy.ops.object.mode_set(mode='OBJECT')

    m_baked = bake_atlas(joined, os.path.join(OUT, 'Field.png'), size=2048, samples=16)

    # Split back into the four exact named meshes, all located at origin (0, 0, 0)
    src = joined.data
    ids = [0] * len(src.polygons)
    src.attributes['part_id'].data.foreach_get('value', ids)
    co = np.empty(len(src.vertices) * 3)
    src.vertices.foreach_get('co', co)
    co = co.reshape(-1, 3)
    uvl = src.uv_layers.active.data

    by_part = {0: [], 1: [], 2: [], 3: []}
    for p in src.polygons:
        by_part[ids[p.index]].append(p)

    for pid in (0, 1, 2, 3):
        ps = by_part[pid]
        vi = {}
        for p in ps:
            for v in p.vertices:
                vi.setdefault(v, len(vi))
        off = np.array([bake_offsets[pid].x, bake_offsets[pid].y, bake_offsets[pid].z])
        pts = co[list(vi)] - off
        me = bpy.data.meshes.new(names[pid])
        me.from_pydata(pts.tolist(), [], [[vi[v] for v in p.vertices] for p in ps])
        uv = me.uv_layers.new(name='UVMap')
        uv.data.foreach_set('uv', [x for p in ps for l in p.loop_indices for x in uvl[l].uv])
        me.materials.append(m_baked)
        me.polygons.foreach_set('use_smooth', [p.use_smooth for p in ps])
        me.update()
        ob = bpy.data.objects.new(names[pid], me)
        ob.location = (0.0, 0.0, 0.0)
        bpy.context.collection.objects.link(ob)
        me.calc_loop_triangles()
        print(f'FINAL {ob.name}: tris={len(me.loop_triangles)} verts={len(me.vertices)}')

    bpy.data.objects.remove(joined)
    bpy.ops.file.pack_all()
    blend_path = os.path.join(OUT, 'field.blend')
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    print(f'SAVED {blend_path}')


if __name__ == '__main__':
    main()
