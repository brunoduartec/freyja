"""Separa a barricada da mina nas quatro tábuas que o pé de cabra arranca (spec 245, etapa 3).
Uso: blender -b --factory-startup --python Source/Blender/Tabuas245/build.py"""
import bpy, json, math, os
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.abspath(os.path.join(HERE, "../../../Freyja/Assets/_Project/Art/Environment/EntradaMina"))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(ART, "Mina_Barricada.fbx"))
whole = next(o for o in bpy.data.objects if o.type == "MESH")
bpy.context.view_layer.objects.active = whole
whole.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.remove_doubles(threshold=.0001)
bpy.ops.mesh.separate(type="LOOSE")
bpy.ops.object.mode_set(mode="OBJECT")

def middle(o):
    points = [v.co for v in o.data.vertices]
    return Vector([(min(p[i] for p in points) + max(p[i] for p in points)) / 2 for i in range(3)])

parts = list(bpy.data.objects)
boards = sorted((o for o in parts if max(o.dimensions) > 1), key=lambda o: (middle(o).y < -.25, middle(o).z))
nails = [o for o in parts if o not in boards]
assert len(boards) == 4 and len(nails) == 8, (len(boards), len(nails))
diagonal = boards[3]
own = {b.name: [] for b in boards}
for nail in nails:
    at = middle(nail)
    # Os pregos da tábua inclinada estão à frente de todas; os outros, na altura da sua.
    owner = diagonal if at.y < -.3 else min(boards[:3], key=lambda b: abs(middle(b).z - at.z))
    own[owner.name].append((at, nail))
for i, board in enumerate(boards):
    pair = sorted(own[board.name], key=lambda n: n[0].x)
    assert len(pair) == 2, (board.name, len(pair))
    slope = math.atan2(pair[1][0].z - pair[0][0].z, pair[1][0].x - pair[0][0].x) if board is diagonal else 0
    place = Matrix.Translation(middle(board)) @ Matrix.Rotation(-slope, 4, "Y")
    bpy.ops.object.select_all(action="DESELECT")
    for _, nail in pair: nail.select_set(True)
    board.select_set(True)
    bpy.context.view_layer.objects.active = board
    bpy.ops.object.join()
    # Malha reta no próprio eixo, com o meio na origem: o jogo a deita no chão a partir daí.
    board.data.transform(place.inverted())
    board.matrix_world = place
    board.name = board.data.name = "Tabua_%d" % (i + 1)

bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=os.path.join(ART, "../../../Resources/Missions/Mina_Tabuas.fbx"), use_selection=True, object_types={"MESH"},
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Tabuas245.blend"))
for o in bpy.data.objects:
    print("TABUA", o.name, json.dumps({"faces": len(o.data.polygons), "dim": [round(v, 2) for v in o.dimensions], "local": [[round(min(v.co[i] for v in o.data.vertices), 2), round(max(v.co[i] for v in o.data.vertices), 2)] for i in range(3)]}))
