"""Gera montagem.json da Casa Marçal (spec 173). Rodar na raiz do repositório.

Coordenadas da página 1 de plantas-freyja.pdf: X para a direita de quem olha a
fachada, Y para dentro (0 = frente), Z acima, em metros.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171,
a = ArmazemModular172, c = peças novas desta entrega.
"""
import json
from runpy import run_path

W, D, SLOPE, WALL = 5.4, 7.2, 0.49, 2.6
EAVE = 2 * WALL
RIDGE = EAVE + D / 2 * SLOPE
items = []


def add(group, asset, x, y, z=0.0, yaw=0.0, collision="none", pitch=0.0, sx=1.0, sy=1.0, sz=1.0):
    items.append(dict(group=group, asset=asset, x=round(x, 3), y=round(y, 3), z=round(z, 3), yaw=yaw,
                      pitch=pitch, sx=round(sx, 3), sy=round(sy, 3), sz=sz, collision=collision))


def floor(group, x0, y0, z, width=1.8, depth=1.8):
    if z > 0:
        # Recuado das faces externas para as bordas do assoalho não vazarem na parede.
        x1, y1 = min(x0 + width, W - .05), min(y0 + depth, D - .05)
        x0, y0 = max(x0, .05), max(y0, .05)
        width, depth = x1 - x0, y1 - y0
    add(group, "b2/piso", x0, y0, z, collision="box", sx=width / 1.8, sy=depth / 1.8)


# Pisos. No superior, o vão da escada fica em x 0,9–4,3 e y 6,1–7,0.
for ix in range(3):
    for iy in range(4):
        floor("Térreo", ix * 1.8, iy * 1.8, 0)
    for iy in range(3):
        floor("Piso superior", ix * 1.8, iy * 1.8, WALL)
    floor("Piso superior", ix * 1.8, 5.4, WALL, depth=.7)
floor("Piso superior", 0, 6.1, WALL, width=.9, depth=1.1)
floor("Piso superior", 4.3, 6.1, WALL, width=1.1, depth=1.1)
floor("Piso superior", .9, 7.0, WALL, width=3.4, depth=.2)


def window(cx, cy, yaw, z):
    right, out = {0: ((1, 0), (0, -1)), 180: ((-1, 0), (0, 1)), -90: ((0, -1), (-1, 0)), 90: ((0, 1), (1, 0))}[yaw]
    add("Janelas", "b2/caixilho", cx, cy, z + .9, yaw, "box")
    add("Janelas", "b2/peitoril", cx, cy, z + .9, yaw)
    for name, sign in (("c/veneziana_azul_e", -1), ("c/veneziana_azul_d", 1)):
        add("Janelas", name, cx + right[0] * sign * .454 + out[0] * .074,
            cy + right[1] * sign * .454 + out[1] * .074, z + .9, yaw)


# Paredes externas dos dois pavimentos.
for level, z in enumerate((0, WALL)):
    front = ("parede_janela", "parede_porta" if level == 0 else "parede_lisa", "parede_janela")
    for ix, kind in enumerate(front):
        add("Paredes", "b2/" + kind, ix * 1.8, 0, z, collision="mesh")
        add("Paredes", "b2/parede_lisa", (ix + 1) * 1.8, D, z, 180, "mesh")
    for iy in range(4):
        left = iy in (1, 2)
        right = iy == 1
        add("Paredes", "b2/parede_janela" if left else "b2/parede_lisa", 0, (iy + 1) * 1.8, z, -90, "mesh")
        add("Paredes", "b2/parede_janela" if right else "b2/parede_lisa", W, iy * 1.8, z, 90, "mesh")
    for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
        add("Pedra", "b2/cunhal", x, y, z, yaw)
    window(.9, 0, 0, z)
    window(4.5, 0, 0, z)
    window(0, 2.7, -90, z)
    window(0, 4.5, -90, z)
    window(W, 2.7, 90, z)

# Embasamento mais alto: o piso fica 0,42 m acima do terreno da frente.
for i in range(3):
    add("Pedra", "b2/embasamento", i * 1.8, 0, sz=1.25)
    add("Pedra", "b2/embasamento", W - i * 1.8, D, yaw=180, sz=1.25)
for i in range(4):
    add("Pedra", "b2/embasamento", 0, (i + 1) * 1.8, yaw=-90, sz=1.25)
    add("Pedra", "b2/embasamento", W, i * 1.8, yaw=90, sz=1.25)

# Porta aberta para dentro, soleira e dois degraus de pedra.
add("Entrada", "b2/batente", 2.7, 0)
add("Entrada", "b2/guarnicao", 2.7, -.03)
add("Entrada", "b2/soleira", 2.7, 0)
add("Entrada", "b2/soleira", 2.7, -.42, -.14, sy=1.2)
add("Entrada", "b2/soleira", 2.7, -.82, -.28, sy=1.2)
add("Entrada", "c/folha_porta_azul", 2.22, .08, yaw=95, collision="box")

# Telhado: cumeeira paralela à fachada.
for i in range(3):
    x0 = i * 1.8
    for row, run in enumerate((0, 1.8)):
        z = RIDGE - run * SLOPE - row * .035
        add("Telhado", "b2/agua", x0, D / 2 + run, z, 0)
        add("Telhado", "b2/agua", x0 + 1.8, D / 2 - run, z, 180)
    add("Telhado", "b2/cumeeira", x0, D / 2, RIDGE + .02)
