"""Prévia no Blender (bpy) de uma casa com a parede externa em peça única e as falhas do reboco em relevo.

python3 Tools/Paredes239/previa.py Nogueira [conversa|exploracao]   -> output/Paredes239/Piloto/Nogueira-Blender-<vista>.jpg
Rode pintar.py antes. Usa os FBX e o montagem.json do jogo; luz neutra, sem o filtro de pixels do Unity.
"""
import json
import math
import os
import re
import sys
from pathlib import Path

import bpy
import bmesh  # só existe depois do bpy
import numpy as np
from mathutils import Matrix, Vector

RAIZ = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).parent))
from pintar import ARTE, CAIMENTO, CASAS, PADRAO, SAIDA, ler_faces  # noqa: E402

nome, vista = sys.argv[1], (sys.argv[2:] or ["exploracao"])[0]
casa = {**PADRAO, **CASAS[nome]}
# Cada casa dá as próprias letras às pastas de peças; a dos Pires usa só a B2, sem letra.
montador = RAIZ / "Tools" / casa["pasta"] / "Assemble.cs"
PASTAS = {k: ARTE / v for k, v in re.findall(r'\{ "(\w+)", "(\w+)" \}', montador.read_text())} if montador.exists() else {}
PASTAS[""] = ARTE / "B2Modular158"
GRUPOS = ("Paredes", "Pedra", "Janelas", "Telhado", "Entrada", "Entrada superior", "Porta da horta", "Porta da varanda", "Porta do quintal", "Térreo", "Piso superior", "Torre", "Portas", "Fachada", "Banca")
PORTAS = {"madeira_escura": (.10, .065, .045), "madeira_oliva": (.13, .17, .06), "madeira_castanha": (.20, .11, .06), "madeira_azul_petroleo": (.03, .14, .19),
          "madeira_vermelho_oxido": (.25, .048, .025), "oliva_clara": (.13, .17, .06), "azul": (.035, .15, .21), "castanha": (.15, .09, .05)}
TELHAS = {"laranja": ((.45, .15, .07), (.33, .10, .045)), "tostada": ((.36, .11, .055), (.26, .075, .04)), "musgo": ((.24, .22, .09), (.33, .10, .045))}
CORES = {"Calcário": (.60, .55, .43), "Madeira azul": PORTAS[casa["porta"]], "Madeira castanha": (.33, .19, .10), "Madeira escura": (.10, .06, .04),
         "Largo | argila laranja": TELHAS[casa["telha"]][0], "Largo | argila tostada": TELHAS[casa["telha"]][1], "Vidro": (.35, .45, .50), "Ferro": (.05, .045, .04), "Reboco": (.58, .22, .11), "Toldo | linho": (.80, .74, .56),
         "Toldo | lona": (.30, .40, .18), "Igreja": (.58, .52, .40)}
if casa["volumes"]: CORES["Reboco"] = (.67, .53, .34)          # creme atual, que aparece na espessura dos vãos
RELEVO = .012

bpy.ops.wm.read_factory_settings(use_empty=True)
cena = bpy.context.scene
dados = json.loads((SAIDA / f"{nome}.json").read_text())
m = json.loads((ARTE / casa["pasta"] / "montagem.json").read_text())


def material(n):
    chave = n.split(".")[0]
    mat = bpy.data.materials.get("p " + chave)
    if not mat:
        mat = bpy.data.materials.new("p " + chave)
        cor = next((c for k, c in CORES.items() if chave.startswith(k)), (.5, .4, .3))
        mat.use_nodes = True
        b = mat.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (*cor, 1)
        b.inputs["Roughness"].default_value = 1
    return mat


pecas = {}
def peca(asset):
    if asset not in pecas:
        pasta, arq = asset.rsplit("/", 1) if "/" in asset else ("", asset)
        antes = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=str(PASTAS[pasta] / f"{arq}.fbx"))
        novos = [o for o in bpy.data.objects if o not in antes]
        pecas[asset] = []
        for o in novos:
            if o.type == "MESH":
                malha = o.data.copy(); malha.transform(o.matrix_world)
                for k, mt in enumerate(malha.materials): malha.materials[k] = material(mt.name)
                if "toldo" in asset:                             # a lona tem frente e verso no mesmo lugar, o que vira grão no Cycles
                    bm = bmesh.new(); bm.from_mesh(malha); vistos, sobra = set(), []
                    for face in bm.faces:
                        meio = tuple(round(c, 3) for c in face.calc_center_median()); (sobra.append(face) if meio in vistos else vistos.add(meio))
                    bmesh.ops.delete(bm, geom=sobra, context="FACES"); bm.to_mesh(malha); bm.free()
                pecas[asset].append(malha)
        for o in novos: bpy.data.objects.remove(o)
    return pecas[asset]


