"""Gera montagem.json do armazém (spec 172). Rodar na raiz do repositório.

Coordenadas: X para leste, Y para o norte (porta "rua"), Z acima, em metros.
Y=0 é a porta "píer". É a página 18 de plantas-freyja.pdf girada 180°.
Asset "origem/nome": b2 = B2Modular158, cais = CaisModular171, a = peças novas.
"""
import json

W, D, SLOPE = 9.0, 7.2, 0.49
RIDGE = 2.6 + W / 2 * SLOPE
items = []


def add(group, asset, x, y, z=0.0, yaw=0.0, collision="none", pitch=0.0, scale=1.0):
    items.append(dict(group=group, asset=asset, x=round(x, 3), y=round(y, 3), z=round(z, 3),
                      yaw=yaw, pitch=pitch, scale=scale, collision=collision))


for ix in range(5):
    for iy in range(4):
        add("Piso", "b2/piso", ix * 1.8, iy * 1.8, collision="box")

# Paredes de 9 m: 1,8 + 0,9 + vão de carga 3,6 + 0,9 + 1,8.
for kind, x0, width in (("end", 0, 1.8), ("b090", 1.8, .9), ("gate", 2.7, 3.6), ("b090", 6.3, .9), ("end", 7.2, 1.8)):
    for side in ("S", "N"):
        asset = {"b090": "a/parede_lisa_090", "gate": "a/painel_vao_carga_360",
                 "end": "b2/parede_janela" if side == "N" else "b2/parede_lisa"}[kind]
        if side == "S":
            add("Paredes", asset, x0, 0, collision="mesh")
        else:
            add("Paredes", asset, x0 + width, D, yaw=180, collision="mesh")

# Paredes de 7,2 m, com as janelas da planta.
for iy in range(4):
    y0 = iy * 1.8
    add("Paredes", "b2/parede_janela" if iy == 1 else "b2/parede_lisa", 0, y0 + 1.8, yaw=-90, collision="mesh")
    add("Paredes", "b2/parede_janela" if iy in (1, 2) else "b2/parede_lisa", W, y0, yaw=90, collision="mesh")


def window(cx, cy, yaw):
    # Deslocamentos das portadas em coordenadas do painel, como na biblioteca.
    right, out = {0: ((1, 0), (0, -1)), 180: ((-1, 0), (0, 1)), -90: ((0, -1), (-1, 0)), 90: ((0, 1), (1, 0))}[yaw]
    add("Janelas", "b2/caixilho", cx, cy, .9, yaw, "box")
    add("Janelas", "b2/peitoril", cx, cy, .9, yaw)
    for name, sign in (("b2/portada_e", -1), ("b2/portada_d", 1)):
        add("Janelas", name, cx + right[0] * sign * .454 + out[0] * .074,
            cy + right[1] * sign * .454 + out[1] * .074, .9, yaw)


window(.9, D, 180)
window(8.1, D, 180)
window(0, 2.7, -90)
window(W, 2.7, 90)
window(W, 4.5, 90)

for x, y, yaw in ((0, 0, 0), (W, 0, 90), (W, D, 180), (0, D, -90)):
    add("Pedra", "b2/cunhal", x, y, yaw=yaw)
for i in range(5):
    add("Pedra", "b2/embasamento", i * 1.8, 0)
    add("Pedra", "b2/embasamento", W - i * 1.8, D, yaw=180)
for i in range(4):
    add("Pedra", "b2/embasamento", 0, (i + 1) * 1.8, yaw=-90)
    add("Pedra", "b2/embasamento", W, i * 1.8, yaw=90)

# Portões abertos para dentro, como na planta.
add("Portas", "a/guarnicao_carga_228", 4.5, 0)
add("Portas", "a/guarnicao_carga_228", 4.5, D, yaw=180)
add("Portas", "a/portao_carga_e", 3.36, .045, yaw=95, collision="box")
add("Portas", "a/portao_carga_d", 5.64, .045, yaw=-95, collision="box")
add("Portas", "a/portao_carga_e", 5.64, D - .045, yaw=275, collision="box")
add("Portas", "a/portao_carga_d", 3.36, D - .045, yaw=85, collision="box")

