"""Bote dos visitantes na tempestade e depois dela (specs 222 e 248).
Na raiz do repositório: Blender -b --factory-startup -P Source/Blender/Barcos/danificar_bote.py
Parte do FBX da 048 e usa a mesma textura e o mesmo material. Grava dois cascos:
Resources/Hotel248/BoteUmRemo.fbx, com só o remo de boreste a bordo (o outro está nas mãos de Nilo), e
bote-dos-visitantes-danificado.fbx, sem o remo que o mar levou, com o outro partido e uma tábua rachada na proa.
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


def color(face):
    middle = sum((loop[uv].uv for loop in face.loops), Vector((0, 0))) / len(face.loops)
    return pixels[int(middle.y % 1 * (height - 1)), int(middle.x % 1 * (width - 1))]


def carve_oar(shell):
    """O remo que Nilo segura é o mesmo do casco: a metade de cima, fechada por um espelho dela.
    No Unity, a origem fica no cabo, 85 cm à frente do punho, e +Z aponta para a pá."""
    part = bmesh.new()
    layer = part.loops.layers.uv.new("UVMap")
    axis, middle = Vector((.3, -.0965, 0)), {}
    for x in np.arange(-1.3, 1.3, .1):
        tops = [v.co.z for f in shell for v in f.verts if x - .1 < v.co.x < x + .2 and color(f)[0] > 1.3 * color(f)[2]]
        middle[round(float(x), 1)] = max(tops, default=.42)
    for flip in (1, -1):
        verts = {}
        for face in shell:
            tone = color(face)
            c = face.calc_center_median()
            wide = max(abs(v.co.y - axis.y) for v in face.verts)
            if c.z < .345 or (wide > .042 if -.62 < c.x < .95 else tone[0] < 1.3 * tone[2] and wide > .06):
                continue
            corners = []
            for v in face.verts:
                if v not in verts:
                    top = middle[min(middle, key=lambda k: abs(k - v.co.x))]
                    thick = .034 if v.co.x > -.55 else .022
                    rise = max(0, min(thick, v.co.z - (top - thick)))
                    verts[v] = part.verts.new((-(v.co.y - axis.y), v.co.x - axis.x, rise * flip))
                corners.append(verts[v])
            if len(set(corners)) < 3:
                continue
            new = part.faces.new(corners if flip > 0 else corners[::-1])
            new.smooth = False
            for a, b in zip(new.loops, face.loops if flip > 0 else list(face.loops)[::-1]):
                a[layer].uv = b[uv].uv
    # Sob os bancos a malha do casco não tem remo: fechar o cabo ali.
    woods = [loop[uv].uv.copy() for f in shell if .1 < f.calc_center_median().x < .25 and color(f)[0] > 1.5 * color(f)[2]
             for loop in f.loops]
    for start, end in ((-.56, -.27), (.40, .68)):
        rings = [[part.verts.new((math.cos(i * math.pi / 3) * .031, x - axis.x, math.sin(i * math.pi / 3) * .031))
                  for i in range(6)] for x in (start, end)]
        for i in range(6):
            face = part.faces.new((rings[0][i], rings[1][i], rings[1][(i + 1) % 6], rings[0][(i + 1) % 6]))
            face.smooth = False
            for loop in face.loops:
                loop[layer].uv = woods[(i * 7) % len(woods)]
    bmesh.ops.remove_doubles(part, verts=part.verts, dist=.0008)
    bmesh.ops.dissolve_degenerate(part, edges=part.edges, dist=.0005)
    mesh = bpy.data.meshes.new("RemoDoBote")
    part.to_mesh(mesh)
    part.free()
    mesh.materials.append(boat.data.materials[0])
    oar = bpy.data.objects.new("RemoDoBote", mesh)
    bpy.context.scene.collection.objects.link(oar)
    bpy.ops.object.select_all(action="DESELECT")
    oar.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(ROOT / "Freyja/Assets/_Project/Resources/Hotel248/RemoDoBote.fbx"),
                             use_selection=True, object_types={"MESH"}, bake_anim=False, axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             path_mode="STRIP")
    print("OK remo", len(mesh.polygons), [[round(f(v.co[i] for v in mesh.vertices), 3) for i in range(3)] for f in (min, max)])
    bpy.data.objects.remove(oar)


def lose_oar(bm):
    """Tira o remo de bombordo, que é fundido ao casco, e cobre o vão com uma tábua corrida no assoalho."""
    def gone(face):
        c = face.calc_center_median()
        # A pá, à frente do banco da proa, fica um pouco acima do cabo.
        if not (-1.26 < c.x < 1.2 and -.19 < c.y < .003 and .22 < c.z < (.47 if c.x < -.54 else .436)):
            return False
        tone = color(face)
        return c.z > .305 or tone[0] > 1.35 * tone[2] + .05

    floor = sorted((f for f in bm.faces if f.normal.z > .9 and f.calc_center_median().z < .3
                    and .15 < abs(f.calc_center_median().y) < .4), key=lambda f: -f.calc_area())[:7]
    swatches = [[loop[uv].uv.copy() for loop in f.loops] for f in floor]
    lost = [f for f in bm.faces if gone(f)]
    carve_oar(lost)
    bmesh.ops.delete(bm, geom=lost, context="FACES")
    boards = random.Random(248)
    start, top = -1.2, .284
    while start < 1.12:
        end = min(start + boards.uniform(.3, .46), 1.15)
        lift = boards.uniform(-.004, .004)
        a, b, c = boards.choice(swatches)[:3]
        center, along, across = (a + b + c) / 3, (b - a) * .2, (c - a) * .2
        corners = [(start + .004, -.175), (end - .004, -.175), (end - .004, .012), (start + .004, .012)]
        face = bm.faces.new([bm.verts.new((x, y, top + lift)) for x, y in corners])
        face.smooth = False
        for loop, (s, t) in zip(face.loops, ((-1, -1), (1, -1), (1, 1), (-1, 1))):
            loop[uv].uv = center + along * s + across * t
        start = end


def save(path, name):
    bm.normal_update()
    bm.to_mesh(boat.data)
    boat.name = boat.data.name = name
    bpy.ops.object.select_all(action="DESELECT")
    boat.select_set(True)
    bpy.context.view_layer.objects.active = boat
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"MESH"},
                             add_leaf_bones=False, bake_anim=False, path_mode="STRIP")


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


lose_oar(bm)
save(ROOT / "Freyja/Assets/_Project/Resources/Hotel248/BoteUmRemo.fbx", "BoteUmRemo")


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

save(BOATS / "bote-dos-visitantes-danificado.fbx", "bote-dos-visitantes-danificado")
print("OK faces", len(boat.data.polygons), "remo", len(blade))
