"""Pinta as paredes externas de uma casa modular (spec 239), a partir do montagem.json dela.

python3 Tools/Paredes239/pintar.py Nogueira      -> output/Paredes239/Piloto/Nogueira.png e Nogueira.json
As quatro faces ficam lado a lado (fachada, direita, fundo, esquerda), vistas de fora, a 32 px por metro.
Janelas, porta, quinas e empenas vêm da montagem: chuva, desgaste e reboco caído seguem a posição delas.
O JSON traz o lugar de cada face na imagem e o contorno das falhas que ganham relevo. Mesmo resultado a cada execução.
"""
import json
import sys
import zlib
from pathlib import Path

import numpy as np
from PIL import Image

RAIZ = Path(__file__).resolve().parents[2]
ARTE = RAIZ / "Freyja/Assets/_Project/Art/Environment"
SAIDA = RAIZ / "output/Paredes239/Piloto"
PX, MARGEM, TAMANHO = 32, 8, (1024, 256)
ANDAR, CAIMENTO, QUINA = 2.6, .49, .30
JANELA, PEITORIL, PORTA = .53, .82, .71           # meia largura do peitoril, altura dele e meia largura da guarnição

CORES = {
    "terracota": [(160, 94, 66), (181, 112, 79), (200, 130, 94), (212, 143, 103), (223, 157, 113), (233, 172, 126)],
}
EMBOCO = np.array([(188, 146, 106), (205, 164, 121), (217, 180, 138)], float)
PEDRA = np.array([(139, 114, 86), (155, 129, 98), (170, 144, 111), (184, 159, 126)], float)
JUNTA = np.array((112, 84, 61), float)
TERRA = np.array((122, 92, 62), float)
MUSGO = np.array((104, 104, 62), float)

# Falhas grandes: (face, distância da borda esquerda de quem olha, altura do centro, largura, altura), em metros.
CASAS = {
    "Nogueira": dict(pasta="CasaNogueira192", cor="terracota", sinal="porta_gasta",
        falhas=[("esquerda", .62, .62, .95, .95), ("esquerda", 6.48, 2.62, .80, 1.10),
                ("fachada", 4.86, 2.62, .60, .72), ("fachada", .46, .42, .50, .56),
                ("direita", .70, .55, .80, .80), ("direita", 5.6, 3.6, .90, .70), ("fundo", 4.7, .60, .90, .90), ("fundo", 1.9, 3.4, 1.10, .60)],
        remendos=[("esquerda", 2.05, 2.55, 1.00, .62), ("fachada", 1.98, 4.10, .62, .95), ("fundo", 3.2, 1.4, .9, 1.1)]),
}


def ruido(rng, h, w, passo, oitavas=3):
    """Ruído suave em -1..1. `passo` é o tamanho da mancha maior, em pixels (altura, largura)."""
    total, peso = np.zeros((h, w)), 0
    for k in range(oitavas):
        py, px = max(1.5, passo[0] / 2**k), max(1.5, passo[1] / 2**k)
        g = rng.uniform(-1, 1, (int(h / py) + 3, int(w / px) + 3))
        y, x = np.arange(h) / py, np.arange(w) / px
        i, j = y.astype(int), x.astype(int)
        u, v = (y - i)[:, None], (x - j)[None]
        u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v)
        total += .55**k * ((g[i][:, j] * (1 - v) + g[i][:, j + 1] * v) * (1 - u) + (g[i + 1][:, j] * (1 - v) + g[i + 1][:, j + 1] * v) * u)
        peso += .55**k
    return total / peso * 1.7


