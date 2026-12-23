"""Gera montagem.json da casa dos Seixas, Dalva e Osvaldo (spec 193). Rodar na raiz do repositório.

Coordenadas da planta design/plantas/casa-seixas (ver specs/arquivo/193-casa-seixas/spec.md):
X para a direita de quem olha a fachada, Y para dentro (0 = fachada), Z acima, em metros.
Base da Casa Costa (mesmas paredes do superior, escada e lavabo), com a porta lateral da Casa Neves espelhada.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, m = CasaMarcal173, f = CasaFaria185, k = CasaCosta190,
x = peças novas desta entrega (CasaSeixas193).
As peças exportadas do Blender (x/, k/) têm a frente em -Y e as costas na origem: na parede esquerda giram 90, na direita -90,
na fachada 180; encostadas numa parede de trás, 0. f/poltrona tem a origem no centro.
Giro (yaw) em graus, anti-horário visto de cima: 0 deixa a frente do móvel do kit para +Y; -90 a vira para +X;
90 para -X; 180 para -Y.
"""
import json
from runpy import run_path

W, D, SLOPE, WALL = 5.4, 5.4, 0.49, 2.6
EAVE = 2 * WALL
RIDGE = EAVE + D / 2 * SLOPE
UP = WALL  # piso superior
DOOR_H = 2.05  # altura dos vãos internos
IN = .2  # face interna das paredes externas (paredes de 0,2 m)
items = []


def add(group, asset, x, y, z=0.0, yaw=0.0, collision="none", pitch=0.0, sx=1.0, sy=1.0, sz=1.0):
    items.append(dict(group=group, asset=asset, x=round(x, 3), y=round(y, 3), z=round(z, 3), yaw=yaw,
                      pitch=pitch, sx=round(sx, 3), sy=round(sy, 3), sz=round(sz, 3), collision=collision))


def floor(group, x0, y0, z, width=1.8, depth=1.8):
    if z > 0:
        # Recuado das faces externas para as bordas do assoalho não vazarem na parede.
        x1, y1 = min(x0 + width, W - .05), min(y0 + depth, D - .05)
        x0, y0 = max(x0, .05), max(y0, .05)
        width, depth = x1 - x0, y1 - y0
    add(group, "b2/piso", x0, y0, z, collision="box", sx=width / 1.8, sy=depth / 1.8)


# Pisos. No superior, o vão da escada fica em x 0,9–4,3 e y 4,5–5,4.
for ix in range(3):
    for iy in range(3):
        floor("Térreo", ix * 1.8, iy * 1.8, 0)
    for iy in range(2):
        floor("Piso superior", ix * 1.8, iy * 1.8, UP)
    floor("Piso superior", ix * 1.8, 3.6, UP, depth=.9)
floor("Piso superior", 0, 4.5, UP, width=.9, depth=.9)
floor("Piso superior", 4.3, 4.5, UP, width=1.1, depth=.9)


def window(cx, cy, yaw, z):
    right, out = {0: ((1, 0), (0, -1)), 180: ((-1, 0), (0, 1)), -90: ((0, -1), (-1, 0)), 90: ((0, 1), (1, 0))}[yaw]
    add("Janelas", "b2/caixilho", cx, cy, z + .9, yaw, "box")
    add("Janelas", "b2/peitoril", cx, cy, z + .9, yaw)
    for name, sign in (("m/veneziana_azul_e", -1), ("m/veneziana_azul_d", 1)):
        add("Janelas", name, cx + right[0] * sign * .454 + out[0] * .074,
            cy + right[1] * sign * .454 + out[1] * .074, z + .9, yaw)


# Paredes externas. Janelas da planta: fachada 0,9 e 4,5 e esquerda 2,7 nos dois pisos; direita 0,9 no térreo e 1,8 no
# superior. Porta para o quintal na parede direita do térreo, em y 2,7.
FRONT = ("parede_janela", "parede_porta", "parede_janela")
for z in (0, UP):
    for i, kind in enumerate(FRONT):
        kind = "parede_lisa" if (kind == "parede_porta" and z > 0) else kind
        add("Paredes", "b2/" + kind, i * 1.8, 0, z, collision="mesh")
        add("Paredes", "b2/parede_lisa", (i + 1) * 1.8, D, z, 180, "mesh")
        if kind == "parede_janela":
            window(i * 1.8 + .9, 0, 0, z)
    for iy in range(3):
        add("Paredes", "b2/parede_janela" if iy == 1 else "b2/parede_lisa", 0, (iy + 1) * 1.8, z, -90, "mesh")
    window(0, 2.7, -90, z)
    for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
        add("Pedra", "b2/cunhal", x, y, z, yaw)
