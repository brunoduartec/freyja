"""Cruz da torre, altar e vitrais da igreja, sem abrir o Unity.

Uso, na raiz:  python3 Tools/Igreja180/vitrais.py     (precisa de Pillow e numpy)

Escreve a textura, as malhas e os materiais em Art/Environment/Vitrais e põe o grupo "Cruz e vitrais" no prefab
Igreja_180. Pode rodar de novo: o grupo anterior é trocado e os identificadores não mudam. Se Assemble.cs remontar o
prefab, rodar este arquivo em seguida.

Coordenadas: as do prefab. X para a direita de quem olha a fachada, Y para cima, Z para dentro (0 = fachada da nave;
a torre ocupa z de -3,6 a 0). Paredes com 0,2 m de espessura.
"""
import hashlib
import math
import re
import struct
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "Freyja/Assets/_Project"
ART = PROJECT / "Art/Environment/Vitrais"
PREFAB = PROJECT / "Prefabs/Igreja_180.prefab"
GROUP = "Cruz e vitrais"
SOLID = 8                                          # camada CaisSolid
STONE = "0e2568f5fda774811a745afbfb62c6ea"         # B2Modular158/calcario_claro


def guid(name):
    return hashlib.md5(("freyja-vitrais-" + name).encode()).hexdigest()


def file_id(name):
    return int(hashlib.md5(("freyja-vitrais-id-" + name).encode()).hexdigest()[:15], 16) + 10 ** 17


# ---------------------------------------------------------------- textura
ATLAS, CELL = 1024, (256, 512)
LEAD = (14, 13, 18)
RED, GOLD, BLUE, DEEP, GREEN, WHITE, ROSE, AMBER, SEA = (
    (214, 34, 44), (255, 196, 46), (38, 104, 226), (24, 52, 158), (30, 160, 84), (244, 240, 220), (232, 92, 128),
    (246, 128, 30), (40, 176, 200))
WIDE, TALL = 1.15, 2.3                             # vidro da janela em arco, em metros
SPRING = 1.45                                      # altura em que o arco começa


def arch(width=WIDE, tall=TALL, spring=SPRING, steps=7):
    """Contorno do arco em ponta, anti-horário para quem olha de fora, a partir do pé (centro em x 0)."""
    half, rise = width / 2, tall - spring
    radius = (half * half + rise * rise) / (2 * half)
    top = math.acos((radius - half) / radius)
    side = [(half - radius + radius * math.cos(top * i / steps), spring + radius * math.sin(top * i / steps))
            for i in range(steps + 1)]
    return [(-half, 0)] + [(half, 0)] + side + [(-x, y) for x, y in reversed(side[:-1])]


def shade(color, amount):
    return tuple(max(0, min(255, round(c * amount))) for c in color)


class Pane:
    """Desenho em metros (origem no pé, no centro) sobre uma célula ampliada quatro vezes."""
    ZOOM = 4

    def __init__(self, pixels, size):
        self.pixels, self.size = pixels, size
        self.image = Image.new("RGB", (pixels[0] * self.ZOOM, pixels[1] * self.ZOOM), LEAD)
        self.draw = ImageDraw.Draw(self.image)
        self.lead = 5 * self.ZOOM

    def at(self, x, y):
        w, h = self.image.size
        return (x / self.size[0] + .5) * w, (1 - y / self.size[1]) * h

    def shape(self, points, color, lead=True):
        place = [self.at(*p) for p in points]
        self.draw.polygon(place, fill=color)
        if lead:
            self.draw.line(place + place[:2], fill=LEAD, width=self.lead, joint="curve")

    def disc(self, x, y, radius, color, parts=24):
        self.shape([(x + radius * math.cos(i * math.tau / parts), y + radius * math.sin(i * math.tau / parts))
                    for i in range(parts)], color)

    def clip(self, outline):
        mask = Image.new("L", self.image.size, 0)
        ImageDraw.Draw(mask).polygon([self.at(*p) for p in outline], fill=255)
        self.image = Image.composite(self.image, Image.new("RGB", self.image.size, (0, 0, 0)), mask)
        return self.image.resize(self.pixels, Image.LANCZOS)


def lancet(ground, border, medal):
    """Losangos ao fundo, tarja de quadrados na borda e o motivo num medalhão."""
    pane = Pane(CELL, (WIDE + .06, TALL + .06))
    step, rise = .23, .29
    for row in range(-1, 18):
        for col in range(-4, 5):
            x, y = (col + (row % 2) * .5) * step, row * rise / 2
            tone = ground[(row + col * 2) % len(ground)]
            pane.shape([(x - step / 2, y), (x, y - rise / 2), (x + step / 2, y), (x, y + rise / 2)],
                       shade(tone, .88 + .12 * ((row * 7 + col * 3) % 3)))
    outer = arch()
    inner = [(x * .78, .11 + (y - .11) * .925) for x, y in outer]
    for i in range(len(outer)):
        a, b, c, d = outer[i], outer[(i + 1) % len(outer)], inner[(i + 1) % len(outer)], inner[i]
        pieces = max(1, round(math.dist(a, b) / .2))
        for k in range(pieces):
            mix = lambda p, q, t: (p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t)
            pane.shape([mix(a, b, k / pieces), mix(a, b, (k + 1) / pieces), mix(d, c, (k + 1) / pieces),
                        mix(d, c, k / pieces)], border[(i + k) % len(border)])
    medal(pane)
    return pane.clip(outer)


