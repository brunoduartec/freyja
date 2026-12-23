"""Farol da Ilha dos Trinta: gera as fontes Sculta-Pipe e os GLB pelo servidor MCP do Sculta (sculta-3d 0.4.7).

python3 Source/Blender/Farol/Sculta/farol.py            gera tudo
python3 Source/Blender/Farol/Sculta/farol.py Farol_Lente refaz as peças pedidas (prefixos)
Metros, Z para cima, +Y = norte. Origem no centro da torre, na cota do piso; o terreno fica em -0,45.
A torre sai em gomos (N, NE, E...) porque o corte de interior do jogo esconde só as faces sul, sudoeste e oeste.
"""
import json, subprocess, sys
from math import atan, cos, degrees, pi, radians, sin, sqrt, tan, tau
from pathlib import Path
from random import Random

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[3]
PIPE, OUT = HERE/"Pipe", REPO/"output/Farol/GLB"
T8 = tan(pi/8)
DIRS = {"E":0, "NE":45, "N":90, "NW":135, "W":180, "SW":225, "S":270, "SE":315}
FRENTE = ("W", "SW", "S")                       # voltadas para a câmera fixa
CHAO, CORTE, PEDRA, FAIXA, CIMALHA, ANDAR = -.45, .5, 1.15, 4.50, 5.30, 5.60
DENTRO, LANTERNA, GALERIA = 2.30, 1.90, 2.95    # apótemas
POLO, ESCADA, VOLTA, INICIO = (.92, 0.0), .85, 620, 200   # escada: centro, raio, graus subidos, ângulo do 1º degrau
CORES = {
    "Pedra_A":(.56,.51,.50), "Pedra_B":(.49,.45,.45), "Pedra_C":(.62,.56,.52), "Rejunte":(.33,.29,.30),
    "Reboco":(.88,.79,.65), "Reboco_Interno":(.74,.61,.48), "Reboco_Falha":(.67,.53,.41), "Terracota":(.66,.29,.20), "Cornija":(.72,.46,.37),
    "Tabua_A":(.56,.39,.27), "Tabua_B":(.48,.33,.23), "Viga":(.38,.25,.17), "Ferro":(.21,.19,.20), "Ferro_Degrau":(.33,.30,.30),
    "Cobre":(.43,.59,.51), "Cobre_Nervura":(.50,.37,.28), "Latao":(.60,.42,.22), "Vidro_Lanterna":(.95,.80,.58), "Vidro_Lente":(.98,.80,.50),
    "Chama":(1.,.82,.45), "Vidro_Janela":(.30,.36,.46), "Laje_A":(.53,.47,.47), "Laje_B":(.46,.41,.42), "Laje_C":(.59,.53,.50),
    "Porta_Verde":(.36,.46,.28), "Corda":(.72,.56,.36), "Pano_Branco":(.86,.80,.71), "Pano_Faixa":(.70,.33,.26), "Pano_Azul":(.36,.42,.56),
    "Lata":(.42,.42,.44), "Almotolia":(.53,.30,.21), "Pena":(.90,.87,.80), "Tinta":(.14,.14,.20),
    "Rocha_A":(.47,.41,.43), "Rocha_B":(.55,.48,.46), "Rocha_C":(.40,.35,.39), "Rocha_Liquen":(.62,.45,.29), "Colisao":(.6,.5,.7),
}
ALFA = {"Vidro_Lanterna":.28, "Vidro_Lente":.45}


def f(v):
    if isinstance(v, tuple): return "("+",".join(map(f, v))+")"
    if isinstance(v, list): return "["+",".join(map(f, v))+"]"
    return (f"{v:.4f}".rstrip("0").rstrip(".") or "0") if isinstance(v, float) else str(v)


class Peca:
    todas = {}
    def __init__(self, nome): self.nome, self.linhas, self.n = nome, [], {}; Peca.todas[nome] = self
    def add(self, nome, expr, cor):
        k = self.n[nome] = self.n.get(nome, 0)+1
        alfa = f",alpha={ALFA[cor]},double_sided=true" if cor in ALFA else ""
        luz = ",emissive=(1.0,0.7,0.3)" if cor == "Chama" else ""
        self.linhas.append(f'{nome}_{k:03d} = {expr} | mat("{cor}",color={f(tuple(map(float,CORES[cor])))},roughness=0.95{alfa}{luz})')
    def codigo(self): return 'units("m")\nflat()\n'+"\n".join(self.linhas)+"\n"


# ---- formas ----
def eixo(th): a = radians(th); return (cos(a), sin(a)), (-sin(a), cos(a))
def ponto(th, a, fr):
    n, t = eixo(th); s = (fr-.5)*2*a*T8
    return (a*n[0]+s*t[0], a*n[1]+s*t[1])
def loft(camadas): return f"loft({f([(float(z), [tuple(map(float,p)) for p in pts]) for z, pts in camadas])})"
def cunha(th, f0, f1, z0, z1, i0, i1, o0, o1):
    """Pedaço de um gomo do octógono entre as apótemas i (dentro) e o (fora), na base e no topo."""
    return loft([(z, [ponto(th,o,f0), ponto(th,o,f1), ponto(th,i,f1), ponto(th,i,f0)]) for z, i, o in ((z0,i0,o0),(z1,i1,o1))])
def caixa(s, at, rot=None, chanfro=0):
    e = "box"+f(tuple(map(float,s)))
    if chanfro: e += f" | bevel(all,{f(float(chanfro))},segs=1)"
    if rot: e += " | rot"+f(tuple(map(float,rot)))
    return e+" | move"+f(tuple(map(float,at)))
def cil(r, h, at, eixo_="z", lados=10): return f"cyl({f(float(r))},{f(float(h))},segs={lados},axis={eixo_}) | move{f(tuple(map(float,at)))}"
def tubo(pts, r): return f"tube({f([tuple(map(float,p)) for p in pts])},r={f(float(r))})"
def prisma(pts, z0, z1): return f"extrude2d({f([tuple(map(float,p)) for p in pts])},{f(float(z0))},{f(float(z1))})"
def torno(perfil, lados=12): return f"revolve({f([tuple(map(float,p)) for p in perfil])},segs={lados})"
def na_face(expr, th, z, fr, a, tilt): # polígono xy -> plano da parede, x para a direita de quem olha de fora
    p = ponto(th, a, fr)
    return f"{expr} | rot({f(90.-tilt)},0,0) | rot(0,0,{f(th+90.)}) | move{f((p[0],p[1],float(z)))}"
