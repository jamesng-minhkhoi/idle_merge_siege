"""HUD parts rendered from shallow bevelled 3D reliefs (T72).

Usage:
  blender -b --factory-startup -P hud_parts.py -- <outdir> <ice_knight.blend>
"""
import bpy
import bmesh
import math
import os
import sys
import numpy as np
from math import cos, sin, pi, radians
from mathutils import Vector, Matrix

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)
from kit3d import lin

ARGS = sys.argv[sys.argv.index('--') + 1:]
if len(ARGS) < 2:
    raise SystemExit("Usage: blender -b --factory-startup -P hud_parts.py -- <outdir> <ice_knight.blend>")
OUT_DIR = os.path.abspath(ARGS[0])
KNIGHT_BLEND = os.path.abspath(ARGS[1])
os.makedirs(OUT_DIR, exist_ok=True)

PX = 0.01  # 1 px = 0.01 Blender units
LIGHT_DIR = Vector((-0.46, 0.56, 0.69)).normalized()  # soft painted light from upper left
_D_FLAT = LIGHT_DIR.z  # dot((0,0,1), LIGHT_DIR) ~ 0.69

_MATS = {}


# ------------------------------------------------------------ scene & render setup
def reset_scene(w, h, samples=24):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _MATS.clear()
    sc = bpy.context.scene
    _configure_render(sc, w, h, samples)
    return sc


def _configure_render(sc, w, h, samples=24):
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = samples
    sc.cycles.use_denoising = False
    sc.cycles.max_bounces = 4
    sc.cycles.diffuse_bounces = 2
    sc.cycles.glossy_bounces = 2
    sc.cycles.transparent_max_bounces = 8
    try:
        prefs = bpy.context.preferences.addons['cycles'].preferences
        prefs.compute_device_type = 'METAL'
        prefs.get_devices()
        for d in prefs.devices:
            d.use = True
        sc.cycles.device = 'GPU'
    except Exception:
        sc.cycles.device = 'CPU'

    sc.render.resolution_x = w
    sc.render.resolution_y = h
    sc.render.resolution_percentage = 100
    sc.render.pixel_aspect_x = 1.0
    sc.render.pixel_aspect_y = 1.0
    sc.render.film_transparent = True
    sc.render.filter_size = 1.25
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    sc.render.image_settings.color_depth = '8'

    sc.view_settings.view_transform = 'Standard'
    sc.view_settings.look = 'None'
    sc.view_settings.exposure = 0.0
    sc.view_settings.gamma = 1.0


def add_ortho_cam(sc, w, h):
    cd = bpy.data.cameras.new('HUD_Cam')
    cd.type = 'ORTHO'
    cd.sensor_fit = 'HORIZONTAL'
    cd.ortho_scale = w * PX
    cd.clip_start = 0.1
    cd.clip_end = 20.0
    co = bpy.data.objects.new('HUD_Cam', cd)
    co.location = (0.0, 0.0, 5.0)
    co.rotation_euler = (0.0, 0.0, 0.0)
    sc.collection.objects.link(co)
    sc.camera = co
    return co


def render_to(sc, filename):
    path = os.path.join(OUT_DIR, filename)
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


# ------------------------------------------------------------ kit3d-style HUD materials
def _make_hud_mat(name, shadow, mid, light=None, edge=None, *,
                  flat=False, ao_dist=0.0, ao_dark=0.35, bevel_r=0.0,
                  edge_amt=0.55, noise_amt=0.0, noise_scale=28.0,
                  top_band=None):
    """Emissive painted material with upper-left lighting.
    flat=True guarantees exact hex `mid` on upward (+Z) surfaces with zero pattern.
    top_band=(color_hex, y0_px, y1_px) adds a horizontal painted sheen near the top edge.
    """
    if name in _MATS:
        return _MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    N, L = nt.nodes, nt.links
    N.clear()

    def nd(t, **k):
        n = N.new(t)
        for a, b in k.items():
            setattr(n, a, b)
        return n

    def mix(a, b, f):
        n = nd('ShaderNodeMix', data_type='RGBA', blend_type='MIX', clamp_factor=True)
        for sock, val in ((n.inputs[0], f), (n.inputs[6], a), (n.inputs[7], b)):
            if hasattr(val, 'node'):
                L.new(val, sock)
            else:
                sock.default_value = val
        return n.outputs[2]

    def mr(x, a, b, c=0.0, d=1.0):
        n = nd('ShaderNodeMapRange', clamp=True)
        L.new(x, n.inputs[0])
        for i, v in enumerate((a, b, c, d)):
            n.inputs[i + 1].default_value = v
        return n.outputs[0]

    S = lin(shadow)
    M = lin(mid)
    H = lin(light if light else mid)
    E = lin(edge if edge else (light if light else mid))

    geo = nd('ShaderNodeNewGeometry')
    if flat:
        col = M
    else:
        dp = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT')
        L.new(geo.outputs['Normal'], dp.inputs[0])
        dp.inputs[1].default_value = LIGHT_DIR
        dv = dp.outputs['Value']
        col = mix(S, M, mr(dv, 0.06, _D_FLAT - 0.01))
        col = mix(col, H, mr(dv, _D_FLAT + 0.01, 0.96))
        if edge:
            col = mix(col, E, mr(dv, 0.92, 1.00, 0.0, edge_amt))

    if noise_amt > 0.0:
        tc = nd('ShaderNodeTexCoord')
        nz = nd('ShaderNodeTexNoise')
        nz.inputs['Scale'].default_value = noise_scale
        nz.inputs['Detail'].default_value = 3.0
        nz.inputs['Distortion'].default_value = 0.8
        L.new(tc.outputs['Object'], nz.inputs[0])
        col = mix(col, S, mr(nz.outputs['Fac'], 0.54, 0.78, 0.0, noise_amt))
        col = mix(col, H, mr(nz.outputs['Fac'], 0.46, 0.22, 0.0, noise_amt * 0.8))

    if top_band is not None:
        tb_hex, y0_px, y1_px = top_band
        sep = nd('ShaderNodeSeparateXYZ')
        L.new(geo.outputs['Position'], sep.inputs[0])
        fac = mr(sep.outputs[1], y0_px * PX, y1_px * PX, 0.0, 1.0)
        col = mix(col, lin(tb_hex), fac)

    if bevel_r > 0.0:
        bv = nd('ShaderNodeBevel', samples=6)
        bv.inputs[0].default_value = bevel_r * PX
        bd = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT')
        L.new(bv.outputs[0], bd.inputs[0])
        L.new(geo.outputs['Normal'], bd.inputs[1])
        col = mix(col, E, mr(bd.outputs['Value'], 0.985, 0.85, 0.0, 0.45))

    if ao_dist > 0.0:
        ao = nd('ShaderNodeAmbientOcclusion', samples=16)
        ao.inputs['Distance'].default_value = ao_dist * PX
        dark = tuple(a * b for a, b in zip(S[:3], (0.55, 0.50, 0.58))) + (1.0,)
        col = mix(dark, col, mr(ao.outputs[1], 0.15, 0.92, 1.0 - ao_dark, 1.0))

    em = nd('ShaderNodeEmission')
    if hasattr(col, 'node'):
        L.new(col, em.inputs[0])
    else:
        em.inputs[0].default_value = col
    out = nd('ShaderNodeOutputMaterial')
    L.new(em.outputs[0], out.inputs[0])
    _MATS[name] = m
    return m


def _flat_mat(name, hex_col, top_band=None):
    return _make_hud_mat(name, hex_col, hex_col, hex_col, hex_col, flat=True, top_band=top_band)


# ------------------------------------------------------------ 2D polygon geometry
def _signed_area(pts):
    n = len(pts)
    return 0.5 * sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n))


def _ensure_ccw(pts):
    pts = list(pts)
    if _signed_area(pts) < 0.0:
        pts.reverse()
    return pts


def _clean_poly(pts, eps=1e-4):
    out = []
    for p in pts:
        if not out or math.hypot(p[0] - out[-1][0], p[1] - out[-1][1]) > eps:
            out.append((float(p[0]), float(p[1])))
    if len(out) > 1 and math.hypot(out[0][0] - out[-1][0], out[0][1] - out[-1][1]) <= eps:
        out.pop()
    return _ensure_ccw(out)


