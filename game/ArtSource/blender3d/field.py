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
TILE_W, TILE_D, TILE_H = 1.28, 1.24, 0.13
TILE_TOP_Z = 0.06
TILE_BOT_Z = TILE_TOP_Z - TILE_H  # -0.07

# Bake isolation offsets so tile shaders can compute exact local coordinates after joining
BAKE_OFFSETS = {
    0: Vector((0.0, 0.0, 0.0)),
    1: Vector((-5.0, 0.0, 28.0)),
    2: Vector((0.0, 0.0, 28.0)),
    3: Vector((5.0, 0.0, 28.0)),
}

# ------------------------------------------------------------ materials
# Warm, soft, hand-painted Cycles EMIT shaders matching .worker/ref/T69_close.png (right).
# Every material uses only proven node types/sockets from kit3d.py.
FIELD_PALETTE = {
    'meadow':          ('#486927', '#82a042', '#9ab64d', '#b6cc62', 'meadow'),
    'tuft':            ('#3b5a22', '#5c8132', '#7da243', '#9bbd56', 'soft'),
    'tuft_l':          ('#54762a', '#7c9f3e', '#9ec052', '#bfd96e', 'soft'),
    'court':           ('#98866c', '#c7b595', '#e0d0b2', '#f2e8d2', 'block'),
    'court2':          ('#887760', '#b7a385', '#d2c0a2', '#e7dbc3', 'block'),
    'court3':          ('#7b6d58', '#a69478', '#c2b093', '#d9cab0', 'block'),
    'wall_stone':      ('#846f54', '#c1ab89', '#dcc8a4', '#f0e2c6', 'block'),
    'wall_stone2':     ('#756149', '#b19a79', '#ceb997', '#e5d6b9', 'block'),
    'mortar':          ('#5f5140', '#7c6b56', '#907e67', '#a39179', 'block'),
    'boulder':         ('#5c554d', '#928a7f', '#bab2a5', '#dad2c5', 'stone'),
    'boulder2':        ('#524c45', '#837c72', '#aba498', '#ccc5b9', 'stone'),
    'bush_d':          ('#234219', '#3d6625', '#5d8635', '#83ab4e', 'foliage'),
    'bush_m':          ('#2f5520', '#507b2e', '#749f41', '#9ec45e', 'foliage'),
    'bush_l':          ('#406926', '#679338', '#8eb64f', '#bad970', 'foliage'),
    'pine_d':          ('#16312d', '#22473f', '#326053', '#4c7f6b', 'pine'),
    'pine_m':          ('#1c3d35', '#2c564a', '#40715f', '#5d9279', 'pine'),
    'pine_l':          ('#254a3e', '#386856', '#50856d', '#73aa8c', 'pine'),
    'trunk':           ('#3a2216', '#653f28', '#845436', '#a9774e', 'plank'),
    'post':            ('#452a19', '#774c2e', '#9b6840', '#c49262', 'plank'),
    'banner_blue':     ('#1a3d73', '#2e66b0', '#4e8ce0', '#89bdf6', 'cloth'),
    'banner_gold':     ('#945c14', '#d6972a', '#f2c452', '#ffeda8', 'metal'),
    'shield_face':     ('#462614', '#764624', '#9b6136', '#c08452', 'plank'),
    'shield_gold':     ('#905812', '#d29326', '#f0c04e', '#ffeba4', 'metal'),
    'sword_blade':     ('#76808e', '#b8c3ce', '#e4eaf0', '#ffffff', 'metal'),
    'laurel_gold':     ('#9a6614', '#dca32a', '#f7cd5a', '#fff0a4', 'metal'),
    'flower_w':        ('#c8c5b8', '#ecebe1', '#faf9f4', '#ffffff', 'soft'),
    'flower_p':        ('#b56678', '#e496a6', '#f6c2cc', '#ffe6ec', 'soft'),
    'flower_y':        ('#c88b16', '#f2be2e', '#ffe066', '#fff5b8', 'soft'),
    'flower_c':        ('#b57012', '#e8a224', '#ffd24c', '#fff09e', 'soft'),
    'hill_near':       ('#516878', '#70899a', '#96b0be', '#c7dbe5', 'hill'),
    'hill_far':        ('#738fa0', '#9ab4c4', '#c1d6e2', '#e4f0f6', 'hill_far'),
    'tile_enemy':      ('#6e3b36', '#a8625c', '#b8726a', '#cf8e85', 'tile_enemy'),
    'tile_enemy_rim':  ('#7d4741', '#c4837a', '#d2958c', '#e2aca3', 'tile_enemy_rim'),
    'tile_player':     ('#7d715f', '#b9ab95', '#cabda6', '#dfd2bc', 'tile_player'),
    'tile_player_rim': ('#8b7e6b', '#d8cbb4', '#e5dac4', '#f2e8d5', 'tile_player_rim'),
    'tile_player_plus':('#4e4236', '#6b5d4d', '#827260', '#9b8a77', 'tile_recess'),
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

    def sub(a, b):
        n = nd('ShaderNodeMath', operation='SUBTRACT')
        for i, x in enumerate((a, b)):
            if hasattr(x, 'node'):
                L.new(x, n.inputs[i])
            else:
                val(n.inputs[i], x)
        return n.outputs[0]

    def maxv(a, b):
        n = nd('ShaderNodeMath', operation='MAXIMUM')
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

    def nz(scale, detail=3, stretch=None, dist=0.0, rot_z=0.0):
        n = nd('ShaderNodeTexNoise')
        val(n.inputs['Scale'], scale)
        val(n.inputs['Detail'], detail)
        val(n.inputs['Distortion'], dist)
        vec = pos
        if abs(rot_z) > 1e-5:
            mr = nd('ShaderNodeMapping')
            val(mr.inputs['Rotation'], (0.0, 0.0, rot_z))
            L.new(vec, mr.inputs[0])
            vec = mr.outputs[0]
        if stretch:
            mp = nd('ShaderNodeMapping')
            val(mp.inputs['Scale'], stretch)
            L.new(vec, mp.inputs[0])
            vec = mp.outputs[0]
        L.new(vec, n.inputs[0])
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
        # Clean flat painted green with large soft light and dark areas (no blurry mottled noise)
        col = M
        col = mix(col, H, rng(nz(0.20, 1, dist=0.0), 0.34, 0.72, 0.0, 0.62))
        col = mix(col, lin('#708d37'), rng(nz(0.32, 1, dist=0.0), 0.42, 0.78, 0.0, 0.45))

        # Warmer, lighter clearing near the playable tiles
        tile_x = rng(ax, 3.05, 1.35, 0.0, 1.0)
        tile_y = mul(rng(py, -4.35, -3.15, 0.0, 1.0), rng(py, 4.35, 2.95, 0.0, 1.0))
        col = mix(col, lin('#a7bd56'), mul(mul(tile_x, tile_y), 0.48))

        # Calm flat warm-earth strip subtly curving along the middle wall
        wall_path = mul(
            rng(absv(add(py, 0.46)), 0.56, 0.14, 0.0, 1.0),
            rng(ax, 3.0, 1.3, 0.0, 0.32),
        )
        col = mix(col, lin('#a49b6c'), wall_path)

        # Clean calm warm earthy-olive ground between enemy tiles (flat, no voronoi crack noise)
        e_mx = rng(ax, 3.12, 2.52, 0.0, 1.0)
        e_my_lo = rng(py, 0.18, 0.62, 0.0, 1.0)
        e_my_hi = rng(py, 3.98, 3.42, 0.0, 1.0)
        enemy_mask = mul(e_mx, mul(e_my_lo, e_my_hi))
        col = mix(col, lin('#948d68'), mul(enemy_mask, 0.58))

        # Darker cool-mossy grass framing outer edges, lower corners, and elevated banks
        side_fade = rng(ax, 2.68, 4.35, 0.0, 0.72)
        corner_fade = mul(rng(ax, 2.15, 4.0, 0.0, 1.0), rng(py, -2.0, -5.2, 0.0, 0.58))
        elev_fade = rng(pz, 0.08, 0.48, 0.0, 0.42)
        col = mix(col, lin('#496b27'), side_fade)
        col = mix(col, lin('#3d5d21'), corner_fade)
        col = mix(col, lin('#3f6023'), mul(elev_fade, 0.55))

        # Soft subtle sage softening toward the horizon edge behind the fort
        edge_soft = rng(py, 6.25, 7.60, 0.0, 0.24)
        col = mix(col, lin('#6f8c5e'), edge_soft)

        # Ground contact shadows under wall, flagstones, boulders, bushes, pines, banners
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.78)
        col = mix(lin('#304a1b'), col, rng(ao.outputs[1], 0.18, 0.94))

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

    elif kind in ('hill', 'hill_far'):
        sep_p = nd('ShaderNodeSeparateXYZ')
        L.new(pos, sep_p.inputs[0])
        # Use screen-height v = 0.743*y + 0.669*z so shading matches the camera view exactly
        v_scr = add(mul(sep_p.outputs[1], 0.743), mul(sep_p.outputs[2], 0.669))
        v_lo = 5.45 if kind == 'hill' else 5.85
        v_hi = 7.25 if kind == 'hill' else 7.35
        h_fade = rng(v_scr, v_lo, v_hi, 0.0, 0.90)
        col = mix(S, M, h_fade)
        # Crisp faceted alpine lighting: strong left-facing sun gives light/dark blue-grey planes
        dd_sky = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT')
        L.new(geo.outputs['Normal'], dd_sky.inputs[0])
        val(dd_sky.inputs[1], Vector((-0.95, -0.10, 0.28)).normalized())
        sky_lit = rng(dd_sky.outputs['Value'], -0.22, 0.34, 0.0, 1.0)
        col = mix(col, H, mul(sky_lit, 0.85))
        col = mix(col, E, mul(rng(v_scr, v_lo + 0.55, v_hi, 0.0, 0.75), sky_lit))
        if kind == 'hill_far':
            # Soft pale blue aerial wash across the distant ridge peaks
            col = mix(col, lin('#dfeef6'), rng(v_scr, 6.20, 7.35, 0.0, 0.58))

    elif kind == 'stone':
        col = mix(col, S, rng(nz(4.2, 4, dist=0.45), 0.52, 0.72, 0.0, 0.48))
        col = mix(col, E, rng(nz(6.5, 3, dist=0.35), 0.55, 0.74, 0.0, 0.32))
        col = mix(col, H, rng(sun_dot, 0.48, 0.86, 0.0, 0.52))
        col = mix(col, E, rng(sun_dot, 0.78, 0.96, 0.0, 0.44))
        col = mix(col, lin('#6f8838'), mul(rng(top, 0.62, 0.96, 0.0, 0.34), rng(nz(2.8, 3), 0.54, 0.72)))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.52)
        col = mix(lin('#39342f'), col, rng(ao.outputs[1], 0.14, 0.92))
        bv = nd('ShaderNodeBevel', samples=8)
        val(bv.inputs[0], 0.036)
        d = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT')
        L.new(bv.outputs[0], d.inputs[0])
        L.new(geo.outputs['Normal'], d.inputs[1])
        col = mix(col, E, mul(rng(d.outputs['Value'], 0.985, 0.80), 0.62))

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

    elif kind in ('tile_enemy', 'tile_enemy_rim', 'tile_player', 'tile_player_rim'):
        is_rim = kind.endswith('_rim')
        off = BAKE_OFFSETS[1] if kind.startswith('tile_enemy') else BAKE_OFFSETS[2]
        sep_p = nd('ShaderNodeSeparateXYZ')
        L.new(pos, sep_p.inputs[0])
        lx = absv(sub(sep_p.outputs[0], off.x))
        ly = absv(sub(sep_p.outputs[1], off.y))
        lz = sub(sep_p.outputs[2], off.z)

        # Keep exact target midtones dominant while adding stone mottling
        col = mix(M, S, rng(nz(5.2, 4, dist=0.65), 0.52, 0.72, 0.0, 0.34 if not is_rim else 0.28))
        col = mix(col, H, rng(nz(7.8, 3, dist=0.5), 0.52, 0.72, 0.0, 0.26))

        # Hand-painted angled hairline scratches (dark groove + subtle light highlight lip)
        sc1 = nz(5.0, 2, (1.1, 15.0, 2.0), 0.35, 0.58)
        sc2 = nz(6.2, 2, (1.2, 13.0, 2.0), 0.30, -0.76)
        sc_d1 = rng(sc1, 0.71, 0.755, 0.0, 0.58)
        sc_d2 = rng(sc2, 0.72, 0.765, 0.0, 0.52)
        sc_h1 = rng(sc1, 0.675, 0.708, 0.0, 0.28)
        sc_dark = maxv(sc_d1, sc_d2)
        col = mix(col, S, sc_dark)
        col = mix(col, E, sc_h1)

        # Worn corners & chipped edges (computed in exact local tile coordinates)
        corner_d = add(mul(lx, 1.56), mul(ly, 1.61))
        worn_c = mul(rng(corner_d, 1.38, 1.72, 0.0, 1.0), rng(nz(10.0, 3, dist=0.5), 0.34, 0.68, 0.35, 1.0))
        chip_c = mul(rng(corner_d, 1.52, 1.78, 0.0, 1.0), rng(nz(14.0, 3, dist=0.4), 0.54, 0.72, 0.0, 0.55))
        col = mix(col, E, mul(worn_c, 0.42 if is_rim else 0.26))
        col = mix(col, S, chip_c)

        # Thicker stone vertical edge darkening near bottom & crisp top bevel highlight
        side_dark = rng(lz, 0.025, -0.05, 0.0, 0.62 if is_rim else 0.36)
        col = mix(col, S, side_dark)
        col = mix(col, E, rng(sun_dot, 0.58, 0.94, 0.0, 0.22 if is_rim else 0.16))
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        val(ao.inputs['Distance'], 0.16)
        col = mix(tuple(a * 0.58 for a in S[:3]) + (1.0,), col, rng(ao.outputs[1], 0.16, 0.92))
        bv = nd('ShaderNodeBevel', samples=8)
        val(bv.inputs[0], 0.022 if is_rim else 0.016)
        d = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT')
        L.new(bv.outputs[0], d.inputs[0])
        L.new(geo.outputs['Normal'], d.inputs[1])
        col = mix(col, E, mul(rng(d.outputs['Value'], 0.985, 0.82), 0.48 if is_rim else 0.28))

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

    # Gentle rolling meadow banks along both sides; stays flat behind fort so horizon holds near v=5.6
    side_lift = 0.26 * smoothstep((abs(x) - 3.15) / 2.2)
    front_dip = -0.10 * smoothstep((-5.8 - y) / 3.2)
    roll = (
        0.09 * sin(0.62 * x + 0.35 * y)
        + 0.06 * sin(0.45 * y - 0.50 * x + 1.1)
    )
    return blend * (side_lift + front_dip + roll * 0.65)