for iy, kind in enumerate(("parede_janela", "parede_porta", "parede_lisa")):
    add("Paredes", "b2/" + kind, W, iy * 1.8, 0, 90, "mesh")
window(W, .9, 90, 0)
# Superior: a janela da direita fica em 1,8, num painel deslocado entre meios-painéis (como na Casa Costa).
for y0, y1, win in ((0, .9, False), (.9, 2.7, True), (2.7, 3.6, False), (3.6, D, False)):
    add("Paredes", "b2/parede_janela" if win else "b2/parede_lisa", W, y0, UP, 90, "mesh", sx=round((y1 - y0) / 1.8, 3))
window(W, 1.8, 90, UP)

for i in range(3):
    add("Pedra", "b2/embasamento", i * 1.8, 0)
    add("Pedra", "b2/embasamento", W - i * 1.8, D, yaw=180)
    add("Pedra", "b2/embasamento", 0, (i + 1) * 1.8, yaw=-90)
    add("Pedra", "b2/embasamento", W, i * 1.8, yaw=90)

# Entrada principal em x 2,7, porta aberta para dentro, soleira e um degrau.
add("Entrada", "b2/batente", 2.7, 0)
add("Entrada", "b2/guarnicao", 2.7, -.03)
add("Entrada", "b2/soleira", 2.7, 0)
add("Entrada", "b2/soleira", 2.7, -.42, -.14, sy=1.2)
add("Entrada", "m/folha_porta_azul", 2.22, .08, yaw=95, collision="box")
# Porta do quintal na parede direita, em y 2,7 (a da horta da Casa Neves, espelhada): folha aberta para dentro, com a
# dobradiça do lado da fachada.
add("Porta do quintal", "b2/batente", W, 2.7, yaw=90)
add("Porta do quintal", "b2/guarnicao", W + .03, 2.7, yaw=90)
add("Porta do quintal", "b2/soleira", W, 2.7, yaw=90)
add("Porta do quintal", "b2/soleira", W + .42, 2.7, -.14, 90, sy=1.2)
add("Porta do quintal", "m/folha_porta_azul", W - .98, 2.22, yaw=-5, collision="box")

# Telhado: cumeeira paralela à fachada, sobre y = 2,7 (o da Casa Gomes, mesma base).
for i in range(3):
    x0 = i * 1.8
    for row, run in enumerate((0, .9)):
        z = RIDGE - run * SLOPE - row * .035
        add("Telhado", "b2/agua", x0, D / 2 + run, z, 0)
        add("Telhado", "b2/agua", x0 + 1.8, D / 2 - run, z, 180)
    add("Telhado", "b2/cumeeira", x0, D / 2, RIDGE + .02)
add("Telhado", "g/empena_540", -.009, D / 2, EAVE, -90)
add("Telhado", "g/empena_540", W + .009, D / 2, EAVE, 90)
# Chaminé sobre o fogão, na água de trás.
add("Telhado", "b2/chamine", 3.95, 4.1, RIDGE - 1.4 * SLOPE + .02)

# Escada interna ao fundo: dois lances de 7 espelhos, de x 1,06 a 4,3, subindo para +x.
# Lances estreitados para 0,7 m (y 4,5–5,2): com 0,9 m atravessavam a parede do fundo (como na Casa Neves).
add("Escada", "m/lance_interno", 1.06, 4.85, 0, -90, sx=.78)
add("Escada", "m/lance_interno", 2.68, 4.85, 1.3, -90, sx=.78)


def wall(group, x0, y0, length, yaw=0, z0=0.0, height=None):
    """Divisória do kit. yaw 0 corre em +x a partir de (x0, y0); yaw 90 corre em +y.
    No térreo ela para 0,12 m abaixo do assoalho de cima."""
    if length < .02:
        return
    base = 0 if group == "Térreo" else UP
    top = WALL - .12 if group == "Térreo" else WALL
    h = (top - z0) if height is None else height
    add(group, "b2/divisoria", x0, y0, base + z0, yaw, "mesh", sx=length / 1.8, sz=h / WALL)


def door_wall(group, x0, y0, length, yaw, center, width):
    """Parede com vão de porta aberto (sem folha): dois trechos e a verga por cima do vão."""
    a, b = center - width / 2, center + width / 2
    dx, dy = (1, 0) if yaw == 0 else (0, 1)
    wall(group, x0, y0, a, yaw)
    wall(group, x0 + dx * b, y0 + dy * b, length - b, yaw)
    top = WALL - .12 if group == "Térreo" else WALL
    wall(group, x0 + dx * a, y0 + dy * a, width, yaw, DOOR_H, top - DOOR_H)