def passo(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


class Face:
    def __init__(self, nome, largura, rng):
        self.nome, self.larg, self.rng = nome, largura, rng
        self.w = round(largura * PX)
        self.h = TAMANHO[1] - 2 * MARGEM
        self.u = np.broadcast_to((np.arange(self.w) + .5) / PX, (self.h, self.w))
        self.z = np.broadcast_to(((self.h - np.arange(self.h)) - .5)[:, None] / PX, (self.h, self.w))
        self.janelas, self.portas, self.empena = [], [], False
        self.relevo = []

    def n(self, py, px, oitavas=3):
        return ruido(self.rng, self.h, self.w, (py, px), oitavas)

    def topo(self):
        """Altura da parede em cada coluna: beiral reto ou as duas águas da empena."""
        beiral = 2 * ANDAR
        return beiral + (np.minimum(self.u, self.larg - self.u) * CAIMENTO if self.empena else 0)

    def misturar(self, alvo, k):
        self.rgb = self.rgb * (1 - k[..., None]) + alvo * k[..., None]


def ler_faces(pasta, rng):
    m = json.loads((ARTE / pasta / "montagem.json").read_text())
    W, D = m["width"], m["depth"]
    faces = {n: Face(n, l, rng) for n, l in (("fachada", W), ("direita", D), ("fundo", W), ("esquerda", D))}
    lados = {0: ("fachada", lambda x, y: x), 90: ("direita", lambda x, y: y), 180: ("fundo", lambda x, y: W - x), 270: ("esquerda", lambda x, y: D - y)}
    for i in m["instances"]:
        nome, giro = i["asset"].split("/")[-1], round(i["yaw"]) % 360
        if giro not in lados: continue
        face, medir = faces[lados[giro][0]], lados[giro][1]
        if nome == "peitoril": face.janelas.append((medir(i["x"], i["y"]), i["z"]))
        elif nome == "guarnicao": face.portas.append((medir(i["x"], i["y"]), i["z"]))
        elif nome.startswith(("empena", "a173_empena", "a176_empena")): face.empena = True
    return faces


def cal(f, rampa):
    """Caiação: manchas largas, pinceladas deitadas, cor viva sob o beiral e desbotada no meio da parede."""
    tom = .62 * f.n(46, 60) + .30 * f.n(12, 20, 2) + .34 * f.n(2.2, 17, 2)
    abaixo = f.topo() - f.z
    beira = 1 - passo(abaixo + .14 * f.n(6, 10, 2), .30, .62)
    sol = passo(abaixo, .55, 1.3) * passo(f.z, .7, 1.7)
    tom = tom - 1.35 * beira + .42 * sol
    passo_px = f.rng.uniform(-.16, .16, tom.shape)
    nivel = np.clip(np.round(2.25 + 1.15 * tom + passo_px), 0, len(rampa) - 1).astype(int)
    f.rgb = np.array(rampa, float)[nivel]


def remendo(f, u0, z0, larg, alt):
    """Massa nova: retângulo de cantos gastos, um tom ao lado, com a marca da desempenadeira."""
    borda = np.maximum(np.abs(f.u - u0) / (larg / 2), np.abs(f.z - z0) / (alt / 2)) + .16 * f.n(5, 7, 2)
    dentro = borda < 1
    cor = np.array((217, 156, 115)) + 5 * np.round(f.n(2, 14, 1))[..., None]
    f.misturar(cor, .72 * dentro)
    f.misturar(np.array((158, 104, 78)), .55 * ((borda >= 1) & (borda < 1.07)))


def chuva(f):
    """Escorrido que nasce nos dois cantos do peitoril e some para baixo; e nas quinas, vindo do beiral."""
    escuro = np.zeros_like(f.u)
    for u0, z0 in f.janelas:
        for lado in (-1, 1):
            for _ in range(3):
                x = u0 + lado * (JANELA - f.rng.uniform(.0, .13)); fim = f.rng.uniform(.45, 1.15); larg = f.rng.uniform(.016, .034)
                desce = z0 - .08 - f.z
                serpente = x + .018 * np.sin(f.z * 7 + x * 9)
                k = (np.abs(f.u - serpente) < larg) * (desce > 0) * (1 - passo(desce, fim * .35, fim))
                escuro = np.maximum(escuro, k * f.rng.uniform(.55, .95))
        desce = z0 - .08 - f.z                      # véu largo e fraco sob o peitoril, que afina para baixo
        escuro = np.maximum(escuro, .24 * (np.abs(f.u - u0) < JANELA - .35 * desce) * (desce > 0) * (1 - passo(desce + .22 * f.n(7, 3, 2), .05, .48)))
    grao = f.rng.uniform(0, 1, f.u.shape)
    f.misturar(np.array((116, 74, 56)), .62 * (escuro > grao * .75) * (.35 + .65 * escuro))


def pe(f, varrido):
    """Umidade até 60 cm, com a linha de sal no alto e terra respingada. Na fachada varrida o pé fica claro."""
    alt = .36 + .15 * f.n(40, 34, 3) if not varrido else .20 + .06 * f.n(40, 30, 2)
    alt = np.broadcast_to(alt[f.h // 2], f.u.shape) + .04 * f.n(3, 5, 1)
    molhado = f.z < alt
    if varrido:
        f.misturar(np.array((236, 180, 134)), .70 * (f.z < alt + .16))
        f.misturar(TERRA, .30 * (f.z < alt * .45))
        return
    f.misturar(np.array((128, 80, 58)), .52 * molhado)
    f.misturar(MUSGO, .42 * (f.z < alt * .42 + .05 * f.n(4, 6, 2)))
    f.misturar(np.array((234, 186, 144)), .50 * ((f.z >= alt) & (f.z < alt + .07) & (f.n(4, 9, 2) > -.25)))
    pingo = f.rng.uniform(0, 1, f.u.shape) > .955 + .045 * passo(f.z, .1, .8)
    f.misturar(TERRA, .60 * pingo)


def alvenaria(f):
    """Pedra irregular que aparece onde o reboco caiu."""
    rgb = np.zeros((f.h, f.w, 3)); rgb[:] = JUNTA
    y = 0
    while y < f.h:
        a = int(f.rng.integers(5, 10)); x = -int(f.rng.integers(0, 9))
        while x < f.w:
            l = int(f.rng.integers(5, 17)); tom = f.rng.integers(0, len(PEDRA)); s = int(f.rng.integers(0, 2))
            y0, y1, x0, x1 = min(f.h, y + s), min(f.h, y + a - 1), max(0, x), min(f.w, x + l - 1)
            if x1 > x0 and y1 > y0:
                rgb[y0:y1, x0:x1] = PEDRA[tom] + f.rng.integers(-5, 6, (y1 - y0, x1 - x0, 1))
                rgb[y0, x0:x1] += 14
                rgb[y1 - 1, x0:x1] -= 12
                if x1 - x0 > 5: rgb[y0, x0] = rgb[y1 - 1, x1 - 1] = JUNTA
            x += l
        y += a
    return rgb


def dilatar(m, n=1):
    for _ in range(n):
        p = np.pad(m, 1)
        m = p[1:-1, 1:-1] | p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]
    return m


def falha(f, pedra, u0, z0, larg, alt):
    """Reboco caído, com contorno em degraus de 2 px: pedra no meio, emboço em volta e sombra na borda de cima."""
    d = np.hypot((f.u - u0) / (larg / 2), (f.z - z0) / (alt / 2)) + .46 * f.n(9, 9, 2)
    d = np.kron(d[::2, ::2], np.ones((2, 2)))[:f.h, :f.w]
    buraco = d < .80
    casca = (d < 1.12) & ~buraco
    tom = np.clip(np.round(1 + f.n(4, 5, 2)), 0, 2).astype(int)
    f.rgb[casca] = EMBOCO[tom][casca]
    f.rgb[buraco] = pedra[buraco]
    baixo = np.roll(buraco, 1, 0) & buraco
    f.rgb[buraco & ~baixo] = (92, 64, 46)                       # sombra da espessura do reboco, no alto
    fora = casca | buraco
    f.rgb[fora & ~np.roll(fora, 1, 0)] = (138, 90, 66)
    f.rgb[np.roll(fora, 1, 0) & ~fora] = (228, 186, 154)         # luz na borda de baixo
    f.relevo.append(fora)


def lascas(f):
    """Pontos onde só a cal saiu, perto das quinas, da porta e do pé."""
    perto = np.minimum(f.u, f.larg - f.u) - QUINA
    chance = .42 * (1 - passo(perto, .0, .55)) + .26 * (1 - passo(f.z, .25, .9))
    m = (f.n(4, 5, 2) + chance > 1.12) & (chance > .04)
    f.rgb[m] = EMBOCO[1]
    f.rgb[m & ~np.roll(m, 1, 0)] = (150, 100, 74)


def trincas(f):
    """Trinca fina que sai do canto de cima de algumas janelas."""
    for u0, z0 in f.janelas:
        if f.rng.uniform() > .5: continue
        lado = f.rng.choice((-1, 1)); x, z = u0 + lado * .50, z0 + 1.12
        for _ in range(int(f.rng.integers(9, 20))):
            j, i = int(x * PX), int(f.h - z * PX)
            if 0 <= i < f.h and 0 <= j < f.w: f.rgb[i, j] = f.rgb[i, j] * .35 + np.array((92, 56, 42)) * .65
            x += lado * f.rng.choice((0, 1, 1)) / PX; z += f.rng.choice((0, 1, 1)) / PX


def porta_gasta(f):
    """Nogueira: a terracota some em volta da porta, na altura da mão e da cesta de pão."""
    for u0, z0 in f.portas:
        lado = np.abs(f.u - u0) - PORTA
        k = (1 - passo(lado, .02, .50)) * (lado > -.02) * passo(f.z, .35, .75) * (1 - passo(f.z, 1.25, 1.75))
        g = k + .42 * f.n(5, 5, 2) * (k > .05)
        f.misturar(np.array((240, 184, 138)), .85 * (g > .20))
        f.misturar(np.array((232, 196, 152)), .85 * (g > .66))


def pintar(nome):
    casa = CASAS[nome]
    rng = np.random.default_rng(zlib.crc32(nome.encode()))
    faces = ler_faces(casa["pasta"], rng)
    folha = np.zeros((TAMANHO[1], TAMANHO[0], 3)); folha[:] = CORES[casa["cor"]][2]
    dados, x = {"casa": nome, "px_por_metro": PX, "tamanho": TAMANHO, "faces": {}, "relevo": {}}, MARGEM
    for f in faces.values():
        cal(f, CORES[casa["cor"]])
        for r in casa["remendos"]:
            if r[0] == f.nome: remendo(f, *r[1:])
        chuva(f)
        pe(f, casa["sinal"] == "porta_gasta" and bool(f.portas))
        lascas(f)
        trincas(f)
        if casa["sinal"] == "porta_gasta": porta_gasta(f)
        pedra = alvenaria(f)
        for q in casa["falhas"]:
            if q[0] == f.nome: falha(f, pedra, *q[1:])
        y = MARGEM
        bloco = np.pad(f.rgb, ((MARGEM, MARGEM), (MARGEM, MARGEM), (0, 0)), "edge")      # margem evita cor vizinha nos mipmaps
        folha[y - MARGEM:y + f.h + MARGEM, x - MARGEM:x + f.w + MARGEM] = bloco
        dados["faces"][f.nome] = {"x": x, "y": y, "w": f.w, "h": f.h, "metros": f.larg}
        dados["relevo"][f.nome] = [trechos(m) for m in f.relevo]
        x += f.w + 2 * MARGEM
    SAIDA.mkdir(parents=True, exist_ok=True)
    img = Image.fromarray(np.clip(folha, 0, 255).astype(np.uint8))
    img.save(SAIDA / f"{nome}.png")
    (SAIDA / f"{nome}.json").write_text(json.dumps(dados, separators=(",", ":")))
    for f in faces.values(): print(f.nome, f"{f.w}x{f.h}", "janelas", len(f.janelas), "portas", len(f.portas), "luminância ±%.1f" % np.std(f.rgb @ (.299, .587, .114)))


def trechos(m):
    """Máscara em faixas [linha, coluna inicial, coluna final), para montar o relevo sem um quadrado por pixel."""
    saida = []
    for i in np.flatnonzero(m.any(1)):
        b = np.flatnonzero(np.diff(np.concatenate(([0], m[i].astype(int), [0]))))
        saida += [[int(i), int(a), int(c)] for a, c in zip(b[::2], b[1::2])]
    return saida


if __name__ == "__main__":
    for nome in sys.argv[1:] or CASAS: pintar(nome)
