"""Gera a gruta inteira da spec 235 em Sculta-Pipe, a partir da planta (metros, Z para cima).

A câmera do jogo é isométrica fixa e olha do sudoeste (spec 223). Por isso as paredes ao norte e a leste
são altas e as do lado da câmera são bordas baixas. Cada nível é a união dos eixos das galerias com as salas.

Uso:  uv run --with shapely python gruta.py [--render]
Saídas: Pipe/Gruta/*.pipe, output/Dungeon235/Gruta/*.glb e output/Dungeon235/Gruta/montagem.json
"""
from json import dumps
from math import atan2, cos, degrees, floor, hypot, pi, sin, tau
from pathlib import Path
from random import Random
import subprocess
import sys

from shapely.geometry import LineString, Point, Polygon, box as sbox
from shapely.geometry.polygon import orient
from shapely.ops import unary_union
from shapely.prepared import prep

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[3]
PIPE = HERE / "Pipe" / "Gruta"
OUT = REPO / "output" / "Dungeon235" / "Gruta"
SCULTA = next(Path.home().glob(".npm/_npx/*/node_modules/sculta-3d/bin/sculta.mjs"), None)
ORIGIN = (400.0, 16.0)      # mundo Unity (x, z) da raiz do prefab; a raiz fica em y = -24
N1, N2, ALTA, AGUA = 0.0, -5.5, -3.3, -5.85
MEIA = 1.25                 # meia largura das galerias
VIEW = (0.70711, 0.70711)   # direção em planta para onde a câmera olha
rng = Random(235)

MATS = {
    "Ardosia_Quente": ((.33,.35,.37), .95), "Ardosia_Neutra": ((.31,.37,.44), .89),
    "Ardosia_Umida": ((.24,.34,.41), .55), "Ardosia_Sul": ((.35,.40,.46), .83),
    "Basalto": ((.23,.28,.35), .91), "Basalto_Violeta": ((.27,.25,.37), .80),
    "Piso_Mina": ((.47,.43,.38), .95), "Piso_Mina_Escuro": ((.41,.37,.33), .95),
    "Piso_Molhado": ((.31,.37,.41), .50), "Piso_Veios": ((.29,.30,.39), .55),
    "Laje_Cinza": ((.42,.41,.40), .86), "Laje_Quente": ((.52,.47,.40), .95),
    "Laje_Molhada": ((.35,.42,.46), .45), "Cascalho": ((.38,.36,.33), .95),
    "Submerso_Raso": ((.40,.47,.45), .60), "Submerso_Meio": ((.27,.36,.38), .60), "Submerso_Fundo": ((.16,.22,.28), .60),
    "Madeira_Cerne": ((.38,.29,.22), .91), "Madeira_Cinza": ((.46,.40,.33), .94),
    "Madeira_Clara": ((.52,.44,.35), .95), "Madeira_Fim": ((.32,.26,.22), .95),
    "Ferro_Mina": ((.27,.29,.29), .64, .69), "Ferro_Ferrugem": ((.39,.25,.19), .87, .36),
    "Agua": ((.13,.39,.49), .19, 0, .6), "Luz_Dia": ((.80,.88,.92), .9, 0, 1, (.55,.66,.72)),
    "Colisao": ((.63,.51,.68), .95), "Vao_Escuro": ((.012,.012,.016), 1), "Terra_Leira": ((.27,.17,.10), 1), "Folha_Muda": ((.20,.42,.13), .9), "Folha_Clara": ((.38,.56,.18), .9), "Vidro_Ambar": ((1.0,.74,.38), .3, 0, 1, (.9,.5,.2)), "Tinta_Placa": ((.80,.74,.60), .95),
}
ROCHAS = {1: ("Ardosia_Neutra","Ardosia_Sul","Ardosia_Quente","Basalto","Ardosia_Quente"),
          2: ("Ardosia_Neutra","Ardosia_Umida","Ardosia_Sul","Ardosia_Umida","Basalto"),
          3: ("Basalto","Basalto_Violeta","Ardosia_Umida","Basalto_Violeta","Basalto")}


# ---------------------------------------------------------------- Sculta-Pipe
def fmt(v):
    if isinstance(v, (tuple, list)):
        a, b = ("(", ")") if isinstance(v, tuple) else ("[", "]")
        return a + ",".join(map(fmt, v)) + b
    return (f"{v:.4f}".rstrip("0").rstrip(".") or "0").replace("-0", "-0") if isinstance(v, float) else str(v)


def mat(name):
    color, rough, *rest = MATS[name]
    metal, alpha, emit = rest + [0, 1, (0,0,0)][len(rest):]
    extra = (f",emissive={fmt(emit)}" if any(emit) else "") + (",double_sided=true" if alpha < 1 else "")
    return f' | mat("{name}",color={fmt(color)},roughness={fmt(rough)},metallic={fmt(metal)},alpha={fmt(alpha)}{extra})'


class Piece:
    all = {}

    def __init__(self, name):
        self.name, self.lines = name, []
        Piece.all[name] = self

    def add(self, label, expr, material):
        self.lines.append(f"{label}_{len(self.lines)+1:03d} = {expr}{mat(material)}")

    def save(self):
        (PIPE / f"{self.name}.pipe").write_text("\n".join(['units("m")', "flat()"] + self.lines) + "\n")


def piece(name):
    return Piece.all.get(name) or Piece(name)


def box(s, at, rot=None, edge=0):
    return (f"box{fmt(s)}" + (f" | bevel(all,{fmt(edge)},segs=1)" if edge else "")
            + (f" | rot{fmt(rot)}" if rot else "") + f" | move{fmt(at)}")


def cyl(r, h, at, axis="z", sides=10):
    return f"cyl({fmt(r)},{fmt(h)},segs={sides},axis={axis}) | move{fmt(at)}"


def slab(poly, z0, z1):
    """Laje a partir de um polígono do shapely, com furos."""
    poly = Polygon(poly.exterior, [h for h in poly.interiors if Polygon(h).area > .02])
    ring = [(float(x), float(y)) for x, y in poly.exterior.coords[:-1]]
    holes = [[(float(x), float(y)) for x, y in h.coords[:-1]] for h in poly.interiors]
    return f"extrude2d({fmt(ring)},{fmt(z0)},{fmt(z1)}" + (f",holes={fmt(holes)}" if holes else "") + ")"


def rock(cx, cy, z0, z1, along, deep, angle, lean=.10, top=.80, n=8, seed=0):
    """Bloco de ardósia facetado. Eixo X local acompanha a parede; a inclinação corre nesse eixo."""
    r = Random(seed or rng.random())
    phase = r.uniform(0, tau)
    ring = [(along/2*cos(tau*i/n+phase)*r.uniform(.93,1.10), deep/2*sin(tau*i/n+phase)*r.uniform(.90,1.12)) for i in range(n)]
    # superelipse: aproxima o contorno de uma laje, para as paredes fecharem entre si
    ring = [(x*(1+.22*abs(sin(2*atan2(y/deep, x/along)))), y*(1+.22*abs(sin(2*atan2(y/deep, x/along))))) for x, y in ring]
    h, layers = z1-z0, []
    for t, s in ((0,.97),(.22,1.03),(.60,(1+top)/2+.03),(1,top)):
        j = .05 if 0 < t < 1 else .03
        layers.append((z0+h*t, [(x*s+along*lean*t+along*r.uniform(-j,j), y*s+deep*.05*t+deep*r.uniform(-j,j)) for x, y in ring]))
    return f"loft({fmt(layers)}) | rot(0,0,{fmt(degrees(angle))}) | move({fmt(cx)},{fmt(cy)},0)"


# ---------------------------------------------------------------- planta
def p(x, z):
    return (x-ORIGIN[0], z-ORIGIN[1])


def way(*pts, w=MEIA):
    return LineString([p(*q) for q in pts]).buffer(w, quad_segs=2, join_style=1)


def room(x, z, rx, rz, n=10, turn=.2):
    return Polygon([p(x+rx*cos(tau*i/n+turn), z+rz*sin(tau*i/n+turn)) for i in range(n)])


def rect(x0, z0, x1, z1):
    return sbox(*p(x0, z0), *p(x1, z1))


NODES = {   # nome: (x, z, piso)
    "Chegada_Encosta": (405.9,37.2,N1), "Entroncamento": (401.9,28.1,N1), "Escoras_Antigas": (388.8,31.0,N1),
    "Desabamento": (379.2,21.6,N1), "Vagonetes": (390.2,21.2,N1), "Placa": (400.0,22.4,N1), "Tres_Escoras_Alta": (415.2,21.6,N1),
    "Polia_Quebrada": (418.4,10.4,N1), "Poco_Bomba_Alto": (406.7,-2.2,N1), "Galeria_Selada": (394.6,-7.2,N1),
    "Juncao_Norte": (413.5,36.4,N1), "Sob_o_Estreito": (399.6,71.5,N1), "Chegada_Ilhota": (399.1,87.4,N1),
    "Bombas": (387.3,5.7,N2), "Margem": (394.3,24.0,N2), "Margem_Baixa": (399.3,9.5,N2), "Ponte_Leste": (409.6,9.7,N2),
    "Tres_Escoras_Baixa": (415.6,7.4,N2), "Ventilacao": (417.7,15.4,N2), "Galeria_Alta": (404.5,27.9,ALTA), "Cachoeira": (412.0,25.4,ALTA),
    "Antigo_Ramal": (384.6,-5.8,N2), "Camara_dos_Veios": (395.5,-15.2,N2), "Retorno_dos_Veios": (409.5,-10.5,N2),
}

