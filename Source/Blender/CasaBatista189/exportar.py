"""Exporta só as peças da casa dos Batista que o Unity ainda não tem (spec 189).

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/CasaBatista189/exportar.py
Convenção: frente para -Y; peças de parede com as costas em Y = 0; base em Z = 0.
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a189_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/CasaBatista189")
SOURCE = os.path.join(ROOT, "Source/Blender/CasaBatista189/PecasCasaBatista.blend")
scene.name = "Casa Batista 189 · peças novas"
WOOD, DARK, IRON = "Madeira castanha", "Madeira escura", "Ferro escuro"
PAPER, BLUE, GREEN, LINEN = "Interiores 152 | papel cru", "Interiores 152 | pano azul", "Interiores 152 | cerâmica verde", "Interiores 152 | tecido cru"
RX = lambda a: Matrix.Rotation(math.radians(a), 4, "X")
RY = lambda a: Matrix.Rotation(math.radians(a), 4, "Y")
RZ = lambda a: Matrix.Rotation(math.radians(a), 4, "Z")


def sewing_machine():
    """Máquina de costura de pedal, 0,95 × 0,48 × 1,05: mesa de madeira, pés de ferro com pedal,
    cabeça preta da máquina e o volante. Costas em Y = 0 (fica encostada na parede)."""
    parts = [box("tampo", (0, -.24, .76), (.95, .48, .04), WOOD),
             box("gaveta", (.3, -.24, .69), (.3, .44, .1), WOOD)]
    for x in (-.42, .42):
        parts.append(box("pe", (x, -.24, .37), (.04, .42, .74), IRON))
        parts.append(box("sapata", (x, -.24, .02), (.08, .46, .04), IRON))
    parts += [box("pedal", (0, -.3, .1), (.5, .26, .025), IRON, RX(-12)),
              box("travessa", (0, -.24, .16), (.84, .03, .03), IRON),
              cylinder("roda", (.36, -.24, .32), .17, .025, IRON, RY(90)),
              box("base_maquina", (-.05, -.26, .8), (.42, .18, .04), DARK),
              box("coluna", (.12, -.26, .92), (.08, .12, .22), DARK),
              box("braco", (-.04, -.26, 1.0), (.4, .1, .08), DARK),
              box("cabeca", (-.21, -.26, .92), (.07, .09, .2), DARK),
              cylinder("volante", (.18, -.26, .98), .055, .03, IRON, RY(90)),
              cylinder("carretel", (-.02, -.26, 1.07), .015, .04, BLUE, Matrix(), 8),
              box("pano", (-.25, -.3, .785), (.3, .26, .01), BLUE, RZ(-8))]
    return parts


def dress_form():
    """Manequim de costura, 0,42 × 0,32 × 1,55: busto de pano cru sobre haste e tripé de madeira.
    Origem no centro da base."""
    parts = [cylinder("haste", (0, 0, .5), .022, .9, WOOD, Matrix(), 8),
             cylinder("cintura", (0, 0, 1.05), .13, .14, LINEN, Matrix(), 12),
             cylinder("busto", (0, 0, 1.25), .17, .28, LINEN, Matrix(), 12),
             cylinder("ombros", (0, 0, 1.42), .14, .06, LINEN, Matrix(), 12),
             cylinder("pescoco", (0, 0, 1.49), .035, .1, WOOD, Matrix(), 8),
             box("fita", (0, -.16, 1.3), (.03, .015, .3), PAPER, RX(6))]
    for a in (90, 210, 330):
        r = math.radians(a)
        parts.append(box("pe", (math.cos(r) * .12, math.sin(r) * .12, .03), (.26, .04, .04), WOOD, RZ(a)))
    return parts


def mending():
    """Roupas para consertar: banco comprido de 1,65 × 0,58 × 0,45 com pilhas de roupa dobrada,
    uma camisa aberta e um cesto de linhas. Costas em Y = 0. Objeto de missão."""
    parts = [box("tampo", (0, -.29, .43), (1.65, .58, .04), WOOD)]
    for x in (-.76, .76):
        parts.append(box("pe", (x, -.29, .21), (.06, .52, .42), WOOD))
    parts.append(box("prateleira", (0, -.29, .12), (1.5, .52, .025), WOOD))
    piles = ((-.55, BLUE, 4), (-.15, LINEN, 3), (.55, GREEN, 2))
    for x, mat, n in piles:
        for k in range(n):
            parts.append(box("dobrada", (x + (k % 2) * .02, -.29, .47 + k * .05), (.36, .3, .045), mat if k % 2 == 0 else LINEN, RZ((k * 7) % 11 - 5)))
    parts += [box("camisa", (.22, -.3, .455), (.42, .5, .012), LINEN, RZ(14)),
              box("manga", (.4, -.48, .455), (.12, .3, .012), LINEN, RZ(-30)),
              box("roupa_baixo", (-.3, -.29, .17), (.6, .4, .08), BLUE),
              cylinder("cesto_linhas", (.6, -.29, .2), .13, .14, WOOD, Matrix(), 10)]
    return parts


def crib():
    """Berço de madeira, 1,15 × 0,62 × 0,92: grades de ripas, colchão e manta azul. Origem no centro da base."""
    parts = []
    for x in (-.55, .55):
        for y in (-.29, .29):
            parts.append(box("pe", (x, y, .46), (.05, .05, .92), WOOD))
    parts += [box("colchao", (0, 0, .4), (1.04, .52, .1), LINEN),
              box("estrado", (0, 0, .34), (1.08, .56, .03), WOOD),
              box("manta", (.18, 0, .46), (.5, .54, .025), BLUE),
              box("travesseiro", (-.4, 0, .47), (.2, .34, .05), LINEN)]
    for y in (-.29, .29):
        parts.append(box("corrimao", (0, y, .86), (1.1, .04, .04), WOOD))
        parts.append(box("travessa", (0, y, .38), (1.1, .03, .04), WOOD))
        for k in range(9):
            parts.append(box("ripa", (-.44 + k * .11, y, .62), (.02, .02, .46), WOOD))
    for x in (-.55, .55):
        parts.append(box("cabeceira", (x, 0, .62), (.03, .56, .5), WOOD))
    return parts


def helena_table():
    """Mesinha de Helena, 0,46 × 0,42 × 0,62: gaveta entreaberta com cartas amarradas,
    vela e um porta-retrato em cima. Objeto de missão. Origem no centro da base."""
    parts = [box("tampo", (0, 0, .6), (.46, .42, .03), WOOD),
             box("caixa", (0, 0, .5), (.42, .38, .16), WOOD),
             box("gaveta", (0, -.12, .5), (.34, .3, .11), DARK),
             box("cartas", (0, -.17, .56), (.16, .11, .03), PAPER),
             box("fita", (0, -.17, .576), (.02, .115, .004), BLUE),
             cylinder("vela", (.13, .08, .67), .025, .11, PAPER, Matrix(), 8),
             box("retrato", (-.1, .1, .69), (.14, .02, .18), DARK, RX(-12))]
    for x in (-.2, .2):
        for y in (-.17, .17):
            parts.append(box("pe", (x, y, .21), (.035, .035, .42), WOOD))
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export("cesta_costura", library_meshes("Interior | cesta de costura")),
        export("caixa_pequenos_reparos", library_meshes("Interior | caixa de pequenos reparos"))]
done += [export("maquina_costura", sewing_machine()), export("manequim", dress_form()),
         export("roupas_conserto", mending()), export("berco", crib()), export("mesinha_helena", helena_table())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [round(v, 2) for v in obj.location],
          [m.name for m in obj.data.materials])
