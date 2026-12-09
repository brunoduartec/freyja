"""Protótipo rústico do túnel da mina (spec 183, para aprovação). Mina abandonada: galeria de rocha
escavada irregular, escoras tortas e quebradas, trilhos tortos com dormentes faltando, pedras e teias.
Eixo do túnel em +X, linha central em y 0, piso em z 0. Uso, na raiz:
  blender -b Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend -P Source/Blender/Tunel183Rustico/exportar.py
"""
import math, os, random
import bpy, bmesh
from mathutils import Matrix, Vector

ROOT = os.getcwd()
base = open(os.path.join(ROOT, "Source/Blender/ArmazemModular172/exportar.py"), encoding="utf-8").read()
exec(base.split("os.makedirs(OUT, exist_ok=True)")[0].replace("a172_", "r183_"))
OUT = os.path.join(ROOT, "Freyja/Assets/_Project/Art/Environment/Tunel183Rustico")
os.makedirs(OUT, exist_ok=True)
for name in ("Rústico | rocha", "Rústico | terra", "Rústico | madeira podre", "Rústico | ferrugem", "Rústico | teia"):
    if name not in bpy.data.materials: bpy.data.materials.new(name)
ROCK, EARTH, WOOD, RUST, WEB = "Rústico | rocha", "Rústico | terra", "Rústico | madeira podre", "Rústico | ferrugem", "Rústico | teia"
R = random.Random(183)


def raw(name, verts, faces, finishes, mats):
    """Malha com faces na ordem dada (normais para dentro da galeria; sem recálculo)."""
    mesh = bpy.data.meshes.new(name); mesh.from_pydata(verts, [], faces)
    for f in finishes: mesh.materials.append(material(f))
    for p, m in zip(mesh.polygons, mats): p.material_index = m
    uv = mesh.uv_layers.new(name="UVMap")
    for polygon in mesh.polygons:
        axis = max(range(3), key=lambda i: abs(polygon.normal[i])); u, v = [i for i in range(3) if i != axis]
        for loop in polygon.loop_indices:
            co = mesh.vertices[mesh.loops[loop].vertex_index].co; uv.data[loop].uv = (co[u], co[v])
    return link(bpy.data.objects.new(name, mesh))


def smooth(t): return t * t * (3 - 2 * t)


def gallery():
    """Galeria de 22 m: corredor estreito (0–10), câmara alargada (10–15,4), corredor que some no escuro."""
    N, step, L = 14, .45, 22.0
    rings = int(L / step) + 1
    jit = [[R.uniform(-1, 1) for _ in range(N)] for _ in range(rings)]
    verts, faces, mats = [], [], []
    for i in range(rings):
        x = i * step
        room = smooth(min(1, max(0, (x - 9.6) / 1.4))) * smooth(min(1, max(0, (15.8 - x) / 1.4)))
        rx = 1.0 + 1.6 * room + .08 * math.sin(x * 1.3)
        top = 2.15 + .35 * room + .12 * math.sin(x * .9 + 1) - (.18 if 6.5 < x < 7.6 else 0)  # teto mais baixo num trecho
        sway = .18 * math.sin(x * .55) * (1 - room)
        for j in range(N):
            t = 2 * math.pi * j / N - math.pi / 2  # j=0 embaixo, sentido anti-horário visto de +x
            k = jit[i][j]
            y = sway + (rx + .16 * k) * math.cos(t)
            z = top / 2 + (top / 2 + .14 * k) * math.sin(t)
            if z < .02: z = R.uniform(0, .04)  # piso quase plano, com desnível de poucos cm
            verts.append((x, y, z))
    for i in range(rings - 1):
        for j in range(N):
            a, b = i * N + j, i * N + (j + 1) % N
            faces.append((a, a + N, b + N, b))
            mats.append(1 if verts[a][2] < .05 and verts[b][2] < .05 else 0)
    faces += [tuple(reversed(f)) for f in faces]; mats += mats
    faces.append(tuple(range(N))); mats.append(0)
    faces.append(tuple(reversed(range((rings - 1) * N, rings * N)))); mats.append(0)
    return raw("galeria", verts, faces, (ROCK, EARTH), mats)


def tilt(rx=0, ry=0, rz=0):
    return Matrix.Rotation(math.radians(rz), 4, "Z") @ Matrix.Rotation(math.radians(ry), 4, "Y") @ Matrix.Rotation(math.radians(rx), 4, "X")