nivel1 = [
    way((405.9,36.5),(403.6,32.0),(401.9,28.1)), rect(404.2,35.4,407.7,41.3),                      # entrada da encosta
    way((401.9,28.1),(395.2,31.4),(388.8,31.0)), way((388.8,31.0),(385.3,26.6),(386.2,22.0),(390.2,21.2)),
    way((388.8,31.0),(383.6,30.0),(379.6,26.2),(379.2,21.6)), room(379.2,21.4,1.7,1.7),            # desabamento
    way((390.2,21.2),(395.2,18.6),(400.0,22.4)), room(390.2,21.3,2.9,2.4), rect(386.3,18.32,388.7,21.0),
    way((401.9,28.1),(403.0,25.2),(400.0,22.4)), room(400.2,22.6,2.3,2.0), room(401.9,28.3,1.9,1.7),
    way((400.0,22.4),(405.2,21.2),(410.6,19.8),(415.2,21.6)), room(415.4,21.4,2.2,2.0),
    way((415.2,21.6),(418.9,15.6),(418.4,10.4)), room(418.4,10.6,2.0,2.1),
    way((400.0,22.4),(399.8,15.0),(400.1,8.1),(400.6,2.6),(402.6,-2.2),(406.7,-2.2)), rect(405.45,-3.4,407.85,-.9),
    way((402.6,-2.2),(400.4,-5.8),(394.6,-7.2)), room(394.9,-7.2,1.9,1.7),                         # galeria selada
    way((401.9,28.1),(408.4,30.0),(410.4,33.4),(410.9,36.0),(413.5,36.4)), room(413.4,36.8,2.1,2.1), rect(412.3,34.6,414.7,37.0),
    way((413.5,36.4),(417.8,34.4),(418.2,27.0),(415.2,21.6)),
    way((413.5,36.4),(413.4,40.0),(409.8,43.8),(403.5,47.8),(399.2,54.2),(398.7,63.5),(399.6,71.5),(398.4,80.0),(399.1,87.6)),
    room(399.9,71.3,2.7,2.5), room(399.1,87.7,1.9,2.3),
]
nivel2 = [
    room(387.3,5.6,3.1,2.9), way((387.3,5.7),(391.4,6.4),(392.2,11.0),(392.2,20.3),(394.3,24.0)), room(394.2,23.8,1.9,1.7),
    way((391.4,6.4),(395.0,7.0),(399.3,9.5)), Polygon([p(*q) for q in ((398.0,7.9),(401.0,8.3),(401.0,10.9),(398.4,11.3))]),
    Polygon([p(*q) for q in ((408.2,8.3),(410.8,8.0),(411.2,11.0),(408.2,10.9))]),
    way((409.6,9.7),(412.6,8.9),(415.6,7.4),(417.9,11.2),(417.7,15.4)), room(415.6,7.5,2.2,2.0), room(417.7,15.2,1.5,1.7),
    way((409.6,9.7),(412.3,5.0),(412.3,0.0),(411.8,-3.0),(404.3,-2.2)), room(411.9,-3.0,1.9,1.8),
    way((411.8,-3.0),(412.4,-6.4),(409.5,-10.5),(403.0,-14.2),(395.5,-15.2)), room(409.6,-10.4,1.9,1.8),
    room(395.5,-15.2,4.0,3.3,12), way((395.5,-15.2),(389.0,-12.2),(384.6,-5.8),(383.4,0.0),(387.3,5.7)), room(384.7,-5.8,1.9,1.8),
    rect(386.2,8.0,388.8,18.4), rect(403.05,-2.2,407.95,6.5),                                     # vãos das duas escadas
]
alta = [way((399.3,27.3),(404.5,27.9),(409.4,27.2),(412.0,25.4)),
        Polygon([p(*q) for q in ((408.9,23.7),(415.2,23.4),(416.2,25.6),(414.9,27.2),(409.2,28.4))]),
        way((414.6,24.9),(416.6,24.2),(417.6,22.4))]


def ramp(a, b, za, zb, w=1.2, lip=.04):
    (x0,y0), (x1,y1) = p(*a), p(*b)
    L = hypot(x1-x0, y1-y0)
    d = ((x1-x0)/L, (y1-y0)/L)
    n = (-d[1]*w, d[0]*w)
    return {"a": (x0,y0), "d": d, "L": L, "za": za, "zb": zb, "w": w, "n": n,
            "poly": Polygon([(x0+n[0],y0+n[1]),(x1+n[0],y1+n[1]),(x1-n[0],y1-n[1]),(x0-n[0],y0-n[1])])}


RAMPS = {
    "Margem": ramp((394.9,24.9),(399.5,27.35),N2,ALTA),
    "Ventilacao": ramp((417.7,16.6),(417.6,22.3),N2,ALTA),
    "Juncao_Norte": ramp((413.5,26.9),(413.5,34.6),ALTA,N1),
}
agua_bruta = unary_union([
    Polygon([p(*q) for q in ((393.0,11.2),(393.0,21.0),(395.2,24.4),(399.6,27.0),(404.5,27.6),(409.0,27.0),(409.0,24.2),(415.4,23.6),
                             (416.9,21.6),(416.9,12.6),(414.4,9.6),(411.0,10.6),(408.0,11.0),(408.4,7.3),(404.5,6.95),(401.0,7.1),(400.8,11.0),(397.6,10.4),(395.0,8.0))]),
    way((403.0,8.2),(400.0,4.6),(396.5,2.4),(390.3,0.0),(386.0,-3.9),(385.2,-5.0), w=1.1),
])
PONTE = rect(400.9,8.5,408.3,10.7)
# Sem parede nem colisão: boca de escada, rampa e ponte.
ABERTURAS = {1: [rect(386.3,18.0,388.7,18.75), rect(405.4,-1.3,407.95,-.6), rect(412.25,34.3,414.75,35.0)],
             2: [rect(400.5,8.55,401.4,10.65), rect(407.8,8.55,408.7,10.65), rect(412.25,34.2,414.75,35.2)]}


def rough(region, fixed, seed):
    """Quebra o contorno em trechos de ~1,2 m e o empurra para fora, sem estreitar a faixa de caminhada."""
    r = Random(seed)

    def ring(coords, outside):
        line = LineString(coords)
        count = max(4, round(line.length/1.2))
        base = [line.interpolate(i/count, normalized=True) for i in range(count)]
        pts = []
        for i, q in enumerate(base):
            a, b = base[i-1], base[(i+1) % count]
            L = hypot(b.x-a.x, b.y-a.y) or 1
            nx, ny = (b.y-a.y)/L, -(b.x-a.x)/L
            push = r.uniform(.02,.34)
            if any(f.distance(q) < .75 for f in fixed):
                pts.append((q.x, q.y))
                continue
            pts.append((q.x+nx*push, q.y+ny*push))
        return pts

    region = region.simplify(.05)
    region = Polygon(region.exterior, [h for h in region.interiors if Polygon(h).area > 1.2])
    region = orient(region)                       # externo anti-horário, furos horários: a normal externa fica à direita
    out = Polygon(ring(list(region.exterior.coords), True), [ring(list(h.coords), False) for h in region.interiors])
    out = out.buffer(0)
    for f in fixed:                                # os vãos continuam retos
        out = out.union(region.intersection(f.buffer(.9)))
    out = orient(max(out.geoms, key=lambda g: g.area) if out.geom_type != "Polygon" else out)
    return orient(out.simplify(.03))


w1 = rough(unary_union(nivel1), ABERTURAS[1], 11)
low = unary_union(nivel2)
high = unary_union(alta)
ramps = unary_union([r["poly"] for r in RAMPS.values()])
fix2 = ABERTURAS[2] + [r["poly"] for r in RAMPS.values()] + [rect(386.2,8.0,388.8,18.4), rect(403.05,-2.0,407.95,6.5)]
w2 = rough(unary_union([low, high, ramps]), fix2, 12)
agua = agua_bruta.difference(w2).union(PONTE).buffer(0)
agua = max(agua.geoms, key=lambda g: g.area) if agua.geom_type != "Polygon" else agua
cavidade2 = unary_union([w2, agua.buffer(.02)]).buffer(0)
cavidade2 = max(cavidade2.geoms, key=lambda g: g.area) if cavidade2.geom_type != "Polygon" else cavidade2
cavidade2, agua = orient(cavidade2), orient(agua)     # normais das paredes sempre para fora do vão
alto_plano = w2.intersection(high.buffer(.45)).difference(ramps).difference(low.buffer(.3)).buffer(0)
baixo_plano = w2.difference(ramps).difference(alto_plano).buffer(0)


