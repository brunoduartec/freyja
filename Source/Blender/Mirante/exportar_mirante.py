"""Blender em segundo plano: GLB do Sculta -> FBX do Unity, uma malha por modelo, cor por vértice e UV em metros.

blender -b --factory-startup --python Source/Blender/Mirante/exportar_mirante.py [-- Prefixo ...]
O UV segue o eixo maior de cada peça, para o veio da madeira correr ao longo da travessa. O topo das rochas recebe musgo.
As folhas usam normais radiais do tufo, para sombrear como um volume só.
"""
import bpy, json, sys, zlib
from pathlib import Path
import numpy as np

REPO = Path(__file__).resolve().parents[3]
FONTE, DEST = REPO/"output/Mirante/GLB", REPO/"Freyja/Assets/_Project/Art/Environment/Mirante"
DEST.mkdir(parents=True, exist_ok=True)
MUSGO = np.array([.40,.40,.22])


def grupo(n):
    if n.startswith("Madeira"): return "Madeira"
    if n.startswith(("Ferro","Latao")): return "Metal"
    if n == "Lente": return "Lente"
    if n.startswith(("Folha","Petala")): return "Folha"
    if n == "Colisao": return "Colisao"
    return "Pedra"


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .0031308, c*12.92, 1.055*c**(1/2.4)-.055)


def manchas(p):                         # ruído suave e repetível para o musgo
    return .5+.25*(np.sin(p[:,0]*3.1+1.3*np.sin(p[:,1]*2.3))+np.sin(p[:,1]*3.7+1.1*np.sin(p[:,0]*2.9+p[:,2]*2)))


mats = {k: bpy.data.materials.new("Mirante_"+k) for k in ("Pedra","Madeira","Metal","Lente","Folha","Colisao")}
so = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
rel = {}
for src in sorted(FONTE.glob("*.glb")):
    nome = src.stem
    if so and not nome.startswith(tuple(so)): continue
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.gltf(filepath=str(src))
    pecas = [o for o in bpy.data.objects if o.type == "MESH"]
    V, F, C, S, UV, N, base, ordem = [], [], [], [], [], [], 0, []
    miolos = {}
    for o in pecas:                     # centro de cada tufo
        if "_miolo" in o.name and o.name.startswith("t"):
            c = np.array([o.matrix_world@v.co for v in o.data.vertices]); miolos[o.name.split("_")[0]] = c.mean(0)
    for o in pecas:
        me, M = o.data, np.array(o.matrix_world)
        n = len(me.vertices); co = np.empty(n*3); me.vertices.foreach_get("co", co); co = co.reshape(-1,3)@M[:3,:3].T+M[:3,3]
        me.calc_loop_triangles(); t = len(me.loop_triangles); tri = np.empty(t*3, int); me.loop_triangles.foreach_get("vertices", tri); tri = tri.reshape(-1,3)
        chave = me.materials[0].name.split(".")[0] if me.materials else "Colisao"
        tipo = grupo(chave)
        bsdf = next((q for q in me.materials[0].node_tree.nodes if q.type == "BSDF_PRINCIPLED"), None) if me.materials and me.materials[0].node_tree else None
        cor = srgb(np.array(bsdf.inputs["Base Color"].default_value[:3])) if bsdf else np.array([.5,.5,.5])
        h = zlib.crc32((nome+o.name).encode())
        tom = 1+(.13 if tipo in ("Pedra","Madeira") else .08)*((h % 997)/997-.5)
        P = co[tri]; nf = np.cross(P[:,1]-P[:,0], P[:,2]-P[:,0]); area = np.linalg.norm(nf, axis=1, keepdims=True); nf = nf/np.maximum(area, 1e-12)
        cc = np.tile(cor*tom, (t*3, 1)); pl = P.reshape(-1,3)
        if nome.startswith("Rocha"):    # musgo no topo, em manchas
            k = np.clip((np.repeat(nf[:,2],3)-.72)/.2, 0, 1)*np.clip((manchas(pl*1.6)-.42)/.3, 0, 1)*.75
            cc = cc*(1-k[:,None])+MUSGO*k[:,None]
        if tipo in ("Pedra","Madeira") and not nome.startswith("Rocha") and chave != "Junta_Musgo":     # pé da parede mais escuro
            cc = cc*(1-.18*np.clip((-pl[:,2]-.25)/.9, 0, 1))[:,None] if nome == "Mirante_Plataforma" else cc
        if nome in ("Mirante_Escada","Mirante_Plataforma") and chave != "Junta_Musgo":     # espelho escuro e quina clara: o degrau se lê de longe
            z = np.repeat(nf[:,2], 3)[:,None]
            cc = cc*np.where(z > .95, 1.06, np.where(z > .35, 1.24, .66 if o.name.startswith("degrau") else .88))
        # referencial da peça: X no eixo mais longo
        q = co-co.mean(0); R = np.eye(3)
        if tipo in ("Madeira","Metal") or nome.startswith("Mirante"):
            w, E = np.linalg.eigh(q.T@q+np.diag([1e-6,2e-6,3e-6])); R = E[:,::-1]
        pr, nr = (P-co.mean(0))@R, np.abs(nf@R); ax = nr.argmax(1)[:,None,None]
        uv = np.where(ax == 0, pr[:,:,[1,2]], np.where(ax == 1, pr[:,:,[0,2]], pr[:,:,[0,1]]))
        uv = uv+np.array([(h >> 4) % 31, (h >> 9) % 29])/7.3
        nn = np.repeat(nf, 3, 0)
        tufo = o.name.split("_")[0]
        if tufo in miolos and tipo == "Folha":
            r = pl-(miolos[tufo]-[0,0,.10]); nn = r/np.linalg.norm(r, axis=1, keepdims=True)
            cc = cc*np.clip(.72+.42*np.clip(nn[:,2:3],-.4,1), .55, 1.12)      # sombra na saia do tufo
        elif tipo == "Folha": nn = nn*.35+np.array([0,0,.65]); nn /= np.linalg.norm(nn, axis=1, keepdims=True)
        if tipo not in ordem: ordem.append(tipo)
        V.append(pl); C.append(np.clip(cc,0,1)); UV.append(uv.reshape(-1,2)); N.append(nn); S.append(np.full(t, ordem.index(tipo))); base += t*3
    V, C, UV, N, S = map(np.concatenate, (V, C, UV, N, S)); F = np.arange(len(V)).reshape(-1,3)
    V = V*[-1,-1,1]; N = N*[-1,-1,1]    # o FBX inverte X e Y do Blender: a peça gira 180 graus aqui
    me = bpy.data.meshes.new(nome); me.from_pydata(V.tolist(), [], F.tolist())
    for k in ordem: me.materials.append(mats[k])
    me.polygons.foreach_set("material_index", S.astype(np.int32))
    la = me.color_attributes.new("Cor", "FLOAT_COLOR", "CORNER"); la.data.foreach_set("color", np.concatenate([C, np.ones((len(C),1))],1).astype(np.float32).reshape(-1)); me.color_attributes.active_color = la
    me.uv_layers.new(name="UV").data.foreach_set("uv", UV.astype(np.float32).reshape(-1))
    me.polygons.foreach_set("use_smooth", np.ones(len(F), bool)); me.update(); me.normals_split_custom_set(N.astype(np.float32).tolist())
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    ob = bpy.data.objects.new(nome, me); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(DEST/(nome+".fbx")), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", colors_type="LINEAR", add_leaf_bones=False, bake_anim=False)
    rel[nome] = [len(F), ordem]
print("RESULTADO", json.dumps(rel))
