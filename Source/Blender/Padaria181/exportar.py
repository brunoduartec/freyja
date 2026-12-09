"""Exporta as peças da padaria dos Nogueira (spec 181) que o Unity ainda não tem.

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/Padaria181/exportar.py
"""
import os

import bpy

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a181_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/Padaria181")
SOURCE = os.path.join(ROOT, "Source/Blender/Padaria181/PecasPadaria.blend")
scene.name = "Padaria 181 · peças novas"


def kneading_trough():
    """Masseira 2,2 × 0,9: cocho de madeira sobre quatro pés, com massa dentro. Origem no canto (0,0)."""
    wood, dark, dough = "Madeira castanha", "Madeira escura", "Reboco creme uniforme"
    parts = []
    for x in (.08, 2.12):
        for y in (.08, .82):
            parts.append(box("pe", (x, y, .3), (.08, .08, .6), dark))
    parts += [box("fundo", (1.1, .45, .62), (2.2, .9, .06), wood),
              box("lado_f", (1.1, .03, .75), (2.2, .06, .26), wood),
              box("lado_t", (1.1, .87, .75), (2.2, .06, .26), wood),
              box("lado_e", (.03, .45, .75), (.06, .9, .26), wood),
              box("lado_d", (2.17, .45, .75), (.06, .9, .26), wood),
              box("massa", (.8, .45, .7), (1.0, .6, .1), dough),
              box("tampa", (1.7, .45, .89), (.9, .86, .03), wood)]
    return parts


def bread_rack():
    """Estante de padaria 0,5 × 1,8 × 1,6, com tabuleiros de pão em quatro prateleiras. Origem no canto (0,0)."""
    wood, dark, crust = "Madeira castanha", "Madeira escura", "Interior | tijolo de forno"
    parts = [box("montante", (x, y, .8), (.05, .05, 1.6), dark) for x in (.025, .475) for y in (.025, 1.775)]
    for i, z in enumerate((.3, .65, 1.0, 1.35)):
        parts.append(box("prateleira", (.25, .9, z), (.5, 1.8, .03), wood))
        for j in range(3 if i % 2 == 0 else 2):
            parts.append(box("paes", (.25, .35 + j * .55 + (i % 2) * .27, z + .05), (.36, .4, .07), crust))
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export(slug, library_meshes(name)) for slug, name in (
    ("forno_pao_130", "Interior | forno de pão alvenaria 130"),
    ("grade_resfriamento", "Interior | grade de resfriamento"),
    ("pa_pao", "Interior | pá de pão"),
    ("tabuleiros_pao", "Interior | tabuleiros de pão"),
    ("prateleira_leve_090", "Interior | prateleira leve 090"),
)]
done.append(export("masseira_220", kneading_trough()))
done.append(export("estante_paes_180", bread_rack()))
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [round(v, 2) for v in obj.bound_box[0]], [m.name for m in obj.data.materials])