def _offset_poly(pts, d):
    """Exact miter offset for a CCW polygon. d > 0 expands outward, d < 0 insets inward."""
    pts = _clean_poly(pts)
    if abs(d) < 1e-6:
        return pts
    n = len(pts)
    tangents, normals = [], []
    for i in range(n):
        p0, p1 = pts[i], pts[(i + 1) % n]
        dx, dy = p1[0] - p0[0], p1[1] - p0[1]
        ln = math.hypot(dx, dy) or 1.0
        tx, ty = dx / ln, dy / ln
        tangents.append((tx, ty))
        normals.append((ty, -tx))  # outward for CCW

    out = []
    for i in range(n):
        p = pts[i]
        t0, t1 = tangents[(i - 1) % n], tangents[i]
        n0, n1 = normals[(i - 1) % n], normals[i]
        a0 = (p[0] + n0[0] * d, p[1] + n0[1] * d)
        a1 = (p[0] + n1[0] * d, p[1] + n1[1] * d)
        denom = t0[0] * t1[1] - t0[1] * t1[0]
        if abs(denom) < 1e-4:
            mx, my = n0[0] + n1[0], n0[1] + n1[1]
            ml = math.hypot(mx, my) or 1.0
            q = (p[0] + mx / ml * d, p[1] + my / ml * d)
        else:
            rx, ry = a1[0] - a0[0], a1[1] - a0[1]
            s = (rx * t1[1] - ry * t1[0]) / denom
            q = (a0[0] + t0[0] * s, a0[1] + t0[1] * s)
            if math.hypot(q[0] - p[0], q[1] - p[1]) > abs(d) * 3.0:
                mx, my = n0[0] + n1[0], n0[1] + n1[1]
                ml = math.hypot(mx, my) or 1.0
                q = (p[0] + mx / ml * d, p[1] + my / ml * d)
        out.append(q)
    return out


def _round_corners(pts, radii, seg=5):
    """Smooth corners of a closed polygon with quadratic Bezier fillets."""
    pts = _clean_poly(pts)
    n = len(pts)
    if isinstance(radii, (int, float)):
        radii = [float(radii)] * n
    out = []
    for i in range(n):
        p_prev = pts[(i - 1) % n]
        p = pts[i]
        p_next = pts[(i + 1) % n]
        r = radii[i]
        if r <= 1e-4:
            out.append(p)
            continue
        ux, uy = p_prev[0] - p[0], p_prev[1] - p[1]
        vx, vy = p_next[0] - p[0], p_next[1] - p[1]
        lu, lv = math.hypot(ux, uy), math.hypot(vx, vy)
        if lu < 1e-4 or lv < 1e-4:
            out.append(p)
            continue
        ux, uy = ux / lu, uy / lu
        vx, vy = vx / lv, vy / lv
        dot = max(-0.9999, min(0.9999, ux * vx + uy * vy))
        half_ang = 0.5 * math.acos(dot)
        tan_half = math.tan(half_ang)
        t = min(r / max(tan_half, 0.15), 0.45 * lu, 0.45 * lv)
        t1 = (p[0] + ux * t, p[1] + uy * t)
        t2 = (p[0] + vx * t, p[1] + vy * t)
        for k in range(seg + 1):
            s = k / seg
            a = (1.0 - s) ** 2
            b = 2.0 * (1.0 - s) * s
            c = s * s
            out.append((a * t1[0] + b * p[0] + c * t2[0],
                        a * t1[1] + b * p[1] + c * t2[1]))
    return _clean_poly(out)


def _poly_round_rect(w, h, r, seg=10):
    hw, hh = w * 0.5, h * 0.5
    r = min(r, hw * 0.99, hh * 0.99)
    pts = []
    corners = (
        (hw - r, hh - r, 0.0),
        (-hw + r, hh - r, pi * 0.5),
        (-hw + r, -hh + r, pi),
        (hw - r, -hh + r, pi * 1.5),
    )
    for cx, cy, a0 in corners:
        for i in range(seg + 1):
            a = a0 + (pi * 0.5) * (i / seg)
            pts.append((cx + r * cos(a), cy + r * sin(a)))
    return _clean_poly(pts)


def _poly_chamfer_rect(w, h, c):
    hw, hh = w * 0.5, h * 0.5
    c = min(c, hw * 0.9, hh * 0.9)
    return _clean_poly([
        (hw, hh - c),
        (hw - c, hh),
        (-hw + c, hh),
        (-hw, hh - c),
        (-hw, -hh + c),
        (-hw + c, -hh),
        (hw - c, -hh),
        (hw, -hh + c),
    ])


def _poly_hex(r, fillet=0.0, seg=5):
    pts = [(r * cos(radians(90 + 60 * i)), r * sin(radians(90 + 60 * i))) for i in range(6)]
    if fillet > 0.0:
        return _round_corners(pts, fillet, seg=seg)
    return _clean_poly(pts)


def _poly_circle(r, seg=48, cx=0.0, cy=0.0):
    return [(cx + r * cos(2 * pi * i / seg), cy + r * sin(2 * pi * i / seg)) for i in range(seg)]


def _poly_transform(pts, angle_deg=0.0, tx=0.0, ty=0.0):
    a = radians(angle_deg)
    ca, sa = cos(a), sin(a)
    return [(x * ca - y * sa + tx, x * sa + y * ca + ty) for x, y in pts]


def _poly_thick_strip(pts, half_widths, cap_start=True, cap_end=True, cap_seg=8):
    """Build a closed CCW strip polygon around a polyline with rounded end caps."""
    n = len(pts)
    if isinstance(half_widths, (int, float)):
        half_widths = [float(half_widths)] * n
    normals = []
    tangents = []
    for i in range(n):
        p0 = pts[max(0, i - 1)]
        p1 = pts[min(n - 1, i + 1)]
        dx, dy = p1[0] - p0[0], p1[1] - p0[1]
        ln = math.hypot(dx, dy) or 1.0
        tx, ty = dx / ln, dy / ln
        tangents.append((tx, ty))
        normals.append((-ty, tx))  # left normal

    right_side = [(pts[i][0] - normals[i][0] * half_widths[i],
                   pts[i][1] - normals[i][1] * half_widths[i]) for i in range(n)]
    left_side = [(pts[i][0] + normals[i][0] * half_widths[i],
                  pts[i][1] + normals[i][1] * half_widths[i]) for i in range(n)]

    out = list(right_side)
    if cap_end:
        cx, cy = pts[-1]
        tx, ty = tangents[-1]
        nx, ny = normals[-1]
        hw = half_widths[-1]
        for k in range(1, cap_seg):
            a = -pi * 0.5 + pi * (k / cap_seg)
            ca, sa = cos(a), sin(a)
            out.append((cx + (tx * ca + nx * sa) * hw, cy + (ty * ca + ny * sa) * hw))
    out.extend(reversed(left_side))
    if cap_start:
        cx, cy = pts[0]
        tx, ty = tangents[0]
        nx, ny = normals[0]
        hw = half_widths[0]
        for k in range(1, cap_seg):
            a = pi * 0.5 + pi * (k / cap_seg)
            ca, sa = cos(a), sin(a)
            out.append((cx + (tx * ca + nx * sa) * hw, cy + (ty * ca + ny * sa) * hw))
    return _clean_poly(out)


# ------------------------------------------------------------ 3D relief mesh builders
def _finish_obj(name, bm, mat, smooth=True, angle=38):
    me = bpy.data.meshes.new(name)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    me.materials.append(mat)
    if smooth:
        bpy.ops.object.select_all(action='DESELECT')
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        bpy.ops.object.shade_smooth_by_angle(angle=radians(angle))
        o.select_set(False)
    else:
        for p in me.polygons:
            p.use_smooth = False
    return o


def loft_ring(name, base_pts, profile, mat, z_back=0.0, smooth=True, angle=38):
    """Build a closed watertight 3D moulding ring around base_pts.
    profile: list of (offset_px, z_units) ordered outer -> inner.
    """
    rings_xy = [_offset_poly(base_pts, d) for d, _ in profile]
    zs = [z for _, z in profile]
    # Close manifold cleanly underneath
    d_in = profile[-1][0]
    d_out = profile[0][0]
    rings_xy.append(rings_xy[-1])
    zs.append(z_back)
    rings_xy.append(rings_xy[0])
    zs.append(z_back)

    bm = bmesh.new()
    rows = [[bm.verts.new((x * PX, y * PX, z)) for x, y in rxy] for rxy, z in zip(rings_xy, zs)]
    m = len(rows)
    n = len(rows[0])
    for r in range(m):
        A, B = rows[r], rows[(r + 1) % m]
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((A[i], A[j], B[j], B[i]))
    return _finish_obj(name, bm, mat, smooth=smooth, angle=angle)


