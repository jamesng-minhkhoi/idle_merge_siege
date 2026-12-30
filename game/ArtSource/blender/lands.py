"""What makes each land its own place: its crossing, two large props and one more tree shape.
Every model is one mesh with vertex colours, like the rest of env.py. Y+ points at the fort."""
import math, random
from typing import List
import bmesh
from mathutils import Vector
from kit import (clamp01, lerp_rgb, make_bevel_box, make_crystal, make_cylinder, make_flame_tongue, make_icosphere, make_lathe, make_leaf,
                 make_sphere, make_wedge_arch, xform)
from env import _build_single_mesh_root, _merge_bm, _sun_shade


class Paint:
    """Collects shapes by colour, so that a model stays one mesh."""
    def __init__(self): self.groups = {}

    def add(self, shape, colour, low=None):
        key = (colour, low or tuple(c * .72 for c in colour))
        if key not in self.groups: self.groups[key] = bmesh.new()
        _merge_bm(self.groups[key], shape)

    def root(self, name, height=1.0):
        parts = []
        for (top, low), bm in self.groups.items():
            parts.append((bm, (lambda t, l: lambda co, n, _f: _sun_shade(lerp_rgb(l, t, clamp01(co.z / height + .25)), n, warm=.20, dark=.22))(top, low), True))
        return _build_single_mesh_root("IMS_Env_" + name, parts)


WOOD, DARKWOOD, STRAW, STRAW2 = (.70, .48, .28), (.42, .27, .17), (.93, .74, .34), (.84, .60, .24)
PUMP, STEM, STONE, STONE2 = (.94, .50, .16), (.42, .50, .22), (.76, .70, .60), (.64, .58, .50)
ICE, ICE2, SNOW, RED = (.62, .87, .98), (.42, .72, .93), (.96, .98, 1.0), (.80, .26, .22)
OBS, OBS2, LAVA, HOT, IRON = (.26, .22, .30), (.35, .29, .37), (.98, .42, .12), (1.0, .82, .36), (.40, .38, .43)


def box(size, at, rot=(0, 0, 0), bevel=.03, **k): return make_bevel_box(size, bevel=bevel, segments=1, mat=xform(at, rot), **k)


def build_bridge_stone():
    """Autumn: a low stone arch with parapets."""
    p, rng = Paint(), random.Random(5)
    for i in range(5):
        y = -.60 + (i + .5) * .24; h = .11 * math.cos(y / .60 * math.pi * .5)
        for k in range(3):
            p.add(box((.575, .225, .10), (-.60 + k * .60, y, .10 + h), (0, 0, rng.uniform(-2, 2))), STONE if (i + k) % 2 else STONE2)
        for s in (-1, 1):
            p.add(box((.20, .23, .24), (s * .93, y, .22 + h), bevel=0), STONE2 if i % 2 else STONE)
    for s in (-1, 1):
        for y in (-.66, .66):
            p.add(box((.28, .26, .42), (s * .95, y, .21), bevel=.05, taper_top=(.86, .86)), STONE)
            p.add(make_icosphere(.12, subdivisions=1, mat=xform((s * .95, y, .48))), PUMP)
    return p.root("Bridge_Stone", .4)


def build_bridge_ice():
    """Snow: floes of ice laid side by side, with ice spikes at the corners."""
    p, rng = Paint(), random.Random(9)
    for i in range(5):
        y = -.60 + (i + .5) * .25
        x = -.95
        for k in range(2):
            w = rng.uniform(.80, 1.06) if k == 0 else .95 - x
            p.add(box((w - .04, .225, .13), (x + w * .5, y, .11), (0, 0, rng.uniform(-3, 3)), bevel=.035), ICE if (i + k) % 2 else (.76, .93, 1.0), ICE2)
            x += w
    for s in (-1, 1):
        for y, h in ((-.62, .62), (.62, .78), (0.0, .40)):
            p.add(make_crystal(height=h, radius=.13, sides=5, mat=xform((s * 1.0, y, .02), (0, s * 12, 0))), ICE, ICE2)
            p.add(make_crystal(height=h * .55, radius=.08, sides=5, mat=xform((s * 1.12, y + .13, .02), (0, s * 28, 0))), (.80, .95, 1.0), ICE2)
    return p.root("Bridge_Ice", .7)


