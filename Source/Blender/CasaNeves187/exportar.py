"""Exporta só as peças da casa dos Neves que o Unity ainda não tem (spec 187).

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/CasaNeves187/exportar.py
Convenção: frente para -Y; peças de parede com as costas em Y = 0; base em Z = 0.
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a187_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/CasaNeves187")
SOURCE = os.path.join(ROOT, "Source/Blender/CasaNeves187/PecasCasaNeves.blend")
scene.name = "Casa Neves 187 · peças novas"
WOOD, DARK, IRON = "Madeira castanha", "Madeira escura", "Ferro escuro"
PAPER, BLUE, GREEN, LINEN = "Interiores 152 | papel cru", "Interiores 152 | pano azul", "Interiores 152 | cerâmica verde", "Interiores 152 | tecido cru"


def radio():
    """Rádio de válvulas de mesa, 0,36 × 0,2 × 0,26: caixa de madeira, tela de pano, mostrador e dois botões."""
    parts = [box("caixa", (0, 0, .13), (.36, .2, .26), WOOD),
             box("topo", (0, 0, .265), (.34, .18, .02), DARK),
             box("tela", (-.06, -.101, .14), (.18, .006, .16), LINEN),
             box("mostrador", (.11, -.101, .18), (.09, .006, .06), PAPER)]
    for x in (.08, .14):
        parts.append(cylinder("botao", (x, -.11, .08), .018, .02, DARK, Matrix.Rotation(math.radians(90), 4, "X")))
    return parts


def hoes():
    """Duas enxadas encostadas na parede (costas em Y = 0): cabos de 1,3 m inclinados e lâminas de ferro no chão."""
    parts = []
    for x, lean in ((-.12, 14), (.14, 11)):
        tilt = Matrix.Rotation(math.radians(-lean), 4, "X")
        y = -.05 - .65 * math.sin(math.radians(lean))
        parts.append(cylinder("cabo", (x, y + .05, .66), .018, 1.32, WOOD, tilt, 8))
        parts.append(box("lamina", (x, -.06 - 1.28 * math.sin(math.radians(lean)) + .06, .06), (.2, .02, .14), IRON,
                         Matrix.Rotation(math.radians(-70), 4, "X")))
    return parts


def slippers():
    """Par de chinelos, 0,26 × 0,27: solas de madeira e tiras de pano azul. Bico para -Y."""
    parts = []
    for x, turn in ((-.065, 6), (.07, -9)):
        spin = Matrix.Rotation(math.radians(turn), 4, "Z")
        parts.append(box("sola", (x, 0, .012), (.1, .26, .024), DARK, spin))
        parts.append(box("tira", (x, -.05, .035), (.11, .07, .025), BLUE, spin))
    return parts


def hidden_tin():
    """Lata de biscoitos escondida sob uma tábua solta do assoalho: lata verde de 0,24 × 0,17 × 0,11
    e a tábua levantada ao lado. Origem no centro da base."""
    return [box("lata", (0, 0, .05), (.24, .17, .1), GREEN),
            box("tampa", (0, 0, .105), (.25, .18, .012), IRON),
            box("tabua", (.2, .02, .03), (.11, .62, .022), WOOD, Matrix.Rotation(math.radians(9), 4, "Y"))]


def almanac():
    """Almanaque do lavrador, 0,16 × 0,22, sobre outro mais velho. Origem no centro da base."""
    return [box("velho", (.01, .01, .006), (.16, .22, .012), PAPER, Matrix.Rotation(math.radians(8), 4, "Z")),
            box("almanaque", (0, 0, .019), (.16, .22, .014), PAPER),
            box("faixa", (0, -.04, .027), (.16, .05, .003), GREEN)]


os.makedirs(OUT, exist_ok=True)
done = [export("caixa_sementes", library_meshes("Interior | caixa de sementes"))]
done += [export("radio", radio()), export("enxadas", hoes()), export("chinelos", slippers()),
         export("lata_escondida", hidden_tin()), export("almanaque", almanac())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [round(v, 2) for v in obj.location],
          [m.name for m in obj.data.materials])
