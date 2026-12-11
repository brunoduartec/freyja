"""Exporta só as peças da casa dos Nogueira que o Unity ainda não tem (spec 192).

Reaproveita as funções de ArmazemModular172/exportar.py. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend \
    -P Source/Blender/CasaNogueira192/exportar.py
Convenção: frente para -Y; peças de parede com as costas em Y = 0; base em Z = 0.
"""
import math
import os

import bpy
from mathutils import Matrix

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "a192_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/CasaNogueira192")
SOURCE = os.path.join(ROOT, "Source/Blender/CasaNogueira192/PecasCasaNogueira.blend")
scene.name = "Casa Nogueira 192 · peças novas"
WOOD, DARK, IRON, OLIVE = "Madeira castanha", "Madeira escura", "Ferro escuro", "Madeira oliva"
PAPER, BLUE, GREEN, LINEN = "Interiores 152 | papel cru", "Interiores 152 | pano azul", "Interiores 152 | cerâmica verde", "Interiores 152 | tecido cru"
CLAY, CHINA = "Interiores 152 | barro", "Interiores 152 | louça clara"
RX = lambda a: Matrix.Rotation(math.radians(a), 4, "X")
RY = lambda a: Matrix.Rotation(math.radians(a), 4, "Y")
RZ = lambda a: Matrix.Rotation(math.radians(a), 4, "Z")


def sofa():
    """Sofá de madeira de dois lugares, 1,45 × 0,75 × 0,82: estrutura escura, assento e encosto de pano azul,
    braços de madeira e uma manta de tecido cru dobrada num canto. Costas em Y = 0."""
    parts = [box("base", (0, -.38, .2), (1.45, .72, .16), DARK),
             box("encosto_madeira", (0, -.05, .55), (1.45, .08, .55), DARK)]
    for x in (-.68, .68):
        parts.append(box("braco", (x, -.38, .45), (.09, .72, .14), WOOD))
        parts.append(box("braco_lado", (x, -.38, .3), (.07, .66, .26), DARK))
        for y in (-.06, -.7):
            parts.append(box("pe", (x, y, .06), (.06, .06, .12), DARK))
    for x in (-.32, .32):
        parts.append(box("assento", (x, -.4, .34), (.6, .6, .13), BLUE))
        parts.append(box("almofada", (x, -.15, .6), (.58, .12, .4), BLUE, RX(-12)))
    parts.append(box("manta", (.45, -.42, .42), (.42, .4, .04), LINEN))
    return parts


def ledger_sideboard():
    """Aparador com as contas da venda, 1,4 × 0,42 × 0,86: três portas, livro-caixa aberto, pilha de cadernos
    de contas amarrados, lata de moedas e lápis. Costas em Y = 0. Objeto de missão."""
    parts = [box("corpo", (0, -.21, .41), (1.4, .42, .74), WOOD),
             box("tampo", (0, -.22, .8), (1.46, .46, .04), DARK),
             box("rodape", (0, -.2, .03), (1.36, .38, .06), DARK)]
    for x in (-.45, 0, .45):
        parts.append(box("porta", (x, -.423, .42), (.42, .01, .6), DARK))
        parts.append(box("puxador", (x + .15, -.44, .5), (.02, .03, .08), IRON))
    parts += [box("livro_caixa_e", (-.2, -.25, .83), (.26, .34, .025), PAPER, RY(4)),
              box("livro_caixa_d", (.07, -.25, .83), (.26, .34, .025), PAPER, RY(-4)),
              box("capa", (-.065, -.25, .815), (.56, .36, .01), DARK),
              box("lapis", (.1, -.32, .85), (.16, .012, .012), OLIVE, RZ(20))]
    for k in range(4):
        parts.append(box("caderno", (-.52, -.2, .835 + k * .03), (.24, .3, .028), (BLUE, PAPER, GREEN, PAPER)[k], RZ(k * 4 - 6)))
    parts.append(box("barbante", (-.52, -.2, .89), (.02, .31, .125), LINEN))
    parts += [cylinder("lata", (.48, -.22, .88), .07, .12, IRON, Matrix(), 10),
              cylinder("tampa", (.48, -.22, .945), .072, .012, CLAY, Matrix(), 10),
              box("nota", (.36, -.35, .823), (.12, .08, .004), PAPER, RZ(-15))]
    return parts


