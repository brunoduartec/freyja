"""Gera montagem.json do túnel da mina (spec 183). Rodar na raiz do repositório.

Página 22 de plantas-freyja.pdf, esticada para a distância real ruína → ilhota na v3 (~52 m):
X ao longo do túnel (0 = alto da descida na ruína), Y a largura (corredor em y 1,8–3,6), Z acima.
Descida x 0–3,6; túnel 1 x 3,6–23,4 (11 trechos); sala do meio x 23,4–28,8; túnel 2 x 28,8–48,6;
subida x 48,6–52,2. Objetos nas posições da planta, com os túneis esticados 2,2 vezes.
Asset "origem/nome": b2 = B2Modular158, t = Tunel183.
"""
import json

items = []
L = 52.2


def add(group, asset, x, y, z=0.0, yaw=0.0, collision="none", pitch=0.0, sx=1.0, sy=1.0, sz=1.0):
    items.append(dict(group=group, asset=asset, x=round(x, 3), y=round(y, 3), z=round(z, 3), yaw=yaw,
                      pitch=pitch, sx=round(sx, 3), sy=round(sy, 3), sz=round(sz, 3), collision=collision))


def stretch(px):
    """Posição x da planta → túnel real (túneis de 9 m esticados para 19,8 m)."""
    if px <= 12.6:
        return 3.6 + (px - 3.6) * 2.2
    return 28.8 + (px - 18.0) * 2.2


add("Escadas", "t/escada_360", 0, 0, collision="mesh")
add("Escadas", "t/escada_360", L, 5.4, yaw=180, collision="mesh")
for k in range(11):
    for x0 in (3.6, 28.8):
        x = x0 + k * 1.8
        add("Túnel", "t/segmento_tunel_180", x, 0, collision="mesh")
        if k % 2 == 1:
            add("Escoras", "t/escora_tunel", x, 0)
add("Sala", "t/sala_540", 23.4, 0, collision="mesh")

# Lampiões nas paredes do corredor (a luz vem do Assemble) e na sala.
for x in (6.3, 13.5, 20.7, 31.5, 38.7, 45.9):
    add("Luz", "b2/lanterna", x, 1.8, 1.7, 180)
add("Luz", "b2/lanterna", 26.1, 5.4, 1.9, 0)

# Objetos da página 22.
add("Objetos", "t/vagonete_virado", stretch(6.5), 1.85, collision="box", sy=.75)  # 0,8 m de largura, como na planta
add("Objetos", "t/poca_140", stretch(9.4), 2.0)
add("Objetos", "t/placa_mineracao", 24.3, 5.2)
add("Objetos", "t/escoras_pilha", 23.4 + (15.0 - 12.6), .05, collision="box")
for k in range(6):
    add("Objetos", "t/trilhos_180", stretch(19.0) + k * 1.8, 0)
add("Objetos", "t/poca_140", stretch(21.5), 1.95, sx=1.6 / 1.4, sy=1.3 / 1.2)

path = "Freyja/Assets/_Project/Art/Environment/Tunel183/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=L, depth=5.4, instances=items), handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets")