def prop_frame(broken=False, seed=0):
    """Quadro de escoras torto: dois esteios inclinados e um chapéu caído para um lado. Quebrado: um esteio
    partido ao meio e o chapéu pendurado de um lado só."""
    r = random.Random(seed); parts = []
    for side in (-1, 1):
        lean = r.uniform(3, 8) * -side; h = 1.95 if not (broken and side == 1) else .95
        parts.append(box("esteio", (r.uniform(-.05, .05), side * .82, h / 2), (.15, .14, h), WOOD, tilt(rx=lean, ry=r.uniform(-4, 4))))
        if broken and side == 1:
            parts.append(box("ponta", (.25, side * .95, .12), (.13, .13, .8), WOOD, tilt(rx=-70, rz=25)))
    sag = r.uniform(-5, 5)
    if broken:
        parts.append(box("chapeu", (0, -.15, 1.5), (.16, 1.9, .16), WOOD, tilt(rx=-24)))
    else:
        parts.append(box("chapeu", (0, 0, 2.0), (.17, 1.95, .16), WOOD, tilt(rx=sag)))
        parts.append(box("cunha", (.02, r.uniform(-.4, .4), 2.12), (.12, .3, .08), WOOD, tilt(rz=r.uniform(-20, 20))))
    return parts


def cracked_beam():
    """Chapéu rachado e arriado no meio, apoiado nos esteios."""
    parts = []
    for side in (-1, 1):
        parts.append(box("esteio", (0, side * .82, .95), (.15, .14, 1.9), WOOD, tilt(rx=side * -4)))
        parts.append(box("meia_viga", (0, side * .48, 1.86), (.17, 1.0, .15), WOOD, tilt(rx=side * 9)))
    parts.append(box("lasca", (.06, .05, 1.78), (.05, .3, .04), WOOD, tilt(rz=30)))
    return parts


def rails(seed, length=1.8, missing=(), bend=3):
    """Trilhos tortos e enferrujados; dormentes faltando ou soltos."""
    r = random.Random(seed); parts = []
    for side in (-1, 1):
        y0 = side * .36
        for k in range(3):
            x = (k + .5) * length / 3
            parts.append(box("trilho", (x, y0 + r.uniform(-.03, .03), .1), (length / 3 + .02, .05, .07), RUST, tilt(rz=r.uniform(-bend, bend), rx=r.uniform(-3, 3))))
    for k in range(3):
        if k in missing: continue
        x = (k + .5) * length / 3
        parts.append(box("dormente", (x + r.uniform(-.08, .08), r.uniform(-.08, .08), .04), (.16, 1.05, .08), WOOD, tilt(rz=r.uniform(-12, 12))))
    return parts


def rock(center, size, seed):
    r = random.Random(seed); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=.5)
    for v in bm.verts: v.co = Vector((v.co.x * (1 + r.uniform(-.25, .25)), v.co.y * (1 + r.uniform(-.25, .25)), v.co.z * (1 + r.uniform(-.25, .25))))
    bmesh.ops.transform(bm, matrix=Matrix.Translation(center) @ tilt(r.uniform(0, 40), r.uniform(0, 40), r.uniform(0, 180)) @ Matrix.Diagonal((*size, 1)), verts=bm.verts)
    return solid("pedra", bm, ROCK)


def rubble(seed, n, spread, big):
    r = random.Random(seed)
    return [rock((r.uniform(-spread, spread), r.uniform(-spread * .6, spread * .6), 0), [r.uniform(.12, big) for _ in range(2)] + [r.uniform(.08, big * .7)], seed * 31 + k) for k in range(n)]


def web():
    """Teia num canto: um quarto de disco em plano inclinado (recorte com alfa)."""
    bm = bmesh.new(); a = bm.verts.new((0, 0, 0)); b = bm.verts.new((0, .6, 0)); c = bm.verts.new((0, .6, -.6)); d = bm.verts.new((0, 0, -.6))
    bm.faces.new((a, b, c, d))
    a2, b2, c2, d2 = (bm.verts.new(v.co + Vector((.003, 0, 0))) for v in (a, b, c, d)); bm.faces.new((d2, c2, b2, a2))
    mesh = bpy.data.meshes.new("teia"); bm.to_mesh(mesh); bm.free(); mesh.materials.append(material(WEB))
    uv = mesh.uv_layers.new(name="UVMap")
    for loop in mesh.loops:
        co = mesh.vertices[loop.vertex_index].co; uv.data[loop.index].uv = (co.y / .6, -co.z / .6)
    return link(bpy.data.objects.new("teia", mesh))


def hook():
    """Gancho de ferro para pendurar o lampião: haste de 0,45 m com argola."""
    return [box("haste", (0, 0, -.22), (.02, .02, .45), RUST), box("argola", (0, 0, -.47), (.08, .02, .06), RUST)]


done = [export("galeria_prototipo", [gallery()]),
        export("escora_torta_a", prop_frame(seed=1)), export("escora_torta_b", prop_frame(seed=2)),
        export("escora_quebrada", prop_frame(broken=True, seed=3)), export("viga_rachada", cracked_beam()),
        export("trilhos_tortos_a", rails(1, missing=(1,))), export("trilhos_tortos_b", rails(2, missing=(0, 2), bend=5)),
        export("trilhos_tortos_c", rails(3)),
        export("pedras_caidas", rubble(4, 9, .7, .55)), export("entulho_pequeno", rubble(5, 6, .35, .22)),
        export("teia_canto", [web()]), export("gancho_lampiao", hook())]
print("EXPORT", len(done))