def flat_plate(name, pts, z_bot, z_top, mat, concave=False):
    """Closed watertight flat plate with guaranteed pure +Z normal on top face."""
    pts = _clean_poly(pts)
    bm = bmesh.new()
    vb = [bm.verts.new((x * PX, y * PX, z_bot)) for x, y in pts]
    vt = [bm.verts.new((x * PX, y * PX, z_top)) for x, y in pts]
    n = len(pts)
    f_bot = bm.faces.new(list(reversed(vb)))
    f_top = bm.faces.new(vt)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((vb[i], vb[j], vt[j], vt[i]))
    if concave:
        bm.normal_update()
        bmesh.ops.triangulate(bm, faces=[f_bot, f_top], quad_method='BEAUTY', ngon_method='EAR_CLIP')
    return _finish_obj(name, bm, mat, smooth=False)


def bevel_plate(name, pts, z_bot, z_top, bevel_w, bevel_h, mat, segs=3, concave=False,
                smooth=True, angle=38):
    """Chunky bevelled plate (works nicely for convex and gently concave shapes)."""
    pts = _clean_poly(pts)
    if concave or segs <= 0 or bevel_w <= 0.0:
        return flat_plate(name, pts, z_bot, z_top, mat, concave=concave)
    layers = [(0.0, z_bot)]
    for k in range(segs + 1):
        t = k / segs
        a = t * pi * 0.5
        d = -bevel_w * (1.0 - cos(a))
        z = z_top - bevel_h * (1.0 - sin(a))
        layers.append((d, z))

    bm = bmesh.new()
    rows = []
    for d, z in layers:
        rxy = _offset_poly(pts, d)
        rows.append([bm.verts.new((x * PX, y * PX, z)) for x, y in rxy])
    n = len(rows[0])
    bm.faces.new(list(reversed(rows[0])))
    for r in range(len(rows) - 1):
        A, B = rows[r], rows[r + 1]
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((A[i], A[j], B[j], B[i]))
    bm.faces.new(rows[-1])
    return _finish_obj(name, bm, mat, smooth=smooth, angle=angle)


def rounded_pillow_strip(name, strip_pts, z_bot, z_mid, z_top, mat, bev_in=3.0, bev_h=0.055):
    """Bevelled relief for concave strokes (arrow, curved stem, snowflake arms)."""
    # Build two stepped tiers for a crisp bevelled painted look without self-intersections
    p_outer = _clean_poly(strip_pts)
    flat_plate(name + '_b', p_outer, z_bot, z_mid, mat, concave=True)
    p_inner = _offset_poly(p_outer, -bev_in)
    if abs(_signed_area(p_inner)) > 20.0:
        flat_plate(name + '_t', p_inner, z_mid - 0.004, z_top, mat, concave=True)


def pyramid_relief(name, pts, apex_xy, z_bot, z_rim, z_apex, mat, bevel_z=None, smooth=False):
    """Faceted pyramid rising from a closed contour to a central apex."""
    pts = _clean_poly(pts)
    bm = bmesh.new()
    vb = [bm.verts.new((x * PX, y * PX, z_bot)) for x, y in pts]
    vr = [bm.verts.new((x * PX, y * PX, z_rim)) for x, y in pts]
    ax, ay = apex_xy
    va = bm.verts.new((ax * PX, ay * PX, z_apex))
    n = len(pts)
    f_bot = bm.faces.new(list(reversed(vb)))
    bm.normal_update()
    bmesh.ops.triangulate(bm, faces=[f_bot], quad_method='BEAUTY', ngon_method='EAR_CLIP')
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((vb[i], vb[j], vr[j], vr[i]))
        bm.faces.new((vr[i], vr[j], va))
    return _finish_obj(name, bm, mat, smooth=smooth, angle=18)


def sphere_cap(name, cx, cy, z_base, rx, ry, rz, mat, seg=20, rings=10):
    bm = bmesh.new()
    rows = []
    for r in range(rings + 1):
        phi = (pi * 0.5) * (r / rings)
        cr, sr = cos(phi), sin(phi)
        if r == rings:
            rows.append([bm.verts.new((cx * PX, cy * PX, z_base + rz))])
        else:
            rows.append([bm.verts.new(((cx + rx * cr * cos(2 * pi * i / seg)) * PX,
                                       (cy + ry * cr * sin(2 * pi * i / seg)) * PX,
                                       z_base + rz * sr)) for i in range(seg)])
    bm.faces.new(list(reversed(rows[0])))
    for r in range(rings):
        A, B = rows[r], rows[r + 1]
        for i in range(seg):
            j = (i + 1) % seg
            if len(B) == 1:
                bm.faces.new((A[i], A[j], B[0]))
            else:
                bm.faces.new((A[i], A[j], B[j], B[i]))
    return _finish_obj(name, bm, mat, smooth=True, angle=70)


def _rounded_profile(outer_off, inner_off, z_lo, z_hi, segs=4):
    """Smooth cushioned arch profile from outer_off down to inner_off."""
    prof = []
    mid = 0.5 * (outer_off + inner_off)
    hw = 0.5 * (outer_off - inner_off)
    for k in range(segs * 2 + 1):
        a = pi * (k / (segs * 2))
        off = mid + hw * cos(a)
        z = z_lo + (z_hi - z_lo) * sin(a)
        prof.append((off, z))
    return prof


# ------------------------------------------------------------ HUD part builders
def build_tray():
    """tray.png 384x384: dark brown worn wood-leather centre #4a3b30, cream stone rim, corners < 48 px."""
    W, H = 384, 384
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    # Outer shape spans 380x380 (2 px AA margin). Corner radius 26 -> ends at 28 px <= 48 px.
    # Rim one third thinner: 3.3 (outline) + 16.0 (stone rim) + 3.4 (lip) + 4.0 (groove) = 26.7 px.
    base = _poly_round_rect(380, 380, 26, seg=10)

    mat_out = _flat_mat('tray_out', '#473629')
    mat_stone = _make_hud_mat('tray_stone', '#a69379', '#dfd0b4', '#f4ead6', '#fffaf0', edge_amt=0.45)
    mat_lip = _make_hud_mat('tray_lip', '#5f4938', '#91785e', '#b89f82', '#d9c4a6', edge_amt=0.25)
    mat_groove = _make_hud_mat('tray_groove', '#2b1f18', '#3c2e24', '#4d3c30')
    mat_center = _flat_mat('tray_center', '#4a3b30')

    # Dark outer crisp outline
    loft_ring('outline', base, [(0, 0.045), (-3.3, 0.045)], mat_out, z_back=0.0, smooth=False)
    # Rounded cream stone rim (one third thinner)
    loft_ring('stone_rim', base,
              [(-3.3, 0.03), (-4.0, 0.095), (-6.0, 0.145), (-9.3, 0.165),
               (-13.3, 0.165), (-16.7, 0.148), (-18.7, 0.10), (-19.3, 0.035)],
              mat_stone, z_back=0.0, smooth=True, angle=48)
    # Thin stepped warm inner lip moulding
    loft_ring('inner_lip', base,
              [(-19.3, 0.05), (-20.0, 0.105), (-22.0, 0.105), (-22.7, 0.04)],
              mat_lip, z_back=0.0, smooth=True, angle=40)
    # Inner recessed bevel groove dropping into tray bed
    loft_ring('groove', base,
              [(-22.7, 0.09), (-24.7, 0.055), (-26.7, 0.045)],
              mat_groove, z_back=0.0, smooth=True, angle=42)
    # Completely flat, pattern-free stretchable wood-leather bed #4a3b30
    flat_plate('center', _offset_poly(base, -26.0), 0.0, 0.048, mat_center)

    return render_to(sc, 'tray.png')


def build_card():
    """card.png 256x320: cream parchment #f3e6cc, thin tan rim, round corners < 40 px."""
    W, H = 256, 320
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    # Outer shape 252x316 (2 px margin), corner radius 24 -> ends at 26 px <= 40 px.
    # Total border depth: 2 + 4 (outline) + 12 (tan rim) + 2 (groove) + 6 (inner lip) = 26 px <= 40 px.
    base = _poly_round_rect(252, 316, 24, seg=10)

    mat_out = _flat_mat('card_out', '#6a5038')
    mat_tan = _make_hud_mat('card_tan', '#a4865d', '#d5ba8e', '#eddab4', '#fff6df', edge_amt=0.40)
    mat_groove = _make_hud_mat('card_groove', '#7e6243', '#9d7f5b', '#ba9c74')
    mat_lip = _make_hud_mat('card_lip', '#d9c5a2', '#f3e6cc', '#fcf5e6', '#ffffff', edge_amt=0.30)
    mat_center = _flat_mat('card_center', '#f3e6cc')

    loft_ring('outline', base, [(0, 0.04), (-4, 0.04)], mat_out, z_back=0.0, smooth=False)
    loft_ring('tan_rim', base,
              [(-4, 0.03), (-5, 0.085), (-8, 0.125), (-13, 0.125), (-15.5, 0.085), (-16, 0.035)],
              mat_tan, z_back=0.0, smooth=True, angle=48)
    loft_ring('groove', base,
              [(-16, 0.075), (-17, 0.055), (-18.5, 0.055)],
              mat_groove, z_back=0.0, smooth=False)
    loft_ring('inner_lip', base,
              [(-18.5, 0.055), (-20, 0.09), (-24.5, 0.09)],
              mat_lip, z_back=0.0, smooth=True, angle=42)
    flat_plate('center', _offset_poly(base, -23.5), 0.0, 0.091, mat_center)

    return render_to(sc, 'card.png')