def piso(x, y, level):
    if level == 1:
        return N1
    q = Point(x, y)
    for r in RAMPS.values():
        if r["poly"].buffer(.4).contains(q):
            t = ((x-r["a"][0])*r["d"][0]+(y-r["a"][1])*r["d"][1])/r["L"]
            return r["za"]+(r["zb"]-r["za"])*min(1, max(0, t))
    return ALTA if alto_plano.distance(q) < baixo_plano.distance(q) else N2


def segments(poly):
    for ring in [poly.exterior, *poly.interiors]:
        c = list(ring.coords)
        for (x0,y0), (x1,y1) in zip(c, c[1:]):
            L = hypot(x1-x0, y1-y0)
            if L < .02:
                continue
            for k in range(max(1, round(L/1.5))):   # trechos fixos podem ser longos
                m = max(1, round(L/1.5))
                a = (x0+(x1-x0)*k/m, y0+(y1-y0)*k/m)
                b = (x0+(x1-x0)*(k+1)/m, y0+(y1-y0)*(k+1)/m)
                yield a, b, L/m, ((y1-y0)/L, -(x1-x0)/L)


# ---------------------------------------------------------------- paredes, margens e pisos
CELL = 11.0


def sector(level, x, y):
    return piece(f"Setor_N{level}_{floor((x+60)/CELL):02d}_{floor((y+60)/CELL):02d}")


def clearance(x, y, cavity):
    """Metros em cada eixo até a próxima galeria atrás da parede. É a altura que ela pode ter sem a esconder."""
    for i in range(3, 60):
        t = i*.1
        if cavity.contains(Point(x+t, y+t)):
            return t
    return 9.0


VEIOS = Polygon([p(*q) for q in ((388,-21),(404.5,-21),(404.5,-10.4),(388,-10.4))])
CAVERNA = Polygon([p(*q) for q in ((390.9,10.6),(390.9,30),(421,40),(421,9.8),(411,9.0))])
stats = {"paredes": 0, "margens": 0, "lajes": 0}


def wall(level, a, b, L, n, cavity, over_water):
    mx, my = (a[0]+b[0])/2, (a[1]+b[1])/2
    r = Random(round((mx*131+my*977+level*7)*50))
    ang = atan2(b[1]-a[1], b[0]-a[0])
    ground = piso(mx, my, level) if not over_water else N2
    base = (AGUA-1.0 if over_water else ground-.28)
    face = n[0]*VIEW[0]+n[1]*VIEW[1]
    k = min(1, max(0, (face+.22)/.5))
    here = Point(mx, my)
    cave = level == 2 and CAVERNA.contains(here)
    palette = ROCHAS[3 if level == 2 and VEIOS.contains(here) else level]
    tall = r.uniform(2.15,2.75)
    if cave:
        tall = (-.75-r.uniform(0,.75))-ground
    elif palette is ROCHAS[3]:
        tall = r.uniform(2.7,3.5)
    if face > -.1:
        tall = min(tall, max(.75, clearance(mx+n[0]*.75, my+n[1]*.75, cavity)+.35))
    h = r.uniform(.26,.55)*(1-k)+tall*k
    part = sector(level, mx, my)
    stats["paredes"] += 1
    if h > 1.1:
        off = .50
        part.add("Parede", rock(mx+n[0]*off, my+n[1]*off, base, ground+h, L*1.22+.30, 1.06, ang, r.uniform(.02,.11), r.uniform(.74,.90), 8, r.random()), palette[r.randrange(5)])
        # Placas inclinadas em dois planos, como nas pranchas do kit.
        for side in ((-.26,.27) if L > .95 else (0,)):
            hh = h*r.uniform(.36,.80)
            cx, cy = mx+cos(ang)*side*L+n[0]*r.uniform(.12,.22), my+sin(ang)*side*L+n[1]*r.uniform(.12,.22)
            part.add("Placa", rock(cx, cy, base, ground+hh, L*r.uniform(.50,.72)+.14, r.uniform(.34,.52), ang+r.uniform(-.14,.14), r.uniform(.10,.24), r.uniform(.55,.78), 7, r.random()), palette[r.randrange(5)])
        if r.random() < .55:
            s = r.uniform(.20,.46)
            t = r.uniform(-.4,.4)*L
            part.add("Entulho", rock(mx+cos(ang)*t+n[0]*.02, my+sin(ang)*t+n[1]*.02, base, ground+s*r.uniform(.5,.9), s*1.35, s, r.uniform(0,pi), .08, .62, 6, r.random()), palette[r.randrange(5)])
    else:
        part.add("Borda", rock(mx+n[0]*.36, my+n[1]*.36, base, ground+h, L*1.16+.20, .74, ang, r.uniform(-.05,.08), r.uniform(.66,.84), 8, r.random()), palette[r.randrange(5)])
        if r.random() < .6:
            s = r.uniform(.24,.52)
            t = r.uniform(-.4,.4)*L
            part.add("Entulho", rock(mx+cos(ang)*t+n[0]*.12, my+sin(ang)*t+n[1]*.12, base, ground+s*r.uniform(.45,.8), s*1.3, s, r.uniform(0,pi), .08, .60, 6, r.random()), palette[r.randrange(5)])


def shore(a, b, L, n):
    mx, my = (a[0]+b[0])/2, (a[1]+b[1])/2
    r = Random(round((mx*173+my*661)*50))
    ang = atan2(b[1]-a[1], b[0]-a[0])
    ground = piso(mx, my, 2)
    part = sector(2, mx, my)
    stats["margens"] += 1
    pal = ROCHAS[2]
    # face da margem que desce até o leito
    part.add("Margem", rock(mx+n[0]*.20, my+n[1]*.20, AGUA-1.25, ground-.015, L*1.20+.18, .78, ang, r.uniform(-.04,.06), .93, 8, r.random()), pal[r.randrange(5)])
    if ground > N2+.6:
        for t in (-.24,.26):
            z = AGUA+(ground-AGUA)*r.uniform(.35,.75)
            part.add("Face", rock(mx+cos(ang)*t*L+n[0]*.62, my+sin(ang)*t*L+n[1]*.62, AGUA-1.1, z, L*.62+.12, .55, ang+r.uniform(-.1,.1), r.uniform(.06,.2), .66, 7, r.random()), pal[r.randrange(5)])
    if r.random() < .62:
        s = r.uniform(.30,.68)
        t = r.uniform(-.4,.4)*L
        top = ground+r.uniform(.10,.34)
        part.add("Pedra", rock(mx+cos(ang)*t+n[0]*.42, my+sin(ang)*t+n[1]*.42, AGUA-1.1, top, s*1.5, s*1.1, ang+r.uniform(-.4,.4), .06, .72, 7, r.random()), pal[r.randrange(5)])
    if r.random() < .5:
        s = r.uniform(.35,.95)
        d = r.uniform(.75,1.5)
        if agua.contains(Point(mx+n[0]*d, my+n[1]*d)):
            part.add("Pedra_Submersa", rock(mx+n[0]*d, my+n[1]*d, AGUA-1.2, AGUA+r.uniform(-.30,.12), s*1.4, s, r.uniform(0,pi), .05, .68, 7, r.random()), "Submerso_Raso" if r.random() < .6 else pal[1])


def floors(poly, z, level, base, slabs, density):
    minx, miny, maxx, maxy = poly.bounds
    for i in range(floor((minx+60)/CELL), floor((maxx+60)/CELL)+1):
        for j in range(floor((miny+60)/CELL), floor((maxy+60)/CELL)+1):
            cell = sbox(i*CELL-60, j*CELL-60, (i+1)*CELL-60, (j+1)*CELL-60)
            bits = poly.intersection(cell)
            for g in getattr(bits, "geoms", [bits]):
                if g.geom_type != "Polygon" or g.area < .01:
                    continue
                g = g.buffer(-.012, join_style=2).buffer(.012, join_style=2)
                g = max(g.geoms, key=lambda q: q.area) if hasattr(g, "geoms") and len(g.geoms) else g
                if g.is_empty:
                    continue
                violet = level == 2 and VEIOS.contains(g.centroid)
                sector(level, i*CELL-60+.1, j*CELL-60+.1).add("Piso", slab(g.simplify(.005), z-.30, z), "Piso_Veios" if violet else base)
    inside = prep(poly.buffer(-.10))
    r = Random(level*71+round(z*10))
    y = miny
    while y < maxy:
        x = minx
        while x < maxx:
            x += r.uniform(.62,.98)
            if r.random() > density:
                continue
            cx, cy = x+r.uniform(-.2,.2), y+r.uniform(-.25,.25)
            n, s, turn = r.choice((5,5,6)), r.uniform(.17,.42), r.uniform(0,tau)
            q = Polygon([(cx+s*r.uniform(.82,1.18)*cos(tau*k/n+turn), cy+s*r.uniform(.68,1.0)*sin(tau*k/n+turn)) for k in range(n)])
            if inside.contains(q) and q.is_valid:
                sector(level, cx, cy).add("Laje", slab(q, z-.04, z+r.uniform(.008,.024)), slabs[r.randrange(len(slabs))])
                stats["lajes"] += 1
        y += r.uniform(.66,.92)


