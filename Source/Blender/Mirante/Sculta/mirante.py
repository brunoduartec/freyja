"""Gera as fontes Sculta-Pipe do mirante (Referencias/Mirante/Mirante-Vista-Geral.png), em metros e Z para cima.

python3 Source/Blender/Mirante/Sculta/mirante.py      -> Pipe/*.pipe
Cada .pipe vira GLB pelo MCP do Sculta 0.4.7 (eval com scene=true) ou, igual, por
npx -y sculta-3d@0.4.7 eval --scene --out output/Mirante/GLB/X.glb Source/Blender/Mirante/Sculta/Pipe/X.pipe

Origem: centro da plataforma, no nível do piso. A escada desce para -Y. Na luneta, a objetiva aponta para +Y.
"""
from json import dumps
from math import atan2, cos, degrees, pi, sin, tan, tau
from pathlib import Path
from random import Random

PIPE = Path(__file__).resolve().parent / "Pipe"
PIPE.mkdir(exist_ok=True)

APOTEMA = 3.30                          # centro até o meio de um lado
RISE, RUN, DEGRAUS = 3.16/18, .272, 17  # 17 pisos e 18 espelhos, da cota 25,90 até 22,74
LARGURA, MURETA = 2.0, .30

M = {   # cor sRGB, rugosidade, metal
    "Pedra_Quente": ((.56,.49,.43), .95, 0), "Pedra_Media": ((.50,.44,.39), .95, 0), "Pedra_Escura": ((.43,.38,.35), .95, 0),
    "Pedra_Clara": ((.62,.55,.48), .95, 0), "Pedra_Musgo": ((.49,.45,.34), .95, 0), "Junta_Musgo": ((.35,.33,.21), 1, 0),
    "Madeira_Media": ((.47,.35,.24), .95, 0), "Madeira_Clara": ((.56,.43,.30), .95, 0), "Madeira_Escura": ((.38,.28,.19), .95, 0),
    "Ferro_Escuro": ((.23,.20,.19), .6, .3), "Ferro_Medio": ((.31,.27,.25), .6, .3),
    "Latao": ((.62,.43,.19), .4, .5), "Latao_Claro": ((.80,.60,.30), .35, .5), "Latao_Escuro": ((.42,.28,.13), .5, .5), "Lente": ((.50,.71,.80), .2, 0),
    "Rocha_Media": ((.48,.42,.38), .95, 0), "Rocha_Clara": ((.55,.48,.43), .95, 0), "Rocha_Escura": ((.40,.35,.33), .95, 0),
    "Folha_Escura": ((.21,.27,.11), 1, 0), "Folha_Media": ((.32,.39,.15), 1, 0), "Folha_Clara": ((.45,.51,.21), 1, 0),
    "Petala_Amarela": ((.93,.75,.17), 1, 0), "Petala_Ouro": ((.80,.58,.12), 1, 0), "Petala_Lilas": ((.58,.44,.64), 1, 0), "Petala_Roxa": ((.44,.32,.52), 1, 0),
    "Petala_Creme": ((.95,.91,.76), 1, 0), "Colisao": ((.6,.5,.7), 1, 0),
}
PEDRAS = ["Pedra_Media","Pedra_Quente","Pedra_Media","Pedra_Escura","Pedra_Clara","Pedra_Quente","Pedra_Quente","Pedra_Media","Pedra_Musgo"]


def f(v):
    if isinstance(v, tuple): return "(" + ",".join(map(f, v)) + ")"
    if isinstance(v, list): return "[" + ",".join(map(f, v)) + "]"
    return (f"{v:.4f}".rstrip("0").rstrip(".") or "0").replace("-0,", "0,") if isinstance(v, float) else str(v)


class Peca:
    def __init__(self, nome):
        self.nome, self.linhas, self.partes = nome, ['units("m")', "flat()"], []

    def add(self, nome, expr, material):
        cor, rug, metal = M[material]
        self.linhas.append(f'{nome} = {expr} | mat("{material}",color={f(cor)},roughness={f(rug)},metallic={f(metal)})')
        self.partes.append(nome)

    def salvar(self):
        self.linhas.append(f'group("{self.nome}",{dumps(self.partes)})')
        (PIPE / f"{self.nome}.pipe").write_text("\n".join(self.linhas) + "\n")
        print(self.nome, len(self.partes))


