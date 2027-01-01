"""Objetos de vasculhar, de Maura e da mesa da festa (spec 256).

Uso: Blender -b --factory-startup --python Source/Blender/Procurar256/procurar.py [-- só estes nomes]
Também roda com o módulo `bpy` do pip. Reaproveita Shape, export, ícone e paleta de Missoes243 (sem regravá-los).
Grava a fonte .blend ao lado, um FBX por objeto em Resources/Missions e os ícones em Resources/IslandUI.
Pivô na base, no centro; frente do objeto em -Y.
"""
import json
import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
BASE = HERE.parent / "Missoes243/missoes.py"
kit = {"__file__": str(BASE), "__name__": "missoes243"}
exec(compile(BASE.read_text(encoding="utf-8").rsplit("\nmain()", 1)[0], str(BASE), "exec"), kit)
OUT, ICONS = kit["OUT"], kit["ICONS"]
WOOD, IRON = kit["WOOD"], kit["IRON"]
ONLY = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def flat(tone, side):
    """Cores de uma caixa: topo numa, o resto em outra."""
    return [tone, side, side, side, side, side]


def slab(s, w, d, z, h, tones, at=(0, 0), turn=0):
    return s.box((w, d, h), (at[0], at[1], z + h / 2), tones, turn=(0, 0, turn))


def line(s, points, radius, tones, sides=4):
    for a, b in zip(points, points[1:]):
        s.rod(a, b, radius, tones, sides)


# --- Maura: tudo inteiro e bem feito ---

def Agulha_Osso(s):
    # Lançadeira de rede deitada ao longo de X: ponta à direita, cabo largo com o M à esquerda.
    bone = ["pale", "pale_shade", "pale_shade"]
    s.prism([(-.09, -.022), (-.082, -.026), (-.012, -.026), (.002, -.017), (.002, .017), (-.012, .026), (-.082, .026), (-.09, .022),
             (-.078, 0)], 0, .012, bone)
    for y in (-1, 1):
        s.prism([(0, y * .017), (.048, y * .017), (.09, 0), (.055, y * .006), (.048, y * .008), (0, y * .008)], 0, .012, bone)
    s.prism([(0, -.003), (.035, -.003), (.045, 0), (.035, .003), (0, .003)], 0, .010, bone)
    m = [(-.062, -.016), (-.062, .016), (-.048, -.003), (-.034, .016), (-.034, -.016)]
    for (x0, y0), (x1, y1) in zip(m, m[1:]):
        long = math.hypot(x1 - x0, y1 - y0)
        s.box((long + .003, .0045, .002), ((x0 + x1) / 2, (y0 + y1) / 2, .0125), "wood_dark", turn=(0, 0, math.degrees(math.atan2(y1 - y0, x1 - x0))))


def Pote_Sementes(s):
    s.tube([(.036, 0), (.054, .022), (.056, .05), (.042, .086), (.036, .094)], 12, ["clay", "clay", "clay_light", "clay"], rows=True)
    s.tube([(.041, .087), (.046, .096), (.038, .112), (.018, .12), (0, .121)], 12, ["blue", "blue_dark"])
    s.loop(.0425, .004, "paper", 12, at=(0, 0, .093))
    for x, z in ((-.018, .062), (.012, .066)):
        s.rod((x * .5, -.044, .093), (x, -.060, z), .0032, "paper", 4)
    s.box((.012, .01, .01), (0, -.045, .093), "paper_shade")


def Manta_Bordada(s):
    slab(s, .35, .27, 0, .032, flat("cloth_dark", "cloth_dark"))
    slab(s, .34, .26, .032, .030, flat("cloth", "cloth"))
    slab(s, .33, .25, .062, .022, flat("cloth", "cloth_dark"))
    # Barra bordada na frente e nas pontas.
    for y in (-.096, .096):
        s.box((.33, .036, .004), (0, y, .085), "pale")
        for i in range(8):
            s.box((.02, .02, .004), (-.14 + i * .04, y, .0875), "red" if i % 2 else "gold", turn=(0, 0, 45))
    for x in (-.150, .150):
        s.box((.018, .156, .004), (x, 0, .085), "pale")
        s.box((.006, .156, .004), (x, 0, .0875), "red")
    s.box((.33, .005, .012), (0, -.1265, .073), "pale")
    for i in range(7):
        s.box((.018, .007, .012), (-.138 + i * .046, -.127, .073), "gold" if i % 2 else "red")