def chamfer_block(name, cx, cy, z0, z1, w, d, mat_name, rz=0.0, ch=0.025, j=0.010, bottom=False, rx=0.0, ry=0.0):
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
    rot = Matrix.Rotation(rz, 4, 'Z') @ Matrix.Rotation(ry, 4, 'Y') @ Matrix.Rotation(rx, 4, 'X')
    bm.transform(Matrix.Translation((cx, cy, 0.0)) @ rot)
    return make_obj(name, bm, mat_name, 0, smooth=True, angle=38)


def chamfer_poly_stone(name, cx, cy, z0, z1, pts_xy, mat_name, rz=0.0, ch=0.022, j=0.008):
    """Irregular convex polygonal flagstone with beveled top edge (no wasted bottom face)."""
    c = min(ch, (z1 - z0) * 0.45)
    bm = bmesh.new()
    r0, r1, r2 = [], [], []
    for px, py in pts_xy:
        jx = j * (R() - 0.5) * 2.0
        jy = j * (R() - 0.5) * 2.0
        rad = max(0.08, hypot(px, py))
        k = max(0.62, 1.0 - c / rad)
        r0.append(bm.verts.new((px + jx, py + jy, z0)))
        r1.append(bm.verts.new((px + jx, py + jy, z1 - c)))
        r2.append(bm.verts.new((px * k + jx * 0.6, py * k + jy * 0.6, z1 + j * (R() - 0.5) * 0.5)))
    n = len(pts_xy)
    for i in range(n):
        ni = (i + 1) % n
        bm.faces.new((r0[i], r0[ni], r1[ni], r1[i]))
        bm.faces.new((r1[i], r1[ni], r2[ni], r2[i]))
    bm.faces.new(r2)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.transform(Matrix.Translation((cx, cy, 0.0)) @ Matrix.Rotation(rz, 4, 'Z'))
    return make_obj(name, bm, mat_name, 0, smooth=True, angle=40)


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
    # Meadow ends at an uneven soft horizon around y ~ 7.46..7.62 (v ~ 5.55..5.66).
    nx, ny = 28, 38
    x0, x1 = -5.4, 5.4
    y0 = -9.6
    bm = bmesh.new()
    grid = []
    for j in range(ny + 1):
        t = j / ny
        # Tighten the last 2 rows right along the top edge for a soft rolled-off horizon
        if j == ny:
            edge_drop = -0.18
        elif j == ny - 1:
            edge_drop = -0.04
        else:
            edge_drop = 0.0
        row = []
        for i in range(nx + 1):
            x = x0 + (x1 - x0) * i / nx
            y_top = (
                7.46
                + 0.09 * sin(x * 1.15 + 0.5)
                + 0.05 * sin(x * 2.55 - 0.9)
                + 0.03 * sin(x * 4.30 + 1.1)
            )
            if j == ny:
                y = y_top
            elif j == ny - 1:
                y = y_top - 0.14
            else:
                y = y0 + (y_top - 0.28 - y0) * (j / (ny - 2))
            row.append(bm.verts.new((x, y, meadow_z(x, y) + edge_drop)))
        grid.append(row)
    for j in range(ny):
        for i in range(nx):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
    make_obj('meadow', bm, 'meadow', 0, smooth=True, angle=80)

    # Sparse crisp little blade marks & small tufts (wall gaps, flagstones, outer meadow & open grass)
    bm_t = bmesh.new()
    tuft_pts = []
    # Side edge tufts (outside tile zone |x| > 2.86)
    for side in (-1.0, 1.0):
        for k in range(11):
            y = -4.9 + k * 0.88 + (R() - 0.5) * 0.26
            x = side * (2.94 + R() * 0.42)
            tuft_pts.append((x, y, 0.86, 0 if (k % 2 == 0) else 1))
    # Wall gaps & base tufts
    wall_tufts = [
        (-2.42, -0.02, 1.05, 0), (-2.42, 0.08, 0.86, 1), (-2.38, -0.18, 0.78, 0),
        (-1.05, -0.02, 1.08, 0), (-1.05, 0.09, 0.84, 1), (-1.02, -0.18, 0.80, 1),
        (1.06, -0.02, 1.06, 0), (1.06, 0.09, 0.86, 1), (1.03, -0.18, 0.78, 0),
        (2.44, -0.02, 1.04, 0), (2.44, 0.08, 0.88, 1), (2.40, -0.18, 0.80, 1),
        (-1.65, -0.25, 0.76, 1), (1.68, -0.25, 0.78, 0),
    ]
    tuft_pts.extend(wall_tufts)
    # Flagstone outer-fade tufts
    flag_tufts = [
        (-2.52, 3.60, 0.72, 1), (-2.12, 4.18, 0.78, 0), (-1.78, 3.54, 0.70, 1),
        (2.56, 3.62, 0.74, 1), (2.16, 4.22, 0.76, 0), (1.82, 3.56, 0.70, 1),
        (-2.78, 4.46, 0.82, 0), (2.78, 4.44, 0.80, 0),
    ]
    tuft_pts.extend(flag_tufts)
    # Sparse crisp little painted blade marks in the open grass bands (never overlapping tiles)
    blade_marks = [
        (-2.45, -0.58, 0.46, 0), (-1.35, -0.62, 0.42, 1), (-0.42, -0.64, 0.44, 0),
        (0.55, -0.60, 0.42, 1), (1.48, -0.62, 0.46, 0), (2.48, -0.56, 0.42, 1),
        (-2.10, 0.56, 0.40, 0), (-0.92, 0.58, 0.38, 1), (0.85, 0.58, 0.40, 0), (2.15, 0.54, 0.38, 1),
        (-1.52, -3.72, 0.42, 0), (-0.30, -3.76, 0.40, 1), (0.98, -3.74, 0.42, 0), (2.22, -3.70, 0.38, 1),
        (-1.95, -5.32, 0.52, 0), (-0.75, -5.36, 0.48, 1), (0.35, -5.38, 0.50, 0), (1.92, -5.34, 0.48, 1),
    ]
    tuft_pts.extend(blade_marks)

    for x, y, sc_t, mi in tuft_pts:
        z = meadow_z(x, y) - 0.015
        for b_i in range(3):
            ang = (2.0 * pi * b_i / 3.0) + (R() - 0.5) * 0.55
            h = (0.14 + R() * 0.10) * sc_t
            w = (0.044 + R() * 0.018) * sc_t
            lean = (0.068 + R() * 0.055) * sc_t
            ox = cos(ang) * w
            oy = sin(ang) * w
            lx = -sin(ang) * lean
            ly = cos(ang) * lean
            v0 = bm_t.verts.new((x - ox, y - oy, z))
            v1 = bm_t.verts.new((x + ox, y + oy, z))
            v2 = bm_t.verts.new((x + lx, y + ly, z + h))
            f1 = bm_t.faces.new((v0, v1, v2))
            f1.material_index = mi
            # Back blade face so visible from all camera angles
            v0b = bm_t.verts.new((x + ox, y + oy, z))
            v1b = bm_t.verts.new((x - ox, y - oy, z))
            v2b = bm_t.verts.new((x + lx + cos(ang) * 0.010, y + ly + sin(ang) * 0.010, z + h))
            f2 = bm_t.faces.new((v0b, v1b, v2b))
            f2.material_index = mi
    make_obj('tufts', bm_t, None, 0, smooth=False, mat_list=['tuft', 'tuft_l'])


