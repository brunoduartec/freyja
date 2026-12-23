"""Confere os FBX exportados contra lances.json e o terreno rebaixado.

blender -b --factory-startup --python Source/Blender/Escadas/verificar.py -- [pasta dos FBX] [id ...]
livre: vão entre as muretas (bordas) · degrau: maior |pedra - rampa| · chão: menor folga da pedra pisável sobre o terreno
base: maior vão entre o fundo da pedra e o terreno (tem de ser <= 0) · patamar: maior desnível contra a ponta do lance
"""
import bpy, sys
from pathlib import Path
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI))
from terreno import DADOS, carregar, dentro, eixos

arg = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
FBX = Path(arg[0]) if arg else AQUI.parents[2]/"Freyja/Assets/_Project/Art/Environment/Escadas"
T = carregar()


def le(nome):                           # vértices no referencial do Sculta: x à direita, y para o alto, z acima do pé
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=str(FBX/(nome+".fbx")))
    o = next(o for o in bpy.data.objects if o.type == "MESH")
    o.data.calc_loop_triangles()
    V = [o.matrix_world@v.co for v in o.data.vertices]
    return np.array([(-v.x, -v.y, v.z) for v in V]), [tuple(t.vertices) for t in o.data.loop_triangles]


def junta(malhas):
    V, F, n = [], [], 0
    for v, f in malhas:
        V += v.tolist(); F += [tuple(i+n for i in t) for t in f]; n += len(v)
    return BVHTree.FromPolygons(V, F)


def raio(bvh, x, s, cima, e=.03):       # 9 raios a 3 cm, para não cair nas juntas
    zs = []
    for dx in (-e, 0, e):
        for ds in (-e, 0, e):
            h = bvh.ray_cast(Vector((x+dx, s+ds, -60 if cima else 60)), Vector((0, 0, 1 if cima else -1)))[0]
            if h: zs.append(h.z)
    if cima and len(zs) < 9: return None          # beirada: só conta o que está inteiro sobre a pedra
    return (min(zs) if cima else max(zs)) if zs else None


for d in DADOS["lances"]:
    i = d["id"]
    if arg[1:] and i not in arg[1:]: continue
    a, u, r, L = eixos(d); y0, sobe, meia = d["pe"][1], d["topo"][1]-d["pe"][1], d["largura"]/2
    vila, h = d["tipo"] == "vila", sobe/d["espelhos"]
    chao = lambda x, s: float(T.altura(*(a+r*x+u*s)))-y0
    loc = lambda p: (float((np.array(p)-a)@r), float((np.array(p)-a)@u))
    pats = [p for p in DADOS["patamares"] if i in p["lances"]]
    nomes = ["Escada_"+i]+(["Mureta_"+i] if vila else [])
    nomes += ["Patamar_"+p["id"] for p in pats if p["lances"][0] == i]
    malhas = {n: le(n) for n in nomes}
    extra = []
    for p in pats:                      # patamar dividido: a peça está no referencial do outro lance
        if p["lances"][0] == i: continue
        o = next(x for x in DADOS["lances"] if x["id"] == p["lances"][0]); oa, ou, orr, _ = eixos(o)
        v, f = le("Patamar_"+p["id"])
        w = oa+np.outer(v[:, 0], orr)+np.outer(v[:, 1], ou)
        extra.append((np.column_stack([(w-a)@r, (w-a)@u, v[:, 2]+o["pe"][1]-y0]), f))
    if i == DADOS["degrau_solto"]["lance"]:     # medido no encaixe, como fica depois do conserto
        v, f = le("Degrau_Solto"); c = DADOS["degrau_solto"]["encaixe"]; x, s = loc((c[0], c[2]))
        malhas["Degrau_Solto"] = (v+[x, s, c[1]-y0], f)
    tudo = junta(list(malhas.values())+extra)

    # largura livre: nada acima do degrau dentro do vão
    if vila:
        v = malhas["Mureta_"+i][0]
        m = (v[:, 1] > .02) & (v[:, 1] < L-.02) & (v[:, 2] > sobe*v[:, 1]/L-.3)
        livre = 2*np.abs(v[m, 0]).min()
    else:
        v = malhas["Escada_"+i][0]
        m = (v[:, 1] > .02) & (v[:, 1] < L-.02) & (v[:, 2] > sobe*v[:, 1]/L+h/2+.02) & (np.abs(v[:, 0]) > .2)
        livre = 2*np.abs(v[m, 0]).min()

    degrau, folga, pior = 0, 9, None
    for s in np.arange(.03, L-.02, .045):
        for x in np.linspace(-meia+.06, meia-.06, 17):
            z = raio(tudo, x, s, False, .015)
            if z is None: degrau = 9; continue
            degrau = max(degrau, abs(z-sobe*s/L))
            if z-chao(x, s) < folga: folga, pior = z-chao(x, s), ("lance", round(float(x), 2), round(float(s), 2))

    base = -9
    lim = meia+d["mureta"]
    V = np.concatenate([v for n, (v, f) in malhas.items() if n != "Degrau_Solto"])
    corpo = junta([m for n, m in malhas.items() if n != "Degrau_Solto"])
    for s in np.arange(V[:, 1].min(), V[:, 1].max(), .11):
        for x in np.arange(V[:, 0].min(), V[:, 0].max(), .09):
            z = raio(corpo, x, s, True)
            if z is not None and z-chao(x, s) > base: base, onde = z-chao(x, s), (round(float(x), 2), round(float(s), 2), round(float(z), 2))

    nivel = 0
    for p in pats:
        ct = [loc(q) for q in p["contorno"]]; y = p["y"]-y0
        lat = p.get("lateral")
        if lat and lat["lance"] == i: continue          # saída lateral: fica no nível de um degrau do meio
        if lat:                                         # sem a faixa de transição, que tem degraus de propósito
            pa, pb = np.array(ct[lat["aresta"]]), np.array(ct[(lat["aresta"]+1) % len(ct)])
            nn = np.array([(pb-pa)[1], -(pb-pa)[0]])/np.linalg.norm(pb-pa)
            ct = [tuple(np.array(q)-nn*(lat["faixa"]+.05)) if k in (lat["aresta"], (lat["aresta"]+1) % len(ct)) else q for k, q in enumerate(ct)]
        assert abs(y) < .012 or abs(y-sobe) < .012, (i, p["id"], "cota do patamar")
        meu = junta([malhas["Patamar_"+p["id"]]] if "Patamar_"+p["id"] in malhas else extra)
        lo, hi = np.min(ct, 0), np.max(ct, 0)
        for s in np.arange(lo[1], hi[1], .09):
            for x in np.arange(lo[0], hi[0], .09):
                if not all(dentro(x+dx, s+ds, ct) for dx in (-.08, .08) for ds in (-.08, .08)): continue
                z = raio(meu, x, s, False)
                if z is None: nivel = 9; continue
                nivel = max(nivel, abs(z-y))
                if z-chao(x, s) < folga: folga, pior = z-chao(x, s), (p["id"], round(float(x), 2), round(float(s), 2))
    if base > .0: print("   base no ar em (x, s, z)", onde)
    if folga < 0: print("   terreno acima da pedra em", pior)
    tris = {n: len(f) for n, (v, f) in malhas.items()}
    print(f"RESULTADO {i:16} livre {livre:.3f} degrau {degrau:.3f} chão {folga:.3f} base {base:.3f} patamar {nivel:.3f} "
          f"lance {sum(t for n, t in tris.items() if not n.startswith('Patamar'))} patamares {[t for n, t in tris.items() if n.startswith('Patamar')]}")