def Caneca_Colada(s):
    s.tube([(0, 0), (.040, 0), (.046, .098), (.039, .098), (.036, .012), (0, .012)], 12,
           ["clay", "clay", "clay_light", "wood_dark", "wood_dark"], rows=True, phase=math.pi / 12)
    line(s, [(.040, 0, .078), (.068, 0, .072), (.070, 0, .038), (.040, 0, .026)], .0075, ["clay", "clay_light"], 6)
    # Emenda do conserto, em zigue-zague na frente.
    way = [(-.004, .097), (.008, .078), (-.007, .060), (.006, .042), (-.005, .022), (.003, .002)]
    for (x0, z0), (x1, z1) in zip(way, way[1:]):
        y0, y1 = (-(.040 + .006 * z / .098) * math.cos(math.pi / 12) - .0008 for z in (z0, z1))
        s.rod((x0, y0, z0), (x1, y1, z1), .0028, "pale", 4)
    for x, z in ((.001, .087), (.000, .051), (-.001, .012)):
        s.box((.022, .003, .004), (x, -(.040 + .006 * z / .098) * math.cos(math.pi / 12) - .001, z), "ink", turn=(0, 20, 0))


def Tampa_Vasilha(s):
    s.tube([(.118, 0), (.130, .008), (.130, .022), (.112, .030), (.06, .046), (0, .052)], 16,
           ["clay", "clay", "clay_light", "clay", "clay_light"], rows=True)
    s.loop(.084, .004, "wood", 16, at=(0, 0, .039))
    s.tube([(.024, .048), (.018, .066), (.032, .076), (.028, .090), (0, .095)], 10, ["clay", "clay", "clay_light", "clay_light"], rows=True)


# --- Investigação ---

def paper(s, w, d, at, turn=(0, 0, 0), lines=0, tone="paper"):
    """Folha fina com linhas escritas."""
    from mathutils import Euler
    s.box((w, d, .003), at, flat(tone, "paper_shade"), turn=turn)
    way = Euler([math.radians(a) for a in turn]).to_matrix()
    for i in range(lines):
        off = way @ Vector((-w * .06 * (i % 2), d * .32 - i * d * .64 / max(1, lines - 1), .0024))
        s.box((w * (.72 - .12 * (i % 3 == 2)), d * .045, .0016), Vector(at) + off, "ink", turn=turn)


def Cesto_Papeis(s):
    s.tube([(0, 0), (.095, 0), (.112, .045), (.122, .09), (.132, .135), (.116, .135), (.096, .014), (0, .014)], 12,
           ["wood", "wood_light"])
    s.loop(.126, .010, ["wood_dark", "wood"], 12, at=(0, 0, .138))
    rng = random.Random(5)
    for i in range(5):
        a = math.tau * i / 5
        x, y = .055 * math.cos(a), .055 * math.sin(a)
        paper(s, .040, .15, (x, y, .125 + rng.uniform(-.01, .025)), turn=(rng.uniform(35, 65), rng.uniform(-14, 14), math.degrees(a) + 90), lines=1,
              tone="paper" if i % 3 else "paper_shade")
    paper(s, .036, .10, (.06, -.145, .003), turn=(0, 0, 64), lines=1)
    paper(s, .032, .08, (-.085, -.13, .003), turn=(0, 0, -35), lines=1)


def Rede_Fio(s):
    # Panos de rede dobrados; a malha é o cordame claro sobre o fundo escuro.
    slab(s, .40, .28, 0, .030, "blue_dark", turn=3)
    slab(s, .37, .25, .030, .028, "blue_dark", at=(.008, .008), turn=-4)
    z = .061
    for k in range(-3, 4):
        for way in (-1, 1):
            x0, x1 = k * .075 - way * .11, k * .075 + way * .11
            y0, y1 = -.11, .11
            lo, hi = -.17, .17
            if x0 != x1:
                ends = sorted((max(0, min(1, (edge - x0) / (x1 - x0))) for edge in (lo, hi)))
                if ends[1] - ends[0] < .05:
                    continue
                a, b = ((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, z) for t in ends)
                s.rod(a, b, .0042, "blue" if way > 0 else "moss", 3)
    line(s, [(-.19, -.125, .058), (.19, -.125, .058)], .008, "pale_shade", 5)
    for x in (-.13, -.02, .09):
        s.tube([(.014, -.022), (.022, 0), (.014, .022)], 6, ["wood_light", "clay"], at=(x, -.125, .066), turn=(0, 90, 0))
    # O fio solto: sai do pano, cai pela frente e se estende no chão.
    line(s, [(.06, -.04, .066), (.11, -.12, .074), (.125, -.150, .045), (.13, -.165, .006), (.09, -.20, .005), (.15, -.225, .005),
             (.21, -.205, .005), (.235, -.23, .005)], .0048, "gold")


