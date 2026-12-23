"""Gera montagem.json da casa das Faria (spec 185). Rodar na raiz do repositório.

Coordenadas da página 4 de plantas-freyja.pdf (ver specs/arquivo/185-casa-faria/spec.md):
X para a direita de quem olha a fachada, Y para dentro (0 = fachada), Z acima, em metros.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, m = CasaMarcal173,
p = Padaria181, s = Salao178, c = peças novas desta entrega (CasaFaria185).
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


# Paredes externas. Janelas no meio dos painéis de 1,8 m (0,9 / 2,7 / 4,5 / 6,3).
# Planta: térreo — fachada 2,7 (fica de fora: cai na parede do quarto) e 4,5, esquerda 2,7 e 4,5, direita 1,8 (fica em 0,9);
# superior — fachada 0,9 e 4,5, esquerda 1,8 (0,9) e 4,95 (4,5), direita 1,8 (2,7).
FRONT = {0: ("parede_porta", "parede_lisa", "parede_janela"), 1: ("parede_janela", "parede_lisa", "parede_janela")}
LEFT = {0: (1, 2), 1: (0, 2)}
RIGHT = {0: (0,), 1: (1,)}
for level, z in enumerate((0, UP)):
    for i, kind in enumerate(FRONT[level]):
        add("Paredes", "b2/" + kind, i * 1.8, 0, z, collision="mesh")
        add("Paredes", "b2/parede_lisa", (i + 1) * 1.8, D, z, 180, "mesh")
        if kind == "parede_janela":
            window(i * 1.8 + .9, 0, 0, z)
    for iy in range(4):
        left, right = iy in LEFT[level], iy in RIGHT[level]
        add("Paredes", "b2/parede_janela" if left else "b2/parede_lisa", 0, (iy + 1) * 1.8, z, -90, "mesh")
        add("Paredes", "b2/parede_janela" if right else "b2/parede_lisa", W, iy * 1.8, z, 90, "mesh")
        if left:
            window(0, iy * 1.8 + .9, -90, z)
        if right:
            window(W, iy * 1.8 + .9, 90, z)
    for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
        add("Pedra", "b2/cunhal", x, y, z, yaw)

for i in range(3):
    add("Pedra", "b2/embasamento", i * 1.8, 0)
    add("Pedra", "b2/embasamento", W - i * 1.8, D, yaw=180)
for i in range(4):
    add("Pedra", "b2/embasamento", 0, (i + 1) * 1.8, yaw=-90)
    add("Pedra", "b2/embasamento", W, i * 1.8, yaw=90)

# Entrada principal em x 0,9, porta aberta para dentro, soleira e um degrau.
add("Entrada", "b2/batente", .9, 0)
add("Entrada", "b2/guarnicao", .9, -.03)
add("Entrada", "b2/soleira", .9, 0)
add("Entrada", "b2/soleira", .9, -.42, -.14, sy=1.2)
add("Entrada", "m/folha_porta_azul", .42, .08, yaw=95, collision="box")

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
# Chaminé sobre o fogão grande, junto à parede esquerda.
add("Telhado", "b2/chamine", .6, 3.85, RIDGE - .25 * SLOPE + .02)

# Escada interna ao fundo: dois lances de 7 espelhos, de x 1,06 a 4,3, subindo para +x.
add("Escada", "m/lance_interno", 1.06, 6.70, 0, -90, sx=.889)
add("Escada", "m/lance_interno", 2.68, 6.70, 1.3, -90, sx=.889)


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


# Térreo: quarto de Teresa (porta em y 1,35), despensa (porta em y 4,5; 0,8 em vez de 0,7 para o estoque caber) e lavabo (porta em x 4,95, pela despensa).
door_wall("Térreo", 2.7, 0, 3.6, 90, 1.35, .8)
wall("Térreo", 2.7, 3.6, 2.7)
door_wall("Térreo", 4.5, 3.6, 1.8, 90, .9, .8)
door_wall("Térreo", 4.5, 5.4, .9, 0, .45, .8)
wall("Térreo", 4.5, 5.4, 1.8, 90)

# Superior: quarto de Clara (porta em x 4,95), sótão (porta em y 4,95), armário (porta em x 0,45) e o vão da escada fechado.
door_wall("Piso superior", 0, 3.6, 5.4, 0, 4.95, .8)
door_wall("Piso superior", 4.5, 3.6, 2.7, 90, 1.35, .8)
door_wall("Piso superior", 0, 6.2, 4.5, 0, .45, .7)  # na linha 6,2–6,3: a espessura fica do lado do sótão
wall("Piso superior", .9, 6.3, .9, 90)

# Térreo — cozinha de encomendas.
add("Cozinha", "s/mesa_coletiva_150", 1.5, 1.9, collision="box", sx=.8, sy=1.43)
add("Cozinha", "b2/louca", 1.2, 1.75, .79)
add("Cozinha", "b2/louca", 1.75, 2.05, .79, 180)
add("Cozinha", "c/panela_caneca", 1.45, 2.2, .79)
add("Cozinha", "b2/fogao", .38, 3.95, yaw=-90, collision="box", sx=1.5)
# Panelas: armário baixo encostado na parede do quarto, panelas em cima e em duas prateleiras.
add("Cozinha", "b2/armario", 2.33, 2.7, yaw=90, collision="box", sx=1.35)
add("Cozinha", "c/panela_caneca", 2.35, 2.35, .97, 90)
add("Cozinha", "c/panela_caneca", 2.35, 3.05, .97, 90)
for z in (1.4, 1.8):
    add("Cozinha", "p/prateleira_leve_090", 2.58, 2.7, z, -90, sx=1.5)
    add("Cozinha", "c/panela_caneca", 2.47, 2.45, z + .02, 90)
    add("Cozinha", "c/potes_conserva", 2.52, 3.0, z + .02, 90)
add("Cozinha", "c/bancada_preparo_145", 3.0, 5.95, yaw=180, collision="box", sx=1.65)
add("Cozinha", "b2/cesto", .42, 5.05, collision="box", sx=1.3, sy=1.3, sz=1.3)

# Quarto de Teresa: cama, poltrona de leitura, estante de livros e o xale na cadeira.
add("Quarto de Teresa", "b2/cama_individual", 4.85, 1.6, collision="box")
add("Quarto de Teresa", "c/poltrona", 3.25, 2.95, yaw=180, collision="box")
add("Quarto de Teresa", "cais/interior_estante_125", 3.4, .3, collision="box", sx=.96)
for z, x in ((.42, 3.15), (.82, 3.6), (1.22, 3.2)):
    add("Quarto de Teresa", "c/grupo_livros", x, .3, z)
add("Quarto de Teresa", "b2/cadeira", 4.05, 3.3, yaw=180, collision="box")
add("Quarto de Teresa", "c/xale", 4.05, 3.47, .88)

# Despensa: estoque seco e potes numa prateleira.
add("Despensa", "c/estoque_despensa", 4.808, 3.88, collision="box", sx=.85, sy=.7)
add("Despensa", "p/prateleira_leve_090", 5.079, 4.6, 1.45, 90, sx=.9)
add("Despensa", "c/potes_conserva", 4.979, 4.6, 1.47, -90)

# Quarto de Clara: cama, guarda-roupa e escrivaninha sob a janela.
add("Quarto de Clara", "b2/cama_individual", .56, 1.42, UP, collision="box")
add("Quarto de Clara", "s/armario_alto_090", 2.75, 3.32, UP, 180, "box", sx=1.55)
add("Quarto de Clara", "b2/mesa", 4.65, .36, UP, collision="box", sx=1.05)
add("Quarto de Clara", "b2/cadeira", 4.65, .85, UP, 180, "box")
add("Quarto de Clara", "b2/papeis", 4.4, .35, UP + .8)
add("Quarto de Clara", "c/grupo_livros", 4.95, .3, UP + .8)

# Sótão de livros: caixas de livros, estante baixa e um canto de leitura.
for x, y, z in ((.52, 4.05, 0), (1.12, 4.05, 0), (.52, 4.5, 0), (1.12, 4.5, 0), (.82, 4.28, .33)):
    add("Sótão de livros", "b2/caixa", x, y, UP + z, collision="box" if z == 0 else "none")
add("Sótão de livros", "c/grupo_livros", .8, 4.28, UP + .66)
add("Sótão de livros", "c/grupo_livros", 1.15, 4.5, UP + .33, 90)
add("Sótão de livros", "cais/interior_estante_125", 2.4, 5.98, UP, 180, "box", sx=1.6, sy=.85, sz=.5)
for x in (1.85, 2.45, 3.0):
    add("Sótão de livros", "c/grupo_livros", x, 6.0, UP + .85, 180)
# Canto de leitura de Teresa no sótão: mesa encostada na parede do quarto de Clara, cadeira e livros.
add("Sótão de livros", "b2/mesa", 2.75, 3.95, UP, collision="box", sx=1.2)
add("Sótão de livros", "b2/cadeira", 2.75, 4.5, UP, 180, "box")
add("Sótão de livros", "c/grupo_livros", 2.45, 3.92, UP + .8)
add("Sótão de livros", "b2/lanterna", 3.2, 3.9, UP + .8)

# Armário: régua de ganchos na parede do fundo.
add("Armário", "m/cabideiro_080", .45, 7.0, UP + 1.5)

recuar_divisorias = run_path("Tools/Paredes239/recuar_divisorias.py")["recuar_divisorias"]
recuar_divisorias(items, W, D)

path = "Freyja/Assets/_Project/Art/Environment/CasaFaria185/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("c/")}), "novos")
