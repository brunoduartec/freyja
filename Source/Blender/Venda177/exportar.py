"""Exporta só as peças da venda (spec 177) que o Unity ainda não tem.

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/Venda177/exportar.py
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a177_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/Venda177")
SOURCE = os.path.join(ROOT, "Source/Blender/Venda177/PecasVenda.blend")
scene.name = "Venda 177 · peças novas"


def kerosene():
    """Duas latas de querosene e um funil. Origem no centro da base."""
    iron, red = "Ferro escuro", "Largo | argila laranja"
    parts = []
    for x in (-0.15, 0.15):
        parts += [box("lata", (x, 0, 0.18), (0.24, 0.18, 0.36), red),
                  box("aro", (x, 0, 0.365), (0.25, 0.19, 0.012), iron),
                  cylinder("bico", (x + 0.07, 0, 0.40), 0.02, 0.06, iron, Matrix(), 8),
                  box("alca", (x - 0.03, 0, 0.42), (0.10, 0.02, 0.02), iron)]
    parts.append(cylinder("funil", (0.38, 0.02, 0.06), 0.07, 0.12, iron, Matrix(), 8))
    return parts


def double_sided(parts):
    """Lona do toldo visível dos dois lados: duplica as faces com a normal invertida."""
    import bmesh
    for obj in parts:
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        copy = bmesh.ops.duplicate(bm, geom=bm.faces[:])
        bmesh.ops.reverse_faces(bm, faces=[g for g in copy["geom"] if isinstance(g, bmesh.types.BMFace)])
        bm.to_mesh(obj.data)
        bm.free()
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export(slug, library_meshes(name)) for slug, name in (
    ("balcao_venda_210", "Interior | balcão de venda 210"),
    ("sacos_graos", "Interior | sacos de grãos"),
    ("expositor_caixas_300", "Expositor de caixas 300"),
    ("caixa_couves", "Caixa de couves da venda"),
    ("caixa_laranjas", "Caixa de laranjas da venda"),
    ("caixa_tomates", "Caixa de tomates da venda"),
    ("estrado_carga_090", "Interior | estrado de carga 090"),
    ("balanca_pratos", "Interior | balança de pratos"),
)]
done.append(export("toldo_listrado_465", double_sided(library_meshes("Toldo listrado da venda 465"))))
done.append(export("latas_querosene", kerosene()))
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [m.name for m in obj.data.materials])