def recorta(poly, a):                   # Sutherland-Hodgman contra o octógono de apótema a
    for th in DIRS.values():
        n, _ = eixo(th); novo = []
        for p, q in zip(poly, poly[1:]+poly[:1]):
            dp, dq = a-p[0]*n[0]-p[1]*n[1], a-q[0]*n[0]-q[1]*n[1]
            if dp >= 0: novo.append(p)
            if (dp >= 0) != (dq >= 0): k = dp/(dp-dq); novo.append((p[0]+(q[0]-p[0])*k, p[1]+(q[1]-p[1])*k))
        poly = novo
        if len(poly) < 3: return []
    limpo = [p for i, p in enumerate(poly) if abs(p[0]-poly[i-1][0])+abs(p[1]-poly[i-1][1]) > .012]
    return limpo if len(limpo) > 2 else []
def pedra(x, y, z0, h, w, d, turn=0., lean=.08, topo=.7, n=7, seed=0):
    r = Random(seed); base = [(tau*i/n+r.uniform(-.22,.22), r.uniform(.86,1.1)) for i in range(n)]; c, s = cos(turn), sin(turn)
    def anel(k, dx, dy, var):
        pts = []
        for a, q in base:
            q *= k*(1+r.uniform(-var,var)); px, py = w/2*q*cos(a)+dx, d/2*q*sin(a)+dy
            pts.append((x+px*c-py*s, y+px*s+py*c))
        return pts
    lx, ly = r.uniform(-1,1)*lean*h, r.uniform(-1,1)*lean*h
    return loft([(z0, anel(1.04,0,0,.02)), (z0+h*.46, anel(.97,lx*.4,ly*.4,.05)), (z0+h*.84, anel((1+topo)/2,lx*.8,ly*.8,.06)), (z0+h, anel(topo,lx,ly,.05))])

def fora(z):                            # apótema externa
    return 3.35-.23*(z-CHAO)/(PEDRA-CHAO) if z <= PEDRA else 2.94-.42*(z-PEDRA)/(FAIXA-PEDRA)
def vao(peca, nome, th, f0, f1, z0, z1, janela, cor, dentro=DENTRO+.04, ext=None):
    """Parede do gomo com uma abertura opcional (fr0, fr1, z0, z1), em blocos encaixados, sem booleana."""
    ext = ext or fora
    def bloco(a, b, za, zb):
        if b-a > .001 and zb-za > .001: peca.add(nome, cunha(th, a, b, za, zb, dentro, dentro, ext(za+1e-6), ext(zb-1e-6)), cor)
    if not janela: return bloco(f0, f1, z0, z1)
    a, b, za, zb = janela; za, zb = max(za,z0), min(zb,z1)
    if za >= zb: return bloco(f0, f1, z0, z1)
    bloco(f0, f1, z0, za); bloco(f0, f1, zb, z1); bloco(f0, a, za, zb); bloco(b, f1, za, zb)
def fieira(peca, th, z0, z1, juntas, seed, a_ext=fora, dentro=2.75):
    r = Random(seed)
    for a, b in zip(juntas, juntas[1:]):
        if a is None or b is None: continue
        g = .006
        saliente = r.uniform(-.02,.03)
        peca.add("Bloco", cunha(th, a+g, b-g, z0+.012, z1-.012, dentro, dentro, a_ext(z0)+saliente, a_ext(z1)+saliente)+" | bevel(all,0.028,segs=1)", r.choice(("Pedra_A","Pedra_A","Pedra_B","Pedra_C")))

JANELAS = {"N":(.42,.58,1.40,2.35), "SW":(.42,.58,2.95,3.90), "S":(.42,.58,1.90,2.85)}
PORTA = (.5-.2624, .5+.2624, -9., 2.12)
JUNTAS = [(0,.36,.72,1),(0,.20,.60,1),(0,.44,.80,1)]
PORTAL = .205, .795                      # fração do gomo W tomada pelo portal

# ---- base, sempre visível ----
base = Peca("Farol_Base")
base.add("Miolo", prisma([ponto(th,2.8,0) for th in DIRS.values()], -1.6, -.05), "Rejunte")
rng = Random(11)
fila, y = 0, -2.7
while y < 2.7:                           # piso de lajes
    alt = rng.uniform(.52,.72); x = -2.9+rng.uniform(0,.4)
    while x < 2.7:
        larg = rng.uniform(.62,1.05)
        q = recorta([(x+.012,y+.012),(x+larg-.012,y+.012),(x+larg-.012,y+alt-.012),(x+.012,y+alt-.012)], DENTRO+.03)
        if q: base.add("Laje", prisma(q, -.06, rng.uniform(-.008,.004)), rng.choice(("Laje_A","Laje_A","Laje_B","Laje_C")))
        x += larg
    y += alt; fila += 1
for i, (d, th) in enumerate(DIRS.items()):
    porta = d == "W"
    for c, (z0, z1) in enumerate(((-1.5,-.12),(-.12,CORTE))):
        j = JUNTAS[(i+c)%3]
        if porta and c: j = (0,PORTAL[0]) ; fieira(base, th, z0, z1, j, i*7+c); fieira(base, th, z0, z1, (PORTAL[1],1), i*7+c+3)
        else: fieira(base, th, z0, z1, j, i*7+c)
    vao(base, "Nucleo", th, 0, 1, -.05, CORTE-.01, PORTA if porta else None, "Rejunte", DENTRO+.04, lambda z: 3.05)
    vao(base, "Forro", th, 0, 1, -.05, CORTE, PORTA if porta else None, "Reboco_Interno", DENTRO, lambda z: DENTRO+.05)
    vao(base, "Corte", th, 0, 1, CORTE-.01, CORTE+.012, PORTA if porta else None, "Reboco", DENTRO+.004, lambda z: 3.10)
