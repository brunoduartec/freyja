"""Gera montagem.json da padaria dos Nogueira (spec 181). Rodar na raiz do repositório.

Coordenadas da página 13 de plantas-freyja.pdf: X para a direita de quem olha a fachada,
Y para dentro (0 = fachada), Z acima, em metros. As paredes ocupam 0,2 m para dentro do contorno.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, m = CasaMarcal173,
g = CasaGomes176, v = Venda177, s = Salao178, c = peças novas desta entrega (Padaria181).
Giro (yaw) como nas specs 176 e 177: 0 frente para -Y; 180 para +Y; -90 para -X; 90 para +X.
"""
import json

W, D, SLOPE, WALL = 5.4, 5.4, 0.49, 2.6
RIDGE = WALL + D / 2 * SLOPE
items = []


def add(group, asset, x, y, z=0.0, yaw=0.0, collision="none", pitch=0.0, sx=1.0, sy=1.0, sz=1.0):
    items.append(dict(group=group, asset=asset, x=round(x, 3), y=round(y, 3), z=round(z, 3), yaw=yaw,
                      pitch=pitch, sx=round(sx, 3), sy=round(sy, 3), sz=round(sz, 3), collision=collision))


for ix in range(3):
    for iy in range(3):
        add("Piso", "b2/piso", ix * 1.8, iy * 1.8, collision="box")


def window(cx, cy, yaw):
    right, out = {0: ((1, 0), (0, -1)), -90: ((0, -1), (-1, 0))}[yaw]
    add("Janelas", "b2/caixilho", cx, cy, .9, yaw, "box")
    add("Janelas", "b2/peitoril", cx, cy, .9, yaw)
    for name, sign in (("m/veneziana_azul_e", -1), ("m/veneziana_azul_d", 1)):
        add("Janelas", name, cx + right[0] * sign * .454 + out[0] * .074,
            cy + right[1] * sign * .454 + out[1] * .074, .9, yaw)


# Paredes: fachada com janelas em 0,9 e 4,5 e porta em 2,7; janela na lateral esquerda em y 2,7.
for i, kind in enumerate(("parede_janela", "parede_porta", "parede_janela")):
    add("Paredes", "b2/" + kind, i * 1.8, 0, collision="mesh")
    add("Paredes", "b2/parede_lisa", (i + 1) * 1.8, D, 0, 180, "mesh")
    add("Pedra", "b2/embasamento", i * 1.8, 0)
    add("Pedra", "b2/embasamento", W - i * 1.8, D, yaw=180)
    if kind == "parede_janela":
        window(i * 1.8 + .9, 0, 0)
    add("Paredes", "b2/parede_janela" if i == 1 else "b2/parede_lisa", 0, (i + 1) * 1.8, 0, -90, "mesh")
    add("Paredes", "b2/parede_lisa", W, i * 1.8, 0, 90, "mesh")
    add("Pedra", "b2/embasamento", 0, (i + 1) * 1.8, yaw=-90)
    add("Pedra", "b2/embasamento", W, i * 1.8, yaw=90)
window(0, 2.7, -90)
for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
    add("Pedra", "b2/cunhal", x, y, 0, yaw)

# Porta aberta para dentro, soleira e degrau (o piso fica 0,15 m acima do lote).
add("Entrada", "b2/batente", 2.7, 0)
add("Entrada", "b2/guarnicao", 2.7, -.03)
add("Entrada", "b2/soleira", 2.7, 0)
add("Entrada", "b2/soleira", 2.7, -.42, -.14, sy=1.2)
add("Entrada", "m/folha_porta_azul", 2.22, .08, yaw=95, collision="box")

# Telhado de duas águas, cumeeira paralela à fachada sobre y 2,7; chaminé do forno atrás.
for i in range(3):
    x0 = i * 1.8
    for row, run in enumerate((0, .9)):
        z = RIDGE - run * SLOPE - row * .035
        add("Telhado", "b2/agua", x0, D / 2 + run, z, 0)
        add("Telhado", "b2/agua", x0 + 1.8, D / 2 - run, z, 180)
    add("Telhado", "b2/cumeeira", x0, D / 2, RIDGE + .02)
add("Telhado", "g/empena_540", -.009, D / 2, WALL, -90)
add("Telhado", "g/empena_540", W + .009, D / 2, WALL, 90)

# Padaria (planta: canto e tamanho; peças da biblioteca têm origem no centro da base).
for x in (.55, 1.05, 1.55):
    add("Padaria", "b2/cesto", x, .5, collision="box")
add("Padaria", "s/quadro_aula", 3.85, .2, 1.2, 180, sx=.9 / 1.2, sz=.8)
add("Padaria", "v/sacos_graos", .5, 1.5, yaw=90, collision="box")
# Masseira 0,2 m mais curta e mais à direita que na planta, para sobrar 0,8 m de passagem até a lenha.
add("Padaria", "c/masseira_220", 1.5, 2.4, collision="box", sx=2.0 / 2.2)
add("Padaria", "c/tabuleiros_pao", 2.6, 2.85, .93)
add("Padaria", "c/grade_resfriamento", 1.9, 2.75, .93)
add("Padaria", "c/estante_paes_180", .2, 3.2, collision="box", sy=2.0 / 1.8)
add("Padaria", "c/prateleira_leve_090", .2, 1.5, 1.6, 90)
# A lenha tem origem numa ponta e comprimento ao longo de +Y: giro -90 a deita ao longo da parede do fundo.
add("Padaria", "m/lenha_empilhada_140", 1.0, 5.2, yaw=-90, collision="box", sy=1.6 / 1.23)
add("Padaria", "c/forno_pao_130", 4.3, 4.3, collision="box", sx=1.8 / 1.34, sy=1.5)
add("Padaria", "c/pa_pao", 3.25, 4.1)
add("Padaria", "c/estante_paes_180", 4.65, .9, collision="box")
add("Padaria", "b2/lanterna", 2.7, 0, 2.2)

path = "Freyja/Assets/_Project/Art/Environment/Padaria181/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("c/")}), "novos")