for a, b, L, n in segments(w1):
    if not any(o.contains(Point((a[0]+b[0])/2, (a[1]+b[1])/2)) for o in ABERTURAS[1]):
        wall(1, a, b, L, n, w1, False)
for a, b, L, n in segments(cavidade2):
    m = Point((a[0]+b[0])/2, (a[1]+b[1])/2)
    if any(o.contains(m) for o in ABERTURAS[2]):
        continue
    wall(2, a, b, L, n, cavidade2, w2.distance(m) > .06)
for a, b, L, n in segments(w2):
    m = Point((a[0]+b[0])/2, (a[1]+b[1])/2)
    if any(o.contains(m) for o in ABERTURAS[2]) or not agua.buffer(.05).contains(Point(m.x+n[0]*.12, m.y+n[1]*.12)):
        continue
    shore(a, b, L, n)

for g in getattr(w1, "geoms", [w1]):
    floors(g, N1, 1, "Piso_Mina", ("Laje_Cinza","Laje_Quente","Piso_Mina_Escuro","Cascalho"), .52)
for g in getattr(baixo_plano, "geoms", [baixo_plano]):
    floors(g, N2, 2, "Piso_Molhado", ("Laje_Molhada","Laje_Cinza","Ardosia_Umida","Laje_Quente"), .60)
for g in getattr(alto_plano, "geoms", [alto_plano]):
    floors(g, ALTA, 2, "Piso_Molhado", ("Laje_Molhada","Laje_Quente","Laje_Cinza"), .62)

# Rampas em degraus de laje. A colisão é um plano contínuo.
for name, r in RAMPS.items():
    part = piece("Rampa_"+name)
    steps = round(abs(r["zb"]-r["za"])/.16)
    rnd = Random(name)
    ang = degrees(atan2(r["d"][1], r["d"][0]))
    for i in range(steps):
        t = (i+.5)/steps*r["L"]
        z = r["za"]+(r["zb"]-r["za"])*(i+1)/steps
        c = (r["a"][0]+r["d"][0]*t, r["a"][1]+r["d"][1]*t)
        part.add("Degrau", box((r["L"]/steps*1.12, 2*r["w"]+.12, .42), (float(c[0]), float(c[1]), z-.21), (0,0,ang+rnd.uniform(-1.6,1.6)), .03),
                 rnd.choice(("Laje_Molhada","Laje_Cinza","Ardosia_Umida","Laje_Quente")))

# ---------------------------------------------------------------- lago
leito = piece("Lago_Leito_Gruta")
raso, meio = agua.buffer(-1.25), agua.buffer(-2.9)


def bed(region, z, material, name):
    for g in getattr(region, "geoms", [region]):
        if g.geom_type == "Polygon" and g.area > .05:
            leito.add(name, slab(g.simplify(.04), z-.25, z), material)


bed(agua.buffer(.55), AGUA-1.95-.8, "Submerso_Fundo", "Fundo")
bed(agua.buffer(.55).difference(meio), AGUA-1.25, "Submerso_Meio", "Meio")
bed(agua.buffer(.55).difference(raso), AGUA-.50, "Submerso_Raso", "Raso")
for region, z0, z1, m in ((raso, AGUA-1.4, AGUA-.51, "Submerso_Raso"), (meio, AGUA-2.9, AGUA-1.26, "Submerso_Meio")):
    for g in getattr(region, "geoms", [region]):
        for a, b, L, n in segments(g.simplify(.25)):
            r = Random(round((a[0]*31+a[1]*57)*90))
            mx, my = (a[0]+b[0])/2, (a[1]+b[1])/2
            leito.add("Degrau_Submerso", rock(mx+n[0]*.1, my+n[1]*.1, z0, z1+r.uniform(-.08,.16), L*1.15+.2, .7, atan2(b[1]-a[1],b[0]-a[0]), .03, .85, 7, r.random()), m)
sup = piece("Lago_Superficie_Gruta")
sup.add("Agua", slab(agua.buffer(.5).simplify(.03), AGUA-.02, AGUA), "Agua")

# ---------------------------------------------------------------- trilhos que acompanham as galerias
def rails(name, level, pts, z):
    line = LineString([p(*q) for q in pts])
    smooth = line.buffer(1.4, quad_segs=6).buffer(-1.4).simplify(.01)
    del smooth
    # curva suave: amostra o eixo e faz a média dos vizinhos
    count = round(line.length/.45)
    raw = [line.interpolate(i/count, normalized=True) for i in range(count+1)]
    pts = []
    for i in range(count+1):
        near = raw[max(0,i-3):i+4]
        pts.append((sum(q.x for q in near)/len(near), sum(q.y for q in near)/len(near)))
    part, r = piece(name), Random(name)
    for i in range(count):
        (x0,y0), (x1,y1) = pts[i], pts[i+1]
        L = hypot(x1-x0, y1-y0)
        ang = atan2(y1-y0, x1-x0)
        mx, my = (x0+x1)/2, (y0+y1)/2
        if r.random() > .10:
            part.add("Dormente", box((.17, 1.12+r.uniform(-.08,.10), .10), (mx, my, z+.035), (0,0,degrees(ang)+r.uniform(-5,5)), .014),
                     r.choice(("Madeira_Cerne","Madeira_Fim","Madeira_Cinza")))
        for side in (-1,1):
            if r.random() < .025:
                continue
            part.add("Trilho", box((L+.03,.055,.085), (mx-sin(ang)*.34*side, my+cos(ang)*.34*side, z+.125), (0,0,degrees(ang))),
                     "Ferro_Ferrugem" if r.random() < .7 else "Ferro_Mina")


rails("Trilhos_N1_Oeste", 1, ((390.0,21.6),(395.2,18.7),(400.0,22.4),(405.2,21.2),(410.6,19.8),(414.6,21.4)), N1)
rails("Trilhos_N1_Entrada", 1, ((400.4,23.2),(402.9,25.3),(401.9,28.1),(403.6,32.0),(405.7,36.2)), N1)
rails("Trilhos_N1_Estreito", 1, ((413.2,40.4),(409.8,43.8),(403.5,47.8),(399.2,54.2),(398.7,63.5),(399.6,71.0)), N1)

# ---------------------------------------------------------------- peças novas de carpintaria
def portal(name, tilt=0.0, broken=False, width=2.62, height=2.28):
    part, r = piece(name), Random(name)
    for side in (-1,1):
        part.add("Montante", box((.21,.23,height), (side*(width/2-.04), 0, height/2), (0, side*(-3.2)+tilt, 0), .022), "Madeira_Cerne" if side < 0 else "Madeira_Cinza")
        part.add("Sapata", box((.36,.40,.12), (side*(width/2+.02), 0, .05), (0,0,r.uniform(-6,6)), .02), "Madeira_Fim")
        if not (broken and side > 0):
            part.add("Mao_Francesa", box((.13,.14,.88), (side*(width/2-.33), 0, height-.36), (0, -side*44, 0), .014), "Madeira_Cinza")
    if broken:
        part.add("Viga", box((1.55,.24,.23), (-.62, 0, height+.02), (0,7,0), .02), "Madeira_Fim")
        part.add("Viga_Caida", box((1.45,.22,.21), (.62, -.10, 1.18), (0,56,9), .02), "Madeira_Cerne")
    else:
        part.add("Viga", box((width+.55,.26,.24), (0, 0, height+.08), (0,tilt*.6+r.uniform(-.8,.8),0), .024), "Madeira_Fim")
        for side in (-1,1):
            part.add("Calco", box((.30,.30,.10), (side*(width/2-.05), 0, height+.25), (0,0,r.uniform(-8,8)), .02), "Madeira_Clara")
    for side in (-1,1):
        part.add("Cavilha", cyl(.035,.05,(side*(width/2-.06),-.135,height+.05),"y",6), "Ferro_Ferrugem")


portal("Escora_Portal")
portal("Escora_Torta", 2.4)
portal("Escora_Quebrada", -1.5, True)

