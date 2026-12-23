"""Pinta as paredes externas de uma casa modular (spec 239), a partir do montagem.json dela.

python3 Tools/Paredes239/pintar.py [Nogueira ...]   -> output/Paredes239/Piloto/<Casa>.png e <Casa>.json (sem nome, faz todas)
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
    "caiado": [(199, 193, 177), (217, 212, 197), (231, 227, 213), (238, 234, 222), (244, 241, 231), (249, 247, 239)],
    "rosa": [(192, 112, 98), (208, 144, 126), (221, 174, 154), (227, 185, 164), (232, 195, 174), (237, 205, 185)],
    "ocre": [(174, 128, 60), (195, 149, 77), (214, 170, 96), (223, 183, 111), (230, 195, 128), (237, 207, 146)],
    "esverdeado": [(163, 162, 120), (185, 182, 141), (204, 199, 160), (213, 209, 173), (221, 217, 184), (228, 225, 197)],
    "creme": [(175, 151, 114), (196, 173, 136), (213, 192, 157), (221, 202, 169), (228, 212, 182), (235, 222, 196)],
    "creme_gasto": [(163, 142, 110), (184, 165, 132), (202, 184, 152), (211, 195, 165), (219, 205, 178), (227, 215, 191)],
}
# Tons das marcas em cada cor: escorrido, pé molhado, sal, borda na sombra, borda na luz, trinca, lasca, remendo e gasto.
MARCAS = {
    "terracota": dict(escorre=(116, 74, 56), molhado=(128, 80, 58), sal=(234, 186, 144), sombra=(138, 90, 66), luz=(228, 186, 154), trinca=(92, 56, 42),
                      lasca=(150, 100, 74), remendo=(217, 156, 115), risco=(158, 104, 78), varrido=(236, 180, 134)),
    "caiado": dict(escorre=(138, 128, 108), molhado=(168, 153, 125), sal=(250, 248, 241), sombra=(163, 152, 131), luz=(252, 250, 244), trinca=(118, 105, 86),
                   lasca=(172, 160, 138), remendo=(222, 212, 190), risco=(190, 180, 160), varrido=(250, 248, 240)),
    "rosa": dict(escorre=(146, 100, 88), molhado=(168, 118, 100), sal=(243, 222, 208), sombra=(160, 112, 98), luz=(245, 222, 208), trinca=(112, 72, 62),
                 lasca=(172, 124, 108), remendo=(228, 188, 164), risco=(182, 138, 122), varrido=(240, 212, 196)),
    "ocre": dict(escorre=(132, 96, 48), molhado=(148, 108, 56), sal=(238, 212, 158), sombra=(146, 106, 52), luz=(242, 214, 156), trinca=(98, 68, 32),
                 lasca=(156, 114, 60), remendo=(226, 188, 122), risco=(166, 124, 66), varrido=(238, 208, 148)),
    "esverdeado": dict(escorre=(122, 120, 84), molhado=(140, 134, 94), sal=(232, 230, 206), sombra=(138, 136, 98), luz=(234, 232, 206), trinca=(92, 90, 62),
                       lasca=(150, 146, 106), remendo=(212, 204, 168), risco=(158, 154, 116), varrido=(228, 224, 196)),
    "creme": dict(escorre=(136, 114, 84), molhado=(154, 128, 94), sal=(240, 230, 208), sombra=(150, 126, 94), luz=(242, 230, 204), trinca=(102, 82, 58),
                  lasca=(162, 138, 104), remendo=(222, 206, 176), risco=(170, 148, 114), varrido=(238, 226, 200)),
}
MARCAS["creme_gasto"] = MARCAS["creme"]
EMBOCO = np.array([(188, 146, 106), (205, 164, 121), (217, 180, 138)], float)
PEDRA = np.array([(139, 114, 86), (155, 129, 98), (170, 144, 111), (184, 159, 126)], float)
JUNTA = np.array((112, 84, 61), float)
CINZA = np.array([(128, 119, 103), (140, 131, 113), (152, 142, 122), (166, 155, 135)], float)      # térreo de pedra da 195
CAL_JUNTA = np.array((188, 177, 153), float)
TERRA = np.array((122, 92, 62), float)
MUSGO = np.array((104, 104, 62), float)

# Falhas grandes: (face, distância da borda esquerda de quem olha, altura do centro, largura, altura), em metros. Remendos: idem, mais a cor.
# `pe` = altura média e variação da umidade; `chuva`, `lascas`, `contraste`, `beira` e `sol` regulam o desgaste. `faces` troca o ajuste de uma face.
CASAS = {
    "Nogueira": dict(pasta="CasaNogueira192", cor="terracota", sinal="porta_gasta", porta="madeira_escura", telha="tostada",
        falhas=[("esquerda", .62, .62, .95, .95), ("esquerda", 6.48, 2.62, .80, 1.10),
                ("fachada", 4.86, 2.62, .60, .72), ("fachada", .46, .42, .50, .56),
                ("direita", .70, .55, .80, .80), ("direita", 5.6, 3.6, .90, .70), ("fundo", 4.7, .60, .90, .90), ("fundo", 1.9, 3.4, 1.10, .60)],
        remendos=[("esquerda", 2.05, 2.55, 1.00, .62), ("fachada", 1.98, 4.10, .62, .95), ("fundo", 3.2, 1.4, .9, 1.1)]),
    "Moura": dict(pasta="CasaMoura186", cor="caiado", giro=90, porta="madeira_oliva", telha="tostada", chuva=1.5, veu=.42, contraste=1.25,
        faces={"fachada": dict(chuva=.22, veu=.10, contraste=1.0, sol=.10, lascas=0, trincas=0, pe=(.13, .04), varrido=True)},
        falhas=[("direita", 4.72, .60, .85, .90), ("direita", .72, 2.70, .62, .90), ("fundo", 1.0, .6, .9, .9), ("fundo", 3.9, 3.6, 1.0, .7), ("esquerda", .7, 2.4, .7, .9)],
        remendos=[("direita", 4.35, 4.05, .80, .70)]),
    "Faria": dict(pasta="CasaFaria185", cor="rosa", porta="madeira_oliva", telha="laranja", sinal="sol", beira=2.3, sol=.62, chuva=.8, contraste=1.05,
        falhas=[("esquerda", .66, 2.55, .72, 1.00), ("esquerda", 6.15, .50, .95, .74), ("fachada", 4.88, 2.58, .52, .70),
                ("fundo", 2.7, 2.6, 1.1, .8), ("direita", 5.4, .6, .9, .9), ("direita", 6.4, 3.8, .7, .9)],
        remendos=[("esquerda", 4.5, 4.35, .70, .85)]),
    "Batista": dict(pasta="CasaBatista189", cor="ocre", giro=90, porta="madeira_oliva", telha="tostada", chuva=.75, lascas=.45, trincas=0, falhas=[],
        remendos=[("direita", 5.35, 3.35, 1.25, 1.05, (203, 171, 122)), ("direita", 4.45, 1.55, .95, 1.20, (229, 192, 124)), ("direita", 6.35, .85, .75, .95, (188, 140, 70)),
                  ("direita", .72, 2.62, .60, .80, (190, 143, 72)), ("fachada", 2.72, 3.42, .78, 1.05, (230, 194, 128)), ("fachada", 4.86, 2.62, .56, .62, (203, 171, 122)),
                  ("fundo", 1.6, 1.4, 1.1, 1.0, (203, 171, 122)), ("fundo", 3.9, 3.7, 1.0, .9, (229, 192, 124)), ("esquerda", 1.0, 2.6, 1.0, .9, (188, 140, 70))]),
    "Neves": dict(pasta="CasaNeves187", cor="esverdeado", porta="madeira_castanha", telha="laranja", sinal="horta", pe=(.66, .20), chuva=.9,
        falhas=[("esquerda", .66, 3.35, .72, .95), ("fachada", .48, 2.60, .46, .62), ("fachada", 4.92, .44, .50, .50),
                ("fundo", 2.7, 3.2, 1.2, .8), ("direita", .8, .6, .9, .8), ("direita", 5.6, 2.6, .9, 1.0)],
        remendos=[("esquerda", 3.10, 4.10, .62, .90)]),
    "Costa": dict(pasta="CasaCosta190", cor="caiado", porta="madeira_azul_petroleo", telha="laranja", sinal="rasgo", chuva=.30, veu=.08, lascas=0, trincas=0,
        contraste=1.35, beira=.35, sol=.30, pe=(.16, .05), falhas=[("fundo", 4.6, .5, .7, .7)], remendos=[]),
    "Gomes": dict(pasta="CasaGomes176", cor="creme_gasto", porta="madeira_castanha", telha="musgo", sinal="maresia", pedra=True, chuva=.8, contraste=1.1,
        falhas=[("esquerda", 2.72, 4.30, .95, .80), ("esquerda", 5.0, 3.10, .52, .70), ("fachada", .48, 3.05, .42, .60), ("fachada", 3.70, 4.72, .62, .50),
                ("fundo", 1.2, 3.4, 1.0, .9), ("fundo", 3.9, 4.2, 1.2, .8), ("direita", 1.4, 3.8, 1.1, 1.0)], remendos=[]),
    "Marcal_Artur": dict(pasta="CasaMarcal173", cor="caiado", porta="madeira_azul_petroleo", telha="laranja", sinal="barra", chuva=.85, veu=.20, contraste=1.0,
        falhas=[("esquerda", .70, 2.75, .80, .95), ("esquerda", 6.30, 3.05, .70, .80), ("fachada", 4.88, 2.62, .52, .62), ("fundo", 2.7, 3.0, 1.2, .9), ("direita", 5.6, 3.0, .9, .9)],
        remendos=[("esquerda", 5.62, 4.45, .66, .60)]),
    "Marcal_Raul": dict(pasta="CasaMarcalRaul194", cor="creme", porta="madeira_vermelho_oxido", telha="tostada", sinal="placas", chuva=.9, contraste=1.1, lascas=.6,
        falhas=[("esquerda", .64, .56, .74, .80), ("fachada", 3.02, 3.95, .60, .56), ("fundo", 4.6, .6, .8, .8), ("direita", 4.3, 2.4, 1.0, .9)], remendos=[]),
    "Pires": dict(pasta="B2Modular158", cor="creme", porta="oliva_clara", telha="laranja", sinal="caixas", andares=1, chuva=1.0, contraste=1.05,
        falhas=[("esquerda", .56, .56, .56, .80), ("fachada", 4.86, 1.92, .50, .56), ("fundo", 3.0, 1.2, 1.1, .8), ("direita", .8, .6, .7, .8)],
        remendos=[("esquerda", 1.62, 2.86, .80, .50)]),
    "Seixas": dict(pasta="CasaSeixas193", cor="creme", giro=90, porta="madeira_vermelho_oxido", telha="musgo", sinal="beiral", pedra=True, chuva=0, veu=0, trincas=0, contraste=.95,
        falhas=[("direita", 4.62, 3.55, .80, .80), ("fachada", 2.70, 3.05, .74, .50), ("fundo", 1.5, 3.6, 1.0, .8), ("esquerda", 4.6, 3.6, .8, .9)], remendos=[]),
}
PADRAO = dict(giro=0, sinal="", andares=2, pedra=False, chuva=1, veu=.24, contraste=1.15, beira=1.35, sol=.42, lascas=1, trincas=.5, pe=(.36, .15), varrido=False, faces={})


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
    def __init__(self, nome, largura, rng, andares=2):
        self.nome, self.larg, self.rng, self.andares = nome, largura, rng, andares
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
        beiral = self.andares * ANDAR
        return beiral + (np.minimum(self.u, self.larg - self.u) * CAIMENTO if self.empena else 0)

    def misturar(self, alvo, k):
        self.rgb = self.rgb * (1 - k[..., None]) + alvo * k[..., None]


def ler_faces(pasta, rng, andares=2):
    m = json.loads((ARTE / pasta / "montagem.json").read_text())
    W, D = m["width"], m["depth"]
    faces = {n: Face(n, l, rng, andares) for n, l in (("fachada", W), ("direita", D), ("fundo", W), ("esquerda", D))}
    lados = {0: ("fachada", lambda x, y: x), 90: ("direita", lambda x, y: y), 180: ("fundo", lambda x, y: W - x), 270: ("esquerda", lambda x, y: D - y)}
    for i in m["instances"]:
        nome, giro = i["asset"].split("/")[-1], round(i["yaw"]) % 360
        if "empena" in nome:                        # a da casa dos Pires tem outro giro: vale a posição
            faces["esquerda" if i["x"] < W / 2 else "direita"].empena = True
        if giro not in lados: continue
        face, medir = faces[lados[giro][0]], lados[giro][1]
        if nome == "peitoril": face.janelas.append((medir(i["x"], i["y"]), i["z"]))
        elif nome == "guarnicao": face.portas.append((medir(i["x"], i["y"]), i["z"]))
    return faces


def cal(f, rampa, a):
    """Caiação: manchas largas, pinceladas deitadas, cor viva sob o beiral e desbotada no meio da parede."""
    tom = .62 * f.n(46, 60) + .30 * f.n(12, 20, 2) + .34 * f.n(2.2, 17, 2)
    abaixo = f.topo() - f.z
    beira = 1 - passo(abaixo + .14 * f.n(6, 10, 2), .30, .62)
    sol = passo(abaixo, .55, 1.3) * passo(f.z, .7, 1.7)
    tom = tom - a["beira"] * beira + a["sol"] * sol
    passo_px = f.rng.uniform(-.16, .16, tom.shape)
    nivel = np.clip(np.round(2.25 + a["contraste"] * tom + passo_px), 0, len(rampa) - 1).astype(int)
    f.rgb = np.array(rampa, float)[nivel]


def remendo(f, u0, z0, larg, alt, tom=None):
    """Massa nova: retângulo de cantos gastos, um tom ao lado, com a marca da desempenadeira."""
    borda = np.maximum(np.abs(f.u - u0) / (larg / 2), np.abs(f.z - z0) / (alt / 2)) + .16 * f.n(5, 7, 2)
    dentro = borda < 1
    cor = np.array(tom or f.marca["remendo"]) + 5 * np.round(f.n(2, 14, 1))[..., None]
    f.misturar(cor, (.92 if tom else .72) * dentro)
    f.misturar(np.array(f.marca["risco"]), .55 * ((borda >= 1) & (borda < 1.07)))


def chuva(f, a):
    """Escorrido que nasce nos dois cantos do peitoril e some para baixo; e nas quinas, vindo do beiral."""
    escuro = np.zeros_like(f.u)
    for u0, z0 in f.janelas:
        for lado in (-1, 1):
            for _ in range(3):
                x = u0 + lado * (JANELA - f.rng.uniform(.0, .13)); fim = f.rng.uniform(.45, 1.15) * max(1, a["chuva"]); larg = f.rng.uniform(.016, .034)
                desce = z0 - .08 - f.z
                serpente = x + .018 * np.sin(f.z * 7 + x * 9)
                k = (np.abs(f.u - serpente) < larg) * (desce > 0) * (1 - passo(desce, fim * .35, fim))
                escuro = np.maximum(escuro, k * f.rng.uniform(.55, .95) * min(1, a["chuva"]))
        desce = z0 - .08 - f.z                      # véu largo e fraco sob o peitoril, que afina para baixo
        escuro = np.maximum(escuro, a["veu"] * (np.abs(f.u - u0) < JANELA - .35 * desce) * (desce > 0) * (1 - passo(desce + .22 * f.n(7, 3, 2), .05, .48)))
    grao = f.rng.uniform(0, 1, f.u.shape)
    f.misturar(np.array(f.marca["escorre"]), .62 * (escuro > grao * .75) * (.35 + .65 * escuro))


def pe(f, varrido, a):
    """Umidade até 60 cm, com a linha de sal no alto e terra respingada. Na fachada varrida o pé fica claro."""
    alt = a["pe"][0] + a["pe"][1] * f.n(40, 34, 3) if not varrido else .20 + .06 * f.n(40, 30, 2)
    alt = np.broadcast_to(alt[f.h // 2], f.u.shape) + .04 * f.n(3, 5, 1)
    molhado = f.z < alt
    if varrido:
        f.misturar(np.array(f.marca["varrido"]), .70 * (f.z < alt + .16))
        f.misturar(TERRA, .30 * (f.z < alt * .45))
        return
    f.misturar(np.array(f.marca["molhado"]), .52 * molhado)
    f.misturar(MUSGO, .42 * (f.z < alt * .42 + .05 * f.n(4, 6, 2)))
    f.misturar(np.array(f.marca["sal"]), .50 * ((f.z >= alt) & (f.z < alt + .07) & (f.n(4, 9, 2) > -.25)))
    pingo = f.rng.uniform(0, 1, f.u.shape) > .955 + .045 * passo(f.z, .1, .8)
    f.misturar(TERRA, .60 * pingo)


def alvenaria(f, pedras=PEDRA, junta=JUNTA):
    """Pedra irregular que aparece onde o reboco caiu."""
    rgb = np.zeros((f.h, f.w, 3)); rgb[:] = junta
    y = 0
    while y < f.h:
        a = int(f.rng.integers(5, 10)); x = -int(f.rng.integers(0, 9))
        while x < f.w:
            l = int(f.rng.integers(5, 17)); tom = f.rng.integers(0, len(pedras)); s = int(f.rng.integers(0, 2))
            y0, y1, x0, x1 = min(f.h, y + s), min(f.h, y + a - 1), max(0, x), min(f.w, x + l - 1)
            if x1 > x0 and y1 > y0:
                rgb[y0:y1, x0:x1] = pedras[tom] + f.rng.integers(-5, 6, (y1 - y0, x1 - x0, 1))
                rgb[y0, x0:x1] += 14
                rgb[y1 - 1, x0:x1] -= 12
                if x1 - x0 > 5: rgb[y0, x0] = rgb[y1 - 1, x1 - 1] = junta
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
    f.rgb[fora & ~np.roll(fora, 1, 0)] = f.marca["sombra"]
    f.rgb[np.roll(fora, 1, 0) & ~fora] = f.marca["luz"]         # luz na borda de baixo
    f.relevo.append(fora)


def lascas(f, a):
    """Pontos onde só a cal saiu, perto das quinas, da porta e do pé."""
    perto = np.minimum(f.u, f.larg - f.u) - QUINA
    chance = .42 * (1 - passo(perto, .0, .55)) + .26 * (1 - passo(f.z, .25, .9))
    m = (f.n(4, 5, 2) + chance * a["lascas"] > 1.12) & (chance > .04) & (a["lascas"] > 0)
    f.rgb[m] = EMBOCO[1]
    f.rgb[m & ~np.roll(m, 1, 0)] = f.marca["lasca"]


def trincas(f, a):
    """Trinca fina que sai do canto de cima de algumas janelas."""
    for u0, z0 in f.janelas:
        if f.rng.uniform() > a["trincas"]: continue
        lado = f.rng.choice((-1, 1)); x, z = u0 + lado * .50, z0 + 1.12
        for _ in range(int(f.rng.integers(9, 20))):
            j, i = int(x * PX), int(f.h - z * PX)
            if 0 <= i < f.h and 0 <= j < f.w: f.rgb[i, j] = f.rgb[i, j] * .35 + np.array(f.marca["trinca"]) * .65
            x += lado * f.rng.choice((0, 1, 1)) / PX; z += f.rng.choice((0, 1, 1)) / PX


def porta_gasta(f):
    """Nogueira: a terracota some em volta da porta, na altura da mão e da cesta de pão."""
    for u0, z0 in f.portas:
        lado = np.abs(f.u - u0) - PORTA
        k = (1 - passo(lado, .02, .50)) * (lado > -.02) * passo(f.z, .35, .75) * (1 - passo(f.z, 1.25, 1.75))
        g = k + .42 * f.n(5, 5, 2) * (k > .05)
        f.misturar(np.array((240, 184, 138)), .85 * (g > .20))
        f.misturar(np.array((232, 196, 152)), .85 * (g > .66))


def terreo_de_pedra(f):
    """Gomes e Seixas: pedra à vista embaixo, com o reboco do andar de cima terminando em borda gasta."""
    borda = ANDAR - .02 + .05 * f.n(5, 7, 2)
    borda = np.broadcast_to(np.kron(borda[f.h // 2][::2], (1, 1))[:f.w], f.u.shape)
    m = f.z < borda
    pedra = alvenaria(f, CINZA, CAL_JUNTA)
    f.rgb[m] = (pedra + 5 * f.n(30, 40, 2)[..., None])[m]
    f.rgb[m & ~np.roll(m, 1, 0)] = (104, 94, 78)
    return m


def sol(f):
    """Faria: o rosa sobrevive sob o beiral, sob os peitoris e atrás das venezianas; no resto o sol comeu a cor."""
    vivo = np.array(CORES["rosa"][0], float) * .5 + np.array(CORES["rosa"][1], float) * .5
    for u0, z0 in f.janelas:
        desce = z0 - .06 - f.z
        f.misturar(vivo, .55 * (np.abs(f.u - u0) < JANELA + .02) * (desce > 0) * (desce < .12 + .05 * f.n(3, 6, 1)))
        f.misturar(vivo, .60 * (np.abs(f.u - u0) < .87) * (f.z > z0 - .03) * (f.z < z0 + 1.03))


def horta(f):
    """Neves: terra respingada pela chuva no canteiro e, na lateral, a sombra da treliça que ficou anos na parede."""
    pingo = f.rng.uniform(0, 1, f.u.shape) > .90 + .10 * passo(f.z, .35, 1.25)
    f.misturar(TERRA, .62 * pingo)
    respingo = (f.n(3, 4, 2) + 1.15 * (1 - passo(f.z, .30, 1.05)) > .95) & (f.z < 1.1)
    f.misturar(TERRA, .58 * respingo)
    if f.nome != "esquerda": return
    for u0, u1, z0, z1 in ((5.52, 6.62, .50, 2.18),):
        a, b = f.u - u0, f.z - z0
        dentro = (a > 0) & (f.u < u1) & (b > 0) & (f.z < z1)
        ripa = (np.abs((a + b) % .30 - .15) < .024) | (np.abs((a - b) % .30 - .15) < .024)
        moldura = dentro & ((a < .05) | (u1 - f.u < .05) | (z1 - f.z < .05) | (b < .05))
        gasto = f.n(6, 6, 2) > -.62
        f.misturar(np.array((150, 150, 104)), .30 * (dentro & ~ripa & ~moldura & gasto))       # folhas mancharam entre as ripas
        f.misturar(np.array((234, 231, 208)), .74 * ((ripa & dentro | moldura) & gasto))


def rasgo(f):
    """Costa: canaleta tapada de massa, do beiral até a janela, por onde Marina passou o fio."""
    if f.nome not in ("esquerda",): return
    dobra, meia = .035 * f.n(16, 16, 2), .075 + .035 * f.n(5, 5, 2)
    desce = (np.abs(f.u - 4.42 + dobra) < meia) & (f.z > 1.40) & (f.z < 4.05)
    deita = (np.abs(f.z - 1.48 + dobra) < meia) & (f.u > 3.45) & (f.u < 4.48)
    m = desce | deita | (np.hypot(f.u - 4.42, f.z - 4.02) < .15 + .04 * f.n(4, 4, 1))        # sobe até a caixa de passagem, no andar de cima
    f.misturar(np.array((219, 205, 174)) + 7 * np.round(1.2 * f.n(3, 3, 1))[..., None], .92 * m)
    f.misturar(np.array((186, 172, 143)), .60 * (m & ~np.roll(m, 1, 0)))
    f.misturar(np.array((226, 217, 195)), .60 * (dilatar(m, 3) & ~m & (f.n(3, 3, 1) > .0)))


def maresia(f, pedra):
    """Gomes: em cima a cal descasca com o vento do mar; embaixo o sal brota da pedra."""
    d = f.n(16, 22, 3) + .30 * f.n(4, 5, 2)
    d = np.kron(d[::2, ::2], np.ones((2, 2)))[:f.h, :f.w]
    solto = (d > .50) & ~pedra
    f.rgb[solto] = np.array(((186, 160, 122), (198, 173, 134)))[(f.n(4, 9, 2) > 0).astype(int)][solto]
    f.rgb[solto & ~np.roll(solto, 1, 0)] = f.marca["sombra"]
    f.rgb[np.roll(solto, 1, 0) & ~solto & ~pedra] = f.marca["luz"]
    altura = np.exp(-((f.z - .85) / .62) ** 2)
    sal = f.n(14, 26, 3) + .5 * f.n(3, 3, 1) + 1.05 * altura
    f.misturar(np.array((226, 222, 210)), pedra * (.62 * (sal > 1.02) + .22 * ((sal > .70) & (sal <= 1.02))))


def barra(f):
    """Marçal (Artur): a barra azul sobe do embasamento, desbotada e lascada, com um retoque que não acertou o tom."""
    alto = .74 + .008 * f.n(3, 9, 1)
    m = f.z < alto
    desbota = np.clip(np.round(1.1 + 1.0 * f.n(14, 30, 3) + .5 * f.n(3, 12, 2) + .8 * passo(f.z, .1, .7)), 0, 3).astype(int)
    azul = np.array([(112, 146, 168), (130, 161, 180), (150, 177, 191), (172, 193, 202)], float)[desbota]
    f.rgb[m] = azul[m]
    for face, u0, u1 in (("esquerda", 2.55, 4.15), ("fachada", 4.30, 4.92), ("direita", 1.0, 2.1)):
        if f.nome == face:
            borda = .05 * f.n(5, 5, 2)
            f.misturar(np.array((84, 126, 160)) + 5 * np.round(f.n(2, 12, 1))[..., None], .90 * (m & (f.u > u0 + borda) & (f.u < u1 + borda)))
    lasca = m & (f.n(5, 7, 2) + .55 * passo(f.z, .45, .74) + .35 * (1 - passo(f.z, .0, .2)) > .92)
    f.rgb[lasca] = (228, 223, 208)
    f.rgb[lasca & ~np.roll(lasca, 1, 0)] = (98, 128, 148)
    f.misturar(np.array((90, 124, 146)), .7 * (m & ~np.roll(m, 1, 0)))
    f.misturar(TERRA, .42 * (f.z < .10 + .05 * f.n(3, 6, 2)))


def placas(f):
    """Marçal (Raul): a cal sai em placas e mostra a cor antiga; perto da porta, respingo de tinta de casco."""
    d = f.n(26, 30, 3) + .22 * f.n(5, 6, 2)
    d = np.kron(d[::2, ::2], np.ones((2, 2)))[:f.h, :f.w]
    m = d > .40
    antiga = np.array([(146, 157, 128), (159, 170, 140), (172, 182, 152)], float)[np.clip(np.round(1 + f.n(8, 16, 2)), 0, 2).astype(int)]
    f.rgb[m] = antiga[m]
    f.rgb[m & ~np.roll(m, 1, 0)] = (112, 120, 98)
    f.rgb[np.roll(m, 1, 0) & ~m] = f.marca["luz"]
    if f.nome == "fachada":
        for _ in range(34):
            u, z = 3.55 + abs(f.rng.normal(0, .26)), abs(f.rng.normal(.40, .34)); raio = f.rng.choice((.016, .016, .03, .045))
            f.misturar(np.array((44, 88, 104)), .85 * (np.hypot(f.u - u, f.z - z) < raio))


def caixas(f):
    """Pires: marca de caixas de peixe encostadas ao lado da porta. O reboco atrás delas ficou limpo; em volta, encardiu."""
    if f.nome != "fachada": return
    pilha = [(3.66, 4.36, .0, .40), (3.72, 4.30, .42, .80), (4.42, 5.04, .0, .38), (1.72, 2.36, .0, .42)]
    perto = np.zeros(f.u.shape, bool)
    for u0, u1, z0, z1 in pilha: perto |= (f.u > u0 - .10) & (f.u < u1 + .10) & (f.z < z1 + .10)
    f.misturar(np.array(f.marca["molhado"]), .46 * (perto & (f.n(4, 6, 2) > -.55)))
    for u0, u1, z0, z1 in pilha:
        b = .012 * f.n(4, 4, 1)
        dentro = (f.u > u0 + b) & (f.u < u1 + b) & (f.z > z0) & (f.z < z1 + b)
        f.misturar(np.array((230, 212, 176)), .75 * dentro)
        f.misturar(np.array(f.marca["risco"]), .60 * (dentro & (f.n(1.5, 16, 1) > .72)))         # arranhado de arrastar


def beiral(f, pedra):
    """Seixas: chuva escorrida por igual sob o beiral inteiro, sem ponto de vazamento, e terra ciscada no pé da pedra."""
    abaixo = f.topo() - f.z
    coluna = f.rng.uniform(.30, 1.0, f.w)
    coluna = np.convolve(np.pad(coluna, 2, "edge"), (.15, .2, .3, .2, .15), "valid")
    fim = np.broadcast_to(.34 + 1.05 * coluna**2, f.u.shape)
    k = (1 - passo(abaixo, fim * .35, fim)) * (abaixo > 0) * ~pedra
    grao = f.rng.uniform(0, 1, f.u.shape)
    f.misturar(np.array(f.marca["escorre"]), .50 * (k * np.broadcast_to(.45 + .8 * (coluna > .66), k.shape) > grao * .8))
    cisca = np.where(f.z < .62, f.n(5, 7, 2) + 1.7 * (1 - passo(f.z, .04, .46)), 0)
    f.misturar(TERRA, .66 * (cisca > 1.0))
    f.misturar(np.array((150, 116, 80)), .55 * ((cisca > .80) & (cisca <= 1.0)))


def pintar(nome):
    casa = {**PADRAO, **CASAS[nome]}
    rng = np.random.default_rng(zlib.crc32(nome.encode()))
    faces = ler_faces(casa["pasta"], rng, casa["andares"])
    rampa = CORES[casa["cor"]]
    folha = np.zeros((TAMANHO[1], TAMANHO[0], 3)); folha[:] = rampa[2]
    dados, x = {"casa": nome, "px_por_metro": PX, "tamanho": TAMANHO, "faces": {}, "relevo": {}}, MARGEM
    for f in faces.values():
        a, f.marca = {**casa, **casa["faces"].get(f.nome, {})}, MARCAS[casa["cor"]]
        cal(f, rampa, a)
        if casa["sinal"] == "sol": sol(f)
        for r in casa["remendos"]:
            if r[0] == f.nome: remendo(f, *r[1:])
        if casa["sinal"] == "placas": placas(f)
        terreo = terreo_de_pedra(f) if casa["pedra"] else np.zeros(f.u.shape, bool)
        if a["chuva"]: chuva(f, a)
        if casa["sinal"] == "barra": barra(f)
        elif casa["sinal"] == "beiral": beiral(f, terreo)
        else: pe(f, a["varrido"] or casa["sinal"] == "porta_gasta" and bool(f.portas), a)
        if not casa["pedra"]: lascas(f, a)
        trincas(f, a)
        if casa["sinal"] == "porta_gasta": porta_gasta(f)
        elif casa["sinal"] == "horta": horta(f)
        elif casa["sinal"] == "rasgo": rasgo(f)
        elif casa["sinal"] == "maresia": maresia(f, terreo)
        elif casa["sinal"] == "caixas": caixas(f)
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
    print(nome, {f.nome: (len(f.janelas), len(f.portas), "empena" if f.empena else "") for f in faces.values()})


def trechos(m):
    """Máscara em faixas [linha, coluna inicial, coluna final), para montar o relevo sem um quadrado por pixel."""
    saida = []
    for i in np.flatnonzero(m.any(1)):
        b = np.flatnonzero(np.diff(np.concatenate(([0], m[i].astype(int), [0]))))
        saida += [[int(i), int(a), int(c)] for a, c in zip(b[::2], b[1::2])]
    return saida


if __name__ == "__main__":
    for nome in sys.argv[1:] or CASAS: pintar(nome)
