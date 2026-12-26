"""Objetos das missões da campanha (spec 243): alavanca, registro, bomba, comporta, fruta, pedras do degrau, rochas etc.

Uso: Blender -b --factory-startup --python Source/Blender/Missoes243/missoes.py [-- só estes nomes]
Grava a fonte .blend ao lado, um FBX por objeto e a paleta em Resources/Missions e os ícones em Resources/IslandUI.
Todos usam uma textura de paleta, uma cor por face. Origem no chão ou no eixo de giro; frente do objeto em -Y.
"""
import json
import math
import random
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

SOURCE = Path(__file__).resolve().parent
PROJECT = SOURCE.parents[2] / "Freyja/Assets/_Project"
OUT = PROJECT / "Resources/Missions"
ICONS = PROJECT / "Resources/IslandUI"
ONLY = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

COLORS = {
    "wood": "8A5F3A", "wood_light": "AD7C4C", "wood_dark": "5E3E27", "iron": "5B5F66", "iron_light": "8B9199", "iron_dark": "3A3D44",
    "stone": "8F8A80", "stone_light": "B4AD9F", "stone_dark": "66625B", "pale": "E6DCC2", "pale_shade": "C9BC9B", "red": "C4473A",
    "red_dark": "8E2F2A", "gold": "E2A93B", "brass": "C08A3A", "green": "5F8F4A", "leaf": "7DB05A", "orange": "F08A3C",
    "blush": "D9543F", "clay": "C99B73", "clay_light": "E0BC97", "cloth": "7C6A9A", "cloth_dark": "5C4D78", "paper": "F1E3C0",
    "paper_shade": "D8C49A", "ink": "3B3034", "blue": "3F7F96", "blue_dark": "28566B", "flame": "FFC75A", "flame_core": "FFF0B8",
    "moss": "6C7B4A", "rock": "6E6A72", "rock_light": "8D8890", "rock_dark": "4C4952",
}
NAMES = list(COLORS)
CELL = 4


def rgb(code):
    return tuple(int(code[i:i + 2], 16) / 255 for i in (0, 2, 4))


def palette():
    image = bpy.data.images.new("Missoes243", len(NAMES) * CELL, CELL)
    pixels = []
    for _ in range(CELL):
        for name in NAMES:
            pixels += [*rgb(COLORS[name]), 1.0] * CELL
    image.pixels = pixels
    image.filepath_raw = str(OUT / "Missoes243_Paleta.png")
    image.file_format = "PNG"
    image.save()
    return image


