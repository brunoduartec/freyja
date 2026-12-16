"""Gera montagem.json da ruína da entrada da mina (spec 179). Rodar na raiz do repositório.

Coordenadas da página 21 de plantas-freyja.pdf (ver specs/arquivo/179-ruina-mina/planta.md):
X para a direita de quem olha a fachada, Y para dentro (0 = fachada), Z acima, em metros.
c = peças desta entrega (Ruina179). Muros nos eixos da planta (origem no início, crescem em +X; giro 90 → +Y).
Giro das outras peças: 0 deixa a frente para -Y (fachada).
"""
import json

W, D = 7.2, 5.4
items = []


def add(group, asset, x, y, z=0.0, yaw=0.0, collision="none", pitch=0.0, sx=1.0, sy=1.0, sz=1.0):
    items.append(dict(group=group, asset=asset, x=round(x, 3), y=round(y, 3), z=round(z, 3), yaw=yaw,
                      pitch=pitch, sx=round(sx, 3), sy=round(sy, 3), sz=round(sz, 3), collision=collision))


# Muros de 1 a 2 m, sem telhado; vão de 1,5 m na fachada (x 2,5–4,0); canto do fundo à direita aberto.
add("Muros", "c/muro_250", 0, 0, collision="mesh")
add("Muros", "c/muro_320", 4.0, 0, collision="mesh")
add("Muros", "c/muro_540", 0, 0, yaw=90, collision="mesh")
add("Muros", "c/muro_520", 0, D, collision="mesh")
add("Muros", "c/muro_300", W, 0, yaw=90, collision="mesh")

# Dentro.
add("Ruína", "c/lareira_caida", .5, 2.7, collision="box")
add("Ruína", "c/bancada_mineracao", 3.15, 4.2, collision="box")
add("Ruína", "c/painel_ferramentas", 2.2, D - .225, 1.15)
add("Ruína", "c/entulho", 5.2, 1.65, collision="box")

# Porta pregada da mina no canto do fundo (x 5,5–7,0), barrada e sem interação.
# Spec 183: a porta pregada foi arrancada; a boca da mina leva ao túnel até a ilhota (passagem com escurecimento).
add("Mina", "t/boca_mina_ruina", 5.4, 5.0, collision="mesh")

path = "Freyja/Assets/_Project/Art/Environment/Ruina179/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=W, depth=D, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets")