def Cartas_Amassadas(s):
    for seed, size, x, y in ((3, .052, -.085, -.035), (8, .046, .02, -.075), (13, .049, -.045, .065)):
        made = s.boulder((size, size * .95, size * .85), ("paper", "paper_shade", "clay_light"), seed, at=(x, y, size * .8), detail=2)
        rng = random.Random(seed * 7)
        middle = Vector((x, y, size * .8))
        for v in made:
            v.co = middle + (v.co - middle) * rng.uniform(.74, 1.12)
    # Folha meio aberta: duas metades vincadas.
    paper(s, .062, .15, (.069, .025, .016), turn=(0, -16, 12), lines=5)
    paper(s, .062, .15, (.127, .037, .014), turn=(0, 13, 12), lines=5)


def Caderno_Aberto(s):
    slab(s, .28, .20, 0, .008, flat("blue", "blue_dark"))
    for side in (-1, 1):
        s.box((.128, .182, .016), (side * .065, 0, .015), flat("paper", "paper_shade"), turn=(0, side * 3, 0))
        for i in range(8):
            w = .10 - .02 * (i % 3 == 2) - (.035 if side > 0 and i > 4 else 0)
            if side > 0 and i > 6:
                continue
            s.box((w, .0055, .0025), (side * .066 - (.10 - w) / 2, .066 - i * .019, .0238), "ink", turn=(0, side * 3, 0))
    s.box((.006, .19, .006), (0, 0, .020), "blue_dark")
    line(s, [(.006, .06, .025), (.014, -.095, .025), (.018, -.125, .004)], .004, "red")


def Gaveta_Papeis(s):
    slab(s, .32, .23, 0, .012, flat("wood_dark", "wood_dark"))
    for y in (-.109, .109):
        s.box((.32, .016, .06), (0, y, .038), flat("wood_light", "wood"))
    for x in (-.152, .152):
        s.box((.016, .202, .052), (x, 0, .034), flat("wood_light", "wood"))
    s.tube([(.008, 0), (.017, .012), (.012, .022), (0, .024)], 8, "brass", at=(0, -.117, .038), turn=(90, 0, 0))
    paper(s, .16, .17, (-.055, .005, .016), turn=(0, 0, 6), lines=5)
    paper(s, .14, .17, (.06, -.005, .022), turn=(0, 0, -9), lines=4, tone="paper_shade")
    paper(s, .11, .08, (-.02, -.035, .028), turn=(0, 0, 17), lines=3)
    # Lápis atravessado.
    s.rod((-.07, .075, .040), (.085, .015, .040), .0085, ["gold", "brass"], 6)
    s.rod((.085, .015, .040), (.108, .006, .040), .0065, "wood_light", 6)
    s.rod((.106, .0068, .040), (.118, .0022, .040), .0028, "ink", 4)
    s.rod((-.086, .0812, .040), (-.07, .075, .040), .0092, "red", 6)


def Mala_Aberta(s):
    leather, trim = flat("wood", "wood_dark"), "brass"
    slab(s, .45, .28, 0, .018, leather)
    for y in (-.132, .132):
        s.box((.45, .016, .09), (0, y, .055), leather)
    for x in (-.217, .217):
        s.box((.016, .248, .09), (x, 0, .055), leather)
    # Tampa presa atrás, meio aberta.
    a = math.radians(52)
    def lid(u, v, w=0):
        return (u, .14 - v * math.cos(a) - w * math.sin(a), .10 + v * math.sin(a) - w * math.cos(a))
    s.box((.45, .28, .022), lid(0, .14, -.011), ["wood_dark", "wood", "wood", "wood", "wood", "paper_shade"], turn=(-52, 0, 0))
    for x in (-.14, .14):
        s.box((.026, .284, .026), lid(x, .14, -.011), "wood_light", turn=(-52, 0, 0))
    # Roupas.
    s.box((.20, .23, .07), (-.10, 0, .052), flat("blue", "blue_dark"), turn=(0, 0, 3))
    s.box((.19, .22, .065), (.105, .005, .05), flat("pale", "pale_shade"), turn=(0, 0, -4))
    s.box((.17, .13, .03), (.02, .02, .096), flat("red", "red_dark"), turn=(0, 0, 14))
    # Uma manga caindo pela frente.
    s.box((.075, .15, .018), (-.09, -.075, .104), flat("cloth", "cloth_dark"), turn=(8, 0, 0))
    s.box((.075, .018, .075), (-.09, -.149, .067), flat("cloth", "cloth_dark"))
    for x in (-.13, .13):
        s.box((.032, .01, .036), (x, -.143, .075), trim)
    line(s, [(-.055, -.14, .052), (-.04, -.165, .052), (.04, -.165, .052), (.055, -.14, .052)], .009, "ink", 5)


