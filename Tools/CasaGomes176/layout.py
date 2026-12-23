"""Gera montagem.json da casa dos Gomes (spec 176). Rodar na raiz do repositório.

Coordenadas da página 11 de plantas-freyja.pdf (ver specs/arquivo/176-casa-gomes/planta.md):
X para a direita de quem olha a fachada, Y para dentro (0 = fachada), Z acima, em metros.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, m = CasaMarcal173,
c = peças novas desta entrega (CasaGomes176).
Giro (yaw) em graus, anti-horário visto de cima: 0 mantém +Y para dentro; -90 leva +Y para +X;
90 leva +Y para -X; 180 leva +Y para -Y.
"""
import json
from runpy import run_path

W, D, SLOPE, WALL = 5.4, 5.4, 0.49, 2.6
EAVE = 2 * WALL
RIDGE = EAVE + D / 2 * SLOPE
UP = WALL  # piso superior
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


for ix in range(3):
    for iy in range(3):
        floor("Térreo", ix * 1.8, iy * 1.8, 0)
        floor("Piso superior", ix * 1.8, iy * 1.8, UP)


def window(cx, cy, yaw, z):
    right, out = {0: ((1, 0), (0, -1)), 180: ((-1, 0), (0, 1)), -90: ((0, -1), (-1, 0)), 90: ((0, 1), (1, 0))}[yaw]
    add("Janelas", "b2/caixilho", cx, cy, z + .9, yaw, "box")
    add("Janelas", "b2/peitoril", cx, cy, z + .9, yaw)
    for name, sign in (("m/veneziana_azul_e", -1), ("m/veneziana_azul_d", 1)):
        add("Janelas", name, cx + right[0] * sign * .454 + out[0] * .074,
            cy + right[1] * sign * .454 + out[1] * .074, z + .9, yaw)


# Paredes externas. Janelas no meio de cada painel de 1,8 m (0,9 / 2,7 / 4,5).
# Planta: térreo — fachada 4,5, esquerda 2,7; superior — fachada 0,9 e 4,5, esquerda 1,35 e 4,05
# (ficam em 0,9 e 4,5), direita 4,05 (fica em 4,5).
FRONT = {0: ("parede_lisa", "parede_porta", "parede_janela"), 1: ("parede_janela", "parede_porta", "parede_janela")}
LEFT = {0: (False, True, False), 1: (True, False, True)}
RIGHT = {0: (False, False, False), 1: (False, False, True)}
for level, z in enumerate((0, UP)):
    for i, kind in enumerate(FRONT[level]):
        add("Paredes", "b2/" + kind, i * 1.8, 0, z, collision="mesh")
        add("Paredes", "b2/parede_lisa", (i + 1) * 1.8, D, z, 180, "mesh")
        add("Paredes", "b2/parede_janela" if LEFT[level][i] else "b2/parede_lisa", 0, (i + 1) * 1.8, z, -90, "mesh")
        add("Paredes", "b2/parede_janela" if RIGHT[level][i] else "b2/parede_lisa", W, i * 1.8, z, 90, "mesh")
        if FRONT[level][i] == "parede_janela":
            window(i * 1.8 + .9, 0, 0, z)
        if LEFT[level][i]:
            window(0, i * 1.8 + .9, -90, z)
        if RIGHT[level][i]:
            window(W, i * 1.8 + .9, 90, z)
    for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
        add("Pedra", "b2/cunhal", x, y, z, yaw)

for i in range(3):
    add("Pedra", "b2/embasamento", i * 1.8, 0)
    add("Pedra", "b2/embasamento", W - i * 1.8, D, yaw=180)
    add("Pedra", "b2/embasamento", 0, (i + 1) * 1.8, yaw=-90)
    add("Pedra", "b2/embasamento", W, i * 1.8, yaw=90)

# Portas: a baixa do depósito e a da sala, ambas abertas para dentro.
for z, group in ((0, "Entrada"), (UP, "Entrada superior")):
    add(group, "b2/batente", 2.7, 0, z)
    add(group, "b2/guarnicao", 2.7, -.03, z)
    add(group, "b2/soleira", 2.7, 0, z)
    add(group, "m/folha_porta_azul", 2.22, .08, z, yaw=95, collision="box")
add("Entrada", "b2/soleira", 2.7, -.42, -.14, sy=1.2)

# Telhado: cumeeira paralela à fachada, sobre y = 2,7.
for i in range(3):
    x0 = i * 1.8
    for row, run in enumerate((0, .9)):
        z = RIDGE - run * SLOPE - row * .035
        add("Telhado", "b2/agua", x0, D / 2 + run, z, 0)
        add("Telhado", "b2/agua", x0 + 1.8, D / 2 - run, z, 180)
    add("Telhado", "b2/cumeeira", x0, D / 2, RIDGE + .02)
add("Telhado", "c/empena_540", -.009, D / 2, EAVE, -90)
add("Telhado", "c/empena_540", W + .009, D / 2, EAVE, 90)
# Chaminé sobre o fogão, junto à parede esquerda.
add("Telhado", "b2/chamine", .6, 2.05, RIDGE - .65 * SLOPE + .02)

# Escada externa à direita: x 5,4–6,3, sobe de y 3,24 até a varanda em y 0.
SX = 5.85
add("Escada", "m/lance_interno", SX, 3.24, 0, 180)
add("Escada", "m/lance_interno", SX, 1.62, 1.3, 180)
add("Escada", "c/guarda_escada_324", 6.27, 3.24, 0, -90, "box")
add("Escada", "c/poste_varanda_260", 6.22, 1.62, 0, sz=1.3 / 2.6, collision="box")
add("Escada", "c/poste_varanda_260", 6.22, .05, 0, collision="box")