def bloco(s, at, rot=None, chanfro=0.0):      # at = centro da base (no Sculta a caixa nasce centrada)
    at = (at[0], at[1], at[2]+s[2]/2)
    e = f"box{f(tuple(map(float, s)))}"
    if chanfro: e += f" | bevel(all,{f(chanfro)},segs=1)"
    if rot: e += f" | rot{f(tuple(map(float, rot)))}"
    return e + f" | move{f(tuple(map(float, at)))}"


def haste(r, h, x, y, z, lados=4):       # cilindro apoiado em z
    return f"cyl({f(float(r))},{f(float(h))},segs={lados}) | move{f((float(x), float(y), float(z+h/2)))}"


def prisma(pts, z0, z1, chanfro=0.0):
    e = f"extrude2d({f([tuple(map(float, p)) for p in pts])},{f(float(z0))},{f(float(z1))})"
    return e + (f" | bevel(top_rim,{f(chanfro)},segs=1)" if chanfro else "")


def perfil(pts, x0, x1):                # contorno em (Y,Z) estendido ao longo de X
    return prisma(pts, x0, x1) + " | rot(90,0,90)"


def octogono(a):
    r = a / cos(pi/8)
    return [(r*cos(pi/8+tau*i/8), r*sin(pi/8+tau*i/8)) for i in range(8)]


def recorta(poly, n, d):                # mantém p.n <= d
    out = []
    for i, p in enumerate(poly):
        q = poly[(i+1) % len(poly)]
        a, b = p[0]*n[0]+p[1]*n[1]-d, q[0]*n[0]+q[1]*n[1]-d
        if a <= 0: out.append(p)
        if a*b < 0: t = a/(a-b); out.append((p[0]+t*(q[0]-p[0]), p[1]+t*(q[1]-p[1])))
    return out


def limpa(poly, m=.05):                 # funde vértices muito próximos
    out = []
    for p in poly:
        if not out or (p[0]-out[-1][0])**2+(p[1]-out[-1][1])**2 > m*m: out.append(p)
    if len(out) > 1 and (out[0][0]-out[-1][0])**2+(out[0][1]-out[-1][1])**2 <= m*m: out.pop()
    return out


def lajes(borda, n, rnd, junta):        # Voronoi relaxado: pedras irregulares que se encaixam
    a = APOTEMA
    pts = []
    while len(pts) < n:
        p = (rnd.uniform(-a, a), rnd.uniform(-a, a))
        if len(recorta([p], (1,0), 99)) and all(p[0]*cos(tau*i/8)+p[1]*sin(tau*i/8) < 2.8 for i in range(8)): pts.append(p)
    def celula(i, folga):
        poly = borda
        for j, q in enumerate(pts):
            if i == j or not poly: continue
            dx, dy = q[0]-pts[i][0], q[1]-pts[i][1]; L = (dx*dx+dy*dy)**.5
            poly = recorta(poly, (dx/L, dy/L), ((q[0]**2+q[1]**2-pts[i][0]**2-pts[i][1]**2)/2)/L-folga)
        return poly
    for _ in range(3):
        novos = []
        for i in range(n):
            c = celula(i, 0); k = len(c)
            novos.append((sum(p[0] for p in c)/k, sum(p[1] for p in c)/k))
        pts = novos
    return [limpa(celula(i, junta/2)) for i in range(n)]