def build_bridge_iron():
    """Ember land: dark iron plates on chains, glowing rivets."""
    p = Paint()
    for i in range(5):
        y = -.60 + (i + .5) * .24
        p.add(box((1.86, .205, .07), (0, y, .12), bevel=.02), IRON if i % 2 else OBS2)
        for x in (-.72, .72): p.add(make_icosphere(.042, subdivisions=1, mat=xform((x, y, .165))), HOT)
    for s in (-1, 1):
        for y in (-.66, .66):
            p.add(box((.26, .26, .60), (s * .96, y, .30), bevel=.05, taper_top=(.70, .70)), OBS)
            p.add(make_flame_tongue(height=.34, width=.13, curve_x=.02, curve_y=0, segments=5, mat=xform((s * .96, y, .58))), LAVA, HOT)
        for i in range(6):
            y = -.50 + i * .20; z = .30 + .16 * abs(y / .6) ** 1.6
            p.add(box((.06, .15, .06) if i % 2 else (.10, .15, .035), (s * .94, y, z), bevel=.012), IRON)
    return p.root("Bridge_Iron", .6)


def build_haystack():
    p, rng = Paint(), random.Random(3)
    p.add(make_lathe([(0, 0), (.66, 0), (.74, .22), (.62, .62), (.34, .98), (.06, 1.16), (0, 1.17)], segments=11, smooth=True), STRAW, STRAW2)
    p.add(make_lathe([(.735, .30), (.765, .30), (.745, .40), (.715, .40)], segments=11, cap_bottom=False, cap_top=False), DARKWOOD)
    p.add(make_cylinder(.035, .035, 1.0, segments=5, mat=xform((.46, -.42, .55), (24, 22, 0))), DARKWOOD)
    for k in (-1, 0, 1): p.add(box((.035, .035, .30), (.46 + .16 + k * .085, -.42 - .20, 1.10), (24, 22, 0), bevel=.0), IRON)
    for x, y, r in ((-.72, -.52, .27), (-.26, -.80, .20), (.86, .02, .22)):
        for j in range(5):
            a = j * math.tau / 5
            p.add(make_sphere(r * .66, u_segments=6, v_segments=4, scale=(1, 1, 1.12), mat=xform((x + math.cos(a) * r * .45, y + math.sin(a) * r * .45, r * .70))), PUMP, (.80, .33, .12))
        p.add(make_cylinder(.032, .022, .13, segments=5, mat=xform((x, y, r * 1.52), (14, 0, 0))), STEM)
    return p.root("Haystack", 1.0)


def build_windmill():
    """Autumn: a small mill; its sails are the largest shape of this land."""
    p = Paint()
    p.add(make_lathe([(0, 0), (.62, 0), (.56, .30), (.40, 1.30), (0, 1.30)], segments=10, smooth=True), (.93, .85, .70), (.74, .62, .46))
    p.add(make_lathe([(0, 1.28), (.54, 1.28), (.34, 1.66), (0, 1.98)], segments=10, smooth=True), (.86, .36, .20), (.66, .24, .16))
    p.add(box((.28, .08, .46), (0, -.57, .24), (-8, 0, 0)), DARKWOOD)
    p.add(make_cylinder(.05, .05, .40, segments=6, mat=xform((0, -.52, 1.34), (90, 0, 0))), DARKWOOD)
    for i in range(4):
        a = 22 + i * 90; r = math.radians(a)
        at = lambda d, off: (math.sin(r) * d + math.cos(r) * off, -.72, 1.34 + math.cos(r) * d - math.sin(r) * off)
        p.add(box((.06, .05, 1.05), at(.55, 0), (0, a, 0), bevel=0), DARKWOOD)
        p.add(box((.26, .025, .78), at(.64, .15), (0, a, 0), bevel=0), (.98, .93, .80), (.86, .76, .58))
    p.add(make_sphere(.09, u_segments=6, v_segments=4, mat=xform((0, -.76, 1.34))), (.95, .72, .26))
    return p.root("Windmill", 1.6)


