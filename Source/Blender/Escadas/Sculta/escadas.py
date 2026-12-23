"""Escadas de pedra da spec 238: lances.json -> Pipe/*.pipe, da família do mirante, sobre o terreno já rebaixado.

python3 Source/Blender/Escadas/Sculta/escadas.py [id ...]
npx -y sculta-3d@0.4.7 eval --scene --out output/Escadas238/GLB/X.glb Source/Blender/Escadas/Sculta/Pipe/X.pipe
Referencial de cada lance: origem no pé, +Y para o alto, +X à direita de quem sobe, Z zero na cota do pé.
"""
import json, sys
from math import atan2, ceil, degrees, sin
from pathlib import Path
from random import Random
import numpy as np

AQUI = Path(__file__).resolve().parent
sys.path[:0] = [str(AQUI.parent), str(AQUI.parents[1]/"Mirante/Sculta")]
import mirante
from mirante import Peca, bloco, f, limpa, perfil, prisma, recorta
from terreno import DADOS, alarga, carregar, dentro, eixos

mirante.PIPE = AQUI/"Pipe"; mirante.PIPE.mkdir(exist_ok=True)
T = carregar()
CAMINHOS = json.loads((AQUI.parents[3]/"specs/174-terreno-ilha-v3/layout.json").read_text())["caminhos"]
LIMPAS = ["Pedra_Media","Pedra_Quente","Pedra_Media","Pedra_Escura","Pedra_Clara","Pedra_Quente","Pedra_Quente","Pedra_Media","Pedra_Clara"]
MUROS = json.loads((AQUI.parent/"muros.json").read_text())    # onde já há muro, ele segura a terra
ESP, W = .24, .30                       # espessura do degrau, largura da mureta


class Lance:
    def __init__(self, d):
        self.d, self.id, self.vila = d, d["id"], d["tipo"] == "vila"
        self.a, self.u, self.r, self.L = eixos(d)
        self.y0, self.N = d["pe"][1], d["espelhos"]
        self.sobe = d["topo"][1]-self.y0
        self.h, self.run, self.meia = self.sobe/self.N, self.L/self.N, d["largura"]/2
        self.rnd = Random(d["semente"])
        self.pats = [p for p in DADOS["patamares"] if self.id == p["lances"][0]]
        self.livre_pe = not self.coberto(0); self.livre_topo = not self.coberto(self.L)

    def coberto(self, s):               # a ponta encosta num patamar?
        q = self.a+self.u*(s+(.05 if s else -.05))
        return any(self.id in p["lances"] and bool(dentro(q[0], q[1], p["contorno"])) for p in DADOS["patamares"])

    def rampa(self, s): return self.sobe*s/self.L
    def nariz(self, s): return self.rampa(s)+self.h/2
    def mundo(self, x, s): return self.a+self.r*x+self.u*s
    def local(self, p): v = np.array(p)-self.a; return (float(v@self.r), float(v@self.u))

    def chao(self, x, s):               # relativo ao pé, com o rebaixo
        p = self.a+np.multiply.outer(x, self.r)+np.multiply.outer(s, self.u)
        return T.altura(p[..., 0], p[..., 1])-self.y0

    def cor(self, x, s):                # manchas de musgo que crescem com o desgaste
        m, k = self.d["musgo"], self.d["semente"]
        mancha = .5+.5*sin(x*2.3+k+1.7*sin(s*1.1))*sin(s*1.9+k*.7)
        if self.rnd.random() < m*(.15+.95*mancha**2): return "Pedra_Musgo"
        return self.rnd.choice(LIMPAS)


def salvar(p):
    if p.partes: p.salvar()


def gira(e, origem, ang): return f"{e} | rot(0,0,{f(float(ang))}) | move{f((float(origem[0]), float(origem[1]), 0.))}"