base.add("Soleira", caixa((1.22,1.0,.10), (-2.88,0,-.052), None, .012), "Laje_C")
def ombreira(peca, lado, z0, z1, seed):  # pilar de pedra do portal, em três blocos
    r = Random(seed); n = max(1, round((z1-z0)/.55)); h = (z1-z0)/n
    for k in range(n):
        peca.add("Ombreira", caixa((1.12+r.uniform(-.02,.03),.28,h-.014), (-2.92,lado*.64,z0+h*(k+.5)), None, .022), r.choice(("Pedra_A","Pedra_C","Pedra_B")))
ombreira(base, 1, -.45, 2.12, 5); ombreira(base, -1, -.45, CORTE, 6)

# ---- paredes acima do corte ----
for i, (d, th) in enumerate(DIRS.items()):
    p = Peca("Farol_Parede_"+d); porta = d == "W"; j = JUNTAS[(i+2)%3]
    abre = PORTA if porta else JANELAS.get(d)
    if porta: fieira(p, th, CORTE, PEDRA, (0,PORTAL[0]), 90); fieira(p, th, CORTE, PEDRA, (PORTAL[1],1), 91)
    else: fieira(p, th, CORTE, PEDRA, j, 80+i)
    p.add("Pingadeira", cunha(th,0,1 if not porta else PORTAL[0],PEDRA-.01,PEDRA+.05,2.7,2.7,3.09,2.95), "Pedra_C")
    if porta: p.add("Pingadeira", cunha(th,PORTAL[1],1,PEDRA-.01,PEDRA+.05,2.7,2.7,3.09,2.95), "Pedra_C")
    vao(p, "Nucleo", th, 0, 1, CORTE, PEDRA, abre, "Reboco", DENTRO+.04, lambda z: 2.92)
    vao(p, "Parede", th, 0, 1, PEDRA, FAIXA, abre, "Reboco")
    vao(p, "Forro", th, 0, 1, CORTE, CIMALHA, abre, "Reboco_Interno", DENTRO, lambda z: DENTRO+.05)
    p.add("Faixa", cunha(th,0,1,FAIXA,CIMALHA-.10,DENTRO+.04,DENTRO+.04,2.61,2.655), "Terracota")     # nada se sobrepõe nas pontas: elas aparecem no corte
    p.add("Friso", cunha(th,0,1,FAIXA-.05,FAIXA,2.526,2.521,2.655,2.667), "Terracota"); p.add("Friso", cunha(th,0,1,FAIXA,FAIXA+.04,2.611,2.613,2.667,2.675), "Terracota")
    tilt = degrees(atan(.42/(FAIXA-PEDRA))); r = Random(300+i)
    for k in range(4):                    # reboco caído, em contorno de degraus como nos pixels da referência
        z = (1.25,2.0,3.05,3.75)[k]+r.uniform(-.05,.2); fr = r.uniform(.10,.34) if (k+i)%2 else r.uniform(.64,.84)
        if porta and z < 2.6: continue
        u = .085; perfil = [(0,0)]; w = r.randint(2,4); alt = r.randint(2,5); esq, dir_ = [], []
        a = 0; b = w
        for q in range(alt):
            esq.append((a*u,q*u)); esq.append((a*u,(q+1)*u)); dir_.append((b*u,q*u)); dir_.append((b*u,(q+1)*u)); a += r.choice((0,1,-1)); b = max(a+1, b+r.choice((0,-1,1)))
        pts = dir_+esq[::-1]; pts = [p_ for n_, p_ in enumerate(pts) if p_ != pts[n_-1]]
        pts = [p_ for n_, p_ in enumerate(pts) if not ((p_[0] == pts[n_-1][0] == pts[(n_+1)%len(pts)][0]) or (p_[1] == pts[n_-1][1] == pts[(n_+1)%len(pts)][1]))]
        p.add("Falha", na_face(prisma(pts, -.02, .007), th, z, fr, fora(z+1e-4), tilt), "Reboco_Falha")
    if d in JANELAS:
        a, b, z0, z1 = JANELAS[d]; zm = (z0+z1)/2; am = DENTRO+.12
        q0, q1 = ponto(th,am,a), ponto(th,am,b); larg = sqrt((q0[0]-q1[0])**2+(q0[1]-q1[1])**2); cx, cy = ponto(th,am,.5)
        gira = (0,0,th+90)
        p.add("Vidro", caixa((larg-.02,.02,z1-z0-.02), (cx,cy,zm), gira), "Vidro_Janela")
        for s in (-1,1):
            n, t = eixo(th); o = s*(larg/2-.02)
            p.add("Caixilho", caixa((.05,.07,z1-z0), (cx+t[0]*o,cy+t[1]*o,zm), gira), "Viga")
            p.add("Caixilho", caixa((larg,.07,.05), (cx,cy,zm+s*((z1-z0)/2-.025)), gira), "Viga")
        p.add("Caixilho", caixa((larg,.05,.03), (cx,cy,zm+.05), gira), "Viga")
        e = fora(z0)+.02; q = ponto(th,e-.10,.5)
        p.add("Peitoril", caixa((.56,.26,.08), (q[0],q[1],z0-.04), gira, .012), "Pedra_C")
        q = ponto(th,fora(z1)-.09,.5); p.add("Verga", caixa((.56,.24,.12), (q[0],q[1],z1+.06), gira, .012), "Pedra_C")
    if porta:                             # o esteio sul, a verga e o frontão saem junto no corte
        ombreira(p, -1, CORTE, 2.12, 8)
        p.add("Verga", caixa((1.16,1.58,.28), (-2.92,0,2.26), None, .025), "Pedra_A")
        p.add("Frontao", f"extrude2d([(-0.84,0),(0.84,0),(0.0,0.42)],0,1.02) | rot(90,0,0) | rot(0,0,-90) | move(-2.42,0,2.40)", "Pedra_B")
        for s in (-1,1): p.add("Frontao", caixa((1.14,1.02,.09), (-2.94,s*.44,2.645), (s*-26.6,0,0), .02), "Pedra_C")