# ---------------------------------------------------------------- plataforma
def plataforma():
    rnd = Random(7); p = Peca("Mirante_Plataforma")
    p.add("nucleo", prisma(octogono(APOTEMA-.10), -1.7, -.035), "Junta_Musgo")
    for i, poly in enumerate(lajes(octogono(APOTEMA-.36), 46, rnd, .05)):
        p.add(f"laje_{i:02}", prisma(poly, -.14, rnd.uniform(-.012, .006), .016), rnd.choice(PEDRAS))
    h = .28
    for lado in range(8):
        ang = tau*lado/8
        ux, uy, tx, ty = cos(ang), sin(ang), -sin(ang), cos(ang)
        for fiada in range(4):
            n = 4 if fiada % 2 == 0 else 3
            cortes = [-1.0]+sorted(-1+2*(k+rnd.uniform(-.16, .16))/n for k in range(1, n))+[1.0]
            for k in range(n):
                fora = APOTEMA+(.03 if fiada == 0 else rnd.uniform(-.03, .012)); dentro = APOTEMA-.34
                pts = []
                for a, s, g in ((dentro, cortes[k], .010), (fora, cortes[k], .010), (fora, cortes[k+1], -.010), (dentro, cortes[k+1], -.010)):
                    L = a*tan(pi/8)*s+g
                    pts.append((ux*a+tx*L, uy*a+ty*L))
                topo = -fiada*h-(0 if fiada else rnd.uniform(-.004, .008))
                e = f"extrude2d({f(pts)},{f(topo-h+.016)},{f(topo)}) | bevel(all,.018,segs=1)"
                p.add(f"bloco_{lado}_{fiada}_{k}", e, rnd.choice(PEDRAS))
    p.salvar()


# ---------------------------------------------------------------- escada com muretas
def escada():
    rnd = Random(19); p = Peca("Mirante_Escada")
    y0, m = -APOTEMA, LARGURA/2
    fim = y0-DEGRAUS*RUN
    p.add("nucleo", perfil([(y0+.05,-.30),(y0+.05,-1.6),(fim+.04,-19*RISE-.5),(fim+.04,-18*RISE-.02)], -m-.05, m+.05), "Junta_Musgo")
    for k in range(1, DEGRAUS+1):
        n = 2 if k % 3 == 0 else 3
        cortes = [-m]+[-m+LARGURA*(j+rnd.uniform(-.14, .14))/n for j in range(1, n)]+[m]
        for j in range(n):
            w = cortes[j+1]-cortes[j]-.014
            fundo = RUN+.10
            p.add(f"degrau_{k:02}_{j}", bloco((w, fundo, .24), ((cortes[j]+cortes[j+1])/2, y0-k*RUN+fundo/2+rnd.uniform(-.006,.006), -k*RISE-.24), None, .016), rnd.choice(PEDRAS))
    # muretas: blocos em paralelogramo acompanhando a linha dos focinhos, duas fiadas
    linha = lambda y: (y-y0)*RISE/RUN
    for lado, x in (("o", -m-MURETA), ("e", m)):
        ys = [y0+.02]
        while ys[-1]-.50 > fim+.30: ys.append(ys[-1]-rnd.uniform(.42, .56))
        ys.append(fim+.02)
        for i in range(len(ys)-1):
            a, b = ys[i]-.007, ys[i+1]+.007
            topo = .26+rnd.uniform(-.012, .012); meio = -.10
            for nome, t, d, folga in (("capa", topo, meio+.012, 0), ("base", meio, -1.05, .018)):
                pts = [(a, linha(a)+d), (b, linha(b)+d), (b, linha(b)+t), (a, linha(a)+t)]
                p.add(f"mureta_{lado}_{nome}_{i}", perfil(pts, x+folga, x+MURETA-folga) + " | bevel(all,.016,segs=1)", rnd.choice(PEDRAS))
        base = -18*RISE
        p.add(f"arranque_{lado}", bloco((MURETA+.06, .38, .85), (x+MURETA/2, fim-.17, base-.45), None, .022), "Pedra_Quente")
    p.salvar()


