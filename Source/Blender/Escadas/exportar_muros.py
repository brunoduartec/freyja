"""Blender em segundo plano: GLB do Sculta -> FBX do Unity, como o exportar_mirante.py (cor por vértice, UV em metros, Mirante_Pedra).

blender -b --factory-startup --python Source/Blender/Escadas/exportar_muros.py -- [destino]
Padrão: Freyja/Assets/_Project/Art/Environment/Escadas. A colisão sai com o material Mirante_Colisao.
"""
import bpy, json, sys, zlib
from pathlib import Path
import numpy as np

REPO = Path(__file__).resolve().parents[3]
args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
DEST = Path(args[0]) if args else REPO/"Freyja/Assets/_Project/Art/Environment/Escadas"
DEST.mkdir(parents=True, exist_ok=True)


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .0031308, c*12.92, 1.055*c**(1/2.4)-.055)


def limpar():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)


mats = {k: bpy.data.materials.new("Mirante_"+k) for k in ("Pedra", "Colisao")}
rel = {}
for src in sorted((REPO/"output/Escadas238/GLB").glob("*Muro_*.glb")):
    nome = src.stem; tipo = "Colisao" if nome.startswith("COL_") else "Pedra"
    limpar(); bpy.ops.import_scene.gltf(filepath=str(src))
    V, C, UV, N = [], [], [], []
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        me, M = o.data, np.array(o.matrix_world)
        co = np.empty(len(me.vertices)*3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)@M[:3, :3].T+M[:3, 3]
        me.calc_loop_triangles(); tri = np.empty(len(me.loop_triangles)*3, int); me.loop_triangles.foreach_get("vertices", tri); tri = tri.reshape(-1, 3)
        mat = me.materials[0]; chave = mat.name.split(".")[0]
        cor = srgb(np.array(next(q for q in mat.node_tree.nodes if q.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value[:3]))
        h = zlib.crc32((nome+o.name).encode()); tom = 1+.13*((h % 997)/997-.5)
        P = co[tri]; nf = np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]); area = np.linalg.norm(nf, axis=1); nf = nf/np.maximum(area[:, None], 1e-12)
        if o.name.startswith("pedra_"):     # a câmera fixa olha de cima: saem a face de baixo e o fundo, que fica dentro do núcleo
            planos = {}
            for i in np.flatnonzero(np.abs(nf[:, 2]) < .05): planos.setdefault(tuple(np.round(nf[i], 2)), []).append(i)
            fundo = max((g for g in planos.values() if len(g) == 2), key=lambda g: area[g].sum(), default=[])
            fica = nf[:, 2] > -.5; fica[fundo] = False; P, nf = P[fica], nf[fica]
        pl = P.reshape(-1, 3); t = len(P)
        cc = np.tile(cor*tom, (t*3, 1))
        if tipo == "Pedra" and chave != "Junta_Musgo":     # pé mais escuro e quina clara, como a plataforma do mirante
            z = np.repeat(nf[:, 2], 3)[:, None]
            cc = cc*(1-.18*np.clip((-pl[:, 2]-.25)/.9, 0, 1))[:, None]*np.where(z > .95, 1.06, np.where(z > .25, 1.16, .9))
        pr, nr = P-co.mean(0), np.abs(nf); ax = nr.argmax(1)[:, None, None]
        uv = np.where(ax == 0, pr[:, :, [1, 2]], np.where(ax == 1, pr[:, :, [0, 2]], pr[:, :, [0, 1]]))+np.array([(h >> 4) % 31, (h >> 9) % 29])/7.3
        V.append(pl); C.append(np.clip(cc, 0, 1)); UV.append(uv.reshape(-1, 2)); N.append(np.repeat(nf, 3, 0))
    V, C, UV, N = map(np.concatenate, (V, C, UV, N)); F = np.arange(len(V)).reshape(-1, 3)
    V = V*[-1, -1, 1]; N = N*[-1, -1, 1]    # o FBX inverte X e Y do Blender: a peça gira 180 graus aqui
    me = bpy.data.meshes.new(nome); me.from_pydata(V.tolist(), [], F.tolist()); me.materials.append(mats[tipo])
    la = me.color_attributes.new("Cor", "FLOAT_COLOR", "CORNER"); la.data.foreach_set("color", np.concatenate([C, np.ones((len(C), 1))], 1).astype(np.float32).reshape(-1)); me.color_attributes.active_color = la
    me.uv_layers.new(name="UV").data.foreach_set("uv", UV.astype(np.float32).reshape(-1))
    me.polygons.foreach_set("use_smooth", np.ones(len(F), bool)); me.update(); me.normals_split_custom_set(N.astype(np.float32).tolist())
    limpar()
    ob = bpy.data.objects.new(nome, me); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(DEST/(nome+".fbx")), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", colors_type="LINEAR", add_leaf_bones=False, bake_anim=False)
    rel[nome] = len(F)
print("RESULTADO", json.dumps(rel))