def build_ice_crystals():
    p = Paint()
    p.add(make_sphere(.72, u_segments=9, v_segments=4, scale=(1.2, .9, .28), mat=xform((0, 0, .02))), SNOW, (.72, .84, .96))
    for x, y, h, r, rx, ry in ((0, .1, 1.55, .25, -4, 4), (.42, .0, 1.05, .19, 0, 24), (-.40, -.02, 1.18, .20, 4, -20), (.18, -.34, .66, .14, 20, 10), (-.20, -.36, .52, .12, 24, -14), (.74, .1, .55, .12, 0, 42)):
        p.add(make_crystal(height=h, radius=r, sides=6, mat=xform((x, y, .0), (rx, ry, 0))), (.74, .94, 1.0), (.30, .60, .90))
    return p.root("IceCrystals", 1.3)


def build_sled():
    p = Paint()
    for s in (-1, 1):
        p.add(box((1.45, .07, .08), (0, s * .30, .07)), DARKWOOD)
        p.add(box((.34, .07, .08), (.80, s * .30, .20), (0, -48, 0)), DARKWOOD)
        for x in (-.42, .32): p.add(box((.07, .07, .22), (x, s * .30, .18), bevel=0), DARKWOOD)
    p.add(box((1.24, .74, .07), (-.06, 0, .30)), RED)
    for i, (y, z) in enumerate(((-.21, .45), (.02, .45), (.25, .45), (-.09, .65), (.14, .65))):
        p.add(make_cylinder(.12, .12, 1.02, segments=7, mat=xform((-.08, y, z), (0, 90, 0))), WOOD if i % 2 else (.60, .40, .24))
    for x in (-.40, .26): p.add(box((.06, .66, .05), (x, .02, .79)), (.94, .86, .66))
    p.add(make_sphere(.36, u_segments=8, v_segments=4, scale=(1.3, .62, .26), mat=xform((-.08, .02, .77))), SNOW, (.80, .90, 1.0))
    p.add(make_sphere(.55, u_segments=8, v_segments=3, scale=(1.3, 1, .20), mat=xform((-.75, .28, .0))), SNOW, (.72, .84, .96))
    return p.root("Sled", .8)


def build_obsidian():
    p = Paint()
    for x, y, h, r, rx, ry in ((0, .1, 1.60, .27, -4, 5), (.46, .0, 1.02, .21, 0, 24), (-.44, 0, 1.22, .22, 4, -18), (.14, -.38, .60, .16, 22, 8), (-.30, -.36, .44, .13, 26, -14)):
        p.add(make_crystal(height=h, radius=r, sides=5, mat=xform((x, y, 0), (rx, ry, 0))), OBS2, (.62, .20, .14))
    for x, y, s in ((.36, -.46, .16), (-.62, -.30, .13), (.72, .16, .12)):
        p.add(make_icosphere(s, subdivisions=1, scale=(1.3, 1, .6), mat=xform((x, y, .04))), LAVA, HOT)
    p.add(make_sphere(.80, u_segments=9, v_segments=3, scale=(1.15, .85, .10), mat=xform((0, 0, 0))), (.30, .22, .25))
    return p.root("Obsidian", 1.4)