# ---------------------------------------------------------------- guarda-corpo
def guarda():
    rnd = Random(31); p = Peca("Mirante_Guarda")
    v = octogono(APOTEMA-.19)
    for i, (x, y) in enumerate(v):
        g = degrees(atan2(y, x))
        p.add(f"poste_{i}", bloco((.30, .30, 1.06), (x, y, -.03), (0, 0, g+rnd.uniform(-2, 2)), .022), rnd.choice(["Madeira_Media","Madeira_Clara","Madeira_Media"]))
        p.add(f"topo_{i}", f"extrude2d({f([(-.13,-.13),(.13,-.13),(.13,.13),(-.13,.13)])},0,.05) | bevel(top_rim,.035,segs=1) | rot(0,0,{f(g)}) | move{f((x,y,1.025))}", "Madeira_Clara")
        for s, z in ((0, .27), (1, .92)):    # cinta de encaixe escura junto às travessas
            p.add(f"cinta_{i}_{s}", bloco((.312, .312, .035), (x, y, z-.0), (0, 0, g)), "Madeira_Escura")
    for i in range(8):
        a, b = v[i], v[(i+1) % 8]
        if a[1] < -2.8 and b[1] < -2.8: continue          # lado aberto para a escada
        cx, cy = (a[0]+b[0])/2, (a[1]+b[1])/2
        L = ((a[0]-b[0])**2+(a[1]-b[1])**2)**.5; g = degrees(atan2(b[1]-a[1], b[0]-a[0]))
        for s, z in ((0, .40), (1, .78)):
            p.add(f"travessa_{i}_{s}", f"box{f((L-.12,.11,.15))} | bevel(all,.014,segs=1) | rot(0,{f(rnd.uniform(-.7,.7))},{f(g)}) | move{f((cx,cy,z+rnd.uniform(-.012,.012)))}", ["Madeira_Media","Madeira_Clara"][s] if i % 3 else "Madeira_Media")
    p.salvar()


# ---------------------------------------------------------------- luneta (três peças com pivô)
def luneta():
    b = Peca("Luneta_Base")
    b.add("sapata", bloco((.66,.66,.07), (0,0,0), None, .018), "Ferro_Escuro")
    b.add("degrau", bloco((.50,.50,.08), (0,0,.065), None, .025), "Ferro_Medio")
    for i, (x, y) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
        b.add(f"parafuso_{i}", haste(.032,.035,x*.285,y*.285,.065,6), "Latao_Escuro")
    oct8 = lambda r: [(r*cos(pi/8+tau*i/8), r*sin(pi/8+tau*i/8)) for i in range(8)]
    b.add("rodape", f"loft({f([(.14,oct8(.255)),(.20,oct8(.255)),(.25,oct8(.215))])})", "Ferro_Escuro")
    b.add("coluna", f"loft({f([(.24,oct8(.205)),(.98,oct8(.150))])})", "Ferro_Medio")
    b.add("gola", f"loft({f([(.97,oct8(.150)),(1.03,oct8(.20)),(1.06,oct8(.20))])})", "Ferro_Escuro")
    b.add("prato", "revolve([(0,1.05),(.275,1.05),(.30,1.07),(.30,1.115),(.275,1.135),(0,1.135)],segs=16)", "Latao")
    b.add("aro", "revolve([(0,1.13),(.20,1.13),(.20,1.155),(0,1.155)],segs=16)", "Latao_Escuro")
    b.salvar()

    g = Peca("Luneta_Garfo")            # origem no prato; o eixo do tubo fica a 0,40 m
    g.add("pescoco", haste(.085,.07,0,0,0,8), "Ferro_Escuro")
    g.add("travessa", bloco((.44,.13,.075), (0,0,.055), None, .015), "Ferro_Medio")
    for lado, s in (("e", -1), ("d", 1)):
        pts = [(-.065,.10),(.065,.10),(.075,.36),(.055,.455),(0,.48),(-.055,.455),(-.075,.36)]
        x0 = .175 if s > 0 else -.22
        g.add(f"braco_{lado}", perfil(pts, x0, x0+.045), "Ferro_Medio")
        g.add(f"eixo_{lado}", f"cyl(.042,.035,segs=8,axis=x) | move{f((s*.225, 0., .40))}", "Latao_Claro")
        g.add(f"mao_francesa_{lado}", bloco((.05,.10,.10), (s*.17,0,.115), (0, s*45, 0)), "Ferro_Escuro")
    g.salvar()

    t = Peca("Luneta_Tubo")             # origem no eixo de inclinação
    rev = lambda pts, n=12: f"revolve({f([tuple(map(float,q)) for q in pts])},segs={n}) | rot(-90,0,0)"
    t.add("corpo", rev([(0,-.28),(.112,-.28),(.172,.66),(0,.66)]), "Latao")
    t.add("cinta_meio", rev([(0,-.05),(.136,-.05),(.139,.05),(0,.05)]), "Latao_Escuro")
    t.add("campana", rev([(.165,.62),(.196,.66),(.206,.86),(.176,.86),(.176,.80),(0,.80),(0,.62)]), "Latao")
    t.add("aro_objetiva", rev([(.172,.84),(.218,.84),(.224,.875),(.218,.905),(.172,.905)] ), "Latao_Claro")
    t.add("lente", rev([(0,.79),(.174,.79),(.174,.83),(.11,.852),(0,.862)]), "Lente")
    t.add("anel_a", rev([(0,.60),(.186,.60),(.189,.645),(0,.645)]), "Latao_Claro")
    t.add("anel_b", rev([(0,-.31),(.124,-.31),(.128,-.255),(0,-.255)]), "Latao_Claro")
    t.add("tubo_medio", rev([(0,-.56),(.078,-.56),(.088,-.30),(0,-.30)]), "Latao")
    t.add("anel_c", rev([(0,-.585),(.092,-.585),(.094,-.54),(0,-.54)]), "Latao_Claro")
    t.add("tubo_fino", rev([(0,-.74),(.052,-.74),(.060,-.57),(0,-.57)]), "Latao_Escuro")
    t.add("ocular", rev([(0,-.81),(.052,-.81),(.080,-.80),(.080,-.755),(.058,-.725),(0,-.725)]), "Latao_Claro")
    t.salvar()