def ha_muro(q, folga=.35):
    for muro in MUROS["muros"]:
        for t in muro["trechos"]:
            a, b = np.array(t["inicio"], float), np.array(t["fim"], float)
            k = np.clip((q-a)@(b-a)/((b-a)@(b-a)), 0, 1)
            if np.linalg.norm(q-a-k*(b-a)) < MUROS["espessura"]/2+folga: return True
    return False


# ---------------------------------------------------------------- mureta: face interna em P0->P1, pedra para a direita
def mureta(l, p, col, nome, P0, P1, nariz, teto=99):
    P0, P1 = np.array(P0), np.array(P1); C = float(np.linalg.norm(P1-P0))
    if C < .5: return
    d = (P1-P0)/C; n = np.array([d[1], -d[0]]); ang = degrees(atan2(-d[0], d[1])); rnd = l.rnd

    def amostra(t, offs, janela):
        ts = np.clip(np.linspace(t-janela, t+janela, 7), 0, C)
        pts = P0+np.multiply.outer(ts, d)[:, None, :]+np.multiply.outer(np.array(offs), n)[None, :, :]
        return l.chao(pts[..., 0], pts[..., 1])
    def topo(t):
        if ha_muro(l.mundo(*(P0+d*t+n*(W+.15)))): return nariz(t)+.26
        return max(nariz(t)+.26, min(float(amostra(t, (W+.05, W+.17, W+.3), .3).max())+.10, nariz(t)+teto))
    base = lambda t: min(float(amostra(t, (0, .15, W, W+.05), .3).min())-.12, nariz(t)-.45)
    visto = lambda t: max(base(t), min(float(amostra(t, (W, W+.05), .25).min())-.04, nariz(t)-.35))

    ts = [0.]
    while C-ts[-1] > .80: ts.append(ts[-1]+rnd.uniform(.50, .66))
    ts.append(C)
    for i, (a, b) in enumerate(zip(ts, ts[1:])):
        j = rnd.uniform(-.012, .012)
        Ta, Tb, Va, Vb, Ba, Bb = topo(a)+j, topo(b)+j, visto(a), visto(b), base(a), base(b)
        a, b = a+.007, b-.007
        def fiada(q, x0, x1, chanfro=" | bevel(all,.016,segs=1)"):
            e = perfil(q, x0, x1)+chanfro
            return gira(e, P0, ang)
        x = a, b
        cap = .34
        p.add(f"{nome}_capa_{i}", fiada([(a, Ta-cap), (b, Tb-cap), (b, Tb), (a, Ta)], 0, W), l.cor(i*.5, a))
        Ha, Hb = max(Ta-cap-Va, 0), max(Tb-cap-Vb, 0)
        k = int(ceil(max(Ha, Hb)/.46)) if max(Ha, Hb) > .03 else 0
        for c in range(k):
            q = [(a, Ta-cap-Ha*(c+1)/k+.004), (b, Tb-cap-Hb*(c+1)/k+.004), (b, Tb-cap-Hb*c/k-.004), (a, Ta-cap-Ha*c/k-.004)]
            p.add(f"{nome}_base{c}_{i}", fiada(q, .018, W-.018), l.cor(c, a+c))
        za, zb = min(Ta-cap, Va), min(Tb-cap, Vb)
        if za-Ba > .02 or zb-Bb > .02:
            p.add(f"{nome}_enterrada_{i}", fiada([(a, min(Ba, za-.02)), (b, min(Bb, zb-.02)), (b, zb), (a, za)], .03, W-.03, ""), "Pedra_Escura")
    for i, t in enumerate((.19, C-.19)):
        z0, z1 = base(t)-.05, topo(t)+.07
        e = bloco((.36, .38, z1-z0), (.18, t, z0), None, .022)
        p.add(f"{nome}_arranque_{i}", gira(e, P0, ang), "Pedra_Quente" if rnd.random() > l.d["musgo"]*.6 else "Pedra_Musgo")
    tc = np.linspace(0, C, max(2, int(C/.4)+1))
    q = [(t, topo(t)+.65) for t in tc]+[(t, nariz(t)-1.0) for t in tc[::-1]]
    col.add(nome, gira(perfil(q, 0, W), P0, ang), "Colisao")