# ------------------------------------------------------------ 2. Irregular flagstone pavement
def build_court():
    # Irregular flagstones clustered in front of fort gate & torches, fading outward into grass.
    # (cx, cy, rx, ry, sides, rz, top_z, mat)
    stones = [
        # Center apron right in front of gate
        (0.00, 4.46, 0.36, 0.25, 6, 0.08, 0.044, 'court'),
        (-0.62, 4.48, 0.33, 0.23, 6, -0.14, 0.042, 'court2'),
        (0.64, 4.46, 0.34, 0.24, 5, 0.16, 0.040, 'court'),
        (-0.34, 4.02, 0.32, 0.22, 6, 0.22, 0.041, 'court2'),
        (0.36, 3.98, 0.35, 0.23, 6, -0.18, 0.043, 'court'),
        (-0.98, 4.08, 0.28, 0.21, 5, 0.30, 0.036, 'court'),
        (1.02, 4.05, 0.30, 0.21, 6, -0.26, 0.037, 'court2'),
        (0.02, 3.66, 0.27, 0.19, 5, 0.12, 0.034, 'court3'),
        (-0.66, 3.64, 0.24, 0.18, 5, -0.32, 0.031, 'court2'),
        (0.68, 3.63, 0.25, 0.18, 6, 0.28, 0.032, 'court'),
        # Slightly looser inner wing stones around & past torches
        (-1.26, 4.44, 0.28, 0.21, 5, -0.22, 0.038, 'court2'),
        (1.28, 4.42, 0.29, 0.22, 6, 0.19, 0.037, 'court3'),
        (-1.56, 3.98, 0.24, 0.18, 5, 0.42, 0.032, 'court'),
        (1.60, 3.96, 0.25, 0.19, 5, -0.38, 0.033, 'court2'),
        (-1.26, 3.60, 0.21, 0.16, 5, 0.18, 0.028, 'court3'),
        (1.26, 3.58, 0.22, 0.16, 5, -0.24, 0.029, 'court'),
        # Outer sparse stepping flagstones fading into grass (wide earthy/grassy gaps)
        (-1.92, 4.30, 0.22, 0.17, 5, 0.35, 0.030, 'court3'),
        (1.94, 4.28, 0.23, 0.17, 6, -0.30, 0.030, 'court'),
        (-2.20, 3.88, 0.20, 0.15, 5, -0.45, 0.027, 'court2'),
        (2.22, 3.85, 0.19, 0.15, 5, 0.40, 0.026, 'court3'),
        (-2.54, 4.18, 0.18, 0.13, 5, 0.55, 0.024, 'court'),
        (2.58, 4.14, 0.17, 0.13, 5, -0.48, 0.025, 'court2'),
        (-2.76, 3.74, 0.14, 0.11, 5, -0.28, 0.022, 'court3'),
        (2.78, 3.70, 0.15, 0.11, 5, 0.34, 0.022, 'court2'),
        (-1.82, 3.55, 0.15, 0.12, 5, -0.52, 0.023, 'court2'),
        (1.86, 3.56, 0.16, 0.12, 5, 0.46, 0.023, 'court3'),
        # Small filler pebble chips near central apron for organic look
        (-0.28, 4.74, 0.20, 0.14, 5, 0.20, 0.032, 'court3'),
        (0.32, 4.72, 0.22, 0.15, 5, -0.15, 0.034, 'court2'),
        (-0.92, 4.68, 0.16, 0.12, 5, 0.40, 0.029, 'court'),
        (0.95, 4.68, 0.17, 0.12, 5, -0.35, 0.029, 'court3'),
    ]
    for idx, (cx, cy, rx, ry, sides, rz, top_z, mat) in enumerate(stones):
        pts = []
        a0 = R() * 0.4
        for k in range(sides):
            a = a0 + 2.0 * pi * k / sides + (R() - 0.5) * 0.28
            rad_k = 0.86 + R() * 0.24
            pts.append((cos(a) * rx * rad_k, sin(a) * ry * rad_k))
        chamfer_poly_stone(
            f'court_{idx}', cx, cy, -0.04, top_z, pts, mat,
            rz=rz, ch=0.024, j=0.008,
        )


