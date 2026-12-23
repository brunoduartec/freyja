"""Gera montagem.json da casa da Cecília Moura (spec 186). Rodar na raiz do repositório.

Coordenadas da página 12 de plantas-freyja.pdf (ver specs/arquivo/186-casa-moura/spec.md):
X para a direita de quem olha a fachada, Y para dentro (0 = fachada), Z acima, em metros.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, m = CasaMarcal173, g = CasaGomes176,
s = Salao178, f = CasaFaria185, c = peças novas desta entrega (CasaMoura186).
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


# Paredes externas. Janelas da planta: fachada 0,9 e 4,5, esquerda 2,7, direita 1,8 (fica em 2,7, no meio
# do painel: 1,8 cai na junta). Iguais nos dois pisos. Porta de entrada no painel do meio (x 2,7).
FRONT = ("parede_janela", "parede_porta", "parede_janela")
for z in (0, UP):
    for i, kind in enumerate(FRONT):
        kind = "parede_lisa" if (kind == "parede_porta" and z > 0) else kind
        add("Paredes", "b2/" + kind, i * 1.8, 0, z, collision="mesh")
        add("Paredes", "b2/parede_lisa", (i + 1) * 1.8, D, z, 180, "mesh")
        if kind == "parede_janela":
            window(i * 1.8 + .9, 0, 0, z)
    for iy in range(3):
        side = "b2/parede_janela" if iy == 1 else "b2/parede_lisa"
        add("Paredes", side, 0, (iy + 1) * 1.8, z, -90, "mesh")
        add("Paredes", side, W, iy * 1.8, z, 90, "mesh")
        if iy == 1:
            window(0, 2.7, -90, z)
            window(W, 2.7, 90, z)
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
add("Escada", "m/lance_interno", 1.06, 4.90, 0, -90, sx=.889)
add("Escada", "m/lance_interno", 2.68, 4.90, 1.3, -90, sx=.889)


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




# Térreo: só o lavabo é fechado (porta em x 4,95). Escritório de avisos e cozinha são zonas do mesmo salão.
wall("Térreo", 4.5, 3.6, 1.8, 90)
door_wall("Térreo", 4.5, 3.6, .9, 0, .45, .8)

# Superior: quarto (porta em y 4,05 na parede x 2,7), arquivo pessoal (porta em x 4,05), armário (porta em x 0,45).
# A circulação (y 3,6–4,4) precisa de 0,8 m livres: a parede do arquivo fica em y 3,5–3,6 (do lado do arquivo) e a do
# vão da escada em y 4,4–4,5, sem roçar quem sobe. Diante da circulação, o vão tem só um guarda-corpo de 1 m.
door_wall("Piso superior", 2.7, 0, 4.4, 90, 4.0, .8)
door_wall("Piso superior", 2.7, 3.5, 2.7, 0, 1.35, .8)
door_wall("Piso superior", 0, 4.4, 2.7, 0, .45, .7)
wall("Piso superior", 2.7, 4.4, 1.6, height=1.0)
wall("Piso superior", .9, 4.5, .9, 90)

# Escritório de avisos (x 0–4,5, y 0–2,4): escrivaninha sob a janela, quadro de escalas na parede esquerda,
# mesa de avisos com o mural entre a porta e a janela, estante de atas na parede direita.
add("Escritório de avisos", "b2/mesa", .9, .5, collision="box", sx=1.14, sy=1.15)
add("Escritório de avisos", "b2/cadeira", .9, 1.08, yaw=180, collision="box")
add("Escritório de avisos", "b2/papeis", .7, .52, .8)
add("Escritório de avisos", "c/atas_amarradas", 1.25, .46, .8)
add("Escritório de avisos", "b2/lanterna", .42, .4, .8)
add("Escritório de avisos", "c/quadro_escalas", IN, 1.55, 1.0, 90)
add("Escritório de avisos", "c/cesto_papeis_cadernos", .45, 2.1)
add("Escritório de avisos", "b2/mesa", 3.85, .43, collision="box", sx=.86, sy=.87)
add("Escritório de avisos", "b2/papeis", 3.7, .4, .8)
add("Escritório de avisos", "b2/papeis", 4.02, .48, .8)
add("Escritório de avisos", "s/mural_avisos", 3.7, IN, 1.05, 180, sx=.3, sz=.75)
add("Escritório de avisos", "cais/interior_estante_125", 4.97, .95, yaw=90, collision="box", sx=1.04, sy=1.1)
for z, y in ((.42, .7), (.82, 1.15), (1.22, .85)):
    add("Escritório de avisos", "c/atas_amarradas", 4.97, y, z, 90)
add("Escritório de avisos", "f/grupo_livros", 4.97, 1.3, .42, 90)

# Cozinha (x 0–4,5, y 2,4–4,5): mesa com duas cadeiras, pia na parede direita (sobe 0,6 m em relação à planta para deixar a passagem do lavabo), fogão de costas para a escada.
add("Cozinha", "b2/mesa", 2.0, 2.95, collision="box", sx=.76, sy=1.35)
add("Cozinha", "b2/cadeira", 1.45, 2.95, yaw=-90, collision="box")
add("Cozinha", "b2/cadeira", 2.55, 2.95, yaw=90, collision="box")
add("Cozinha", "b2/louca", 2.0, 2.95, .79)
add("Cozinha", "b2/pia", 4.92, 2.3, yaw=90, collision="box", sx=.9, sy=.87)
add("Cozinha", "b2/fogao", 3.95, 4.12, yaw=180, collision="box", sx=1.3)
add("Cozinha", "f/panela_caneca", 3.85, 4.1, .9, 180)

# Quarto (x 0–2,7, y 0–4,5): cama, poltrona sob a janela da frente, guarda-roupa na parede do arquivo.
add("Quarto", "b2/cama_individual", .65, 1.15, UP, collision="box", sy=1.07)
add("Quarto", "f/poltrona", 2.05, .55, UP, collision="box")
add("Quarto", "s/armario_alto_090", 2.35, 2.95, UP, 90, "box", sx=1.34, sy=.91)

# Arquivo pessoal (x 2,7–5,4, y 0–3,6): caixas de atas ao longo da fachada e da parede direita.
for x in (3.1, 3.72, 4.34, 4.96):
    add("Arquivo pessoal", "b2/caixa", x, .43, UP, collision="box")
for x in (3.1, 4.34):
    add("Arquivo pessoal", "c/atas_amarradas", x, .43, UP + .33)
add("Arquivo pessoal", "b2/caixa", 3.72, .43, UP + .33)
for y in (.95, 1.6, 2.25):
    add("Arquivo pessoal", "b2/caixa", 5.0, y, UP, 90, "box")
add("Arquivo pessoal", "b2/caixa", 5.0, 1.27, UP + .33, 90)
add("Arquivo pessoal", "c/atas_amarradas", 5.0, 1.95, UP + .33, 90)
add("Arquivo pessoal", "b2/papeis", 5.0, 2.25, UP + .33, 90)

# Armário: régua de ganchos na parede do fundo.
add("Armário", "m/cabideiro_080", .45, D - IN - .08, UP + 1.5)

recuar_divisorias = run_path("Tools/Paredes239/recuar_divisorias.py")["recuar_divisorias"]
recuar_divisorias(items, W, D)

path = "Freyja/Assets/_Project/Art/Environment/CasaMoura186/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("c/")}), "novos")