def _build_oct_button(filename, W, H, margin, cut, widths, body_cols, top_band_hex, top_band_h):
    """Shared octagon-corner button with cream + gold double rim and painted top light."""
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    w_out, h_out = W - 2 * margin, H - 2 * margin
    base = _poly_chamfer_rect(w_out, h_out, cut)

    o_w, gold_w, grp_w, crm_w, bev_w = widths
    b_sh, b_mid, b_hi, b_ed, grp_col, out_col = body_cols

    d0 = 0.0
    d1 = d0 - o_w
    d2 = d1 - gold_w
    d3 = d2 - grp_w
    d4 = d3 - crm_w
    d5 = d4 - bev_w

    mat_out = _flat_mat('btn_out', out_col)
    mat_gold = _make_hud_mat('btn_gold', '#966114', '#dca638', '#f8d874', '#fff6cc', edge_amt=0.60)
    mat_grp = _make_hud_mat('btn_grp', grp_col, grp_col, grp_col)
    mat_cream = _make_hud_mat('btn_cream', '#cbb692', '#f0e3c7', '#fbf3df', '#ffffff', edge_amt=0.35)
    mat_bev = _make_hud_mat('btn_bev', b_sh, b_mid, b_hi, b_ed, edge_amt=0.50)

    # Subtle painted highlight strictly near the top edge (constant along X -> 9-slice safe)
    top_y = h_out * 0.5 + d4
    mat_center = _flat_mat('btn_center', b_mid, top_band=(top_band_hex, top_y - top_band_h, top_y))

    loft_ring('outline', base, [(d0, 0.045), (d1, 0.045)], mat_out, z_back=0.0, smooth=False)
    loft_ring('gold_rim', base,
              [(d1, 0.03), (d1 - gold_w * 0.10, 0.11), (d1 - gold_w * 0.30, 0.165),
               (d2 + gold_w * 0.30, 0.165), (d2 + gold_w * 0.10, 0.105), (d2, 0.04)],
              mat_gold, z_back=0.0, smooth=True, angle=32)
    loft_ring('groove', base, [(d2, 0.065), (d3, 0.065)], mat_grp, z_back=0.0, smooth=False)
    loft_ring('cream_rim', base,
              [(d3, 0.05), (d3 - crm_w * 0.14, 0.115), (d3 - crm_w * 0.32, 0.138),
               (d4 + crm_w * 0.32, 0.138), (d4 + crm_w * 0.12, 0.105), (d4, 0.055)],
              mat_cream, z_back=0.0, smooth=True, angle=32)
    loft_ring('body_bevel', base,
              [(d4, 0.075), (d4 - bev_w * 0.22, 0.125), (d4 - bev_w * 0.55, 0.145), (d5, 0.147)],
              mat_bev, z_back=0.0, smooth=True, angle=32)
    flat_plate('center', _offset_poly(base, d5 + 0.5), 0.0, 0.149, mat_center)

    return render_to(sc, filename)


def build_btn_red():
    """btn_red.png 320x320: octagon corners inside 56 px, brighter #b8352b, cream+gold double rim 1/3 thinner."""
    # margin 3 + cut 38 = 41 <= 56; total border 3 + 3.4 + 10.0 + 2.0 + 4.6 + 6.6 = 29.6 <= 56
    return _build_oct_button(
        'btn_red.png', 320, 320, margin=3, cut=38,
        widths=(3.4, 10.0, 2.0, 4.6, 6.6),
        body_cols=('#802019', '#b8352b', '#de5547', '#f79080', '#541b15', '#472a18'),
        top_band_hex='#d95344', top_band_h=18.0,
    )


def build_btn_green():
    """btn_green.png 256x256: octagon corners inside 40 px, #2f4f40, painted top light, cream+gold double rim."""
    # margin 2 + cut 26 = 28 <= 40; total border 2 + 4 + 11 + 2 + 5 + 8 = 32 <= 40
    return _build_oct_button(
        'btn_green.png', 256, 256, margin=2, cut=26,
        widths=(4.0, 11.0, 2.0, 5.0, 8.0),
        body_cols=('#1d3328', '#2f4f40', '#4d7a64', '#86b59d', '#16261e', '#262015'),
        top_band_hex='#446e59', top_band_h=11.0,
    )


def build_pill():
    """pill.png 192x96: #26332d, thin 3 px muted sage-green outline (#6f8a78), no gold rim."""
    W, H = 192, 96
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    # margin 2 + radius 29 = 31 px <= 32 px; outline depth 2 + 3 = 5 px <= 32 px.
    base = _poly_round_rect(188, 92, 29, seg=14)

    mat_edge = _flat_mat('pill_edge', '#6f8a78')
    mat_center = _flat_mat('pill_center', '#26332d')

    loft_ring('outline', base, [(0, 0.09), (-3.0, 0.09)], mat_edge, z_back=0.0, smooth=False)
    flat_plate('center', _offset_poly(base, -2.5), 0.0, 0.088, mat_center)

    return render_to(sc, 'pill.png')


def build_pill_brown():
    """pill_brown.png 192x96: same shape as pill, flat body #4a3b30, no rim highlight."""
    W, H = 192, 96
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    base = _poly_round_rect(188, 92, 29, seg=14)

    mat_edge = _flat_mat('pb_edge', '#362a21')
    mat_center = _flat_mat('pb_center', '#4a3b30')

    loft_ring('outline', base, [(0, 0.09), (-2.5, 0.09)], mat_edge, z_back=0.0, smooth=False)
    flat_plate('center', _offset_poly(base, -2.0), 0.0, 0.088, mat_center)

    return render_to(sc, 'pill_brown.png')


def build_btn_square():
    """btn_square.png 192x192: dark green, thin 4 px muted sage-green outline (#6f8a78), no gold rim."""
    W, H = 192, 192
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    base = _poly_round_rect(184, 184, 42, seg=14)

    mat_edge = _flat_mat('sq_edge', '#6f8a78')
    mat_center = _flat_mat('sq_center', '#2c463a', top_band=('#3b5b4b', 68.0, 88.0))

    loft_ring('outline', base, [(0, 0.09), (-4.0, 0.09)], mat_edge, z_back=0.0, smooth=False)
    flat_plate('center', _offset_poly(base, -3.5), 0.0, 0.088, mat_center)

    return render_to(sc, 'btn_square.png')


# ------------------------------------------------------------ Icons
def build_icon_pause():
    """icon_pause.png 192x192: two rounded cream pause bars with dark outline."""
    W, H = 192, 192
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    mat_out = _flat_mat('pause_out', '#3b2c1d')
    mat_cream = _make_hud_mat('pause_cream', '#b89e74', '#ead6b0', '#fbf0d8', '#ffffff',
                              edge_amt=0.55, bevel_r=2.0)

    for idx, x_off in enumerate((-37.0, 37.0)):
        out_pts = _poly_transform(_poly_round_rect(54, 128, 22, seg=12), tx=x_off)
        bar_pts = _poly_transform(_poly_round_rect(42, 116, 16, seg=12), tx=x_off)
        flat_plate(f'out_{idx}', out_pts, 0.0, 0.04, mat_out)
        bevel_plate(f'bar_{idx}', bar_pts, 0.032, 0.155, bevel_w=6.5, bevel_h=0.065,
                    mat=mat_cream, segs=4, smooth=True, angle=50)

    return render_to(sc, 'icon_pause.png')