fora, vazio = 0, .02
W, D = m["width"], m["depth"]
ESTRUTURA = ("parede", "piso", "agua", "cunhal", "embasamento", "cumeeira", "caixilho", "peitoril", "empena", "divisoria", "chamine", "batente", "guarnicao", "soleira", "porta", "lanterna")
for i in m["instances"]:
    pasta, arq = i["asset"].rsplit("/", 1) if "/" in i["asset"] else ("", i["asset"])
    externo = i["x"] < -vazio or i["y"] < -vazio or i["x"] > W + vazio or i["y"] > D + vazio
    if not (externo or (i["group"] in GRUPOS if "group" in i else arq.startswith(ESTRUTURA))): continue        # móveis ficam de fora
    if pasta not in PASTAS or not (PASTAS[pasta] / f"{arq}.fbx").exists(): fora += 1; continue
    t = Matrix.Translation((i["x"], i["y"], i["z"])) @ Matrix.Rotation(math.radians(i["yaw"]), 4, "Z") @ Matrix.Diagonal((i.get("sx", 1), i.get("sy", 1), i.get("sz", 1), 1))
    for malha in peca(i["asset"]):
        o = bpy.data.objects.new(i["asset"], malha); o.matrix_world = t; cena.collection.objects.link(o)

# Parede externa em peça única por face: a pintura inteira num UV só, com vãos de janela e porta e reboco recuado nas falhas.
img = bpy.data.images.load(str(SAIDA / f"{nome}.png"))
mat = bpy.data.materials.new("Pintura"); mat.use_nodes = True
tex = mat.node_tree.nodes.new("ShaderNodeTexImage"); tex.image = img; tex.interpolation = "Closest"
b = mat.node_tree.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = 1
mat.node_tree.links.new(tex.outputs["Color"], b.inputs["Base Color"])
triangulos = 0
for face, plano in ler_faces(casa, np.random.default_rng(0)).items():
    origem, eixo, normal = Vector((*plano.origem, 0)), Vector((*plano.eixo, 0)), Vector((plano.eixo[1], -plano.eixo[0], 0))
    f = dados["faces"][face]; P = dados["px_por_metro"]; w, h = f["w"], f["h"]; L = f["metros"]
    vaos = [(u - .45, u + .45, z, z + 1.0) for u, z in plano.sineiras] + [(u - meia, u + meia, 0, alto) for u, meia, alto in plano.vaos]
    for i in m["instances"]:
        a, giro = i["asset"].split("/")[-1], round(i["yaw"]) % 360
        u, fora_do_plano = plano.medir(i["x"], i["y"])
        if a in ("caixilho", "batente") and giro == plano.giro and abs(fora_do_plano) < .4 and 0 < u < L:
            meia, alt = (.45, 1.0) if a == "caixilho" else (.55, 2.15)
            vaos.append((u - meia, u + meia, i["z"], i["z"] + alt))
    falha = [[False] * w for _ in range(h)]
    for grupo in dados["relevo"][face]:
        for lin, a, c in grupo: falha[lin][a:c] = [True] * (c - a)
    verts, quads, uvs = [], [], []
    def quad(u0, u1, z0, z1, prof, corte=None):
        base = len(verts)
        pts = [(u0, z0), (u1, z0), (u1, z1), (u0, z1)] if corte is None else corte
        for u, z in pts: verts.append(origem + eixo * u + Vector((0, 0, z)) + normal * prof)
        quads.append(tuple(range(base, base + len(pts))))
        uvs.extend(((f["x"] + u * P) / dados["tamanho"][0], 1 - (f["y"] + h - (z - plano.base) * P) / dados["tamanho"][1]) for u, z in pts)
    abertos = {}
    def fechar(k, z1): u0, u1, prof = k; quad(u0, u1, abertos.pop(k), z1, prof)
    topo, chao = plano.alto, plano.base
    cortes_z = sorted({float(chao), topo, *(chao + j / P for j in range(int((topo - chao) * P) + 1)), *(v for a in vaos for v in a[2:] if v < topo)})
    for z0, z1 in zip(cortes_z, cortes_z[1:]):
        lin = min(h - 1, max(0, int(h - ((z0 + z1) / 2 - chao) * P))); marcas = {0.0, L}
        marcas |= {c / P for c in range(1, w) if falha[lin][c] != falha[lin][c - 1]}
        livres = [a for a in vaos if a[2] <= (z0 + z1) / 2 < a[3]]
        marcas |= {v for a in livres for v in a[:2]}
        faixas = []
        for u0, u1 in zip(sorted(marcas), sorted(marcas)[1:]):
            meio = (u0 + u1) / 2
            if any(a[0] < meio < a[1] for a in livres): continue
            faixas.append((round(u0, 4), round(u1, 4), .002 if falha[lin][min(w - 1, int(meio * P))] else RELEVO))
        for k in [k for k in abertos if k not in faixas]: fechar(k, z0)
        for k in faixas: abertos.setdefault(k, z0)
    for k in list(abertos): fechar(k, topo)
    if plano.empena: quad(0, 0, 0, 0, RELEVO, [(0, topo), (L, topo), (L / 2, topo + L / 2 * CAIMENTO)])
    malha = bpy.data.meshes.new("Parede " + face); malha.from_pydata(verts, [], quads); uv = malha.uv_layers.new()
    for l in malha.loops: uv.data[l.index].uv = uvs[l.vertex_index]
    malha.materials.append(mat); o = bpy.data.objects.new(malha.name, malha); cena.collection.objects.link(o)
    s = o.modifiers.new("espessura", "SOLIDIFY"); s.thickness = .010; s.offset = -1
    triangulos += sum(len(p) - 2 for p in quads)

