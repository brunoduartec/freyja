"""Gera montagem.json da casa dos Batista (spec 189). Rodar na raiz do repositório.

Coordenadas da planta design/plantas/casa-batista (ver specs/arquivo/189-casa-batista/spec.md):
X para a direita de quem olha a fachada, Y para dentro (0 = fachada), Z acima, em metros.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, m = CasaMarcal173,
p = Padaria181, s = Salao178, v = Venda177, f = CasaFaria185, n = CasaNeves187, t = peças novas desta entrega (CasaBatista189).
As peças exportadas do Blender (t/, n/, f/potes, m/botas, s/armario_alto) têm a frente em -Y: na parede esquerda giram 90, na direita -90.
Giro (yaw) em graus, anti-horário visto de cima: 0 deixa a frente do móvel para +Y; -90 a vira para +X;
90 para -X; 180 para -Y.
"""
import json
from runpy import run_path

W, D, SLOPE, WALL = 5.4, 7.2, 0.49, 2.6
EAVE = 2 * WALL
RIDGE = EAVE + D / 2 * SLOPE
UP = WALL  # piso superior
DOOR_H = 2.05  # altura dos vãos internos
IN = .2  # face interna das paredes externas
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


# Pisos. No superior, o vão da escada fica em x 0,9–4,3 e y 6,3–7,2 (como na Casa Marçal).
for ix in range(3):
    for iy in range(4):
        floor("Térreo", ix * 1.8, iy * 1.8, 0)
    for iy in range(3):
        floor("Piso superior", ix * 1.8, iy * 1.8, UP)
    floor("Piso superior", ix * 1.8, 5.4, UP, depth=.9)
floor("Piso superior", 0, 6.3, UP, width=.9, depth=.9)
floor("Piso superior", 4.3, 6.3, UP, width=1.1, depth=.9)


def window(cx, cy, yaw, z):
    right, out = {0: ((1, 0), (0, -1)), 180: ((-1, 0), (0, 1)), -90: ((0, -1), (-1, 0)), 90: ((0, 1), (1, 0))}[yaw]
    add("Janelas", "b2/caixilho", cx, cy, z + .9, yaw, "box")
    add("Janelas", "b2/peitoril", cx, cy, z + .9, yaw)
    for name, sign in (("m/veneziana_azul_e", -1), ("m/veneziana_azul_d", 1)):
        add("Janelas", name, cx + right[0] * sign * .454 + out[0] * .074,
            cy + right[1] * sign * .454 + out[1] * .074, z + .9, yaw)


# Paredes externas. Janelas no meio dos painéis de 1,8 m no térreo (fachada 0,9 e 4,5; esquerda 2,7 e 4,5;
# direita 2,7). No superior a planta põe as janelas laterais em 1,8 (esquerda e direita) e 4,95 (esquerda):
# ficam nos painéis deslocados entre meios-painéis, como a do quarto de Mauro na Casa Neves.
FRONT = {0: ("parede_janela", "parede_porta", "parede_janela"), 1: ("parede_janela", "parede_lisa", "parede_janela")}
for level, z in enumerate((0, UP)):
    for i, kind in enumerate(FRONT[level]):
        add("Paredes", "b2/" + kind, i * 1.8, 0, z, collision="mesh")
        add("Paredes", "b2/parede_lisa", (i + 1) * 1.8, D, z, 180, "mesh")
        if kind == "parede_janela":
            window(i * 1.8 + .9, 0, 0, z)
    for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
        add("Pedra", "b2/cunhal", x, y, z, yaw)
for iy in range(4):
    right = iy == 1
    add("Paredes", "b2/parede_janela" if right else "b2/parede_lisa", W, iy * 1.8, 0, 90, "mesh")
    if right:
        window(W, iy * 1.8 + .9, 90, 0)
    left = iy in (1, 2)
    add("Paredes", "b2/parede_janela" if left else "b2/parede_lisa", 0, (iy + 1) * 1.8, 0, -90, "mesh")
    if left:
        window(0, iy * 1.8 + .9, -90, 0)


