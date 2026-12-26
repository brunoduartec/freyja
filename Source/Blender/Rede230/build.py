"""Rede de Celina (spec 230): uma dobra segurada entre as mãos e o monte já dobrado.
Da spec 238: o varal de secar e o monte grande da praia de pescadores.
Uso: blender -b --factory-startup --python Source/Blender/Rede230/build.py"""
import bpy, json, math, os, random
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../.."))
ART = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Props/Rede230")
random.seed(230)
bpy.ops.wm.read_factory_settings(use_empty=True)

# Malha em losangos, 32 px, com nós nos cruzamentos. Tile = 16 cm.
def texture(name, back):
    size, cell = 32, 16
    image = bpy.data.images.new(name, size, size, alpha=True)
    pixels = []
    for y in range(size):
        for x in range(size):
            a, b = (x + y) % cell, (x - y) % cell
            if a < 3 and b < 3: pixels += [.52, .40, .26, 1]
            elif a < 2 or b < 2: pixels += [.80, .70, .52, 1]
            else: pixels += back
    image.pixels = pixels
    image.filepath_raw = os.path.join(ART, name + ".png")
    image.file_format = "PNG"
    image.save()
    return image

def material(name, image=None, color=(1, 1, 1, 1)):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    shader = m.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = color
    shader.inputs["Roughness"].default_value = 1
    if image:
        node = m.node_tree.nodes.new("ShaderNodeTexImage")
        node.image, node.interpolation = image, "Closest"
        m.node_tree.links.new(node.outputs["Color"], shader.inputs["Base Color"])
        m.node_tree.links.new(node.outputs["Alpha"], shader.inputs["Alpha"])
    return m

OPEN = material("Rede_Malha", texture("Rede_Malha", [.80, .70, .52, 0]))
PILE = material("Rede_Monte", texture("Rede_Monte", [.42, .33, .23, 1]))
ROPE = material("Rede_Corda", color=(.50, .36, .20, 1))
CORK = material("Rede_Cortica", color=(.72, .34, .20, 1))
MATS = [OPEN, PILE, ROPE, CORK]

class Mesh:
    def __init__(self): self.v, self.f, self.uv, self.m = [], [], [], []
    def face(self, points, uvs, mat, both=False):
        for order in ((1, -1) if both else (1,)):
            i = len(self.v)
            self.v += points[::order]
            self.f.append(tuple(range(i, i + len(points))))
            self.uv += uvs[::order]
            self.m.append(mat)
    def tube(self, path, radius, mat, sides=5):
        rings = []
        for i, p in enumerate(path):
            t = (Vector(path[min(i + 1, len(path) - 1)]) - Vector(path[max(i - 1, 0)])).normalized()
            n = t.cross(Vector((0, 0, 1)) if abs(t.z) < .9 else Vector((1, 0, 0))).normalized()
            b = t.cross(n)
            rings.append([tuple(Vector(p) + (n * math.cos(2 * math.pi * k / sides) + b * math.sin(2 * math.pi * k / sides)) * radius) for k in range(sides)])
        for a, c in zip(rings, rings[1:]):
            for k in range(sides):
                q = (k + 1) % sides
                self.face([a[k], c[k], c[q], a[q]], [(0, 0)] * 4, mat)
        for ring, order in ((rings[0], 1), (rings[-1], -1)): self.face(ring[::order], [(0, 0)] * sides, mat)
    def build(self, name, mats=MATS):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.v, [], self.f)
        layer = mesh.uv_layers.new(name="UVMap")
        for i, uv in enumerate(self.uv): layer.data[i].uv = uv
        for m in mats: mesh.materials.append(m)
        for polygon, m in zip(mesh.polygons, self.m): polygon.material_index = m
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        return obj

# Origem no meio da borda de cima. Ela vai de uma mão à outra no eixo X e o pano cai em -Z.
def held():
    g, W, H, cols, rows = Mesh(), .50, .52, 14, 6
    def point(c, r, layer):
        x, z = c / cols - .5, r / rows
        sag = .05 * (1 - (2 * x) ** 2)
        length = H * (.74 if layer else 1)
        wave = math.sin(c * 1.75 + layer) * (.012 + .030 * z)
        return (x * W * (1 - .16 * z), wave + (.035 if layer else -.01), -sag - z * length)
    for layer in range(2):
        for r in range(rows):
            for c in range(cols):
                # A última carreira ficou por terminar: faltam malhas na barra da frente.
                if layer == 0 and r == rows - 1 and c in (3, 4, 8, 11, 12): continue
                ids = [(c, r), (c, r + 1), (c + 1, r + 1), (c + 1, r)]
                g.face([point(a, b, layer) for a, b in ids],
                       [(a / cols * .62 / .16, -b / rows * H / .16) for a, b in ids], 0, both=True)
    g.tube([point(c, 0, 0) for c in range(cols + 1)], .009, 2)
    for c in (2, 7, 12):
        x, y, z = point(c, 0, 0)
        g.tube([(x - .028, y, z), (x + .028, y, z)], .022, 3, 6)
    return g.build("Rede_NaMao")