add("Telhado", "c/empena_720", -.009, D / 2, EAVE, -90)
add("Telhado", "c/empena_720", W + .009, D / 2, EAVE, 90)
add("Telhado", "b2/chamine", 4.55, 3.35, RIDGE - .25 * SLOPE + .02)

# Abrigo de lenha à esquerda, nas posições da biblioteca (casa 08).
add("Abrigo", "c/telhado_uma_agua_180", 0, .34, 1.85, 90)
add("Abrigo", "c/viga_varanda_180", -1.05, .34, 1.13, 90)
for y, yaw in ((.41, 90), (2.06, -90)):
    add("Abrigo", "c/poste_curto_150", -1.05, y, -.37, collision="box")
    add("Abrigo", "c/mao_francesa_055", -1.05, y, 1.13, yaw)
add("Abrigo", "c/lenha_empilhada_140", -.74, .62, -.36, collision="box")
add("Abrigo", "cais/barril_baixo", 4.95, -.42, -.4, collision="box")

# Escada ao fundo: dois lances de 7 espelhos, de x 1,06 a 4,3.
add("Escada", "c/lance_interno", 1.06, 6.55, 0, -90)
add("Escada", "c/lance_interno", 2.68, 6.55, 1.3, -90)


def wall(group, x0, y0, length, yaw=0):
    add(group, "b2/divisoria", x0, y0, 0 if group == "Térreo" else WALL, yaw, "mesh", sx=length / 1.8)


# Lavabo fechado.
wall("Térreo", 4.5, 5.3, 1.9, 90)
wall("Térreo", 4.5, 5.3, .9)
add("Térreo", "b2/porta", 4.52, 5.29, collision="box", sx=.7)

# Divisões do piso superior.
wall("Piso superior", 0, 3.6, 1.8)
wall("Piso superior", 1.8, 3.6, 1.8)
wall("Piso superior", 3.6, 3.6, .75)
wall("Piso superior", 4.35, 3.7, .75, 90)
wall("Piso superior", 4.35, 5.4, .7, 90)
wall("Piso superior", .9, 6.1, 1.8)
wall("Piso superior", 2.7, 6.1, 1.65)
wall("Piso superior", 0, 6.1, .9)
wall("Piso superior", 1.0, 6.2, .8, 90)

# Sala-cozinha.
add("Mobília térreo", "b2/mesa", 2.4, 3.52, collision="box", sx=1.15)
add("Mobília térreo", "b2/mesa", 2.4, 4.02, collision="box", sx=1.15)
add("Mobília térreo", "c/banco_madeira", 2.4, 2.95, collision="box", sx=.9)
add("Mobília térreo", "c/banco_madeira", 2.4, 4.6, collision="box", sx=.9)
add("Mobília térreo", "b2/louca", 2.4, 3.75, .8)
add("Mobília térreo", "b2/armario", 4.94, 4.95, 0, 90, "box", sx=.7)
add("Mobília térreo", "b2/louca", 4.92, 4.95, .98, 90)
add("Mobília térreo", "b2/fogao", 4.85, 4.15, yaw=90, collision="box")
add("Mobília térreo", "b2/pia", 4.89, 2.9, yaw=90, collision="box")
add("Mobília térreo", "b2/cesto", .55, 1.45, collision="box", sx=1.6, sy=1.6, sz=1.6)
add("Mobília térreo", "cais/pier_corda_enrolada_reaproveitada", .55, 1.45, .36, sx=.6, sy=.6)
add("Mobília térreo", "b2/cadeira", .55, .65, yaw=90, collision="box")
add("Mobília térreo", "c/cabideiro_080", 1.75, .23, 1.5, 180)
add("Mobília térreo", "c/botas", 3.5, .4, yaw=180)
add("Mobília térreo", "b2/papeis", .202, 4.95, 1.45, 90, pitch=90, sx=1.2, sy=1.6)
add("Mobília térreo", "c/relogio", .2, 3.6, 1.7, 90)

# Quarto do casal (frente).
add("Mobília superior", "b2/cama_casal", 2.7, 1.65, WALL, collision="box")
add("Mobília superior", "b2/caixa", 3.85, 3.3, WALL, collision="box", sx=.8, sz=1.5)
add("Mobília superior", "cais/interior_caderno_de_chegadas", 3.85, 3.3, WALL + .5, sx=.6, sy=.6)
add("Mobília superior", "b2/armario", .47, 2.0, WALL, -90, "box")
add("Mobília superior", "b2/caixa", 2.7, 1.25, WALL, collision="box", sx=1.4)
add("Mobília superior", "b2/cadeira", 4.5, .65, WALL, collision="box")

# Quarto de Caio (fundos).
add("Mobília superior", "b2/cama_individual", .68, 3.78, WALL, collision="box")
add("Mobília superior", "b2/caixa", 3.75, 4.0, WALL, collision="box", sx=1.2, sz=1.3)
add("Mobília superior", "cais/pier_corda_enrolada_reaproveitada", 4.22, 5.75, WALL + 1.3, -90, pitch=90)
add("Mobília superior", "b2/papeis", 2.3, 6.098, WALL + 1.4, pitch=90, sx=2.2)

recuar_divisorias = run_path("Tools/Paredes239/recuar_divisorias.py")["recuar_divisorias"]
recuar_divisorias(items, W, D)

path = "Freyja/Assets/_Project/Art/Environment/CasaMarcal173/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("c/")}), "novos")
