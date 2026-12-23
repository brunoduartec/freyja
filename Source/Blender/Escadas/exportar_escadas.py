"""Blender em segundo plano: GLB do Sculta -> FBX do Unity, como exportar_mirante.py, só para pedra.

blender -b --factory-startup --python Source/Blender/Escadas/exportar_escadas.py -- [destino] [Nome ...]
Destino padrão: Freyja/Assets/_Project/Art/Environment/Escadas. Fonte: output/Escadas238/GLB.
"""
import bpy, json, sys, zlib
from pathlib import Path
import numpy as np

REPO = Path(__file__).resolve().parents[3]
arg = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
FONTE = REPO/"output/Escadas238/GLB"
DEST = Path(arg[0]) if arg else REPO/"Freyja/Assets/_Project/Art/Environment/Escadas"
DEST.mkdir(parents=True, exist_ok=True)


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .0031308, c*12.92, 1.055*c**(1/2.4)-.055)


mats = {k: bpy.data.materials.new("Mirante_"+k) for k in ("Pedra", "Colisao")}
rel = {}
for src in sorted(FONTE.glob("*.glb")):
    nome = src.stem
    if arg[1:] and nome not in arg[1:] or not nome.startswith(("Escada_", "Mureta_", "Patamar_", "Degrau_", "COL_Escada_", "COL_Mureta_")): continue     # os muros têm exportador próprio
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.gltf(filepath=str(src))
    tipo = "Colisao" if nome.startswith("COL_") else "Pedra"
    V, C, UV, N = [], [], [], []
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        me, M = o.data, np.array(o.matrix_world)
        n = len(me.vertices); co = np.empty(n*3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)@M[:3, :3].T+M[:3, 3]
        me.calc_loop_triangles(); t = len(me.loop_triangles); tri = np.empty(t*3, int); me.loop_triangles.foreach_get("vertices", tri); tri = tri.reshape(-1, 3)
        chave = me.materials[0].name.split(".")[0]
        bsdf = next(q for q in me.materials[0].node_tree.nodes if q.type == "BSDF_PRINCIPLED")
        cor = srgb(np.array(bsdf.inputs["Base Color"].default_value[:3]))
        h = zlib.crc32((nome+o.name).encode())
        P = co[tri]; nf = np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]); nf /= np.maximum(np.linalg.norm(nf, axis=1, keepdims=True), 1e-12)
        cc = np.tile(cor*(1+.13*((h % 997)/997-.5)), (t*3, 1)); pl = P.reshape(-1, 3)
        if tipo == "Pedra" and chave != "Junta_Musgo":      # espelho escuro e quina clara, como no mirante
            z = np.repeat(nf[:, 2], 3)[:, None]
            cc = cc*np.where(z > .95, 1.06, np.where(z > .35, 1.24, .66 if o.name.startswith(("degrau", "soleira", "pedra")) else .88))
        q = co-co.mean(0); R = np.linalg.eigh(q.T@q+np.diag([1e-6, 2e-6, 3e-6]))[1][:, ::-1]     # X no eixo mais longo
        pr, nr = (P-co.mean(0))@R, np.abs(nf@R); ax = nr.argmax(1)[:, None, None]
        uv = np.where(ax == 0, pr[:, :, [1, 2]], np.where(ax == 1, pr[:, :, [0, 2]], pr[:, :, [0, 1]]))
        uv = uv+np.array([(h >> 4) % 31, (h >> 9) % 29])/7.3
        V.append(pl); C.append(np.clip(cc, 0, 1)); UV.append(uv.reshape(-1, 2)); N.append(np.repeat(nf, 3, 0))
    V, C, UV, N = map(np.concatenate, (V, C, UV, N)); F = np.arange(len(V)).reshape(-1, 3)
    V = V*[-1, -1, 1]; N = N*[-1, -1, 1]    # o FBX inverte X e Y do Blender: no Unity fica (x, z, y) do Sculta
    me = bpy.data.meshes.new(nome); me.from_pydata(V.tolist(), [], F.tolist()); me.materials.append(mats[tipo])
    la = me.color_attributes.new("Cor", "FLOAT_COLOR", "CORNER"); la.data.foreach_set("color", np.concatenate([C, np.ones((len(C), 1))], 1).astype(np.float32).reshape(-1)); me.color_attributes.active_color = la
    me.uv_layers.new(name="UV").data.foreach_set("uv", UV.astype(np.float32).reshape(-1))
    me.polygons.foreach_set("use_smooth", np.ones(len(F), bool)); me.update(); me.normals_split_custom_set(N.astype(np.float32).tolist())
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    ob = bpy.data.objects.new(nome, me); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(DEST/(nome+".fbx")), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", colors_type="LINEAR", add_leaf_bones=False, bake_anim=False)
    rel[nome] = len(F)
print("RESULTADO", json.dumps(rel))