# Rede dobrada em sanfona, origem embaixo, no centro. É a mesma malha vazada da que Rosa segura: cada volta deixa ver
# a de baixo e o banco. Malha larga e poucas voltas: fechada, de longe ela vira uma mancha.
def pile():
    g, folds, cols, rows, lift, tile = Mesh(), 4, 12, 6, .034, .26
    W, D = .72, .34
    wave = [(random.uniform(0, 6), random.uniform(-.014, .014), random.uniform(.94, 1.04)) for _ in range(folds)]
    def point(k, c, r):
        turn, shift, wide = wave[k]
        x, y = c / cols - .5, r / rows - .5
        edge = .008 * math.sin(c * 1.9 + turn)
        # As pontas do pano caem um pouco; o meio de cada volta ondula sobre a de baixo.
        z = .008 + k * lift + .007 * math.sin(c * 1.1 + turn) * math.cos(r * 1.3 + turn) - .010 * k / folds * (2 * abs(x)) ** 4
        return (x * W * wide + shift, y * (D - k * .006) + edge, z)
    along = 0
    for k in range(folds):
        order = range(rows + 1) if k % 2 == 0 else range(rows, -1, -1)
        strip = [[point(k, c, r) for c in range(cols + 1)] for r in order]
        if k + 1 < folds:
            # A volta: meia-cana que liga esta camada à de cima.
            last, over = strip[-1], [point(k + 1, c, rows if k % 2 == 0 else 0) for c in range(cols + 1)]
            out = 1 if k % 2 == 0 else -1
            for a in (.25, .5, .75):
                bulge = .020 * math.sin(math.pi * a)
                strip.append([tuple(Vector(p).lerp(Vector(q), a) + Vector((0, out * bulge, 0))) for p, q in zip(last, over)])
            strip.append(over)
        for low, high in zip(strip, strip[1:]):
            step = (Vector(high[cols // 2]) - Vector(low[cols // 2])).length
            for c in range(cols):
                u = [c / cols * W / tile, (c + 1) / cols * W / tile]
                v = [along / tile, (along + step) / tile]
                g.face([low[c], low[c + 1], high[c + 1], high[c]], [(u[0], v[0]), (u[1], v[0]), (u[1], v[1]), (u[0], v[1])], 0, both=True)
            along += step
    z = .008 + folds * lift
    g.tube([(-.30 + .6 * i / 12, .05 * math.sin(i * 1.1), z + .004) for i in range(13)], .010, 2)
    for x in (-.2, -.02, .17):
        y = .05 * math.sin((x + .30) / .6 * 12 * 1.1)
        g.tube([(x - .03, y, z + .010), (x + .03, y, z + .010)], .024, 3, 6)
    return g.build("Rede_Monte")

# Spec 238: madeira das estacas do varal, em veios verticais de 32 px (sorteio próprio, não mexe na C03).
def wood_texture(name):
    size, rng = 32, random.Random(238)
    image = bpy.data.images.new(name, size, size, alpha=True)
    tones = [rng.choice(([.45, .31, .19], [.52, .37, .23], [.40, .27, .17])) for x in range(size)]
    pixels = []
    for y in range(size):
        for x in range(size):
            dark = .8 if (x % 9 == 0 or rng.random() < .04) else 1
            pixels += [c * dark for c in tones[x]] + [1]
    image.pixels = pixels
    image.filepath_raw = os.path.join(ART, name + ".png")
    image.file_format = "PNG"
    image.save()
    return image

WOOD = material("Rede_Madeira", wood_texture("Rede_Madeira"))

# Varal de 4 m ao longo de X, origem no chão, no meio. Malha de 40 cm para os fios lerem de longe.
def rack():
    g, half, top, cols, rows = Mesh(), 2.0, 1.42, 20, 6
    for side in (-1, 1):
        x = side * half
        base, head = Vector((x, 0, -.15)), Vector((x + side * .05, 0, 1.55))
        sides = 7
        rings = []
        for p, r in ((base, .085), (base.lerp(head, .5), .075), (head, .062)):
            rings.append([(p.x + r * math.cos(2 * math.pi * k / sides), p.y + r * math.sin(2 * math.pi * k / sides), p.z) for k in range(sides)])
        for a, c in zip(rings, rings[1:]):
            for k in range(sides):
                q = (k + 1) % sides
                g.face([a[k], a[q], c[q], c[k]], [(k / sides, a[k][2]), ((k + 1) / sides, a[q][2]), ((k + 1) / sides, c[q][2]), (k / sides, c[k][2])], 4)
        g.face(rings[-1], [(q[0] * 4, q[1] * 4) for q in rings[-1]], 4)
        g.tube([(head.x, 0, top - .03), (head.x, 0, top + .035)], .082, 2, 7)  # volta da corda na estaca
        g.tube([(head.x, 0, top), (x + side * .42, -.12, .02)], .016, 2)  # estai até a areia
    rope = lambda u: (u * (half + .04), 0, top - .14 * (1 - u * u))
    g.tube([rope(i / 8 - 1) for i in range(17)], .022, 2)
    def point(c, r):
        u, z = c / cols * 2 - 1, r / rows
        high = rope(u * .93)[2]
        low = .42 - .26 * (1 - u * u) + .05 * math.sin(c * 1.3)
        belly = -.34 * math.sin(math.pi * min(z * .85, 1)) * (1 - .6 * u * u)
        return (u * .93 * half * (1 - .05 * z), belly + .06 * math.sin(c * 1.6) * z, high + (low - high) * z)
    for r in range(rows):
        for c in range(cols):
            ids = [(c, r), (c, r + 1), (c + 1, r + 1), (c + 1, r)]
            g.face([point(a, b) for a, b in ids], [(a / cols * 3.72 / .40, -b / rows * 1.15 / .40) for a, b in ids], 0, both=True)
    g.tube([point(c, rows) for c in range(cols + 1)], .018, 2)
    for c in (0, cols):
        g.tube([point(c, r) for r in range(rows + 1)], .016, 2)
    for c in (2, 5, 8, 11, 14, 17):  # boias de cortiça na tralha de baixo
        x, y, z = point(c, rows)
        g.tube([(x - .065, y, z), (x + .065, y, z)], .055, 3, 7)
    return g.build("Rede_Varal", MATS + [WOOD])

# Monte de 1,4 m na areia, origem embaixo, no centro.
def beach_pile():
    g, z, rng = Mesh(), -.02, random.Random(2380)
    for layer, (w, d, h) in enumerate(((.70, .43, .09), (.55, .36, .09), (.42, .27, .085), (.27, .19, .08))):
        n = 18
        ox, oy = rng.uniform(-.07, .07), rng.uniform(-.04, .04)
        wob = [rng.uniform(.86, 1.08) for k in range(n)]
        def ring(grow, top):
            out = []
            for k in range(n):
                a = 2 * math.pi * k / n
                out.append((ox + math.cos(a) * (w + grow) * wob[k], oy + math.sin(a) * (d + grow) * wob[k], top + .018 * math.sin(k * 2.3 + layer)))
            return out
        rings = [ring(.02, z), ring(-.01, z + h * .6), ring(-.09, z + h)]
        for a, b in zip(rings, rings[1:]):
            for k in range(n):
                q = (k + 1) % n
                g.face([a[k], a[q], b[q], b[k]], [(k * .35, 0), (k * .35 + .35, 0), (k * .35 + .35, .25), (k * .35, .25)], 1)
        g.face(rings[-1], [(p[0] / .40, p[1] / .40) for p in rings[-1]], 1)
        z += h * .85
    for start, turn, lift in ((0, 1, .0), (2.2, -1, .03), (4.1, 1, .06)):  # cordas soltas sobre o monte
        path = []
        for i in range(15):
            t = i / 14
            a = start + turn * t * 2.6
            r = .95 - .75 * math.sin(math.pi * t)
            path.append((.70 * r * math.cos(a), .43 * r * math.sin(a), .045 + lift + .27 * (1 - r)))
        g.tube(path, .020, 2)
    for x, y, h in ((-.50, -.20, .12), (-.22, -.33, .12), (.16, -.30, .15), (.48, -.16, .12), (.05, .02, .33)):
        g.tube([(x - .06, y, h), (x + .06, y + .02, h)], .052, 3, 7)
    return g.build("Rede_MontePraia")

report = {}
for obj in (held(), pile(), rack(), beach_pile()):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=os.path.join(ART, obj.name + ".fbx"), use_selection=True, object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
    report[obj.name] = {"faces": len(obj.data.polygons), "dim": [round(v, 3) for v in obj.dimensions]}
bpy.data.objects["Rede_Monte"].location.y = .8
bpy.data.objects["Rede_Varal"].location.y = 2.6
bpy.data.objects["Rede_MontePraia"].location.y = 1.6
for image in bpy.data.images: image.pack()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), "Rede230.blend"))
print("REDE", json.dumps(report))