# ---- galeria e piso da lanterna ----
fundo, frente = Peca("Farol_Galeria_Fundo"), Peca("Farol_Galeria_Frente")
for d, th in DIRS.items():
    alvo = frente if d in FRENTE else fundo
    for k in range(3):
        alvo.add("Piso", cunha(th,k/3+.003,(k+1)/3-.003,CIMALHA+.02,ANDAR,LANTERNA-.05,LANTERNA-.05,GALERIA-.02,GALERIA), "Cornija")
    alvo.add("Cimalha", cunha(th,0,1,CIMALHA-.10,CIMALHA+.03,2.4,2.4,2.70,2.88), "Cornija")
LENTE = -.28                              # a lente recua do centro para sobrar vão para a cabeça de quem sobe a escada
ABRE, GUARDA = 165, 212                   # a abertura vai de ABRE, passando por leste, até a chegada em 100; entre ABRE e GUARDA quem fecha é a lente
def no_vao(x, y):                         # abertura da escada no piso da lanterna
    dx, dy = x-POLO[0], y-POLO[1]
    if dx*dx+dy*dy > .89**2 or (x-LENTE)**2+y*y < .54**2: return False      # o piso continua inteiro sob a lente
    a = degrees(__import__("math").atan2(dy,dx))%360
    return a >= ABRE or a <= 100
u_, v_ = (sqrt(.5),sqrt(.5)), (-sqrt(.5),sqrt(.5))    # tábuas correm de sudoeste a nordeste
def uv(u, v): return (u*u_[0]+v*v_[0], u*u_[1]+v*v_[1])
larg, lim, r = .2, LANTERNA-.04, Random(21)
for k in range(20):
    v0 = -1.9+k*larg; v1 = v0+larg; mais = max(abs(v0),abs(v1)); alcance = min(lim, lim*sqrt(2)-mais)
    if mais > lim: v0, v1 = max(v0,-lim), min(v1,lim)
    livre, n = [], 160
    for q in range(n+1):
        u = -alcance+2*alcance*q/n
        livre.append(not any(no_vao(*uv(u, v0+(v1-v0)*w/4)) for w in range(5)))
    q = 0
    while q <= n:
        if not livre[q]: q += 1; continue
        e = q
        while e < n and livre[e+1]: e += 1
        a, b = -alcance+2*alcance*q/n, -alcance+2*alcance*e/n; q = e+1
        if b-a < .06: continue
        corte = -.72-r.uniform(0,.30)
        for alvo, x0, x1 in ((frente,a,min(b,corte)),(fundo,max(a,corte),b)):
            if x1-x0 > .02: alvo.add("Tabua", prisma([uv(x0,v0+.004),uv(x1,v0+.004),uv(x1,v1-.004),uv(x0,v1-.004)], ANDAR-.09, ANDAR-r.uniform(0,.008)), r.choice(("Tabua_A","Tabua_A","Tabua_B")))
for v, a, b in ((1.45,-.95,1.05),(.80,-1.05,1.7),(.16,-.98,.20)):
    fundo.add("Viga", prisma([uv(a,v-.08),uv(b,v-.08),uv(b,v+.08),uv(a,v+.08)], ANDAR-.27, ANDAR-.09), "Viga")
    frente.add("Viga", prisma([uv(-2.2,v-.08),uv(a,v-.08),uv(a,v+.08),uv(-2.2,v+.08)], ANDAR-.27, ANDAR-.09), "Viga")
fundo.add("Viga", caixa((.16,1.8,.16), (*uv(-.60,.90),ANDAR-.18), (0,0,45)), "Viga")

# ---- guarda-corpo ----
RAIL = GALERIA-.10
guarda = {k: Peca("Farol_Guarda_"+k) for k in ("Fundo","Frente")}
for d, th in DIRS.items():
    g = guarda["Frente" if d in FRENTE else "Fundo"]
    a, b = ponto(th,RAIL,0), ponto(th,RAIL,1)
    for z, rr in ((1.0,.032),(.55,.018)): g.add("Barra", tubo([(*a,ANDAR+z),(*b,ANDAR+z)], rr), "Ferro")
    m = ponto(th,RAIL,.5); g.add("Balaustre", cil(.022,1.0,(*m,ANDAR+.5),"z",6), "Ferro")
    q = ponto(th,RAIL,0)                  # montante com base e bola em cada canto
    dono = guarda["Frente" if d in FRENTE else "Fundo"]
    dono.add("Montante", cil(.042,1.06,(*q,ANDAR+.53),"z",8), "Ferro"); dono.add("Sapata", cil(.085,.07,(*q,ANDAR+.035),"z",8), "Ferro")
    dono.add("Bola", f"icosphere(0.075,subdiv=1) | move{f((*q,ANDAR+1.12))}", "Ferro")
q = ponto(DIRS["SE"],RAIL,0)              # canto do corte também fica fechado do lado que permanece
guarda["Fundo"].add("Montante", cil(.042,1.06,(*q,ANDAR+.53),"z",8), "Ferro"); guarda["Fundo"].add("Bola", f"icosphere(0.075,subdiv=1) | move{f((*q,ANDAR+1.12))}", "Ferro")

# ---- lanterna envidraçada ----
MURO, TOPO = ANDAR+.38, ANDAR+2.45
lant = {k: Peca("Farol_Lanterna_"+k) for k in ("Fundo","Frente")}
for i, (d, th) in enumerate(DIRS.items()):
    p = lant["Frente" if d in FRENTE else "Fundo"]; saida = d == "NW"; gira = (0,0,th+90)
    if not saida: fieira(p, th, ANDAR, MURO, JUNTAS[i%3], 500+i, lambda z: LANTERNA+.12, LANTERNA-.07)
    else:
        for a, b in ((0,.24),(.76,1)): fieira(p, th, ANDAR, MURO, (a,b), 540+int(a*9), lambda z: LANTERNA+.12, LANTERNA-.07)
    for z, h in ((TOPO-.05,.12),) + (((MURO+.03,.07),) if not saida else ()): p.add("Quadro", cunha(th,0,1,z-h/2,z+h/2,LANTERNA-.04,LANTERNA-.04,LANTERNA+.05,LANTERNA+.05), "Cobre_Nervura")
    q = ponto(th,LANTERNA+.005,0); p.add("Montante", cil(.062,TOPO-MURO+.02,(*q,(TOPO+MURO)/2),"z",6), "Cobre_Nervura")
    zm = MURO+.98
    if not saida:
        p.add("Pinazio", cunha(th,.02,.98,zm-.022,zm+.022,LANTERNA-.02,LANTERNA-.02,LANTERNA+.03,LANTERNA+.03), "Cobre_Nervura")
        p.add("Pinazio", cunha(th,.48,.52,MURO+.05,TOPO-.1,LANTERNA-.02,LANTERNA-.02,LANTERNA+.03,LANTERNA+.03), "Cobre_Nervura")
        p.add("Vidro", cunha(th,.02,.98,MURO+.06,TOPO-.1,LANTERNA,LANTERNA,LANTERNA+.012,LANTERNA+.012), "Vidro_Lanterna")
    else:                                 # passagem para a galeria: vão central com a folha dobrada para o lado
        for a, b in ((.02,.235),(.765,.98)): p.add("Vidro", cunha(th,a,b,MURO+.02,TOPO-.1,LANTERNA,LANTERNA,LANTERNA+.012,LANTERNA+.012), "Vidro_Lanterna")
        for fr in (.24,.76): q = ponto(th,LANTERNA+.005,fr); p.add("Batente", cil(.045,TOPO-ANDAR,(*q,(TOPO+ANDAR)/2),"z",6), "Cobre_Nervura")
