"""Folha arrancada do caderno do cais (spec 231): papel ondulado, com linhas escritas e três riscadas.
Uso: blender -b --factory-startup --python Source/Blender/Folha231/build.py"""
import bpy, json, math, os, random

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.abspath(os.path.join(HERE, "../../../Freyja/Assets/_Project/Art/Props/Folha231"))
random.seed(231)
bpy.ops.wm.read_factory_settings(use_empty=True)

# 48 x 64 px: papel cru, pauta clara, nomes a tinta e três riscos fortes.
W, H = 48, 64
PAPER, RULE, INK, STRIKE = (.90, .83, .66), (.70, .72, .66), (.20, .24, .30), (.42, .10, .08)
grid = [[PAPER] * W for _ in range(H)]
for x in range(8, 34): grid[7][x] = grid[8][x] = INK if x % 6 else PAPER
for i in range(7):
    y = 16 + i * 6
    for x in range(4, 44): grid[y + 2][x] = RULE
    length = random.randint(20, 32)
    for x in range(7, 7 + length):
        if random.random() < .78: grid[y][x] = INK
        if random.random() < .45: grid[y - 1][x] = INK
    if i in (1, 3, 5):
        for x in range(5, 10 + length): grid[y][x] = grid[y - 1][x] = STRIKE
image = bpy.data.images.new("Folha_Caderno", W, H)
image.pixels = [c for row in reversed(grid) for p in row for c in (*p, 1)]
image.filepath_raw, image.file_format = os.path.join(ART, "Folha_Caderno.png"), "PNG"
image.save()

mat = bpy.data.materials.new("Folha_Caderno")
mat.use_nodes = True
shader = mat.node_tree.nodes["Principled BSDF"]
shader.inputs["Roughness"].default_value = 1
node = mat.node_tree.nodes.new("ShaderNodeTexImage")
node.image, node.interpolation = image, "Closest"
mat.node_tree.links.new(node.outputs["Color"], shader.inputs["Base Color"])

# Origem embaixo, no centro. Topo da página em -Y, que vira +Z no Unity; a borda esquerda, a da lombada, sai rasgada.
SX, SY, cols, rows = .27, .36, 6, 8
verts, uvs, faces = [], [], []
for r in range(rows + 1):
    for c in range(cols + 1):
        u, v = c / cols, r / rows
        x = (u - .5) * SX + (random.uniform(0, .022) if c == 0 else 0)
        z = .006 + .030 * max(0, u - .55) ** 1.5 * (1 + v) + .010 * (1 + math.sin(v * 5 + u * 2)) * .5
        verts.append((-x, (.5 - v) * SY, z)); uvs.append((u, v))
n = cols + 1
for r in range(rows):
    for c in range(cols):
        i = r * n + c
        faces.append((i, i + 1, i + 1 + n, i + n))
top = len(verts)
verts += verts[:]; uvs += uvs[:]
faces += [tuple(top + i for i in reversed(f)) for f in faces[:]]
mesh = bpy.data.meshes.new("Folha_Caderno")
mesh.from_pydata(verts, [], faces)
layer = mesh.uv_layers.new(name="UVMap")
for loop in mesh.loops: layer.data[loop.index].uv = uvs[loop.vertex_index]
mesh.materials.append(mat)
obj = bpy.data.objects.new("Folha_Caderno", mesh)
bpy.context.collection.objects.link(obj)
obj.select_set(True); bpy.context.view_layer.objects.active = obj
bpy.ops.export_scene.fbx(filepath=os.path.join(ART, "Folha_Caderno.fbx"), use_selection=True, object_types={"MESH"},
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
image.pack()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Folha231.blend"))
print("FOLHA", json.dumps({"faces": len(mesh.polygons), "dim": [round(v, 3) for v in obj.dimensions]}))
