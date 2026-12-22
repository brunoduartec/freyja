"""Colher de pedreiro de Ivo (spec 233). A forma é modelada no Sculta; aqui só entram a paleta e o FBX.
Uso, nesta pasta:
  npx -y sculta-3d@0.4.7 eval --scene --out /tmp/ColherPedreiro.glb ColherPedreiro.sculta
  blender -b --factory-startup --python build.py -- /tmp/ColherPedreiro.glb"""
import bpy, json, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.abspath(os.path.join(HERE, "../../../Freyja/Assets/_Project/Art/Props/ColherPedreiro"))
NAME = "ColherPedreiro"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=sys.argv[-1])

parts = [o for o in bpy.data.objects if o.type == "MESH"]
for o in bpy.data.objects: o.select_set(o in parts)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
bpy.ops.object.join()
bpy.ops.object.transform_apply()
obj = bpy.context.object
obj.name = obj.data.name = NAME
mesh = obj.data

# Paleta: um pixel por material do Sculta, na ordem das peças.
def principled(m): return next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
def srgb(c): return c * 12.92 if c <= .0031308 else 1.055 * c ** (1 / 2.4) - .055
colors = [principled(m).inputs["Base Color"].default_value[:3] for m in mesh.materials]
image = bpy.data.images.new("Colher_Paleta", len(colors), 1)
image.pixels = [v for c in colors for v in (*map(srgb, c), 1)]
image.filepath_raw, image.file_format = os.path.join(ART, "Colher_Paleta.png"), "PNG"
image.save()
while mesh.uv_layers: mesh.uv_layers.remove(mesh.uv_layers[0])
uv = mesh.uv_layers.new(name="UVMap")
for face in mesh.polygons:
    face.use_smooth = False
    for loop in face.loop_indices: uv.data[loop].uv = ((face.material_index + .5) / len(colors), .5)
mat = bpy.data.materials.new(NAME)
mat.use_nodes = True
node = mat.node_tree.nodes.new("ShaderNodeTexImage")
node.image, node.interpolation = image, "Closest"
mat.node_tree.links.new(node.outputs["Color"], principled(mat).inputs["Base Color"])
mesh.polygons.foreach_set("material_index", [0] * len(mesh.polygons))
mesh.materials.clear()
mesh.materials.append(mat)

for o in list(bpy.data.objects):
    if o is not obj: bpy.data.objects.remove(o)
obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(ART, NAME + ".fbx"), use_selection=True, object_types={"MESH"},
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
mesh.calc_loop_triangles()
print("COLHER", json.dumps({"tris": len(mesh.loop_triangles), "dim": [round(v, 3) for v in obj.dimensions]}))