part = piece("Vagonete_Mina")
tub = lambda sx, sy: [(-sx,-sy),(sx,-sy),(sx,sy),(-sx,sy)]
part.add("Cacamba", f"loft({fmt([(.36,tub(.46,.30)),(.62,tub(.62,.42)),(.98,tub(.70,.47))])})", "Ferro_Mina")
part.add("Borda", f"extrude2d({fmt(tub(.75,.52))},.95,1.02,holes={fmt([tub(.63,.40)])})", "Ferro_Ferrugem")
part.add("Carga", rock(0,0,.90,1.13,1.18,.74,0,.04,.60,8,5), "Ardosia_Neutra")
part.add("Carga", rock(-.22,.08,.95,1.27,.52,.42,.6,.08,.60,7,6), "Ardosia_Umida")
part.add("Carga", rock(.26,-.06,.95,1.21,.46,.38,2.1,.06,.62,7,7), "Basalto")
part.add("Chassi", box((1.18,.44,.12), (0,0,.30), None, .02), "Madeira_Fim")
for x in (-.36,.36):
    part.add("Eixo", cyl(.035,.82,(x,0,.30),"y",8), "Ferro_Mina")
    for side in (-1,1):
        part.add("Roda", cyl(.165,.07,(x,side*.36,.31),"y",12), "Ferro_Ferrugem")
for i in range(3):
    part.add("Cinta", box((.05,.99,.07), (-.5+.5*i,0,.80), None, .008), "Ferro_Ferrugem")
part.add("Engate", box((.22,.08,.07), (.70,0,.32)), "Ferro_Mina")

part = piece("Saida_Encosta")     # degraus na rocha, moldura e claridade da encosta. Origem no piso, sobe para +Y
for i in range(7):
    part.add("Degrau", box((2.5+Random(i).uniform(-.12,.12),.44,.34), (Random(i+9).uniform(-.05,.05), .20+i*.36, .17*(i+1)-.17), (0,0,Random(i+3).uniform(-1.5,1.5)), .03), ("Laje_Cinza","Laje_Quente","Cascalho")[i%3])
for side in (-1,1):
    part.add("Montante", box((.24,.26,2.5), (side*1.30,2.55,2.2), (0,-side*3,0), .024), "Madeira_Cerne")
    part.add("Batente", rock(side*1.92,2.75,-.3,3.7+side*.15,1.25,1.3,.1*side,.02,.78,8,31+side), "Ardosia_Sul")
    part.add("Batente", rock(side*1.80,1.55,-.3,(1.0 if side < 0 else 2.3),.95,1.25,1.5,.04,.70,8,41+side), "Ardosia_Quente")
part.add("Verga", box((3.15,.30,.28), (0,2.55,3.46), (0,1.5,0), .026), "Madeira_Fim")
part.add("Pedra_Fecho", rock(0,2.95,3.45,4.1,3.3,1.1,0,.03,.72,9,53), "Ardosia_Neutra")
part.add("Claridade", box((2.35,.05,2.35), (0,2.95,2.25)), "Luz_Dia")

part = piece("Saida_Ilhota")      # escada de mão até o alçapão. Origem no piso, encostada em +Y
for side in (-1,1):
    part.add("Banzo", box((.10,.12,3.5), (side*.36,.30,1.70), (-10,0,0), .014), "Madeira_Cerne")
for i in range(9):
    z = .30+i*.37
    part.add("Travessa", box((.78,.09,.075), (0,.02+z*.176-.02,z), (-10,0,0), .012), ("Madeira_Clara","Madeira_Cinza")[i%2])
for side in (-1,1):
    part.add("Montante", box((.22,.22,3.05), (side*.92,.62,1.5), (0,-side*2,0), .02), "Madeira_Cinza")
part.add("Verga", box((2.3,.24,.22), (0,.62,3.02), None, .02), "Madeira_Fim")
part.add("Claridade", box((1.15,.95,.05), (0,.62,3.30)), "Luz_Dia")

part = piece("Barreira_Ramal")    # tábuas no acesso ao ramal inundado
for side in (-1,1):
    part.add("Mourao", box((.17,.18,1.15), (side*1.12,0,.50), (0,side*4,0), .02), "Madeira_Cerne")
part.add("Tabua", box((2.62,.07,.20), (0,-.10,.82), (0,3,0), .014), "Madeira_Cinza")
part.add("Tabua", box((2.50,.07,.19), (0,-.10,.44), (0,-5,0), .014), "Madeira_Clara")
part.add("Tabua", box((1.55,.06,.16), (-.25,-.17,.62), (0,27,0), .012), "Madeira_Fim")

def lantern(part, x, y, top):
    """Lampião de querosene pendurado em (x, y, top)."""
    part.add("Alca", f"arc_tube(center=({fmt(x)},{fmt(y)},{fmt(top-.13)}),rx=.085,rz=.12,start=-10,end=190,r=.011)", "Ferro_Mina")
    part.add("Chapeu", f"cone(.115,.035,.075,segs=8) | move({fmt(x)},{fmt(y)},{fmt(top-.165)})", "Ferro_Ferrugem")
    part.add("Vidro", f"cone(.070,.082,.17,segs=8) | move({fmt(x)},{fmt(y)},{fmt(top-.285)})", "Vidro_Ambar")
    part.add("Base", cyl(.105,.055,(x,y,top-.395),"z",8), "Ferro_Ferrugem")
    for i in range(4):
        a = tau*i/4+.4
        part.add("Haste", cyl(.009,.20,(x+.092*cos(a),y+.092*sin(a),top-.285),"z",6), "Ferro_Mina")


lantern(piece("Lampiao_Gruta"), 0, 0, 0)
part = piece("Poste_Lampiao")     # poste encostado na parede do fundo; o braço aponta para a câmera
part.add("Poste", box((.15,.15,2.15), (0,0,1.02), (1.5,-1.5,8), .018), "Madeira_Cerne")
part.add("Braco", box((.62,.10,.10), (-.19,-.19,1.98), (0,0,45), .014), "Madeira_Cinza")
part.add("Escora", box((.42,.07,.07), (-.11,-.11,1.80), (0,-38,45), .01), "Madeira_Fim")
part.add("Calco", rock(.02,.02,-.1,.17,.52,.46,.4,.03,.7,7,91), "Ardosia_Quente")
lantern(part, -.34, -.34, 1.95)

TETO = (("Grandes",402.8,19.5,2.3,20),("Medios",405.6,16.8,2.6,80),("Grandes",407.4,22.6,2.6,150),("Medios",410.6,19.0,2.8,40),
        ("Grandes",411.9,26.9,2.4,210),("Medios",404.2,24.4,2.6,300),("Grandes",415.4,22.2,2.5,120),("Medios",413.6,30.0,2.6,10),
        ("Medios",417.2,16.6,2.6,60),("Grandes",409.2,28.9,2.2,260),("Medios",400.6,16.0,2.4,170),("Grandes",417.4,26.8,2.2,330))
part = piece("Teto_do_Lago")
r = Random(235)
for i in range(18):
    for j in range(17):
        x, z = 391+i*1.85+r.uniform(-.4,.4), 7+j*1.65+r.uniform(-.35,.35)
        drop = r.uniform(.1,.7) if r.random() < .72 else r.uniform(.9,1.9)
        # rock() afina para cima: aqui a peça fica de cabeça para baixo, presa ao teto.
        part.add("Teto", rock(x-400, z-16, -.55, drop, 2.5, 2.2, r.uniform(0,pi), .08, r.uniform(.45,.80), 7, r.random())+" | rot(180,0,0) | scale(1,-1,1)", ROCHAS[2][r.randrange(5)])

part = piece("Guarda_Patamar")    # guarda-corpo do patamar da escada da bomba, aberto só para os dois lances
for x, y in ((-2.2,4.75),(-2.2,5.98),(-1.1,5.98),(0,5.98),(1.1,5.98),(2.2,5.98),(2.2,4.75)):
    part.add("Poste", box((.11,.11,1.05), (x,y,2.75+.50), (rng.uniform(-2,2),rng.uniform(-2,2),0), .014), "Madeira_Cerne")
for h, name in ((.98,"Madeira_Cinza"),(.52,"Madeira_Fim")):
    part.add("Travessa", box((4.55,.07,.10), (0,5.98,2.75+h), (0,.6,0), .012), name)
    for side in (-1,1):
        part.add("Travessa", box((.07,1.36,.10), (side*2.2,5.36,2.75+h), None, .012), name)

part = piece("Placa_da_Mina")     # face para o sul
for side in (-1,1):
    part.add("Poste", box((.14,.14,1.75), (side*.62,0,.82), (0,side*2,0), .018), "Madeira_Cerne")
part.add("Tabua", box((1.62,.07,.36), (0,-.09,1.42), (0,2,0), .016), "Madeira_Clara")
part.add("Tabua", box((1.50,.07,.32), (.03,-.09,1.05), (0,-3,0), .016), "Madeira_Cinza")
part.add("Letras", 'text3d("MINA",height=.27,depth=.03) | align(x,center,0) | align(y,center,0) | rot(90,0,0) | move(0,-.135,1.42) | rot(0,2,0)', "Tinta_Placa")
part.add("Seta", 'extrude2d([(-.52,-.03),(.24,-.03),(.24,-.10),(.52,0),(.24,.10),(.24,.03),(-.52,.03)],-.012,.012) | rot(90,0,0) | move(.03,-.137,1.05) | rot(0,-3,0)', "Tinta_Placa")

