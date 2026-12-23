"""Blender em segundo plano: GLB do Sculta -> FBX do Unity e o .blend editável da montagem.

blender -b --factory-startup --python Source/Blender/Farol/exportar_farol.py [-- prefixos das peças]
Uma malha por peça, um material por cor (Farol_<cor>) e UV em metros, projetado no plano de cada face.
"""
import bpy, json, sys
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent; REPO = HERE.parents[2]
SRC, DEST = REPO/"output/Farol/GLB", REPO/"Freyja/Assets/_Project/Art/Environment/Farol/Modelos"
DEST.mkdir(parents=True, exist_ok=True)
so = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
bpy.ops.wm.read_factory_settings(use_empty=True)
mats, rel, prontos = {}, {"ok":0, "tris":{}}, []
for src in sorted(SRC.glob("*.glb")):
    nome = src.stem
    if so and not nome.startswith(tuple(so)): continue
    antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=str(src)); novos = [o for o in bpy.data.objects if o not in antes]
    V, F, S, ordem, base = [], [], [], [], 0
    for o in novos:
        if o.type != "MESH": continue
        me, M = o.data, np.array(o.matrix_world); n = len(me.vertices); co = np.empty(n*3); me.vertices.foreach_get("co", co)
        co = co.reshape(-1,3)@M[:3,:3].T+M[:3,3]; me.calc_loop_triangles(); t = len(me.loop_triangles)
        tri = np.empty(t*3, int); me.loop_triangles.foreach_get("vertices", tri)
        cor = me.materials[0].name.split(".")[0] if me.materials else "Colisao"
        if cor not in ordem: ordem.append(cor)
        if cor not in mats:
            m = bpy.data.materials.new("Farol_"+cor); mats[cor] = m
            fonte = next((q for q in me.materials[0].node_tree.nodes if q.type == "BSDF_PRINCIPLED"), None) if me.materials else None
            if fonte: m.diffuse_color = (*fonte.inputs["Base Color"].default_value[:3], fonte.inputs["Alpha"].default_value)
        V.append(co); F.append(tri.reshape(-1,3)+base); S.append(np.full(t, ordem.index(cor))); base += n
    V, F, S = map(np.concatenate, (V, F, S))
    for o in novos: bpy.data.objects.remove(o)
    V[:,:2] *= -1                              # Unity recebe (x, altura, norte): o FBX inverte X e Y do Blender
    P = V[F]; nr = np.cross(P[:,1]-P[:,0], P[:,2]-P[:,0]); nr /= np.maximum(np.linalg.norm(nr,axis=1,keepdims=True), 1e-12)
    plano = np.abs(nr[:,2]) > .75; tg = np.stack([-nr[:,1], nr[:,0], np.zeros(len(nr))], 1); tg /= np.maximum(np.linalg.norm(tg,axis=1,keepdims=True), 1e-9)
    tg = np.round(tg, 2); bi = np.cross(nr, tg)
    U = np.where(plano[:,None], P[:,:,0], (P*tg[:,None]).sum(-1)); W = np.where(plano[:,None], P[:,:,1], (P*bi[:,None]).sum(-1))
    me = bpy.data.meshes.new(nome); me.from_pydata(V.tolist(), [], F.tolist())
    for c in ordem: me.materials.append(mats[c])
    me.polygons.foreach_set("material_index", S.astype(np.int32)); me.uv_layers.new(name="UV").data.foreach_set("uv", np.stack([U,W],-1).astype(np.float32).reshape(-1))
    me.polygons.foreach_set("use_smooth", np.zeros(len(F), bool)); me.update()
    ob = bpy.data.objects.new(nome, me); bpy.context.scene.collection.objects.link(ob)
    bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=str(DEST/(nome+".fbx")), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    ob.rotation_euler.z = np.pi; prontos.append(ob); rel["ok"] += 1; rel["tris"][nome] = len(F)
for m in list(bpy.data.materials):
    if not m.users: bpy.data.materials.remove(m)
# afasta itens, rochas e colisores da torre para o .blend ficar legível
x = 6.
for ob in prontos:
    if ob.name.startswith("Farol_") and ob.name != "Farol_Porta": continue
    if ob.name == "Farol_Porta": ob.location = (-3.32,.5,0); ob.rotation_euler.z += np.radians(180+15); continue
    if ob.name.startswith("COL_"): ob.location = (0,14,0); ob.hide_render = True; continue
    ob.location = (x,-8,0); x += max(1.2, ob.dimensions.x+.6)
if not so: bpy.ops.wm.save_as_mainfile(filepath=str(HERE/"Farol.blend"), compress=True)
print("RESULTADO", json.dumps(rel))
