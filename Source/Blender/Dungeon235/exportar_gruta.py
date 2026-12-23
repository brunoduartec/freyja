"""Blender em segundo plano: GLB do Sculta -> FBX do Unity, com uma malha por peça e cor por vértice.

blender -b --factory-startup --python Source/Blender/Dungeon235/exportar_gruta.py
Depois de "--": nomes ou prefixos das peças a refazer, ou "i/n" para dividir o lote entre processos.
A cor do material vira cor de vértice. O alfa apaga a rocha longe do vão (rocha) ou marca o brilho (cristais).
"""
import bpy, json, sys, zlib
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
KIT, GRUTA = REPO/"output/Dungeon235/GLB", REPO/"output/Dungeon235/Gruta"
DEST = REPO/"Freyja/Assets/_Project/Art/Environment/Gruta235"
DO_KIT = """Poco_Vagonetes Poco_Bomba Ponte_Baixa Bomba_de_Drenagem Polia_Quebrada Galeria_Selada Veio_Ciano Veio_Violeta
Cristais_Pequenos Cristais_Medios Cristais_Grandes Estalactites_Curtas Estalactites_Longas Rocha_01_Paredao Rocha_02_Massa
Rocha_03_Lajes Cachoeira_Lamina Cachoeira_Espuma Cachoeira_Ondulacao Pista_Nota_do_Mineiro COL_Poco_Vagonetes COL_Poco_Bomba COL_Ponte_Baixa""".split()
montagem = json.loads((GRUTA/"montagem.json").read_text())
plan = montagem["plan"]
TETO = [q["pos"] for q in montagem["props"] if q["level"] == 3 and q["model"].startswith("Cristais")]
BRILHO = {"Minerio_Ciano": .85, "Minerio_Violeta": .9, "Cristal_Ciano": .30, "Cristal_Claro": .38, "Cristal_Violeta": .34, "Cristal_Ponta": 1, "Violeta_Ponta": 1, "Luz_Dia": 1, "Vidro_Ambar": 1}


def group(name):
    if name in BRILHO: return "Brilho"
    if name.startswith("Madeira") or name.startswith("Corda") or name.startswith("Papel") or name == "Grafite": return "Madeira"
    if name.startswith("Ferro"): return "Metal"
    if name.startswith(("Agua","Espuma","Ondulacao")): return "Agua"
    if name.startswith("Piso_") or name == "Cascalho": return "Piso"
    if name == "Tinta_Placa": return "Madeira"
    return "Rocha"


def edges(rings):
    a, b = [], []
    for r in rings:
        r = np.array(r); a.append(r); b.append(np.roll(r, -1, 0))
    return np.concatenate(a), np.concatenate(b)


def outside(pts, rings):
    """Distância até o vão da galeria, zero do lado de dentro."""
    a, b = edges(rings)
    d = b-a
    t = np.clip(((pts[:,None]-a)*d).sum(-1)/np.maximum((d*d).sum(-1), 1e-9), 0, 1)
    dist = np.sqrt(((pts[:,None]-(a+d*t[...,None]))**2).sum(-1).min(1))
    y = pts[:,None,1]
    cross = (a[:,1] > y) != (b[:,1] > y)
    with np.errstate(divide="ignore", invalid="ignore"):
        x = d[:,0]*(y-a[:,1])/d[:,1]+a[:,0]
    inside = (cross & (pts[:,None,0] < x)).sum(1) % 2 == 1
    return np.where(inside, 0, dist)


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .0031308, c*12.92, 1.055*c**(1/2.4)-.055)


mats = {k: bpy.data.materials.new("Gruta_"+k) for k in ("Rocha","Piso","Madeira","Metal","Teto","Brilho","Agua","Colisao")}
report = {"ok": 0, "tris": 0, "erros": []}
DEST.mkdir(parents=True, exist_ok=True)
sources = [KIT/(n+".glb") for n in DO_KIT]+sorted(GRUTA.glob("*.glb"))
only = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
if only and "/" in only[0]:
    i, n = map(int, only[0].split("/")); sources = sources[i::n]
elif only:
    sources = [q for q in sources if q.stem.startswith(tuple(only))]
