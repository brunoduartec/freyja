"""Exporta só as peças da casa da Cecília Moura que o Unity ainda não tem (spec 186).

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/CasaMoura186/exportar.py
Convenção: frente para -Y; peças de parede com as costas em Y = 0; base em Z = 0.
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a186_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/CasaMoura186")
SOURCE = os.path.join(ROOT, "Source/Blender/CasaMoura186/PecasCasaMoura.blend")
scene.name = "Casa Moura 186 · peças novas"
WOOD, DARK = "Madeira castanha", "Madeira escura"
PAPER, BLUE, GREEN, LINEN = "Interiores 152 | papel cru", "Interiores 152 | pano azul", "Interiores 152 | cerâmica verde", "Interiores 152 | tecido cru"


def schedule_board():
    """Quadro de escalas dos mutirões, 1,3 × 0,9: grade de 5 colunas (dias) por 4 linhas (turmas), fichas presas e a faixa do título."""
    w, h, d = 1.3, 0.9, 0.03
    parts = [box("moldura", (0, -d / 2, h / 2), (w, d, h), DARK),
             box("face", (0, -d - .005, h / 2), (w - .08, .01, h - .08), PAPER),
             box("titulo", (0, -d - .012, h - .1), (w - .2, .006, .07), BLUE)]
    for i in range(1, 5):  # colunas
        x = -w / 2 + .04 + i * (w - .08) / 5
        parts.append(box("coluna", (x, -d - .012, (h - .16) / 2 + .04), (.012, .006, h - .2), DARK))
    for j in range(1, 4):  # linhas
        z = .04 + j * (h - .2) / 4
        parts.append(box("linha", (0, -d - .012, z), (w - .1, .006, .012), DARK))
    cards = ((0, 0), (1, 0), (2, 1), (3, 0), (4, 2), (0, 2), (1, 3), (3, 3), (2, 2), (4, 1))
    for n, (c, r) in enumerate(cards):
        x = -w / 2 + .04 + (c + .5) * (w - .08) / 5
        z = .04 + (r + .5) * (h - .2) / 4
        parts.append(box("ficha", (x, -d - .018, z), (.17, .006, .1), GREEN if n % 3 == 0 else LINEN))
    return parts


def minutes_bundle():
    """Atas amarradas: três maços de folhas empilhados com barbante, 0,34 × 0,25. Origem no centro da base."""
    parts = []
    for k, (dx, rot) in enumerate(((0, 0), (.01, 4), (-.008, -3))):
        z = .03 + k * .062
        spin = Matrix.Rotation(math.radians(rot), 4, "Z")
        parts.append(box("maco", (dx, 0, z), (.32, .23, .055), PAPER, spin))
        parts.append(box("capa", (dx, 0, z + .029), (.33, .24, .004), BLUE if k == 1 else DARK, spin))
    parts += [box("barbante", (0, 0, .1), (.012, .25, .2), LINEN), box("barbante", (0, 0, .1), (.34, .012, .2), LINEN)]
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export("cesto_papeis_cadernos", library_meshes("Interior | cesto de papéis e cadernos"))]
done += [export("quadro_escalas", schedule_board()), export("atas_amarradas", minutes_bundle())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [round(v, 2) for v in obj.location],
          [m.name for m in obj.data.materials])