def _build_single_sword(tag, tx, ty, angle_deg, z_off):
    mat_out = _flat_mat('sw_out', '#3b2716')
    mat_blade = _make_hud_mat('sw_blade', '#bca682', '#e8d8ba', '#faf1dc', '#ffffff',
                              edge_amt=0.65, ao_dist=10.0, ao_dark=0.30)
    mat_gold = _make_hud_mat('sw_gold', '#966014', '#e4ab36', '#fbd96f', '#fff6cc',
                             edge_amt=0.65, ao_dist=10.0, ao_dark=0.35)
    mat_grip = _make_hud_mat('sw_grip', '#422819', '#6e452a', '#966340', '#c48f64',
                             edge_amt=0.35, ao_dist=8.0, ao_dark=0.35)

    def xform(pts):
        return _poly_transform(pts, angle_deg=angle_deg, tx=tx, ty=ty)

    def xform_pt(px, py):
        a = radians(angle_deg)
        return (px * cos(a) - py * sin(a) + tx, px * sin(a) + py * cos(a) + ty)

    # Local sword: crossing at (0, 22), blade tip at (0, 114), pommel at (0, -48)
    shift_y = -22.0
    blade_local = [
        (11.5, 4.0 + shift_y),
        (15.5, 68.0 + shift_y),
        (0.0, 108.0 + shift_y),
        (-15.5, 68.0 + shift_y),
        (-11.5, 4.0 + shift_y),
    ]
    blade_out = _offset_poly(blade_local, 5.5)
    flat_plate(tag + '_bout', xform(blade_out), z_off, z_off + 0.032, mat_out)

    # Diamond-ridged blade (crisp center ridge + bevelled sides)
    bm = bmesh.new()
    v_bot = [bm.verts.new((x * PX, y * PX, z_off + 0.025)) for x, y in xform(blade_local)]
    v_edge = [bm.verts.new((x * PX, y * PX, z_off + 0.052)) for x, y in xform(blade_local)]
    r0 = xform_pt(0.0, 4.0 + shift_y)
    r1 = xform_pt(0.0, 68.0 + shift_y)
    r2 = xform_pt(0.0, 104.0 + shift_y)
    vr0 = bm.verts.new((r0[0] * PX, r0[1] * PX, z_off + 0.118))
    vr1 = bm.verts.new((r1[0] * PX, r1[1] * PX, z_off + 0.112))
    vr2 = bm.verts.new((r2[0] * PX, r2[1] * PX, z_off + 0.068))
    bm.faces.new(list(reversed(v_bot)))
    for i in range(5):
        j = (i + 1) % 5
        bm.faces.new((v_bot[i], v_bot[j], v_edge[j], v_edge[i]))
    # Top facets around central ridge (CCW: 0=BR, 1=UR, 2=Tip, 3=UL, 4=BL)
    bm.faces.new((v_edge[0], v_edge[1], vr1, vr0))
    bm.faces.new((v_edge[1], v_edge[2], vr2, vr1))
    bm.faces.new((v_edge[2], v_edge[3], vr1, vr2))
    bm.faces.new((v_edge[3], v_edge[4], vr0, vr1))
    bm.faces.new((v_edge[4], v_edge[0], vr0))
    _finish_obj(tag + '_blade', bm, mat_blade, smooth=False)

    # Grip + gold bands
    grip_local = _poly_round_rect(17.0, 44.0, 6.0, seg=6)
    grip_local = _poly_transform(grip_local, ty=-19.0 + shift_y)
    grip_out = _offset_poly(grip_local, 5.2)
    flat_plate(tag + '_gout', xform(grip_out), z_off, z_off + 0.032, mat_out)
    bevel_plate(tag + '_grip', xform(grip_local), z_off + 0.024, z_off + 0.105,
                bevel_w=4.0, bevel_h=0.04, mat=mat_grip, segs=3)
    for bi, by in enumerate((-13.0, -25.0)):
        band = _poly_transform(_poly_round_rect(20.0, 5.5, 2.2, seg=5), ty=by + shift_y)
        bevel_plate(f'{tag}_band_{bi}', xform(band), z_off + 0.045, z_off + 0.114,
                    bevel_w=1.8, bevel_h=0.02, mat=mat_gold, segs=2)

    # Curved gold crossguard with rounded ends
    guard_pts = [(-29.0, 4.5 + shift_y), (-14.0, 0.5 + shift_y), (0.0, -1.0 + shift_y),
                 (14.0, 0.5 + shift_y), (29.0, 4.5 + shift_y)]
    guard_strip = _poly_thick_strip(guard_pts, (7.0, 6.5, 7.2, 6.5, 7.0), cap_seg=8)
    guard_out = _offset_poly(guard_strip, 5.2)
    flat_plate(tag + '_xout', xform(guard_out), z_off, z_off + 0.036, mat_out, concave=True)
    rounded_pillow_strip(tag + '_guard', xform(guard_strip), z_off + 0.028, z_off + 0.10, z_off + 0.145,
                         mat_gold, bev_in=2.4)

    # Chunky gold pommel
    px, py = xform_pt(0.0, -41.0 + shift_y)
    flat_plate(tag + '_pout', _poly_circle(16.5, seg=24, cx=px, cy=py), z_off, z_off + 0.032, mat_out)
    sphere_cap(tag + '_pommel', px, py, z_off + 0.026, 11.5, 11.5, 0.105, mat_gold, seg=22, rings=8)


def build_icon_swords():
    """icon_swords.png 192x192: crossed broad cream blades with gold hilts."""
    W, H = 192, 192
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    _build_single_sword('sw_back', tx=0.0, ty=-2.0, angle_deg=-43.0, z_off=0.0)
    _build_single_sword('sw_front', tx=0.0, ty=-2.0, angle_deg=43.0, z_off=0.150)

    return render_to(sc, 'icon_swords.png')


def build_icon_retry():
    """icon_retry.png 192x192: bold clockwise cream circular arrow with dark outline."""
    W, H = 192, 192
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    mat_out = _flat_mat('ret_out', '#3d281a')
    mat_cream = _make_hud_mat('ret_cream', '#b59a70', '#ead6b2', '#fcf2dc', '#ffffff',
                              edge_amt=0.55, bevel_r=2.2)

    R = 52.0
    a0 = radians(46.0)
    a1 = radians(326.0)
    steps = 44
    pts = [(R * cos(a0 + (a1 - a0) * i / steps), R * sin(a0 + (a1 - a0) * i / steps))
           for i in range(steps + 1)]
    arc_strip = _poly_thick_strip(pts, 13.5, cap_start=False, cap_end=True, cap_seg=10)

    # Arrowhead at 46 deg pointing clockwise along tangent (sin a, -cos a)
    ax, ay = R * cos(a0), R * sin(a0)
    tx, ty = sin(a0), -cos(a0)
    nx, ny = cos(a0), sin(a0)  # outward radial
    arrow_head = _clean_poly([
        (ax - tx * 6.0 + nx * 28.0, ay - ty * 6.0 + ny * 28.0),
        (ax - tx * 6.0 - nx * 28.0, ay - ty * 6.0 - ny * 28.0),
        (ax + tx * 34.0, ay + ty * 34.0),
    ])
    arrow_head = _round_corners(arrow_head, 4.0, seg=4)

    arc_out = _offset_poly(arc_strip, 5.5)
    head_out = _offset_poly(arrow_head, 5.5)

    flat_plate('arc_out', arc_out, 0.0, 0.040, mat_out, concave=True)
    flat_plate('head_out', head_out, 0.0, 0.041, mat_out, concave=True)
    rounded_pillow_strip('arc', arc_strip, 0.032, 0.115, 0.155, mat_cream, bev_in=4.0)
    bevel_plate('head', arrow_head, 0.032, 0.160, bevel_w=5.5, bevel_h=0.055,
                mat=mat_cream, segs=3, smooth=True, angle=46)

    return render_to(sc, 'icon_retry.png')