# ---------------------------------------------------------------- degraus
def degraus_vila(l, p, solto):
    rnd, irr, m = l.rnd, l.d["irregular"], l.meia
    for k in range(1, l.N+1):
        s0, s1 = (k-1)*l.run, k*l.run+.10
        topo = (k-.5)*l.h+rnd.uniform(-.011, .006)*(.35+.65*irr)
        n = 2 if (k+l.d["semente"]) % (3 if irr < .5 else 4) == 0 else 3
        cortes = [-m]+[-m+2*m*(j+rnd.uniform(-.12-.08*irr, .12+.08*irr))/n for j in range(1, n)]+[m]
        if solto and k == 1: cortes = [-m, -.62+rnd.uniform(-.08, .08), .45, m]
        for j, (x0, x1) in enumerate(zip(cortes, cortes[1:])):
            x0, x1 = x0+(.007 if j else 0), x1-(.007 if x1 < m else 0)
            g = lambda: rnd.uniform(-1, 1)*(.004+.022*irr)
            f0, f1 = s0+g()*(k > 1), s0+g()*(k > 1)
            meio = (x0+x1)/2
            if solto and k == 1 and x1 == m:        # a pedra que Ivo conserta: peça própria, com origem no centro
                sp = Peca("Degrau_Solto"); w, fundo = (x1-x0)/2, (s1-s0)/2
                sp.add("pedra", prisma([(-w, -fundo), (w, -fundo), (w, fundo), (-w, fundo)], -ESP/2, ESP/2, .016), "Pedra_Quente")
                sp.salvar(); continue
            p.add(f"degrau_{k:02}_{j}", prisma([(x0, f0), (x1, f1), (x1, s1+g()), (x0, s1+g())], topo-ESP, topo, .016), l.cor(meio, s0))
        if rnd.random() < max(0, l.d["musgo"]-.2):   # tufos rentes à mureta, no fundo do piso
            for i in range(rnd.randint(1, 3)):
                w, lado = rnd.uniform(.07, .24), rnd.choice((-1, 1))
                p.add(f"tufo_{k:02}_{i}", bloco((w, rnd.uniform(.05, .11), .012), (lado*(m-w/2-rnd.uniform(0, .18)), s0+l.run-rnd.uniform(.02, .09), topo-.004), (0, 0, rnd.uniform(-15, 15))), "Junta_Musgo")


def degraus_trilha(l, p):
    rnd, irr, m = l.rnd, l.d["irregular"], l.meia
    for k in range(1, l.N+1):
        s0 = (k-1)*l.run; s1 = s0+l.run+.10
        topo = (k-.5)*l.h+rnd.uniform(-.011, .006)
        b = m+.03
        cortes = [-b, b] if rnd.random() < .45 else [-b, rnd.uniform(-.16, .16), b]
        if m > .5: cortes = [-b, -b/3+rnd.uniform(-.09, .09), b/3+rnd.uniform(-.09, .09), b]
        for j, (x0, x1) in enumerate(zip(cortes, cortes[1:])):
            x0, x1 = x0+.008, x1-.008
            g = lambda a=.022: rnd.uniform(-a, a)*irr
            pts = [(x0, s0+g()), ((x0+x1)/2+g(.08), s0-abs(g(.018))), (x1, s0+g()), (x1+g(.03), s1+g()), (x0+g(.03), s1+g())]
            p.add(f"degrau_{k:02}_{j}", prisma(pts, topo-ESP, topo, .018), l.cor((x0+x1)/2, s0))
        for lado in (-1, 1):                        # borda baixa: até 10 cm acima do degrau
            w = rnd.uniform(.14, .22); a, b = s0+rnd.uniform(-.02, .02), s0+l.run+rnd.uniform(.0, .05)
            pts = [(m+rnd.uniform(0, .02), a), (m+w*rnd.uniform(.75, 1), a+rnd.uniform(0, .06)), (m+w, (a+b)/2+rnd.uniform(-.05, .05)),
                   (m+w*rnd.uniform(.7, 1), b), (m+rnd.uniform(0, .02), b)]
            pts = [(lado*x, s) for x, s in pts][::lado]
            z = topo+rnd.uniform(.035, .075)
            fundo = min(float(l.chao(np.array([lado*(m+x) for x in (0, .1, .22)])[:, None], np.linspace(a, b, 3)[None, :]).min())-.10, z-.28)
            cor = l.cor(lado*.5, s0)
            if z-fundo > .55:                       # beira de barranco: segunda fiada
                p.add(f"borda_{k:02}_{'ed'[lado > 0]}_b", prisma(pts, fundo, z-.32, .02), l.cor(lado, s0+1))
                fundo = z-.31
            p.add(f"borda_{k:02}_{'ed'[lado > 0]}", prisma(pts, fundo, z, .028), cor)


