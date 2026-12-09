"""Túnel da mina em estilo rústico (spec 183; protótipo aprovado por Bruno em 2026-12-09). Mina abandonada: galeria de rocha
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
for name in ("Rústico | rocha", "Rústico | terra", "Rústico | madeira podre", "Rústico | ferrugem", "Rústico | teia",
             "Rústico | placa", "Rústico | chama"):
    if name not in bpy.data.materials: bpy.data.materials.new(name)
ROCK, EARTH, WOOD, RUST, WEB = "Rústico | rocha", "Rústico | terra", "Rústico | madeira podre", "Rústico | ferrugem", "Rústico | teia"
SIGN, FLAME = "Rústico | placa", "Rústico | chama"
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


L = 52.2  # ruína (x 0) → ilhota (x L); igual a Tools/Tunel183/layout.py


def room_factor(x):
    """0 no corredor, 1 na câmara do meio (x 23,4–28,8)."""
    return smooth(min(1, max(0, (x - 23.0) / 1.4))) * smooth(min(1, max(0, (29.2 - x) / 1.4)))


def floor_at(x):
    """Piso: rampa de 2 m nas pontas (x 0,2–3,6 e 48,6–52,0), como as rampas de colisão do Assemble."""
    if x < 3.6: return 2.0 * min(1, (3.6 - x) / 3.4)
    if x > 48.6: return 2.0 * min(1, (x - 48.6) / 3.4)
    return 0.0


def sway(x):
    """Desvio lateral do eixo (m); zero nas rampas e na câmara. Mesma fórmula em layout.py."""
    edge = smooth(min(1, max(0, (x - 3.6) / 2))) * smooth(min(1, max(0, (48.6 - x) / 2)))
    return .2 * math.sin((x - 3.6) * .42) * edge * (1 - room_factor(x))


def tunnel_gallery(collision=False):
    """Galeria inteira, reta: rampa, corredor estreito, câmara alargada, corredor, rampa. Teto baixo e torto."""
    N, step = 14, .45
    rings = int(round(L / step)) + 1
    jit = [[R.uniform(-1, 1) for _ in range(N)] for _ in range(rings)]
    verts, faces, mats = [], [], []
    for i in range(rings):
        x = min(L, i * step); room = room_factor(x); fl = floor_at(x)
        rx = 1.1 + 1.45 * room + .08 * math.sin(x * 1.3)
        top = 2.35 + .35 * room + .1 * math.sin(x * .9 + 1)  # mínimo ~2,15 m com o desnível: o jogador (1,8 m) passa
        for j in range(N):
            t = 2 * math.pi * j / N - math.pi / 2
            k = jit[i][j] if 0 < i < rings - 1 else jit[i][j] * .3
            c, sn = math.cos(t), math.sin(t)
            if sn < 0:  # metade de baixo achatada (superelipse): piso andável de ~1,4 m e parede que sobe rápido
                c, sn = math.copysign(abs(c) ** .5, c), -abs(sn) ** .5
            else:  # paredes quase a prumo até a altura da cabeça, abóbada só no alto (o jogador não engancha)
                c = math.copysign(abs(c) ** .5, c)
            y = sway(x) + (rx + .12 * k) * c
            z = top / 2 + (top / 2 + (.14 if sn < 0 else .1) * k) * sn
            z = fl + (R.uniform(0, .04) if z < .02 else z)
            verts.append((x, y, z))
    for i in range(rings - 1):
        for j in range(N):
            a, b = i * N + j, i * N + (j + 1) % N
            faces.append((a, a + N, b + N, b))
            mats.append(1 if verts[a][2] - floor_at(verts[a][0]) < .05 and verts[b][2] - floor_at(verts[b][0]) < .05 else 0)
    if not collision:  # o visual tem as duas faces; a colisão, uma só (faces sobrepostas prendem o jogador)
        faces += [tuple(reversed(f)) for f in faces]; mats += mats
    faces.append(tuple(range(N))); mats.append(0)
    faces.append(tuple(reversed(range((rings - 1) * N, rings * N)))); mats.append(0)
    return raw("galeria_tunel_colisao" if collision else "galeria_tunel", verts, faces, (ROCK, EARTH), mats)


def mine_lamp():
    """Lampião de mina velho pendurado num gancho do teto (origem no teto): base de ferro amassada, gaiola
    de quatro hastes, chama pequena e chapéu torto. Altura total ~0,85 m."""
    parts = [box("haste", (0, 0, -.2), (.02, .02, .4), RUST), box("argola", (0, 0, -.42), (.07, .02, .05), RUST),
             box("alca", (0, 0, -.47), (.12, .015, .015), RUST, tilt(ry=8))]
    parts.append(cylinder("chapeu", (0, 0, -.52), .075, .05, RUST, tilt(rx=6), 7))
    for a in range(4):
        ang = math.radians(45 + a * 90)
        parts.append(box("grade", (.055 * math.cos(ang), .055 * math.sin(ang), -.63), (.012, .012, .18), RUST, tilt(rx=(a - 1.5) * 3)))
    parts.append(box("chama", (0, 0, -.65), (.035, .035, .07), FLAME, tilt(rz=20)))
    parts.append(cylinder("pavio", (0, 0, -.7), .02, .03, RUST, sides=5))
    parts.append(cylinder("base", (0, 0, -.75), .07, .07, RUST, tilt(rx=-5), 7))
    return parts


def big_sign():
    """Placa grande da mineração, de pé sobre dois esteios (não depende da rocha irregular). Face pintada
    1,4 × 0,7 m virada para −y; quem lê vê a ruína à esquerda (−x) e a ilhota à direita (+x)."""
    parts = [box("esteio", (side * .62, .04, .95), (.1, .1, 1.9), WOOD, tilt(ry=side * -2)) for side in (-1, 1)]
    parts.append(box("fundo", (0, .02, 1.45), (1.48, .05, .78), WOOD))
    w, z0, z1, y = .7, 1.1, 1.8, -.006
    mesh = bpy.data.meshes.new("pintura"); mesh.from_pydata([(-w, y, z0), (w, y, z0), (w, y, z1), (-w, y, z1)], [], [(0, 1, 2, 3)])
    mesh.materials.append(material(SIGN)); uv = mesh.uv_layers.new(name="UVMap")
    for loop, co in zip(mesh.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): uv.data[loop.index].uv = co
    parts.append(link(bpy.data.objects.new("pintura", mesh)))
    return parts


def box_uv(obj):
    """UV por projeção na face dominante, 1 m = 1 repetição (32 px/m nas texturas de 32)."""
    mesh = obj.data
    if mesh.uv_layers: return obj
    uv = mesh.uv_layers.new(name="UVMap")
    for polygon in mesh.polygons:
        axis = max(range(3), key=lambda i: abs(polygon.normal[i])); u, v = [i for i in range(3) if i != axis]
        for loop in polygon.loop_indices:
            co = mesh.vertices[mesh.loops[loop].vertex_index].co; uv.data[loop].uv = (co[u], co[v])
    return obj


def exp(slug, parts): return export(slug, [box_uv(p) for p in parts])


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


state = R.getstate(); gallery = tunnel_gallery(); R.setstate(state)  # mesma rocha para o visual e a colisão
done = [exp("galeria_tunel", [gallery]), exp("galeria_tunel_colisao", [tunnel_gallery(collision=True)]),
        exp("escora_torta_a", prop_frame(seed=1)), exp("escora_torta_b", prop_frame(seed=2)),
        exp("escora_quebrada", prop_frame(broken=True, seed=3)), exp("viga_rachada", cracked_beam()),
        exp("trilhos_tortos_a", rails(1, missing=(1,))), exp("trilhos_tortos_b", rails(2, missing=(0, 2), bend=5)),
        exp("trilhos_tortos_c", rails(3)),
        exp("pedras_caidas", rubble(4, 9, .7, .55)), exp("entulho_pequeno", rubble(5, 6, .35, .22)),
        exp("teia_canto", [web()]), exp("lampiao_mina", mine_lamp()), exp("placa_mina_grande", big_sign())]
print("EXPORT", len(done))
