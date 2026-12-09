"""Exporta as peças da igreja (spec 180) que o Unity ainda não tem.

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/Igreja180/exportar.py
"""
import math
import os

import bmesh
import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a180_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/Igreja180")
SOURCE = os.path.join(ROOT, "Source/Blender/Igreja180/PecasIgreja.blend")
scene.name = "Igreja 180 · peças novas"
STONE, CLOTH, WOOD, DARK, IRON, TILE = ("Calcário claro", "Reboco creme uniforme", "Madeira castanha",
                                       "Madeira escura", "Ferro escuro", "Largo | argila laranja")


def cone(name, z0, z1, r0, r1, finish, sides=12, turn=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=sides, radius1=r0, radius2=r1, depth=z1 - z0)
    bmesh.ops.transform(bm, matrix=Matrix.Translation((0, 0, (z0 + z1) / 2)) @ Matrix.Rotation(turn, 4, "Z"),
                        verts=bm.verts)
    return solid(name, bm, finish)


def altar():
    """Altar de pedra 2,0 × 0,9 × 1,0 com toalha. Origem no canto (0,0)."""
    return [box("pedra", (1.0, .45, .48), (1.9, .8, .96), STONE),
            box("toalha", (1.0, .45, .975), (2.0, .9, .03), CLOTH),
            box("frontal", (1.0, -.005, .8), (1.3, .02, .34), CLOTH),
            box("cruz_v", (1.0, .7, 1.25), (.05, .05, .5), DARK),
            box("cruz_h", (1.0, .7, 1.35), (.28, .05, .05), DARK)]


def candlestick():
    """Castiçal de chão de 1,2 m com vela. Origem no centro da base."""
    return [cone("pe", 0, .06, .15, .12, IRON, 10), cylinder("haste", (0, 0, .6), .025, 1.08, IRON, Matrix(), 8),
            cone("prato", 1.12, 1.15, .07, .08, IRON, 10), cylinder("vela", (0, 0, 1.26), .03, .22, CLOTH, Matrix(), 8)]


def bell():
    """Sino de bronze com cabeçote de madeira. Origem no centro da boca."""
    return [cone("sino", 0, .55, .36, .2, IRON, 14), cone("topo", .55, .62, .2, .12, IRON, 14),
            box("cabecote", (0, 0, .7), (.9, .14, .14), DARK)]


def rope():
    """Corda do sino: desce de 7,9 m até 1,0 m, com laço na ponta. Origem no chão sob a corda."""
    return [cylinder("corda", (0, 0, 4.45), .02, 6.9, WOOD, Matrix(), 6),
            cylinder("punho", (0, 0, 1.08), .035, .2, DARK, Matrix(), 6)]


def ladder():
    """Escada de mão encostada: pé em y 1,3, topo em y 0 a 3,2 m. Origem no canto (0,0)."""
    angle = math.atan2(1.25, 3.2)
    length = math.hypot(1.25, 3.2)
    tilt = Matrix.Rotation(angle, 4, "X")
    parts = [box("banzo", (x, .675, 1.6), (.05, .05, length), WOOD, tilt) for x in (.04, .46)]
    for i in range(10):
        t = (i + .6) / 10.6
        parts.append(box("degrau", (.25, 1.3 - 1.25 * t, 3.2 * t), (.42, .04, .04), DARK))
    return parts


def tower_roof():
    """Telhado piramidal da torre, base 4,0 × 4,0 e 2,2 de altura. Origem no centro da base."""
    return [cone("telhado", 0, 2.2, 2.0 * math.sqrt(2), 0, TILE, 4, math.pi / 4),
            cylinder("haste", (0, 0, 2.5), .03, .7, IRON, Matrix(), 6),
            box("cruz", (0, 0, 2.65), (.3, .04, .04), IRON)]


os.makedirs(OUT, exist_ok=True)
done = [export(slug, parts) for slug, parts in (
    ("altar_200", altar()), ("castical", candlestick()), ("sino", bell()), ("corda_sino", rope()),
    ("escada_mao", ladder()), ("telhado_torre", tower_roof()))]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [m.name for m in obj.data.materials])
