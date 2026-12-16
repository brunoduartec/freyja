"""Gera montagem.json do salão comunitário e escola (spec 178). Rodar na raiz do repositório.

Coordenadas da página 15 de plantas-freyja.pdf (ver specs/arquivo/178-salao-comunitario/planta.md):
X para a direita de quem olha a fachada, Y para dentro (0 = fachada), Z acima, em metros.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, m = CasaMarcal173,
g = CasaGomes176, v = Venda177, c = peças novas desta entrega (Salao178).
Giro (yaw): 0 deixa a frente da peça para -Y (fachada); 180 para +Y; -90 para -X; 90 para +X.
Paredes externas: 0,2 de espessura para dentro; divisórias: 0,1 (ao longo de Y ficam em x-0,1..x).
"""
import json

W, D, SLOPE, WALL = 10.8, 7.2, 0.49, 2.6
RIDGE = WALL + D / 2 * SLOPE
items = []


def add(group, asset, x, y, z=0.0, yaw=0.0, collision="none", pitch=0.0, sx=1.0, sy=1.0, sz=1.0):
    items.append(dict(group=group, asset=asset, x=round(x, 3), y=round(y, 3), z=round(z, 3), yaw=yaw,
                      pitch=pitch, sx=round(sx, 3), sy=round(sy, 3), sz=round(sz, 3), collision=collision))


for ix in range(6):
    for iy in range(4):
        add("Piso", "b2/piso", ix * 1.8, iy * 1.8, collision="box")


def window(cx, cy, yaw):
    right, out = {0: ((1, 0), (0, -1)), 180: ((-1, 0), (0, 1)), -90: ((0, -1), (-1, 0)), 90: ((0, 1), (1, 0))}[yaw]
    add("Janelas", "b2/caixilho", cx, cy, .9, yaw, "box")
    add("Janelas", "b2/peitoril", cx, cy, .9, yaw)
    for name, sign in (("m/veneziana_azul_e", -1), ("m/veneziana_azul_d", 1)):
        add("Janelas", name, cx + right[0] * sign * .454 + out[0] * .074,
            cy + right[1] * sign * .454 + out[1] * .074, .9, yaw)


# Fachada: janelas em 0,9, 2,7, 8,1 e 9,9; entrada dupla de 1,6 m centrada em 5,4 (x 4,6–6,2).
for x0 in (0, 1.8, 7.2, 9.0):
    add("Paredes", "b2/parede_janela", x0, 0, collision="mesh")
    add("Pedra", "b2/embasamento", x0, 0)
    window(x0 + .9, 0, 0)
for x0 in (3.6, 6.2):
    add("Paredes", "b2/parede_lisa", x0, 0, collision="mesh", sx=1 / 1.8)
    add("Pedra", "b2/embasamento", x0, 0, sx=1 / 1.8)
add("Paredes", "b2/parede_lisa", 4.6, 0, 2.2, collision="mesh", sx=1.6 / 1.8, sz=.4 / WALL)
# Fundos e laterais: janelas na esquerda em y 2,7 e 4,5; na direita em y 2,7 e 6,3.
for i in range(6):
    add("Paredes", "b2/parede_lisa", (i + 1) * 1.8, D, 0, 180, "mesh")
    add("Pedra", "b2/embasamento", W - i * 1.8, D, yaw=180)
for i in range(4):
    left = i in (1, 2)
    right = i in (1, 3)
    add("Paredes", "b2/parede_janela" if left else "b2/parede_lisa", 0, (i + 1) * 1.8, 0, -90, "mesh")
    add("Paredes", "b2/parede_janela" if right else "b2/parede_lisa", W, i * 1.8, 0, 90, "mesh")
    add("Pedra", "b2/embasamento", 0, (i + 1) * 1.8, yaw=-90)
    add("Pedra", "b2/embasamento", W, i * 1.8, yaw=90)
    if left:
        window(0, i * 1.8 + .9, -90)
    if right:
        window(W, i * 1.8 + .9, 90)
for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
    add("Pedra", "b2/cunhal", x, y, 0, yaw)

# Entrada: duas folhas abertas para dentro, soleira e degrau (piso 0,15 m acima do lote).
add("Entrada", "m/folha_porta_azul", 4.62, .12, yaw=85, collision="box", sx=.8 / .96)
add("Entrada", "m/folha_porta_azul", 6.18, .12, yaw=95, collision="box", sx=.8 / .96)
add("Entrada", "b2/soleira", 5.4, 0, sx=1.5)
add("Entrada", "b2/soleira", 5.4, -.42, -.14, sx=1.6, sy=1.2)
add("Entrada", "b2/lanterna", 4.1, 0, 2.2)
add("Entrada", "b2/lanterna", 6.7, 0, 2.2)

# Telhado de duas águas, cumeeira paralela à fachada sobre y 3,6.
for i in range(6):
    x0 = i * 1.8
    for row, run in enumerate((0, .9, 1.8)):
        z = RIDGE - run * SLOPE - row * .035
        add("Telhado", "b2/agua", x0, D / 2 + run, z, 0)
        add("Telhado", "b2/agua", x0 + 1.8, D / 2 - run, z, 180)
    add("Telhado", "b2/cumeeira", x0, D / 2, RIDGE + .02)
add("Telhado", "c/empena_720", -.009, D / 2, WALL, -90)
add("Telhado", "c/empena_720", W + .009, D / 2, WALL, 90)