def build_forge():
    """Ember land: a stone furnace with a glowing mouth, an anvil and a hammer."""
    p = Paint()
    p.add(box((1.02, .84, .70), (-.12, .16, .35), bevel=.08, taper_top=(.86, .86)), (.56, .46, .46), (.36, .28, .30))
    p.add(box((.50, .46, .80), (-.12, .24, 1.02), bevel=.06, taper_top=(.74, .74)), (.48, .38, .40))
    p.add(box((.52, .52, .12), (-.12, .24, 1.44), bevel=.03), IRON)
    p.add(make_flame_tongue(height=.42, width=.17, curve_x=.03, curve_y=0, segments=5, mat=xform((-.12, .24, 1.46))), LAVA, HOT)
    p.add(box((.48, .10, .38), (-.12, -.25, .28), bevel=.03), HOT, LAVA)
    p.add(box((.64, .12, .10), (-.12, -.27, .52), bevel=.03), IRON)
    p.add(box((.34, .28, .24), (.72, -.34, .12), bevel=.04), DARKWOOD)
    p.add(box((.24, .16, .12), (.72, -.34, .30), bevel=.02), OBS2)
    p.add(box((.58, .24, .13), (.72, -.34, .42), bevel=.035, taper_bottom=(.72, .9)), IRON)
    p.add(make_cylinder(.028, .028, .44, segments=5, mat=xform((.70, -.38, .53), (0, 82, 24))), WOOD)
    p.add(box((.13, .22, .13), (.52, -.47, .55), (0, 0, 24), bevel=.02), IRON)
    return p.root("Forge", 1.2)


def _tree(name, trunk, crowns, top, low, height):
    p = Paint(); p.add(make_cylinder(.13, .09, .62, segments=7, mat=xform((0, 0, .30))), trunk)
    for x, y, z, r in crowns: p.add(make_icosphere(r, subdivisions=1, scale=(1, 1, .92), mat=xform((x, y, z), (0, 0, x * 90 + z * 40))), top, low)
    return p.root(name, height)


def build_tree_round():
    """A leafy tree beside the pines. The land colours it."""
    return _tree("TreeRound", (.42, .29, .19), ((0, 0, 1.05, .56), (.36, -.10, .84, .36), (-.34, -.06, .90, .38), (.06, .12, 1.46, .38)), (.50, .66, .26), (.22, .42, .17), 1.7)


def build_tree_dead():
    """Bare branches for the ember land."""
    p = Paint(); c, low = (.36, .27, .27), (.22, .16, .18)
    def branch(at, rot, h, r): p.add(make_cylinder(r, r * .45, h, segments=5, mat=xform(at, rot)), c, low)
    branch((0, 0, .55), (0, 4, 0), 1.10, .13)
    for at, rot, h, r in (((.24, 0, 1.12), (0, 42, 0), .66, .07), ((-.22, .02, 1.22), (0, -38, 0), .62, .065), ((.05, -.02, 1.40), (6, 6, 0), .60, .06), ((-.28, 0, .78), (0, -62, 0), .42, .05), ((.52, 0, 1.52), (0, 10, 0), .34, .035), ((-.46, .02, 1.60), (0, -8, 0), .32, .035)):
        branch(at, rot, h, r)
    for x, z in ((.55, 1.70), (-.47, 1.77), (.09, 1.72), (-.46, .88)): p.add(make_icosphere(.055, subdivisions=1, mat=xform((x, 0, z))), LAVA, LAVA)
    return p.root("TreeDead", 1.5)


LAND_BUILDERS = {n: ("IMS_Env_" + n, f) for n, f in (("Bridge_Stone", build_bridge_stone), ("Bridge_Ice", build_bridge_ice), ("Bridge_Iron", build_bridge_iron),
    ("Haystack", build_haystack), ("Windmill", build_windmill), ("IceCrystals", build_ice_crystals), ("Sled", build_sled), ("Obsidian", build_obsidian),
    ("Forge", build_forge), ("TreeRound", build_tree_round), ("TreeDead", build_tree_dead))}