def Martelo_Ivo(s):
    # Deitado ao longo de X: cabeça à direita, face quadrada atrás e cunha na frente.
    z = .024
    s.rod((-.15, 0, z), (.125, 0, z), .0135, ["wood_light", "wood"], 7)
    s.rod((-.153, 0, z), (-.062, 0, z), .0175, ["wood_dark", "wood"], 7)
    s.box((.048, .06, .048), (.125, .0, z), IRON)
    s.box((.056, .045, .044), (.125, .052, z), IRON)
    s.prism([(.102, -.03), (.103, -.055), (.119, -.105), (.131, -.105), (.147, -.055), (.148, -.03)], z - .018, z + .018,
            ["iron_light", "iron", "iron_dark"])
    s.box((.022, .022, .006), (.125, 0, z + .025), "wood_light")


def sack(s, x, y, z, r, h, tone, open_top, seed):
    if open_top:
        # Boca enrolada (faixa clara) com as sementes à vista.
        s.tube([(r * .8, 0), (r, h * .35), (r * .86, h * .84), (r * .93, h * .92)], 8, [tone, tone, "paper"], at=(x, y, z), squash=.9, phase=.4, rows=True)
        rng = random.Random(seed)
        for i in range(5):
            a, d = math.tau * i / 4, 0 if i == 4 else r * .48
            s.tube([(.015, 0), (0, .014 if i == 4 else .009)], 4, rng.choice(["gold", "brass"]),
                   at=(x + d * math.cos(a), y + d * math.sin(a), z + h * .92), phase=rng.uniform(0, 2))
    else:
        s.tube([(r * .8, 0), (r, h * .35), (r * .92, h * .72), (r * .3, h * .9), (r * .48, h * 1.03), (0, h * 1.04)], 8,
               [tone, tone, tone, "red_dark", "pale_shade"], at=(x, y, z), squash=.9, phase=.4, rows=True)


def Caixa_Colheita(s):
    slab(s, .40, .30, 0, .022, flat("wood", "wood_dark"))
    for x in (-.188, .188):
        for y in (-.138, .138):
            s.box((.03, .03, .17), (x, y, .087), flat("wood_dark", "wood_dark"))
    for z in (.052, .128):
        for y in (-.144, .144):
            s.box((.40, .014, .055), (0, y, z), flat("wood_light", "wood"))
    for x in (-.194, .194):
        s.box((.014, .276, .11), (x, 0, .09), flat("wood_light", "wood"))
    sack(s, -.085, -.03, .02, .085, .22, "clay_light", True, 2)
    sack(s, .09, -.045, .02, .078, .19, "paper_shade", True, 4)
    sack(s, .03, .075, .02, .08, .22, "clay", False, 6)


def Berco(s):
    wood = flat("wood_light", "wood_light")
    for x in (-.33, .33):
        for y in (-.19, .19):
            s.box((.044, .044, .52), (x, y, .26), ["clay_light", "wood_light", "wood", "wood_light", "wood", "wood"])
            s.tube([(.026, 0), (.031, .022), (0, .04)], 8, "wood", at=(x, y, .52))
    slab(s, .64, .36, .14, .025, flat("wood", "wood_dark"))
    for y in (-.19, .19):
        s.box((.62, .03, .04), (0, y, .17), wood)
    s.box((.62, .032, .038), (0, .19, .43), wood)
    # Na frente falta a grade: o trilho de cima está só de um lado e há ripas por pregar.
    for i in range(7):
        s.box((.026, .018, .24), (-.25 + i * .083, .19, .29), wood)
    for i in range(3):
        s.box((.026, .018, .24), (-.25 + i * .083, -.19, .29), wood)
    for x in (-.33, .33):
        s.box((.026, .34, .17), (x, 0, .33), flat("wood_light", "wood"))
        s.box((.03, .34, .038), (x, 0, .45), wood)
    s.box((.28, .03, .036), (-.18, -.19, .42), wood, turn=(0, 7, 0))
    s.box((.026, .25, .018), (.14, -.27, .009), wood, turn=(0, 0, 68))
    s.box((.026, .24, .018), (.17, -.31, .009), wood, turn=(0, 0, 82))