# ------------------------------------------------------------ 3. Chunky uneven wall + shield + banners
def build_wall():
    # Segmented low mortar bed leaving genuine open gaps for grass around X=-2.42, -1.05, +1.06, +2.44
    core_segs = [
        (-2.96, 0.72), (-1.74, 0.96), (0.00, 1.72), (1.76, 0.96), (2.97, 0.72),
    ]
    for i, (cx, w) in enumerate(core_segs):
        chamfer_block(f'wall_core_{i}', cx, 0.0, -0.06, 0.15, w, 0.28, 'mortar', ch=0.012, j=0.004)

    # Chunky uneven base stones (x, width, depth, h_top, y_off, rz, ry, mat)
    base_stones = [
        (-3.08, 0.62, 0.44, 0.26, 0.01, -0.04, 0.02, 'wall_stone'),
        (-2.68, 0.34, 0.40, 0.20, -0.02, 0.05, -0.02, 'wall_stone2'),
        # GAP at -2.42
        (-2.02, 0.58, 0.44, 0.24, 0.02, 0.03, 0.02, 'wall_stone2'),
        (-1.46, 0.54, 0.42, 0.27, -0.01, -0.04, -0.01, 'wall_stone'),
        # GAP at -1.05
        (-0.62, 0.58, 0.46, 0.26, 0.01, 0.02, 0.01, 'wall_stone2'),
        (0.00, 0.68, 0.48, 0.30, 0.00, 0.00, 0.00, 'wall_stone'),
        (0.64, 0.58, 0.46, 0.27, -0.01, -0.03, -0.01, 'wall_stone2'),
        # GAP at +1.06
        (1.48, 0.56, 0.42, 0.25, 0.02, 0.04, 0.02, 'wall_stone'),
        (2.04, 0.58, 0.44, 0.28, -0.01, -0.03, -0.02, 'wall_stone2'),
        # GAP at +2.44
        (2.70, 0.36, 0.40, 0.21, 0.02, -0.05, 0.01, 'wall_stone'),
        (3.10, 0.60, 0.45, 0.26, -0.01, 0.04, -0.02, 'wall_stone2'),
    ]
    for i, (xc, w, d, h_top, yo, rz, ry, mat) in enumerate(base_stones):
        chamfer_block(f'wb_{i}', xc, yo, -0.05, h_top, w, d, mat, rz=rz, ry=ry, ch=0.032, j=0.016)

    # Chunky uneven cap stones with staggered lengths, heights & grass gaps
    cap_stones = [
        (-3.14, 0.48, 0.48, 0.39, 0.00, 0.03, 0.00, 'wall_stone2'),  # left end pier
        (-2.72, 0.40, 0.44, 0.33, 0.02, -0.05, 0.02, 'wall_stone'),
        # GAP at -2.42
        (-1.98, 0.60, 0.46, 0.36, -0.01, 0.04, -0.02, 'wall_stone'),
        (-1.42, 0.50, 0.44, 0.32, 0.02, -0.04, 0.02, 'wall_stone2'),
        # GAP at -1.05
        (-0.68, 0.52, 0.48, 0.37, 0.01, -0.02, -0.01, 'wall_stone'),
        (0.00, 0.88, 0.50, 0.46, 0.04, 0.00, 0.00, 'wall_stone2'),   # raised saddle plinth for taller shield
        (0.70, 0.52, 0.48, 0.36, -0.01, 0.03, 0.02, 'wall_stone'),
        # GAP at +1.06
        (1.46, 0.50, 0.44, 0.33, 0.01, -0.04, -0.02, 'wall_stone2'),
        (2.02, 0.62, 0.46, 0.37, -0.02, 0.03, 0.01, 'wall_stone'),
        # GAP at +2.44
        (2.74, 0.40, 0.44, 0.32, -0.01, 0.05, -0.02, 'wall_stone2'),
        (3.15, 0.48, 0.48, 0.39, 0.00, -0.03, 0.00, 'wall_stone'),   # right end pier
    ]
    for i, (xc, w, d, h_top, yo, rz, ry, mat) in enumerate(cap_stones):
        chamfer_block(f'wc_{i}', xc, yo, 0.17, h_top, w, d, mat, rz=rz, ry=ry, ch=0.036, j=0.015)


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
    # Shield + bold gold laurel branches spreading ~0.55 past each side of the shield.
    # Tilted back (-18° around X) so front (-Y) catches the 48° overhead camera brightly.
    emb_s = 1.28
    M_emb = Matrix.Translation((0.0, -0.28, 0.60)) @ Matrix.Rotation(radians(-18.0), 4, 'X') @ Matrix.Scale(emb_s, 4)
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
        add_tube_bm(bm, guard_pts, tuple(r * emb_s for r in (0.018, 0.025, 0.018)), seg=6, mat_idx=0, up=Vector((0, 0, 1)))
        # Gold grip + pommel
        grip_pts = [ms @ Vector((0.0, 0.0, -0.055)), ms @ Vector((0.0, 0.0, -0.155))]
        add_tube_bm(bm, grip_pts, tuple(r * emb_s for r in (0.020, 0.018)), seg=6, mat_idx=0)
        add_lathe_bm(
            bm,
            [(0.0, -0.028 * emb_s), (0.028 * emb_s, -0.010 * emb_s), (0.028 * emb_s, 0.010 * emb_s), (0.0, 0.028 * emb_s)],
            seg=6,
            at=ms @ Vector((0.0, 0.0, -0.168)),
            mat_idx=0,
        )

    # Flanking gold laurel branches positioned forward of shield rim, spreading ~0.55 past each side
    for side in (-1.0, 1.0):
        stem_local = [
            Vector((side * 0.18, -0.016, -0.25)),
            Vector((side * 0.35, -0.024, -0.19)),
            Vector((side * 0.49, -0.030, -0.07)),
            Vector((side * 0.59, -0.034, 0.09)),
            Vector((side * 0.64, -0.036, 0.25)),
        ]
        stem_world = [M_emb @ p for p in stem_local]
        add_tube_bm(bm, stem_world, tuple(r * emb_s for r in (0.028, 0.026, 0.024, 0.020, 0.012)), seg=5, mat_idx=3)
        for k in range(5):
            t = k / 4.0
            i0 = min(3, int(t * 4))
            p = stem_local[i0].lerp(stem_local[i0 + 1], t * 4 - i0) if k < 4 else stem_local[-1]
            # Bold plump gold laurel leaves fanning clearly outward past the shield edge
            tang = (stem_local[min(4, i0 + 1)] - stem_local[max(0, i0)]).normalized()
            out_dir = (Vector((side * 0.92, -0.22, 0.36)) + tang * 0.28).normalized()
            in_dir = (Vector((side * 0.15, -0.26, 0.95)) + tang * 0.35).normalized()
            nrm = (M_emb.to_3x3() @ Vector((0.0, -1.0, 0.12))).normalized()
            wp = M_emb @ p
            add_leaf_bm(bm, wp, M_emb.to_3x3() @ out_dir, nrm, (0.19 - 0.012 * k) * emb_s, 0.096 * emb_s, 0.032 * emb_s, mat_idx=3)
            if k < 4:
                add_leaf_bm(bm, wp, M_emb.to_3x3() @ in_dir, nrm, (0.16 - 0.010 * k) * emb_s, 0.084 * emb_s, 0.028 * emb_s, mat_idx=3)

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
        bx = side * 2.98
        by = -0.26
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
        # Horizontal crossbar in front (-Y), sized so entire banner & finials stay inside |x| <= 3.28
        bar_pts = [M @ Vector((-0.26, -0.09, 1.09)), M @ Vector((0.26, -0.09, 1.09))]
        add_tube_bm(bm, bar_pts, (0.032, 0.032), seg=6, mat_idx=0, up=Vector((0, 0, 1)))
        for sx in (-0.27, 0.27):
            add_lathe_bm(
                bm, [(0.0, -0.04), (0.044, -0.015), (0.044, 0.015), (0.0, 0.04)],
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


# ------------------------------------------------------------ 4. Boulders, bushes, flowers (clear |x|<2.82 for y>-4.6)
def build_boulders():
    # Flat-planed angular rocks framing both screen edges (|x| 3.05..3.35) and below reserve row (y < -5.2).
    # (x, y, radius, h_scale, mat)
    specs = [
        # Left side clusters (centered at |x| 3.16..3.35, clear of |x|<2.82 and banner pocket y -0.55..0.55)
        (-3.28, -4.95, 0.40, 0.72, 'boulder'),
        (-3.22, -4.15, 0.34, 0.68, 'boulder2'),
        (-3.32, -2.95, 0.42, 0.74, 'boulder'),
        (-3.18, -1.85, 0.32, 0.66, 'boulder2'),
        (-3.30, -0.92, 0.38, 0.70, 'boulder'),
        (-3.28, 0.96, 0.39, 0.72, 'boulder'),
        (-3.20, 1.98, 0.33, 0.66, 'boulder2'),
        (-3.32, 3.05, 0.42, 0.74, 'boulder'),
        (-3.24, 3.88, 0.35, 0.68, 'boulder2'),
        # Right side clusters (centered at |x| 3.16..3.35)
        (3.26, -4.90, 0.40, 0.72, 'boulder2'),
        (3.22, -4.08, 0.34, 0.68, 'boulder'),
        (3.34, -2.86, 0.43, 0.74, 'boulder'),
        (3.20, -1.78, 0.32, 0.66, 'boulder2'),
        (3.30, -0.88, 0.38, 0.70, 'boulder2'),
        (3.28, 1.02, 0.39, 0.72, 'boulder2'),
        (3.20, 2.06, 0.33, 0.66, 'boulder'),
        (3.32, 3.12, 0.42, 0.74, 'boulder2'),
        (3.24, 3.92, 0.35, 0.68, 'boulder'),
        # Below the reserve row (y < -5.2)
        (-2.55, -5.52, 0.42, 0.68, 'boulder'),
        (-1.62, -5.58, 0.44, 0.72, 'boulder2'),
        (-0.38, -5.78, 0.30, 0.64, 'boulder'),
        (0.58, -5.74, 0.32, 0.66, 'boulder2'),
        (1.54, -5.60, 0.45, 0.74, 'boulder'),
        (2.52, -5.52, 0.40, 0.68, 'boulder2'),
    ]
    for idx, (x, y, r, hs, mat) in enumerate(specs):
        if y > -4.6:
            assert abs(x) - r * 1.12 >= 2.82, f'Boulder {idx} encroaches tiles: x={x}, y={y}, r={r}'
        bm = bmesh.new()
        z0 = meadow_z(x, y) - 0.10
        sx = 0.90 + R() * 0.16
        sy = 0.80 + R() * 0.16
        rz = R() * 6.28
        M = Matrix.Translation((x, y, z0)) @ Matrix.Rotation(rz, 4, 'Z')
        # Flat-bottomed faceted boulder seed points for crisp rock planes
        n_base = 7
        for k in range(n_base):
            a = 2.0 * pi * k / n_base + (R() - 0.5) * 0.28
            rr = r * (0.86 + R() * 0.18)
            bm.verts.new(M @ Vector((cos(a) * rr * sx, sin(a) * rr * sy, 0.0)))
        n_mid = 7
        for k in range(n_mid):
            a = 2.0 * pi * (k + 0.5) / n_mid + (R() - 0.5) * 0.30
            rr = r * (0.72 + R() * 0.24)
            zz = r * hs * (0.42 + R() * 0.26)
            bm.verts.new(M @ Vector((cos(a) * rr * sx, sin(a) * rr * sy, zz)))
        # Slight angled flat top plateau (3-4 points)
        n_top = 4
        t_off_x = (R() - 0.5) * r * 0.22
        t_off_y = (R() - 0.5) * r * 0.20
        for k in range(n_top):
            a = 2.0 * pi * k / n_top + (R() - 0.5) * 0.38
            rr = r * (0.28 + R() * 0.20)
            zz = r * hs * (0.86 + R() * 0.18)
            bm.verts.new(M @ Vector((t_off_x + cos(a) * rr * sx, t_off_y + sin(a) * rr * sy, zz)))

        bmesh.ops.convex_hull(bm, input=list(bm.verts))
        unused_v = [v for v in bm.verts if not v.link_faces]
        if unused_v:
            bmesh.ops.delete(bm, geom=unused_v, context='VERTS')
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        make_obj(f'boulder_{idx}', bm, mat, 0, smooth=False)


def build_bushes():
    # Leafy bushes framing both sides (|x| 3.12..3.35), below reserve row (y < -5.2),
    # and hiding the uneven meadow horizon edge (y 7.12..7.38).
    # (x, y, scale)
    specs = [
        # Left side clusters
        (-3.26, -5.32, 0.78), (-3.22, -4.42, 0.68), (-3.30, -3.52, 0.74),
        (-3.16, -2.42, 0.58), (-3.28, -1.38, 0.72), (-3.34, -0.35, 0.66),
        (-3.28, 1.48, 0.72), (-3.20, 2.52, 0.64), (-3.32, 3.50, 0.74),
        # Right side clusters
        (3.26, -5.28, 0.78), (3.22, -4.38, 0.68), (3.30, -3.46, 0.74),
        (3.16, -2.36, 0.58), (3.28, -1.32, 0.72), (3.34, -0.30, 0.66),
        (3.28, 1.54, 0.72), (3.20, 2.58, 0.64), (3.32, 3.56, 0.74),
        # Below the reserve row (y < -5.2)
        (-2.95, -5.45, 0.76), (-1.02, -5.72, 0.66), (1.06, -5.70, 0.68), (2.96, -5.45, 0.76),
        # Horizon-hiding bushes along the uneven meadow edge (y ~ 7.12..7.38)
        (-3.38, 7.26, 0.92), (-2.86, 7.34, 0.88), (-2.30, 7.22, 0.84), (-1.78, 7.32, 0.80),
        (1.80, 7.34, 0.82), (2.32, 7.24, 0.86), (2.88, 7.32, 0.88), (3.40, 7.24, 0.92),
    ]
    mats = ['bush_d', 'bush_m', 'bush_l']
    for idx, (x, y, s) in enumerate(specs):
        if -4.6 < y < 4.2:
            assert abs(x) - 0.55 * s >= 2.82, f'Bush {idx} encroaches tiles: x={x}, y={y}, s={s}'
        bm = bmesh.new()
        zb = meadow_z(x, y) - 0.04
        # Low dark inner core so zero hollow gaps show between leaves
        core_prof = [
            (0.0, 0.0), (0.30 * s, 0.08 * s), (0.28 * s, 0.26 * s), (0.0, 0.38 * s),
        ]
        add_lathe_bm(bm, core_prof, seg=6, at=(x, y, zb), mat_idx=0)
        # 3 layered rings of curved pointed leaves radiating outward (12 leaves/bush)
        rings = (
            (6, 0.14 * s, 0.17 * s, 0.34 * s, 0.22 * s, 0.075 * s, 0.28, 0),
            (4, 0.26 * s, 0.10 * s, 0.30 * s, 0.20 * s, 0.070 * s, 0.58, 1),
            (2, 0.34 * s, 0.04 * s, 0.25 * s, 0.17 * s, 0.062 * s, 0.96, 2),
        )
        for n_l, z_off, rad_off, l_len, l_wid, l_thk, pitch, mi in rings:
            a_base = R() * 6.28
            for k in range(n_l):
                a = a_base + 2.0 * pi * k / n_l + (R() - 0.5) * 0.35
                ca, sa = cos(a), sin(a)
                origin = Vector((x + ca * rad_off, y + sa * rad_off, zb + z_off))
                direction = Vector((ca * cos(pitch), sa * cos(pitch), sin(pitch) + (R() - 0.5) * 0.14)).normalized()
                normal = Vector((-ca * sin(pitch) * 0.35, -sa * sin(pitch) * 0.35, 1.0)).normalized()
                add_leaf_bm(
                    bm, origin, direction, normal,
                    l_len * (0.88 + R() * 0.22),
                    l_wid * (0.88 + R() * 0.22),
                    l_thk,
                    mat_idx=mi if (k % 3 != 0 or mi != 0) else 1,
                )
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        make_obj(f'bush_{idx}', bm, None, 0, smooth=True, angle=44, mat_list=mats)


def build_flowers():
    # Crisp 5-petal painted flowers clustered along both sides (|x| 3.05..3.26, clear of |x|<2.82).
    clusters = [
        # Left side
        (-3.08, -4.32, 'flower_w', 0.86), (-3.22, -4.02, 'flower_p', 0.78),
        (-3.12, -3.26, 'flower_y', 0.88), (-3.06, -2.58, 'flower_w', 0.82),
        (-3.16, -1.62, 'flower_p', 0.84), (-3.08, -1.16, 'flower_w', 0.78),
        (-3.14, 0.72, 'flower_y', 0.82), (-3.08, 1.24, 'flower_w', 0.86),
        (-3.18, 1.76, 'flower_p', 0.80), (-3.10, 2.74, 'flower_w', 0.84),
        (-3.18, 3.36, 'flower_y', 0.78), (-3.12, 3.74, 'flower_p', 0.80),
        # Right side
        (3.08, -4.26, 'flower_p', 0.86), (3.22, -3.96, 'flower_w', 0.78),
        (3.12, -3.18, 'flower_w', 0.88), (3.06, -2.52, 'flower_y', 0.82),
        (3.16, -1.56, 'flower_w', 0.84), (3.08, -1.10, 'flower_p', 0.78),
        (3.14, 0.78, 'flower_p', 0.82), (3.08, 1.30, 'flower_y', 0.86),
        (3.18, 1.82, 'flower_w', 0.80), (3.10, 2.80, 'flower_p', 0.84),
        (3.18, 3.42, 'flower_w', 0.78), (3.12, 3.80, 'flower_y', 0.80),
    ]
    mats = ['flower_w', 'flower_p', 'flower_y', 'flower_c', 'bush_m']
    mat_idx_map = {'flower_w': 0, 'flower_p': 1, 'flower_y': 2}
    bm = bmesh.new()
    for x, y, mname, sc_base in clusters:
        mi = mat_idx_map[mname]
        sc = sc_base * (1.00 + R() * 0.14)
        if y > -4.6:
            assert abs(x) - 0.17 * sc >= 2.82, f'Flower encroaches tiles: x={x}, y={y}, sc={sc}'
        z = meadow_z(x, y) + 0.068 + R() * 0.020
        tilt = Matrix.Rotation(radians((R() - 0.5) * 18.0), 4, 'X') @ Matrix.Rotation(radians((R() - 0.5) * 18.0), 4, 'Y')
        rot0 = R() * 6.28
        center = Vector((x, y, z))
        # 2 small green backing leaves underneath
        for li in range(2):
            la = rot0 + li * pi + (R() - 0.5) * 0.6
            ldir = Vector((cos(la), sin(la), 0.14)).normalized()
            add_leaf_bm(bm, center - Vector((0, 0, 0.030)), ldir, Vector((0, 0, 1)), 0.15 * sc, 0.075 * sc, 0.020, mat_idx=4)
        # 5 plump rounded cupped petals
        for p_i in range(5):
            a = rot0 + 2.0 * pi * p_i / 5.0
            pdir = Vector((cos(a), sin(a), 0.15)).normalized()
            perp = Vector((-sin(a), cos(a), 0.0))
            v0 = bm.verts.new(center + tilt @ (pdir * 0.022 * sc))
            v1 = bm.verts.new(center + tilt @ (pdir * 0.062 * sc - perp * 0.046 * sc))
            v2 = bm.verts.new(center + tilt @ (pdir * 0.106 * sc - perp * 0.038 * sc + Vector((0, 0, 0.008))))
            v3 = bm.verts.new(center + tilt @ (pdir * 0.124 * sc + Vector((0, 0, 0.010))))
            v4 = bm.verts.new(center + tilt @ (pdir * 0.106 * sc + perp * 0.038 * sc + Vector((0, 0, 0.008))))
            v5 = bm.verts.new(center + tilt @ (pdir * 0.062 * sc + perp * 0.046 * sc))
            f = bm.faces.new((v0, v1, v2, v3, v4, v5))
            f.material_index = mi
        # Prominent golden domed center
        add_lathe_bm(
            bm,
            [(0.038 * sc, 0.0), (0.034 * sc, 0.024 * sc), (0.0, 0.036 * sc)],
            seg=6, at=(x, y, z), rot=tilt, mat_idx=3,
        )
    make_obj('flowers', bm, None, 0, smooth=True, angle=70, mat_list=mats)


# ------------------------------------------------------------ 5. Dark blue-green pointed layered pines
def build_pines():
    # Behind/beside fort: 5 each side, |x| 2.0..3.4, y 6.7..7.4, h 1.6..2.3.
    # Side edges: small pines centered at |x| 3.16..3.35, y -5.1..3.8, clearing |x| < 2.82.
    # (x, y, total_height)
    fort_specs = [
        # Left behind/beside fort
        (-2.08, 7.05, 2.24), (-2.45, 7.30, 1.92), (-2.82, 6.82, 2.18),
        (-3.12, 7.22, 1.84), (-3.36, 6.86, 1.66),
        # Right behind/beside fort
        (2.06, 7.08, 2.26), (2.46, 7.28, 1.96), (2.84, 6.84, 2.16),
        (3.14, 7.24, 1.88), (3.36, 6.88, 1.64),
    ]
    side_specs = [
        # Small pines along left screen edge
        (-3.28, -5.05, 1.24), (-3.22, -3.72, 1.12), (-3.30, -2.18, 1.28),
        (-3.26, 2.24, 1.20), (-3.32, 3.68, 1.28),
        # Small pines along right screen edge
        (3.28, -5.02, 1.26), (3.22, -3.66, 1.10), (3.30, -2.12, 1.28),
        (3.26, 2.30, 1.22), (3.32, 3.74, 1.26),
    ]
    mats = ['trunk', 'pine_d', 'pine_m', 'pine_l']
    all_specs = []
    for x, y, h in fort_specs:
        assert 2.0 <= abs(x) <= 3.4, f'Fort pine x out of range: x={x}'
        assert 6.7 <= y <= 7.4, f'Fort pine y out of range: y={y}'
        assert 1.6 <= h <= 2.3, f'Fort pine height out of range: h={h}'
        all_specs.append((x, y, h))
    for x, y, h in side_specs:
        if y > -4.6:
            assert abs(x) - 0.324 * h >= 2.82, f'Side pine encroaches tiles: x={x}, y={y}, h={h}'
        all_specs.append((x, y, h))

    for idx, (x, y, h) in enumerate(all_specs):
        bm = bmesh.new()
        zb = meadow_z(x, y) - 0.08
        # Short visible tapered trunk
        add_lathe_bm(
            bm,
            [(0.075 * h, 0.0), (0.056 * h, 0.24 * h), (0.042 * h, 0.42 * h)],
            seg=6, at=(x, y, zb), mat_idx=0,
        )
        # 4 clear pointed drooping branch tiers stacked cleanly up to exact height h
        tiers = [
            (0.18 * h, 0.30 * h, 0.34 * h, 1, 0.00),
            (0.38 * h, 0.245 * h, 0.30 * h, 2, 0.42),
            (0.56 * h, 0.19 * h, 0.26 * h, 2, 0.85),
            (0.73 * h, 0.13 * h, 0.27 * h, 3, 1.26),
        ]
        for z_off, rad, hh, mi, phase in tiers:
            # Crisp pointed conical-flared skirt with tucked dark shadow underside
            prof = [
                (0.0, 0.08 * hh),
                (rad * 1.00, 0.00 * hh),
                (rad * 0.62, 0.42 * hh),
                (0.0, hh),
            ]
            # 8 sharp scalloped branch points around 16 segments on both skirt rim and mid flare
            def pine_wob(a, z, ph=phase):
                return 1.0 + 0.16 * abs(cos(4.0 * a + ph)) - 0.08

            add_lathe_bm(
                bm, prof, seg=16, at=(x, y, zb + z_off),
                rot=Matrix.Rotation(phase + (R() - 0.5) * 0.22, 4, 'Z'),
                wob=pine_wob,
                mat_idx=mi,
            )
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        make_obj(f'pine_{idx}', bm, None, 0, smooth=True, angle=46, mat_list=mats)


# ------------------------------------------------------------ 6. Faceted blue-grey mountains (y 8.4..10.0)
def build_hills():
    # Camera projection: v = 0.743*y + 0.669*z -> z = (v - 0.743*y) / 0.669
    def z_for_v(y, v_target):
        return (v_target - 0.743 * y) / 0.669

    def ridge_peak(x, px, width, height):
        t = max(0.0, 1.0 - abs(x - px) / width)
        return height * (t ** 1.15)

    def hill_ridge(name, ys, nx, mat, peak_v_fn, v_base=5.0):
        bm = bmesh.new()
        x0, x1 = -5.6, 5.6
        grid = []
        for j, y in enumerate(ys):
            row = []
            for i in range(nx + 1):
                u = i / nx
                x = x0 + (x1 - x0) * u
                # Alternate mid-slope vertices slightly in X for crisp diagonal alpine facets
                if j == 1 and 0 < i < nx:
                    x += 0.10 if (i % 2 == 0) else -0.10
                vp = min(7.35, peak_v_fn(x))
                if j == 0 or j == len(ys) - 1:
                    vt = v_base
                elif j == 1:
                    vt = v_base + 0.54 * (vp - v_base)
                else:
                    vt = vp
                row.append(bm.verts.new((x, y, z_for_v(y, vt))))
            grid.append(row)
        for j in range(len(ys) - 1):
            for i in range(nx):
                bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
        make_obj(name, bm, mat, 0, smooth=False)

    def near_v(x):
        return 5.80 + max(
            ridge_peak(x, -4.40, 1.60, 1.25),
            ridge_peak(x, -3.05, 1.35, 1.40),
            ridge_peak(x, -2.05, 1.15, 1.18),
            ridge_peak(x, -0.90, 1.00, 0.45),
            ridge_peak(x, 0.05, 1.05, 0.52),
            ridge_peak(x, 0.95, 0.95, 0.42),
            ridge_peak(x, 2.10, 1.15, 1.12),
            ridge_peak(x, 3.00, 1.35, 1.42),
            ridge_peak(x, 4.45, 1.60, 1.22),
        )

    def far_v(x):
        return 6.00 + max(
            ridge_peak(x, -4.60, 1.80, 1.18),
            ridge_peak(x, -3.45, 1.50, 1.32),
            ridge_peak(x, -2.45, 1.40, 1.26),
            ridge_peak(x, -1.35, 1.20, 0.72),
            ridge_peak(x, -0.10, 1.30, 0.54),
            ridge_peak(x, 1.40, 1.20, 0.78),
            ridge_peak(x, 2.50, 1.40, 1.28),
            ridge_peak(x, 3.50, 1.50, 1.30),
            ridge_peak(x, 4.70, 1.80, 1.15),
        )

    hill_ridge('hills_near', (8.40, 8.62, 8.84, 9.05), 28, 'hill_near', near_v, v_base=5.0)
    hill_ridge('hills_far', (9.15, 9.42, 9.70, 9.98), 28, 'hill_far', far_v, v_base=5.0)


# ------------------------------------------------------------ 7. Three tile meshes (<= 300 tris each)
def build_tile_enemy():
    """Rounded-corner deeper dusty-rose slab with thicker stone edge. 1.28x1.24x0.13, top Z=0.06."""
    hx, hy, r = TILE_W * 0.5, TILE_D * 0.5, 0.135
    outer = rounded_rect_ring(hx, hy, r, 3)  # 16 verts
    inner1 = rounded_rect_ring(hx - 0.036, hy - 0.036, max(0.05, r - 0.034), 3)
    inner2 = rounded_rect_ring(hx - 0.106, hy - 0.106, max(0.04, r - 0.092), 3)
    inner3 = rounded_rect_ring(hx - 0.128, hy - 0.128, max(0.03, r - 0.110), 3)
    bm = bmesh.new()
    # Materials: 0=tile_enemy_rim, 1=tile_enemy
    r0 = [bm.verts.new((x, y, TILE_BOT_Z)) for x, y in outer]
    r1 = [bm.verts.new((x * 0.996, y * 0.996, 0.034)) for x, y in outer]
    r2 = [bm.verts.new((x, y, TILE_TOP_Z)) for x, y in inner1]
    r3 = [bm.verts.new((x, y, TILE_TOP_Z)) for x, y in inner2]
    r4 = [bm.verts.new((x, y, TILE_TOP_Z - 0.011)) for x, y in inner3]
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
    return make_obj('TileEnemy', bm, None, 1, smooth=True, angle=50, mat_list=['tile_enemy_rim', 'tile_enemy'])


def build_tile_player():
    """Warm stone beige-grey slab with thicker edge & engraved plus. 1.28x1.24x0.13, top Z=0.06. 240 tris."""
    hx, hy, cr = TILE_W * 0.5, TILE_D * 0.5, 0.14
    cx, cy = hx - cr, hy - cr
    L, W = 0.195, 0.056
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
    top_rim = [(x * 0.908, y * 0.904) for x, y in outer]
    cross_lip = expand_ring(q1_cross)
    # Crisp vertical recessed cross walls (no overhang at inner cross corners)
    cross_bot = list(cross_lip)

    bm = bmesh.new()
    # Materials: 0=tile_player_rim, 1=tile_player, 2=tile_player_plus
    r0 = [bm.verts.new((x, y, TILE_BOT_Z)) for x, y in outer]
    r1 = [bm.verts.new((x, y, 0.034)) for x, y in outer]
    r2 = [bm.verts.new((x, y, TILE_TOP_Z)) for x, y in top_rim]
    r3 = [bm.verts.new((x, y, TILE_TOP_Z - 0.002)) for x, y in cross_lip]
    r4 = [bm.verts.new((x, y, TILE_TOP_Z - 0.018)) for x, y in cross_bot]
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
    bake_offsets = BAKE_OFFSETS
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
    bpy.ops.uv.smart_project(angle_limit=radians(66), island_margin=0.0028, area_weight=0.35)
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
