"""Exporta as peças da ruína da entrada da mina (spec 179) que o Unity ainda não tem.

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/Ruina179/exportar.py
Muros: origem no início do eixo, crescem em +X, espessura centrada em Y = 0.
Outras peças: frente para -Y, base em Z = 0.
"""
import math
import os
import random

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a179_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/Ruina179")
SOURCE = os.path.join(ROOT, "Source/Blender/Ruina179/PecasRuina.blend")
scene.name = "Ruína 179 · peças novas"
STONE, DARK, WOOD, IRON, MOSS = "Calcário claro", "Madeira escura", "Madeira castanha", "Ferro escuro", "Largo | musgo sobre pedra"


def wall(length, low, high, seed):
    """Muro de pedra arruinado: blocos de 0,3–0,7 m com topo irregular entre low e high."""
    rnd = random.Random(seed)
    parts, x = [], 0.0
    while x < length - 0.01:
        w = min(rnd.uniform(0.3, 0.7), length - x)
        h = rnd.uniform(low, high)
        parts.append(box("muro", (x + w / 2, rnd.uniform(-0.02, 0.02), h / 2), (w + 0.01, 0.45, h), STONE))
        if rnd.random() < 0.35:
            parts.append(box("musgo", (x + w / 2, 0, h + 0.02), (w * 0.8, 0.4, 0.04), MOSS))
        if rnd.random() < 0.3:
            parts.append(box("pedra_solta", (x + w / 2, rnd.choice((-0.42, 0.42)), 0.12), (0.3, 0.26, 0.24), STONE,
                             Matrix.Rotation(rnd.uniform(-0.4, 0.4), 4, "Z")))
        x += w
    return parts


def rubble():
    """Entulho 1,2 × 0,9: pedras caídas e duas vigas."""
    rnd = random.Random(7)
    parts = []
    for i in range(9):
        s = rnd.uniform(0.22, 0.42)
        parts.append(box("pedra", (rnd.uniform(-0.45, 0.45), rnd.uniform(-0.3, 0.3), s / 2 + (0.18 if i > 5 else 0)),
                         (s, s * 0.8, s * 0.7), STONE, Matrix.Rotation(rnd.uniform(-0.5, 0.5), 4, "Z")))
    parts.append(box("viga", (0, 0.05, 0.35), (1.3, 0.14, 0.14), DARK, Matrix.Rotation(0.35, 4, "Y") @ Matrix.Rotation(0.3, 4, "Z")))
    parts.append(box("viga", (0.1, -0.15, 0.2), (1.1, 0.12, 0.12), DARK, Matrix.Rotation(-0.6, 4, "Z")))
    return parts


def tool_bench():
    """Bancada de ferramentas de mineração 1,3 × 0,6: picaretas, pá, lampião e balde."""
    parts = [box("tampo", (0, 0, 0.78), (1.3, 0.6, 0.06), WOOD)]
    for x in (-0.58, 0.58):
        for y in (-0.24, 0.24):
            parts.append(box("perna", (x, y, 0.38), (0.07, 0.07, 0.76), DARK))
    parts.append(box("prateleira", (0, 0, 0.2), (1.2, 0.5, 0.04), WOOD))
    for x, a in ((-0.35, 0.2), (0.1, -0.15)):
        parts.append(box("cabo", (x, -0.05, 0.84), (0.05, 0.75, 0.05), WOOD, Matrix.Rotation(a, 4, "Z")))
        parts.append(box("ponta", (x, -0.4, 0.86), (0.42, 0.05, 0.06), IRON, Matrix.Rotation(a, 4, "Z")))
    parts += [cylinder("lampiao", (0.45, 0.1, 0.92), 0.07, 0.22, IRON, Matrix(), 8),
              cylinder("balde", (-0.3, 0.05, 0.36), 0.14, 0.28, IRON, Matrix(), 10),
              box("pa_cabo", (0.68, 0.05, 0.75), (0.04, 0.04, 1.3), WOOD, Matrix.Rotation(0.25, 4, "Y")),
              box("pa", (0.84, 0.05, 0.12), (0.24, 0.03, 0.3), IRON, Matrix.Rotation(0.25, 4, "Y"))]
    return parts


def nailed_boards():
    """Tábuas pregadas sobre uma porta de 1,5 m: costas em Y = 0, frente para -Y."""
    parts = []
    for z, a in ((0.55, 0.12), (1.15, -0.1), (1.75, 0.08)):
        parts.append(box("tabua", (0, -0.03, z), (1.6, 0.04, 0.2), WOOD, Matrix.Rotation(a, 4, "Y")))
    parts.append(box("tabua", (0, -0.06, 1.15), (2.0, 0.04, 0.2), DARK, Matrix.Rotation(0.9, 4, "Y")))
    for x, z in ((-0.7, 0.6), (0.7, 0.5), (-0.7, 1.12), (0.7, 1.2), (-0.7, 1.8), (0.7, 1.7)):
        parts.append(box("prego", (x, -0.055, z), (0.03, 0.02, 0.03), IRON))
    return parts


def fallen_chimney():
    """Lareira caída 0,6 × 1,4: base partida e a chaminé tombada no chão."""
    parts = [box("base", (0, -0.45, 0.3), (0.6, 0.5, 0.6), STONE),
             box("boca", (0, -0.71, 0.25), (0.36, 0.04, 0.3), DARK),
             box("chamine", (0, 0.25, 0.2), (0.45, 0.9, 0.4), STONE, Matrix.Rotation(0.12, 4, "X"))]
    for x, y in ((-0.22, 0.6), (0.2, -0.05), (0.25, 0.55)):
        parts.append(box("tijolo", (x, y, 0.08), (0.22, 0.12, 0.1), "Largo | argila tostada", Matrix.Rotation(x * 3, 4, "Z")))
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export(slug, library_meshes(name)) for slug, name in (
    ("painel_ferramentas", "Painel de ferramentas manuais"),
    ("contencao_porta", "Contenção com porta | 180 × 280"),
)]
for slug, length, low, high, seed in (("muro_250", 2.5, 1.0, 1.9, 1), ("muro_320", 3.2, 1.1, 2.0, 2), ("muro_540", 5.4, 1.0, 2.0, 3),
                                      ("muro_520", 5.2, 1.2, 2.0, 4), ("muro_300", 3.0, 1.0, 1.6, 5)):
    done.append(export(slug, wall(length, low, high, seed)))
done += [export("entulho", rubble()), export("bancada_mineracao", tool_bench()), export("tabuas_pregadas", nailed_boards()),
         export("lareira_caida", fallen_chimney())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [m.name for m in obj.data.materials])
