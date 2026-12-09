"""Gera montagem.json da igreja (spec 180). Rodar na raiz do repositório.

Coordenadas da página 16 de plantas-freyja.pdf: X para a direita de quem olha a fachada,
Y para dentro (0 = fachada da nave; a torre fica em y −3,6..0), Z acima, em metros.
As paredes ocupam 0,2 m para dentro do contorno. Asset "origem/nome": b2 = B2Modular158,
cais = CaisModular171, m = CasaMarcal173, g = CasaGomes176, s = Salao178, c = Igreja180.
Giro (yaw): 0 frente para −Y; 180 para +Y; −90 para −X; 90 para +X.
"""
import json

W, D, SLOPE = 7.2, 12.6, 0.49
WALL = 3.9                      # nave: fiada de 2,6 m + fiada lisa de 1,3 m
RIDGE = WALL + W / 2 * SLOPE
UP = 1.3 / 2.6
items = []


def add(group, asset, x, y, z=0.0, yaw=0.0, collision="none", pitch=0.0, sx=1.0, sy=1.0, sz=1.0):
    items.append(dict(group=group, asset=asset, x=round(x, 3), y=round(y, 3), z=round(z, 3), yaw=yaw,
                      pitch=pitch, sx=round(sx, 3), sy=round(sy, 3), sz=round(sz, 3), collision=collision))


def window(cx, cy, yaw, z=.9):
    right, out = {0: ((1, 0), (0, -1)), 180: ((-1, 0), (0, 1)), -90: ((0, -1), (-1, 0)), 90: ((0, 1), (1, 0))}[yaw]
    add("Janelas", "b2/caixilho", cx, cy, z, yaw, "box")
    add("Janelas", "b2/peitoril", cx, cy, z, yaw)
    for name, sign in (("m/veneziana_azul_e", -1), ("m/veneziana_azul_d", 1)):
        add("Janelas", name, cx + right[0] * sign * .454 + out[0] * .074,
            cy + right[1] * sign * .454 + out[1] * .074, z, yaw)


def doorway(y, x0, group):
    """Fachada de 3,6 m (x0..x0+3,6) com vão de 1,6 m no meio e folhas azuis abertas para dentro."""
    add(group, "b2/parede_lisa", x0, y, collision="mesh", sx=1 / 1.8)
    add(group, "b2/parede_lisa", x0 + 1.0, y, 2.2, collision="mesh", sx=1.6 / 1.8, sz=.4 / 2.6)
    add(group, "b2/parede_lisa", x0 + 2.6, y, collision="mesh", sx=1 / 1.8)
    add(group, "m/folha_porta_azul", x0 + 1.02, y + .08, yaw=85, collision="box", sx=.8 / .96)
    add(group, "m/folha_porta_azul", x0 + 2.58, y + .08, yaw=95, collision="box", sx=.8 / .96)
    add(group, "b2/soleira", x0 + 1.8, y, sx=1.6 / .9)


# Pisos: nave, torre, sacristia e o degrau do presbitério (0,15 m).
for ix in range(4):
    for iy in range(7):
        add("Piso", "b2/piso", ix * 1.8, iy * 1.8, collision="box")
for ix in range(2):
    for iy in range(2):
        add("Piso", "b2/piso", 1.8 + ix * 1.8, -3.6 + iy * 1.8, collision="box")
    add("Piso", "b2/piso", 7.2 + ix * 1.8, 9.0, collision="box", sy=1.5)
for ix in range(3):
    add("Presbitério", "b2/piso", .9 + ix * 1.8, 9.9, .15, collision="box", sy=1.5)

# Nave: fachada (vão para a torre em x 3,6), fundo e laterais; janelas a x 0 em y 2,7 / 6,3 / 9,9 e
# a x 7,2 em y 2,7 / 6,3; porta da sacristia a x 7,2 no painel 9,0–10,8 (centro 9,9).
add("Paredes", "b2/parede_lisa", 0, 0, collision="mesh")
doorway(0, 1.8, "Paredes")
add("Paredes", "b2/parede_lisa", 5.4, 0, collision="mesh")
for i in range(4):
    add("Paredes", "b2/parede_lisa", i * 1.8, 0, 2.6, collision="mesh", sz=UP)
    for z, sz in ((0, 1), (2.6, UP)):
        add("Paredes", "b2/parede_lisa", (i + 1) * 1.8, D, z, 180, "mesh", sz=sz)
    add("Pedra", "b2/embasamento", i * 1.8, 0)
    add("Pedra", "b2/embasamento", W - i * 1.8, D, yaw=180)
for i in range(7):
    left = "b2/parede_janela" if i in (1, 3, 5) else "b2/parede_lisa"
    right = "b2/parede_janela" if i in (1, 3) else "b2/parede_porta" if i == 5 else "b2/parede_lisa"
    add("Paredes", left, 0, (i + 1) * 1.8, 0, -90, "mesh")
    add("Paredes", right, W, i * 1.8, 0, 90, "mesh")
    add("Paredes", "b2/parede_lisa", 0, (i + 1) * 1.8, 2.6, -90, "mesh", sz=UP)
    add("Paredes", "b2/parede_lisa", W, i * 1.8, 2.6, 90, "mesh", sz=UP)
    add("Pedra", "b2/embasamento", 0, (i + 1) * 1.8, yaw=-90)
    add("Pedra", "b2/embasamento", W, i * 1.8, yaw=90)
    if i in (1, 3, 5):
        window(0, i * 1.8 + .9, -90)
    if i in (1, 3):
        window(W, i * 1.8 + .9, 90)