# ---------------------------------------------------------------- ilhota (na superfície)
part = piece("Ilhota_Saida")      # boca de pedra com o poço e a escada. Origem na soleira, abertura para -Y
for i, (x, y, h, a, d, turn, tone) in enumerate((
        (-1.36,.62,2.30,1.15,1.35,.20,"Ardosia_Neutra"),(-1.92,.20,1.22,.95,.90,-.35,"Ardosia_Quente"),(-1.62,1.58,1.80,1.15,1.05,.55,"Ardosia_Quente"),(-2.18,1.02,.62,.80,.70,.9,"Ardosia_Neutra"),
        (1.34,.66,1.98,1.10,1.30,-.18,"Ardosia_Quente"),(1.76,.18,.92,.75,.80,.40,"Ardosia_Neutra"),(1.42,1.62,2.42,1.15,1.05,-.50,"Ardosia_Neutra"),
        (0,2.06,2.72,1.70,1.00,.08,"Ardosia_Quente"),(-.92,2.30,2.18,1.10,.85,-.20,"Ardosia_Neutra"),(.86,2.34,1.66,1.00,.80,.30,"Ardosia_Neutra"))):
    part.add("Rocha", rock(x, y, -.08, h, a, d, turn, .05, .70, 7, 400+i), tone)
part.add("Rocha", rock(.02, 1.10, 2.16, 2.78, 2.35, 1.75, .06, .03, .74, 8, 431), "Ardosia_Neutra")
part.add("Escuro", box((1.62,.06,2.2), (0,1.52,1.08)), "Vao_Escuro")
for side in (-1,1):
    part.add("Escuro", box((.06,1.36,2.2), (side*.80,.86,1.08)), "Vao_Escuro")
part.add("Escuro", box((1.56,1.36,.04), (0,.86,2.14)), "Vao_Escuro")
part.add("Escuro", box((1.50,.98,.03), (0,1.00,.05)), "Vao_Escuro")
for x, y, sx, sy in ((0,.46,1.56,.14),(-.74,.98,.12,1.0),(.74,.98,.12,1.0)):
    part.add("Bocal", box((sx,sy,.15), (x,y,.07), None, .014), "Madeira_Cinza")
for side in (-1,1):                                               # topo da escada de mão saindo do poço
    part.add("Escada", box((.075,.075,1.75), (.60,.92+side*.25,.80), (0,7,0), .012), "Madeira_Clara")
    part.add("Esteio", box((.21,.21,2.20), (side*.86,-.04,1.04), (0,side*-2.5,0), .02), "Madeira_Cerne")
    part.add("Mao_Francesa", box((.50,.10,.10), (side*.62,-.05,1.90), (0,side*45,0), .014), "Madeira_Fim")
for k in range(4):
    part.add("Degrau", box((.055,.48,.06), (.53+.040*k,.92,.24+.36*k), (0,0,rng.uniform(-2,2)), .010), "Madeira_Clara")
part.add("Verga", box((2.36,.25,.25), (.02,-.05,2.18), (0,1.6,0), .022), "Madeira_Cinza")
for i in range(4):                                                # tampa de tábuas encostada na pedra
    part.add("Tampa", box((.195,.05,1.46-.05*(i%2)), (1.30+i*.205,-.42+.02*i,.68), (17,0,-6), .010), ("Madeira_Clara","Madeira_Cinza")[i%2])
for z in (.36,1.02):
    part.add("Tampa", box((.80,.045,.10), (1.60,-.36-.0*z+(z-.68)*.30-.05,z), (17,0,-6), .010), "Madeira_Cerne")
lantern(part, -.52, -.24, 2.02)
part.add("Gancho", box((.05,.30,.05), (-.52,-.18,2.04)), "Ferro_Mina")
r = Random(77)
for x, y, s in ((-.30,-.48,.62),(.42,-.74,.55),(-.16,-1.20,.60),(.50,-1.52,.44),(-.55,-1.72,.40),(.10,-2.02,.42)):
    part.add("Lajota", rock(x, y, -.035, .05, s, s*.74, r.uniform(0,pi), 0, .92, 7, r.random()), "Ardosia_Neutra" if s > .5 else "Ardosia_Quente")
for i in range(9):
    part.add("Pedrinha", rock(-1.1-r.uniform(0,1.3), -.45-r.uniform(0,.55), -.03, r.uniform(.07,.17), .26, .20, r.uniform(0,pi), .05, .6, 6, r.random()), "Ardosia_Quente")

part = piece("Ilhota_Canteiro")   # três leiras do Joaquim: mudas baixas, folhas largas e uma fileira no tutor
r = Random(98)
for i, cx in enumerate((-1.45,0,1.45)):
    long = 3.4-(.35 if i == 2 else 0)
    part.add("Terra", f"box{fmt((1.0,long,.20))} | bevel(all,.06,segs=1) | move({fmt(cx)},0,.07)", "Terra_Leira")
    for side in (-1,1):
        part.add("Leira", f"box{fmt((.30,long-.25,.14))} | bevel(all,.055,segs=1) | move({fmt(cx+side*.24)},0,.19)", "Terra_Leira")
        part.add("Tabua", box((.05,long+.12,.22), (cx+side*.54,r.uniform(-.05,.05),.10), (0,side*3,r.uniform(-.8,.8)), .01), r.choice(("Madeira_Cinza","Madeira_Cerne")))
        part.add("Tabua", box((1.10,.05,.20), (cx,side*(long/2+.03),.09), (0,r.uniform(-1.5,1.5),0), .01), "Madeira_Cinza")
    for side in (-1,1):
        for k in range(6 if i != 1 else 5):
            x, y = cx+side*.24+r.uniform(-.03,.03), -long/2+.36+k*(long-.70)/(5 if i != 1 else 4)+r.uniform(-.04,.04)
            leaves, size, up = ((5,.17,40),(6,.27,58),(4,.15,34))[i]
            if r.random() < .10: continue                          # falhas, para não parecer carimbo
            size *= r.uniform(.80,1.15)
            if i == 2:
                part.add("Tutor", cyl(.016,.82,(x,y,.60),"z",5), "Madeira_Clara")
            for z in ((.26,) if i != 2 else (.32,.55,.78)):
                spin = r.uniform(0,360)
                for q in range(leaves):
                    part.add("Folha", f"cone({fmt(size*.34)},{fmt(size*.04)},{fmt(size*1.25)},segs=5) | scale(1,.30,1) | move(0,0,{fmt(size*.60)}) | rot({fmt(up+r.uniform(-8,8))},0,{fmt(spin+360*q/leaves)}) | move({fmt(x)},{fmt(y)},{fmt(z)})", "Folha_Muda" if (q+k)%3 else "Folha_Clara")
part.add("Travessa", box((.03,3.0,.03), (1.21,0,.96), (0,0,.4)), "Madeira_Fim")
part.add("Travessa", box((.03,3.0,.03), (1.69,0,.97), (0,0,-.4)), "Madeira_Fim")

# ---------------------------------------------------------------- colisores
def colliders(name, region, floor_polys, level, walls_of, skip):
    part = Piece("COL_"+name)
    for poly, z in floor_polys:
        for g in getattr(poly, "geoms", [poly]):
            if g.geom_type == "Polygon" and g.area > .02:
                part.add("Piso", slab(g.simplify(.01), z-.22, z), "Colisao")
    for a, b, L, n in segments(walls_of):
        m = Point((a[0]+b[0])/2, (a[1]+b[1])/2)
        if any(o.contains(m) for o in skip):
            continue
        z = piso(m.x, m.y, level)
        if level == 2 and ramps.distance(m) < .5:
            z0, z1 = z-.8, z+1.7
        else:
            z0, z1 = z-.2, z+1.25
        ex, ey = (b[0]-a[0])/L*.05, (b[1]-a[1])/L*.05
        q = [(a[0]-ex,a[1]-ey),(b[0]+ex,b[1]+ey),(b[0]+ex+n[0]*.3,b[1]+ey+n[1]*.3),(a[0]-ex+n[0]*.3,a[1]-ey+n[1]*.3)]
        part.add("Limite", f"extrude2d({fmt([(float(x),float(y)) for x,y in reversed(q)])},{fmt(z0)},{fmt(z1)})", "Colisao")
    return part


colliders("Gruta_N1", w1, [(w1, N1)], 1, w1, ABERTURAS[1])
c2 = colliders("Gruta_N2", w2, [(baixo_plano, N2), (alto_plano, ALTA)], 2, w2, ABERTURAS[2])
for r in RAMPS.values():
    (x,y), (dx,dy), L, w, k = r["a"], r["d"], r["L"], r["w"]+.15, .06
    q = [[(x-dx*k-dy*s*w, y-dy*k+dx*s*w, r["za"]) for s in (1,-1)], [(x+dx*(L+k)-dy*s*w, y+dy*(L+k)+dx*s*w, r["zb"]) for s in (1,-1)]]
    c2.add("Rampa", f"sheet({fmt(q)},t=.04)", "Colisao")

# ---------------------------------------------------------------- montagem: props e luzes, em coordenadas do prefab no Unity
props, lights = [], []


