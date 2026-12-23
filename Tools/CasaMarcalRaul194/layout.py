"""Gera montagem.json da casa de Raul e Nina Marçal (spec 194). Rodar na raiz do repositório.

Coordenadas da planta design/plantas/casa-marcal-raul (ver specs/arquivo/194-casa-marcal-raul/spec.md):
X para a direita de quem olha a fachada, Y para dentro (0 = fachada), Z acima, em metros.
Base da Casa Seixas/Costa (mesmas paredes do superior, escada e lavabo), com a varanda da Casa Gomes na frente do superior.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, a = ArmazemModular172, m = CasaMarcal173, g = CasaGomes176,
f = CasaFaria185, t = CasaBatista189, x = CasaSeixas193, r = peças novas desta entrega (CasaMarcalRaul194).
As peças exportadas do Blender têm a frente em -Y e as costas na origem: na parede esquerda giram 90, na direita -90,
na fachada 180; encostadas numa parede de trás, 0.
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


# Paredes externas. Janelas da planta: fachada 0,9 e 4,5 no térreo; no superior, 0,9 e a porta da varanda em 4,5;
# esquerda 2,7 e direita 1,8 nos dois pisos.
FRONT = {0: ("parede_janela", "parede_porta", "parede_janela"), 1: ("parede_janela", "parede_lisa", "parede_porta")}
for level, z in enumerate((0, UP)):
    for i, kind in enumerate(FRONT[level]):
        add("Paredes", "b2/" + kind, i * 1.8, 0, z, collision="mesh")
        add("Paredes", "b2/parede_lisa", (i + 1) * 1.8, D, z, 180, "mesh")
        if kind == "parede_janela":
            window(i * 1.8 + .9, 0, 0, z)
    for iy in range(3):
        add("Paredes", "b2/parede_janela" if iy == 1 else "b2/parede_lisa", 0, (iy + 1) * 1.8, z, -90, "mesh")
    window(0, 2.7, -90, z)
    for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
        add("Pedra", "b2/cunhal", x, y, z, yaw)
    # Direita: a janela fica em 1,8, num painel deslocado entre meios-painéis (como no superior da Casa Costa).
    for y0, y1, win in ((0, .9, False), (.9, 2.7, True), (2.7, 3.6, False), (3.6, D, False)):
        add("Paredes", "b2/parede_janela" if win else "b2/parede_lisa", W, y0, z, 90, "mesh", sx=round((y1 - y0) / 1.8, 3))
    window(W, 1.8, 90, z)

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
# Porta da varanda no superior, em x 4,5 (quarto de Nina): folha aberta para dentro. Na planta a dobradiça fica do lado
# do meio, mas a folha aberta deixaria só 0,5 m até os pés da cama de Nina; aqui ela abre contra a parede direita.
add("Porta da varanda", "b2/batente", 4.5, 0, UP)
add("Porta da varanda", "b2/guarnicao", 4.5, -.03, UP)
add("Porta da varanda", "b2/soleira", 4.5, 0, UP)
add("Porta da varanda", "m/folha_porta_azul", 4.98, .08, UP, 85, "box")

# Varanda na frente do superior (a da Casa Gomes): deque de 5,4 × 1,2 m, viga, postes fora do eixo da porta de entrada,
# guarda-corpo na frente e nos lados.
for x0 in (0, 1.8, 3.6):
    add("Varanda", "cais/pier_deque_180_180", x0, -1.2, UP, collision="box", sy=1.2 / 1.8)
    add("Varanda", "m/viga_varanda_180", x0, -1.12, UP - .35)
    add("Varanda", "g/guarda_corpo_180", x0, -1.15, UP, collision="box")
for x in (.08, 1.8, 3.6, 5.32):
    add("Varanda", "g/poste_varanda_260", x, -1.12, 0, sz=(UP - .35) / 2.6, collision="box")
add("Varanda", "g/guarda_retorno_110", .05, 0, UP, -90, "box", sx=1.15 / 1.1)
add("Varanda", "g/guarda_retorno_110", W - .05, -1.15, UP, 90, "box", sx=1.15 / 1.1)
add("Varanda", "b2/lanterna", 2.7, 0, UP + 2.0)
add("Varanda", "b2/cadeira", .82, -.85, UP, 180, "box")
add("Varanda", "b2/cadeira", 1.5, -.85, UP, 180, "box")
add("Varanda", "r/varal", 3.1, -.86, UP, collision="box", sy=.8)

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


# Sala-cozinha num salão. Lavabo fechado, sem interior: parede inteira e a folha encostada.
wall("Térreo", 4.5, 3.6, .9, 0)
wall("Térreo", 4.5, 3.7, 1.7, 90)
add("Lavabo", "m/folha_porta_azul", 4.47, 3.58, yaw=0, sx=.76)

# Estante na parede esquerda; mesa no meio com o motor de popa em reparo e uma cadeira em cada ponta;
# fogão e pia na parede direita (pia sob a janela).
add("Sala-cozinha", "cais/interior_estante_125", IN + .21, 1.24, 0, 90, "box", sx=.95)
for z0, x in ((.4, -.02), (1.2, .02)):
    add("Sala-cozinha", "f/grupo_livros", IN + .21, 1.24 + x, z0, 90)
add("Sala-cozinha", "b2/mesa", 2.3, 2.4, collision="box")
add("Sala-cozinha", "a/motor_de_popa", 2.3, 2.4, .79, 0, sx=.8, sy=.8, sz=.8)
add("Sala-cozinha", "b2/cadeira", 1.5, 2.4, yaw=-90, collision="box")
add("Sala-cozinha", "b2/cadeira", 3.1, 2.4, yaw=90, collision="box")
add("Sala-cozinha", "b2/fogao", W - IN - .32, 2.75, yaw=90, collision="box")
add("Sala-cozinha", "f/panela_caneca", W - IN - .35, 2.75, .9, 90)
add("Sala-cozinha", "b2/pia", W - IN - .32, 1.57, yaw=90, collision="box", sx=.9)
add("Sala-cozinha", "b2/louca", W - IN - .3, 1.3, .86)

# Quarto de Raul (x 0–2,7, y 0–4,4): cama na parede esquerda com a cabeceira para a fachada, baú sob a janela,
# banquinho com o macacão de trabalho junto da parede do quarto de Nina.
add("Quarto de Raul", "b2/cama_individual", IN + .48, 2.15, UP, 180, "box")  # origem nos pés; cabeceira em y 0,37
add("Quarto de Raul", "x/bau", IN, 2.85, UP, 90, "box")
add("Quarto de Raul", "r/banquinho_macacao", 2.38, .42, UP, 180, "box")

# Quarto de Nina (x 2,7–5,4, y 0–3,5): cama na parede direita, mesinha na fachada, caixa com cadeado (missão) encostada
# na parede da circulação; porta para a varanda na fachada.
add("Quarto de Nina", "b2/cama_individual", W - IN - .48, 1.5, UP, 0, "box")  # pés em y 1,5, cabeceira na parede do fundo
add("Quarto de Nina", "t/mesinha_helena", 3.33, IN + .25, UP, 180, "box")
add("Quarto de Nina", "r/caixa_cadeado", 3.19, 3.5, UP, 0, "box")

# Armário: régua de ganchos na parede do fundo.
add("Armário", "m/cabideiro_080", .45, D - IN - .08, UP + 1.5)

# A caixa de colisão do caixilho sobra 0,37 m para fora da fachada; na varanda ela barrava quem passa diante da janela
# do quarto de Raul. A parede já fecha o vão.
for item in items:
    if item["asset"] == "b2/caixilho" and item["y"] == 0 and item["z"] > UP:
        item["collision"] = "none"

recuar_divisorias = run_path("Tools/Paredes239/recuar_divisorias.py")["recuar_divisorias"]
recuar_divisorias(items, W, D)

path = "Freyja/Assets/_Project/Art/Environment/CasaMarcalRaul194/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("r/")}), "novos")