# Superior (igual à Casa Moura): quarto do casal (porta em y 4,05 na parede x 2,7), depósito (porta em x 4,05), armário (porta em x 0,45).
# A circulação (y 3,6–4,4) precisa de 0,8 m livres: a parede do depósito fica em y 3,5–3,6 (do lado do depósito) e a do
# vão da escada em y 4,4–4,5, sem roçar quem sobe. Diante da circulação, o vão tem só um guarda-corpo de 1 m.
door_wall("Piso superior", 2.7, 0, 4.4, 90, 4.0, .8)
door_wall("Piso superior", 2.7, 3.5, 2.7, 0, 1.35, .8)
door_wall("Piso superior", 0, 4.4, 2.7, 0, .45, .7)
wall("Piso superior", 2.7, 4.4, 1.6, height=1.0)
wall("Piso superior", .9, 4.5, .9, 90)


# Sala (frente) e cozinha (fundo) num salão. Lavabo fechado, sem interior: parede inteira e a folha encostada.
wall("Térreo", 4.5, 3.6, .9, 0)
wall("Térreo", 4.5, 3.7, 1.7, 90)
add("Lavabo", "m/folha_porta_azul", 4.47, 3.58, yaw=0, sx=.76)

# Sala (x 0–2,7): duas poltronas junto da fachada, mapa das calhas (missão) na parede esquerda, peças de calha junto da escada.
for x in (.55, 1.4):
    add("Sala", "f/poltrona", x, IN + .38, yaw=180, collision="box")
add("Sala", "x/mapa_calhas", IN, 1.6, .95, 90)
add("Sala", "b2/caixa", 1.45, 3.95, collision="box", sx=1.4)
add("Sala", "k/caixa_pecas_calha", 1.45, 3.95, .33, 10)

# Cozinha (x 2,7–4,5): mesa de 2 no meio, fogão de costas para a escada, pia sob a janela da direita, cestos de ovos junto
# do lavabo, ao lado da porta do quintal.
# Mesa recuada para y 2,4 e encurtada: a folha da porta de entrada abre até y 1,04 e precisa de 0,7 m livres até a cadeira.
add("Cozinha", "b2/mesa", 2.85, 2.4, collision="box", sx=.86, sy=1.2)
add("Cozinha", "b2/cadeira", 2.85, 1.95, collision="box")
add("Cozinha", "b2/cadeira", 2.85, 2.85, yaw=180, collision="box")
add("Cozinha", "b2/louca", 2.85, 2.4, .79)
add("Cozinha", "b2/pia", W - IN - .32, .8, yaw=90, collision="box", sx=.9)
add("Cozinha", "b2/fogao", 3.95, 4.12, yaw=180, collision="box", sx=1.3)
add("Cozinha", "f/panela_caneca", 3.85, 4.1, .9, 180)
add("Cozinha", "x/cesto_ovos", W - IN - .26, 3.34, collision="box")

# Quarto de Dalva (x 0–2,7, y 0–4,4): cama na parede esquerda, com a cabeceira para a fachada; baú na fachada.
add("Quarto de Dalva", "b2/cama_individual", IN + .48, IN + 1.78, UP, 180, "box")  # origem nos pés; cabeceira em y 0,2
add("Quarto de Dalva", "x/bau", 2.05, IN, UP, 180, "box")

# Quarto de Osvaldo (x 2,7–5,4, y 0–3,5): cama na parede direita, sob a janela; prateleira baixa na fachada;
# mesinha com o caderninho de barulhos (missão) junto da porta.
add("Quarto de Osvaldo", "b2/cama_individual", W - IN - .48, 1.5, UP, 0, "box")  # pés em y 1,5, cabeceira na parede do fundo do quarto
add("Quarto de Osvaldo", "cais/interior_estante_125", 3.4, IN + .21, UP, 0, "box", sx=1.0, sz=.5)
for x in (3.05, 3.7):
    add("Quarto de Osvaldo", "f/grupo_livros", x, IN + .21, UP + .85, 180)
add("Quarto de Osvaldo", "x/mesinha_caderninho", 3.15, 3.5, UP, collision="box")

# Armário: régua de ganchos na parede do fundo.
add("Armário", "m/cabideiro_080", .45, D - IN - .08, UP + 1.5)

recuar_divisorias = run_path("Tools/Paredes239/recuar_divisorias.py")["recuar_divisorias"]
recuar_divisorias(items, W, D)

path = "Freyja/Assets/_Project/Art/Environment/CasaSeixas193/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("x/")}), "novos")