# Três fiadas da água por lado; cada fiada inferior passa por baixo da superior.
for i in range(4):
    y0 = i * 1.8
    for row, run in enumerate((0, 1.37, 2.74)):
        z = RIDGE - run * SLOPE - row * .035
        add("Telhado", "b2/agua", W / 2 - run, y0, z, 90)
        add("Telhado", "b2/agua", W / 2 + run, y0 + 1.8, z, -90)
    add("Telhado", "b2/cumeeira", W / 2, y0, RIDGE + .02, 90)
add("Telhado", "a/empena_900", 4.5, -.009, 2.6)
add("Telhado", "a/empena_900", 4.5, D + .009, 2.6, 180)
add("Telhado", "b2/chamine", 1.7, 5.6, RIDGE - 2.8 * SLOPE + .02)

# Fachada do cais, conforme a imagem.
add("Fachada", "b2/lanterna", 2.75, -.1, 1.9)
add("Fachada", "cais/pier_corda_enrolada_reaproveitada", 2.75, -.07, 1.3, pitch=90)
add("Fachada", "cais/pier_caixa_de_pesca_reaproveitada", 1.55, -.45, -.02, collision="box", scale=1.12)
add("Fachada", "cais/pier_caixa_de_pesca_reaproveitada", 1.57, -.45, .48, collision="box", scale=.76)
add("Fachada", "cais/barril_baixo", 2.25, -.45, -.02, collision="box")

# Registro (sudoeste).
add("Registro", "cais/interior_mesa_de_registro_105", 1.7, .5, collision="box")
add("Registro", "b2/mesa", 2.76, .5, collision="box")
add("Registro", "cais/interior_caderno_de_chegadas", 1.85, .5, .8)
add("Registro", "b2/cadeira", 2.2, 1.2, yaw=180, collision="box")
add("Registro", "b2/papeis", .65, .202, 1.45, yaw=180, pitch=90)

# Reparo (sudeste).
add("Reparo", "b2/mesa", 8.52, .75, yaw=90, collision="box")
add("Reparo", "b2/mesa", 8.52, 1.82, yaw=90, collision="box")
add("Reparo", "cais/interior_estante_125", 7.3, .43, yaw=180, collision="box")
add("Reparo", "b2/caixa", 6.15, .43, collision="box")
add("Reparo", "a/cavalete_oficina_105", 7.15, 2.25, collision="box")
add("Reparo", "a/motor_de_popa", 7.15, 2.25, .88)

# Carga (nordeste).
for x, y in ((7.65, 6.7), (8.35, 6.7), (7.65, 6.1), (8.35, 6.1)):
    add("Carga", "cais/pier_caixa_de_pesca_reaproveitada", x, y, collision="box")
add("Carga", "b2/caixa", 8.0, 6.4, .45, collision="box")
add("Carga", "b2/mesa", 6.3, 6.5, collision="box")
add("Carga", "b2/balanca", 6.3, 6.5, .8, scale=1.3)
add("Carga", "b2/papeis", 8.798, 5.35, 1.45, yaw=-90, pitch=90)

# Pescado (noroeste).
add("Pescado", "cais/interior_mesa_de_triagem_140", 1.95, 5.9, collision="box")
add("Pescado", "b2/pia", .52, 6.38, yaw=-90, collision="box")
add("Pescado", "cais/pier_caixa_de_pesca_reaproveitada", 2.7, 6.72, collision="box")
add("Pescado", "cais/pier_caixa_de_pesca_reaproveitada", 2.7, 6.72, .45, collision="box")
add("Pescado", "cais/interior_suporte_de_rede", .24, 3.6, yaw=90, collision="box")

path = "Freyja/Assets/_Project/Art/Environment/ArmazemModular172/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets;",
      len({i["asset"] for i in items if i["asset"].startswith("a/")}), "novos")