def Bone_Caio(s):
    s.tube([(.072, 0), (.074, .022), (.064, .05), (.040, .072), (0, .082)], 12, ["blue", "blue", "blue", "blue"], squash=1.05, phase=math.pi / 12)
    s.loop(.073, .0045, "blue_dark", 12, at=(0, 0, .005))
    # Aba para a frente.
    s.prism([(-.062, -.045), (-.064, -.082), (-.045, -.112), (-.018, -.127), (.018, -.127), (.045, -.112), (.064, -.082), (.062, -.045)],
            .002, .013, ["blue", "blue_dark", "blue_dark"])
    s.tube([(.010, .079), (.008, .090), (0, .092)], 8, "blue_dark")
    for a in (210, 270, 330, 30, 90, 150):
        c, n = math.cos(math.radians(a)), math.sin(math.radians(a))
        line(s, [(.0745 * c, .078 * n, .022), (.065 * c, .068 * n, .051), (.041 * c, .043 * n, .073), (0, 0, .083)], .0022, "blue_dark", 3)


def button(s, x, y, z, r, tone, tilt):
    s.tube([(r, 0), (r, .0045)], 6, tone, at=(x, y, z), turn=(tilt, 0, 0))
    for dx in (-r * .3, r * .3):
        s.box((r * .24, r * .24, .0016), (x + dx, y, z + .0052), "ink", turn=(tilt, 0, 0))


def hook(s, x, y, z, turn):
    c, n = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    pts = [(-.022, 0), (.014, 0), (.022, .007), (.018, .016), (.008, .014)]
    line(s, [(x + a * c - b * n, y + a * n + b * c, z) for a, b in pts], .0021, "iron_dark", 3)


def Lata_Botoes(s):
    s.tube([(0, 0), (.06, 0), (.062, .018), (.062, .027), (.06, .045), (.053, .045), (.053, .020), (0, .020)], 12,
           ["iron_light", "red", "gold", "red", "iron_light", "iron", "iron"], rows=True)
    for x, y, z, r, tone, tilt in ((-.022, -.018, .024, .017, "blue", 8), (.020, -.022, .028, .015, "gold", -10), (.024, .016, .023, .018, "pale", 6),
                                   (-.006, .004, .031, .016, "red", 12)):
        button(s, x, y, z, r, tone, tilt)
    hook(s, -.032, .004, .036, 70)
    hook(s, .008, .028, .038, 10)
    hook(s, .030, -.004, .037, -60)


# --- Festa ---

def bloom(s, base, top, tone, heart):
    s.rod(base, top, .0032, "green", 3)
    x, y, z = top
    petals = [((.027 if i % 2 == 0 else .012) * math.cos(math.tau * i / 8), (.027 if i % 2 == 0 else .012) * math.sin(math.tau * i / 8))
              for i in range(8)]
    s.prism(petals, 0, .005, [tone, tone, tone], at=(x, y, z), turn=(32, 0, 0))
    s.tube([(.009, 0), (0, .008)], 4, heart, at=(x, y - .002, z + .004), turn=(32, 0, 0))


def Jarra_Flores(s):
    s.tube([(0, 0), (.045, 0), (.062, .03), (.060, .06), (.040, .09), (.047, .108), (.039, .108), (.033, .09), (0, .086)], 10,
           ["blue_dark", "blue", "blue", "pale", "blue", "blue_dark", "blue_dark", "ink"], rows=True)
    line(s, [(.043, 0, .096), (.078, 0, .088), (.078, 0, .052), (.058, 0, .042)], .0075, ["blue", "blue_dark"], 3)
    for i, (x, y, z) in enumerate(((-.07, -.01, .17), (-.02, -.045, .18), (.055, -.02, .17), (.005, .015, .215),
                                   (-.035, .035, .195))):
        tone, heart = (("gold", "wood"), ("pale", "gold"), ("red", "gold"), ("cloth", "flame"))[i % 4]
        bloom(s, (x * .2, y * .2, .088), (x, y, z), tone, heart)
    for a in (20, 150, 300):
        s.prism([(0, 0), (.035, -.016), (.075, 0), (.035, .016)], 0, .004, ["leaf", "green", "green"], at=(0, 0, .108), turn=(0, -28, a))