def put(model, x, z, y=0.0, rot=0.0, scale=1.0, level=2, solid=False, **more):
    q = p(x, z)
    props.append({"model": model, "pos": [round(q[0],3), round(y,3), round(q[1],3)], "rot": rot, "scale": scale, "level": level, "solid": solid, **more})


AMBAR, CIANO, VIOLETA, DIA, AZUL = [1.0,.62,.28], [.16,.86,.92], [.62,.36,1.0], [.62,.78,.95], [.20,.42,.70]


def light(x, z, y, color, reach, power, level, kind="cristal"):
    q = p(x, z)
    lights.append({"pos": [round(q[0],3), round(y,3), round(q[1],3)], "color": color, "range": reach, "power": power, "level": level, "kind": kind})


def lamp(x, z, y, level, rot=0.0, reach=6.6, power=1.5, hang=False):
    """Lampião no gancho de uma escora (hang, y é o gancho) ou num poste próprio junto à parede."""
    if hang:
        put("Lampiao_Gruta", x, z, y, rot, 1.2, level)
        light(x, z, y-.34, AMBAR, reach, power, level, "lampiao")
    else:
        floor_y = N1 if level == 1 else N2
        put("Poste_Lampiao", x, z, floor_y, rot, 1, level)
        light(x-.30, z-.30, floor_y+1.62, AMBAR, reach, power, level, "lampiao")


def frame(x, z, floor_y, heading, level, model="Escora_Portal", lit=False):
    """heading: direção da galeria em graus no plano (0 = +X, 90 = +Z). O portal atravessa a galeria."""
    rot = 90-heading
    put(model, x, z, floor_y, rot, 1, level)
    if lit:
        a = heading*pi/180
        # o lampião fica no lado norte ou leste do vão, onde a câmera o vê
        side = max((-1,1), key=lambda s: s*(-sin(a)*VIEW[0]+cos(a)*VIEW[1]))
        lamp(x-sin(a)*.62*side, z+cos(a)*.62*side, floor_y+2.24, level, rot, hang=True)


# nível das escoras
put("Saida_Encosta", 405.9, 38.7, N1, 0, 1, 1)
light(405.9, 40.4, 2.6, DIA, 8.0, 1.5, 1, "dia")
put("Saida_Ilhota", 399.1, 89.0, N1, 0, 1, 1)
light(399.1, 89.2, 2.9, DIA, 6.5, 1.35, 1, "dia")
frame(404.6, 34.0, N1, 63, 1, lit=True)
frame(395.2, 31.3, N1, 172, 1, "Escora_Torta")
frame(391.4, 31.2, N1, 184, 1, "Escora_Torta", True)
frame(385.6, 27.0, N1, 262, 1, "Escora_Quebrada")
frame(397.6, 20.6, N1, 38, 1)
frame(401.9, 24.3, N1, 60, 1, lit=True)
frame(408.0, 20.5, N1, -14, 1)
for d in (-1.35, 0.0, 1.35):                                    # Três Escoras, nível seco
    frame(416.55+d*.52, 19.4-d*.86, N1, -59, 1, lit=d == 0)
frame(418.9, 13.6, N1, 265, 1, "Escora_Torta")
frame(399.85, 17.6, N1, 268, 1, lit=True)
frame(400.1, 10.6, N1, 272, 1)
frame(400.4, 4.6, N1, 275, 1, "Escora_Torta", True)
frame(398.4, -6.3, N1, 194, 1, "Escora_Quebrada")
frame(405.4, 29.1, N1, 16, 1)
frame(410.3, 33.2, N1, 66, 1, "Escora_Torta", True)
frame(417.9, 31.4, N1, 273, 1, lit=True)
frame(417.6, 26.0, N1, 241, 1)
frame(411.6, 41.9, N1, 134, 1, lit=True)
frame(406.4, 46.0, N1, 148, 1, "Escora_Torta")
frame(400.8, 51.8, N1, 124, 1, lit=True)
for i, z in enumerate((57.8, 62.4, 67.0, 76.0, 80.2, 84.4)):
    x = {57.8:398.95, 62.4:398.75, 67.0:399.1, 76.0:398.95, 80.2:398.4, 84.4:398.8}[z]
    frame(x, z, N1, 90, 1, ("Escora_Portal","Escora_Torta","Escora_Quebrada")[(0,1,0,2,1,0)[i]], i in (1,4))
put("Vagonete_Mina", 391.0, 21.9, N1+.03, -24, 1, 1, True)
put("Vagonete_Mina", 389.3, 22.5, N1+.03, -16, 1, 1, True)
put("Vagonete_Mina", 401.3, 71.9, N1, 63, 1, 1, True)
lamp(392.9, 22.2, 2.0, 1)
put("Placa_da_Mina", 398.6, 24.25, N1, 8, 1.1, 1, True)
put("Galeria_Selada", 392.9, -7.3, N1, -90, 1, 1, True)
lamp(395.4, -5.75, 2.0, 1, 0, 5.0, 1.0)
put("Polia_Quebrada", 418.7, 11.4, N1, 0, 1, 1, True)
lamp(419.9, 11.9, 2.1, 1)
put("Rocha_02_Massa", 379.1, 21.0, N1-.1, 20, .82, 1, True)     # desabamento
put("Rocha_03_Lajes", 380.2, 23.0, N1-.12, 75, .72, 1, True)
put("Estalactites_Curtas", 401.4, 73.6, 2.75, 0, .9, 1)
put("Cristais_Pequenos", 398.0, 73.2, N1, 30, 1.7, 1)
light(398.1, 73.2, .6, CIANO, 4.2, .75, 1)
put("Cristais_Pequenos", 402.0, 70.2, N1, 200, 1.4, 1)

# ligações entre níveis (nível 0 = sempre visível)
put("Poco_Vagonetes", 387.5, 8.4, N2, 0, 1, 0)
put("Poco_Bomba", 405.5, .3, N2, 0, 1, 0)
put("Guarda_Patamar", 405.5, .3, N2, 0, 1, 0)
put("Rampa_Juncao_Norte", 400, 16, 0, 0, 1, 0)
put("Rampa_Margem", 400, 16, 0, 0, 1, 2)
put("Rampa_Ventilacao", 400, 16, 0, 0, 1, 2)

# nível do lago
put("Bomba_de_Drenagem", 385.7, 6.9, N2, 25, 1, 2, True)
put("Bomba_de_Drenagem", 389.3, 3.8, N2, 205, .9, 2, True)
lamp(385.6, 8.35, N2+2.1, 2)
lamp(389.7, 7.9, N2+2.0, 2)
frame(392.2, 13.6, N2, 90, 2, lit=True)
frame(392.3, 19.2, N2, 90, 2, "Escora_Torta")
lamp(395.4, 25.3, N2+2.2, 2)
put("Ponte_Baixa", 404.6, 9.6, N2, 90, 1, 2)
frame(398.0, 8.9, N2, 30, 2, "Escora_Portal", True)             # moldura da vista do lago
lamp(409.7, 11.35, N2+1.7, 2)
for d in (-1.3, 0.0, 1.3):                                      # Três Escoras, nível molhado
    frame(413.9+d*.9, 8.25-d*.44, N2, -26, 2, "Escora_Torta" if d else "Escora_Portal", d == 0)
frame(417.9, 13.0, N2, 92, 2)
lamp(419.0, 15.6, N2+2.1, 2)
frame(412.3, 2.6, N2, 270, 2, "Escora_Torta", True)
lamp(404.4, -.95, N2+2.0, 2, 0, 5.4, 1.2)
frame(411.0, -8.4, N2, 235, 2, "Escora_Quebrada")
lamp(410.9, -9.0, N2+2.1, 2)
frame(383.8, -1.8, N2, 258, 2, "Escora_Torta", True)
frame(386.6, -8.8, N2, 304, 2)
put("Barreira_Ramal", 386.0, -4.6, N2, 48, 1, 2, True)
put("Cachoeira_Lamina", 410.7, 22.15, AGUA-.02, 0, 1, 2, water="queda")
put("Cachoeira_Lamina", 411.9, 22.30, AGUA-.02, 4, .98, 2, water="queda")
put("Cachoeira_Lamina", 409.7, 22.32, AGUA-.02, -5, .96, 2, water="queda")
put("Cachoeira_Espuma", 410.2, 22.0, AGUA+.01, 0, 1.15, 2, water="espuma")
put("Cachoeira_Espuma", 411.5, 22.05, AGUA+.015, 75, 1.05, 2, water="espuma")
put("Cachoeira_Ondulacao", 410.7, 21.8, AGUA+.005, 0, 2.1, 2, water="ondas")
light(410.6, 21.4, AGUA+1.0, [.42,.74,.88], 5.5, .75, 2, "agua")
for x, z, y, r, s in ((397.6,28.9,ALTA+.1,0,.86),(402.2,29.6,ALTA-.05,3,.92),(406.9,29.5,ALTA-.1,-4,.92)):
    put("Veio_Ciano", x, z, y, r, s, 2)
    light(x, z-1.1, y+1.5, CIANO, 6.2, 1.05, 2)