q = ponto(DIRS["SE"],LANTERNA+.005,0); lant["Fundo"].add("Montante", cil(.062,TOPO-MURO+.02,(*q,(TOPO+MURO)/2),"z",6), "Cobre_Nervura")

# ---- cobertura de cobre ----
teto = Peca("Farol_Cobertura")
A0, A1, A2, Z0, Z1, Z2 = 2.12, 1.20, .18, TOPO+.02, TOPO+.66, TOPO+1.14
for d, th in DIRS.items():
    teto.add("Beiral", cunha(th,0,1,Z0-.06,Z0+.05,LANTERNA-.08,LANTERNA-.08,A0+.03,A0+.03), "Cobre_Nervura")
    for a, b, z0, z1, e in ((A0,A1,Z0+.05,Z1,.05),(A1,A2,Z1,Z2,.05)):
        L = sqrt((a-b)**2+(z1-z0)**2)
        teto.add("Chapa", na_face(prisma([(-a*T8,0),(a*T8,0),(b*T8,L),(-b*T8,L)], -e, 0), th, z0, .5, a, degrees(atan((a-b)/(z1-z0)))), "Cobre")
    teto.add("Nervura", tubo([(*ponto(th,A0,0),Z0+.06),(*ponto(th,A1,0),Z1+.01),(*ponto(th,A2,0),Z2+.01)], .035), "Cobre_Nervura")
    teto.add("Nervura", tubo([(*ponto(th,A1,0),Z1+.005),(*ponto(th,A1,1),Z1+.005)], .024), "Cobre_Nervura")
    teto.add("Nervura", tubo([(*ponto(th,A0,.5),Z0+.055),(*ponto(th,A1,.5),Z1+.002)], .018), "Cobre_Nervura")
teto.add("Pinha", torno([(.28,Z2-.05),(.23,Z2+.07),(.12,Z2+.11),(.10,Z2+.17),(.0,Z2+.18)],8), "Cobre_Nervura")
teto.add("Pinha", f"icosphere(0.22,subdiv=1) | move(0,0,{f(Z2+.36)})", "Cobre_Nervura")

# ---- lente de Fresnel ----
lente = Peca("Farol_Lente")
lente.add("Pedestal", torno([(.40,ANDAR-.01),(.40,ANDAR+.07),(.30,ANDAR+.11),(.27,ANDAR+.26),(.34,ANDAR+.30),(.34,ANDAR+.35),(0,ANDAR+.35)],12), "Ferro")
ZL = ANDAR+.42
lente.add("Aro", f"torus(0.5,0.032,segs=16,rings=6) | move(0,0,{f(ZL)})", "Latao")
for k in range(6):
    a = tau*k/6+.26; lente.add("Pe", cil(.026,.42,(.47*cos(a),.47*sin(a),ANDAR+.21),"z",6), "Ferro"); lente.add("Pe", cil(.05,.04,(.47*cos(a),.47*sin(a),ANDAR+.02),"z",6), "Ferro")
perfil = lambda z: .30+.31*sin(pi*(.17+.72*z))        # bojo do barril, z de 0 a 1
N, H = 10, 1.40
for k in range(N):                        # anéis prismáticos: cada um avança e recua como dente de serra
    z0, z1 = ZL+.03+H*k/N, ZL+.03+H*(k+1)/N-.012; ra, rb = perfil(k/N), perfil((k+1)/N); sobe = k < N/2
    lente.add("Anel", torno([(ra-.05,z0),(ra+(.035 if not sobe else .0),z0),((ra+rb)/2+.03,(z0+z1)/2),(rb+(.035 if sobe else .0),z1),(rb-.05,z1),(ra-.05,z0)],16), "Vidro_Lente")
for k in range(4):
    a = tau*k/4+pi/4; lente.add("Fita", tubo([((perfil(q/8)+.045)*cos(a),(perfil(q/8)+.045)*sin(a),ZL+.03+H*q/8) for q in range(9)], .017), "Latao")
lente.add("Topo", torno([(.33,ZL+H+.02),(.30,ZL+H+.07),(.10,ZL+H+.12),(.05,ZL+H+.20),(0,ZL+H+.20)],12), "Latao")
lente.add("Queimador", torno([(.13,ANDAR+.34),(.13,ANDAR+.62),(.07,ANDAR+.68),(.05,ANDAR+.76),(0,ANDAR+.76)],10), "Latao")
chama = Peca("Farol_Chama")
chama.add("Chama", torno([(.0,ANDAR+.76),(.06,ANDAR+.83),(.085,ANDAR+.94),(.05,ANDAR+1.08),(.0,ANDAR+1.24)],8), "Chama")
for p in (lente, chama): p.linhas = [x.replace(" | mat(", f" | move({LENTE},0,0) | mat(") for x in p.linhas]

