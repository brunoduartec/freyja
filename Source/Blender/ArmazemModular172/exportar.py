"""Exporta somente as peças do armazém que o Unity ainda não tem (spec 172).

Uso, na raiz do repositório:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/ArmazemModular172/exportar.py
"""
import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = os.getcwd()
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/ArmazemModular172")
SOURCE = os.path.join(ROOT, "Source/Blender/ArmazemModular172/PecasArmazem.blend")
HALF, APEX = 4.5, 2.18  # empena da fachada de 9 m, mesma inclinação da água (0,49)

scene = bpy.data.scenes.new("Armazém 172 · peças novas")
bpy.context.window.scene = scene


def material(name):
    return bpy.data.materials[name]


def link(obj):
    scene.collection.objects.link(obj)
    return obj


def library_meshes(collection, keep=lambda name: True, matrix=Matrix()):
    """Cópias em malha das peças de uma coleção da biblioteca."""
    temp = link(bpy.data.objects.new("instancia", None))
    temp.instance_type = "COLLECTION"
    temp.instance_collection = bpy.data.collections[collection]
    bpy.context.view_layer.update()
    found = []
    for item in bpy.context.evaluated_depsgraph_get().object_instances:
        obj = item.object
        if item.is_instance and obj.type in {"MESH", "CURVE", "FONT"} and keep(obj.name):
            found.append((bpy.data.meshes.new_from_object(obj), item.matrix_world.copy()))
    bpy.data.objects.remove(temp)
    result = []
    for mesh, world in found:
        mesh.transform(matrix @ world)
        result.append(link(bpy.data.objects.new("parte", mesh)))
    return result


def solid(name, bm, finish):
    mesh = bpy.data.meshes.new(name)
    bm.normal_update()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(material(finish))
    uv = mesh.uv_layers.new(name="UVMap")
    for polygon in mesh.polygons:
        axis = max(range(3), key=lambda i: abs(polygon.normal[i]))
        u, v = [i for i in range(3) if i != axis]
        for loop in polygon.loop_indices:
            co = mesh.vertices[mesh.loops[loop].vertex_index].co
            uv.data[loop].uv = (co[u], co[v])
    return link(bpy.data.objects.new(name, mesh))


def prism(name, outline, y0, y1, finish):
    """Polígono no plano XZ extrudado em Y."""
    bm = bmesh.new()
    front = [bm.verts.new((x, y0, z)) for x, z in outline]
    back = [bm.verts.new((x, y1, z)) for x, z in outline]
    bm.faces.new(front)
    bm.faces.new(list(reversed(back)))
    for i in range(len(outline)):
        j = (i + 1) % len(outline)
        bm.faces.new((front[i], back[i], back[j], front[j]))
    return solid(name, bm, finish)


def box(name, center, size, finish, rotation=Matrix()):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(center) @ rotation @ Matrix.Diagonal((*size, 1.0)),
                        verts=bm.verts)
    return solid(name, bm, finish)


def cylinder(name, center, radius, length, finish, rotation=Matrix(), sides=10):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=sides, radius1=radius, radius2=radius, depth=length)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(center) @ rotation, verts=bm.verts)
    return solid(name, bm, finish)


def gable():
    """Respiro treliçado da biblioteca em uma parede triangular de 9 m."""
    parts = library_meshes("Empena frontal treliçada 540", keep=lambda n: not n.startswith("Reboco"))
    points = [obj.matrix_world @ Vector(c) for obj in parts for c in obj.bound_box]
    low, high = min(p.z for p in points), max(p.z for p in points)
    lift = 0.75 - low
    for obj in parts:
        obj.data.transform(Matrix.Translation((0, 0, lift)))
    z0, z1, w = low + lift + 0.04, high + lift - 0.04, 0.24

    def top(x):
        return APEX * (1 - abs(x) / HALF)

    wall = "Reboco creme uniforme"
    parts += [
        prism("reboco_e", [(-HALF, 0), (-w, 0), (-w, top(w))], 0, 0.2, wall),
        prism("reboco_d", [(w, 0), (HALF, 0), (w, top(w))], 0, 0.2, wall),
        prism("reboco_sob", [(-w, 0), (w, 0), (w, z0), (-w, z0)], 0, 0.2, wall),
        prism("reboco_sobre", [(-w, z1), (w, z1), (w, top(w)), (0, APEX), (-w, top(w))], 0, 0.2, wall),
    ]
    angle = math.atan2(APEX, HALF)
    length = math.hypot(APEX, HALF)
    for side in (-1, 1):
        parts.append(box("arremate", (side * HALF / 2, -0.03, APEX / 2), (length, 0.06, 0.09),
                         "Madeira escura", Matrix.Rotation(side * angle, 4, "Y")))
    return parts


def motor():
    """Motor de popa desmontado, apoiado deitado no cavalete. Origem no apoio."""
    iron, green = "Ferro escuro", "Interiores 152 | cerâmica verde"
    along_x = Matrix.Rotation(math.pi / 2, 4, "Y")
    parts = [
        box("capo", (-0.27, 0, 0.17), (0.36, 0.30, 0.30), green),
        box("faixa", (-0.27, 0, 0.10), (0.38, 0.32, 0.05), iron),
        cylinder("volante", (-0.27, 0, 0.35), 0.09, 0.06, iron),
        cylinder("eixo", (0.14, 0, 0.09), 0.045, 0.50, iron, along_x),
        box("rabeta", (0.43, 0, 0.09), (0.16, 0.07, 0.18), iron),
        cylinder("cubo", (0.54, 0, 0.09), 0.04, 0.08, "Madeira escura", along_x),
    ]
    for turn in range(3):
        spin = Matrix.Rotation(turn * math.tau / 3, 4, "X")
        parts.append(box("pa", Vector((0.56, 0, 0.09)) + spin @ Vector((0, 0, 0.08)),
                         (0.025, 0.09, 0.14), iron, spin))
    return parts


def export(slug, parts):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts:
        mesh = obj.data
        if not mesh.uv_layers:
            mesh.uv_layers.new(name="UVMap")
        while len(mesh.uv_layers) > 1:
            mesh.uv_layers.remove(mesh.uv_layers[-1])
        mesh.uv_layers[0].name = "UVMap"
        obj.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1:
        bpy.ops.object.join()
    result = bpy.context.view_layer.objects.active
    result.name = result.data.name = "a172_" + slug
    bpy.ops.object.select_all(action="DESELECT")
    result.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, slug + ".fbx"), use_selection=True, object_types={"MESH"},
        bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE",
        add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
    return result


os.makedirs(OUT, exist_ok=True)
done = [export(slug, library_meshes(name)) for slug, name in (
    ("parede_lisa_090", "Parede lisa 090"),
    ("painel_vao_carga_360", "Painel com vão de carga 360"),
    ("guarnicao_carga_228", "Guarnição de carga 228"),
    ("portao_carga_e", "Portão verde de carga E"),
    ("portao_carga_d", "Portão verde de carga D"),
    ("cavalete_oficina_105", "Interior | cavalete de oficina 105"),
)]
done.append(export("empena_900", gable()))
done.append(export("motor_de_popa", motor()))
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [m.name for m in obj.data.materials])
