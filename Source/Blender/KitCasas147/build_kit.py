"""Generate one-meter interior modules using swatches of the B1 Tripo atlas."""
from pathlib import Path

import bpy
from mathutils import Vector, geometry
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parents[3]
TRIPO = ROOT / "Freyja/Assets/_Project/Art/Environment/Islands/Island023Tripo"
OUTPUT = ROOT / "Freyja/Assets/_Project/Art/Environment/CasasTripo147/Kit"
SOURCE = Path(__file__).resolve().parent

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(TRIPO / "Piece08.fbx"))
reference = bpy.data.objects["Piece08"]
mesh = reference.data
points = [reference.matrix_world @ vertex.co for vertex in mesh.vertices]
triangles = [tuple(face.vertices) for face in mesh.polygons]
tree = BVHTree.FromPolygons(points, triangles, all_triangles=True)
atlas = mesh.materials[0]
atlas.name = "Piece08"
for node in atlas.node_tree.nodes:
    if node.type == "TEX_IMAGE":
        node.image.filepath = str(TRIPO / "Piece08.png")
        node.image.pack()
        node.interpolation = "Closest"


def swatch(x, y, z):
    hit, _, index, _ = tree.ray_cast(Vector((x, y, z)), Vector((0, -y, 0)))
    face = mesh.polygons[index]
    uvs = [Vector((*mesh.uv_layers.active.data[i].uv, 0)) for i in face.loop_indices]
    uv = geometry.barycentric_transform(hit, *(points[i] for i in triangles[index]), *uvs)
    return uv.x, uv.y


plaster = [swatch(x, -1, z) for x, z in [(-.005, .252), (-.012, .278), (.013, .306)]]
wood = [swatch(x, 1, z) for x, z in [(-.158,.392),(-.13,.391),(-.10,.393),(-.07,.395),(-.04,.395)]]
glass = swatch(.20, -1, .23)
bpy.data.objects.remove(reference, do_unlink=True)


def box(name, low, high, uv_center, radius):
    corner = [(x, y, z) for z in (low[2], high[2]) for y in (low[1], high[1]) for x in (low[0], high[0])]
    faces = [(0,2,3,1),(4,5,7,6),(0,1,5,4),(1,3,7,5),(3,2,6,7),(2,0,4,6)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(corner, [], faces)
    mesh.update()
    mesh.materials.append(atlas)
    u, v = uv_center
    uv = mesh.uv_layers.new()
    for face in mesh.polygons:
        for loop, (du, dv) in zip(face.loop_indices, [(-1,-1),(1,-1),(1,1),(-1,1)]):
            uv.data[loop].uv = (u + radius*du, v + radius*dv)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def module(name, parts):
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1:
        bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    bpy.ops.export_scene.fbx(filepath=str(OUTPUT / f"{name}.fbx"), use_selection=True,
                             axis_forward="-Z", axis_up="Y", apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True,
                             object_types={"MESH"}, bake_anim=False, add_leaf_bones=False)
    return obj


floor = [box("Suporte", (-.5,-.5,-.075),(.5,.5,-.012),wood[0],.001)]
for i in range(5):
    x = -.5 + .2*i
    floor.append(box("Tábua", (x+.001,-.5,-.012),(x+.199,.5,0),wood[i],.002))
piso = module("Piso",floor)
ceiling = [box("Forro", (-.5,-.5,-.045),(.5,.5,0),wood[2],.002)]
for y in (-.25,.25):
    ceiling.append(box("Viga", (-.5,y-.035,-.12),(.5,y+.035,-.044),wood[0],.0015))
forro = module("Forro",ceiling)
parede = module("Parede_Interna",[box("Reboco",(-.5,-.045,0),(.5,.045,1),plaster[0],.004)])
frame = [box("Travessa",(-.5,-.04,z),(.5,.04,z+.09),wood[0],.002) for z in (0,.455,.91)]
frame.extend(box("Montante",(x,-.04,0),(x+.065,.04,1),wood[0],.002) for x in (-.5,-.0325,.435))
frame.append(box("Vidro",(-.457,-.012,.045),(.457,.012,.955),glass,.001))
janela = module("Janela_Interna", frame)
for index, obj in enumerate((piso, forro, parede, janela)):
    obj.location.x = index*1.25

bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "KitInterioresTripo.blend"))
