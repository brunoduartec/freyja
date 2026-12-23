"""Calha que leva água a um canteiro (E04, spec 237). Peças soltas para o jogo secar a água e as mudas.
Uso: blender -b --factory-startup --python Source/Blender/Cena237/calha.py"""
import os, re
HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, "build.py"), encoding="utf-8").read()
exec(compile(src[:src.index("import random")].replace("__file__", repr(os.path.join(HERE, "build.py"))), "kit", "exec"))
import random; random.seed(5)
def part(name):
    return Kit(name)
def done(k):
    mesh = bpy.data.meshes.new(k.name); k.bm.normal_update(); k.bm.to_mesh(mesh); mesh.materials.append(mat)
    o = bpy.data.objects.new(k.name, mesh); bpy.context.collection.objects.link(o); o.select_set(True); bpy.context.view_layer.objects.active = o
for q in bpy.context.selected_objects: q.select_set(False)
# A água corre de +Y para -Y; o canteiro fica no fim.
import math
tilt = math.degrees(math.atan2(.38, 3.6)); T = Matrix.Translation((0, 1.6, .80)) @ R(tilt, "X")
k = part("Calha")
def beam(c, size, color, rot=Matrix()):
    v = bmesh.ops.create_cube(k.bm, size=1)["verts"]
    bmesh.ops.transform(k.bm, verts=v, matrix=T @ Matrix.Translation(c) @ rot @ Matrix.Diagonal((*size, 1))); k.of(v, color)
beam((0, 0, 0), (.20, 3.7, .025), WOOD)
for s in (-1, 1): beam((s * .115, 0, .065), (.025, 3.7, .15), LEATHER)
for y in (-1.5, 0, 1.5): beam((0, y, .15), (.30, .05, .025), DARK)
for y, h in ((.15, .60), (3.0, .90)):
    for s in (-1, 1): k.box((s * .16, y, h / 2), (.05, .05, h), DARK, R(s * -5, "Y"))
    k.box((0, y, h * .92), (.36, .06, .04), DARK)
done(k)
k = part("Agua"); beam((0, 0, .055), (.19, 3.7, .012), WHITE); done(k)
k = part("Fio"); k.box((0, -.30, .42), (.13, .025, .44), WHITE); k.box((0, -.32, .205), (.34, .24, .006), WHITE); done(k)
k = part("Canteiro")
k.box((0, -.95, .09), (1.0, 1.5, .16), DARK); 
for s in (-1, 1): k.box((s * .53, -.95, .12), (.06, 1.62, .24), WOOD); k.box((0, -.95 + s * .78, .12), (1.0, .06, .24), WOOD)
done(k)
k = part("Mudas")
for i in range(3):
    for j in range(5):
        c = Vector((-.32 + i * .32, -1.52 + j * .28, .17))
        for a in range(5):
            r = R(a * 72 + random.uniform(-15, 15), "Z")
            k.box((Matrix.Translation(c) @ r @ Vector((.055, 0, .06)))[:], (.13, .055, .012), WHITE, r @ R(-48, "Y"))
done(k)
bpy.ops.export_scene.fbx(filepath=os.path.join(ART, "Calha_Canteiro.fbx"), use_selection=True, object_types={"MESH"},
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
image.pack(); bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Calha237.blend"))
print("CALHA", [(o.name, len(o.data.polygons), [round(v, 2) for v in o.dimensions]) for o in bpy.context.selected_objects])
