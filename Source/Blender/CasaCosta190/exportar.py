"""Exporta só as peças da casa das Costa que o Unity ainda não tem (spec 190).

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/CasaCosta190/exportar.py
Convenção: frente para -Y; peças de parede com as costas em Y = 0; base em Z = 0.
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a190_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/CasaCosta190")
SOURCE = os.path.join(ROOT, "Source/Blender/CasaCosta190/PecasCasaCosta.blend")
scene.name = "Casa Costa 190 · peças novas"
WOOD, DARK, IRON = "Madeira castanha", "Madeira escura", "Ferro escuro"
PAPER, BLUE, GREEN, LINEN = "Interiores 152 | papel cru", "Interiores 152 | pano azul", "Interiores 152 | cerâmica verde", "Interiores 152 | tecido cru"
RX = lambda a: Matrix.Rotation(math.radians(a), 4, "X")
RY = lambda a: Matrix.Rotation(math.radians(a), 4, "Y")
RZ = lambda a: Matrix.Rotation(math.radians(a), 4, "Z")


GLASS = "Interiores 152 | cerâmica verde"


def nursing_cabinet():
    """Armário de enfermagem, 1,45 × 0,45 × 1,7: móvel de madeira escura com portas de vidro esverdeado,
    prateleiras de frascos, gavetas embaixo e uma cruz de pano na cornija. Costas em Y = 0. Objeto de missão."""
    parts = [box("corpo", (0, -.225, .85), (1.45, .45, 1.7), DARK),
             box("fundo", (0, -.03, .95), (1.33, .02, 1.3), LINEN)]
    for x in (-.36, .36):
        parts.append(box("vidro", (x, -.452, 1.15), (.6, .01, .95), GLASS))
        parts.append(box("puxador", (x + (.26 if x < 0 else -.26), -.47, 1.0), (.02, .03, .1), IRON))
    for z in (.82, 1.15, 1.48):
        parts.append(box("prateleira", (0, -.24, z), (1.35, .36, .02), WOOD))
        for k in range(7):
            x = -.58 + k * .19
            parts.append(cylinder("frasco", (x, -.24, z + .07), .04, .12 + (k % 3) * .03, (PAPER, GLASS, BLUE)[k % 3], Matrix(), 8))
    for x in (-.36, .36):
        parts.append(box("gaveta", (x, -.452, .4), (.62, .01, .3), WOOD))
        parts.append(box("puxador_g", (x, -.47, .4), (.12, .03, .025), IRON))
    parts += [box("cruz_v", (0, -.46, 1.62), (.05, .01, .14), LINEN), box("cruz_h", (0, -.46, 1.62), (.14, .01, .05), LINEN)]
    return parts


def flask_bench():
    """Bancada com frascos, 1,15 × 0,48 × 0,95: tampo de madeira sobre pés, almofariz, frascos e o frasco
    rotulado "Helena" à frente, com etiqueta de papel. Costas em Y = 0. Objeto de missão."""
    parts = [box("tampo", (0, -.24, .78), (1.15, .48, .04), WOOD),
             box("prateleira", (0, -.24, .22), (1.05, .42, .025), WOOD)]
    for x in (-.53, .53):
        for y in (-.04, -.44):
            parts.append(box("pe", (x, y, .39), (.04, .04, .78), WOOD))
    for k, (x, mat, h) in enumerate(((-.42, GLASS, .2), (-.3, BLUE, .14), (-.2, GLASS, .24), (.3, PAPER, .12), (.42, GLASS, .18))):
        parts.append(cylinder("frasco", (x, -.12, .8 + h / 2), .04, h, mat, Matrix(), 8))
    parts += [cylinder("helena", (.05, -.33, .89), .055, .18, GLASS, Matrix(), 10),
              box("rotulo", (.05, -.387, .9), (.07, .004, .06), PAPER),
              cylinder("rolha", (.05, -.33, 1.0), .03, .04, WOOD, Matrix(), 8),
              cylinder("almofariz", (-.12, -.2, .84), .07, .08, PAPER, Matrix(), 10),
              box("caixa_baixo", (-.25, -.24, .3), (.4, .3, .14), WOOD),
              box("panos", (.3, -.24, .27), (.35, .3, .07), LINEN)]
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export(n, library_meshes("Interior | " + lib)) for n, lib in (
    ("caixa_reparo_luminarias", "caixa de reparo de luminárias"), ("maleta_atendimento", "maleta de atendimento"),
    ("bandeja_ferragens", "bandeja de ferragens"), ("caixa_pecas_calha", "caixa de peças de calha"))]
done += [export("armario_enfermagem", nursing_cabinet()), export("bancada_frascos", flask_bench())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [round(v, 2) for v in obj.location],
          [m.name for m in obj.data.materials])