def boat(p):
    p.disc(0, 1.12, .40, GOLD)
    p.disc(0, 1.12, .33, (120, 196, 240))
    p.shape([(-.30, 1.0), (.30, 1.0), (.26, .88), (-.26, .88)], SEA)
    p.shape([(-.25, 1.06), (.25, 1.06), (.15, .93), (-.15, .93)], AMBER)
    p.shape([(.0, 1.08), (.0, 1.42), (.22, 1.10)], WHITE)
    p.shape([(-.03, 1.08), (-.03, 1.34), (-.18, 1.10)], RED)
    p.disc(0, 1.80, .13, GOLD)
    p.disc(0, .42, .15, WHITE)


def fish(p):
    p.disc(0, 1.12, .40, WHITE)
    p.disc(0, 1.12, .33, DEEP)
    for y, turn in ((1.22, 1), (1.02, -1)):
        p.shape([(-.24 * turn, y), (-.06 * turn, y + .10), (.12 * turn, y), (-.06 * turn, y - .10)], GOLD)
        p.shape([(.12 * turn, y), (.25 * turn, y + .08), (.25 * turn, y - .08)], AMBER)
    p.disc(0, 1.80, .13, SEA)
    p.disc(0, .42, .15, GOLD)


def sun(p):
    p.disc(0, 1.12, .40, DEEP)
    for i in range(12):
        a, b = i * math.tau / 12, (i + 1) * math.tau / 12
        p.shape([(0, 1.12), (.34 * math.cos(a), 1.12 + .34 * math.sin(a)), (.34 * math.cos(b), 1.12 + .34 * math.sin(b))],
                GOLD if i % 2 else AMBER)
    p.disc(0, 1.12, .15, WHITE)
    p.disc(0, 1.80, .13, RED)
    p.disc(0, .42, .15, ROSE)


def wheat(p):
    p.disc(0, 1.12, .40, GOLD)
    p.disc(0, 1.12, .33, GREEN)
    for side in (-1, 1):
        for y in (.96, 1.10, 1.24):
            p.shape([(0, y - .03), (side * .17, y + .05), (side * .12, y + .15), (0, y + .07)], GOLD)
    p.shape([(-.05, 1.27), (0, 1.43), (.05, 1.27)], WHITE)
    p.disc(0, 1.80, .13, ROSE)
    p.disc(0, .42, .15, BLUE)


def rose():
    """Rosácea de doze pétalas."""
    pane = Pane((512, 512), (2.08, 2.08))
    at = lambda r, a: (r * math.cos(a), 1.04 + r * math.sin(a))
    turn = math.tau / 12
    for i in range(12):
        a = i * turn
        pane.shape([at(.70, a), at(1.0, a), at(1.0, a + turn / 2), at(1.0, a + turn), at(.70, a + turn)],
                   (BLUE, RED)[i % 2])
        pane.shape([at(.30, a), at(.66, a + .01), at(.78, a + turn / 2), at(.66, a + turn - .01), at(.30, a + turn)],
                   (GOLD, SEA, ROSE, GREEN)[i % 4])
        pane.disc(*at(.86, a + turn / 2), .085, (GOLD, WHITE)[i % 2])
    pane.disc(0, 1.04, .32, RED)
    for i in range(6):
        pane.shape([at(0, 0), at(.25, i * math.tau / 6), at(.25, (i + 1) * math.tau / 6)], (GOLD, AMBER)[i % 2])
    return pane.clip([at(1.0, i * math.tau / 48) for i in range(48)])


DESIGNS = [((BLUE, DEEP, BLUE, SEA), (RED, GOLD), boat), ((RED, ROSE, RED, AMBER), (BLUE, WHITE), fish),
           ((GREEN, SEA, GREEN, BLUE), (GOLD, RED), sun), ((AMBER, RED, GOLD, AMBER), (DEEP, GREEN), wheat)]


def write_atlas(path):
    sheet = Image.new("RGB", (ATLAS, ATLAS), (0, 0, 0))
    for i, design in enumerate(DESIGNS):
        sheet.paste(lancet(*design), (i * CELL[0], 0))
    sheet.paste(rose(), (0, 512))
    sheet.save(path, optimize=True)


