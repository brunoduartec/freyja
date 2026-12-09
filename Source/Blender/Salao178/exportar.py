"""Exporta só as peças do salão comunitário (spec 178) que o Unity ainda não tem.

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/Salao178/exportar.py
Convenção das peças modeladas: frente para -Y, costas em Y = 0 nas peças de parede, base em Z = 0.
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a178_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/Salao178")
SOURCE = os.path.join(ROOT, "Source/Blender/Salao178/PecasSalao.blend")
scene.name = "Salão 178 · peças novas"
WOOD, DARK, IRON = "Madeira castanha", "Madeira escura", "Ferro escuro"
PAPER, LIME, BLUE, GREEN = "Interiores 152 | papel cru", "Calcário claro", "Interiores 152 | pano azul", "Interiores 152 | cerâmica verde"


def gable(half, apex):
    """Empena triangular de reboco com arremate de madeira (mesma da 176, outra largura)."""
    parts = [prism("reboco", [(-half, 0), (half, 0), (0, apex)], 0, 0.2, "Reboco creme uniforme")]
    angle, length = math.atan2(apex, half), math.hypot(apex, half)
    for side in (-1, 1):
        parts.append(box("arremate", (side * half / 2, -0.03, apex / 2), (length, 0.06, 0.09),
                         DARK, Matrix.Rotation(side * angle, 4, "Y")))
    return parts


def desk():
    """Carteira escolar 0,9 × 0,5: tampo inclinado à frente (+Y) e banco preso atrás (-Y)."""
    parts = [box("tampo", (0, 0.12, 0.72), (0.9, 0.36, 0.035), WOOD, Matrix.Rotation(math.radians(-6), 4, "X")),
             box("banco", (0, -0.17, 0.42), (0.8, 0.16, 0.035), WOOD)]
    for x in (-0.4, 0.4):
        parts += [box("perna", (x, 0.12, 0.35), (0.04, 0.04, 0.7), IRON),
                  box("perna", (x, -0.17, 0.2), (0.04, 0.04, 0.4), IRON),
                  box("trilho", (x, -0.02, 0.06), (0.04, 0.46, 0.03), IRON)]
    return parts


def globe():
    parts = [cylinder("pe", (0, 0, 0.02), 0.16, 0.04, DARK, Matrix(), 10),
             cylinder("haste", (0, 0, 0.42), 0.02, 0.8, DARK, Matrix(), 6)]
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.19, location=(0, 0, 0.95))
    ball = bpy.context.object
    ball.name = "globo"
    ball.data.materials.append(bpy.data.materials[BLUE])
    parts.append(ball)
    for x, y, z, s in ((0.12, -0.1, 1.02, (0.12, 0.02, 0.1)), (-0.08, -0.15, 0.9, (0.1, 0.02, 0.12))):
        parts.append(box("terra", (x, y, z), s, GREEN))
    parts.append(box("meridiano", (0, 0, 0.95), (0.03, 0.03, 0.44), IRON))
    return parts


def wall_panel(width, height, face, frame=DARK, depth=0.03):
    """Quadro de parede: costas em Y = 0, face para -Y, base em Z = 0."""
    return [box("moldura", (0, -depth / 2, height / 2), (width, depth, height), frame),
            box("face", (0, -depth - 0.005, height / 2), (width - 0.08, 0.01, height - 0.08), face)]


def island_map():
    parts = wall_panel(1.3, 0.9, PAPER)
    for x, z, w, h in ((-0.15, 0.48, 0.55, 0.3), (0.2, 0.38, 0.3, 0.18)):
        parts.append(box("ilha", (x, -0.042, z), (w, 0.005, h), GREEN))
    return parts


def notice_board():
    parts = wall_panel(2.2, 1.0, "Largo | reboco ocre")
    for i, (x, z) in enumerate(((-0.8, 0.7), (-0.45, 0.4), (-0.05, 0.65), (0.35, 0.35), (0.7, 0.7), (0.15, 0.25))):
        parts.append(box("aviso", (x, -0.042, z), (0.24, 0.005, 0.3 if i % 2 else 0.22), PAPER))
    return parts


def file_cabinet():
    """Armário de arquivo de gavetas 1,0 × 0,5 × 1,3."""
    parts = [box("corpo", (0, 0, 0.65), (1.0, 0.5, 1.3), DARK)]
    for row in range(4):
        for x in (-0.25, 0.25):
            z = 0.18 + row * 0.31
            parts += [box("gaveta", (x, -0.255, z), (0.46, 0.02, 0.27), WOOD),
                      box("puxador", (x, -0.27, z + 0.06), (0.12, 0.02, 0.025), IRON)]
    return parts


def photo_boxes():
    """Caixas de fotografias empilhadas numa prateleira baixa, 0,5 × 1,1."""
    parts = [box("prateleira", (0, 0, 0.45), (0.5, 1.1, 0.04), WOOD)]
    for x in (-0.2, 0.2):
        for y in (-0.5, 0.5):
            parts.append(box("pe", (x, y, 0.22), (0.04, 0.04, 0.44), DARK))
    for i, (y, z, h) in enumerate(((-0.3, 0.6, 0.26), (0.05, 0.58, 0.22), (0.38, 0.6, 0.26), (-0.28, 0.85, 0.22), (0.2, 0.82, 0.18))):
        parts.append(box("caixa", (0.02 * (i % 2), y, z), (0.42, 0.32, h), PAPER if i % 2 else "Largo | argila tostada"))
    for y in (-0.3, 0.3):
        parts.append(box("caixa_chao", (0, y, 0.13), (0.44, 0.4, 0.26), PAPER))
    return parts


def toilet():
    return [box("base", (0, 0.02, 0.2), (0.36, 0.5, 0.4), LIME),
            box("assento", (0, -0.02, 0.41), (0.4, 0.44, 0.04), WOOD),
            box("caixa", (0, 0.22, 0.6), (0.42, 0.16, 0.42), LIME),
            box("tampa", (0, 0.22, 0.83), (0.44, 0.18, 0.03), WOOD)]


os.makedirs(OUT, exist_ok=True)
done = [export(slug, library_meshes(name)) for slug, name in (
    ("quadro_aula", "Interior | quadro de aula"),
    ("fotografia_salao", "Interior | fotografia do salão"),
    ("mesa_coletiva_150", "Interior | mesa coletiva 150"),
    ("banco_madeira", "Banco de madeira"),
    ("armario_alto_090", "Interior | armário alto 090"),
    ("cabideiro_080", "Interior | cabideiro de parede 080"),
    ("pia_bancada_110", "Interior | pia e bancada 110"),
    ("cadeira_madeira", "Interior | cadeira de madeira"),
)]
done += [export("empena_720", gable(3.6, 3.6 * 0.49)), export("carteira", desk()), export("globo", globe()),
         export("mapa_ilha", island_map()), export("mural_avisos", notice_board()),
         export("arquivo_gavetas", file_cabinet()), export("caixas_fotos", photo_boxes()), export("vaso_sanitario", toilet())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [m.name for m in obj.data.materials])