# ---------------------------------------------------------------- rochas facetadas
def rocha(rnd, w, d, h, tombo=10):
    """Caixa talhada por planos inclinados: faces largas e quinas vivas, com o fundo enterrado."""
    e = f"box{f((float(w), float(d), float(2*h)))}"
    fase = rnd.uniform(0, 360)
    def corte(az, polar, dist):         # tira tudo além do plano de normal (az, polar), a dist da origem
        a, q = az*pi/180, polar*pi/180
        n = (sin(q)*cos(a), sin(q)*sin(a), cos(q))
        return f" | cut(box(8,8,8) | rot(0,{f(float(polar))},{f(float(az))}) | move{f(tuple(c*(dist+4) for c in n))})"
    def alcance(az, polar, k):          # distância proporcional ao elipsoide da pedra
        a, q = az*pi/180, polar*pi/180
        return k*((w/2*sin(q)*cos(a))**2+(d/2*sin(q)*sin(a))**2+(h*cos(q))**2)**.5
    for i in range(7):                  # flancos
        az, po = fase+360*(i+rnd.uniform(-.25,.25))/7, rnd.uniform(66, 84)
        e += corte(az, po, alcance(az, po, rnd.uniform(.86, 1.0)))
    for i in range(5):                  # ombros
        az, po = fase+25+72*(i+rnd.uniform(-.25,.25)), rnd.uniform(34, 52)
        e += corte(az, po, alcance(az, po, rnd.uniform(.86, .98)))
    az, po = rnd.uniform(0, 360), rnd.uniform(tombo*.5, tombo)
    return e + corte(az, po, alcance(az, po, .90))


def rochas():
    receitas = {
        "Rocha_Larga":  [((0,0,0),2.6,1.8,.95,"Rocha_Media"),((1.0,-.55,0),1.3,1.1,.55,"Rocha_Clara"),((-1.1,.35,0),1.2,1.0,.50,"Rocha_Escura")],
        "Rocha_Alta":   [((0,0,0),1.6,1.4,1.55,"Rocha_Media"),((.70,-.50,0),1.1,1.0,.95,"Rocha_Clara"),((-.70,-.35,0),1.0,.95,.55,"Rocha_Escura")],
        "Rocha_Costao": [((0,0,0),2.2,1.7,2.3,"Rocha_Media"),((1.2,-.3,-.5),1.7,1.5,2.0,"Rocha_Escura"),((-1.15,-.2,-.3),1.5,1.4,1.6,"Rocha_Clara"),((.35,-1.0,-.4),1.4,1.1,1.3,"Rocha_Media")],
        "Rocha_Media":  [((0,0,0),1.2,.95,.55,"Rocha_Media")],
        "Rocha_Pequena":[((0,0,0),.60,.48,.28,"Rocha_Clara")],
    }
    for k, (nome, partes) in enumerate(receitas.items()):
        rnd = Random(100+k); p = Peca(nome)
        for i, (at, w, d, h, cor) in enumerate(partes):
            p.add(f"pedra_{i}", f"{rocha(rnd, w, d, h, 16)} | move{f(tuple(map(float, at)))}", cor)
        p.salvar()
    rnd = Random(140); p = Peca("Pedrinhas")
    for i, (x, y, w) in enumerate(((0,0,.30),(.34,.12,.20),(-.26,.22,.17),(.12,-.30,.15),(-.34,-.16,.22),(.50,-.20,.12))):
        p.add(f"pedra_{i}", f"{rocha(rnd, w, w*.85, w*.55, 20)} | move{f((float(x),float(y),0.))}", ["Rocha_Media","Rocha_Clara","Rocha_Escura"][i % 3])
    p.salvar()