def partition_y(x, y0, y1, door=None):
    """Divisória ao longo de Y em x (ocupa x-0,1..x). door = centro do vão (divisoria_vao: vão em 0,42–1,40)."""
    pieces = []
    if door is not None:
        start = door - .91
        pieces.append((start, 1.8, "b2/divisoria_vao"))
        y = start + 1.8
        before = start - y0
    else:
        y, before = y0, 0
    if before > .01:
        pieces.append((y0, before, "b2/divisoria"))
    while y1 - y > .01:
        length = min(1.8, y1 - y)
        pieces.append((y, length, "b2/divisoria"))
        y += length
    for start, length, asset in pieces:
        add("Divisórias", asset, x, start, 0, 90, "mesh", sx=length / 1.8)


def partition_x(y, x0, x1, door=None):
    """Divisória ao longo de X em y (ocupa y..y+0,1)."""
    pieces = []
    if door is not None:
        start = door - .91
        pieces.append((start, 1.8, "b2/divisoria_vao"))
        if start - x0 > .01:
            pieces.append((x0, start - x0, "b2/divisoria"))
        x = start + 1.8
        tail = [(x0, x0)]
    else:
        x = x0
    while x1 - x > .01:
        length = min(1.8, x1 - x)
        pieces.append((x, length, "b2/divisoria"))
        x += length
    for start, length, asset in pieces:
        add("Divisórias", asset, start, y, 0, 0, "mesh", sx=length / 1.8)


partition_y(4.5, .2, 7.0, door=1.6)      # sala de aula | hall e banheiro
partition_y(6.3, .2, 7.0, door=1.6)      # hall e banheiro | reuniões e arquivo
partition_x(5.4, 4.5, 6.2, door=5.4)     # hall | banheiro
partition_x(4.5, 6.3, 10.6, door=9.45)   # reuniões | arquivo
add("Divisórias", "m/folha_porta_azul", 9.0, 4.55, yaw=0, collision="box", sx=.9 / .96)  # arquivo trancado

# Sala de aula.
add("Escola", "c/quadro_aula", 2.25, 6.96, .8, collision="box", sx=2.7 / 1.69)
add("Escola", "cais/interior_mesa_de_registro_105", 2.2, 5.85, yaw=180, collision="box", sx=1.4 / 1.06, sy=.7 / .52)
add("Escola", "c/cadeira_madeira", 2.2, 6.45, yaw=180, collision="box")
add("Escola", "c/globo", 3.25, 6.6, collision="box")
for x, y in ((.7, 3.6), (2.5, 3.6), (.7, 2.2), (2.5, 2.2)):
    add("Escola", "c/carteira", x + .45, y + .25, collision="box")
add("Escola", "c/armario_alto_090", 4.12, 3.8, yaw=-90, collision="box", sx=.85)
add("Escola", "c/armario_alto_090", 4.12, 4.6, yaw=-90, collision="box", sx=.85)
add("Escola", "c/mapa_ilha", 4.4, 6.05, 1.0, yaw=-90)
add("Escola", "b2/cesto", .55, 6.6, collision="box")

# Hall: mural de avisos e cabides.
add("Hall", "c/mural_avisos", 4.5, 3.5, .95, yaw=90)
add("Hall", "c/cabideiro_080", 6.18, 2.9, 1.6, yaw=-90)
add("Hall", "c/cabideiro_080", 6.18, 3.7, 1.6, yaw=-90)

# Reuniões e livros.
for x in (7.8, 9.2):
    add("Reuniões", "c/mesa_coletiva_150", x, 1.9, collision="box", sx=1.4 / 1.5, sy=.9 / .69)
    add("Reuniões", "c/banco_madeira", x, 1.175, collision="box", sx=1.4 / 1.32, sy=.8)
    add("Reuniões", "c/banco_madeira", x, 2.625, yaw=180, collision="box", sx=1.4 / 1.32, sy=.8)
add("Reuniões", "c/fotografia_salao", 10.36, .7, 1.05, yaw=-90, sx=3.1, sy=2.5, sz=3.0)
add("Reuniões", "cais/interior_estante_125", 7.07, 4.22, yaw=180, collision="box", sx=.88)
add("Reuniões", "cais/interior_estante_125", 8.17, 4.22, yaw=180, collision="box", sx=.88)
add("Reuniões", "b2/mesa", 10.25, 3.75, collision="box", sx=.8 / 1.06, sy=.6 / .52)
add("Reuniões", "cais/interior_caderno_de_chegadas", 10.25, 3.75, .8, yaw=-90)

# Arquivo de Amélia (porta trancada).
for x in (6.97, 8.0, 9.03):
    add("Arquivo", "c/arquivo_gavetas", x, 6.73, collision="box")
add("Arquivo", "c/caixas_fotos", 10.33, 5.3, collision="box")
add("Arquivo", "cais/interior_mesa_de_registro_105", 7.7, 5.4, collision="box", sx=1.4 / 1.06, sy=.8 / .52)
add("Arquivo", "c/cadeira_madeira", 7.7, 5.95, yaw=180, collision="box")

# Banheiro.
add("Banheiro", "c/vaso_sanitario", 4.85, 6.68, collision="box")
add("Banheiro", "c/pia_bancada_110", 5.62, 6.69, collision="box", sx=.9)

path = "Freyja/Assets/_Project/Art/Environment/Salao178/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("c/")}), "novos")