chao = bpy.data.meshes.new("chao"); chao.from_pydata([(-30, -30, -.36), (30, -30, -.36), (30, 30, -.36), (-30, 30, -.36)], [], [(0, 1, 2, 3)])
CORES["chao"] = (.30, .25, .14); chao.materials.append(material("chao")); cena.collection.objects.link(bpy.data.objects.new("chao", chao))
cam = bpy.data.cameras.new("cam"); oc = bpy.data.objects.new("cam", cam); cena.collection.objects.link(oc); cena.camera = oc
cam.type = "ORTHO"; lado = -1 if casa["giro"] == 0 else 1; dire = Vector((lado, -1, 0)).normalized() * math.cos(math.radians(35.264)) + Vector((0, 0, math.sin(math.radians(35.264))))
alvo, escala, tam = (Vector((W / 2, D / 2, 3.0 if casa["andares"] == 2 else 1.6)), 11.4, (760, 800)) if vista == "exploracao" else (Vector((0 if lado < 0 else W, 1.0, 2.0)), 5.2, (1280, 900))
if casa["volumes"] and vista == "exploracao":
    alvo, escala = {"Igreja": (Vector((5.6, 4.6, 3.4)), 21.5), "Salao": (Vector((W / 2, D / 2, 1.5)), 14.6), "Armazem": (Vector((W / 2, D / 2, 1.7)), 13.4)}.get(nome, (Vector((W / 2, D / 2, 1.6)), 11.0))
oc.location = alvo + dire * 40; oc.rotation_euler = (-dire).to_track_quat("-Z", "Y").to_euler(); cam.ortho_scale = escala; cam.clip_end = 200
for giro, forca, cor in (((52, 0, -72 if casa["giro"] == 0 else 18), 3.4, (1, .93, .82)),):
    s = bpy.data.lights.new("sol", "SUN"); s.energy = forca; s.color = cor; s.angle = .01; o = bpy.data.objects.new("sol", s); o.rotation_euler = [math.radians(a) for a in giro]; cena.collection.objects.link(o)
mundo = bpy.data.worlds.new("ceu"); mundo.use_nodes = True; mundo.node_tree.nodes["Background"].inputs[0].default_value = (.55, .65, .80, 1); mundo.node_tree.nodes["Background"].inputs[1].default_value = .75; cena.world = mundo
cena.render.engine = "CYCLES"; cena.cycles.samples = 14; cena.render.threads_mode = "FIXED"; cena.render.threads = int(os.environ.get("NUCLEOS", "4")); cena.cycles.use_denoising = False; cena.cycles.max_bounces = 2; cena.view_settings.view_transform = "Standard"
cena.render.resolution_x, cena.render.resolution_y = tam; cena.render.image_settings.file_format = "JPEG"; cena.render.filepath = str(SAIDA / f"{nome}-Blender-{vista}.jpg")
bpy.ops.render.render(write_still=True)
print("triângulos da parede externa:", triangulos, "| peças sem FBX:", fora)
