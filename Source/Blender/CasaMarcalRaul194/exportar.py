"""Exporta só as peças da casa de Raul e Nina Marçal que o Unity ainda não tem (spec 194).

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/CasaMarcalRaul194/exportar.py
Convenção: frente para -Y; peças de parede com as costas em Y = 0; base em Z = 0.
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a194_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/CasaMarcalRaul194")
SOURCE = os.path.join(ROOT, "Source/Blender/CasaMarcalRaul194/PecasCasaMarcalRaul.blend")
scene.name = "Casa Marçal (Raul) 194 · peças novas"
WOOD, DARK, IRON, OLIVE = "Madeira castanha", "Madeira escura", "Ferro escuro", "Madeira oliva"
PAPER, BLUE, GREEN, LINEN = "Interiores 152 | papel cru", "Interiores 152 | pano azul", "Interiores 152 | cerâmica verde", "Interiores 152 | tecido cru"
CLAY, CHINA = "Interiores 152 | barro", "Interiores 152 | louça clara"
RX = lambda a: Matrix.Rotation(math.radians(a), 4, "X")
RY = lambda a: Matrix.Rotation(math.radians(a), 4, "Y")
RZ = lambda a: Matrix.Rotation(math.radians(a), 4, "Z")




def locked_box():
    """Caixa com cadeado de Nina, 0,6 × 0,42 × 0,36: caixote de tábuas com tampa, cantoneiras e um cadeado de
    ferro na frente. Costas em Y = 0. Objeto de missão."""
    parts = [box("caixa", (0, -.21, .16), (.6, .42, .32), DARK), box("tampa", (0, -.21, .34), (.62, .44, .04), WOOD)]
    for z in (.08, .22):
        parts.append(box("tabua", (0, -.422, z), (.58, .006, .01), WOOD))
    for x in (-.29, .29):
        for y in (-.01, -.41):
            parts.append(box("cantoneira", (x, y, .18), (.04, .04, .34), IRON))
    parts += [box("aldrava", (0, -.43, .3), (.06, .012, .08), IRON),
              box("cadeado", (0, -.445, .25), (.07, .025, .06), "Ferro escuro"),
              cylinder("argola", (0, -.445, .29), .025, .012, IRON, RX(90), 8)]
    return parts


def overalls_stool():
    """Banquinho com o macacão de trabalho de Raul dobrado em cima e uma perna caída, 0,36 × 0,34 × 0,62.
    Origem no centro da base."""
    parts = [box("assento", (0, 0, .42), (.34, .32, .03), WOOD)]
    for x in (-.14, .14):
        for y in (-.12, .12):
            parts.append(box("pe", (x, y, .2), (.03, .03, .4), WOOD))
    parts += [box("macacao", (0, 0, .48), (.3, .26, .09), BLUE),
              box("perna", (.04, -.15, .3), (.12, .04, .36), BLUE, RX(-8)),
              box("bolso", (0, -.13, .5), (.1, .006, .06), LINEN),
              box("botas_e", (-.07, -.05, .06), (.09, .22, .12), DARK),
              box("botas_d", (.07, -.02, .06), (.09, .22, .12), DARK, RZ(8))]
    return parts


def clothes_rack():
    """Varal de chão da varanda, 1,4 × 0,4 × 1,5: dois cavaletes de madeira, três fios e roupas penduradas
    (camisa, pano de prato, calça). Origem no centro da base; corre ao longo de X."""
    parts = []
    for x in (-.68, .68):
        parts += [box("pe_a", (x, -.13, .72), (.04, .04, 1.48), WOOD, RX(10)),
                  box("pe_b", (x, .13, .72), (.04, .04, 1.48), WOOD, RX(-10)),
                  box("travessa", (x, 0, .3), (.03, .26, .03), WOOD)]
    for y in (-.06, 0, .06):
        parts.append(box("fio", (0, y, 1.44), (1.36, .006, .006), LINEN))
    parts += [box("camisa", (-.35, -.06, 1.18), (.42, .01, .5), BLUE),
              box("pano", (.08, 0, 1.24), (.3, .01, .36), PAPER),
              box("calca", (.42, .06, 1.08), (.3, .01, .7), OLIVE)]
    for x in (-.5, -.2, .0, .16, .32, .52):
        parts.append(box("prendedor", (x, -.03 if x < 0 else .03, 1.45), (.015, .02, .05), WOOD))
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export("caixa_cadeado", locked_box()), export("banquinho_macacao", overalls_stool()), export("varal", clothes_rack())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [round(v, 2) for v in obj.location],
          [m.name for m in obj.data.materials])