for src in sources:
    name = src.stem
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.gltf(filepath=str(src))
    parts = [o for o in bpy.data.objects if o.type == "MESH"]
    if not parts:
        report["erros"].append(name); continue
    verts, faces, colors, slots, base = [], [], [], [], 0
    order = []
    fora = name.startswith("Ilhota_")      # peças da superfície: um material comum por cor, com UV em metros
    col = name.startswith("COL_")
    for o in parts:
        me, M = o.data, np.array(o.matrix_world)
        n = len(me.vertices); co = np.empty(n*3); me.vertices.foreach_get("co", co)
        co = co.reshape(-1,3)@M[:3,:3].T+M[:3,3]
        me.calc_loop_triangles(); t = len(me.loop_triangles)
        tri = np.empty(t*3, int); me.loop_triangles.foreach_get("vertices", tri)
        m = me.materials[0] if me.materials else None
        key = m.name.split(".")[0] if m else "Colisao"
        kind = "Ext_"+key if fora else "Colisao" if col else "Teto" if name == "Teto_do_Lago" else group(key)
        rgb = np.array([.5,.5,.5])
        if m and m.use_nodes:
            bsdf = next((q for q in m.node_tree.nodes if q.type == "BSDF_PRINCIPLED"), None)
            if bsdf: rgb = srgb(np.array(bsdf.inputs["Base Color"].default_value[:3]))
        a = np.full(n, BRILHO.get(key, 1.0))
        if kind in ("Rocha","Piso") and name.startswith("Setor_"):
            d = outside(co[:,:2], plan["n1" if "_N1_" in name else "n2"])
            a = 1-np.clip((d-.30)/1.0, 0, 1)**1.4
        # variação discreta entre peças vizinhas da mesma cor
        shade = 1+.10*(((zlib.crc32(o.name.encode()) % 1000)/1000)-.5) if kind != "Brilho" else 1
        tint = np.tile(rgb*shade, (n,1))
        if kind == "Teto":      # luz dos cristais do teto gravada na rocha: ciano, com violeta em um a cada quatro
            glow = np.full((n,3), .16)*[.6,.9,1.1]
            for i, q in enumerate(TETO):
                d2 = ((co[:,0]-q[0])**2+(co[:,1]-q[2])**2+(co[:,2]-q[1]+.6)**2)
                glow += np.exp(-d2/3.2)[:,None]*np.array([.62,.36,1.05] if i % 4 == 3 else [.22,1.15,1.25])
            tint = tint*glow
        colors.append(np.concatenate([np.clip(tint,0,1), a[:,None]],1))
        if kind not in order: order.append(kind)
        verts.append(co); faces.append(tri.reshape(-1,3)+base); slots.append(np.full(t, order.index(kind))); base += n
    V, F, C, S = map(np.concatenate, (verts, faces, colors, slots))
    # Unity recebe (x, altura, norte): o FBX inverte X e Y do Blender, então a peça gira 180 graus aqui.
    V[:,0] *= -1; V[:,1] *= -1
    me = bpy.data.meshes.new(name)
    me.from_pydata(V.tolist(), [], F.tolist())
    for k in order: me.materials.append(mats.setdefault(k, None) or mats.update({k: bpy.data.materials.new("Gruta_"+k)}) or mats[k])
    me.polygons.foreach_set("material_index", S.astype(np.int32))
    layer = me.color_attributes.new("Cor", "FLOAT_COLOR", "CORNER")
    layer.data.foreach_set("color", C[F.reshape(-1)].astype(np.float32).reshape(-1))
    me.color_attributes.active_color = layer
    if fora:                               # projeção pelo eixo dominante de cada triângulo
        P = V[F]; nrm = np.abs(np.cross(P[:,1]-P[:,0], P[:,2]-P[:,0])); ax = nrm.argmax(1)
        uv = np.where((ax == 0)[:,None,None], P[:,:,[1,2]], np.where((ax == 1)[:,None,None], P[:,:,[0,2]], P[:,:,[0,1]]))
        me.uv_layers.new(name="UV").data.foreach_set("uv", uv.astype(np.float32).reshape(-1))
    me.polygons.foreach_set("use_smooth", np.zeros(len(F), bool)); me.update()
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(DEST/(name+".fbx")), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE", colors_type="LINEAR", add_leaf_bones=False, bake_anim=False)
    report["ok"] += 1; report["tris"] += len(F)
    bpy.data.meshes.remove(me)
    for m in list(bpy.data.meshes): 
        if not m.users: bpy.data.meshes.remove(m)
print("RESULTADO", json.dumps(report))