def side(x, yaw, spans):
    """Parede lateral do superior em trechos (y0, y1, janela?). Na esquerda (yaw -90) a peça começa no y1."""
    for y0, y1, win in spans:
        kind = "b2/parede_janela" if win else "b2/parede_lisa"
        add("Paredes", kind, x, y1 if yaw == -90 else y0, UP, yaw, "mesh", sx=round((y1 - y0) / 1.8, 3))
        if win:
            window(x, (y0 + y1) / 2, yaw, UP)


side(0, -90, ((0, .9, False), (.9, 2.7, True), (2.7, 3.6, False), (3.6, 4.05, False), (4.05, 5.85, True), (5.85, D, False)))
side(W, 90, ((0, .9, False), (.9, 2.7, True), (2.7, 3.6, False), (3.6, 5.4, False), (5.4, D, False)))

for i in range(3):
    add("Pedra", "b2/embasamento", i * 1.8, 0)
    add("Pedra", "b2/embasamento", W - i * 1.8, D, yaw=180)
for i in range(4):
    add("Pedra", "b2/embasamento", 0, (i + 1) * 1.8, yaw=-90)
    add("Pedra", "b2/embasamento", W, i * 1.8, yaw=90)

# Entrada principal em x 2,7: porta aberta para dentro, soleira e um degrau.
add("Entrada", "b2/batente", 2.7, 0)
add("Entrada", "b2/guarnicao", 2.7, -.03)
add("Entrada", "b2/soleira", 2.7, 0)
add("Entrada", "b2/soleira", 2.7, -.42, -.14, sy=1.2)
add("Entrada", "m/folha_porta_azul", 2.22, .08, yaw=95, collision="box")

# Telhado: cumeeira paralela à fachada, sobre y = 3,6 (o da Casa Marçal, mesma base).
for i in range(3):
    x0 = i * 1.8
    for row, run in enumerate((0, 1.8)):
        z = RIDGE - run * SLOPE - row * .035
        add("Telhado", "b2/agua", x0, D / 2 + run, z, 0)
        add("Telhado", "b2/agua", x0 + 1.8, D / 2 - run, z, 180)
    add("Telhado", "b2/cumeeira", x0, D / 2, RIDGE + .02)
add("Telhado", "m/empena_720", -.009, D / 2, EAVE, -90)
add("Telhado", "m/empena_720", W + .009, D / 2, EAVE, 90)
# Chaminé sobre o fogão, junto à parede direita.
add("Telhado", "b2/chamine", 4.85, 4.0, RIDGE - .4 * SLOPE + .02)

# Escada interna ao fundo: dois lances de 7 espelhos, de x 1,06 a 4,3, subindo para +x.
# Lances estreitados para 0,7 m (y 6,3–7,0): com 0,9 m atravessavam a parede do fundo e riscavam a fachada de trás.
add("Escada", "m/lance_interno", 1.06, 6.65, 0, -90, sx=.78)
add("Escada", "m/lance_interno", 2.68, 6.65, 1.3, -90, sx=.78)


def wall(group, x0, y0, length, yaw=0, z0=0.0, height=None):
    """Divisória do kit (0,1 m). yaw 0 corre em +x a partir de (x0, y0) e ocupa y0 a y0 + 0,1;
    yaw 90 corre em +y e ocupa x0 − 0,1 a x0. No térreo ela para 0,12 m abaixo do assoalho de cima."""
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


# Térreo: só o lavabo é fechado (planta: "fechado, sem interior"); a folha fica fechada, encostada na parede.
wall("Térreo", 4.5, 5.4, .9, 0)
wall("Térreo", 4.5, 5.5, 1.7, 90)
add("Lavabo", "m/folha_porta_azul", 4.47, 5.38, yaw=0, sx=.76)

# Superior. Quarto do casal na frente (parede em y 3,6–3,7, porta em x 4,8, saindo da circulação); quarto de Luana
# atrás dele (parede da circulação em x 4,3–4,4, porta em y 4,95); circulação de x 4,4 a 5,2 (0,8 m livres; planta 0,9
# de eixo a eixo); armário em x 0,45, aberto para o quarto de Luana, como na planta.
door_wall("Piso superior", 0, 3.6, W, 0, 4.8, .8)
door_wall("Piso superior", 4.4, 3.7, 2.6, 90, 1.25, .8)
door_wall("Piso superior", 0, 6.2, 4.4, 0, .45, .7)  # na linha 6,2–6,3: fecha o vão da escada do lado do quarto
wall("Piso superior", .9, 6.3, .9, 90)

