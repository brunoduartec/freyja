"""Rastro do lagarto rosa na horta (spec 232): pegadas miúdas, risco da cauda e uma fruta mordida.
Uso: blender -b --factory-startup --python Source/Blender/Rastro232/build.py"""
import bpy, bmesh, json, math, os
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.abspath(os.path.join(HERE, "../../../Freyja/Assets/_Project/Art/Props/Rastro232"))
bpy.ops.wm.read_factory_settings(use_empty=True)

# Paleta de 4 px: marca rosada, casca, miolo, cabinho.
COLORS = [(.62, .20, .30), (.74, .20, .15), (.96, .80, .58), (.25, .38, .16)]
SOIL, SKIN, FLESH, STEM = range(4)
image = bpy.data.images.new("Rastro_Paleta", 4, 1)
image.pixels = [c for p in COLORS for c in (*p, 1)]
image.filepath_raw, image.file_format = os.path.join(ART, "Rastro_Paleta.png"), "PNG"
image.save()
mat = bpy.data.materials.new("Rastro_Horta")
mat.use_nodes = True
node = mat.node_tree.nodes.new("ShaderNodeTexImage")
node.image, node.interpolation = image, "Closest"
mat.node_tree.links.new(node.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])

bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")
def paint(faces, color):
    for face in faces:
        for loop in face.loops: loop[uv].uv = ((color + .5) / 4, .5)
def poly(points, color, z=.012):
    face = bm.faces.new([bm.verts.new((x, y, z)) for x, y in points])
    if face.calc_area() and (face.normal_update() or face.normal.z < 0): face.normal_flip()
    paint([face], color)

def path(t):  # caminho em S, 1,7 m
    return Vector((-.85 + 1.7 * t, .17 * math.sin(t * 5.2)))
def heading(t): return (path(t + .01) - path(t - .01)).normalized()

# Cauda: fita fina e interrompida.
steps = 26
for i in range(steps):
    if i % 7 == 6: continue
    a, b = path(i / steps), path((i + 1) / steps)
    na, nb = heading(i / steps), heading((i + 1) / steps)
    pa, pb = Vector((-na.y, na.x)) * .018, Vector((-nb.y, nb.x)) * .018
    poly([a - pa, b - pb, b + pb, a + pa], SOIL)
# Patas: palma e três dedos, alternadas dos dois lados.
for i in range(12):
    t = (i + .5) / 12
    d = heading(t); side = Vector((-d.y, d.x)) * (1 if i % 2 else -1)
    c = path(t) + side * .12
    poly([c + Vector((math.cos(k * math.tau / 6), math.sin(k * math.tau / 6))) * .036 for k in range(6)], SOIL)
    for toe in (-.6, 0, .6):
        r = Matrix.Rotation(toe, 2) @ d
        n = Vector((-r.y, r.x)) * .012
        poly([c + r * .04 - n, c + r * .088, c + r * .04 + n], SOIL)

# Fruta: esfera de poucas faces com duas mordidas.
r = .085
ball = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r)["verts"]
faces = {f for v in ball for f in v.link_faces}
paint(faces, SKIN)
bites = [Vector((r * .95, -.2 * r, r * .45)), Vector((r * .45, -.75 * r, r * .75))]
bitten = set()
for v in ball:
    for bite in bites:
        delta = v.co - bite
        if delta.length < r * .62:
            v.co = bite - (bite.normalized() * r * .5) + delta * .55
            bitten.add(v)
            break
paint([f for f in faces if sum(v in bitten for v in f.verts) >= 2], FLESH)
stem = bmesh.ops.create_cone(bm, cap_ends=True, segments=5, radius1=.006, radius2=.004, depth=.03,
    matrix=Matrix.Translation((-.01, .01, r + .008)))["verts"]
paint({f for v in stem for f in v.link_faces}, STEM)
bmesh.ops.transform(bm, verts=ball + stem, matrix=Matrix.Translation((.78, .22, r * .92)) @ Matrix.Rotation(.35, 4, "Y"))

mesh = bpy.data.meshes.new("Rastro_Horta")
bm.to_mesh(mesh)
mesh.materials.append(mat)
obj = bpy.data.objects.new("Rastro_Horta", mesh)
bpy.context.collection.objects.link(obj)
obj.select_set(True); bpy.context.view_layer.objects.active = obj
bpy.ops.export_scene.fbx(filepath=os.path.join(ART, "Rastro_Horta.fbx"), use_selection=True, object_types={"MESH"},
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
image.pack()
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Rastro232.blend"))
print("RASTRO", json.dumps({"faces": len(mesh.polygons), "dim": [round(v, 3) for v in obj.dimensions]}))