class Shape:
    """Malha feita de peças simples, cada face com uma cor da paleta."""

    def __init__(self):
        self.bm = bmesh.new()
        self.tone = {}

    def paint(self, faces, tones):
        tones = [tones] if isinstance(tones, str) else tones
        for i, face in enumerate(faces):
            self.tone[face] = tones[i % len(tones)]
        return faces

    def place(self, verts, at=(0, 0, 0), turn=(0, 0, 0)):
        matrix = Matrix.Translation(at) @ Euler([math.radians(a) for a in turn]).to_matrix().to_4x4()
        bmesh.ops.transform(self.bm, matrix=matrix, verts=verts)

    def grown(self, act):
        before = set(self.bm.faces)
        act()
        return [f for f in self.bm.faces if f not in before]

    def box(self, size, at, tones, turn=(0, 0, 0), top=1.0):
        """Caixa centrada; `top` estreita a face de cima. Faces: topo na 1ª cor, fundo na última, lados nas demais."""
        verts = [self.bm.verts.new((x * size[0] / 2 * (top if z > 0 else 1), y * size[1] / 2 * (top if z > 0 else 1), z * size[2] / 2))
                 for z in (-1, 1) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        quads = [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (3, 2, 1, 0)]
        faces = [self.bm.faces.new([verts[i] for i in q]) for q in quads]
        self.paint(faces, tones)
        self.place(verts, at, turn)
        return verts

    def tube(self, rings, sides, tones, at=(0, 0, 0), turn=(0, 0, 0), squash=1.0, phase=0.0, rows=False):
        """Anéis (raio, altura) ligados e tampados, em torno de Z. Com `rows`, uma cor por anel."""
        loops, verts = [], []
        for radius, height in rings:
            if radius <= 0:
                loops.append([self.bm.verts.new((0, 0, height))])
            else:
                loops.append([self.bm.verts.new((radius * math.cos(math.tau * i / sides + phase),
                                                 radius * squash * math.sin(math.tau * i / sides + phase), height)) for i in range(sides)])
            verts += loops[-1]
        tones = [tones] if isinstance(tones, str) else tones
        for k, (low, high) in enumerate(zip(loops, loops[1:])):
            for i in range(sides):
                j = (i + 1) % sides
                corners = [low[i % len(low)], low[j % len(low)], high[j % len(high)], high[i % len(high)]]
                corners = list(dict.fromkeys(corners))
                self.paint([self.bm.faces.new(corners)], tones[(k if rows else k + i) % len(tones)])
        for loop, way in ((loops[0], -1), (loops[-1], 1)):
            if len(loop) > 1:
                self.paint([self.bm.faces.new(loop[::way])], tones[0])
        self.place(verts, at, turn)
        return verts

    def rod(self, start, end, radius, tones, sides=6):
        start, end = Vector(start), Vector(end)
        verts = self.tube([(radius, 0), (radius, (end - start).length)], sides, tones)
        turn = (end - start).to_track_quat("Z", "Y").to_matrix().to_4x4()
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation(start) @ turn, verts=verts)
        return verts

    def loop(self, radius, thickness, tones, sides=12, at=(0, 0, 0), turn=(0, 0, 0)):
        """Aro em torno de Z, de seção quadrada."""
        verts = []
        rows = [[self.bm.verts.new(((radius + a * thickness) * math.cos(math.tau * i / sides), (radius + a * thickness) * math.sin(math.tau * i / sides), b * thickness))
                 for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for i in range(sides)]
        for i in range(sides):
            for k in range(4):
                face = self.bm.faces.new((rows[i][k], rows[(i + 1) % sides][k], rows[(i + 1) % sides][(k + 1) % 4], rows[i][(k + 1) % 4]))
                self.paint([face], tones[(i + k) % len(tones)] if not isinstance(tones, str) else tones)
            verts += rows[i]
        self.place(verts, at, turn)
        return verts

    def prism(self, outline, low, high, tones, at=(0, 0, 0), turn=(0, 0, 0), shrink=1.0):
        """Contorno em XY erguido em Z."""
        base = [self.bm.verts.new((x, y, low)) for x, y in outline]
        roof = [self.bm.verts.new((x * shrink, y * shrink, high)) for x, y in outline]
        n = len(outline)
        faces = [self.bm.faces.new(roof), self.bm.faces.new(base[::-1])]
        faces += [self.bm.faces.new((base[i], base[(i + 1) % n], roof[(i + 1) % n], roof[i])) for i in range(n)]
        self.paint(faces[:1], tones[0]); self.paint(faces[1:2], tones[-1])
        self.paint(faces[2:], tones[1:] or tones)
        self.place(base + roof, at, turn)
        return base + roof

    def boulder(self, size, tones, seed, at=(0, 0, 0), flat=None, detail=2):
        rng = random.Random(seed)
        made = bmesh.ops.create_icosphere(self.bm, subdivisions=detail, radius=1)["verts"]
        lumps = [(Vector([rng.uniform(-1, 1) for _ in range(3)]).normalized(), rng.uniform(-.24, .3)) for _ in range(9)]
        for v in made:
            way = v.co.normalized()
            v.co = way * (1 + sum(k * max(0, way.dot(d)) ** 4 for d, k in lumps) + rng.uniform(-.04, .04))
            v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
            if flat is not None:
                v.co.z = max(v.co.z, flat)
        faces = list({f for v in made for f in v.link_faces})
        self.bm.normal_update()
        for f in faces:
            lit = f.normal.z * .8 + f.normal.x * .3
            self.tone[f] = tones[0] if lit > .45 else tones[2] if lit < -.15 else tones[1]
        self.place(made, at)
        return made

    def finish(self, name, material):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        uv = self.bm.loops.layers.uv.new("UVMap")
        for face in self.bm.faces:
            x = (NAMES.index(self.tone.get(face, "stone")) + .5) / len(NAMES)
            for corner in face.loops:
                corner[uv].uv = (x, .5)
        mesh = bpy.data.meshes.new(name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        mesh.materials.append(material)
        thing = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(thing)
        return thing


WOOD = ["wood_light", "wood", "wood_dark", "wood", "wood", "wood_dark"]
IRON = ["iron_light", "iron", "iron_dark", "iron", "iron", "iron_dark"]
STONE = ["stone_light", "stone", "stone_dark", "stone", "stone", "stone_dark"]
RED = ["red", "red", "red_dark", "red", "red_dark", "red_dark"]


def Alavanca_Base(s):
    s.box((.62, .5, .12), (0, 0, .06), WOOD)
    s.box((.10, .34, .30), (-.13, 0, .26), IRON)
    s.box((.10, .34, .30), (.13, 0, .26), IRON)
    s.rod((-.2, 0, .34), (.2, 0, .34), .035, "iron_dark")


def Alavanca_Haste(s):
    # Origem no eixo de giro.
    s.rod((0, 0, -.06), (0, 0, .84), .038, ["iron", "iron_light"], 6)
    s.tube([(.05, .8), (.105, .86), (.115, .95), (.07, 1.04)], 8, ["red", "red", "red_dark"])


def Registro_Corpo(s):
    s.rod((0, 0, 0), (0, 0, .95), .10, ["iron", "iron_dark"], 8)
    s.tube([(.16, 0), (.16, .08)], 8, ["iron_light", "iron"])
    s.tube([(.15, .82), (.15, .94), (.09, 1.0)], 8, ["iron_light", "iron"])
    s.rod((0, 0, .88), (0, -.22, .88), .045, "brass")


def Registro_Roda(s):
    # Gira em torno de Y; origem no cubo.
    s.loop(.27, .034, ["red", "red_dark"], 12, turn=(90, 0, 0))
    for k in range(4):
        a = math.tau * k / 8
        s.rod((-.26 * math.cos(a), 0, -.26 * math.sin(a)), (.26 * math.cos(a), 0, .26 * math.sin(a)), .02, "red_dark", 4)
    s.tube([(.06, -.05), (.06, .05)], 8, ["brass", "iron"], turn=(90, 0, 0))


def Bomba_Corpo(s):
    s.box((.9, .7, .14), (0, 0, .07), WOOD)
    s.tube([(.21, .14), (.21, .95), (.25, .95), (.25, 1.05), (.1, 1.12)], 10, ["iron", "iron_light", "iron_dark"])
    s.rod((0, -.18, .74), (0, -.52, .66), .075, ["iron_light", "iron"], 8)
    s.box((.09, .5, .10), (0, .22, 1.16), IRON)


def Bomba_Haste(s):
    # Origem no eixo, atrás do corpo; a mão fica para -Y.
    s.rod((0, .12, -.03), (0, -.98, .16), .038, ["iron", "iron_light"], 6)
    s.rod((0, -.90, .145), (0, -1.16, .19), .058, ["wood_light", "wood"], 6)


def Regua(s):
    s.box((.16, .06, 1.6), (0, 0, .8), ["pale", "pale", "pale_shade", "pale", "pale_shade", "pale_shade"])
    for i in range(1, 8):
        s.box((.16 if i % 2 else .10, .012, .03), (0, -.034, i * .2), "ink" if i != 4 else "red")
    s.box((.24, .1, .08), (0, .01, 1.62), WOOD)


def Comporta_Quadro(s):
    for x in (-.52, .52):
        s.box((.14, .16, 1.5), (x, 0, .75), WOOD)
    s.box((1.26, .18, .14), (0, 0, 1.52), WOOD)
    s.box((1.1, .14, .08), (0, 0, .03), STONE)
    s.rod((0, 0, 1.4), (0, 0, 1.78), .035, "iron")
    s.rod((0, .04, 1.7), (0, -.16, 1.7), .035, "brass")


def Comporta_Folha(s):
    # Origem na base da folha fechada.
    for i in range(4):
        s.box((.88, .06, .19), (0, 0, .10 + i * .2), WOOD if i % 2 else ["wood", "wood_dark", "wood_dark", "wood_dark", "wood_dark", "wood_dark"])
    for x in (-.28, .28):
        s.box((.07, .09, .78), (x, 0, .4), IRON)


def Manivela(s):
    # Encaixa em -Y: origem no eixo.
    s.tube([(.055, -.09), (.055, .07)], 8, ["brass", "iron_light"], turn=(90, 0, 0))
    s.box((.07, .045, .40), (0, -.04, .18), IRON)
    s.rod((0, -.05, .36), (0, -.27, .36), .042, ["wood_light", "wood"], 8)


def Fruta(s):
    s.tube([(0, 0), (.075, .015), (.115, .07), (.12, .13), (.085, .19), (.03, .215), (0, .218)], 10,
           ["blush", "blush", "orange", "orange", "gold", "gold"], squash=.88, rows=True)
    s.rod((0, 0, .21), (.015, 0, .265), .012, "wood_dark", 5)
    s.prism([(0, -.005), (.05, -.035), (.12, -.01), (.05, .03)], .245, .255, ["leaf", "green", "green"], turn=(0, -14, 20))


def Etiqueta(s):
    s.prism([(-.17, -.09), (.10, -.09), (.17, -.03), (.17, .03), (.10, .09), (-.17, .09)], 0, .012, ["paper", "paper_shade", "paper_shade"])
    s.loop(.022, .008, "brass", 8, at=(.125, 0, .014))
    for i, w in enumerate((.17, .13)):
        s.box((w, .016, .004), (-.055, .035 - i * .05, .014), "ink")
    s.box((.22, .012, .004), (-.05, .005, .016), "red", turn=(0, 0, 14))
    s.rod((.13, 0, .016), (.26, .06, .01), .006, "red_dark", 4)


def Tampa(s):
    for i in range(3):
        s.box((.64, .2, .05), (0, (i - 1) * .21, .03), WOOD if i % 2 else ["wood", "wood_dark", "wood_dark", "wood_dark", "wood_dark", "wood_dark"])
    for x in (-.22, .22):
        s.box((.07, .62, .03), (x, 0, .07), IRON)
    s.loop(.08, .014, "iron_light", 8, at=(0, 0, .13), turn=(90, 0, 0))


def Canal(s):
    # Trecho de um metro ao longo de Y, aberto em cima.
    s.box((.72, 1.0, .06), (0, 0, .03), ["stone_dark", "stone", "stone", "stone", "stone", "stone_dark"])
    for x in (-.33, .33):
        for k in range(2):
            s.box((.14, .48, .20), (x, -.25 + .5 * k, .10), STONE if (k + (x > 0)) % 2 else ["stone", "stone_dark", "stone_dark", "stone_dark", "stone_dark", "stone_dark"])


def circle(r, n, phase=0.0):
    return [(r * math.cos(math.tau * i / n + phase), r * math.sin(math.tau * i / n + phase)) for i in range(n)]


SHAPES = {"Redonda": circle(.20, 10), "Triangular": circle(.25, 3, math.pi / 2), "Quadrada": circle(.25, 4, math.pi / 4)}


def stone_of(shape):
    def build(s):
        s.prism(SHAPES[shape], 0, .22, ["stone_light", "stone", "stone_dark", "stone"], shrink=.93)
    return build


def Degrau(s):
    # Laje com três vãos à vista: a borda clara mostra o formato de cada um.
    s.box((2.3, .72, .24), (0, 0, .12), ["stone", "stone", "stone_dark", "stone", "stone", "stone_dark"])
    for x, shape in ((-.72, "Triangular"), (0, "Quadrada"), (.72, "Redonda")):
        outline = SHAPES[shape]
        s.prism([(a * 1.24, b * 1.24) for a, b in outline], .235, .262, ["stone_light", "stone_light", "stone"], at=(x, 0, 0))
        s.prism([(a * 1.04, b * 1.04) for a, b in outline], .255, .270, ["ink", "ink", "ink"], at=(x, 0, 0))


def Cunha(s):
    verts = s.box((.16, .34, .13), (0, 0, .065), WOOD)
    for v in verts:
        if v.co.y < 0 and v.co.z > .06:
            v.co.z = .02


def Pedra_Clara(s):
    s.boulder((.26, .17, .20), ("pale", "pale_shade", "stone_light"), 5, at=(0, 0, .14), flat=-.14, detail=2)


def Papel_Dobrado(s):
    s.prism([(-.15, -.10), (.15, -.11), (.16, .10), (-.14, .11)], 0, .012, ["paper", "paper_shade", "paper_shade"])
    for x in (-.05, .05):
        s.tube([(.013, .0121), (.013, .0145)], 6, "ink", at=(x, .075, 0))


def Foto(s):
    s.box((.30, .22, .012), (0, 0, .006), ["paper", "paper_shade", "paper_shade", "paper_shade", "paper_shade", "paper_shade"])
    s.box((.25, .165, .006), (0, .006, .013), "clay")
    s.box((.25, .06, .006), (0, -.045, .0145), "wood_dark")
    s.box((.05, .07, .006), (-.04, -.005, .0155), "ink")
    s.box((.05, .085, .006), (.045, .0, .0155), "wood_dark")


def Rocha_Mar_A(s):
    s.boulder((1.5, 1.2, 1.5), ("rock_light", "rock", "rock_dark"), 11, at=(0, 0, .25))
    s.boulder((.8, .7, .6), ("rock_light", "rock", "rock_dark"), 12, at=(1.25, .5, .05))


def Rocha_Mar_B(s):
    s.boulder((1.1, 1.0, 2.3), ("rock_light", "rock", "rock_dark"), 21, at=(0, 0, .3))
    s.boulder((.9, 1.0, 1.1), ("rock_light", "rock", "rock_dark"), 22, at=(-.95, .3, .1))


def Rocha_Mar_C(s):
    s.boulder((1.9, 1.1, .8), ("rock_light", "moss", "rock_dark"), 31, at=(0, 0, .1))
    s.boulder((.7, .8, .75), ("rock_light", "rock", "rock_dark"), 32, at=(-1.4, -.4, .1))


def Boia(s):
    s.tube([(0, -.32), (.22, -.24), (.30, 0), (.22, .22), (.09, .30)], 10, ["red", "red", "pale", "red_dark"])
    s.rod((0, 0, .28), (0, 0, 1.0), .028, "wood")
    s.prism([(0, 0), (.42, .13), (0, .27)], -.012, .012, ["gold", "brass", "gold"], at=(.02, 0, .70), turn=(90, 0, 0))


def Acendedor(s):
    # Origem na mão.
    s.rod((0, 0, -.55), (0, 0, .95), .024, ["wood_light", "wood"], 6)
    s.tube([(.05, .93), (.06, .97), (.05, 1.05)], 8, ["brass", "iron"])
    s.tube([(.032, 1.04), (.045, 1.10), (0, 1.17)], 6, ["flame", "orange"])


def Chama(s):
    s.tube([(.05, 0), (.10, .07), (.075, .17), (.03, .27), (0, .34)], 7, ["flame", "orange", "flame"])
    s.tube([(.03, -.005), (.05, .06), (0, .16)], 5, "flame_core", at=(0, -.055, 0))


def Torrao(s, tones, seed):
    s.boulder((.17, .13, .11), tones, seed, at=(0, 0, .09), flat=-.08, detail=2)


def Barro(s):
    Torrao(s, ("clay_light", "clay", "clay"), 41)
    s.boulder((.07, .06, .05), ("clay_light", "clay", "clay"), 42, at=(.19, -.05, .04), detail=1)


def Terra_Clara(s):
    s.prism([(-.21, -.18), (.19, -.21), (.23, .17), (-.18, .21)], 0, .012, ["cloth", "cloth_dark", "cloth_dark"])
    Torrao(s, ("pale", "pale_shade", "clay_light"), 43)


def key(tone, dark, bow):
    def build(s):
        if bow == "round":
            s.loop(.065, .016, [tone, dark], 10, at=(-.14, 0, .02))
        else:
            s.box((.13, .13, .03), (-.14, 0, .02), [tone, dark, dark, dark, dark, dark])
            s.box((.05, .05, .034), (-.14, 0, .02), "ink")
        s.rod((-.075, 0, .02), (.16, 0, .02), .017, [tone, dark], 6)
        s.box((.035, .08, .026), (.14, -.045, .02), dark)
        s.box((.03, .055, .026), (.09, -.035, .02), dark)
    return build


def Gravador(s):
    s.box((.40, .25, .12), (0, 0, .06), ["blue", "blue_dark", "blue_dark", "blue_dark", "blue_dark", "ink"])
    for x in (-.095, .095):
        s.tube([(.066, .12), (.066, .135)], 10, "ink", at=(x, .03, 0))
        s.tube([(.026, .135), (.026, .142)], 6, "paper", at=(x, .03, 0))
    for i in range(4):
        s.box((.045, .035, .02), (-.10 + i * .065, -.085, .128), "red" if i == 0 else "paper_shade")


def Lampiao(s):
    # Poste baixo com lanterna; a chama entra a 1,72 m do chão.
    s.box((.34, .34, .14), (0, 0, .07), STONE)
    s.rod((0, 0, .1), (0, 0, 1.62), .055, ["wood", "wood_dark"], 6)
    s.box((.30, .30, .05), (0, 0, 1.65), "iron")
    for x in (-.115, .115):
        for y in (-.115, .115):
            s.box((.03, .03, .36), (x, y, 1.85), "iron")
    s.box((.32, .32, .05), (0, 0, 2.05), "iron", top=.7)
    s.tube([(.09, 2.07), (0, 2.18)], 4, "iron")


def Quadro(s):
    # Cavalete com a lista do largo.
    for x in (-.30, .30):
        s.rod((x, -.06, 0), (x * .8, .10, 1.42), .03, ["wood", "wood_dark"], 5)
    s.rod((0, .42, 0), (0, .10, 1.35), .028, ["wood_dark", "wood"], 5)
    s.box((.78, .05, .62), (0, .05, 1.05), ["wood_light", "wood", "wood", "wood", "wood", "wood"], turn=(-6, 0, 0))
    s.box((.50, .012, .50), (0, .018, 1.05), "paper", turn=(-6, 0, 0))
    for i in range(6):
        s.box((.28 + .05 * (i % 3), .006, .018), (-.04 + .02 * (i % 2), .008 + .0075 * (i - 2.5), 1.23 - i * .07), "ink", turn=(-6, 0, 0))


def Remo(s):
    s.rod((0, 0, -.70), (0, 0, .45), .028, ["wood_light", "wood"], 6)
    s.box((.17, .035, .46), (0, 0, .62), ["wood_light", "wood_light", "wood", "wood_light", "wood", "wood"], top=.8)
    s.box((.10, .05, .05), (0, 0, -.72), "wood_dark")


def Lista(s):
    s.prism([(-.12, -.17), (.12, -.17), (.12, .17), (-.12, .17)], 0, .012, ["paper", "paper_shade", "paper_shade"])
    for i in range(6):
        s.box((.12 + .03 * (i % 3), .010, .003), (-.02, .11 - i * .044, .013), "ink")
    s.box((.10, .012, .003), (.03, -.145, .013), "blue_dark", turn=(0, 0, 8))


def Marcador(s):
    s.tube([(0, 0), (.11, .17), (.11, .20), (0, .30)], 4, ["gold", "flame", "brass"])


def Vagonete(s):
    # Comprimento em X. Caçamba aberta, mais larga em cima.
    s.box((.98, .62, .50), (0, 0, .66), ["iron_dark", "iron", "iron_light", "iron", "iron_light", "iron_dark"], turn=(180, 0, 0), top=.74)
    s.box((1.36, .90, .30), (0, 0, .90), ["ink", "iron", "iron_light", "iron", "iron_light", "iron_dark"], turn=(180, 0, 0), top=.82)
    s.box((1.18, .72, .02), (0, 0, 1.052), "ink")
    for y in (-.45, .45):
        s.box((1.48, .08, .09), (0, y, 1.05), ["gold", "brass", "brass", "brass", "brass", "brass"])
    for x in (-.70, .70):
        s.box((.08, .98, .09), (x, 0, 1.05), ["gold", "brass", "brass", "brass", "brass", "brass"])
    s.box((1.30, .16, .12), (0, 0, .34), WOOD)
    for x in (-.38, .38):
        s.rod((x, -.42, .20), (x, .42, .20), .035, "iron_dark")
        for y in (-.42, .34):
            s.tube([(.19, y), (.19, y + .08)], 10, ["iron_light", "iron_dark"], at=(x, 0, .20), turn=(-90, 0, 0))


def Trilho(s):
    # Meio metro ao longo de Y.
    s.box((1.05, .16, .05), (0, 0, .025), WOOD)
    for x in (-.38, .38):
        s.box((.07, .52, .08), (x, 0, .09), IRON)


def Batente(s):
    for x in (-.42, .42):
        s.box((.16, .18, .95), (x, 0, .47), WOOD)
        s.rod((x, -.02, .75), (x, .62, .02), .06, ["wood", "wood_dark"])
    s.box((1.25, .22, .26), (0, -.12, .62), RED)


def Pe_De_Cabra(s):
    # Deitado ao longo de X, com a garra para cima.
    s.rod((-.42, 0, .04), (.34, 0, .04), .032, ["red", "red_dark"], 6)
    s.rod((.33, 0, .04), (.44, 0, .10), .034, ["iron_light", "iron"], 6)
    s.rod((.43, 0, .09), (.45, 0, .22), .034, ["iron_light", "iron"], 6)
    s.box((.10, .10, .03), (.41, 0, .23), IRON, turn=(0, 24, 0))
    s.box((.12, .08, .025), (-.46, 0, .035), IRON, turn=(0, -12, 0))


def Canteiro(s):
    # Terra fofa com cinco pés de couve: o lagarto cabe embaixo das folhas.
    s.tube([(.86, 0), (.78, .10), (.5, .16), (0, .18)], 12, ["wood_dark", "wood"], squash=.52, rows=True)
    rng = random.Random(7)
    for x, y in ((-.52, .05), (-.24, -.17), (.02, .15), (.30, -.10), (.56, .08)):
        for k in range(7):
            a = math.tau * k / 7 + rng.uniform(-.2, .2)
            size, lean = rng.uniform(.9, 1.15), rng.uniform(28, 52)
            leaf = [(0, 0), (.09 * size, .11 * size), (.07 * size, .27 * size), (0, .33 * size), (-.07 * size, .27 * size), (-.09 * size, .11 * size)]
            verts = s.prism(leaf, 0, .012, [("leaf", "green")[k % 2], "green", "moss"], turn=(lean, 0, 0))
            s.place(verts, (x, y, .13), (0, 0, math.degrees(a)))


def Bueiro(s):
    # Boca de pedra de onde a água sai, virada para -Y.
    s.box((1.1, .7, .7), (0, .1, .35), STONE)
    s.box((1.25, .8, .16), (0, .08, .76), ["stone_light", "stone", "stone", "stone", "stone", "stone_dark"])
    s.box((.62, .06, .5), (0, -.255, .27), "ink")
    for x in (-.40, .40):
        s.box((.2, .12, .62), (x, -.28, .31), STONE)


def Ferramentas(s):
    # Balde de massa seca, pá de pedreiro e marreta, largados no chão.
    s.tube([(.17, 0), (.21, .30)], 10, "iron", at=(-.28, .1, 0))
    s.tube([(.18, 0), (.18, .02)], 10, "stone_light", at=(-.28, .1, .29))
    s.box((.16, .24, .025), (.12, -.12, .03), "iron_light", turn=(0, 0, 25))
    s.box((.05, .22, .05), (.23, .1, .05), "wood", turn=(0, 0, -30))
    s.box((.16, .1, .1), (.42, -.05, .06), "iron", turn=(0, 0, 12))
    s.box((.045, .42, .045), (.38, .2, .05), "wood", turn=(0, 0, 12))


def Elo(s):
    # Elo de corrente, em pé ao longo de X.
    for x in (-.085, .085):
        s.box((.03, .05, .11), (x, 0, 0), "iron")
    for z in (-.04, .04):
        s.box((.2, .05, .03), (0, 0, z), "iron_light")


def Balde(s):
    s.tube([(.13, 0), (.17, .26)], 10, ["wood", "wood_light"])
    s.tube([(.15, 0), (.15, .02)], 10, "blue", at=(0, 0, .22))
    s.loop(.165, .016, "iron", 10, at=(0, 0, .2))


def Leito(s):
    # Fundo do ramal da mina, na planta da gruta (origem em x 390,3 e z 0). O canal antigo corre no meio.
    import random
    r = random.Random(6)
    way = [(386.0, -3.9), (390.3, 0.0), (396.5, 2.4), (400.0, 4.6)]
    pts = [(-(x - 390.3), -z) for x, z in way]
    for k, ((x0, y0), (x1, y1)) in enumerate(zip(pts, pts[1:])):
        long = math.hypot(x1 - x0, y1 - y0)
        turn = math.degrees(math.atan2(y1 - y0, x1 - x0)) - 90
        a = math.radians(turn)
        def at(u, v, z):
            return (x0 + (x1 - x0) * u / long + math.cos(a) * v, y0 + (y1 - y0) * u / long + math.sin(a) * v, z)
        s.box((3.1, long + .7, .1), at(long / 2, 0, -.09), "rock_dark", turn=(0, 0, turn))
        u = .3
        while u < long - .1:
            for v in (-1.12, -.70, .70, 1.12):
                s.box((.40 * r.uniform(.85, 1), .62 * r.uniform(.8, 1), .08), at(u + r.uniform(-.08, .08), v, -.035 + r.uniform(-.015, .015)),
                      r.choice(["rock_dark", "stone_dark", "rock_dark", "rock", "moss"]), turn=(0, 0, turn + r.uniform(-6, 6)))
            if k < 2:
                for v in (-.36, .36):
                    s.box((.16, .60, .14), at(u, v, .0), r.choice(["stone", "stone_dark", "stone"]), turn=(0, 0, turn + r.uniform(-2, 2)))
            u += .66


def Soleira(s):
    # Degrau de pedra que separa dois trechos.
    for k, x in enumerate((-1.15, -.58, 0, .58, 1.15)):
        s.box((.56, .36, .34 + .03 * (k % 2)), (x, .03 * (k % 2), .17), ["stone", "stone_dark", "stone_dark", "stone_dark", "stone_dark", "stone_dark"] if k % 2 else "stone_dark")


def Ordem(s):
    s.prism([(-.16, -.13), (.16, -.12), (.15, .13), (-.15, .12)], 0, .012, ["paper_shade", "paper", "paper"])
    for x in (-.05, .05):
        s.tube([(.013, .0121), (.013, .0145)], 6, "ink", at=(x, .095, 0))
    s.tube([(.035, .0121), (.028, .026)], 8, "red", at=(.08, -.07, 0))


def Anel(s):
    # Lugar de parar, no chão.
    s.loop(.62, .035, ["gold", "flame", "brass"], 20, at=(0, 0, .03))
    s.loop(.44, .018, "flame", 20, at=(0, 0, .02))


def Onda(s):
    # Arco que anda para -Y: um pedaço de som.
    for k in range(9):
        a = math.radians(-52 + 13 * k)
        s.box((.24, .09, .05), (math.sin(a) * 1.0, -math.cos(a) * 1.0 + 1.0, .04), ["flame", "gold", "gold", "gold", "gold", "brass"], turn=(0, 0, math.degrees(a)))


def Tabua(s):
    s.box((1.5, .05, .2), (0, 0, .1), WOOD)


def Seta(s):
    s.prism([(-.12, .42), (-.12, -.02), (-.30, -.02), (0, -.42), (.30, -.02), (.12, -.02), (.12, .42)], 0, .05, ["gold", "brass", "brass"])


def Vara_De_Pesca(s):
    # Origem na mão: o cabo desce, a ponta sobe.
    s.rod((0, 0, -.30), (0, 0, .16), .04, ["wood_dark", "wood"], 7)
    s.tube([(.05, -.34), (.052, -.28)], 8, "brass")
    s.tube([(.034, .16), (.016, 1.68), (0, 1.7)], 6, ["wood_light", "gold"])
    for z in (.55, 1.0, 1.4):
        s.tube([(.038, z), (.038, z + .05)], 6, "red")
    # Carretel de linha, na frente do cabo.
    s.rod((-.06, -.08, .06), (.06, -.08, .06), .06, ["paper", "paper_shade"], 9)
    for x in (-.065, .065):
        s.rod((x - .008, -.08, .06), (x + .008, -.08, .06), .08, "red_dark", 9)


def Garrafa(s):
    s.tube([(0, 0), (.062, .004), (.068, .03), (.068, .19), (.056, .225), (.026, .262), (.023, .325), (.031, .33), (.031, .345)], 10,
           ["green", "leaf", "green"])
    s.tube([(.021, .34), (.024, .385), (0, .387)], 8, ["wood_light", "wood"])
    # O papel enrolado, atrás do vidro da frente.
    s.box((.052, .02, .145), (0, -.058, .112), "paper", turn=(0, 7, 0))
    s.box((.054, .022, .014), (0, -.058, .112), "red_dark", turn=(0, 7, 0))


def Boia_De_Linha(s):
    # Origem na linha da água.
    s.tube([(0, -.09), (.05, -.06), (.066, 0)], 9, ["pale", "pale_shade"])
    s.tube([(.066, 0), (.05, .06), (.012, .085), (.010, .17), (0, .175)], 9, ["red", "red_dark"])


THINGS = {name: made for name, made in list(globals().items()) if callable(made) and name[:1].isupper() and name not in
          {"Path", "Euler", "Matrix", "Vector", "Shape", "Torrao"}}
THINGS.update({"Pedra_" + shape: stone_of(shape) for shape in SHAPES})
THINGS.update({"Chave_Sala": key("brass", "wood", "round"), "Chave_Cisterna": key("iron_light", "iron", "square")})

# Ícone: objeto, giro para mostrar a melhor face.
ITEMS = {"Fruta": (0, 0, 0), "Etiqueta": (40, 0, -20), "Manivela": (0, 0, 55), "Barro": (0, 0, 0), "Terra_Clara": (0, 0, 0), "Cunha": (0, 0, -40),
         "Pedra_Redonda": (0, 0, 0), "Pedra_Triangular": (0, 0, 0), "Pedra_Quadrada": (0, 0, 20), "Papel_Dobrado": (40, 0, -12), "Foto": (40, 0, -12),
         "Chave_Sala": (40, 0, 35), "Chave_Cisterna": (40, 0, 35), "Gravador": (10, 0, -20), "Acendedor": (0, 42, 0), "Lista": (40, 0, -12),
         "Pe_De_Cabra": (0, -35, 0), "Registro_Roda": (0, 0, 20), "Chama": (0, 0, 0), "Vagonete": (0, 0, -30), "Tampa": (0, 0, -30), "Ordem": (40, 0, -12), "Remo": (0, 42, 0),
         "Vara_De_Pesca": (0, 42, 0), "Garrafa": (0, 24, 0)}


def export(thing):
    bpy.ops.object.select_all(action="DESELECT")
    thing.select_set(True)
    bpy.context.view_layer.objects.active = thing
    bpy.ops.export_scene.fbx(filepath=str(OUT / (thing.name + ".fbx")), use_selection=True, object_types={"MESH"}, axis_forward="-Z",
                             axis_up="Y", bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", bake_anim=False)


def studio():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples, scene.cycles.device = 24, "CPU"
    scene.render.threads_mode, scene.render.threads = "FIXED", 4
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = 128
    scene.view_settings.view_transform = "Standard"
    scene.world = bpy.data.worlds.new("Mundo")
    scene.world.use_nodes = True
    back = scene.world.node_tree.nodes["Background"].inputs
    back[0].default_value, back[1].default_value = (.95, .9, .82, 1), .65
    sun = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", "SUN"))
    sun.data.energy, sun.data.angle = 2.8, .2
    sun.rotation_euler = Euler((math.radians(38), math.radians(-24), 0))
    camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    camera.data.type = "ORTHO"
    for thing in (sun, camera):
        scene.collection.objects.link(thing)
    scene.camera = camera
    return camera


def icon(thing, turn, camera, item):
    for other in bpy.context.scene.objects:
        if other.type == "MESH":
            other.hide_render = other is not thing
    before = thing.rotation_euler.copy()
    thing.rotation_euler = Euler([math.radians(a) for a in turn])
    bpy.context.view_layer.update()
    camera.rotation_euler = (Vector((0, 1.0, -.8))).to_track_quat("-Z", "Y").to_euler()
    look = camera.rotation_euler.to_matrix()
    points = [look.transposed() @ (thing.matrix_world @ v.co) for v in thing.data.vertices]
    low = Vector([min(p[i] for p in points) for i in range(3)])
    high = Vector([max(p[i] for p in points) for i in range(3)])
    middle = (low + high) / 2
    camera.data.ortho_scale = max(high.x - low.x, high.y - low.y) * 1.1
    camera.location = look @ Vector((middle.x, middle.y, high.z + 5))
    bpy.context.scene.render.filepath = str(ICONS / f"Item_{item}.png")
    bpy.ops.render.render(write_still=True)
    thing.rotation_euler = before


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    OUT.mkdir(parents=True, exist_ok=True)
    material = bpy.data.materials.new("Missoes243")
    material.use_nodes = True
    texture = material.node_tree.nodes.new("ShaderNodeTexImage")
    texture.image, texture.interpolation = palette(), "Closest"
    shader = next(n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Roughness"].default_value = .9
    material.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    camera = studio()
    summary = {}
    for name, build in THINGS.items():
        shape = Shape()
        build(shape)
        thing = shape.finish(name, material)
        if ONLY and name not in ONLY:
            continue
        export(thing)
        summary[name] = [len(thing.data.polygons), *(round(v, 2) for v in thing.dimensions)]
    for name, turn in ITEMS.items():
        if ONLY and name not in ONLY:
            continue
        thing = bpy.data.objects.get(name)
        if thing is None:
            known = set(bpy.data.objects)
            source = next(iter((PROJECT / "Art/Environment").rglob(name + "*.fbx")), None)
            if source is None:
                print("SEM MODELO", name)
                continue
            bpy.ops.import_scene.fbx(filepath=str(source))
            thing = next(o for o in set(bpy.data.objects) - known if o.type == "MESH")
        icon(thing, turn, camera, name)
    # Na fonte, os objetos ficam em fila para editar.
    for i, thing in enumerate(o for o in bpy.context.scene.objects if o.type == "MESH"):
        thing.hide_render = False
        thing.location = (i % 8 * 3, -(i // 8) * 3, 0)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "Missoes243.blend"))
    print("RESUMO " + json.dumps(summary))


main()
