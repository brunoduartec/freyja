"""Exporta só as peças da casa dos Gomes que o Unity ainda não tem (spec 176).

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/CasaGomes176/exportar.py
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
# Só as definições: o trecho a partir daqui exportaria o armazém outra vez.
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a176_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/CasaGomes176")
SOURCE = os.path.join(ROOT, "Source/Blender/CasaGomes176/PecasCasaGomes.blend")
scene.name = "Casa Gomes 176 · peças novas"
WOOD, DARK, IRON = "Madeira castanha", "Madeira escura", "Ferro escuro"


def gable(half, apex):
    """Empena triangular de reboco com arremate de madeira (mesma da 173, outra largura)."""
    parts = [prism("reboco", [(-half, 0), (half, 0), (0, apex)], 0, 0.2, "Reboco creme uniforme")]
    angle, length = math.atan2(apex, half), math.hypot(apex, half)
    for side in (-1, 1):
        parts.append(box("arremate", (side * half / 2, -0.03, apex / 2), (length, 0.06, 0.09),
                         DARK, Matrix.Rotation(side * angle, 4, "Y")))
    return parts


def stair_guard(run, rise, height=0.95):
    """Guarda da escada externa: sobe em +X; postes a cada lance e corrimão inclinado."""
    angle = math.atan2(rise, run)
    length = math.hypot(run, rise)
    tilt = Matrix.Rotation(-angle, 4, "Y")
    parts = []
    for x in (0.04, run / 2, run - 0.04):
        z0 = rise * x / run
        parts.append(box("poste", (x, 0, z0 + height / 2), (0.07, 0.07, height), WOOD))
    for z, size in ((height, (length + 0.08, 0.06, 0.05)), (height * 0.5, (length, 0.04, 0.04))):
        parts.append(box("travessa", (run / 2, 0, rise / 2 + z), size, DARK if z == height else WOOD, tilt))
    return parts


def rod_rack(length=2.2):
    """Suporte de varas de parede: ripa, dois braços e três varas. Frente em -Y, origem no meio da ripa."""
    along_x = Matrix.Rotation(math.pi / 2, 4, "Y")
    parts = [box("ripa", (0, -0.015, 0.06), (length, 0.03, 0.12), DARK)]
    for x in (-length * 0.4, length * 0.4):
        parts.append(box("braco", (x, -0.13, 0), (0.05, 0.24, 0.04), WOOD))
        parts.append(box("ponta", (x, -0.245, 0.04), (0.05, 0.02, 0.06), WOOD))
    for i, y in enumerate((-0.07, -0.13, -0.19)):
        parts.append(cylinder("vara", (0.05 * (i - 1), y, 0.035), 0.012, length - 0.1, WOOD, along_x, 6))
    return parts


def nail():
    """Prego de parede, vazio (o chapéu falta). Frente em -Y, origem na parede."""
    out = Matrix.Rotation(math.pi / 2, 4, "X")
    return [cylinder("haste", (0, -0.03, 0), 0.006, 0.06, IRON, out, 6),
            cylinder("cabeca", (0, -0.062, 0), 0.013, 0.006, IRON, out, 8)]


def knife_case():
    """Estojo de facas fechado, com três cabos para fora. Origem no centro da base."""
    parts = [box("caixa", (0, 0, 0.035), (0.42, 0.14, 0.07), DARK),
             box("tampa", (0, 0, 0.075), (0.43, 0.15, 0.012), WOOD)]
    for y in (-0.04, 0, 0.04):
        parts.append(box("cabo", (0.26, y, 0.035), (0.11, 0.024, 0.03), WOOD))
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export(slug, library_meshes(name)) for slug, name in (
    ("poste_varanda_260", "Poste de varanda"),
    ("guarda_corpo_180", "Guarda-corpo 180"),
    ("guarda_retorno_110", "Guarda-corpo de retorno 110"),
    ("suporte_remos", "Interior | suporte de remos"),
)]
done += [export("empena_540", gable(2.7, 2.7 * 0.49)), export("guarda_escada_324", stair_guard(3.24, 2.6)),
         export("suporte_varas_220", rod_rack()), export("prego_chapeu", nail()), export("estojo_facas", knife_case())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [m.name for m in obj.data.materials])
