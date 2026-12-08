"""Exporta somente as peças da Casa Marçal que o Unity ainda não tem (spec 173).

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/CasaMarcal173/exportar.py
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
# Só as definições: o trecho a partir daqui exportaria o armazém outra vez.
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a173_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/CasaMarcal173")
SOURCE = os.path.join(ROOT, "Source/Blender/CasaMarcal173/PecasCasaMarcal.blend")
scene.name = "Casa Marçal 173 · peças novas"


def gable(half, apex):
    wall = "Reboco creme uniforme"
    parts = [prism("reboco", [(-half, 0), (half, 0), (0, apex)], 0, 0.2, wall)]
    angle, length = math.atan2(apex, half), math.hypot(apex, half)
    for side in (-1, 1):
        parts.append(box("arremate", (side * half / 2, -0.03, apex / 2), (length, 0.06, 0.09),
                         "Madeira escura", Matrix.Rotation(side * angle, 4, "Y")))
    return parts


def clock():
    """Relógio de parede; frente em -Y, origem no centro das costas."""
    face = Matrix.Rotation(math.pi / 2, 4, "X")
    return [
        cylinder("caixa", (0, -0.03, 0), 0.19, 0.06, "Madeira escura", face, 12),
        cylinder("mostrador", (0, -0.065, 0), 0.15, 0.012, "Interiores 152 | papel cru", face, 12),
        box("hora", (0, -0.075, 0.04), (0.022, 0.008, 0.09), "Ferro escuro"),
        box("minuto", (0.055, -0.075, 0), (0.12, 0.008, 0.016), "Ferro escuro"),
    ]


def boots():
    parts = []
    for x in (-0.09, 0.09):
        parts += [box("cano", (x, 0.05, 0.17), (0.12, 0.13, 0.30), "Madeira escura"),
                  box("pe", (x, -0.03, 0.05), (0.13, 0.28, 0.10), "Madeira escura")]
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export(slug, library_meshes(name)) for slug, name in (
    ("folha_porta_azul", "Folha de porta azul"),
    ("veneziana_azul_e", "Veneziana azul E"),
    ("veneziana_azul_d", "Veneziana azul D"),
    ("telhado_uma_agua_180", "Telhado curto de uma água 180"),
    ("viga_varanda_180", "Viga de varanda 180"),
    ("poste_curto_150", "Poste curto de madeira 150"),
    ("mao_francesa_055", "Mão-francesa de madeira 055"),
    ("lenha_empilhada_140", "Lenha empilhada 140"),
    ("lance_interno", "Lance interno 7 espelhos"),
    ("banco_madeira", "Banco de madeira"),
    ("cabideiro_080", "Interior | cabideiro de parede 080"),
)]
done += [export("empena_720", gable(3.6, 1.74)), export("relogio", clock()), export("botas", boots())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [m.name for m in obj.data.materials])