add("Paredes", "b2/batente", W, 9.9, yaw=90)
for x, y, yaw in ((0, 0, 0), (W, D, 180), (0, D, -90)):
    for z, sz in ((0, 1), (2.6, UP)):
        add("Pedra", "b2/cunhal", x, y, z, yaw, sz=sz)

# Telhado da nave: cumeeira ao longo de Y sobre x 3,6. Montado como o do salão 178 num quadro
# (u ao longo da cumeeira, v de través) e girado 90°: x = 7,2 − v, y = u, giro + 90.
def roof(asset, u, v, z, yaw, **kw):
    add("Telhado", asset, W - v, u, z, (yaw + 90 + 180) % 360 - 180, **kw)


for i in range(7):
    u0 = i * 1.8
    for row, run in enumerate((0, .9, 1.8)):
        z = RIDGE - run * SLOPE - row * .035
        roof("b2/agua", u0, W / 2 + run, z, 0)
        roof("b2/agua", u0 + 1.8, W / 2 - run, z, 180)
    roof("b2/cumeeira", u0, W / 2, RIDGE + .02, 0)
add("Telhado", "s/empena_720", W / 2, -.009, WALL, 0)
add("Telhado", "s/empena_720", W / 2, D + .009, WALL, 180)

# Torre do sino x 1,8–5,4, y −3,6–0: entrada de 1,6 m na frente, três fiadas lisas e o
# campanário aberto (painéis de janela sem caixilho) de 7,8 a 10,4 m; telhado piramidal.
doorway(-3.6, 1.8, "Torre")
for z in (2.6, 5.2, 7.8):
    kind = "b2/parede_janela" if z == 7.8 else "b2/parede_lisa"
    for x0 in (1.8, 3.6):
        add("Torre", kind, x0, -3.6, z, collision="mesh")
        add("Torre", kind, x0 + 1.8, 0, z if z > 2.6 else 3.9, 180, "mesh", sz=1 if z > 2.6 else UP)
for z in (0, 2.6, 5.2, 7.8):
    kind = "b2/parede_janela" if z == 7.8 else "b2/parede_lisa"
    for y0 in (-3.6, -1.8):
        add("Torre", kind, 1.8, y0 + 1.8, z, -90, "mesh")
        add("Torre", kind, 5.4, y0, z, 90, "mesh")
for x, y, yaw in ((1.8, -3.6, 0), (5.4, -3.6, 90), (5.4, 0, 180), (1.8, 0, -90)):
    for z in (0, 2.6, 5.2, 7.8):
        add("Pedra", "b2/cunhal", x, y, z, yaw)
add("Torre", "c/telhado_torre", 3.6, -1.8, 10.4)
add("Torre", "c/sino", 3.6, -1.8, 8.9)
add("Torre", "c/corda_sino", 3.625, -1.775, sz=1.13)
add("Torre", "c/escada_mao", 4.6, -3.4, collision="box")

# Sacristia x 7,2–10,8, y 9,0–11,7 (paredes de 2,6 m), janela a x 10,8 em y 10,35; telhado de
# duas águas com cumeeira ao longo de X sobre y 10,35 e meia empena no lado leste.
for x0 in (7.2, 9.0):
    add("Sacristia", "b2/parede_lisa", x0, 9.0, collision="mesh")
    add("Sacristia", "b2/parede_lisa", x0 + 1.8, 11.7, 0, 180, "mesh", sy=1)
    z = 2.6 + 1.35 * SLOPE
    add("Telhado", "b2/agua", x0, 10.35, z, 0)
    add("Telhado", "b2/agua", x0 + 1.8, 10.35, z, 180)
    add("Telhado", "b2/cumeeira", x0, 10.35, z + .02)
add("Sacristia", "b2/parede_lisa", 10.8, 9.0, 0, 90, "mesh", sx=.25)
add("Sacristia", "b2/parede_janela", 10.8, 9.45, 0, 90, "mesh")
add("Sacristia", "b2/parede_lisa", 10.8, 11.25, 0, 90, "mesh", sx=.25)
window(10.8, 10.35, 90)
add("Telhado", "g/empena_540", 10.809, 10.35, 2.6, 90, sx=.5, sz=.5)
for x, y, yaw in ((10.8, 9.0, 90), (10.8, 11.7, 180)):
    add("Pedra", "b2/cunhal", x, y, 0, yaw)

# Nave: 12 bancos (planta 2,4 × 0,45) em duas fileiras, corredor de 1,5 m.
for i in range(6):
    for cx in (1.65, 5.55):
        add("Nave", "s/banco_madeira", cx, 1.725 + 1.2 * i, collision="box", sx=2.4 / 1.32)
# Presbitério: altar e castiçais.
add("Nave", "c/altar_200", 2.6, 10.8, .15, collision="box")
add("Nave", "c/castical", 2.25, 11.2, .15, collision="box")
add("Nave", "c/castical", 4.95, 11.2, .15, collision="box")
# Sacristia: armário, mesa e o livro de batismos e óbitos sobre uma mesinha.
add("Sacristia", "s/armario_alto_090", 7.83, 11.2, collision="box")
add("Sacristia", "s/armario_alto_090", 8.79, 11.2, collision="box")
add("Sacristia", "b2/mesa", 8.5, 9.55, collision="box", sx=1 / 1.06, sy=.7 / .52)
add("Sacristia", "b2/mesa", 10.17, 10.55, collision="box", sx=.85 / 1.06, sy=.7 / .52)
add("Sacristia", "cais/interior_caderno_de_chegadas", 10.17, 10.55, .8, sx=1.4, sy=1.4)
add("Torre", "b2/lanterna", 3.6, -3.6, 2.3)

path = "Freyja/Assets/_Project/Art/Environment/Igreja180/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("c/")}), "novos")