# ---------------------------------------------------------------- plantas: tufos de folhas quadradas, como pixels
def esfera(rnd, n):                     # pontos bem espalhados, sem o hemisfério de baixo
    for i in range(n):
        z = 1-1.25*(i+.5)/n; r = max(0, 1-z*z)**.5; a = i*2.39996+rnd.uniform(-.2,.2)
        yield r*cos(a), r*sin(a), z


def tufo(p, rnd, nome, c, r, n, tons, lado=.085):
    p.add(f"{nome}_miolo", f"icosphere({f(r*.80)},subdiv=1) | scale(1,1,.85) | move{f(tuple(map(float, c)))}", "Folha_Escura")
    grupos = {}
    for x, y, z in esfera(rnd, n):
        k = rnd.uniform(.86, 1.10); s = lado*rnd.uniform(.75, 1.2)
        cor = tons[2] if z > .45 and rnd.random() < .7 else tons[1] if z > -.05 or rnd.random() < .4 else tons[0]
        e = f"box{f((s,s,.028))} | rot{f((rnd.uniform(-38,38),rnd.uniform(-38,38),rnd.uniform(0,90)))} | move{f((c[0]+x*r*k,c[1]+y*r*k,c[2]+z*r*k*.88))}"
        grupos.setdefault(cor, []).append(e)
    for cor, itens in grupos.items():
        for j, e in enumerate(itens): p.add(f"{nome}_{cor[6:].lower()}_{j}", e, cor)


def plantas():
    F = ("Folha_Escura", "Folha_Media", "Folha_Clara")
    for nome, seed, bolas in (("Arbusto_Largo", 51, [((0,0,.40),.44,120),((.44,.10,.28),.32,66),((-.42,-.06,.26),.31,62)]),
                              ("Arbusto_Baixo", 52, [((0,0,.22),.28,64),((.27,-.08,.15),.20,36)])):
        rnd = Random(seed); p = Peca(nome)
        for i, (c, r, n) in enumerate(bolas): tufo(p, rnd, f"t{i}", c, r, n, F)
        p.salvar()

    rnd = Random(61); p = Peca("Flor_Amarela")
    tufo(p, rnd, "t0", (0,0,.24), .30, 46, F); tufo(p, rnd, "t1", (.30,.06,.18), .21, 26, F)
    for i in range(22):
        a, q = i*2.39996, .05+.30*((i+.5)/22)**.5
        x, y = q*cos(a)+(.13 if i % 2 else 0), q*sin(a); z = .58-.75*q+rnd.uniform(-.03,.07)
        p.add(f"haste_{i}", haste(.009,z-.15,x,y,.15), "Folha_Media")
        p.add(f"flor_{i}", bloco((.075,.075,.05), (x,y,z), (rnd.uniform(-18,18),rnd.uniform(-18,18),rnd.uniform(0,90))), "Petala_Amarela" if i % 4 else "Petala_Ouro")
        p.add(f"miolo_{i}", bloco((.034,.034,.03), (x,y,z+.042)), "Petala_Ouro" if i % 4 else "Petala_Amarela")
    p.salvar()

    rnd = Random(62); p = Peca("Flor_Lilas")
    tufo(p, rnd, "t0", (0,0,.13), .24, 34, F, .09)
    for i in range(20):
        a, q = i*2.39996, .29*((i+.5)/20)**.5
        x, y, h = q*cos(a), q*sin(a), rnd.uniform(.34, .52)-q*.35
        p.add(f"haste_{i}", haste(.009,h-.08,x,y,.08), "Folha_Media")
        for j in range(4):
            s = (.066,.074,.060,.040)[j]
            p.add(f"espiga_{i}_{j}", bloco((s,s,.046), (x+rnd.uniform(-.012,.012),y+rnd.uniform(-.012,.012),h-.02+j*.048), (0,0,rnd.uniform(0,90))), ["Petala_Roxa","Petala_Lilas","Petala_Lilas","Petala_Lilas"][j] if i % 3 else "Petala_Roxa")
    p.salvar()

    rnd = Random(63); p = Peca("Flor_Branca")
    tufo(p, rnd, "t0", (0,0,.07), .14, 30, F, .052)
    for i in range(9):
        a, q = i*2.39996, .17*((i+.5)/9)**.5
        x, y, h = q*cos(a), q*sin(a), rnd.uniform(.20, .31)
        p.add(f"haste_{i}", haste(.007,h-.02,x,y,.02), "Folha_Clara")
        g = rnd.uniform(0, 90)
        p.add(f"petala_{i}_a", bloco((.085,.034,.022), (x,y,h), (0,0,g)), "Petala_Creme")
        p.add(f"petala_{i}_b", bloco((.034,.085,.022), (x,y,h+.002), (0,0,g)), "Petala_Creme")
        p.add(f"miolo_{i}", bloco((.032,.032,.025), (x,y,h+.018), (0,0,g)), "Petala_Amarela")
    p.salvar()