def build_icon_coin():
    """icon_coin.png 192x192: chunky gold coin with a raised faceted diamond."""
    W, H = 192, 192
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    base = _poly_circle(80.0, seg=56)

    mat_out = _flat_mat('coin_out', '#4e2f0a')
    mat_rim = _make_hud_mat('coin_rim', '#9e6212', '#e4a728', '#fae072', '#fff8d4',
                            edge_amt=0.65, bevel_r=1.8)
    mat_groove = _make_hud_mat('coin_groove', '#7d4a0c', '#ab6c16', '#d18e1f')
    mat_bed = _make_hud_mat('coin_bed', '#b67314', '#e8aa2a', '#f9d45c', '#fff0a4',
                            edge_amt=0.35, ao_dist=16.0, ao_dark=0.38)
    mat_dia = _make_hud_mat('coin_dia', '#9e5d10', '#f0b62c', '#ffea8c', '#fffbe0',
                            edge_amt=0.72, ao_dist=10.0, ao_dark=0.25)

    loft_ring('outline', base, [(0, 0.045), (-5.5, 0.045)], mat_out, z_back=0.0, smooth=False)
    loft_ring('rim', base,
              [(-5.5, 0.03), (-7.0, 0.115), (-11.5, 0.172), (-18.5, 0.172),
               (-23.0, 0.12), (-24.5, 0.045)],
              mat_rim, z_back=0.0, smooth=True, angle=52)
    loft_ring('groove', base,
              [(-24.5, 0.082), (-26.5, 0.068), (-28.5, 0.068)],
              mat_groove, z_back=0.0, smooth=True, angle=48)
    flat_plate('bed', _offset_poly(base, -27.5), 0.0, 0.088, mat_bed)

    # Raised 4-facet diamond with dark bronze base halo
    dia_out = _clean_poly([(0, 42), (33, 0), (0, -42), (-33, 0)])
    dia_pts = _clean_poly([(0, 36), (27, 0), (0, -36), (-27, 0)])
    flat_plate('dia_collar', dia_out, 0.084, 0.106, mat_groove)
    pyramid_relief('diamond', dia_pts, (0.0, 0.0), z_bot=0.088, z_rim=0.118, z_apex=0.228,
                   mat=mat_dia, smooth=False)

    return render_to(sc, 'icon_coin.png')


# ------------------------------------------------------------ Stars
def _star_points(r_out=82.0, r_in=45.0, n=5):
    pts = []
    for i in range(n * 2):
        a = radians(90.0 + i * (180.0 / n))
        r = r_out if (i % 2 == 0) else r_in
        pts.append((r * cos(a), r * sin(a)))
    return _clean_poly(pts)


def build_star():
    """star.png 192x192: plump bevelled faceted gold star."""
    W, H = 192, 192
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    raw = _star_points(84.0, 41.0, 5)
    raw_cy = -5.0  # optical center shift for 5-point star
    raw = _poly_transform(raw, ty=raw_cy)
    rounded_out = _round_corners(raw, [8.5 if i % 2 == 0 else 4.0 for i in range(10)], seg=5)
    star_out = _offset_poly(rounded_out, 1.5)
    star_in = _offset_poly(rounded_out, -5.0)
    star_core = _poly_transform(_star_points(68.0, 33.0, 5), ty=raw_cy)

    mat_out = _flat_mat('st_out', '#4b2c0a')
    mat_gold_rim = _make_hud_mat('st_rim', '#9e5d10', '#e5a424', '#f9d864', '#fff6c8', edge_amt=0.55)
    mat_facets = _make_hud_mat('st_fac', '#a85f10', '#f4be32', '#ffe97e', '#fffbd4',
                               edge_amt=0.65, ao_dist=10.0, ao_dark=0.22)

    flat_plate('outline', star_out, 0.0, 0.045, mat_out, concave=True)
    flat_plate('shoulder', star_in, 0.036, 0.095, mat_gold_rim, concave=True)
    pyramid_relief('star_body', star_core, (0.0, raw_cy), z_bot=0.045, z_rim=0.095, z_apex=0.235,
                   mat=mat_facets, smooth=False)

    return render_to(sc, 'star.png')


def build_star_empty():
    """star_empty.png 192x192: hollow cream-parchment star matching `star` silhouette, no loft_ring."""
    W, H = 192, 192
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    raw_cy = -5.0
    raw = _poly_transform(_star_points(84.0, 41.0, 5), ty=raw_cy)
    rounded_out = _round_corners(raw, [8.5 if i % 2 == 0 else 4.0 for i in range(10)], seg=5)
    star_out = _offset_poly(rounded_out, 1.5)
    # Build inset stars from scaled radii (no inward _offset_poly, no loft_ring crossing at tips)
    raw_rim = _poly_transform(_star_points(78.5, 37.0, 5), ty=raw_cy)
    star_rim = _round_corners(raw_rim, [6.8 if i % 2 == 0 else 3.5 for i in range(10)], seg=5)
    raw_in = _poly_transform(_star_points(68.0, 31.0, 5), ty=raw_cy)
    star_in = _round_corners(raw_in, [5.2 if i % 2 == 0 else 2.8 for i in range(10)], seg=5)

    mat_out = _flat_mat('se_out', '#57422d')
    mat_rim = _flat_mat('se_rim', '#a68b67')
    mat_in = _flat_mat('se_in', '#efe3cb')

    flat_plate('outline', star_out, 0.0, 0.045, mat_out, concave=True)
    flat_plate('rim_plate', star_rim, 0.036, 0.095, mat_rim, concave=True)
    flat_plate('hollow', star_in, 0.082, 0.130, mat_in, concave=True)

    return render_to(sc, 'star_empty.png')


# ------------------------------------------------------------ Hexagon badges
def _build_hex_badge_base(outline_hex, rim_cols, bed_cols):
    outer = _poly_hex(86.0, fillet=12.0, seg=5)

    mat_out = _flat_mat('hx_out', outline_hex)
    mat_rim = _make_hud_mat('hx_rim', *rim_cols, edge_amt=0.58, bevel_r=1.6)
    mat_grp = _make_hud_mat('hx_grp', bed_cols[0], bed_cols[0], bed_cols[1])
    mat_bed = _make_hud_mat('hx_bed', *bed_cols, edge_amt=0.35, ao_dist=16.0, ao_dark=0.35)

    loft_ring('outline', outer, [(0, 0.045), (-5.5, 0.045)], mat_out, z_back=0.0, smooth=False)
    loft_ring('rim', outer,
              [(-5.5, 0.03), (-7.0, 0.115), (-11.0, 0.168), (-17.5, 0.168),
               (-21.5, 0.115), (-23.0, 0.045)],
              mat_rim, z_back=0.0, smooth=True, angle=46)
    loft_ring('groove', outer,
              [(-23.0, 0.082), (-25.0, 0.068), (-26.5, 0.068)],
              mat_grp, z_back=0.0, smooth=True, angle=46)
    flat_plate('bed', _offset_poly(outer, -25.5), 0.0, 0.088, mat_bed)


def build_badge_frost():
    """badge_frost.png 192x192: blue hex badge with raised snowflake."""
    W, H = 192, 192
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    _build_hex_badge_base(
        '#1f334a',
        rim_cols=('#6b829c', '#c6d6e6', '#eef6fc', '#ffffff'),
        bed_cols=('#1a4a8a', '#2e78c8', '#56aef0', '#a8dcff'),
    )

    mat_halo = _flat_mat('fr_halo', '#1a4a8a')
    mat_snow = _make_hud_mat('fr_snow', '#90c8ef', '#e2f4ff', '#f7fcff', '#ffffff',
                             edge_amt=0.70, bevel_r=1.4, ao_dist=8.0, ao_dark=0.22)

    # 6-armed snowflake (vertical axis at 90 deg)
    for k in range(6):
        a = radians(90.0 + 60.0 * k)
        ca, sa = cos(a), sin(a)
        arm = _poly_thick_strip([(0.0, 0.0), (41.0 * ca, 41.0 * sa)], 4.6, cap_start=True, cap_end=True, cap_seg=6)
        flat_plate(f'arm_h_{k}', _offset_poly(arm, 2.5), 0.084, 0.104, mat_halo, concave=True)
        rounded_pillow_strip(f'arm_{k}', arm, 0.090, 0.145, 0.175, mat_snow, bev_in=1.8)

        bx, by = 24.0 * ca, 24.0 * sa
        for sgn in (-1.0, 1.0):
            ba = a + radians(52.0 * sgn)
            br = _poly_thick_strip([(bx, by), (bx + 14.5 * cos(ba), by + 14.5 * sin(ba))],
                                   3.6, cap_start=True, cap_end=True, cap_seg=5)
            flat_plate(f'br_h_{k}_{sgn}', _offset_poly(br, 2.2), 0.084, 0.102, mat_halo, concave=True)
            rounded_pillow_strip(f'br_{k}_{sgn}', br, 0.090, 0.140, 0.168, mat_snow, bev_in=1.5)

    # Raised central hex gem hub
    hub = _poly_hex(12.5, fillet=1.5, seg=3)
    pyramid_relief('snow_hub', hub, (0.0, 0.0), z_bot=0.090, z_rim=0.148, z_apex=0.205, mat=mat_snow, smooth=False)

    return render_to(sc, 'badge_frost.png')


