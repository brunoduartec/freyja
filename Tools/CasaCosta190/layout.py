"""Gera montagem.json da casa das Costa, Inês e Marina (spec 190). Rodar na raiz do repositório.

Coordenadas da planta design/plantas/casa-costa (ver specs/arquivo/190-casa-costa/spec.md):
X para a direita de quem olha a fachada, Y para dentro (0 = fachada), Z acima, em metros.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, m = CasaMarcal173, g = CasaGomes176,
s = Salao178, f = CasaFaria185, c = CasaMoura186, k = peças novas desta entrega (CasaCosta190).
As peças exportadas do Blender (k/) têm a frente em -Y e as costas na origem: na parede esquerda giram 90, na direita -90, na fachada 180.
Giro (yaw) em graus, anti-horário visto de cima: 0 deixa a frente do móvel para +Y; -90 a vira para +X;
90 para -X; 180 para -Y. Peças de parede (quadros) têm a face no sentido oposto: yaw 180 na fachada, 90 na parede esquerda.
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


# Paredes externas. Janelas da planta: fachada 0,9 e 4,5, esquerda 2,7, direita 1,8 nos dois pisos.
# A da direita fica onde a planta põe, num painel deslocado entre meios-painéis (como na Casa Batista).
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
    for y0, y1, win in ((0, .9, False), (.9, 2.7, True), (2.7, 3.6, False), (3.6, D, False)):
        add("Paredes", "b2/parede_janela" if win else "b2/parede_lisa", W, y0, z, 90, "mesh", sx=round((y1 - y0) / 1.8, 3))
    window(W, 1.8, 90, z)
    for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
        add("Pedra", "b2/cunhal", x, y, z, yaw)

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

# Sala: armário de enfermagem (missão) na parede esquerda, bancada com o frasco "Helena" (missão) sob a janela da
# frente, bancada de lampiões (missão) na parede direita: bancada da Casa Faria, lampiões e a caixa de reparo.
add("Sala", "k/armario_enfermagem", IN, 1.15, yaw=90, collision="box")
add("Sala", "k/bancada_frascos", 1.52, IN, yaw=180, collision="box")
add("Sala", "f/bancada_preparo_145", W - IN - .32, .9, yaw=90, collision="box")
for y in (.4, .75):
    add("Sala", "b2/lanterna", W - IN - .3, y, .96)
add("Sala", "k/caixa_reparo_luminarias", W - IN - .3, 1.25, .96, -90)

# Cozinha: mesa dobrável com duas cadeiras, pia na parede direita, fogão de costas para a escada.
add("Cozinha", "b2/mesa", 2.05, 2.95, collision="box", sx=.86, sy=1.35)
add("Cozinha", "b2/cadeira", 1.45, 2.95, yaw=-90, collision="box")
add("Cozinha", "b2/cadeira", 2.65, 2.95, yaw=90, collision="box")
add("Cozinha", "b2/louca", 2.05, 2.95, .79)
add("Cozinha", "b2/pia", W - IN - .32, 2.9, yaw=90, collision="box", sx=.9)
add("Cozinha", "b2/fogao", 3.95, 4.12, yaw=180, collision="box", sx=1.3)
add("Cozinha", "f/panela_caneca", 3.85, 4.1, .9, 180)

# Quarto do casal (x 0–2,7, y 0–4,4): cama de casal com a cabeceira na parede esquerda, cômoda na fachada,
# estante baixa de livros na parede do armário (planta: junto da porta; ali fechava a entrada).
# Cama 7% mais curta (1,76 m): com 1,89 os pés ficavam a 0,51 m da parede e fechavam a passagem para a frente do quarto.
add("Quarto do casal", "b2/cama_casal", IN + 1.76, 2.2, UP, 90, "box", sy=.93)  # origem nos pés
add("Quarto do casal", "b2/armario", .72, IN + .25, UP, collision="box")
add("Quarto do casal", "cais/interior_estante_125", 1.4, 4.4 - .21, UP, 180, "box", sx=.55, sz=.5)
for x in (1.25, 1.55):
    add("Quarto do casal", "f/grupo_livros", x, 4.19, UP + .85)

# Depósito (x 2,7–5,4, y 0–3,5): caixas de curativos na fachada com a maleta de atendimento; peças elétricas numa
# estante baixa na parede direita, sob a janela.
for x in (3.1, 3.72, 4.34, 4.96):
    add("Depósito", "b2/caixa", x, .43, UP, collision="box")
add("Depósito", "b2/caixa", 3.1, .43, UP + .33)
add("Depósito", "k/maleta_atendimento", 4.34, .43, UP + .33, 180)
add("Depósito", "cais/interior_estante_125", W - IN - .21, 1.7, UP, 90, "box", sx=1.44, sz=.5)
add("Depósito", "k/bandeja_ferragens", W - IN - .21, 1.15, UP + .85, -90)
add("Depósito", "k/caixa_pecas_calha", W - IN - .21, 2.2, UP + .85, -90)
add("Depósito", "b2/lanterna", W - IN - .21, 1.65, UP + .85)

# Armário: régua de ganchos na parede do fundo.
add("Armário", "m/cabideiro_080", .45, D - IN - .08, UP + 1.5)

recuar_divisorias = run_path("Tools/Paredes239/recuar_divisorias.py")["recuar_divisorias"]
recuar_divisorias(items, W, D)

path = "Freyja/Assets/_Project/Art/Environment/CasaCosta190/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("k/")}), "novos")