# ---------------------------------------------------------------- janelas
# Nome, centro do pé (x, z) na face de fora, altura do pé, direita de quem olha de fora, espessura, desenho (-1 rosácea).
ROSE_RADIUS = .78
WINDOWS = [
    ("nave leste 1", (7.2, 2.7), .95, (0, 1), .2, 0), ("nave leste 2", (7.2, 6.3), .95, (0, 1), .2, 1),
    ("nave oeste 1", (0, 2.7), .95, (0, -1), .2, 2), ("nave oeste 2", (0, 6.3), .95, (0, -1), .2, 3),
    ("nave oeste 3", (0, 9.9), .95, (0, -1), .2, 0),
    ("fundo 1", (1.55, 12.6), .95, (-1, 0), .2, 1), ("fundo 2", (5.65, 12.6), .95, (-1, 0), .2, 2),
    ("fundo rosácea", (3.6, 12.6), 2.45, (-1, 0), .2, -1),
    ("torre rosácea", (3.6, -3.6), 4.35, (1, 0), 0, -1)]     # só por fora: não ilumina a nave


def outline(design, grow=0.0):
    """Contorno do vidro, com o pé em y 0; grow alarga para a moldura."""
    if design < 0:
        r = ROSE_RADIUS
        return [((r + grow) * math.cos(i * math.tau / 24), r + (r + grow) * math.sin(i * math.tau / 24)) for i in range(24)]
    return [(x, y - grow) for x, y in arch(WIDE + 2 * grow, TALL + 2 * grow, SPRING + grow)]


def atlas_rect(design):
    """Canto e tamanho, em UV, da região que cobre exatamente o retângulo do vidro."""
    if design < 0:
        margin = .04 / 2.08
        return (.5 * margin, .5 * margin, .5 * (1 - 2 * margin), .5 * (1 - 2 * margin))
    w, h = WIDE + .06, TALL + .06
    return (.25 * (design + .03 / w), .5, .25 * WIDE / w, .5 * TALL / h)


def pane_size(design):
    return (2 * ROSE_RADIUS, 2 * ROSE_RADIUS) if design < 0 else (WIDE, TALL)


# A luz projetada usa uma cópia desfocada dos desenhos, com folga em volta para a cor se espalhar além do vidro.
BLUR, PAD = .11, .36                               # desvio do desfoque e folga, em metros


def light_size(design):
    w, h = pane_size(design)
    return w + 2 * PAD, h + 2 * PAD


def light_rect(design):
    return (0, 0, .5, .5) if design < 0 else (.25 * design, .5, .25, .5)


def write_light(sharp, path):
    source = Image.open(sharp).convert("RGB")
    sheet = Image.new("RGB", (ATLAS, ATLAS), (0, 0, 0))
    for design in (-1, 0, 1, 2, 3):
        (w, h), (lw, lh) = pane_size(design), light_size(design)
        u, v, du, dv = (c * ATLAS for c in atlas_rect(design))
        x, y, dx, dy = (round(c * ATLAS) for c in light_rect(design))
        inner = source.crop((round(u), round(ATLAS - v - dv), round(u + du), round(ATLAS - v)))
        size = round(dx * w / lw), round(dy * h / lh)
        cell = np.zeros((dy, dx, 3))
        ox, oy = (dx - size[0]) // 2, (dy - size[1]) // 2
        cell[oy:oy + size[1], ox:ox + size[0]] = (np.asarray(inner.resize(size, Image.LANCZOS)) / 255.0) ** 2.2
        for axis, sigma in ((0, BLUR * dy / lh), (1, BLUR * dx / lw)):
            reach = math.ceil(3 * sigma)
            kernel = np.exp(-.5 * (np.arange(-reach, reach + 1) / sigma) ** 2)
            cell = np.apply_along_axis(np.convolve, axis, cell, kernel / kernel.sum(), "same")
        # Misturadas, as cores puxam para o cinza e o laranja. Devolve a força de cada uma.
        gray = cell.mean(axis=2, keepdims=True)
        cell = np.clip(gray + (cell * (1, 1, 1.35) - gray) * 1.7, 0, 1)
        # Some de vez antes da beirada, para não deixar risco.
        ramp = lambda n: np.clip(np.minimum(np.arange(n), np.arange(n)[::-1]) / (.05 * n), 0, 1)
        cell *= (ramp(dy)[:, None] * ramp(dx)[None])[..., None]
        sheet.paste(Image.fromarray(np.uint8(np.round(cell ** (1 / 2.2) * 255))), (x, ATLAS - y - dy))
    sheet.save(path, optimize=True)


