"""Exporta só as peças da casa dos Seixas que o Unity ainda não tem (spec 193).

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/CasaSeixas193/exportar.py
Convenção: frente para -Y; peças de parede com as costas em Y = 0; base em Z = 0.
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a193_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/CasaSeixas193")
SOURCE = os.path.join(ROOT, "Source/Blender/CasaSeixas193/PecasCasaSeixas.blend")
scene.name = "Casa Seixas 193 · peças novas"
WOOD, DARK, IRON, OLIVE = "Madeira castanha", "Madeira escura", "Ferro escuro", "Madeira oliva"
PAPER, BLUE, GREEN, LINEN = "Interiores 152 | papel cru", "Interiores 152 | pano azul", "Interiores 152 | cerâmica verde", "Interiores 152 | tecido cru"
CLAY, CHINA = "Interiores 152 | barro", "Interiores 152 | louça clara"
RX = lambda a: Matrix.Rotation(math.radians(a), 4, "X")
RY = lambda a: Matrix.Rotation(math.radians(a), 4, "Y")
RZ = lambda a: Matrix.Rotation(math.radians(a), 4, "Z")


SLATE = "Interiores 152 | ardósia"


def gutter_map():
    """Mapa das calhas da vila, 1,1 × 0,05 × 0,85: quadro de madeira com papel cru, as ruas e as casas em traço,
    o percurso das calhas em azul, pontos marcados com alfinetes vermelhos de barro e uma lista presa ao canto.
    Costas em Y = 0, base em Z = 0 (pendurar a 0,95 m). Objeto de missão."""
    parts = [box("moldura", (0, -.015, .425), (1.1, .03, .85), DARK),
             box("papel", (0, -.032, .425), (1.02, .006, .77), PAPER)]
    for x0, z0, w, h in ((-.38, .55, .22, .14), (-.05, .58, .18, .12), (.28, .52, .2, .16), (-.3, .2, .2, .14), (.1, .22, .24, .12), (.38, .25, .14, .12)):
        parts.append(box("casa", (x0, -.036, z0), (w, .003, h), CLAY))
    parts += [box("rua_h", (0, -.036, .4), (.98, .003, .03), LINEN), box("rua_v", (-.15, -.036, .42), (.03, .003, .72), LINEN)]
    for x0, z0, w, h in ((-.38, .64, .26, .012), (-.05, .66, .22, .012), (.28, .62, .24, .012), (.15, .45, .012, .34), (-.38, .3, .012, .2), (.1, .3, .3, .012)):
        parts.append(box("calha", (x0, -.038, z0), (w, .003, h), BLUE))
    for x0, z0 in ((-.25, .64), (.4, .62), (.1, .3), (-.38, .38)):
        parts.append(cylinder("alfinete", (x0, -.045, z0), .014, .02, CLAY, RX(90), 8))
    parts.append(box("lista", (.42, -.04, .74), (.14, .004, .18), PAPER, RY(6)))
    return parts


def noise_table():
    """Mesinha com o caderninho de barulhos de Osvaldo, 0,55 × 0,42 × 0,85: tampo sobre quatro pés, caderninho
    aberto com lápis, lamparina e caneca; gaveta embaixo. Costas em Y = 0. Objeto de missão."""
    parts = [box("tampo", (0, -.21, .7), (.55, .42, .03), WOOD), box("gaveta", (0, -.21, .62), (.47, .36, .1), DARK),
             box("puxador", (0, -.4, .62), (.06, .015, .02), IRON)]
    for x in (-.24, .24):
        for y in (-.04, -.38):
            parts.append(box("pe", (x, y, .34), (.035, .035, .68), WOOD))
    parts += [box("caderninho_e", (-.06, -.24, .72), (.12, .17, .01), PAPER, RY(4)),
              box("caderninho_d", (.06, -.24, .72), (.12, .17, .01), PAPER, RY(-4)),
              box("capa", (0, -.24, .713), (.25, .18, .006), "Interiores 152 | pano azul"),
              box("lapis", (.04, -.3, .73), (.13, .01, .01), OLIVE, RZ(25)),
              cylinder("lamparina", (.19, -.12, .75), .04, .08, CLAY, Matrix(), 8),
              cylinder("caneca", (-.19, -.12, .76), .035, .09, GREEN, Matrix(), 8)]
    return parts


def chest():
    """Baú de madeira, 0,9 × 0,48 × 0,52: caixa com tampa abaulada, cintas e fechadura de ferro. Costas em Y = 0."""
    parts = [box("caixa", (0, -.24, .2), (.9, .48, .4), WOOD), box("tampa", (0, -.24, .43), (.92, .5, .07), DARK),
             box("topo", (0, -.24, .48), (.86, .4, .04), DARK)]
    for x in (-.3, .3):
        parts.append(box("cinta", (x, -.24, .26), (.04, .5, .5), IRON))
    parts += [box("fechadura", (0, -.495, .33), (.08, .02, .1), IRON), box("base", (0, -.24, .02), (.94, .5, .04), DARK)]
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export("cesto_ovos", library_meshes("Interior | cesto de ovos"))]
done += [export("mapa_calhas", gutter_map()), export("mesinha_caderninho", noise_table()), export("bau", chest())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [round(v, 2) for v in obj.location],
          [m.name for m in obj.data.materials])
