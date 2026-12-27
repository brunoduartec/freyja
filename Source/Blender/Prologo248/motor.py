"""Motor de popa do bote dos três (248).
Na raiz do repositório: Blender -b --factory-startup -P Source/Blender/Prologo248/motor.py
Parte do INT-070 (inventário 199) e usa a mesma textura. No Unity: origem no gancho, que assenta no espelho de popa,
+Z para a proa. 'Motor' é o corpo, 'Cana' gira na dobradiça e 'Avaria' é o rombo do tiro com a fuligem.
"""
import math
import random
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parents[3]
MODELS = ROOT / "Freyja/Assets/_Project/Art/PropsInventario199/Models"
DEST = ROOT / "Freyja/Assets/_Project/Resources/Hotel248/MotorDePopa.fbx"
SCALE = 1.14
HOOK = Vector((-.024, 0, .545))  # vão do grampo, no eixo do FBX de origem (proa em -X)
HINGE = Vector((-.086, 0, .716))
rng = random.Random(248)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(MODELS / "INT-070_motor_de_popa.fbx"))
source = next(o for o in bpy.data.objects if o.type == "MESH")
bm = bmesh.new()
bm.from_mesh(source.data)
uv = bm.loops.layers.uv.active
image = bpy.data.images.load(str(MODELS / "Lote-06_BaseColor.png"))
width, height = image.size
pixels = np.array(image.pixels[:]).reshape(height, width, 4)[..., :3]
used = [loop[uv].uv.copy() for face in bm.faces for loop in face.loops]
tones = np.array([pixels[int(p.y % 1 * (height - 1)), int(p.x % 1 * (width - 1))] for p in used])


def texel(target):
    return used[int(np.abs(tones - np.array(target)).sum(1).argmin())]


soot, burnt, steel = texel((.0, .0, .0)), texel((.10, .06, .05)), texel((.55, .47, .38))
bmesh.ops.bisect_plane(bm, geom=[*bm.verts, *bm.edges, *bm.faces], plane_co=(-.09, 0, 0), plane_no=(1, 0, 0))
tiller = [f for f in bm.faces if f.calc_center_median().x < -.09 and f.calc_center_median().z > .665]


def export(name, faces, pivot):
    """Copia as faces para um objeto com a origem em `pivot` e os eixos do Unity."""
    part = bmesh.new()
    layer = part.loops.layers.uv.new("UVMap")
    verts = {}
    for face in faces:
        corners = []
        for v in face.verts:
            if v not in verts:
                p = (v.co - pivot) * SCALE
                verts[v] = part.verts.new((-p.y, p.x, p.z))
            corners.append(verts[v])
        new = part.faces.new(corners)
        new.smooth = face.smooth
        for a, b in zip(new.loops, face.loops):
            a[layer].uv = b[uv].uv
    mesh = bpy.data.meshes.new(name)
    part.to_mesh(mesh)
    part.free()
    mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    p = (pivot - HOOK) * SCALE
    obj.location = (-p.y, p.x, p.z)
    bpy.context.scene.collection.objects.link(obj)
    return obj


material = bpy.data.materials.new("Lote-06_BaseColor")
shell = BVHTree.FromBMesh(bm)


def on_cowl(y, z, lift):
    """Ponto na traseira da capota, de onde vem o tiro."""
    hit, normal, _, _ = shell.ray_cast(Vector((2, y, z)), Vector((-1, 0, 0)))
    return hit + normal * lift


marks = bmesh.new()
marks_uv = marks.loops.layers.uv.new("UVMap")


def patch(points, tone, lift):
    ring = [marks.verts.new(on_cowl(y, z, lift)) for y, z in points]
    middle = marks.verts.new(on_cowl(sum(p[0] for p in points) / len(points), sum(p[1] for p in points) / len(points), lift))
    for i, a in enumerate(ring):
        face = marks.faces.new((middle, a, ring[(i + 1) % len(ring)]))
        face.normal_update()
        if face.normal.x < 0:
            face.normal_flip()
        for loop in face.loops:
            loop[marks_uv].uv = tone


def star(y, z, inner, outer, points, stretch=1):
    return [(y + math.cos(a) * r, z + math.sin(a) * r * (stretch if math.sin(a) > 0 else 1)) for i in range(points * 2)
            for a, r in [(i * math.pi / points + rng.uniform(-.1, .1), (outer if i % 2 else inner) * rng.uniform(.86, 1.14))]]


# A fuligem sobe do furo pela capota, o metal rasgado fica em volta do vão.
hole = (.012, .842)
patch(star(*hole, .062, .088, 9, 1.5), burnt, .004)
patch(star(*hole, .040, .064, 8, 1.25), steel, .007)
patch(star(*hole, .030, .042, 7), soot, .010)
for dy, dz, s in ((-.052, -.057, .6), (.058, -.04, .45)):
    patch(star(hole[0] + dy, hole[1] + dz, .015 * s * 2, .024 * s * 2, 6), soot, .006)
# Lascas de chapa viradas para fora.
for i in range(6):
    a = i * math.tau / 6 + .4
    base = on_cowl(hole[0] + .038 * math.cos(a), hole[1] + .038 * math.sin(a), .004)
    side = Vector((0, -math.sin(a), math.cos(a))) * .013
    tip = base + Vector((.034 + rng.uniform(0, .02), .021 * math.cos(a), .021 * math.sin(a)))
    face = marks.faces.new([marks.verts.new(p) for p in (base - side, base + side, tip)])
    back = marks.faces.new([marks.verts.new(p) for p in (tip, base + side, base - side)])
    for loop in [*face.loops, *back.loops]:
        loop[marks_uv].uv = steel

gone = set(tiller)
export("Motor", [f for f in bm.faces if f not in gone], HOOK)
export("Cana", tiller, HINGE)
uv = marks_uv
export("Avaria", list(marks.faces), HOOK)
bpy.data.objects.remove(source)
bpy.ops.export_scene.fbx(filepath=str(DEST), object_types={"MESH"}, bake_anim=False, axis_forward="-Z", axis_up="Y",
                         bake_space_transform=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                         path_mode="STRIP")
for o in bpy.context.scene.objects:
    print("OK", o.name, len(o.data.polygons), [round(v, 3) for v in o.location],
          [[round(f(v.co[i] for v in o.data.vertices), 3) for i in range(3)] for f in (min, max)])