put("Veio_Ciano", 419.6, 19.6, N2+.9, -90, .95, 2)
light(418.6, 19.6, N2+2.4, CIANO, 6.0, 1.0, 2)
put("Veio_Ciano", 419.5, 12.6, N2, -90, .9, 2)
light(418.3, 12.6, N2+1.4, CIANO, 5.5, .85, 2)
for m, x, z, y, r, k in (("Longas",400.1,29.0,-1.35,0,.62),("Curtas",404.7,29.5,-1.25,8,.95),("Longas",408.6,28.6,-1.45,-6,.55),
                         ("Longas",419.7,21.8,-1.35,90,.66),("Curtas",419.4,16.4,-1.45,90,.95),("Longas",419.3,10.4,-1.55,82,.60),("Curtas",415.9,28.2,-1.2,45,.85)):
    put("Estalactites_"+m, x, z, y, r, k, 2)
for x, z, s, r in ((395.9,20.6,1.5,20),(396.3,13.4,1.7,80),(399.0,24.6,1.6,150),(405.9,25.2,1.8,10),(415.1,19.4,1.7,220),(414.6,13.2,1.5,300),(402.6,12.4,1.3,40),(406.8,12.6,1.2,190)):
    put("Cristais_Medios", x, z, AGUA-.52, r, s*1.45, 2)             # submersos na faixa rasa
    light(x, z, AGUA+.45, CIANO, 3.8, .75, 2)
put("Cristais_Grandes", 415.2, 22.2, AGUA-.35, 40, 1.7, 2)
light(415.0, 21.8, AGUA+1.2, CIANO, 5.8, 1.0, 2)
put("Cristais_Pequenos", 393.6, 16.4, N2, 0, 1.6, 2)
put("Rocha_01_Paredao", 412.9, 29.0, ALTA-.5, 0, .55, 2)
put("Rocha_03_Lajes", 397.0, 12.0, AGUA-.45, 30, .75, 2)
put("Rocha_03_Lajes", 403.6, 23.8, AGUA-.50, 160, .85, 2)
put("Rocha_02_Massa", 412.4, 13.9, AGUA-1.5, 200, .55, 2)
put("Cristais_Pequenos", 414.0, -4.2, N2, 90, 1.7, 2)
light(413.3, -4.2, N2+.6, CIANO, 3.8, .6, 2)
put("Cristais_Pequenos", 406.6, -11.1, N2, 0, 1.8, 2)
light(406.4, -11.5, N2+.6, CIANO, 4.0, .7, 2)
put("Cristais_Medios", 390.4, -11.2, N2, 15, 1.2, 2)
light(390.2, -11.6, N2+.7, VIOLETA, 4.0, .5, 2, "veio")

# Teto do lago: a câmera do jogo não o vê, mas a água reflete. Nível 3 = desenhado só pela câmera do espelho.
put("Teto_do_Lago", 400, 16, 0, 0, 1, 3)
for i, (m, x, z, k, r) in enumerate(TETO):
    put("Cristais_"+m, x, z, .02, r, k, 3, flip=True)
    light(x, z, -.7, VIOLETA if i % 4 == 3 else CIANO, 3.2, 1.1, 2, "teto")      # só no modo leve: risca a água sem a câmera do espelho
for m, x, z, k, r in (("Longas",403.5,17.5,1.1,15),("Curtas",408.5,21.0,1.5,200),("Longas",412.5,24.5,1.2,40),("Curtas",406.0,26.0,1.4,90),
                      ("Longas",416.5,19.0,1.1,70),("Curtas",413.0,16.5,1.4,130),("Longas",408.0,30.5,1.1,0),("Curtas",400.0,21.0,1.4,30)):
    put("Estalactites_"+m, x, z, .25, r, k, 3)

# Câmara dos Veios
put("Veio_Violeta", 394.4, -11.3, N2, 0, 1.12, 2)
put("Veio_Ciano", 398.3, -11.9, N2, -22, .95, 2)
put("Cristais_Grandes", 396.6, -12.5, N2-.05, 10, 1.8, 2, True)
put("Cristais_Grandes", 398.7, -17.2, N2-.05, 130, 1.4, 2, True)
put("Cristais_Medios", 392.7, -13.2, N2, 60, 1.35, 2)
put("Cristais_Medios", 392.9, -17.6, N2, 200, 1.1, 2)
put("Cristais_Pequenos", 395.6, -18.0, N2, 0, 1.9, 2)
light(394.6, -13.0, N2+1.5, VIOLETA, 6.4, .85, 2, "veio")
light(399.0, -16.6, N2+1.4, VIOLETA, 5.4, .62, 2, "veio")
light(396.8, -13.4, N2+1.1, CIANO, 5.8, 1.4, 2, "veio")
light(393.0, -17.2, N2+.7, CIANO, 3.8, .55, 2, "veio")
put("Pista_Nota_do_Mineiro", 397.95, 23.55, N1+.06, 25, 1.6, 1)

zones = [
    {"name": "lago", "level": 2, "size": 6.4, "poly": [[round(c, 3) for c in p(*q)] for q in ((393.4,8.0),(393.4,30.5),(420.5,30.5),(420.5,9.9),(411,8.0))]},
    {"name": "margem_oeste", "level": 2, "size": 5.4, "poly": [[round(c, 3) for c in p(*q)] for q in ((390.6,9.5),(390.6,24.5),(393.4,24.5),(393.4,9.5))]},
    {"name": "veios", "level": 2, "size": 4.9, "poly": [[round(c, 3) for c in p(*q)] for q in ((390,-20),(402,-20),(402,-10.5),(390,-10.5))]},
]


def rings(poly):
    return [[[round(x,3), round(y,3)] for x, y in r.coords[:-1]] for g in getattr(poly, "geoms", [poly]) for r in [g.exterior, *g.interiors]]


def lake_map(path, texel=.125, reach=5.0):
    """Distância até a margem, em tons de cinza. O shader da água lê a profundidade daqui, em pixels visíveis."""
    import numpy as np
    import shapely
    import struct
    import zlib
    x0, y0, x1, y1 = agua.buffer(.75).bounds
    w, h = round((x1-x0)/texel), round((y1-y0)/texel)
    gx, gy = np.meshgrid(x0+(np.arange(w)+.5)*texel, y0+(np.arange(h)+.5)*texel)
    q = shapely.points(gx.ravel(), gy.ravel())
    # a ponte não é margem: a água passa por baixo dela
    d = np.where(shapely.contains(agua, q), shapely.distance(agua.boundary, q), 0)
    img = np.clip(d/reach*255, 0, 255).astype(np.uint8).reshape(h, w)[::-1]
    raw = b"".join(b"\0"+row.tobytes() for row in img)
    chunk = lambda t, b: struct.pack(">I", len(b))+t+b+struct.pack(">I", zlib.crc32(t+b))
    path.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 0, 0, 0, 0))+chunk(b"IDAT", zlib.compress(raw))+chunk(b"IEND", b""))
    data = __import__("json").loads((OUT/"montagem.json").read_text())
    data["lakeMap"] = {"min": [round(x0,3), round(y0,3)], "size": [round(w*texel,3), round(h*texel,3)], "reach": reach}
    (OUT/"montagem.json").write_text(dumps(data, indent=1))


if __name__ == "__main__":
    PIPE.mkdir(parents=True, exist_ok=True)
    OUT.mkdir(parents=True, exist_ok=True)
    for old in [*PIPE.glob("*.pipe"), *OUT.glob("*.glb")]:
        old.unlink()
    (OUT / "montagem.json").write_text(dumps({
        "origin": [ORIGIN[0], -24.0, ORIGIN[1]], "water": AGUA,
        "nodes": {k: [round(p(x,z)[0],3), y, round(p(x,z)[1],3)] for k, (x,z,y) in NODES.items()},
        "props": props, "lights": lights, "zones": zones,
        "sectors": sorted(n for n in Piece.all if n.startswith(("Setor_","Trilhos_","Lago_"))),
        "plan": {"n1": rings(w1), "n2": rings(cavidade2), "agua": rings(agua), "caminho2": rings(w2)},
    }, indent=1))
    lake_map(OUT/"mapa_do_lago.png")
    failures = []
    for name, part in sorted(Piece.all.items()):
        part.save()
        run = subprocess.run(["node", str(SCULTA), "eval", "--strict", "--scene", "--out", str(OUT/f"{name}.glb"), str(PIPE/f"{name}.pipe")],
                             capture_output=True, text=True)
        if run.returncode:
            failures.append((name, run.returncode, (run.stdout+run.stderr)[-400:]))
    print("pecas", len(Piece.all), "falhas", len(failures), stats, "props", len(props), "luzes", len(lights),
          "area n1", round(w1.area), "n2", round(w2.area), "agua", round(agua.area))
    for f in failures[:6]:
        print("FALHA", *f)
    sys.exit(bool(failures))