# ---------------------------------------------------------------- colisão
def colisao():
    y0 = -APOTEMA; base = -18*RISE
    # A cápsula de Nilo anda acima do plano inclinado (skin 3 cm + raio 30 cm): a rampa passa pela meia altura dos degraus
    # e recua isso, para a sola ficar no degrau. No alto ela entra 27 cm no piso, sem ressalto. Mesma conta da spec 238.
    inc, m = RISE/RUN, LARGURA/2
    baixa = RISE/2+.03+.3*((1+inc**2)**.5-1)
    alto, ponta = y0+baixa/inc, y0+(base-.45+baixa)/inc        # segue 45 cm abaixo do último degrau, até dentro do chão
    c = Peca("COL_Mirante_Piso")
    v = octogono(APOTEMA)
    k = next(k for k in range(8) if v[k][1] < y0+.01 and v[(k+1) % 8][1] < y0+.01)     # lado da escada
    s = 1 if v[k][0] < 0 else -1
    c.add("piso", prisma(v[:k+1]+[(-s*m, y0), (-s*m, alto), (s*m, alto), (s*m, y0)]+v[k+1:], -1.6, 0), "Colisao")
    c.salvar()
    c = Peca("COL_Mirante_Rampa")          # separada do piso: entra na lista de rampas do jogador
    c.add("rampa", perfil([(alto,0), (alto,-1.6), (ponta,base-1.2), (ponta,base-.45)], -m, m), "Colisao")
    c.salvar()
    c = Peca("COL_Mirante_Guarda")
    v = octogono(APOTEMA-.19)
    for i in range(8):
        a, b = v[i], v[(i+1) % 8]
        if a[1] < -2.8 and b[1] < -2.8: continue
        L = ((a[0]-b[0])**2+(a[1]-b[1])**2)**.5
        c.add(f"travessa_{i}", bloco((L+.2,.20,1.3), ((a[0]+b[0])/2,(a[1]+b[1])/2,-.2), (0,0,degrees(atan2(b[1]-a[1], b[0]-a[0])))), "Colisao")
    linha = lambda y: (y-y0)*RISE/RUN
    fim = y0-DEGRAUS*RUN-.36
    for lado, x in (("o", -LARGURA/2-MURETA), ("e", LARGURA/2)):
        c.add(f"mureta_{lado}", perfil([(y0+.3,-1.2),(fim,linha(fim)-.9),(fim,linha(fim)+.95),(y0+.3,.95)], x, x+MURETA), "Colisao")
    c.salvar()


if __name__ == "__main__":      # escadas.py e muros.py (spec 238) importam as funções daqui
    plataforma(); escada(); guarda(); luneta(); rochas(); plantas(); colisao()
