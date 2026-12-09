"""Exporta só as peças da casa das Faria que o Unity ainda não tem (spec 185).

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/CasaFaria185/exportar.py
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
# Só as definições: o trecho a partir daqui exportaria o armazém outra vez.
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a185_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/CasaFaria185")
SOURCE = os.path.join(ROOT, "Source/Blender/CasaFaria185/PecasCasaFaria.blend")
scene.name = "Casa Faria 185 · peças novas"
WOOD, DARK, CLOTH, LINEN = "Madeira castanha", "Madeira escura", "Interiores 152 | pano azul", "Interiores 152 | tecido cru"


def armchair():
    """Poltrona de leitura 0,7 × 0,7: armação de madeira, assento e encosto estofados. Frente em -Y, origem no centro do chão."""
    parts = []
    for x in (-.3, .3):
        for y in (-.3, .3):
            parts.append(box("pe", (x, y, .09), (.05, .05, .18), DARK))
    parts += [box("base", (0, 0, .25), (.7, .7, .14), WOOD),
              box("assento", (0, -.03, .38), (.56, .6, .12), CLOTH),
              box("encosto", (0, .29, .68), (.56, .12, .6), CLOTH),
              box("moldura", (0, .33, .66), (.66, .06, .68), WOOD)]
    for x in (-.31, .31):
        parts.append(box("braco", (x, 0, .5), (.08, .66, .36), WOOD))
        parts.append(box("almofada", (x, -.02, .69), (.1, .6, .04), CLOTH))
    return parts


def shawl():
    """Xale dobrado sobre o encosto de uma cadeira: faixa que desce nas duas faces. Origem no meio da dobra, no topo."""
    tilt_f, tilt_t = Matrix.Rotation(math.radians(12), 4, "X"), Matrix.Rotation(math.radians(-12), 4, "X")
    return [box("dobra", (0, 0, .01), (.5, .07, .03), LINEN),
            box("frente", (0, -.06, -.17), (.5, .025, .36), LINEN, tilt_f),
            box("tras", (0, .06, -.14), (.48, .025, .3), LINEN, tilt_t),
            box("franja", (0, -.1, -.37), (.5, .02, .05), CLOTH, tilt_f)]


os.makedirs(OUT, exist_ok=True)
done = [export(slug, library_meshes(name)) for slug, name in (
    ("grupo_livros", "Interior | grupo de livros"),
    ("panela_caneca", "Interior | panela e caneca"),
    ("catre_dobravel", "Interior | catre individual dobrável"),
    ("bancada_preparo_145", "Interior | bancada de preparo com área de corte"),
    ("estoque_despensa", "Interior | estoque de despensa seca"),
    ("potes_conserva", "Interior | potes de conserva"),
)]
done += [export("poltrona", armchair()), export("xale", shawl())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [round(v, 2) for v in obj.location],
          [m.name for m in obj.data.materials])
