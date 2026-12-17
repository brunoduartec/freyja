"""Bote dos visitantes depois da tempestade (spec 222): um remo partido e uma tábua rachada na proa.
Na raiz do repositório: Blender -b --factory-startup -P Source/Blender/Barcos/danificar_bote.py
Parte do FBX da 048 e usa a mesma textura e o mesmo material.
"""
import math
import random
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parents[3]
BOATS = ROOT / "Freyja/Assets/_Project/Art/Environment/Boats/Barcos048"
SIDE = -1  # costado da rachadura: 1 = boreste (+Y), -1 = bombordo (-Y), o lado que a chegada mostra
random.seed(222)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(BOATS / "bote-dos-visitantes.fbx"))
boat = next(o for o in bpy.data.objects if o.type == "MESH")
bm = bmesh.new()
bm.from_mesh(boat.data)
uv = bm.loops.layers.uv.active
hull = BVHTree.FromBMesh(bm)

# Cores tiradas da própria textura: o pixel usado mais escuro e o mais próximo de madeira crua.
image = bpy.data.images.load(str(BOATS / "bote-dos-visitantes.png"))
width, height = image.size
pixels = np.array(image.pixels[:]).reshape(height, width, 4)[..., :3]
used = [loop[uv].uv.copy() for face in bm.faces for loop in face.loops]
colors = np.array([pixels[int(p.y % 1 * (height - 1)), int(p.x % 1 * (width - 1))] for p in used])
dark = used[int(colors.sum(1).argmin())]
raw = used[int(np.abs(colors - np.array([.80, .62, .40])).sum(1).argmin())]


def paint(face, texel):
    face.smooth = False
    for loop in face.loops:
        loop[uv].uv = texel


def splinter(base, tip, thickness, texel):
    axis = (tip - base).normalized()
    side = axis.cross(Vector((.3, .2, 1))).normalized()
    up = axis.cross(side)
    ring = [bm.verts.new(base + (side * math.cos(a) + up * math.sin(a)) * thickness) for a in (0, 2.1, 4.2)]
    top = bm.verts.new(tip)
    for i in range(3):
        paint(bm.faces.new((ring[i], ring[(i + 1) % 3], top)), texel)
    paint(bm.faces.new(ring[::-1]), texel)


# Remo do lado +Y: sai um pedaço do cabo entre os bancos e a metade da pá fica torta.
def in_oar(face):
    c = face.calc_center_median()
    return .015 < c.y < .16 and .25 < c.z < .436


START, END = .06, .15
for x in (START, END):
    oar = [f for f in bm.faces if in_oar(f)]
    parts = list({e for f in oar for e in f.edges} | {v for f in oar for v in f.verts}) + oar
    bmesh.ops.bisect_plane(bm, geom=parts, plane_co=(x, 0, 0), plane_no=(1, 0, 0))
shaft = [f for f in bm.faces if in_oar(f) and f.calc_center_median().z > .335]
bmesh.ops.delete(bm, geom=[f for f in shaft if START < f.calc_center_median().x < END], context="FACES")
blade = [f for f in bm.faces if in_oar(f) and END <= f.calc_center_median().x < 1.18
         and f.calc_center_median().z > .34]
bmesh.ops.split(bm, geom=blade)
blade = [f for f in bm.faces if in_oar(f) and END <= f.calc_center_median().x < 1.18
         and f.calc_center_median().z > .34]
pivot = Vector((.48, .09, .39))
turn = Matrix.Translation(pivot) @ Matrix.Rotation(math.radians(15), 4, "Z") @ Matrix.Translation(-pivot)
bmesh.ops.transform(bm, matrix=turn, verts=list({v for f in blade for v in f.verts}))
for i in range(4):
    off = Vector((0, random.uniform(-.018, .018), random.uniform(-.018, .018)))
    splinter(Vector((START - .02, .09, .39)) + off, Vector((START + random.uniform(.05, .11), .09, .39)) + off, .012, raw)
    splinter(turn @ (Vector((END + .02, .09, .39)) + off), turn @ (Vector((END - random.uniform(.04, .09), .09, .39)) + off), .012, raw)


# Rachadura: faixa escura e irregular colada ao costado, com um ramo que sobe até a borda.
def on_hull(x, z, lift=.007):
    hit = hull.ray_cast(Vector((x, 3 * SIDE, z)), Vector((0, -SIDE, 0)))[0]
    return hit + Vector((0, lift * SIDE, 0))


def crack(line, vertical=False):
    """`line`: pontos (x, z, meia largura). A faixa se abre em z, ou em x quando é vertical."""
    strip([(x, z, w * 1.55 + .006) for x, z, w in line], vertical, raw, .005)  # tinta lascada em volta
    strip(line, vertical, dark, .010)


def strip(line, vertical, texel, lift):
    pairs = []
    for x, z, w in line:
        a, b = ((x - w, z), (x + w, z)) if vertical else ((x, z + w), (x, z - w))
        pairs.append((bm.verts.new(on_hull(*a, lift)), bm.verts.new(on_hull(*b, lift))))
    for (a, b), (c, d) in zip(pairs, pairs[1:]):
        face = bm.faces.new((a, b, d, c))
        face.normal_update()
        if face.normal.y * SIDE < 0:
            face.normal_flip()
        paint(face, texel)


# A proa fica em -X.
steps = 11
crack([(-.80 - .78 * i / steps + random.uniform(-.015, .015), .475 + .035 * i / steps + random.uniform(-.011, .011),
        .002 + .034 * math.sin(math.pi * i / steps)) for i in range(steps + 1)])
crack([(-1.20, .49, .022), (-1.175, .52, .016), (-1.195, .55, .019), (-1.17, .575, .013)], vertical=True)
for x, z, dx, out in ((-1.02, .492, -.17, .05), (-1.34, .485, .15, .06)):
    root = on_hull(x, z)
    splinter(root, root + Vector((dx, out * SIDE, random.uniform(-.005, .02))), .014, raw)

bm.normal_update()
bm.to_mesh(boat.data)
boat.name = boat.data.name = "bote-dos-visitantes-danificado"
bpy.ops.object.select_all(action="DESELECT")
boat.select_set(True)
bpy.context.view_layer.objects.active = boat
bpy.ops.export_scene.fbx(filepath=str(BOATS / "bote-dos-visitantes-danificado.fbx"), use_selection=True,
                         object_types={"MESH"}, add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
print("OK faces", len(boat.data.polygons), "remo", len(blade))
