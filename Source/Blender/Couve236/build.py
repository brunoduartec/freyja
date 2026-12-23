"""Pé de couve onde o lagarto se esconde (spec 236): folhas largas, low poly, face dupla.
Uso: blender -b --factory-startup --python Source/Blender/Couve236/build.py"""
import bpy, bmesh, json, math, os, random
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.abspath(os.path.join(HERE, "../../../Freyja/Assets/_Project/Art/Props/Couve236"))
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(236)

# Paleta de 4 px: folha, folha clara, nervura, terra.
COLORS = [(.20, .40, .22), (.30, .52, .27), (.62, .74, .48), (.33, .22, .14)]
LEAF, LIGHT, VEIN, SOIL = range(4)
image = bpy.data.images.new("Couve_Paleta", 4, 1)
image.pixels = [c for p in COLORS for c in (*p, 1)]
image.filepath_raw, image.file_format = os.path.join(ART, "Couve_Paleta.png"), "PNG"
image.save()
mat = bpy.data.materials.new("Couve_Horta")
mat.use_nodes = True
node = mat.node_tree.nodes.new("ShaderNodeTexImage")
node.image, node.interpolation = image, "Closest"
mat.node_tree.links.new(node.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])

bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")
def face(points, color):
    # As duas faces existem na malha: o material padrão do Unity não mostra o verso.
    for order in (points, points[::-1]):
        f = bm.faces.new([bm.verts.new(p) for p in order])
        for loop in f.loops: loop[uv].uv = ((color + .5) / 4, .5)

def leaf(yaw, length, width, lift, color):
    turn = Matrix.Rotation(yaw, 3, "Z")
    # Nervura em arco: sobe e tomba na ponta.
    def spine(t): return Vector((length * (.12 + .88 * t) * math.cos(lift * (1 - .75 * t)), 0, length * 1.75 * math.sin(lift) * (t - .42 * t * t)))
    rows = [0, .22, .45, .7, .9, 1]
    wide = [.05, .32, .5, .46, .26, .03]
    left, right, mid = [], [], []
    for i, (t, w) in enumerate(zip(rows, wide)):
        c = spine(t)
        ripple = .02 * (1 if i % 2 else -1)
        left.append(turn @ (c + Vector((0, w * width, .06 * w + ripple))))
        right.append(turn @ (c + Vector((0, -w * width, .06 * w - ripple))))
        mid.append(turn @ c)
    for i in range(len(rows) - 1):
        face([mid[i], mid[i + 1], left[i + 1], left[i]], color)
        face([right[i], right[i + 1], mid[i + 1], mid[i]], color)
        n = turn @ Vector((0, .011, 0)); up = Vector((0, 0, .006))
        face([mid[i] - n + up, mid[i + 1] - n * .5 + up, mid[i + 1] + n * .5 + up, mid[i] + n + up], VEIN)

for ring, (count, length, width, lift) in enumerate([(7, .42, .30, .75), (5, .38, .26, 1.1), (3, .28, .18, 1.35)]):
    for i in range(count):
        leaf(math.tau * i / count + ring * .5 + random.uniform(-.12, .12), length * random.uniform(.92, 1.08),
             width * random.uniform(.92, 1.08), lift, LEAF if (i + ring) % 3 else LIGHT)
rim = [Vector((.17 * math.cos(a * math.tau / 9), .17 * math.sin(a * math.tau / 9), .004)) for a in range(9)]
for i in range(9): face([rim[i], rim[(i + 1) % 9], Vector((0, 0, .05))], SOIL)

mesh = bpy.data.meshes.new("Couve_Horta"); bm.to_mesh(mesh)
obj = bpy.data.objects.new("Couve_Horta", mesh); bpy.context.collection.objects.link(obj)
mesh.materials.append(mat)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Couve236.blend"), compress=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(ART, "Couve_Horta.fbx"), object_types={"MESH"}, apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True)
print(json.dumps({"tris": sum(len(p.vertices) - 2 for p in mesh.polygons), "dim": [round(d, 2) for d in obj.dimensions]}))