# ---------------------------------------------------------------- malhas
class Mesh:
    def __init__(self, name):
        self.name, self.vertices, self.faces = name, [], []

    def face(self, points, normal, uv=None):
        """Polígono convexo. A frente fica para onde aponta normal (Unity: cross(b-a, c-a))."""
        sub = lambda p, q: tuple(i - j for i, j in zip(p, q))
        area = [0, 0, 0]
        for i in range(1, len(points) - 1):
            a, b = sub(points[i], points[0]), sub(points[i + 1], points[0])
            area[0] += a[1] * b[2] - a[2] * b[1]
            area[1] += a[2] * b[0] - a[0] * b[2]
            area[2] += a[0] * b[1] - a[1] * b[0]
        length = math.sqrt(sum(c * c for c in area))
        flat = tuple(c / length for c in area)
        uv = uv or [(0, 0)] * len(points)
        if sum(a * b for a, b in zip(flat, normal)) < 0:
            points, uv, flat = points[::-1], uv[::-1], tuple(-c for c in flat)
        first = len(self.vertices)
        self.vertices += [(*p, *flat, *t) for p, t in zip(points, uv)]
        self.faces += [(first, first + i, first + i + 1) for i in range(1, len(points) - 1)]

    def box(self, center, size):
        half = [s / 2 for s in size]
        for axis in range(3):
            for sign in (-1, 1):
                u, v = [a for a in range(3) if a != axis]
                corners = []
                for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    p = list(center)
                    p[axis] += sign * half[axis]
                    p[u] += a * half[u]
                    p[v] += b * half[v]
                    corners.append(tuple(p))
                self.face(corners, [sign if i == axis else 0 for i in range(3)])

    def write(self, path, label):
        xs = list(zip(*[v[:3] for v in self.vertices]))
        center = [(max(c) + min(c)) / 2 for c in xs]
        extent = [(max(c) - min(c)) / 2 for c in xs]
        box = lambda pad: (f"{pad}m_Center: {{x: {center[0]:.6g}, y: {center[1]:.6g}, z: {center[2]:.6g}}}\n"
                           f"{pad}m_Extent: {{x: {extent[0]:.6g}, y: {extent[1]:.6g}, z: {extent[2]:.6g}}}")
        index = b"".join(struct.pack("<3H", *f) for f in self.faces).hex()
        data = b"".join(struct.pack("<8f", *v) for v in self.vertices)
        channels = "".join(f"    - stream: 0\n      offset: {o}\n      format: 0\n      dimension: {d}\n"
                           for o, d in [(0, 3), (12, 3), (0, 0), (0, 0), (24, 2)] + [(0, 0)] * 9)
        packed = lambda name, ranged: (f"    {name}:\n      m_NumItems: 0\n" +
                                       ("      m_Range: 0\n      m_Start: 0\n" if ranged else "") +
                                       "      m_Data: \n      m_BitSize: 0\n")
        empty = "".join(packed(n, r) for n, r in (
            ("m_Vertices", 1), ("m_UV", 1), ("m_Normals", 1), ("m_Tangents", 1), ("m_Weights", 0), ("m_NormalSigns", 0),
            ("m_TangentSigns", 0), ("m_FloatColors", 1), ("m_BoneIndices", 0), ("m_Triangles", 0)))
        path.write_text(f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!43 &4300000
Mesh:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {label}
  serializedVersion: 12
  m_SubMeshes:
  - serializedVersion: 2
    firstByte: 0
    indexCount: {len(self.faces) * 3}
    topology: 0
    baseVertex: 0
    firstVertex: 0
    vertexCount: {len(self.vertices)}
    localAABB:
{box("      ")}
  m_Shapes:
    vertices: []
    shapes: []
    channels: []
    fullWeights: []
  m_BindPose: []
  m_BoneNameHashes: 
  m_RootBoneNameHash: 0
  m_BonesAABB: []
  m_VariableBoneCountWeights:
    m_Data: 
  m_MeshCompression: 0
  m_IsReadable: 1
  m_KeepVertices: 1
  m_KeepIndices: 1
  m_IndexFormat: 0
  m_IndexBuffer: {index}
  m_VertexData:
    serializedVersion: 3
    m_VertexCount: {len(self.vertices)}
    m_Channels:
{channels}    m_DataSize: {len(data)}
    _typelessdata: {data.hex()}
  m_CompressedMesh:
{empty}    m_UVInfo: 0
  m_LocalAABB:
{box("    ")}
  m_MeshUsageFlags: 0
  m_CookingOptions: 30
  m_BakedConvexCollisionMesh: 
  m_BakedTriangleCollisionMesh: 
  'm_MeshMetrics[0]': 1
  'm_MeshMetrics[1]': 1
  m_MeshOptimizationFlags: 1
  m_StreamData:
    serializedVersion: 2
    offset: 0
    size: 0
    path: 
""", encoding="utf-8")
        meta(path, "NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 4300000\n")


def build_windows():
    glass, frame = Mesh("vidros"), Mesh("molduras")
    for _, (x0, z0), foot, (rx, rz), depth, design in WINDOWS:
        out = (rz, -rx)
        at = lambda u, v, d: (x0 + rx * u + out[0] * d, foot + v, z0 + rz * u + out[1] * d)
        shape, rim = outline(design), outline(design, .13)
        rect, (w, h) = atlas_rect(design), pane_size(design)
        uv = [(rect[0] + (u / w + .5) * rect[2], rect[1] + v / h * rect[3]) for u, v in shape]
        # Por dentro a parede termina em -depth. O mesmo desenho aparece dos dois lados.
        for plane, face, sign in ((.03, .11, 1),) + (((-depth - .03, -depth - .09, -1),) if depth else ()):
            facing = (out[0] * sign, 0, out[1] * sign)
            glass.face([at(u, v, plane) for u, v in shape], facing, uv)
            wall = .0 if sign > 0 else -depth
            middle = h / 2
            for i in range(len(shape)):
                a, b, c, d = shape[i], shape[(i + 1) % len(shape)], rim[(i + 1) % len(shape)], rim[i]
                frame.face([at(*a, face), at(*b, face), at(*c, face), at(*d, face)], facing)
                side = lambda p, q, k: (rx * k * ((p[0] + q[0]) / 2), k * ((p[1] + q[1]) / 2 - middle), rz * k * ((p[0] + q[0]) / 2))
                frame.face([at(*d, wall), at(*c, wall), at(*c, face), at(*d, face)], side(c, d, 1))
                frame.face([at(*a, plane), at(*b, plane), at(*b, face), at(*a, face)], side(a, b, -1))
            if design >= 0 and sign > 0:        # peitoril de pedra
                size = (abs(rx) * 1.55 + abs(out[0]) * .2, .09, abs(rz) * 1.55 + abs(out[1]) * .2)
                frame.box(at(0, -.16, .09), size)
    return glass, frame


def build_cross(name, foot, height, span, thick, arm, plinth):
    """Cruz latina voltada para a fachada, com as pontas alargadas. foot é o centro do pé do pedestal."""
    mesh = Mesh(name)
    x, y, z = foot
    for width, tall in plinth:
        mesh.box((x, y + tall / 2, z), (width, tall, width))
        y += tall
    mesh.box((x, y + height / 2, z), (thick, height, thick))
    bar = y + height * arm
    mesh.box((x - span / 4 - thick / 4, bar, z), (span / 2 - thick / 2, thick, thick))
    mesh.box((x + span / 4 + thick / 4, bar, z), (span / 2 - thick / 2, thick, thick))
    for cx, cy, sx, sy in ((x - span / 2, bar, .5, 1.6), (x + span / 2, bar, .5, 1.6), (x, y + height, 1.6, .5)):
        mesh.box((cx, cy, z), (thick * sx, thick * sy, thick * 1.25))
    return mesh


def build_altar():
    """Altar de pedra de 2,0 x 0,9 m no lugar do antigo, de frente para os bancos (z menor)."""
    stone, cloth, gold, wood = (Mesh(n) for n in ("altar_pedra", "altar_pano", "altar_ouro", "altar_livro"))
    x, y, z = 3.6, .15, 11.25
    stone.box((x, y + .05, z), (2.0, .10, .90))
    stone.box((x, y + .47, z), (1.56, .74, .58))
    for side in (-1, 1):
        for depth in (-1, 1):
            stone.box((x + side * .76, y + .47, z + depth * .27), (.20, .74, .20))
    stone.box((x, y + .89, z), (2.0, .10, .90))
    top = y + .94
    # Toalha: cobre o tampo e cai em pontas na frente e dos lados, com barra dourada.
    cloth.box((x, top + .01, z), (2.04, .02, .80))

    def drape(a, b, drop, tip, count, out):
        """Pano pendurado entre a e b, com count pontas; out é para onde ele olha."""
        at = lambda t, h, o: (a[0] + (b[0] - a[0]) * t + out[0] * o, top + .02 - h, a[1] + (b[1] - a[1]) * t + out[1] * o)
        for sign in (1, -1):
            face = (out[0] * sign, 0, out[1] * sign)
            cloth.face([at(0, 0, 0), at(1, 0, 0), at(1, drop, 0), at(0, drop, 0)], face)
            for i in range(count):
                t, u = i / count, (i + 1) / count
                cloth.face([at(t, drop, 0), at(u, drop, 0), at((t + u) / 2, drop + tip, 0)], face)
        gold.face([at(0, drop - .05, .006), at(1, drop - .05, .006), at(1, drop, .006), at(0, drop, .006)], (out[0], 0, out[1]))

    front, half = z - .47, 1.03
    cloth.face([(x - half, top + .02, z - .4), (x + half, top + .02, z - .4), (x + half, top + .02, front), (x - half, top + .02, front)], (0, 1, 0))
    drape((x - half, front), (x + half, front), .22, .10, 9, (0, -1))
    for side in (-1, 1):
        drape((x + side * half, front), (x + side * half, z + .4), .34, .10, 4, (side, 0))
    # Cruz dourada na frente da pedra, abaixo da toalha.
    gold.box((x, y + .34, z - .305), (.07, .42, .035))
    gold.box((x, y + .41, z - .305), (.28, .07, .035))
    # Duas velas e o livro aberto na estante.
    for side in (-1, 1):
        cx = x + side * .74
        gold.box((cx, top + .035, z + .12), (.17, .03, .17))
        gold.box((cx, top + .12, z + .12), (.05, .16, .05))
        gold.box((cx, top + .21, z + .12), (.13, .025, .13))
        cloth.box((cx, top + .34, z + .12), (.07, .24, .07))
    wood.box((x, top + .045, z - .05), (.52, .05, .36))
    for side in (-1, 1):
        cloth.box((x + side * .12, top + .085, z - .05), (.225, .035, .31))
    gold.box((x + .03, top + .106, z - .12), (.025, .008, .30))
    return {"Altar_Pedra": stone, "Altar_Pano": cloth, "Altar_Ouro": gold, "Altar_Livro": wood}


def build_volume():
    mesh = Mesh("volume")
    mesh.box((3.6, 1.8, 6.3), (6.8, 4.0, 12.2))
    return mesh


# ---------------------------------------------------------------- arquivos do Unity
def meta(path, body):
    Path(str(path) + ".meta").write_text(
        f"fileFormatVersion: 2\nguid: {guid(path.name)}\n{body}  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
        encoding="utf-8")


def material(name, shader, textures, floats, colors, keywords=(), tag=""):
    path = ART / f"{name}.mat"
    words = "\n" + "".join(f"  - {k}\n" for k in keywords) if keywords else " []\n"
    slots = "".join(f"    - {k}:\n        m_Texture: {{fileID: 2800000, guid: {v}, type: 3}}\n"
                    "        m_Scale: {x: 1, y: 1}\n        m_Offset: {x: 0, y: 0}\n" for k, v in textures.items())
    path.write_text(f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_Shader: {shader}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords:{words}  m_InvalidKeywords: []
  m_LightmapFlags: 0
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties: 
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:{chr(10) + slots if slots else " []" + chr(10)}    m_Ints: []
    m_Floats:
{"".join(f"    - {k}: {v}{chr(10)}" for k, v in floats.items())}    m_Colors:
{"".join(f"    - {k}: {{r: {c[0]}, g: {c[1]}, b: {c[2]}, a: {c[3]}}}{chr(10)}" for k, c in colors.items())}  m_BuildTextureStacks: []
  m_AllowLocking: 1
""", encoding="utf-8")
    meta(path, "NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n")


