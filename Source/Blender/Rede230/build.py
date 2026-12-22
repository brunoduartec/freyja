"""Rede de Celina (spec 230): uma dobra segurada entre as mãos e o monte já dobrado.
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
    def build(self, name):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.v, [], self.f)
        layer = mesh.uv_layers.new(name="UVMap")
        for i, uv in enumerate(self.uv): layer.data[i].uv = uv
        for m in MATS: mesh.materials.append(m)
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

# Origem embaixo, no centro.
def pile():
    g, z = Mesh(), 0
    for layer in range(5):
        w, d, h, n = .36 - layer * .018, .17 - layer * .006, .032, 14
        ox, oy = random.uniform(-.015, .015), random.uniform(-.01, .01)
        def ring(grow, top):
            out = []
            for k in range(n):
                a = 2 * math.pi * k / n
                s, c = math.sin(a), math.cos(a)
                e = lambda v: math.copysign(abs(v) ** .55, v)
                out.append((ox + e(c) * (w + grow), oy + e(s) * (d + grow), top + .005 * math.sin(k * 2.3 + layer)))
            return out
        rings = [ring(-.014, z), ring(0, z + h * .5), ring(-.014, z + h)]
        for a, b in zip(rings, rings[1:]):
            for k in range(n):
                q = (k + 1) % n
                g.face([a[k], a[q], b[q], b[k]], [(k * .5, 0), (k * .5 + .5, 0), (k * .5 + .5, .15), (k * .5, .15)], 1)
        g.face(rings[-1], [(p[0] / .16, p[1] / .16) for p in rings[-1]], 1)
        z += h * .92
    g.tube([(-.30 + .6 * i / 12, .05 * math.sin(i * 1.1), z + .012) for i in range(13)], .010, 2)
    for x in (-.2, -.02, .17):
        y = .05 * math.sin((x + .30) / .6 * 12 * 1.1)
        g.tube([(x - .03, y, z + .018), (x + .03, y, z + .018)], .024, 3, 6)
    return g.build("Rede_Monte")

report = {}
for obj in (held(), pile()):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=os.path.join(ART, obj.name + ".fbx"), use_selection=True, object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
    report[obj.name] = {"faces": len(obj.data.polygons), "dim": [round(v, 3) for v in obj.dimensions]}
bpy.data.objects["Rede_Monte"].location.y = .8
for image in bpy.data.images: image.pack()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), "Rede230.blend"))
print("REDE", json.dumps(report))