# ---- escada helicoidal ----
esc = Peca("Farol_Escada"); PASSOS = 28; passo = VOLTA/PASSOS; subida = ANDAR/PASSOS
def helice(a, r_, z): return (POLO[0]+r_*cos(radians(a)), POLO[1]+r_*sin(radians(a)), z)
esc.add("Mastro", cil(.065,ANDAR+1.0,(*POLO,(ANDAR+1.0)/2),"z",8), "Ferro")
esc.add("Bola", f"icosphere(0.095,subdiv=1) | move{f((*POLO,ANDAR+1.06))}", "Ferro"); esc.add("Sapata", cil(.13,.07,(*POLO,.035),"z",8), "Ferro")
for i in range(1, PASSOS):
    a0 = INICIO+(i-1)*passo; a1 = a0+passo+5; z = subida*i
    q = [helice(a0+1,.05,0)[:2]]+[helice(a0+(a1-a0)*k/3,ESCADA,0)[:2] for k in range(4)]+[helice(a1,.05,0)[:2]]
    esc.add("Degrau", prisma(q, z-.045, z), "Ferro_Degrau")
    esc.add("Espelho", caixa((ESCADA-.10,.02,.07), helice(a0+2,ESCADA/2,z-.07), (0,0,a0+2)), "Ferro")
    esc.add("Luva", cil(.085,.07,(*POLO,z-.03),"z",8), "Ferro")
    b = helice(a0+passo/2,ESCADA-.04,z+.46); esc.add("Balaustre", cil(.014,.94,b,"z",5), "Ferro")
def rampa(a): return ANDAR*(a-INICIO)/VOLTA
curva = [helice(a,ESCADA-.04,rampa(a)+1.02) for a in range(INICIO+10, INICIO+VOLTA-5, 18)]
esc.add("Corrimao", tubo(curva, .026), "Ferro")
esc.add("Longarina", tubo([helice(a,ESCADA+.01,rampa(a)-.02) for a in range(INICIO+4, INICIO+VOLTA-6, 18)], .028), "Ferro")
esc.add("Montante", cil(.035,1.1,helice(INICIO+8,ESCADA-.04,.55),"z",6), "Ferro")
borda = [helice(a,.90,ANDAR+1.0) for a in range(GUARDA, 451, 16)]      # guarda da abertura no piso da lanterna
esc.add("Corrimao", tubo(borda, .026), "Ferro"); esc.add("Corrimao", tubo([helice(ABRE,.12,ANDAR+1.0), helice(ABRE,.60,ANDAR+1.0)], .026), "Ferro"); esc.add("Balaustre", cil(.018,1.0,helice(ABRE,.60,ANDAR+.5),"z",5), "Ferro")
for a in range(GUARDA, 451, 32): esc.add("Balaustre", cil(.018,1.0,helice(a,.90,ANDAR+.5),"z",5), "Ferro")

# ---- porta: origem na dobradiça, folha em +X ----
porta = Peca("Farol_Porta")
for k in range(5): porta.add("Tabua", caixa((.186,.05,2.04), (.10+.192*k,0,1.03), None, .008), "Porta_Verde")
for z in (.30,1.72):
    porta.add("Travessa", caixa((.92,.035,.15), (.49,.04,z), None, .008), "Porta_Verde")
    for y_ in (-.034,.064): porta.add("Ferragem", caixa((.62,.014,.07), (.31,y_,z)), "Ferro")
    porta.add("Ferragem", cil(.035,.16,(0,0,z),"z",8), "Ferro")
for y_, g in ((-.045,90),(.045,90)): porta.add("Argola", f"torus(0.075,0.016,segs=10,rings=5) | rot({g},0,0) | move(0.84,{y_},0.98)", "Latao"); porta.add("Argola", caixa((.07,.03,.09), (.84,y_*.8,1.06)), "Ferro")

# ---- degraus de pedra: descem para oeste ----
deg = Peca("Farol_Degraus"); r = Random(61)
for k, (x0, x1, z, meia) in enumerate(((-3.98,-3.30,-.012,.82),(-4.34,-3.62,-.16,.98),(-4.72,-3.98,-.305,1.14))):
    y = -meia
    for q in range(3):
        l = 2*meia/3; deg.add("Degrau", caixa((x1-x0,l-.012,.42), ((x0+x1)/2+r.uniform(-.015,.015),y+l/2,z-.21), None, .022), r.choice(("Pedra_C","Pedra_A","Pedra_C"))); y += l

# ---- itens de interior que ainda não existiam ----
b = Peca("Item_Banquinho")
b.add("Assento", cil(.20,.05,(0,0,.445),"z",12)+" | bevel(top_rim,0.012)", "Tabua_A")
for k in range(4):
    a = pi/4+k*pi/2; b.add("Pe", tubo([(.12*cos(a),.12*sin(a),.43),(.185*cos(a),.185*sin(a),0)], .026), "Tabua_B")
    c = a+pi/2; b.add("Travessa", tubo([(.16*cos(a),.16*sin(a),.17),(.16*cos(c),.16*sin(c),.17)], .014), "Viga")
c = Peca("Item_Rolo_Corda"); r = Random(5)
for k in range(5):
    R = .19-.012*(k%2)+r.uniform(-.008,.008); dx, dy = r.uniform(-.012,.012), r.uniform(-.012,.012)
    c.add("Volta", f"torus({f(R)},0.021,segs=16,rings=6) | rot({f(r.uniform(-3,3))},{f(r.uniform(-3,3))},0) | move({f(dx)},{f(dy)},{f(.022+.036*k)})", "Corda")
