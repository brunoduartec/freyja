"""Exporta as peças do túnel da mina (spec 183). Todas novas, com materiais da biblioteca.

Eixo do túnel em +X; largura em Y como na página 22 (corredor em y 1,8–3,6); origem das peças
no canto (x 0, y 0) da planta. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/Tunel183/exportar.py
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a183_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/Tunel183")
SOURCE = os.path.join(ROOT, "Source/Blender/Tunel183/PecasTunel.blend")
scene.name = "Túnel 183 · peças novas"
ROCK, DARKROCK, MOSS, WOOD, DARK, IRON = ("Calcário claro", "Largo | argila tostada", "Largo | musgo sobre pedra",
                                          "Madeira castanha", "Madeira escura", "Ferro escuro")
H = 2.4


def segment():
    """Trecho de túnel de 1,8 m: piso, paredes de rocha irregular e teto (vão y 1,8–3,6, altura 2,4)."""
    parts = [box("piso", (.9, 2.7, -.15), (1.8, 2.8, .3), DARKROCK),
             box("teto", (.9, 2.7, H + .2), (1.8, 2.8, .4), ROCK)]
    for y, side in ((1.55, -1), (3.85, 1)):
        parts.append(box("parede", (.9, y, H / 2), (1.8, .5, H), ROCK))
        for i, (dx, dz, s) in enumerate(((.35, .5, .35), (1.2, 1.4, .45), (.7, 2.0, .3))):
            parts.append(box("bloco", (dx, y - side * .2, dz), (s * 1.6, .2, s), DARKROCK if i % 2 else MOSS))
    return parts


def prop_frame():
    """Escora de madeira: dois esteios encostados às paredes e a travessa sob o teto."""
    return [box("esteio", (.1, 1.9, H / 2), (.16, .16, H), DARK), box("esteio", (.1, 3.5, H / 2), (.16, .16, H), DARK),
            box("travessa", (.1, 2.7, H - .1), (.2, 1.9, .2), DARK)]


def room():
    """Sala do meio 5,4 × 5,4 (altura 2,8), com vãos de 1,8 m nos lados x 0 e x 5,4 (y 1,8–3,6)."""
    h = 2.8
    parts = [box("piso", (2.7, 2.7, -.15), (6.4, 6.4, .3), DARKROCK), box("teto", (2.7, 2.7, h + .2), (6.4, 6.4, .4), ROCK),
             box("parede_s", (2.7, -.25, h / 2), (6.4, .5, h), ROCK), box("parede_n", (2.7, 5.65, h / 2), (6.4, .5, h), ROCK)]
    for x in (-.25, 5.65):
        parts += [box("parede", (x, .9, h / 2), (.5, 1.8, h), ROCK), box("parede", (x, 4.5, h / 2), (.5, 1.8, h), ROCK),
                  box("verga", (x, 2.7, (h + H) / 2), (.5, 1.8, h - H), ROCK)]
    for x, y in ((.6, .6), (4.8, .6), (.6, 4.8), (4.8, 4.8)):
        parts.append(box("pilar", (x, y, h / 2), (.2, .2, h), DARK))
    return parts


def stairs():
    """Escada de pedra de 3,6 m: sobe 2,0 m de x 3,6 (pé) para x 0 (topo, boca escura do poço)."""
    parts = []
    for i in range(10):
        x0 = 3.6 - (i + 1) * .36
        parts.append(box("degrau", (x0 + .18, 2.7, (i + 1) * .2 / 2 - .0), (.36, 1.8, (i + 1) * .2), ROCK))
    top = 2.0 + H
    for y in (1.55, 3.85):
        parts.append(box("parede", (1.8, y, top / 2), (3.6, .5, top), ROCK))
    parts += [box("teto", (1.8, 2.7, top + .2), (3.6, 2.8, .4), ROCK),
              box("escuro", (-.1, 2.7, 2.0 + H / 2), (.2, 1.8, H), IRON)]
    return parts


def wagon():
    """Vagonete virado de lado, 1,2 × 0,8, com rodas à mostra. Origem no canto (0,0)."""
    tilt = Matrix.Rotation(math.radians(80), 4, "X")
    parts = [box("caixa", (.6, .45, .35), (1.1, .7, .6), IRON, tilt), box("borda", (.6, .8, .35), (1.15, .06, .62), DARK, tilt)]
    for x in (.25, .95):
        parts.append(cylinder("roda", (x, .05, .55), .14, .06, DARK, Matrix.Rotation(math.radians(90), 4, "X"), 10))
    return parts


def puddle(w, d):
    """Poça escura e rasa, elipse w × d. Origem no canto (0,0)."""
    obj = cylinder("poca", (w / 2, d / 2, .01), .5, .02, IRON, Matrix(), 16)
    obj.scale = (w, d, 1)
    return [obj]


def sign():
    """Placa antiga da mineração (objeto de missão): tábua 1,6 × 0,6 com letras em relevo, pregada na parede."""
    parts = [box("tabua", (.9, .2, 1.7), (1.6, .05, .6), WOOD), box("moldura", (.9, .22, 1.7), (1.7, .03, .7), DARK)]
    for i in range(7):
        parts.append(box("letra", (.3 + i * .2, .17, 1.75), (.1, .02, .22), IRON))
    parts.append(box("linha", (.9, .17, 1.52), (1.2, .02, .05), IRON))
    return parts


def props_pile():
    """Escoras de reserva empilhadas junto à parede, 1,0 × 0,4."""
    return [cylinder("tora", (.5, .1 + (i % 2) * .2, .09 + (i // 2) * .17), .09, 1.0, DARK,
                     Matrix.Rotation(math.radians(90), 4, "Y"), 8) for i in range(5)]


def rails():
    """Trilhos de 1,8 m com três dormentes, centrados em y 2,7."""
    parts = [box("dormente", (x, 2.7, .03), (.18, 1.2, .06), DARK) for x in (.3, .9, 1.5)]
    parts += [box("trilho", (.9, y, .1), (1.8, .05, .08), IRON) for y in (2.4, 3.0)]
    return parts


def hatch():
    """Alçapão da ilhota: borda de pedra 2,4 × 1,8, boca escura 1,6 × 1,0 e tampa de madeira aberta.
    Origem no centro da boca."""
    parts = [box("borda_n", (0, .7, .12), (2.4, .4, .24), ROCK), box("borda_s", (0, -.7, .12), (2.4, .4, .24), ROCK),
             box("borda_o", (-1.0, 0, .12), (.4, 1.0, .24), ROCK), box("borda_l", (1.0, 0, .12), (.4, 1.0, .24), ROCK),
             box("escuro", (0, 0, -.3), (1.6, 1.0, .6), IRON),
             box("tampa", (0, .95, .65), (1.5, .08, 1.0), WOOD, Matrix.Rotation(math.radians(-15), 4, "X")),
             box("degrau", (0, -.25, -.1), (1.4, .3, .1), DARKROCK)]
    return parts


def ruin_mouth():
    """Boca da mina na ruína (substitui a contenção com porta): moldura de pedra 1,8 × 2,8 com vão
    de 1,0 × 2,1 e o escuro do poço atrás; tábuas arrancadas no chão. Origem no canto (0,0), frente em −Y."""
    parts = [box("ombreira", (.2, .15, 1.4), (.4, .3, 2.8), ROCK), box("ombreira", (1.6, .15, 1.4), (.4, .3, 2.8), ROCK),
             box("verga", (.9, .15, 2.45), (1.0, .3, .7), ROCK), box("escuro", (.9, .45, 1.05), (1.0, .3, 2.1), IRON)]
    for i, (x, turn) in enumerate(((.5, 8), (1.0, -12), (1.45, 4))):
        parts.append(box("tabua", (x, -.45 - i * .12, .03), (.18, .9, .04), WOOD, Matrix.Rotation(math.radians(turn), 4, "Z")))
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export(slug, parts) for slug, parts in (
    ("segmento_tunel_180", segment()), ("escora_tunel", prop_frame()), ("sala_540", room()), ("escada_360", stairs()),
    ("vagonete_virado", wagon()), ("poca_140", puddle(1.4, 1.2)), ("placa_mineracao", sign()),
    ("escoras_pilha", props_pile()), ("trilhos_180", rails()), ("alcapao_ilhota", hatch()), ("boca_mina_ruina", ruin_mouth()))]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions])