def bread_basket():
    """Cesto de pão sobre um banquinho, 0,46 × 0,42 × 0,72: cesto de vime com pães redondos e compridos e um
    pano de tecido cru por cima. Costas em Y = 0."""
    parts = [box("assento", (0, -.21, .44), (.42, .38, .04), WOOD)]
    for x in (-.17, .17):
        for y in (-.05, -.37):
            parts.append(box("pe", (x, y, .21), (.04, .04, .42), WOOD))
    parts += [box("travessa", (0, -.21, .14), (.36, .03, .03), WOOD),
              cylinder("cesto", (0, -.21, .53), .2, .14, OLIVE, Matrix(), 12),
              cylinder("borda", (0, -.21, .6), .215, .03, WOOD, Matrix(), 12),
              box("alca", (0, -.21, .69), (.03, .3, .02), OLIVE),
              box("alca_e", (0, -.06, .64), (.03, .02, .1), OLIVE),
              box("alca_d", (0, -.36, .64), (.03, .02, .1), OLIVE)]
    for x, y in ((-.08, -.14), (.08, -.26), (-.06, -.29)):
        parts.append(cylinder("pao", (x, y, .63), .075, .07, CLAY, Matrix(), 10))
    parts += [cylinder("bisnaga", (.07, -.13, .64), .04, .28, CLAY, RY(90) @ RX(25), 8),
              box("pano", (-.1, -.2, .655), (.2, .24, .012), LINEN, RZ(18))]
    return parts


def order_shelf():
    """Estante baixa dos cadernos de pedidos de Rita, 1,0 × 0,32 × 0,95: duas prateleiras de cadernos em pé,
    um caderno aberto em cima com a lista do dia, pote de lápis e uma lousinha. Costas em Y = 0. Objeto de missão."""
    parts = [box("lado_e", (-.49, -.16, .475), (.03, .32, .95), WOOD),
             box("lado_d", (.49, -.16, .475), (.03, .32, .95), WOOD),
             box("fundo", (0, -.012, .475), (.96, .02, .93), DARK),
             box("tampo", (0, -.17, .94), (1.02, .34, .03), WOOD)]
    for z in (.04, .48):
        parts.append(box("prateleira", (0, -.16, z), (.96, .3, .025), WOOD))
    colors = (BLUE, PAPER, GREEN, CLAY, PAPER, BLUE)
    for row, z in enumerate((.18, .62)):
        x = -.42
        for k in range(11):
            h = .22 + ((k + row) % 3) * .025
            parts.append(box("caderno", (x, -.16, z - .12 + h / 2 + .01), (.035, .22, h), colors[(k + row * 2) % 6]))
            x += .045
        parts.append(box("caixa_recibos", (.28, -.16, z - .02), (.3, .22, .16), DARK))
    parts += [box("caderno_aberto_e", (-.12, -.18, .96), (.2, .26, .012), PAPER, RY(3)),
              box("caderno_aberto_d", (.09, -.18, .96), (.2, .26, .012), PAPER, RY(-3)),
              cylinder("pote_lapis", (.36, -.12, 1.0), .04, .1, CLAY, Matrix(), 8),
              box("lapis1", (.35, -.12, 1.07), (.01, .01, .14), OLIVE, RX(8)),
              box("lapis2", (.37, -.12, 1.07), (.01, .01, .14), OLIVE, RY(-10)),
              box("lousinha", (-.34, -.04, 1.13), (.26, .02, .36), "Interiores 152 | ardósia", RX(-12))]
    return parts


def alarm_nightstand():
    """Criado-mudo com despertador, 0,44 × 0,38 × 0,7: gaveta, prateleira de baixo, despertador de dois sinos,
    copo d'água e uma lamparina. Costas em Y = 0."""
    parts = [box("corpo", (0, -.19, .34), (.44, .38, .6), WOOD),
             box("tampo", (0, -.19, .655), (.46, .4, .03), DARK),
             box("gaveta", (0, -.383, .52), (.38, .01, .15), DARK),
             box("puxador", (0, -.395, .52), (.06, .02, .02), IRON),
             box("vao", (0, -.383, .25), (.38, .01, .3), DARK)]
    for x in (-.19, .19):
        parts.append(box("pe", (x, -.19, .02), (.04, .34, .04), DARK))
    parts += [cylinder("relogio", (-.08, -.22, .75), .065, .04, IRON, RX(90), 14),
              cylinder("mostrador", (-.08, -.243, .75), .052, .005, CHINA, RX(90), 14)]
    for x in (-.12, -.04):
        parts.append(cylinder("sino", (x, -.22, .83), .025, .02, IRON, Matrix(), 8))
    parts += [box("pe_relogio_e", (-.12, -.22, .68), (.012, .012, .04), IRON),
              box("pe_relogio_d", (-.04, -.22, .68), (.012, .012, .04), IRON),
              cylinder("copo", (.1, -.2, .71), .03, .08, "Interiores 152 | cerâmica verde", Matrix(), 8),
              cylinder("lamparina", (.13, -.08, .7), .04, .06, CLAY, Matrix(), 8)]
    return parts


os.makedirs(OUT, exist_ok=True)
done = [export("utensilios_cozinha", library_meshes("Interior | utensílios de cozinha"))]
done += [export("sofa", sofa()), export("aparador_contas", ledger_sideboard()), export("cesto_pao", bread_basket()),
         export("estante_cadernos_pedidos", order_shelf()), export("criado_despertador", alarm_nightstand())]
bpy.data.libraries.write(SOURCE, {scene}, fake_user=True)
for obj in done:
    print("PECA", obj.name, [round(v, 2) for v in obj.dimensions], [round(v, 2) for v in obj.location],
          [m.name for m in obj.data.materials])