def nucleo(l, p):
    x = l.meia+(.04 if l.vila else .12); lat = np.linspace(-l.meia-l.d["mureta"], l.meia+l.d["mureta"], 9)
    ss = np.linspace(.015, l.L, max(3, int(l.L/.3)+1))
    topo = [l.rampa(s)-l.h/2-.03 for s in ss]
    fundo = [min(float(l.chao(lat, np.full(9, s+d)).min() if d == 0 else l.chao(lat, np.full(9, np.clip(s+d, 0, l.L))).min()) for d in (-.3, -.15, 0, .15, .3))-.15 for s in ss]
    fundo = [min(a, b-.3) for a, b in zip(fundo, topo)]
    p.add("nucleo", perfil([(s, z) for s, z in zip(ss, topo)]+[(s, z) for s, z in zip(ss[::-1], fundo[::-1])], -x, x), "Junta_Musgo")


def soleira(l, p):                      # ponta de cima sem patamar: a última pedra fica rente ao chão
    rnd = l.rnd; x = [-l.meia, rnd.uniform(-.3, .3)*l.meia, l.meia]
    for j, (a, b) in enumerate(zip(x, x[1:])):
        z = l.sobe-.006+rnd.uniform(-.005, .004)
        g = lambda: rnd.uniform(-.03, .03)*l.d["irregular"]
        fundo = min(float(l.chao(np.linspace(a, b, 3)[:, None], np.linspace(l.L, l.L+.57, 3)[None, :]).min())-.2, z-.5)     # funda: nas pontas o terreno cai logo ao lado
        p.add(f"soleira_{j}", prisma([(a+.007, l.L), (b-.007, l.L), (b-.007, l.L+.55+g()), (a+.007, l.L+.55+g())], fundo, z, .016), l.cor(a, l.L))


# ---------------------------------------------------------------- patamar
def arestas(poly):
    for i, a in enumerate(poly):
        a, b = np.array(a), np.array(poly[(i+1) % len(poly)])
        d = (b-a)/np.linalg.norm(b-a)
        yield a, b, d, np.array([d[1], -d[0]])          # normal para fora (contorno anti-horário)


def encolhe(poly, m):
    out = list(poly)
    for a, _, _, n in arestas(poly): out = recorta(out, n, float(n@a)-m)
    return out


def lajes(borda, rnd, junta=.03):
    lo, hi = np.min(borda, 0), np.max(borda, 0); P = np.array(borda)
    area = .5*abs(np.dot(P[:, 0], np.roll(P[:, 1], 1))-np.dot(P[:, 1], np.roll(P[:, 0], 1)))
    n = max(2, int(area/.30)); pts = []
    while len(pts) < n:
        q = (rnd.uniform(lo[0], hi[0]), rnd.uniform(lo[1], hi[1]))
        if dentro(q[0], q[1], borda): pts.append(q)
    def celula(i, folga):
        poly = borda
        for j, q in enumerate(pts):
            if i == j or not poly: continue
            dx, dy = q[0]-pts[i][0], q[1]-pts[i][1]; C = (dx*dx+dy*dy)**.5
            poly = recorta(poly, (dx/C, dy/C), ((q[0]**2+q[1]**2-pts[i][0]**2-pts[i][1]**2)/2)/C-folga)
        return poly
    for _ in range(3):
        pts = [tuple(np.mean(celula(i, 0), 0)) for i in range(n)]
    return [limpa(celula(i, junta/2), .06) for i in range(n)]


