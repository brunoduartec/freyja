"""Fruta que o lagarto come e o cesto de onde Nilo a pega (spec 245, etapa 2). A mesma fruta do rastro da 232, inteira.
Uso: blender -b --factory-startup --python Source/Blender/Fruta245/build.py"""
import bpy, bmesh, json, math, os
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.abspath(os.path.join(HERE, "../../../Freyja/Assets/_Project/Art/Props/Fruta245"))
bpy.ops.wm.read_factory_settings(use_empty=True)

# Paleta de 6 px: casca (a do rastro), casca clara, cabinho, folha, palha, palha escura.
COLORS = [(.74, .20, .15), (.84, .36, .20), (.25, .20, .12), (.25, .38, .16), (.66, .49, .27), (.44, .30, .16)]
SKIN, BLUSH, STEM, LEAF, STRAW, DARK = range(6)
image = bpy.data.images.new("Fruta_Paleta", len(COLORS), 1)
image.pixels = [c for p in COLORS for c in (*p, 1)]
image.filepath_raw, image.file_format = os.path.join(ART, "Fruta_Paleta.png"), "PNG"
image.save()
mat = bpy.data.materials.new("Fruta245")
mat.use_nodes = True
node = mat.node_tree.nodes.new("ShaderNodeTexImage")
node.image, node.interpolation = image, "Closest"
mat.node_tree.links.new(node.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])


def start():
    bm = bmesh.new()
    return bm, bm.loops.layers.uv.new("UVMap")

def paint(uv, faces, color):
    for face in faces:
        for loop in face.loops: loop[uv].uv = ((color + .5) / len(COLORS), .5)

def fruit(bm, uv, place, r=.06):
    ball = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r)["verts"]
    faces = {f for v in ball for f in v.link_faces}
    paint(uv, faces, SKIN)
    # Um lado mais claro, o que pegou sol.
    paint(uv, [f for f in faces if f.calc_center_median().dot(Vector((.6, -.5, .62))) > r * .72], BLUSH)
    for v in ball:  # covinha do cabinho
        if v.co.z > r * .9: v.co.z -= r * .28
    stem = bmesh.ops.create_cone(bm, cap_ends=True, segments=5, radius1=.0045, radius2=.003, depth=.03,
        matrix=Matrix.Translation((0, 0, r * .92)))["verts"]
    paint(uv, {f for v in stem for f in v.link_faces}, STEM)
    leaf = [bm.verts.new(p) for p in ((0, 0, r * .95), (.022, -.012, r * 1.12), (.05, 0, r * 1.05), (.022, .012, r * 1.12))]
    sides = [bm.faces.new(leaf), bm.faces.new([bm.verts.new(v.co) for v in reversed(leaf)])]
    paint(uv, sides, LEAF)
    bmesh.ops.transform(bm, verts=ball + stem + [v for f in sides for v in f.verts], matrix=place)

def ring(bm, r, z, n=12):
    return [bm.verts.new((r * math.cos(i * math.tau / n), r * math.sin(i * math.tau / n), z)) for i in range(n)]

def band(bm, uv, low, high, colors):
    n = len(low)
    for i in range(n):
        face = bm.faces.new((low[i], low[(i + 1) % n], high[(i + 1) % n], high[i]))
        paint(uv, [face], colors[i % len(colors)])

def basket(bm, uv):
    # Trama: cada volta alterna palha clara e escura, deslocada em relação à de baixo.
    rims = [(.15, 0), (.175, .05), (.195, .10), (.21, .15)]
    base = ring(bm, *rims[0])
    paint(uv, [bm.faces.new(list(reversed(base)))], DARK)
    low = base
    for i, (r, z) in enumerate(rims[1:]):
        high = ring(bm, r, z)
        band(bm, uv, low, high, (STRAW, DARK) if i % 2 else (DARK, STRAW))
        low = high
    outer, top, inner = ring(bm, .225, .15), ring(bm, .22, .175), ring(bm, .19, .17)
    band(bm, uv, low, outer, (STRAW,)); band(bm, uv, outer, top, (STRAW,)); band(bm, uv, top, inner, (STRAW,))
    floor = ring(bm, .17, .085)
    band(bm, uv, inner, floor, (DARK,))
    paint(uv, [bm.faces.new(floor)], DARK)

def export(bm, name):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    mesh.materials.append(mat)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True); bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=os.path.join(ART, name + ".fbx"), use_selection=True, object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
    print(name, json.dumps({"faces": len(mesh.polygons), "dim": [round(v, 3) for v in obj.dimensions]}))
    return obj

bm, uv = start()
fruit(bm, uv, Matrix.Identity(4))
export(bm, "Fruta")

bm, uv = start()
basket(bm, uv)
spots = [(0, 0, .15)] + [(.115 * math.cos(a), .115 * math.sin(a), .145) for a in (k * math.tau / 5 + .3 for k in range(5))]
spots += [(.05, .045, .235), (-.055, -.02, .232)]
for i, spot in enumerate(spots):
    turn = Matrix.Rotation(i * 2.1, 4, "Z") @ Matrix.Rotation(.25 + .12 * (i % 3), 4, "X")
    fruit(bm, uv, Matrix.Translation(spot) @ turn)
export(bm, "Cesto_Frutas").location.x = .5

image.pack()
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Fruta245.blend"))
