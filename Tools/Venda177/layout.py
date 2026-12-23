"""Gera montagem.json da venda do largo (spec 177). Rodar na raiz do repositório.

Coordenadas da página 14 de plantas-freyja.pdf (ver specs/arquivo/177-venda/planta.md):
X para a direita de quem olha a fachada, Y para dentro (0 = fachada), Z acima, em metros.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, m = CasaMarcal173,
g = CasaGomes176, c = peças novas desta entrega (Venda177).
Giro (yaw) em graus, anti-horário visto de cima: 0 mantém +Y para dentro; -90 leva +Y para +X;
90 leva +Y para -X; 180 leva +Y para -Y.
"""
import json
from runpy import run_path

W, D, SLOPE, WALL = 7.2, 5.4, 0.49, 2.6
RIDGE = WALL + D / 2 * SLOPE
items = []


def add(group, asset, x, y, z=0.0, yaw=0.0, collision="none", pitch=0.0, sx=1.0, sy=1.0, sz=1.0):
    items.append(dict(group=group, asset=asset, x=round(x, 3), y=round(y, 3), z=round(z, 3), yaw=yaw,
                      pitch=pitch, sx=round(sx, 3), sy=round(sy, 3), sz=round(sz, 3), collision=collision))


for ix in range(4):
    for iy in range(3):
        add("Piso", "b2/piso", ix * 1.8, iy * 1.8, collision="box")


def window(cx, cy, yaw):
    right, out = {0: ((1, 0), (0, -1)), 180: ((-1, 0), (0, 1)), -90: ((0, -1), (-1, 0)), 90: ((0, 1), (1, 0))}[yaw]
    add("Janelas", "b2/caixilho", cx, cy, .9, yaw, "box")
    add("Janelas", "b2/peitoril", cx, cy, .9, yaw)
    for name, sign in (("m/veneziana_azul_e", -1), ("m/veneziana_azul_d", 1)):
        add("Janelas", name, cx + right[0] * sign * .454 + out[0] * .074,
            cy + right[1] * sign * .454 + out[1] * .074, .9, yaw)


# Paredes: fachada com janelas em 0,9, 4,5 e 6,3 e porta em 2,7; janela na lateral esquerda em y 2,7.
for i, kind in enumerate(("parede_janela", "parede_porta", "parede_janela", "parede_janela")):
    add("Paredes", "b2/" + kind, i * 1.8, 0, collision="mesh")
    add("Paredes", "b2/parede_lisa", (i + 1) * 1.8, D, 0, 180, "mesh")
    add("Pedra", "b2/embasamento", i * 1.8, 0)
    add("Pedra", "b2/embasamento", W - i * 1.8, D, yaw=180)
    if kind == "parede_janela":
        window(i * 1.8 + .9, 0, 0)
for i in range(3):
    add("Paredes", "b2/parede_janela" if i == 1 else "b2/parede_lisa", 0, (i + 1) * 1.8, 0, -90, "mesh")
    add("Paredes", "b2/parede_lisa", W, i * 1.8, 0, 90, "mesh")
    add("Pedra", "b2/embasamento", 0, (i + 1) * 1.8, yaw=-90)
    add("Pedra", "b2/embasamento", W, i * 1.8, yaw=90)
window(0, 2.7, -90)
for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
    add("Pedra", "b2/cunhal", x, y, 0, yaw)

# Porta da loja aberta para dentro, soleira e degrau (o piso fica 0,15 m acima do lote).
add("Entrada", "b2/batente", 2.7, 0)
add("Entrada", "b2/guarnicao", 2.7, -.03)
add("Entrada", "b2/soleira", 2.7, 0)
add("Entrada", "b2/soleira", 2.7, -.42, -.14, sy=1.2)
add("Entrada", "m/folha_porta_azul", 2.22, .08, yaw=95, collision="box")

# Telhado de duas águas, cumeeira paralela à fachada sobre y 2,7.
for i in range(4):
    x0 = i * 1.8
    for row, run in enumerate((0, .9)):
        z = RIDGE - run * SLOPE - row * .035
        add("Telhado", "b2/agua", x0, D / 2 + run, z, 0)
        add("Telhado", "b2/agua", x0 + 1.8, D / 2 - run, z, 180)
    add("Telhado", "b2/cumeeira", x0, D / 2, RIDGE + .02)