def patamar(l, pat, muro, col_muro, col):
    nome = "Patamar_"+pat["id"]; p = Peca(nome); rnd = l.rnd; Y = pat["y"]-l.y0
    poly = [l.local(q) for q in pat["contorno"]]
    lat, faixas = pat.get("lateral"), []
    chao = lambda pts: T.altura(*(l.a+np.outer(pts[:, 0], l.r)+np.outer(pts[:, 1], l.u)).T)-l.y0
    if lat:                             # degraus baixos entre a rampa vizinha (inclinada) e a laje (plana)
        inteiro = list(arestas(poly)); a, _, d, n = inteiro[lat["aresta"]]
        for t0, t1, dz in lat["degraus"]:
            q = [a+d*t0, a+d*t1, a+d*t1-n*lat["faixa"], a+d*t0-n*lat["faixa"]]
            q = [tuple(map(float, v)) for v in q]
            for a2, _, _, n2 in inteiro: q = recorta(q, n2, float(n2@a2))
            faixas.append((q, Y+dz))
        poly = recorta(poly, n, float(n@a)-lat["faixa"]-.007)
        for i, (q, z) in enumerate(faixas):
            p.add(f"faixa_{i}", prisma(q, min(float(chao(np.array(q)).min())-.1, z-.3), z, .018), l.cor(i, q[0][1]))
    lados = list(arestas(poly))
    for i, (a, b, d, n) in enumerate(lados):
        C = float(np.linalg.norm(b-a)); faixa = poly
        faixa = recorta(faixa, -n, .26-float(n@a))                       # 26 cm para dentro da aresta
        for vizinho in (lados[i-1], lados[(i+1) % len(lados)]):          # meia-esquadria nas quinas
            av, nv = vizinho[0], vizinho[3]; m = n-nv; k = np.linalg.norm(m)
            if k > 1e-6: faixa = recorta(faixa, -m/k, -(float(n@a)-float(nv@av))/k)
        ts = [0.]
        while C-ts[-1] > .85: ts.append(ts[-1]+rnd.uniform(.52, .74))
        ts.append(C)
        for j, (t0, t1) in enumerate(zip(ts, ts[1:])):
            q = faixa
            if j: q = recorta(q, -d, -float(d@a)-t0-.007)
            if j < len(ts)-2: q = recorta(q, d, float(d@a)+t1-.007)
            q = limpa(q, .03)
            if len(q) < 3: continue
            fora = a+np.outer(np.linspace(t0, t1, 4), d)+n*.07
            fundo = float(chao(fora).min())-.08
            z, k = Y+rnd.uniform(-.007, .003), 0
            while k == 0 or z > fundo:
                alto = .28 if k < 3 else max(z-fundo, .28)
                e = f"extrude2d({f([tuple(map(float, v)) for v in q])},{f(float(z-alto+.012))},{f(float(z))}) | bevel({'all' if k else 'top_rim'},.018,segs=1)"
                p.add(f"borda_{i}_{j}_{k}", e, l.cor(a[0]+t0, a[1])); z -= alto; k += 1
    # beirada alta sobre o caminho: até dois degraus baixos, sob a saia inclinada da colisão
    desce = 0
    aneis = [poly]+[alarga(poly, .18*k) for k in (1, 2)]
    for i, (a, b, d, n) in enumerate(lados):
        fora = a+np.outer(np.linspace(0, float(np.linalg.norm(b-a)), 6), d)+n*.36
        queda = Y-float(np.median(chao(fora)))
        if lat or queda < .3 or abs(Y) > .02: continue          # só no patamar do pé
        j = (i+1) % len(poly)
        for k in range(1, 3 if queda >= .48 else 2):
            q = [tuple(map(float, v)) for v in (aneis[k-1][i], aneis[k][i], aneis[k][j], aneis[k-1][j])]
            z = Y-.16*k
            p.add(f"pe_{i}_{k}", prisma(q, min(float(chao(fora).min())-.1, z-.2), z, .018), l.cor(a[0]+k, a[1]))
            desce = max(desce, k)
    miolo = encolhe(poly, .27)
    for i, q in enumerate(lajes(miolo, rnd)):
        if len(q) >= 3: p.add(f"laje_{i:02}", prisma(q, Y-.14, Y+rnd.uniform(-.008, .003), .014), l.cor(q[0][0], q[0][1]))
    grade = np.array([(x, y) for x in np.arange(-6, l.L+6, .25) for y in np.arange(-6, l.L+6, .25) if dentro(x, y, poly)])
    fundo = min(float(chao(grade).min())-.15, Y-.35)
    p.add("nucleo", prisma(encolhe(poly, .08), fundo, Y-.05), "Junta_Musgo")
    p.salvar()

    # colisão: laje plana com saia inclinada, para subir a partir do chão sem ressalto
    topo = poly
    if abs(Y-l.sobe) < .02:      # no alto a rampa recuada avança sobre o patamar: a laje começa onde as duas se encontram
        incl = l.sobe/l.L; topo = recorta(poly, (0., -1.), -(l.L+(.03+.3*((1+incl**2)**.5-1))/incl))
    fora = alarga(topo, .36 if desce > 1 else .30)
    g = lambda pts: [tuple(map(float, v)) for v in pts]
    col.add("patamar_"+pat["id"], f"loft({f([(float(Y-.8), g(fora)), (float(Y-(.32 if desce > 1 else .25)), g(fora)), (float(Y), g(topo))])})", "Colisao")

    for i, (q, z) in enumerate(faixas): col.add(f"faixa_{i}", prisma(q, Y-.8, z), "Colisao")
    if lat: return

    # arrimo nas beiradas em que o barranco passa do piso e não há lance nem caminho
    ligados = [Lance(x) for x in DADOS["lances"] if x["id"] in pat["lances"]]
    for i, (a, b, d, n) in enumerate(lados):
        meio = (a+b)/2; q = l.mundo(*(meio+n*.75))
        if float(chao(np.array([meio+n*.75]))[0]) < Y+.45: continue
        if any(-.4 <= o.local(q)[1] <= o.L+.4 and abs(o.local(q)[0]) < o.meia+.45 for o in ligados): continue
        if perto_de_caminho(l.mundo(*meio)) or ha_muro(l.mundo(*(meio+n*.15))): continue
        mureta(l, muro, col_muro, f"arrimo_{pat['id']}_{i}", a, b, lambda t: Y, 1.2)     # baixo: a terra segue por cima