def build_badge_grove():
    """badge_grove.png 192x192: green hex badge with raised leaf."""
    W, H = 192, 192
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    _build_hex_badge_base(
        '#2c3416',
        rim_cols=('#8a7b4c', '#e0cfa2', '#f7ecd0', '#fffaf0'),
        bed_cols=('#2f5217', '#4f8226', '#74ad3c', '#b4de68'),
    )

    mat_halo = _flat_mat('gr_halo', '#284614')
    mat_leaf = _make_hud_mat('gr_leaf', '#6ea426', '#a4d644', '#d4f26b', '#f2ffaa',
                             edge_amt=0.60, ao_dist=10.0, ao_dark=0.25)
    mat_rib = _make_hud_mat('gr_rib', '#88ba32', '#c8ec5c', '#ecff9c', '#ffffff', edge_amt=0.50)

    # Plump leaf angled diagonally up-right (42 deg)
    ang = 42.0
    # Local leaf: stem base at (-29, 0), rounded belly, pointed tip at (+37, 0)
    steps = 18
    leaf_local = []
    for i in range(steps + 1):
        t = i / steps
        x = -29.0 + 66.0 * t
        w = 24.5 * (sin(pi * t) ** 0.78) * (1.0 - 0.14 * t)
        leaf_local.append((x, -w))
    for i in range(steps - 1, 0, -1):
        t = i / steps
        x = -29.0 + 66.0 * t
        w = 24.5 * (sin(pi * t) ** 0.78) * (1.0 - 0.14 * t)
        leaf_local.append((x, w))
    leaf_local = _clean_poly(leaf_local)
    leaf_pts = _poly_transform(leaf_local, angle_deg=ang, tx=2.0, ty=1.0)
    leaf_halo = _offset_poly(leaf_pts, 3.0)

    # Stem tail sticking out lower-left
    stem_local = [(-41.0, 2.5), (-32.0, -0.5), (-22.0, 0.0)]
    stem_pts = _poly_thick_strip(_poly_transform(stem_local, angle_deg=ang, tx=2.0, ty=1.0),
                                 (3.2, 3.5, 4.0), cap_start=True, cap_end=True, cap_seg=6)
    flat_plate('stem_halo', _offset_poly(stem_pts, 2.4), 0.084, 0.104, mat_halo, concave=True)
    rounded_pillow_strip('stem', stem_pts, 0.090, 0.130, 0.155, mat_leaf, bev_in=1.5)

    # Two-faceted leaf body split by central midrib ridge for crisp upper-left light!
    flat_plate('leaf_halo', leaf_halo, 0.084, 0.106, mat_halo, concave=True)
    bm = bmesh.new()
    n = len(leaf_pts)
    vb = [bm.verts.new((x * PX, y * PX, 0.088)) for x, y in leaf_pts]
    ve = [bm.verts.new((x * PX, y * PX, 0.118)) for x, y in leaf_pts]
    spine_pts = _poly_transform([(-29.0 + 66.0 * (i / steps), 0.0) for i in range(steps + 1)],
                                angle_deg=ang, tx=2.0, ty=1.0)
    vs = [ve[0]]
    for i in range(1, steps):
        t = i / steps
        z_sp = 0.125 + 0.078 * (sin(pi * t) ** 0.72)
        vs.append(bm.verts.new((spine_pts[i][0] * PX, spine_pts[i][1] * PX, z_sp)))
    vs.append(ve[steps])

    fb = bm.faces.new(list(reversed(vb)))
    bm.normal_update()
    bmesh.ops.triangulate(bm, faces=[fb], quad_method='BEAUTY', ngon_method='EAR_CLIP')
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((vb[i], vb[j], ve[j], ve[i]))
    # Lower half (indices 0..steps) -> spine 0..steps
    for i in range(steps):
        if i == 0:
            bm.faces.new((ve[0], ve[1], vs[1]))
        elif i == steps - 1:
            bm.faces.new((ve[steps - 1], ve[steps], vs[steps - 1]))
        else:
            bm.faces.new((ve[i], ve[i + 1], vs[i + 1], vs[i]))
    # Upper half (indices steps..n-1, 0) -> spine steps..0
    for i in range(steps):
        u0 = steps + i
        u1 = (steps + i + 1) % n
        s0 = steps - i
        s1 = steps - i - 1
        if i == 0:
            bm.faces.new((ve[u0], ve[u1], vs[s1]))
        elif i == steps - 1:
            bm.faces.new((ve[u0], ve[u1], vs[s0]))
        else:
            bm.faces.new((ve[u0], ve[u1], vs[s1], vs[s0]))
    _finish_obj('leaf_body', bm, mat_leaf, smooth=True, angle=30)

    # Raised central midrib highlight
    rib_pts = _poly_thick_strip(_poly_transform([(-23.0, 0.0), (0.0, 0.0), (24.0, 0.0)],
                                                angle_deg=ang, tx=2.0, ty=1.0),
                                (2.8, 2.5, 1.5), cap_start=True, cap_end=True, cap_seg=5)
    flat_plate('midrib', rib_pts, 0.115, 0.212, mat_rib, concave=True)

    return render_to(sc, 'badge_grove.png')


def build_badge_ember():
    """badge_ember.png 192x192: crimson hex badge with raised flame."""
    W, H = 192, 192
    sc = reset_scene(W, H, samples=24)
    add_ortho_cam(sc, W, H)

    _build_hex_badge_base(
        '#3d1912',
        rim_cols=('#966d42', '#e0c08f', '#f7e5c6', '#fffaf0'),
        bed_cols=('#6e1912', '#b03022', '#db4f38', '#ff8c66'),
    )

    mat_halo = _flat_mat('em_halo', '#63140e')
    mat_outer = _make_hud_mat('em_outer', '#c94c12', '#f78e20', '#ffd04c', '#fff09c',
                              edge_amt=0.65, ao_dist=10.0, ao_dark=0.22)
    mat_inner = _make_hud_mat('em_inner', '#f2b82a', '#ffe468', '#fff7ba', '#ffffff',
                              edge_amt=0.60)

    # Bold plump S-curved outer flame matching concept art
    outer_ctrl = [
        (0.0, -37.0),
        (17.0, -34.0),
        (29.0, -21.0),
        (30.0, -4.0),
        (22.0, 12.0),
        (14.0, 21.0),
        (9.0, 34.0),
        (2.0, 42.0),
        (-3.0, 29.0),
        (-9.0, 18.0),
        (-13.0, 24.0),
        (-22.0, 13.0),
        (-28.0, -4.0),
        (-28.0, -21.0),
        (-16.0, -34.0),
    ]
    flame_out = _round_corners(outer_ctrl, 9.0, seg=5)
    flame_halo = _offset_poly(flame_out, 3.0)

    # Plump inner yellow teardrop core
    inner_ctrl = [
        (0.0, -29.0),
        (11.0, -25.0),
        (15.0, -13.0),
        (10.0, -1.0),
        (2.0, 11.0),
        (-1.0, 16.0),
        (-7.0, 4.0),
        (-14.0, -11.0),
        (-11.0, -24.0),
    ]
    flame_in = _round_corners(inner_ctrl, 7.0, seg=5)

    flat_plate('flame_halo', flame_halo, 0.084, 0.106, mat_halo, concave=True)
    rounded_pillow_strip('flame_outer', flame_out, 0.090, 0.135, 0.158, mat_outer, bev_in=4.0)
    rounded_pillow_strip('flame_inner', flame_in, 0.140, 0.175, 0.205, mat_inner, bev_in=3.0)

    return render_to(sc, 'badge_ember.png')


# ------------------------------------------------------------ Ice Knight Portrait
def _patch_outline_for_cycles():
    """kit3d's Outline uses EEVEE backface culling. Make it camera-ray backfacing-only in Cycles."""
    om = bpy.data.materials.get('Outline')
    if not om:
        return
    om.use_nodes = True
    nt = om.node_tree
    N, L = nt.nodes, nt.links
    N.clear()
    geo = N.new('ShaderNodeNewGeometry')
    lp = N.new('ShaderNodeLightPath')
    trans = N.new('ShaderNodeBsdfTransparent')
    emit = N.new('ShaderNodeEmission')
    emit.inputs[0].default_value = lin('#2a1c22')
    # Solidify flipped outer shell: front of silhouette hits Backfacing=0 (draw outline),
    # near surface of body hits Backfacing=1 (transparent so knight shows through).
    mx_bf = N.new('ShaderNodeMixShader')
    L.new(geo.outputs['Backfacing'], mx_bf.inputs[0])
    L.new(emit.outputs[0], mx_bf.inputs[1])
    L.new(trans.outputs[0], mx_bf.inputs[2])
    # Hide outline from shadow/bounce rays so it never casts dark shadows on armor.
    mx_cam = N.new('ShaderNodeMixShader')
    L.new(lp.outputs['Is Camera Ray'], mx_cam.inputs[0])
    L.new(trans.outputs[0], mx_cam.inputs[1])
    L.new(mx_bf.outputs[0], mx_cam.inputs[2])
    out = N.new('ShaderNodeOutputMaterial')
    L.new(mx_cam.outputs[0], out.inputs[0])