c.add("Ponta", tubo([(.17,.05,.19),(.24,.10,.16),(.27,.15,.05),(.25,.20,.02),(.18,.24,.02)], .02), "Corda")
c.add("Amarra", f"torus(0.05,0.018,segs=8,rings=5) | rot(90,0,40) | move(-0.14,-0.12,0.09)", "Corda")
o = Peca("Item_Almotolia")
o.add("Corpo", torno([(.075,0),(.075,.10),(.05,.135),(.022,.15),(.022,.17),(0,.17)],10), "Almotolia")
o.add("Bico", tubo([(0,0,.16),(.05,0,.20),(.13,0,.25)], .009), "Almotolia"); o.add("Alca", "arc_tube(center=(-0.07,0,0.08),rx=0.045,rz=0.05,start=90,end=270,r=0.009)", "Ferro")
l = Peca("Item_Lata_Oleo")
l.add("Corpo", cil(.085,.19,(0,0,.095),"z",12), "Lata"); l.add("Aro", "torus(0.086,0.007,segs=12,rings=4) | move(0,0,0.185)", "Ferro"); l.add("Aro", "torus(0.086,0.007,segs=12,rings=4) | move(0,0,0.02)", "Ferro"); l.add("Tampa", cil(.06,.018,(0,0,.197),"z",12), "Ferro")
t = Peca("Item_Tinteiro_Pena")
t.add("Pote", torno([(.035,0),(.04,.05),(.028,.065),(.03,.08),(0,.08)],8), "Tinta")
t.add("Pena", tubo([(0,0,.05),(.02,.005,.16),(.055,.012,.27)], .0035), "Pena")
t.add("Pena", "sheet([[(0.012,-0.012,0.11),(0.024,0.02,0.11)],[(0.012,-0.022,0.18),(0.05,0.035,0.17)],[(0.04,-0.012,0.25),(0.075,0.03,0.24)],[(0.06,0.004,0.285),(0.066,0.018,0.285)]],t=0.004)", "Pena")
g = Peca("Item_Ferramentas_Pote")
g.add("Pote", cil(.06,.12,(0,0,.06),"z",10), "Tabua_B"); g.add("Aro", "torus(0.061,0.006,segs=10,rings=4) | move(0,0,0.1)", "Ferro")
g.add("Chave", caixa((.024,.010,.20), (.02,.01,.19), (6,8,20)), "Lata"); g.add("Chave", "pipe(0.034,0.018,0.012,segs=8) | rot(90,0,20) | move(0.034,0.0,0.305)", "Lata")
g.add("Escova", caixa((.05,.02,.13), (-.022,-.01,.16), (-5,-9,-15)), "Tabua_A"); g.add("Cerdas", caixa((.055,.035,.055), (-.035,-.012,.245), (-5,-9,-15)), "Pena")
w = Peca("Item_Panos_Ganchos")            # origem na parede; frente em -Y
w.add("Regua", caixa((.72,.025,.09), (0,-.012,0), None, .006), "Tabua_B")
for x, cor, alt in ((-.18,"Pano_Branco",.60),(.17,"Pano_Azul",.52)):
    w.add("Gancho", tubo([(x,-.02,.02),(x,-.07,.0),(x,-.085,.035)], .009), "Ferro")
    linhas = []
    for q in range(6):
        k = q/5; meia = .035+.115*min(1,k*1.6); z = .01-alt*k
        linhas.append([(x+meia*(s/2), -.055-.02*((s+q)%2)*min(1,k*2), z-(.05 if (q == 5 and s%2) else 0)) for s in range(-2,3)])
    w.add("Pano", f"sheet({f([[tuple(map(float,p)) for p in ln] for ln in linhas])},t=0.014)", cor)
    if cor == "Pano_Branco":
        for k in (.80,.88): w.add("Faixa", caixa((.29,.034,.016), (x,-.066,.01-alt*k)), "Pano_Faixa")

# ---- rochas do costão, cerca da trilha ----
def rocha(nome, partes):
    p = Peca(nome)
    for i, (x,y,z,h,w_,d_,turn,lean,topo,n,cor) in enumerate(partes): p.add("Rocha", pedra(x,y,z,h,w_,d_,turn,lean,topo,n,sum(map(ord,nome))+i*13), cor)
rocha("Rocha_Costao_A", [(0,0,-2.5,7.6,4.2,3.2,.2,.05,.72,7,"Rocha_A"),(-2.2,-.6,-2.5,5.6,2.8,2.6,.8,.06,.68,6,"Rocha_B"),(2.1,-.5,-2.5,6.3,2.9,2.8,-.4,.05,.70,7,"Rocha_C"),(.6,-1.7,-2.5,4.0,2.4,1.8,.3,.08,.62,6,"Rocha_B"),(-.9,-1.6,-2.5,3.2,1.9,1.6,-.6,.08,.6,6,"Rocha_A")])
rocha("Rocha_Costao_B", [(0,0,-2.2,5.4,3.4,2.7,-.2,.06,.74,7,"Rocha_B"),(1.9,-.3,-2.2,4.3,2.5,2.3,.5,.07,.7,6,"Rocha_A"),(-1.8,-.4,-2.2,3.7,2.3,2.1,-.5,.07,.66,7,"Rocha_C"),(.3,-1.4,-2.2,2.9,2.1,1.5,.1,.09,.6,6,"Rocha_A")])
rocha("Rocha_Massa_C", [(0,0,-1.2,2.9,2.7,2.2,.3,.08,.66,7,"Rocha_B"),(1.3,-.5,-1.2,2.1,1.6,1.5,-.4,.08,.64,6,"Rocha_A")])
rocha("Rocha_Laje_D", [(0,0,-.8,1.35,2.6,1.9,.1,.05,.78,7,"Rocha_A"),(-1.1,-.5,-.8,1.05,1.4,1.2,.7,.06,.74,6,"Rocha_C")])
rocha("Rocha_Pequena_E", [(0,0,-.35,.95,1.05,.9,.4,.08,.62,6,"Rocha_A"),(.62,-.2,-.3,.62,.6,.55,-.3,.08,.6,6,"Rocha_B")])
def estaca(p, x): p.add("Estaca", caixa((.11,.11,1.35), (x,0,.32), (0,0,8), .015), "Viga"); p.add("Estaca", cil(.075,.05,(x,0,.80),"z",8), "Ferro")
v = Peca("Cerca_Corrente"); v.add("Corrente", tubo([(1.9*k/8,0,-.24*sin(pi*k/8)) for k in range(9)], .024), "Ferro")   # vai do anel de uma estaca ao da outra
v = Peca("Cerca_Estaca"); estaca(v, 0)

