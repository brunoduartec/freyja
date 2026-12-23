"""Gera montagem.json da casa dos Neves (spec 187). Rodar na raiz do repositório.

Coordenadas da planta design/plantas/casa-neves (ver specs/arquivo/187-casa-neves/spec.md):
X para a direita de quem olha a fachada, Y para dentro (0 = fachada), Z acima, em metros.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, m = CasaMarcal173,
p = Padaria181, s = Salao178, v = Venda177, f = CasaFaria185, n = peças novas desta entrega (CasaNeves187).
As peças exportadas do Blender (n/, f/potes, m/botas) têm a frente em -Y: na parede esquerda giram 90, na direita -90.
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


# Paredes externas. Janelas no meio dos painéis de 1,8 m (0,9 / 2,7 / 4,5 / 6,3), menos a do quarto de Mauro.
# Planta: térreo — fachada 0,9 e 4,5, esquerda 2,7, direita 2,7, porta para a horta na esquerda em 4,95 (fica em 4,5);
# superior — fachada 0,9 e 4,5, esquerda 1,8 (fica em 2,7) e 5,4 (painel deslocado entre dois meios-painéis), direita 1,8 (2,7).
FRONT = {0: ("parede_janela", "parede_porta", "parede_janela"), 1: ("parede_janela", "parede_lisa", "parede_janela")}
LEFT = {0: {1: "parede_janela", 2: "parede_porta"}, 1: {1: "parede_janela"}}
for level, z in enumerate((0, UP)):
    for i, kind in enumerate(FRONT[level]):
        add("Paredes", "b2/" + kind, i * 1.8, 0, z, collision="mesh")
        add("Paredes", "b2/parede_lisa", (i + 1) * 1.8, D, z, 180, "mesh")
        if kind == "parede_janela":
            window(i * 1.8 + .9, 0, 0, z)
    for iy in range(4):
        right = iy == 1
        add("Paredes", "b2/parede_janela" if right else "b2/parede_lisa", W, iy * 1.8, z, 90, "mesh")
        if right:
            window(W, iy * 1.8 + .9, 90, z)
        if level == 1 and iy >= 2:
            continue
        left = LEFT[level].get(iy, "parede_lisa")
        add("Paredes", "b2/" + left, 0, (iy + 1) * 1.8, z, -90, "mesh")
        if left == "parede_janela":
            window(0, iy * 1.8 + .9, -90, z)
    for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
        add("Pedra", "b2/cunhal", x, y, z, yaw)
# Quarto de Mauro: janela em y 5,4 como na planta, num painel de y 4,5 a 6,3 entre dois meios-painéis.
add("Paredes", "b2/parede_lisa", 0, 4.5, UP, -90, "mesh", sx=.5)
add("Paredes", "b2/parede_janela", 0, 6.3, UP, -90, "mesh")
add("Paredes", "b2/parede_lisa", 0, D, UP, -90, "mesh", sx=.5)
window(0, 5.4, -90, UP)

for i in range(3):
    add("Pedra", "b2/embasamento", i * 1.8, 0)
    add("Pedra", "b2/embasamento", W - i * 1.8, D, yaw=180)
for i in range(4):
    add("Pedra", "b2/embasamento", 0, (i + 1) * 1.8, yaw=-90)
    add("Pedra", "b2/embasamento", W, i * 1.8, yaw=90)

# Entrada principal em x 2,7 e porta da horta na parede esquerda em y 4,5; portas abertas para dentro, soleira e um degrau.
add("Entrada", "b2/batente", 2.7, 0)
add("Entrada", "b2/guarnicao", 2.7, -.03)
add("Entrada", "b2/soleira", 2.7, 0)
add("Entrada", "b2/soleira", 2.7, -.42, -.14, sy=1.2)
add("Entrada", "m/folha_porta_azul", 2.22, .08, yaw=95, collision="box")
add("Porta da horta", "b2/batente", 0, 4.5, yaw=-90)
add("Porta da horta", "b2/guarnicao", -.03, 4.5, yaw=-90)
add("Porta da horta", "b2/soleira", 0, 4.5, yaw=-90)
add("Porta da horta", "b2/soleira", -.42, 4.5, -.14, -90, sy=1.2)
# Folha aberta para dentro com a dobradiça do lado da fachada (y 4,02): do lado do fundo ela fechava a passagem até a escada.
add("Porta da horta", "m/folha_porta_azul", .98, 4.02, yaw=185, collision="box")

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


# Térreo: só o lavabo é fechado (porta em x 4,95). Sala e cozinha de conservas são zonas do mesmo salão.
door_wall("Térreo", 4.5, 5.4, .9, 0, .45, .8)
wall("Térreo", 4.5, 5.4, 1.8, 90)

# Superior. A circulação (y 3,6–4,5) fica com 0,9 m livres: a parede dos quartos de Elisa e Duda vai em y 3,5–3,6
# e a do quarto de Mauro em y 4,5–4,6. Portas: Elisa em x 0,65 (planta 1,35: a cama de casal fechava o vão),
# Duda em x 4,05, Mauro em x 2,5 (planta 2,25: a cama encostava no vão), armário em x 0,45.
door_wall("Piso superior", 0, 3.5, 2.7, 0, .65, .8)
door_wall("Piso superior", 2.7, 3.5, 2.7, 0, 1.35, .8)
door_wall("Piso superior", 0, 4.5, 4.5, 0, 2.5, .8)
wall("Piso superior", 2.7, 0, 3.5, 90)
wall("Piso superior", 4.5, 4.6, 1.6, 90)
door_wall("Piso superior", 0, 6.2, 4.5, 0, .45, .7)  # na linha 6,2–6,3: fecha o vão da escada do lado do quarto
wall("Piso superior", .9, 6.3, .9, 90)

# Sala: prateleiras de potes na parede esquerda, rádio em cima, mesa de 4 com a cadeira de Joaquim na cabeceira.
add("Sala", "cais/interior_estante_125", IN + .21, 1.3, yaw=-90, collision="box", sx=1.44)
for z, ys in ((.42, (.75, 1.85)), (.82, (.6, 1.3, 2.0)), (1.22, (.9, 1.7))):
    for y in ys:
        add("Sala", "f/potes_conserva", IN + .2, y, z, 90)
add("Sala", "n/radio", IN + .2, 1.95, 1.69, 90)
add("Sala", "b2/mesa", 2.0, 3.05, collision="box", sx=1.14, sy=1.73)
add("Sala", "b2/louca", 1.8, 2.95, .79)
add("Sala", "b2/louca", 2.25, 3.15, .79, 180)
add("Sala", "b2/cadeira", 2.0, 2.35, collision="box")
add("Sala", "b2/cadeira", 1.2, 3.05, yaw=-90, collision="box")
add("Sala", "b2/cadeira", 2.8, 3.05, yaw=90, collision="box")
add("Sala", "s/cadeira_madeira", 2.0, 3.8, yaw=180, collision="box")
# Botas e enxadas junto da porta da horta (planta: y 5,5–6,4; descem 0,4 m para liberar o pé da escada).
add("Sala", "m/botas", IN + .17, 5.25, yaw=90)
add("Sala", "n/enxadas", IN, 5.75, yaw=90)

# Cozinha de conservas: bancada, pia sob a janela e fogão com tachos na parede direita; caixotes de legumes na fachada.
add("Cozinha de conservas", "f/bancada_preparo_145", W - IN - .32, 1.65, yaw=90, collision="box")
add("Cozinha de conservas", "f/potes_conserva", W - IN - .3, 1.3, 1.01, -90)
add("Cozinha de conservas", "b2/pia", W - IN - .32, 3.0, yaw=90, collision="box", sx=.9)
add("Cozinha de conservas", "b2/fogao", W - IN - .33, 4.0, yaw=90, collision="box", sx=1.18)
add("Cozinha de conservas", "f/panela_caneca", W - IN - .35, 3.95, .9, -90)
add("Cozinha de conservas", "v/caixa_couves", 3.62, IN + .26, collision="box")
add("Cozinha de conservas", "v/caixa_tomates", 4.48, IN + .26, collision="box")

# Quarto de Elisa: cama de casal encostada na parede da circulação, chinelos ao lado, caixa de sementes no canto da frente.
add("Quarto de Elisa", "b2/cama_casal", 1.9, 3.5 - 1.89, UP, collision="box")  # origem nos pés; cabeceira em +y
add("Quarto de Elisa", "n/chinelos", .85, 3.05, UP, 20)
add("Quarto de Elisa", "n/caixa_sementes", IN + .27, IN + .19, UP)

# Quarto de Duda: cama sob a janela da direita, estante baixa de livros na fachada, a lata escondida no assoalho.
add("Quarto de Duda", "b2/cama_individual", W - IN - .47, IN + .02, UP, collision="box")
add("Quarto de Duda", "cais/interior_estante_125", 3.35, IN + .18, UP, collision="box", sx=.8, sy=.85, sz=.5)
for x in (3.05, 3.6):
    add("Quarto de Duda", "f/grupo_livros", x, IN + .18, UP + .85, 180)
add("Quarto de Duda", "f/grupo_livros", 3.3, IN + .18, UP + .42, 180)
add("Quarto de Duda", "n/lata_escondida", 4.72, 2.42, UP)

# Quarto de Mauro: cama ao longo da parede da circulação, caixa com o almanaque junto do vão da escada.
add("Quarto de Mauro", "b2/cama_individual", IN + 1.8, 4.6 + .47, UP, 90, "box")  # cabeceira na parede esquerda
add("Quarto de Mauro", "b2/caixa", 3.7, 5.95, UP, collision="box")
add("Quarto de Mauro", "n/almanaque", 3.7, 5.95, UP + .33, 15)

# Armário: régua de ganchos na parede do fundo.
add("Armário", "m/cabideiro_080", .45, 7.0, UP + 1.5)

recuar_divisorias = run_path("Tools/Paredes239/recuar_divisorias.py")["recuar_divisorias"]
recuar_divisorias(items, W, D)

path = "Freyja/Assets/_Project/Art/Environment/CasaNeves187/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("n/")}), "novos")