def build_portrait_f01():
    """portrait_F01.png 512x512: Ice Knight from blend, stance, 3/4 front facing right."""
    W, H = 512, 512
    bpy.ops.wm.open_mainfile(filepath=KNIGHT_BLEND)
    sc = bpy.context.scene
    _configure_render(sc, W, H, samples=48)
    _patch_outline_for_cycles()

    # Remove existing cameras/lights so framing and upper-left lighting are exact.
    for o in list(bpy.data.objects):
        if o.type in ('CAMERA', 'LIGHT'):
            bpy.data.objects.remove(o, do_unlink=True)

    # Set battle stance pose.
    rig = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
    if rig is not None:
        act = bpy.data.actions.get('IMS_Stance') or bpy.data.actions.get('Idle')
        if act is not None:
            ad = rig.animation_data_create()
            ad.action = act
            if getattr(act, 'slots', None):
                ad.action_slot = act.slots[0]
            sc.frame_set(int(act.frame_range[0]))
    bpy.context.view_layer.update()

    # Collect visible subject meshes (IceKnight + Base).
    meshes = [o for o in bpy.data.objects if o.type == 'MESH' and not o.hide_render]
    deps = bpy.context.evaluated_depsgraph_get()

    # Camera basis: Knight faces -Y in Blender. Camera on his right side (-X, -Y)
    # makes him face 3/4 front toward SCREEN RIGHT with plume trailing LEFT.
    az = radians(30.0)
    el = radians(14.0)
    v_cam = Vector((-sin(az) * cos(el), -cos(az) * cos(el), sin(el))).normalized()
    f = -v_cam
    world_up = Vector((0.0, 0.0, 1.0))
    R = f.cross(world_up).normalized()
    CU = R.cross(f).normalized()

    u_min = v_min = float('inf')
    u_max = v_max = float('-inf')
    for ob in meshes:
        ob_eval = ob.evaluated_get(deps)
        me = ob_eval.to_mesh()
        mw = ob.matrix_world
        for v in me.vertices:
            p = mw @ v.co
            u = p.dot(R)
            vv = p.dot(CU)
            if u < u_min:
                u_min = u
            if u > u_max:
                u_max = u
            if vv < v_min:
                v_min = vv
            if vv > v_max:
                v_max = vv
        ob_eval.to_mesh_clear()

    center = R * (0.5 * (u_min + u_max)) + CU * (0.5 * (v_min + v_max))
    span = max(u_max - u_min, v_max - v_min)
    ortho_scale = span * 1.10
    dist = max(4.0, span * 4.0)

    cd = bpy.data.cameras.new('Portrait_Cam')
    cd.type = 'ORTHO'
    cd.sensor_fit = 'HORIZONTAL'
    cd.ortho_scale = ortho_scale
    cd.clip_start = 0.05
    cd.clip_end = 100.0
    co = bpy.data.objects.new('Portrait_Cam', cd)
    rot_mat = Matrix((
        (R.x, CU.x, -f.x),
        (R.y, CU.y, -f.y),
        (R.z, CU.z, -f.z),
    )).to_4x4()
    co.matrix_world = Matrix.Translation(center + v_cam * dist) @ rot_mat
    sc.collection.objects.link(co)
    sc.camera = co

    # Soft neutral sky world (hidden behind transparent film) for painted shadow fill.
    wld = sc.world or bpy.data.worlds.new('Portrait_World')
    sc.world = wld
    wld.use_nodes = True
    wnt = wld.node_tree
    wnt.nodes.clear()
    bg = wnt.nodes.new('ShaderNodeBackground')
    bg.inputs[0].default_value = (0.86, 0.90, 0.95, 1.0)
    bg.inputs[1].default_value = 0.62
    wout = wnt.nodes.new('ShaderNodeOutputWorld')
    wnt.links.new(bg.outputs[0], wout.inputs[0])

    def add_sun(name, direction_from, color, energy, angle_deg):
        ld = bpy.data.lights.new(name, type='SUN')
        ld.color = color
        ld.energy = energy
        ld.angle = radians(angle_deg)
        lo = bpy.data.objects.new(name, ld)
        d = direction_from.normalized()
        lo.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        sc.collection.objects.link(lo)

    # Soft painted key from upper left, cool fill from right, gentle rim from upper back-left.
    add_sun('Key', -0.52 * R + 0.62 * CU + 0.59 * v_cam, (1.0, 0.96, 0.89), 3.0, 22.0)
    add_sun('Fill', 0.72 * R + 0.22 * CU + 0.66 * v_cam, (0.82, 0.90, 1.0), 0.75, 45.0)
    add_sun('Rim', -0.35 * R + 0.70 * CU - 0.62 * v_cam, (0.98, 0.96, 0.92), 0.85, 30.0)

    return render_to(sc, 'portrait_F01.png')


# ------------------------------------------------------------ Contact sheet
def build_sheet():
    """Compose sheet.png at 1:1 resolution on a cream background with no text."""
    M, G = 36, 28
    row1 = ['tray.png', 'card.png', 'btn_red.png', 'btn_green.png']
    row2 = ['pill.png', 'pill_brown.png', 'btn_square.png', 'icon_pause.png', 'icon_swords.png', 'icon_retry.png', 'icon_coin.png']
    row3 = ['star.png', 'star_empty.png', 'badge_frost.png', 'badge_grove.png', 'badge_ember.png']

    def load_rgba(fname):
        p = os.path.join(OUT_DIR, fname)
        im = bpy.data.images.load(p, check_existing=False)
        w, h = im.size[0], im.size[1]
        buf = np.empty(w * h * 4, dtype=np.float32)
        im.pixels.foreach_get(buf)
        bpy.data.images.remove(im)
        return buf.reshape((h, w, 4))

    rows_data = [[load_rgba(f) for f in row] for row in (row1, row2, row3)]
    portrait = load_rgba('portrait_F01.png')

    row_widths = [sum(a.shape[1] for a in r) + G * (len(r) - 1) for r in rows_data]
    row_heights = [max(a.shape[0] for a in r) for r in rows_data]
    left_w = max(row_widths)
    left_h = sum(row_heights) + G * (len(rows_data) - 1)
    ph, pw = portrait.shape[0], portrait.shape[1]

    SW = M + left_w + M + pw + M
    SH = M + max(left_h, ph) + M

    bg = np.array([int('f6', 16) / 255.0, int('ec', 16) / 255.0, int('da', 16) / 255.0, 1.0],
                  dtype=np.float32)
    canvas = np.empty((SH, SW, 4), dtype=np.float32)
    canvas[:, :, :] = bg

    def blit(src, x0, y_top):
        h, w = src.shape[0], src.shape[1]
        y_bot = SH - y_top - h
        dst = canvas[y_bot:y_bot + h, x0:x0 + w]
        a = src[:, :, 3:4]
        dst[:, :, :3] = dst[:, :, :3] * (1.0 - a) + src[:, :, :3] * a
        dst[:, :, 3] = 1.0

    y_cur = M
    for r, rh in zip(rows_data, row_heights):
        x_cur = M
        for arr in r:
            h, w = arr.shape[0], arr.shape[1]
            blit(arr, x_cur, y_cur + (rh - h) // 2)
            x_cur += w + G
        y_cur += rh + G

    px0 = M + left_w + M
    py0 = M + (max(left_h, ph) - ph) // 2
    blit(portrait, px0, py0)

    sheet = bpy.data.images.new('sheet', width=SW, height=SH, alpha=True)
    sheet.colorspace_settings.name = 'sRGB'
    sheet.pixels.foreach_set(canvas.ravel())
    sheet.filepath_raw = os.path.join(OUT_DIR, 'sheet.png')
    sheet.file_format = 'PNG'
    sheet.save()
    bpy.data.images.remove(sheet)
    return os.path.join(OUT_DIR, 'sheet.png')


def main():
    builders = [
        build_tray,
        build_card,
        build_btn_red,
        build_btn_green,
        build_pill,
        build_pill_brown,
        build_btn_square,
        build_icon_pause,
        build_icon_swords,
        build_icon_retry,
        build_icon_coin,
        build_star,
        build_star_empty,
        build_badge_frost,
        build_badge_grove,
        build_badge_ember,
        build_portrait_f01,
    ]
    for fn in builders:
        path = fn()
        print('RENDERED', os.path.basename(path))
    sheet_path = build_sheet()
    print('RENDERED', os.path.basename(sheet_path))


if __name__ == '__main__':
    main()