def perto_de_caminho(q, raio=1.0):
    for pts in CAMINHOS.values():
        for a, b in zip(pts, pts[1:]):
            a, b = np.array(a, float)+[400, 0], np.array(b, float)+[400, 0]
            t = np.clip((q-a)@(b-a)/((b-a)@(b-a)), 0, 1)
            if np.linalg.norm(q-a-t*(b-a)) < raio: return True
    return False


def abre(l, p, col, s0, s1, a, b):     # mureta esquerda com saída lateral entre a e b, com arranque dos dois lados
    fora = Peca("x")                    # gasta o sorteio da mureta inteira: o resto do lance fica como estava
    mureta(l, fora, fora, "x", (-l.meia, s1), (-l.meia, s0), lambda t: l.nariz(s1-t))
    rnd, l.rnd = l.rnd, Random(l.d["semente"]+100)
    mureta(l, p, col, "mureta_e", (-l.meia, a), (-l.meia, s0), lambda t: l.nariz(a-t))
    arranque(l, p, col, -1, b+.19, s1)
    l.rnd = rnd


def abre_dir(l, p, col, s0, s1, a, b):     # o mesmo do lado direito, com a mureta seguindo acima da saída
    rnd, l.rnd = l.rnd, Random(l.d["semente"]+100)
    mureta(l, p, col, "mureta_d", (l.meia, s0), (l.meia, a), lambda t: l.nariz(s0+t))
    mureta(l, p, col, "mureta_d_alta", (l.meia, b), (l.meia, s1), lambda t: l.nariz(b+t))
    arranque(l, p, col, 1, a-.19, a)
    l.rnd = rnd