STANDARD = "{fileID: 46, guid: 0000000000000000f000000000000000, type: 0}"
MATTE = {"_Cutoff": .5, "_DstBlend": 0, "_Glossiness": 0, "_GlossyReflections": 0, "_Metallic": 0, "_Mode": 0,
         "_SpecularHighlights": 0, "_SrcBlend": 1, "_ZWrite": 1}


def write_art():
    ART.mkdir(parents=True, exist_ok=True)
    folder = Path(str(ART) + ".meta")
    folder.write_text(f"fileFormatVersion: 2\nguid: {guid('pasta')}\nfolderAsset: yes\nDefaultImporter:\n"
                      "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    texture = ART / "Vitrais.png"
    write_atlas(texture)
    # Mesmas opções das pinturas de parede, mas suave e sem repetir.
    base = (PROJECT / "Art/Environment/Paredes239/Texturas/Igreja.png.meta").read_text(encoding="utf-8")
    base = base.replace("filterMode: 0", "filterMode: 1").replace("maxTextureSize: 2048", "maxTextureSize: 1024")
    soft = ART / "Vitrais_Luz.png"
    write_light(texture, soft)
    for image in (texture, soft):
        Path(str(image) + ".meta").write_text(re.sub(r"guid: \w+", "guid: " + guid(image.name), base, count=1), encoding="utf-8")
    meta(ART / "Vitrais.shader", "ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n")
    quiet = ("_GLOSSYREFLECTIONS_OFF", "_SPECULARHIGHLIGHTS_OFF")
    sheet = guid("Vitrais.png")
    material("Vidro_Vitral", STANDARD, {"_EmissionMap": sheet, "_MainTex": sheet}, MATTE,
             {"_Color": (.8, .8, .8, 1), "_EmissionColor": (.3, .3, .3, 1)}, ("_EMISSION",) + quiet)
    material("Cruz_Madeira", STANDARD, {}, MATTE, {"_Color": (.44, .26, .14, 1), "_EmissionColor": (0, 0, 0, 1)}, quiet)
    material("Altar_Pano", STANDARD, {}, MATTE, {"_Color": (.93, .90, .82, 1), "_EmissionColor": (0, 0, 0, 1)}, quiet)
    material("Altar_Ouro", STANDARD, {}, MATTE, {"_Color": (.86, .64, .24, 1), "_EmissionColor": (0, 0, 0, 1)}, quiet)
    material("Altar_Livro", STANDARD, {}, MATTE, {"_Color": (.48, .13, .12, 1), "_EmissionColor": (0, 0, 0, 1)}, quiet)
    material("Luz_Vitral", f"{{fileID: 4800000, guid: {guid('Vitrais.shader')}, type: 3}}", {"_MainTex": guid("Vitrais_Luz.png")},
             {"_SunStrength": SUN, "_SkyStrength": SKY},
             {"_Low": (.2, -.2, .2, 0), "_High": (7, 3.8, 12.4, 0)})
    glass, frame = build_windows()
    meshes = {"Vitrais_Vidro": glass, "Vitrais_Moldura": frame, "Vitrais_Volume": build_volume(),
              "Cruz_Torre": build_cross("torre", (3.6, 10.4 + 1.93, -1.8), 1.55, .98, .16, .68, ((.40, .55), (.28, .28))),
              "Cruz_Altar": build_cross("altar", (3.6, .15, 12.08), 2.35, 1.15, .13, .72, ((.44, .12),)), **build_altar()}
    for name, mesh in meshes.items():
        mesh.write(ART / f"{name}.asset", name)
    return meshes


SUN, SKY = .85, .16


def write_prefab():
    text = PREFAB.read_text(encoding="utf-8")
    head, *docs = re.split(r"(?m)^(?=--- )", text)
    key = lambda d: re.match(r"--- !u!\d+ &(-?\d+)", d)[1]
    root = next(d for d in docs if d.startswith("--- !u!4 ") and "m_Father: {fileID: 0}" in d)
    mine = {str(file_id(n)) for n in NAMES}
    docs = [d for d in docs if key(d) not in mine]
    by = {key(d): i for i, d in enumerate(docs)}

    # Saem as janelas de casa da nave e o altar antigo. Caixilho e altar só perdem o desenho (e o que a cena pôs
    # dentro dele): a caixa de colisão fica.
    for serial, pieces in [(i, ("caixilho", "peitoril", "veneziana_azul_e", "veneziana_azul_d")) for i in range(1, 6)] + [(1, ("altar_200",))]:
        for piece in pieces:
            i = next(k for k, d in enumerate(docs) if d.startswith("--- !u!1 ") and f"m_Name: {piece}_{serial:02}\n" in d)
            if piece not in ("caixilho", "altar_200"):
                docs[i] = docs[i].replace("m_IsActive: 1", "m_IsActive: 0")
                continue
            transform = docs[by[re.search(r"component: \{fileID: (-?\d+)", docs[i])[1]]]
            child = docs[by[re.search(r"m_Children:\n  - \{fileID: (-?\d+)", transform)[1]]]
            k = by[re.search(r"m_PrefabInstance: \{fileID: (-?\d+)", child)[1]]
            if "propertyPath: m_IsActive" in docs[k]:
                continue
            source = re.search(r"m_SourcePrefab: \{fileID: \d+, guid: (\w+)", docs[k])[1]
            docs[k] = docs[k].replace("    m_RemovedComponents:", f"""    - target: {{fileID: 919132149155446097, guid: {source}, type: 3}}
      propertyPath: m_IsActive
      value: 0
      objectReference: {{fileID: 0}}
    m_RemovedComponents:""", 1)

    k = by[key(root)]
    group = str(file_id("grupo/t"))
    docs[k] = docs[k].replace(f"  - {{fileID: {group}}}\n", "").replace("  m_Father:", f"  - {{fileID: {group}}}\n  m_Father:", 1)

    added = []

    def entity(name, label, parent, children=(), components=(), layer=0):
        t = file_id(name + "/t")
        listed = "".join(f"  - component: {{fileID: {c}}}\n" for c in (t, *components))
        kids = "\n" + "".join(f"  - {{fileID: {file_id(c + '/t')}}}\n" for c in children) if children else " []\n"
        added.append(f"""--- !u!1 &{file_id(name + "/g")}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
{listed}  m_Layer: {layer}
  m_Name: {label}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
""")
        added.append(f"""--- !u!4 &{t}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {file_id(name + "/g")}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children:{kids}  m_Father: {{fileID: {parent}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
""")

    def drawn(name, label, mesh, skin, shadows, receive=1, collider=None):
        """shadows: 0 não projeta, 1 projeta, 3 só a sombra."""
        ids = [file_id(name + "/f"), file_id(name + "/r")] + ([file_id(name + "/c")] if collider else [])
        entity(name, label, group, components=ids, layer=SOLID)
        owner = f"""  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {file_id(name + "/g")}}}
"""
        added.append(f"--- !u!33 &{ids[0]}\nMeshFilter:\n{owner}"
                     f"  m_Mesh: {{fileID: 4300000, guid: {guid(mesh + '.asset')}, type: 2}}\n")
        added.append(f"""--- !u!23 &{ids[1]}
MeshRenderer:
{owner}  m_Enabled: {0 if name == "luz" else 1}
  m_CastShadows: {shadows}
  m_ReceiveShadows: {receive}
  m_DynamicOccludee: 1
  m_StaticShadowCaster: 0
  m_MotionVectors: 1
  m_LightProbeUsage: 1
  m_ReflectionProbeUsage: 1
  m_RayTracingMode: 2
  m_RayTraceProcedural: 0
  m_RenderingLayerMask: 1
  m_RendererPriority: 0
  m_Materials:
  - {{fileID: 2100000, guid: {skin}, type: 2}}
  m_StaticBatchInfo:
    firstSubMesh: 0
    subMeshCount: 0
  m_StaticBatchRoot: {{fileID: 0}}
  m_ProbeAnchor: {{fileID: 0}}
  m_LightProbeVolumeOverride: {{fileID: 0}}
  m_ScaleInLightmap: 1
  m_ReceiveGI: 1
  m_SortingLayerID: 0
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_AdditionalVertexStreams: {{fileID: 0}}
""")
        if collider:
            (cx, cy, cz), (sx, sy, sz) = collider
            added.append(f"""--- !u!65 &{ids[2]}
BoxCollider:
{owner}  m_Material: {{fileID: 0}}
  m_IncludeLayers:
    serializedVersion: 2
    m_Bits: 0
  m_ExcludeLayers:
    serializedVersion: 2
    m_Bits: 0
  m_LayerOverridePriority: 0
  m_IsTrigger: 0
  m_ProvidesContacts: 0
  m_Enabled: 1
  serializedVersion: 3
  m_Size: {{x: {sx}, y: {sy}, z: {sz}}}
  m_Center: {{x: {cx}, y: {cy}, z: {cz}}}
""")

    parts = ("vidro", "moldura", "sombra", "luz", "cruz_torre", "cruz_altar", *ALTAR)
    entity("grupo", GROUP, key(root), parts, (file_id("grupo/m"),))
    drawn("vidro", "Vidros", "Vitrais_Vidro", guid("Vidro_Vitral.mat"), 0)
    drawn("moldura", "Molduras", "Vitrais_Moldura", STONE, 0)
    # O sol branco não entra pelos vãos: quem colore a nave é a projeção. Fica mesmo com as paredes ocultas.
    drawn("sombra", "Sombra dos vitrais", "Vitrais_Vidro", guid("Vidro_Vitral.mat"), 3)
    drawn("luz", "Luz dos vitrais", "Vitrais_Volume", guid("Luz_Vitral.mat"), 0, 0)
    drawn("cruz_torre", "Cruz da torre", "Cruz_Torre", STONE, 1)
    drawn("cruz_altar", "Cruz do altar", "Cruz_Altar", guid("Cruz_Madeira.mat"), 1, collider=((3.6, 1.2, 12.08), (.44, 2.1, .44)))

    for name, (label, mesh, skin) in ALTAR.items():
        drawn(name, label, mesh, skin, 1)

    panes = ""
    for _, (x, z), foot, (rx, rz), depth, design in WINDOWS:
        if not depth:
            continue
        (w, h), rect = light_size(design), light_rect(design)
        panes += (f"  - Center: {{x: {x}, y: {foot + pane_size(design)[1] / 2:.4f}, z: {z}}}\n    Right: {{x: {rx}, y: 0, z: {rz}}}\n"
                  f"    Size: {{x: {w:.4f}, y: {h:.4f}}}\n    Atlas: {{x: {rect[0]:.6f}, y: {rect[1]:.6f}, z: {rect[2]:.6f}, w: {rect[3]:.6f}}}\n")
    script = re.search(r"guid: (\w+)", (PROJECT / "Scripts/Prototype/StainedGlass.cs.meta").read_text())[1]
    added.append(f"""--- !u!114 &{file_id("grupo/m")}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {file_id("grupo/g")}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: Assembly-CSharp::Freyja.Prototype.StainedGlass
  Panes:
{panes}  glass: {{fileID: {file_id("vidro/r")}}}
  projection: {{fileID: {file_id("luz/r")}}}
  shell:
  - {{fileID: {file_id("vidro/r")}}}
  - {{fileID: {file_id("moldura/r")}}}
  - {{fileID: {file_id("cruz_torre/r")}}}
  dayGlow: {{r: 0.3, g: 0.3, b: 0.3, a: 1}}
  nightGlow: {{r: 1.25, g: 0.95, b: 0.62, a: 1}}
""")
    PREFAB.write_text(head + "".join(docs).rstrip("\n") + "\n" + "".join(added), encoding="utf-8")


ALTAR = {"altar_pedra": ("Altar de pedra", "Altar_Pedra", STONE),
         "altar_pano": ("Toalha e velas do altar", "Altar_Pano", guid("Altar_Pano.mat")),
         "altar_ouro": ("Dourados do altar", "Altar_Ouro", guid("Altar_Ouro.mat")),
         "altar_livro": ("Livro do altar", "Altar_Livro", guid("Altar_Livro.mat"))}
NAMES = [f"{n}/{k}" for n in ("grupo", "vidro", "moldura", "sombra", "luz", "cruz_torre", "cruz_altar", *ALTAR) for k in "gtfrcm"]

if __name__ == "__main__":
    script_meta = PROJECT / "Scripts/Prototype/StainedGlass.cs.meta"
    if not script_meta.exists():
        script_meta.write_text(f"fileFormatVersion: 2\nguid: {guid('StainedGlass.cs')}\n")
    made = write_art()
    write_prefab()
    for name, mesh in made.items():
        print(f"{name}: {len(mesh.faces)} triângulos")