# Varanda: x 0–6,3, y -1,2–0, no nível do piso superior.
for i, (x0, width) in enumerate(((0, 1.8), (1.8, 1.8), (3.6, 1.8), (5.4, .9))):
    add("Varanda", "cais/pier_deque_180_180", x0, -1.2, UP, collision="box", sx=width / 1.8, sy=1.2 / 1.8)
    add("Varanda", "m/viga_varanda_180", x0, -1.12, UP - .35, sx=width / 1.8)
for x in (.08, 2.0, 3.55, 6.22):
    add("Varanda", "c/poste_varanda_260", x, -1.12, 0, sz=(UP - .35) / 2.6, collision="box")
for x0, width in ((0, 1.86), (1.86, 1.86), (3.72, 1.86)):
    add("Varanda", "c/guarda_corpo_180", x0, -1.15, UP, collision="box")
add("Varanda", "c/guarda_retorno_110", 5.58, -1.15, UP, collision="box", sx=.72 / 1.1)
add("Varanda", "c/guarda_retorno_110", .05, 0, UP, -90, "box", sx=1.15 / 1.1)
add("Varanda", "c/guarda_retorno_110", 6.27, -1.15, UP, 90, "box", sx=1.15 / 1.1)
add("Varanda", "b2/lanterna", 3.45, 0, UP + 2.0)


def wall(group, x0, y0, length, yaw=0, asset="b2/divisoria"):
    # No térreo a divisória para 0,12 m abaixo do assoalho de cima (sem aparecer no piso superior).
    add(group, asset, x0, y0, 0 if group == "Térreo" else UP, yaw, "mesh", sx=length / 1.8,
        sz=(WALL - .12) / WALL if group == "Térreo" else 1.0)


# Banheiro fechado no térreo (x 3,6–5,4, y 3,6–5,4), porta no meio da parede de y 3,6.
wall("Térreo", 3.6, 3.6, 1.8, asset="b2/divisoria_vao")
wall("Térreo", 3.6, 3.6, 1.8, 90)

# Piso superior: sala-cozinha na frente, quartos ao fundo; portas dos quartos em 1,8 e 3,6.
wall("Piso superior", 0, 2.7, .9)
wall("Piso superior", .9, 2.7, 1.8, asset="b2/divisoria_vao")
wall("Piso superior", 2.7, 2.7, 1.8, asset="b2/divisoria_vao")
wall("Piso superior", 4.5, 2.7, .9)
wall("Piso superior", 2.7, 2.8, 2.6, 90)

# Térreo — depósito de pesca.
add("Mobília térreo", "c/suporte_remos", .3, .85, yaw=90, collision="box")
add("Mobília térreo", "c/suporte_remos", .3, 1.75, yaw=90, collision="box")
add("Mobília térreo", "cais/interior_suporte_de_rede", .26, 4.5, yaw=90, collision="box")
add("Mobília térreo", "cais/galpao_boia_circular", 2.1, 4.75, .1, pitch=90)
add("Mobília térreo", "cais/galpao_boia_circular", 2.6, 4.75, .1, pitch=90)
add("Mobília térreo", "cais/galpao_boia_circular", 2.35, 5.1, .25)
add("Mobília térreo", "b2/cesto", 3.9, .5, collision="box", sx=1.4, sy=1.4, sz=1.4)
add("Mobília térreo", "cais/pier_corda_enrolada_reaproveitada", 3.9, .5, .3, sx=.5, sy=.5)
add("Mobília térreo", "c/suporte_varas_220", 5.2, 1.6, 1.5, -90)
add("Mobília térreo", "m/cabideiro_080", 1.3, .23, 1.55, 180)
add("Mobília térreo", "cais/barril_baixo", 3.15, 4.95, collision="box")

# Superior — sala-cozinha.
add("Mobília superior", "b2/pia", .51, .85, UP, -90, "box")
add("Mobília superior", "b2/fogao", .56, 2.05, UP, -90, "box")
add("Mobília superior", "b2/mesa", 3.75, 1.7, UP, collision="box", sx=.85, sy=1.5)
# Cadeiras nas cabeceiras (x), para não fechar a porta do quarto de André em x 3,6.
add("Mobília superior", "b2/cadeira", 3.05, 1.7, UP, -90, "box")
add("Mobília superior", "b2/cadeira", 4.45, 1.7, UP, 90, "box")
add("Mobília superior", "b2/louca", 3.75, 1.7, UP + .8)
add("Mobília superior", "c/prego_chapeu", 5.2, .35, UP + 1.65, -90)
add("Mobília superior", "b2/papeis", 5.198, 1.45, UP + 1.45, -90, pitch=90, sx=1.6, sy=2.0)

# Quarto de Vítor (esquerda) e de André (direita).
add("Mobília superior", "b2/cama_individual", .66, 3.45, UP, collision="box")
add("Mobília superior", "b2/caixa", 1.95, 4.95, UP, collision="box", sx=1.3, sz=1.4)
add("Mobília superior", "b2/cama_individual", 4.74, 3.45, UP, collision="box")
add("Mobília superior", "b2/caixa", 3.25, 4.95, UP, collision="box", sx=.9)
add("Mobília superior", "c/estojo_facas", 3.2, 4.95, UP + .33)

# Varanda — banco e rede secando sobre a guarda.
add("Varanda", "m/banco_madeira", 1.1, -.8, UP, collision="box", sx=.9)
add("Varanda", "cais/pier_rede_de_pesca_180", 2.4, -1.1, UP + .42, sx=.9)

recuar_divisorias = run_path("Tools/Paredes239/recuar_divisorias.py")["recuar_divisorias"]
recuar_divisorias(items, W, D)

path = "Freyja/Assets/_Project/Art/Environment/CasaGomes176/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("c/")}), "novos")