def Vela_Mesa(s):
    s.tube([(0, 0), (.045, 0), (.072, .016), (.064, .018), (.043, .010), (0, .010)], 14,
           ["pale_shade", "blue", "blue", "pale", "pale"], rows=True)
    s.tube([(.030, .009), (.030, .104), (.024, .108), (0, .102)], 12, ["paper", "pale", "paper"], rows=True)
    for a, low in ((250, .06), (310, .082), (150, .075)):
        c, n = math.cos(math.radians(a)), math.sin(math.radians(a))
        s.rod((.029 * c, .029 * n, .106), (.031 * c, .031 * n, low), .0045, "paper", 5)
        s.tube([(0, -.008), (.0065, 0), (0, .006)], 6, "paper", at=(.031 * c, .031 * n, low))
    line(s, [(0, 0, .10), (0, 0, .117), (.005, -.003, .126)], .0025, "ink")


def Toalha_Remendada(s):
    slab(s, .35, .25, 0, .022, flat("pale_shade", "pale_shade"))
    slab(s, .34, .24, .022, .020, flat("pale", "pale"))
    slab(s, .33, .23, .042, .016, flat("pale", "pale_shade"))
    for x, y, w, d, tone, turn in ((-.09, .035, .09, .085, "red", 8), (.075, .045, .10, .07, "blue", -12), (.035, -.052, .075, .075, "leaf", 20),
                                   (-.085, -.065, .065, .055, "gold", -6), (.125, -.045, .05, .065, "cloth", 4)):
        s.box((w, d, .004), (x, y, .059), tone, turn=(0, 0, turn))
        c, n = math.cos(math.radians(turn)), math.sin(math.radians(turn))
        for u, v, across in ((0, d / 2, True), (0, -d / 2, True), (w / 2, 0, False), (-w / 2, 0, False)):
            s.box((.005, .018, .002) if across else (.018, .005, .002), (x + u * c - v * n, y + u * n + v * c, .0615), "ink", turn=(0, 0, turn))
    s.box((.07, .006, .038), (.06, -.1265, .023), "red")


THINGS = {f.__name__: f for f in (Agulha_Osso, Pote_Sementes, Manta_Bordada, Caneca_Colada, Tampa_Vasilha, Cesto_Papeis, Rede_Fio, Cartas_Amassadas,
                                  Caderno_Aberto, Gaveta_Papeis, Mala_Aberta, Martelo_Ivo, Caixa_Colheita, Berco, Bone_Caio, Lata_Botoes,
                                  Jarra_Flores, Vela_Mesa, Toalha_Remendada)}
# Ícone: objeto, giro para mostrar a melhor face.
ITEMS = {"Agulha_Osso": (12, 0, 36)}


def ground(thing):
    """Pivô na base, no centro."""
    co = [v.co.copy() for v in thing.data.vertices]
    low = Vector([min(p[i] for p in co) for i in range(3)])
    high = Vector([max(p[i] for p in co) for i in range(3)])
    shift = Vector(((low.x + high.x) / 2, (low.y + high.y) / 2, low.z))
    for v in thing.data.vertices:
        v.co -= shift


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    material = bpy.data.materials.new("Missoes243")
    material.use_nodes = True
    texture = material.node_tree.nodes.new("ShaderNodeTexImage")
    texture.image, texture.interpolation = bpy.data.images.load(str(OUT / "Missoes243_Paleta.png")), "Closest"
    shader = next(n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Roughness"].default_value = .9
    material.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    camera = kit["studio"]()
    for name, build in THINGS.items():
        if ONLY and name not in ONLY:
            continue
        shape = kit["Shape"]()
        build(shape)
        thing = shape.finish(name, material)
        ground(thing)
        bpy.context.view_layer.update()
        kit["export"](thing)
        if name in ITEMS:
            kit["icon"](thing, ITEMS[name], camera, name)
    # Na fonte, os objetos ficam em fila para editar.
    for i, thing in enumerate(o for o in bpy.context.scene.objects if o.type == "MESH"):
        thing.hide_render = False
        thing.location = (i % 5 * 1.0, -(i // 5) * 1.0, 0)
    if not ONLY:
        bpy.context.preferences.filepaths.save_version = 0
        texture.image.filepath = "//../../../Freyja/Assets/_Project/Resources/Missions/Missoes243_Paleta.png"
        bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "Procurar256.blend"), relative_remap=True)


main()
