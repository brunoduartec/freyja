"""Gera montagem.json do túnel da mina (spec 183), no estilo rústico aprovado. Rodar na raiz do repositório.

Galeria reta de rocha escavada (Source/Blender/Tunel183Rustico), da ruína (x 0) à ilhota (x 52,2):
rampa x 0,2–3,6; corredor x 3,6–23,4; câmara do meio x 23,4–28,8; corredor x 28,8–48,6; rampa x 48,6–52,0.
Y é a largura (eixo em y 2,7, com o pequeno desvio `sway` da galeria), Z para cima.
Asset "origem/nome": r = Tunel183Rustico, t = Tunel183 (vagonete, poça, pilha de escoras).
"""
import json, math

items = []
L, AXIS = 52.2, 2.7


def add(group, asset, x, y, z=0.0, yaw=0.0, collision="none", pitch=0.0, sx=1.0, sy=1.0, sz=1.0):
    items.append(dict(group=group, asset=asset, x=round(x, 3), y=round(y, 3), z=round(z, 3), yaw=yaw,
                      pitch=pitch, sx=round(sx, 3), sy=round(sy, 3), sz=round(sz, 3), collision=collision))


# Mesmas curvas de Source/Blender/Tunel183Rustico/exportar.py.
def smooth(t): return t * t * (3 - 2 * t)
def room_factor(x): return smooth(min(1, max(0, (x - 23.0) / 1.4))) * smooth(min(1, max(0, (29.2 - x) / 1.4)))


def floor_at(x):
    if x < 3.6: return 2.0 * min(1, (3.6 - x) / 3.4)
    if x > 48.6: return 2.0 * min(1, (x - 48.6) / 3.4)
    return 0.0


def sway(x):
    edge = smooth(min(1, max(0, (x - 3.6) / 2))) * smooth(min(1, max(0, (48.6 - x) / 2)))
    return .2 * math.sin((x - 3.6) * .42) * edge * (1 - room_factor(x))


def ceiling(x):
    return floor_at(x) + 2.35 + .35 * room_factor(x) + .1 * math.sin(x * .9 + 1)


def mid(x): return AXIS + sway(x)


add("Galeria", "r/galeria_tunel", 0, AXIS)
add("Galeria", "r/galeria_tunel_colisao", 0, AXIS, collision="mesh")  # só colisão, sem render

# Escoras tortas a cada ~1,9 m, algumas quebradas ou rachadas; duas nas rampas e duas na entrada da câmara.
kinds = ["escora_torta_a", "escora_torta_b", "viga_rachada", "escora_torta_a", "escora_quebrada", "escora_torta_b"]
posts = [2.0, 50.2, 23.2, 29.0] + [4.4 + 1.9 * k for k in range(10)] + [29.9 + 1.9 * k for k in range(10)]
for n, x in enumerate(sorted(posts)):
    # Sem colisão própria: os esteios ficam junto à rocha (que já colide) e as vigas arriadas não barram a cabeça.
    add("Escoras", "r/" + kinds[n % len(kinds)], x, mid(x), floor_at(x))
    if n % 3 == 1:  # teia no canto do quadro
        side = -1 if n % 2 else 1
        add("Teias", "r/teia_canto", x + .1, mid(x) + side * .78, floor_at(x) + 2.0, 0 if side < 0 else 180)
add("Teias", "r/teia_canto", 27.0, AXIS + 2.2, 2.3, 180)
add("Teias", "r/teia_canto", 24.4, AXIS - 2.2, 2.25, 0)

# Trilhos tortos e enferrujados nos corredores, com trechos arrancados.
rails = ["trilhos_tortos_a", "trilhos_tortos_b", "trilhos_tortos_c"]
for start, gaps in ((3.8, (3, 8)), (29.0, (2, 6, 9))):
    for k in range(11):
        if k in gaps: continue
        x = start + 1.8 * k
        if x + 1.8 > 48.6: break
        add("Trilhos", "r/" + rails[k % 3], x, mid(x + .9))
add("Trilhos", "r/trilhos_tortos_b", 24.9, AXIS - 1.4, yaw=35)

# Pedras caídas e entulho (a pilha grande estreita o corredor 1).
for x, dy, yaw in ((9.8, -.75, 0), (24.6, -1.9, 70), (41.0, .7, 20)):
    add("Objetos", "r/pedras_caidas", x, mid(x) + dy, yaw=yaw, collision="mesh")
for x, dy, yaw in ((5.2, .5, 0), (16.7, -.4, 90), (26.9, 1.2, 40), (34.4, .45, 130), (45.3, -.5, 60)):
    add("Objetos", "r/entulho_pequeno", x, mid(x) + dy, yaw=yaw)

# Câmara do meio: vagonete virado, pilha de escoras de reserva e a placa grande da mineração.
add("Objetos", "t/vagonete_virado", 25.4, AXIS - 1.7, yaw=10, collision="box")
add("Objetos", "t/escoras_pilha", 27.6, AXIS - 2.0, yaw=-15, collision="box")
add("Placa", "r/placa_mina_grande", 26.1, AXIS + 1.9, collision="box")
for x, dy in ((7.0, -.25), (19.5, .2), (33.5, -.2), (44.2, .25)):
    add("Objetos", "t/poca_140", x, mid(x) + dy, .01)

# Lampiões velhos pendurados no teto (a luz vem do Assemble). Trechos escuros entre eles.
LAMPS = (5.0, 14.5, 26.1, 36.5, 47.0)
for x in LAMPS:
    add("Lampiões", "r/lampiao_mina", x, mid(x) + .3, ceiling(x) - .12)

path = "Freyja/Assets/_Project/Art/Environment/Tunel183/montagem.json"
with open(path, "w", encoding="utf-8") as handle:
    json.dump(dict(width=L, depth=5.4, instances=items,
                   lamps=[[x, round(ceiling(x) - .12 - .65, 3), round(mid(x) + .3, 3)] for x in LAMPS]),
              handle, ensure_ascii=False, indent=1)
print(len(items), "peças;", len({i["asset"] for i in items}), "assets")