# Sala de costura: máquina de pedal na parede esquerda, manequim, cesto de tecidos, ferramentas de Ivo na fachada,
# roupas para consertar (missão) na parede direita.
add("Sala de costura", "t/maquina_costura", IN, .92, yaw=90, collision="box")
add("Sala de costura", "t/cesta_costura", IN + .3, 1.12, .8, 20)
add("Sala de costura", "b2/cadeira", .95, .95, yaw=90, collision="box")
add("Sala de costura", "t/manequim", 1.3, .75, yaw=200, collision="box")
add("Sala de costura", "b2/cesto", IN + .3, 2.0, collision="box", sx=1.35, sy=1.35, sz=1.6)
add("Sala de costura", "t/caixa_pequenos_reparos", 3.65, IN + .2, yaw=180, collision="box")
add("Sala de costura", "t/roupas_conserto", W - IN, 1.05, yaw=-90, collision="box")

# Cozinha: pia sob a janela da direita, fogão, mesa de 4 no meio.
add("Cozinha", "b2/pia", W - IN - .32, 2.85, yaw=90, collision="box", sx=.9)
add("Cozinha", "b2/fogao", W - IN - .33, 3.95, yaw=90, collision="box", sx=1.18)
add("Cozinha", "f/panela_caneca", W - IN - .35, 3.9, .9, -90)
add("Cozinha", "b2/mesa", 2.2, 4.05, collision="box", sx=1.14, sy=1.73)
add("Cozinha", "b2/louca", 2.0, 3.95, .79)
add("Cozinha", "b2/louca", 2.45, 4.15, .79, 180)
add("Cozinha", "b2/cadeira", 2.2, 3.35, collision="box")
add("Cozinha", "b2/cadeira", 2.2, 4.75, yaw=180, collision="box")
add("Cozinha", "b2/cadeira", 1.4, 4.05, yaw=-90, collision="box")
add("Cozinha", "b2/cadeira", 3.0, 4.05, yaw=90, collision="box")

# Quarto do casal: cama de casal com a cabeceira na parede da circulação, berço (missão) no canto da frente,
# mesinha de Helena (missão) ao lado da cama, guarda-roupa na parede esquerda (deslocado para não cobrir a janela).
add("Quarto do casal", "b2/cama_casal", 2.7, 3.6 - 1.89, UP, collision="box")  # origem nos pés; cabeceira em +y
add("Quarto do casal", "t/berco", .85, IN + .37, UP, collision="box")
add("Quarto do casal", "t/mesinha_helena", 3.8, 3.6 - .24, UP, collision="box")
add("Quarto do casal", "s/armario_alto_090", IN + .28, 2.85, UP, 90, "box")

# Quarto de Luana: cama ao longo da parede da escada, estante baixa sob a janela esquerda, mesa de estudo.
# Estante encurtada e cama 0,15 m para a direita: entre as duas fica a passagem de 0,6 m até a porta do armário.
add("Quarto de Luana", "b2/cama_individual", 1.15 + 1.78, 6.2 - .48, UP, 90, "box")  # cabeceira em x 1,15
add("Quarto de Luana", "cais/interior_estante_125", IN + .21, 4.3, UP, -90, "box", sx=.9, sz=.5)
for y in (4.0, 4.6):
    add("Quarto de Luana", "f/grupo_livros", IN + .21, y, UP + .85, 90)
add("Quarto de Luana", "b2/mesa", 3.5, 3.7 + .28, UP, collision="box")
add("Quarto de Luana", "b2/papeis", 3.4, 3.98, UP + .8)
add("Quarto de Luana", "b2/cadeira", 2.62, 4.0, UP, -90, "box")  # na ponta da mesa: na frente dela fechava a passagem até a cama

# Armário: régua de ganchos na parede do fundo.
add("Armário", "m/cabideiro_080", .45, 7.0, UP + 1.5)

recuar_divisorias = run_path("Tools/Paredes239/recuar_divisorias.py")["recuar_divisorias"]
recuar_divisorias(items, W, D)

path = "Freyja/Assets/_Project/Art/Environment/CasaBatista189/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("t/")}), "novos")