def arranque(l, p, col, lado, s, ate):      # pilar que termina a mureta na beira da saída
    nome = "mureta_%s_arranque_%s" % (("d", "fim") if lado > 0 else ("e", "alto"))
    x = lado*(l.meia+.18); z0, z1 = float(l.chao(x, s))-.25, l.nariz(ate)+.33
    p.add(nome, bloco((.36, .38, z1-z0), (x, s, z0), None, .022), "Pedra_Musgo")
    col.add(nome, bloco((.30, .38, z1-z0+.55), (lado*(l.meia+.15), s, z0), None), "Colisao")


# ---------------------------------------------------------------- um lance completo
def gera(d):
    l = Lance(d)
    esc, mur = Peca("Escada_"+l.id), Peca("Mureta_"+l.id)
    col, colm = Peca("COL_Escada_"+l.id), Peca("COL_Mureta_"+l.id)
    nucleo(l, esc)
    if l.vila: degraus_vila(l, esc, l.id == DADOS["degrau_solto"]["lance"])
    else: degraus_trilha(l, esc)
    if l.livre_topo: soleira(l, esc)

    # rampa: reta do chão do pé ao chão do topo; segue 45 cm abaixo no pé e fica plana sob o que vem no alto
    incl = l.sobe/l.L; tras = .45/incl; m = l.meia+(.02 if l.vila else .16)
    fim = [(l.L+.45, l.sobe-.004)]+([(l.L+.8, l.sobe-.25)] if l.livre_topo else [])     # sem patamar, volta ao chão
    # a cápsula anda acima da rampa (skin 4 cm + raio 30 cm em plano inclinado): a rampa recua isso, sem criar ressalto
    rec = .03+.3*((1+incl**2)**.5-1)+d.get("recuo", 0)    # "recuo" centra a sola nos degraus mais irregulares
    q = [(-tras, -.45-rec), (0, -rec), (l.L, l.sobe-rec), (l.L+rec/incl, l.sobe)]+fim+[(fim[-1][0], l.sobe-.9), (-tras, -1.4)]
    col.add("rampa", perfil(q, -m, m), "Colisao")

    if l.vila:
        livre = d["livre"]
        for lado, (a0, a1) in (("e", livre["esq"]), ("d", livre["dir"])):
            s0, s1 = a0, l.L-a1
            if lado == "d" and "abertura_dir" in d: abre_dir(l, mur, colm, s0, s1, *d["abertura_dir"])
            elif lado == "d": mureta(l, mur, colm, "mureta_d", (l.meia, s0), (l.meia, s1), lambda t: l.nariz(s0+t))
            elif "abertura_esq" not in d: mureta(l, mur, colm, "mureta_e", (-l.meia, s1), (-l.meia, s0), lambda t: l.nariz(s1-t))
            else: abre(l, mur, colm, s0, s1, *d["abertura_esq"])
    for pat in l.pats: patamar(l, pat, mur, colm, col)
    for p in (esc, mur, col, colm): salvar(p)


if __name__ == "__main__":
    for d in DADOS["lances"]:
        if len(sys.argv) < 2 or d["id"] in sys.argv[1:]: gera(d)