# ---- colisão ----
def faixa(p, linhas, t_): p.add("Col", f"sheet({f([[tuple(map(float,q)) for q in ln] for ln in linhas])},t={f(float(t_))})", "Colisao")
k = Peca("COL_Farol_Escada"); CHEIO = INICIO+230; angs = list(range(INICIO, INICIO+VOLTA, 18))+[INICIO+VOLTA]
faixa(k, [[helice(a,r_,rampa(a)-.03) for r_ in (.05,.28,.5,ESCADA+.04)] for a in range(INICIO, INICIO+VOLTA+1, 10)], .06)
# parede de fora da rampa: chega ao chão enquanto não há altura para passar por baixo
faixa(k, [[helice(a,ESCADA+.06,-.05), helice(a,ESCADA+.06,rampa(a)+1.15)] for a in angs if a <= CHEIO+18], .05)
faixa(k, [[helice(a,ESCADA+.06,rampa(a)-.10), helice(a,ESCADA+.06,rampa(a)+1.15)] for a in angs if CHEIO <= a <= INICIO+VOLTA-10], .05)
k.add("Col", caixa((ESCADA,.06,rampa(CHEIO)), helice(CHEIO,ESCADA/2,rampa(CHEIO)/2-.06), (0,0,CHEIO)), "Colisao")
k.add("Col", cil(.15,ANDAR+1.0,(*POLO,(ANDAR+1.0)/2),"z",8), "Colisao")
faixa(k, [[helice(a,.92,ANDAR-.05), helice(a,.92,ANDAR+1.1)] for a in [*range(GUARDA,447,18),447]], .05)
k.add("Col", caixa((.52,.05,.75), helice(ABRE,.38,ANDAR+.725), (0,0,ABRE)), "Colisao")      # alta o bastante para a cabeça de quem sobe
k = Peca("COL_Farol_Paredes")
for d, th in DIRS.items():
    vao(k, "Col", th, 0, 1, -1.5, ANDAR-.05, PORTA if d == "W" else None, "Colisao", DENTRO, lambda z: 3.28 if z < 1.2 else 2.8)
    k.add("Col", cunha(th,0,1,ANDAR-.02,ANDAR+1.25,RAIL-.05,RAIL-.05,RAIL+.05,RAIL+.05), "Colisao")
    vao(k, "Col", th, 0, 1, ANDAR-.02, TOPO, (.24,.76,ANDAR-.02,TOPO) if d == "NW" else None, "Colisao", LANTERNA-.07, lambda z: LANTERNA+.10)
for lado in (-1,1): k.add("Col", caixa((.62,.30,2.57), (-3.17,lado*.65,.835)), "Colisao")
k.add("Col", prisma([ponto(th,3.28,0) for th in DIRS.values()], -1.5, -.002), "Colisao")
k.add("Col", "extrude2d([(-4.74,-0.95),(-3.1,-0.95),(-3.1,-0.002),(-3.68,-0.002),(-4.74,-0.45)],-1.0,1.0) | rot(90,0,0)", "Colisao")
k.add("Col", cil(.52,1.5,(LENTE,0,ANDAR+1.17),"z",12), "Colisao")
# Piso só de colisão: falta sob a lente e junto à guarda, onde ninguém pisa. O CharacterController ergue 0,4 m a cada
# passo e a borda do assoalho travaria a cabeça de quem desce a escada.
k = Peca("COL_Farol_Piso")
for th in DIRS.values(): k.add("Col", cunha(th,0,1,ANDAR-.05,ANDAR,LANTERNA-.10,LANTERNA-.10,GALERIA,GALERIA), "Colisao")
def sem_piso(x, y):
    dx, dy = x-POLO[0], y-POLO[1]; g = degrees(__import__("math").atan2(dy,dx))%360
    return (x-LENTE)**2+y*y < .80**2 or (dx*dx+dy*dy < .89**2 and (g >= 135 or g <= 100))
n = 76
for i in range(38):                       # faixas de 0,1 m no eixo x
    x0 = -1.9+i*.1; ys = [-1.9+3.8*q/n for q in range(n+1)]; q = 0
    livre = [max(abs(x0+.05),abs(y)) < 1.88 and (abs(x0+.05)+abs(y)) < 1.88*sqrt(2) and not any(sem_piso(x0+w, y) for w in (0,.05,.1)) for y in ys]
    while q <= n:
        if not livre[q]: q += 1; continue
        e = q
        while e < n and livre[e+1]: e += 1
        if e > q: k.add("Col", caixa((.1,ys[e]-ys[q],.05), (x0+.05,(ys[q]+ys[e])/2,ANDAR-.025)), "Colisao")
        q = e+1


class Sculta:                            # cliente stdio do servidor MCP
    def __init__(self):
        self.p = subprocess.Popen(["npx","--offline","-y","-p","sculta-3d@0.4.7","sculta-mcp"], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True); self.n = 0
        self.pede("initialize", {"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"farol","version":"1"}})
        self.p.stdin.write('{"jsonrpc":"2.0","method":"notifications/initialized"}\n'); self.p.stdin.flush()
    def pede(self, metodo, params):
        self.n += 1; self.p.stdin.write(json.dumps({"jsonrpc":"2.0","id":self.n,"method":metodo,"params":params})+"\n"); self.p.stdin.flush()
        for linha in self.p.stdout:
            r_ = json.loads(linha)
            if r_.get("id") == self.n: return r_
        raise SystemExit("o servidor do Sculta encerrou")
    def usa(self, nome, **args):
        r_ = self.pede("tools/call", {"name":nome,"arguments":args}); res = r_.get("result", {})
        return bool(r_.get("error") or res.get("isError")), " ".join(c_.get("text","") for c_ in res.get("content", [])) or str(r_.get("error"))


if __name__ == "__main__":
    PIPE.mkdir(exist_ok=True); OUT.mkdir(parents=True, exist_ok=True)
    pedidos = sys.argv[1:]; s = Sculta(); falhas = []; feitas = 0
    for nome, p in Peca.todas.items():
        if pedidos and not nome.startswith(tuple(pedidos)): continue
        (PIPE/(nome+".pipe")).write_text(p.codigo())
        s.usa("tx", action="reset")
        erro, texto = s.usa("eval", code=p.codigo(), strict=True, scene=True, out=[str(OUT/(nome+".glb"))])
        if erro or not texto.startswith("OK"): falhas.append((nome, texto[-500:]))
        else: feitas += 1
    s.p.terminate()
    print("peças", feitas, "partes", sum(len(p.linhas) for p in Peca.todas.values()), "falhas", len(falhas))
    for x in falhas: print("FALHA", *x)
    sys.exit(bool(falhas))