add("Telhado", "g/empena_540", -.009, D / 2, WALL, -90)
add("Telhado", "g/empena_540", W + .009, D / 2, WALL, 90)

# Divisória loja–estoque em y 3,6, com o vão da porta em x 6,3.
for x0, asset in ((0, "b2/divisoria"), (1.8, "b2/divisoria"), (3.6, "b2/divisoria"), (5.4, "b2/divisoria_vao")):
    add("Divisória", asset, x0, 3.6, 0, collision="mesh")

# Loja.
add("Loja", "cais/interior_estante_125", .42, 1.15, yaw=-90, collision="box")
add("Loja", "cais/interior_estante_125", .42, 2.45, yaw=-90, collision="box")
add("Loja", "b2/mesa", 1.8, 1.4, collision="box", sx=1.13, sy=1.5)
add("Loja", "c/caixa_couves", 1.6, 1.25, .8, sx=.55, sy=.75)
add("Loja", "c/caixa_laranjas", 2.05, 1.55, .8, sx=.5, sy=.75)
add("Loja", "c/sacos_graos", 1.15, 3.1, collision="box")
add("Loja", "c/sacos_graos", 1.85, 3.1, yaw=180, collision="box", sx=.9)
add("Loja", "c/balcao_venda_210", 4.9, 2.3, collision="box", sx=2.8 / 2.18, sy=.6 / .69)
add("Loja", "cais/interior_caderno_de_chegadas", 4.3, 2.35, 1.0)
add("Loja", "c/balanca_pratos", 5.6, 2.3, 1.0)
add("Loja", "cais/interior_estante_125", 4.15, 3.35, yaw=180, collision="box")
add("Loja", "cais/interior_estante_125", 5.4, 3.35, yaw=180, collision="box")
# Barris juntos à fachada (planta y 0,3–1,5): 0,25 m para a frente, para sobrar 0,74 m até o balcão.
add("Loja", "cais/barril_baixo", 6.72, .5, collision="box")
add("Loja", "cais/barril_baixo", 6.72, 1.0, collision="box")

# Estoque.
add("Estoque", "cais/pier_caixa_de_pesca_reaproveitada", .55, 4.15, collision="box")
add("Estoque", "cais/pier_caixa_de_pesca_reaproveitada", 1.2, 4.15, collision="box")
add("Estoque", "cais/pier_caixa_de_pesca_reaproveitada", .55, 4.75, collision="box")
add("Estoque", "cais/pier_caixa_de_pesca_reaproveitada", 1.2, 4.75, collision="box")
add("Estoque", "cais/pier_caixa_de_pesca_reaproveitada", .9, 4.45, .45, 90)
add("Estoque", "b2/caixa", 2.15, 4.8, collision="box", sz=1.6)
add("Estoque", "c/estrado_carga_090", 3.45, 4.85, collision="box")
add("Estoque", "c/estrado_carga_090", 4.35, 4.85, collision="box")
add("Estoque", "c/sacos_graos", 3.45, 4.85, .13, collision="box", sx=.9)
add("Estoque", "c/caixa_tomates", 4.35, 4.85, .13, yaw=90, sx=.85)
add("Estoque", "c/latas_querosene", 5.3, 5.0, collision="box")

# Banca externa na frente, sob o toldo; lanterna na fachada.
add("Banca", "c/expositor_caixas_300", 5.4, -.65, collision="box", sx=.8)
add("Banca", "c/caixa_couves", 4.85, -.65, .74, sx=.6)
add("Banca", "c/caixa_laranjas", 5.4, -.65, .74, sx=.6)
add("Banca", "c/caixa_tomates", 5.95, -.65, .74, sx=.6)
add("Banca", "c/toldo_listrado_465", 4.6, 0, 2.5)
add("Banca", "b2/lanterna", 1.8, 0, 2.2)

recuar_divisorias = run_path("Tools/Paredes239/recuar_divisorias.py")["recuar_divisorias"]
recuar_divisorias(items, W, D)

path = "Freyja/Assets/_Project/Art/Environment/Venda177/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("c/")}), "novos")
