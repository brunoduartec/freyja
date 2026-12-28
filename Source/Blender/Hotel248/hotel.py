"""Blender -b --factory-startup -P hotel.py. Cenário em metros (coordenadas Unity).

A malha leva o que o shader Hotel248/Cenario usa para não ficar lisa:
UV1 em metros (veio ao longo da peça), UV2 a posição dentro da face da caixa e UV3 o tamanho dela
(desgaste das quinas), e a cor de vértice com R = tom da peça, G = oclusão, B = sorteio da peça.
"""
from pathlib import Path
from math import sin, cos, tau, pi, ceil, sqrt
from random import Random
import sys
import bpy
import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

src = Path(__file__).resolve().parent
dest = src.parents[2] / 'Freyja/Assets/_Project/Resources/Hotel248'
rng = Random(248)
# Sorteio à parte: tom e textura não mexem na posição das peças.
acaso = Random(2480)
pick, rand = rng.choice, rng.uniform
assert bpy.app.background
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene = bpy.context.scene
scene.name = 'Continente'
scene.unit_settings.system = 'METRIC'

colors = dict(
    Boia='D64129', AcoFrio='638495', Ferro='222432', Bronze='855233', Ouro='e9a355', Chama='ffd681', Vidro='ffb054',
    Cal='e4d1b2', Areia='c9b49a', Sombra='88796f', Cantaria='a9978f', Junta='554a51',
    Marfim='eee4c7', Esmalte='c1d1d0', Cobalto='225080', Azul='4885a0',
    Pinho='235255', Verde='327475', Sulco='182e39', Noz='473038', Cedro='764736',
    Couro='a56135', Lona='c4832f', Alca='ebae4c', Corda='cfa878', Linho='dfdcd3',
    Laje1='79818b', Laje2='6b7482', Laje3='827e7d', Laje4='897469',
    Tabua1='56484a', Tabua2='6e5652', Tabua3='66504b', Tabua4='77605b',
    Folha='386148', Lima='7d944b', Musgo='25504a', Rosa='c23364', Flor='ef5682',
    Tapete='8b283a', Vaso='ad5337', Telha='874436', Costa='40536a', Monte='32455b', Nuvem='52677c',
    Branco='e6dcc2', Anil='2f5f93', Manta='8ea2a8', Listra='2a4a78', Vidraca='2b4c66', Tinta='7fa3ad', Ceu='c78f72',
    TelaMar='2c5876', TelaSombra='2b2f3e', TelaPele='b9825f', TelaClara='d9d0ba',
    Pena='ece8dc', PenaCinza='8794a6', Bico='e2a23c'
)
materials = {}
for name, color in colors.items():
    m = bpy.data.materials.new(name)
    rgb = tuple((v / 255) ** 2.2 for v in bytes.fromhex(color)) + (1,)
    m.diffuse_color = rgb
    if bpy.app.version < (5, 0):
        m.use_nodes = True
    bsdf = m.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = rgb
    bsdf.inputs['Roughness'].default_value = .36 if name.startswith(('Laje', 'Tabua')) else .84
    materials[name] = m

verts, faces, slots, parts, rims = [], [], [], [], []
# Faces de pano, com a normal suavizada entre elas.
macias = set()
SUBMERSO = -1.2
morros, estacas = [], []
# Estes revestimentos atravessam peças vizinhas, sem emenda. Os demais variam a cada peça.
CONTINUO = {'Cal', 'Sombra', 'Nuvem', 'Costa', 'Monte', 'Junta'}
# Quanto o tom muda de uma peça para outra.
VARIA = {'Tabua': .2, 'Noz': .13, 'Cedro': .15, 'Couro': .15, 'Laje': .13, 'Telha': .17, 'Vaso': .15,
         'Cantaria': .12, 'Areia': .09, 'Folha': .25, 'Lima': .25, 'Musgo': .25, 'Rosa': .2, 'Flor': .2}


def part(mat, axis):
    """Uma peça: direção do veio, deslocamento da textura, tom e sorteio."""
    if mat in CONTINUO:
        return None, 0, 0, 1, acaso.random()
    spread = VARIA.get(mat.rstrip('1234'), .06)
    return axis, acaso.uniform(0, 5), acaso.uniform(0, 5), 1+acaso.uniform(-spread, spread), acaso.random()


def unwrap(points, normal, axis, ou, ov):
    """Projeta a face em metros, com U no sentido do veio."""
    if axis is None or abs(normal.dot(axis)) > .93:
        up = Vector((0, 1, 0))
        along = Vector((1, 0, 0)) if abs(normal.y) > .93 else up.cross(normal).normalized()
        if axis is None and abs(normal.y) > .7:
            along = Vector((1, 0, 0))
    else:
        along = (axis-normal*normal.dot(axis)).normalized()
    across = normal.cross(along)
    if across.y < 0:
        across = -across
    return [(p.dot(along)+ou, p.dot(across)+ov) for p in points]


def finish(name, origin=(0, 0, 0)):
    # FBX -Z/Y, Unity espelha X.
    x, y, z = origin
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(x-i, z-k, j-y) for i, j, k in verts], [], faces)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = (-x, -z, y)
    scene.collection.objects.link(obj)
    palette = list(dict.fromkeys(slots))
    for mat in palette:
        mesh.materials.append(materials[mat])
    mesh.polygons.foreach_set('material_index', [palette.index(mat) for mat in slots])
    metres, inside, size = [], [], []
    tones = []
    points = [Vector(p) for p in verts]
    for face, (axis, ou, ov, tone, luck), rim in zip(faces, parts, rims):
        corner = [points[i] for i in face]
        normal = Vector((0, 0, 0))
        for i, p in enumerate(corner):
            normal += p.cross(corner[i-1])
        normal = normal.normalized() if normal.length > 1e-12 else Vector((0, 1, 0))
        # O pano traz o próprio mapa, que acompanha as dobras.
        for uv in (axis if isinstance(axis, list) else unwrap(corner, normal, axis, ou, ov)):
            metres.extend(uv)
        for i in range(len(face)):
            inside.extend(rim[0][i] if rim else (0, 0))
            size.extend(rim[1] if rim else (0, 0))
            tones.extend((tone, 1, luck, 1))
    for layer, data in (('Metros', metres), ('Dentro', inside), ('Tamanho', size)):
        mesh.uv_layers.new(name=layer, do_init=False).data.foreach_set('uv', data)
    mesh.color_attributes.new('Tom', 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', tones)
    mesh.polygons.foreach_set('use_smooth', [i in macias for i in range(len(faces))])
    macias.clear()
    assert not mesh.validate(), name
    # O contorno da câmera desenha o que está sob a água (mar em -0,85). Cortar abaixo do balanço das ondas e dos barcos.
    if min(v.co.z for v in mesh.vertices)+y < SUBMERSO:
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.bisect_plane(bm, geom=[*bm.verts,*bm.edges,*bm.faces], plane_co=(0,0,SUBMERSO-y),
                               plane_no=(0,0,1), clear_inner=True)
        bm.to_mesh(mesh)
        bm.free()
    mesh.update()
    for stack in (verts, faces, slots, parts, rims):
        stack.clear()


def occlusion(reach=1.3, rays=18):
    """Escurece cantos e encontros de peças. O valor fica no verde da cor de vértice."""
    solid = [o for o in scene.objects if o.name not in ('Porta', 'Tapete', 'Enseada')]
    points, polygons = [], []
    for obj in solid:
        first = len(points)
        points.extend(obj.matrix_world @ v.co for v in obj.data.vertices)
        polygons.extend([first+i for i in p.vertices] for p in obj.data.polygons)
    tree = BVHTree.FromPolygons(points, polygons)
    golden = pi*(3-sqrt(5))
    lobe = [(sqrt((i+.5)/rays)*cos(i*golden), sqrt((i+.5)/rays)*sin(i*golden), sqrt(1-(i+.5)/rays)) for i in range(rays)]
    known = {}

    def shade(p, n):
        key = (round(p.x, 2), round(p.y, 2), round(p.z, 2), round(n.x, 1), round(n.y, 1), round(n.z, 1))
        if key not in known:
            u = n.orthogonal().normalized()
            v = n.cross(u)
            start = p+n*.012
            lost = 0
            for a, b, c in lobe:
                hit = tree.ray_cast(start, u*a+v*b+n*c, reach)[3]
                if hit is not None:
                    lost += 1-hit/reach
            known[key] = max(.25, 1-1.15*lost/rays)
        return known[key]

    for obj in scene.objects:
        if obj.name == 'Enseada':
            continue
        world = obj.matrix_world
        mesh = obj.data
        at = [world @ v.co for v in mesh.vertices]
        data = mesh.color_attributes['Tom'].data
        colors_now = [0.]*(4*len(data))
        data.foreach_get('color', colors_now)
        for p in mesh.polygons:
            corner = [at[i] for i in p.vertices]
            centre = sum(corner, Vector())/len(corner)
            n = p.normal
            if p.use_smooth:
                for k, i in zip(p.loop_indices, p.vertices):
                    colors_now[4*k+1] = shade(at[i], mesh.vertices[i].normal)
                continue
            widest = max((a-centre).length for a in corner)
            if widest < .24:
                value = shade(centre, n)
                # Cabo enrolado é claro até nas frestas.
                if mesh.materials[p.material_index].name == 'Corda':
                    value = max(.8, value)
                for k in p.loop_indices:
                    colors_now[4*k+1] = value
                continue
            for k, a in zip(p.loop_indices, corner):
                step = centre-a
                colors_now[4*k+1] = shade(a+step*min(.3, .05/max(step.length, 1e-6)), n)
        data.foreach_set('color', colors_now)
    print('Oclusão', len(known), 'pontos')


def note(mat, axis, count, rim=None):
    """Registra a peça de `count` faces recém-criadas."""
    p = part(mat, axis)
    parts.extend([p]*count)
    rims.extend([rim]*count)


def poly(mat, points, double=False):
    n = len(verts)
    verts.extend(points)
    faces.append(tuple(range(n, len(verts))))
    slots.append(mat)
    if double:
        verts.extend(reversed(points))
        faces.append(tuple(range(n+len(points), len(verts))))
        slots.append(mat)
    a = max(((Vector(points[i])-Vector(points[i-1])) for i in range(len(points))), key=lambda e: e.length)
    note(mat, a.normalized(), 2 if double else 1)


def loft(mat, rings, axis=(0, 1, 0)):
    # Anéis ordenados no plano XZ. O mapeamento para Blender inverte a orientação.
    size = len(rings[0])
    first = len(verts)
    verts.extend(p for ring in rings for p in ring)
    end = len(verts)
    faces.extend([tuple(range(first+size-1, first-1, -1)), tuple(range(end-size, end))])
    slots.extend([mat, mat])
    for i in range(first, end-size, size):
        for j in range(size):
            a, b = i+j, i+(j+1) % size
            faces.append((a, b, b+size, a+size))
            slots.append(mat)
    note(mat, Vector(axis), 2+(len(rings)-1)*size)


def box(mat, x, y, z, w, h, d):
    """Caixa com as faces divididas a cada metro, para a sombra dos cantos ter onde assentar."""
    centre, size = (x, y, z), (abs(w), abs(h), abs(d))
    grain = max(range(3), key=lambda i: size[i])
    p = part(mat, Vector([float(i == grain) for i in range(3)]))
    cuts = [max(1, ceil(s/1.05)) if s > 1.5 else 1 for s in size]
    for a in range(3):
        u, v = (a+1) % 3, (a+2) % 3
        for sign in (-1, 1):
            first = len(verts)
            for j in range(cuts[v]+1):
                for i in range(cuts[u]+1):
                    q = [0, 0, 0]
                    q[a] = centre[a]+sign*size[a]/2
                    q[u] = centre[u]+size[u]*(i/cuts[u]-.5)
                    q[v] = centre[v]+size[v]*(j/cuts[v]-.5)
                    verts.append(tuple(q))
            row = cuts[u]+1
            for j in range(cuts[v]):
                for i in range(cuts[u]):
                    grid = [(i, j), (i, j+1), (i+1, j+1), (i+1, j)]
                    if sign < 0:
                        grid.reverse()
                    faces.append(tuple(first+b*row+a_ for a_, b in grid))
                    slots.append(mat)
                    parts.append(p)
                    # Altura sempre em T, para o shader achar o alto e o pé da face.
                    if u == 1:
                        rims.append(([(size[v]*b/cuts[v], size[u]*a_/cuts[u]) for a_, b in grid], (size[v], size[u])))
                    else:
                        rims.append(([(size[u]*a_/cuts[u], size[v]*b/cuts[v]) for a_, b in grid], (size[u], size[v])))


def drape(mat, grid, step, thick=0, lining=4):
    """Pano em grade [linha ao longo de X, coluna ao longo de Z]. `mat` recebe a linha. Com espessura, ganha avesso e barra."""
    rows, cols = grid.shape[:2]
    top = len(verts)
    verts.extend(map(tuple, grid.reshape(-1, 3).tolist()))

    def face(ring, i, cells):
        macias.add(len(faces))
        faces.append(tuple(ring))
        slots.append(mat(i))
        parts.append(([(a*step, b*step) for a, b in cells], 0, 0, 1, .5))
        rims.append(None)

    def at(base, i, j):
        return base+i*cols+j

    for i in range(rows-1):
        for j in range(cols-1):
            cells = [(i, j), (i+1, j), (i+1, j+1), (i, j+1)]
            face([at(top, *c) for c in cells], i, cells)
    if not thick:
        return
    under = len(verts)
    normal = np.cross(np.gradient(grid, axis=1), np.gradient(grid, axis=0))
    normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
    verts.extend(map(tuple, (grid-normal*thick).reshape(-1, 3).tolist()))
    for i in range(rows-1):
        for j in range(cols-1):
            # Só a faixa junto da barra aparece por baixo.
            if min(i, j, rows-2-i, cols-2-j) < lining:
                cells = [(i, j+1), (i+1, j+1), (i+1, j), (i, j)]
                face([at(under, *c) for c in cells], i, cells)
    edge = [(i, 0) for i in range(rows)]+[(rows-1, j) for j in range(1, cols)]
    edge += [(i, cols-1) for i in range(rows-2, -1, -1)]+[(0, j) for j in range(cols-2, 0, -1)]
    for a, b in zip(edge, edge[1:]+edge[:1]):
        face([at(top, *b), at(top, *a), at(under, *a), at(under, *b)], min(a[0], b[0], rows-2), [b, a, a, b])


def cushion(mat, x, z, half, layers, corner=.09, dent=None):
    """Almofada de cantos redondos. `layers` traz altura e recuo da borda, de baixo para cima."""
    ring = []
    for a, (sx, sz) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        ring += [(sx*(half[0]-corner), sz*(half[1]-corner), cos(q), sin(q)) for q in ((a+k/4)*pi/2 for k in range(5))]
    first = len(faces)
    rings = []
    for y, inset in layers:
        fit = [max(.05, 1-inset/h) for h in half]
        rings.append([(x+(cx+corner*c)*fit[0], y-(dent(x+(cx+corner*c)*fit[0], z+(cz+corner*d)*fit[1]) if dent else 0),
                       z+(cz+corner*d)*fit[1]) for cx, cz, c, d in ring])
    size, base = len(ring), len(verts)
    verts.extend(p for r_ in rings for p in r_)
    faces.append(tuple(range(base+size-1, base-1, -1)))
    faces.append(tuple(range(len(verts)-size, len(verts))))
    for i in range(base, len(verts)-size, size):
        for j in range(size):
            a, b = i+j, i+(j+1) % size
            faces.append((a, b, b+size, a+size))
    count = len(faces)-first
    macias.update(range(first, len(faces)))
    slots.extend([mat]*count)
    parts.extend([(Vector((0, 0, 1)), .3, .1, 1, .5)]*count)
    rims.extend([None]*count)


def lathe(mat, x, z, profile, n=8, depth=1):
    loft(mat, [[(x+r*cos(i*tau/n), y, z+depth*r*sin(i*tau/n)) for i in range(n)]
               for y, r in profile])


def rod(mat, a, b, radius, n=6):
    axis = (Vector(b)-Vector(a)).normalized()
    u = axis.orthogonal().normalized() * radius
    v = u.cross(axis)
    loft(mat, [[tuple(Vector(p)+cos(i*tau/n)*u+sin(i*tau/n)*v) for i in range(n)] for p in (a,b)], axis)


def lamp(x, y, z, scale=1):
    def body(mat, *outline):
        lathe(mat, x, z, [(y+h*scale, r*scale) for h, r in outline])
    body('Ferro', (-.29,.04), (-.21,.12), (-.18,.12))
    body('Chama', (-.18,.105), (.14,.156))
    body('Ferro', (.14,.19), (.18,.20), (.30,.064), (.36,.064), (.38,.032))
    body('Bronze', (.14,.194), (.157,.201))
    for a,b in [(1,0),(-1,0),(0,1),(0,-1)]:
        rod('Ferro', (x+a*.11*scale,y-.19*scale,z+b*.11*scale),
            (x+a*.16*scale,y+.15*scale,z+b*.16*scale), .012*scale)


def door():
    box('Pinho',0,1.205,0,.078,2.31,1.26)
    for sign in (-1,1):
        for z in (-.28,.28):
            for y,h in ((.582,.78),(1.72,.96)):
                for x,w,dh,mat in [(.043,.45,0,'Sulco'),(.052,.42,.032,'Verde'),(.06,.368,.092,'Pinho')]:
                    box(mat,sign*x,y,z,.013,h-dh,w)
        box('Bronze',sign*.055,1.02,.51,.035,.27,.092)
        rod('Ouro',(sign*.06,1.065,.51),(sign*.124,1.065,.51),.024)
        lathe('Ouro',sign*.128,.51,[(1.015,.022),(1.065,.054),(1.115,.022)])
        box('Ferro',sign*.076,.96,.51,.01,.045,.012)
        for _ in range(46):
            z = pick([-.592,.592,0])+rand(-.028,.028)
            box('Areia',sign*.04,rand(.09,2.32),z,.003,rand(.007,.084),rand(.002,.008))
    for y in (.26,1.23,2.14):
        lathe('Bronze',0,-.627,[(y,.023),(y+.14,.023)])
    finish('Porta',(0,0,-.64))


def bedroom():
    # Estrado, cama de ferro, travesseiro de linho e dobra da manta.
    box('Noz',-3.1,.329,0,2.13,.084,1.02)
    for z in (-.515,.515):
        for x, h in [(-4.16,1.17),(-2.036,.57)]:
            lathe('Ferro',x,z,[(0,.035),(.08,.042),(.12,.026),(h,.026),(h+.04,.049),(h+.09,.015)])
            lathe('Bronze',x,z,[(h-.05,.034),(h-.023,.034)])
        rod('Ferro',(-4.16,.35,z),(-2.036,.35,z),.032)
    for i in range(-4,5):
        rod('Ferro',(-4.16,.35,i*.105),(-4.16,1.095,i*.105),.016)
    for y in (.82,1.1):
        rod('Ferro',(-4.16,y,-.51),(-4.16,y,.51),.024)
    roll = [(1-cos(a*pi/8), sin(a*pi/8)) for a in range(5)]
    cushion('Linho',-3.1,0,(1.028,.496),[(.37+.06*c,.06*(1-b)) for c,b in roll]
            +[(.53-.06*c,.06*(1-b)) for c,b in reversed(roll)])
    # O travesseiro cede sob a cabeça.
    cushion('Linho',-3.83,0,(.285,.425),
            [(.532,.10),(.54,.045),(.565,.008),(.60,0),(.635,.018),(.664,.055),(.683,.115),(.694,.19)],.1,
            lambda x,z: .05*np.exp(-((x+3.86)**2+z*z)/.024))
    # A manta caiu sobre o corpo em manta.py. Aqui ela ganha espessura, listras e a dobra do lençol no peito.
    manta = np.load(src/'manta.npy').astype(float)
    listras = {13,15,16,17,19,31,33,34,35,37}
    drape(lambda i: 'Listra' if i in listras else 'Manta', manta, .034, .013)
    side = np.cross(np.gradient(manta, axis=1), np.gradient(manta, axis=0))
    side /= np.linalg.norm(side, axis=-1, keepdims=True)
    hem = manta[0]-manta[1]
    hem /= np.linalg.norm(hem, axis=-1, keepdims=True)
    fold = [manta[0]-side[0]*.02, manta[0]+hem*.012-side[0]*.012, manta[0]+hem*.02+side[0]*.004]
    wave = np.arange(manta.shape[1])
    for k in range(8):
        # A ponta do lençol não fica reta.
        row = k/7*(6.3+.55*np.sin(wave*.31)+.3*np.sin(wave*.83+1))
        low = np.minimum(row.astype(int), manta.shape[0]-2)
        t = (row-low)[:,None]
        lift = (.017+.005*np.sin(wave*.47+k*.9) if k<7 else np.full(len(wave),.004))[:,None]
        fold.append(manta[low,wave]*(1-t)+manta[low+1,wave]*t+(side[low,wave]*(1-t)+side[low+1,wave]*t)*lift)
    drape(lambda i: 'Linho', np.array(fold), .034)
    # A cama antiga gastava estes sorteios. Mantê-los conserva a posição e o tom de tudo que vem depois.
    for _ in range(400):
        rng.random()
    for _ in range(728):
        acaso.random()
    finish('Cama')
    # Mochila de lona, com bolsos, alças e fivelas.
    x,z = -1.52,.92
    lathe('Lona',x,z,[(.009,.162),(.073,.205),(.427,.191),(.536,.119)],10,.72)
    lathe('Alca',x,z,[(.34,.207),(.446,.20),(.544,.125)],10,.76)
    box('Couro',x,.181,z-.125,.303,.228,.119)
    box('Lona',x,.26,z-.145,.323,.087,.105)
    for sign in (-1,1):
        u = x+.107*sign
        for a,b in [((u,.16,z-.195),(u,.319,z-.202)),((u,.319,z-.202),(u,.53,z-.081)),
                    ((u,.53,z-.081),(u,.508,z+.177)),((u,.508,z+.177),(u,.07,z+.09))]:
            rod('Couro',a,b,.025,4)
        box('Ouro',u,.35,z-.189,.064,.052,.017)
        box('Bronze',u,.35,z-.202,.043,.032,.012)
    for dx in (-.075,.075):
        rod('Couro',(x+dx,.5,z),(x+dx,.604,z),.016)
    rod('Couro',(x-.075,.604,z),(x+.075,.604,z),.016)
    for x in (-1.142,-.963):
        lathe('Ferro',x,.928,[(.006,.087),(.046,.09)],10,1.82)
        lathe('Bronze',x,.928,[(.045,.088),(.084,.087),(.114,.072)],10,1.81)
        lathe('Cedro',x,.991,[(.07,.085),(.158,.073),(.26,.082)],10,1.19)
        lathe('Noz',x,.991,[(.255,.086),(.278,.086),(.28,.067)],10,1.18)
        for i in range(3):
            for sign in (-1,1):
                rod('Corda',(x-.043,.143+.031*i,.899),(x+.043,.143+.031*i+sign*.029,.899),.005,4)
    # Do lado da câmera, junto aos pés da cama. A manta ocultaria as botas no lado da janela.
    for i,(x,y,z) in enumerate(verts):
        u, v = x+1.52, z-.92
        verts[i] = (-1.67+.45*u+.89*v, y, -1.06-.89*u+.45*v)
    finish('Bagagem')
    for x in (-1.96,-1.28):
        for z in (1.42,1.78):
            box('Noz',x,.407,z,.065,.813,.062)
    box('Cedro',-1.62,.818,1.60,.814,.067,.512)
    box('Noz',-1.62,.722,1.60,.73,.13,.425)
    box('Couro',-1.828,.881,1.56,.228,.059,.283)
    lathe('Marfim',-1.83,1.57,[(.911,.052),(1.034,.061)])
    lathe('Cobalto',-1.83,1.57,[(1.032,.064),(1.04,.064)])
    lamp(-1.53,1.02,1.59,.59)
    finish('Mesa')


def tiles(x, start, stop, sign):
    count = round((stop-start)/.35)
    step = (stop-start)/count
    center = (start+stop)/2
    box('Sombra',x,.531,center,.013,1.062,stop-start)
    for i in range(count):
        z = start+(i+.5)*step
        for y in (.18,.526,.872):
            box(pick(['Esmalte','Marfim','Marfim']),x+sign*.012,y,z,.022,.34,step-.005)
            for j in range(4):
                a = j*pi/2
                def motif(u,v):
                    return (x+sign*.026,y+.32*(cos(a)*u-sin(a)*v),z+step*(sin(a)*u+cos(a)*v))
                poly('Cobalto',[motif(u,v) for u,v in [(.026,0),(.2,-.098),(.39,0),(.2,.098)]],True)
                poly('Azul',[motif(u,v) for u,v in [(.13,.13),(.3,.19),(.495,.495),(.19,.3)]],True)
    for y in (.053,1.016,1.071):
        box('Cobalto',x+sign*.017,y,center,.027,.03,stop-start)


def arch(start, stop, front=False):
    center, width = (start+stop)/2, (stop-start)/2
    def pt(x,y,z):
        return (2-z,y,6.82+x) if front else (3.94+x,y,center+z)
    for i in range(14):
        angles = [pi*(i+j)/14 for j in (0,1)]
        for outer,inner,depth,mat in [(None,width,.14,'Cal'),(width,width-.207,.168,'Cantaria' if i%3 else 'Areia')]:
            def points(a):
                return ((width*cos(a),4.1) if outer is None else (width*cos(a),1.967+outer*sin(a)),
                        (width*cos(a)*inner/width,1.967+inner*sin(a)))
            (z1,h1),(z2,h2) = points(angles[0])
            (z3,h3),(z4,h4) = points(angles[1])
            loft(mat,[[pt(x,h,z) for h,z in [(h3,z3),(h4,z4),(h2,z2),(h1,z1)]]
                      for x in (-depth,depth)])


def column(x,z):
    for y,w,h,m in [(.25,.521,.5,'Cantaria'),(.547,.566,.094,'Areia'),(1.257,.344,1.343,'Areia'),
                    (1.84,.421,.077,'Cantaria'),(1.936,.533,.134,'Areia')]:
        box(m,x,y,z,w,h,w)


def plant(x,z):
    lathe('Vaso',x,z,[(0,.193),(.386,.314),(.577,.232),(.602,.267),(.667,.267)],10)
    lathe('Couro',x,z,[(.536,.26),(.57,.248)],10)
    for i in range(22):
        a, r, h = i*2.4, rand(.23,.48), rand(.88,1.5)
        def leaf(u,v,y):
            return x+cos(a)*u-sin(a)*v, y, z+sin(a)*u+cos(a)*v
        for w in (-.064,.064):
            poly(pick(['Lima','Folha','Musgo']),[leaf(0,0,.656),leaf(.17,w,h*.785),
                  leaf(r,0,h-.082),leaf(.19,0,h*.855)],True)


def bedroom_walls():
    box('Cal',-4.48,2,0,.2,4,4.2)
    box('Cal',-2.25,2,-2.05,4.51,4,.14)
    # Janela com veneziana e vista da baía.
    for x,w in [(-4.16,.56),(-.88,1.76)]:
        box('Cal',x,2,2.05,w,4,.14)
    for y,h in [(.46,.92),(3.25,1.5)]:
        box('Cal',-2.82,y,2.05,2.12,h,.14)
    for x in (-3.9,-2.84,-1.76):
        box('Pinho',x,1.694,1.973,.097,1.657,.162)
    for y in (.902,2.503):
        box('Pinho',-2.82,y,1.987,2.37,.123,.249)
    for i in range(9):
        box('Verde',-3.37,1.04+i*.164,1.96,1.03,.098,.093)
    box('Cal',-.042,2,-2.32,.163,4,3.36)
    box('Cal',-.042,2,7.82,.163,4,14.36)
    box('Cal',-.042,3.18,0,.163,1.64,1.281)
    for x in (-.121,.113):
        box('Pinho',x,2.425,0,.167,.137,1.61)
        for z in (-.705,.705):
            box('Pinho',x,1.19,z,.151,2.38,.126)
    for start,end in [(-3.48,-.773),(.773,3.48),(4.92,7),(7,9.08)]:
        tiles(.047,start,end,1)
    tiles(-.126,.763,1.985,-1)
    tiles(-.126,-1.985,-.763,-1)
    box('Junta',-2.25,-.122,0,4.5,.214,4.2)
    for i in range(-9,0):
        for j in range(-4,4):
            box(('Vaso','Telha','Couro')[(i+2*j)%3], i*.5+.25,-.037,j*.5+.25,.493,.074,.493)
    box('Noz',-2.25,4.086,0,4.5,.25,4.2)
    finish('Quarto_e_varanda')


def sconce(x, y, z):
    side = 1 if x < 2 else -1
    box('Bronze',x+.14*side,y+.22,z,.194,.384,.121)
    box('Ferro',x+.292*side,y+.417,z,.366,.049,.051)
    lamp(x+.42*side,y,z)


def building():
    box('Cal',-2.18,2,3.125,4.4,4,7.75)
    box('Noz',-.12,4.086,3.23,8.93,.25,7.96)
    for i in range(8):
        box('Cedro',-.12,3.872,i,8.93,.211,.136)
    for z in (1,5.2):
        sconce(0,2.10,z)
    for z in (0,3.41,6.82):
        column(3.94,z)
        if z<6.81:
            arch(z,z+3.41)
    column(.06,6.82)
    arch(.06,3.94,True)
    for x,z in [(-.46,-8.39),(-.49,-1.53),(.206,2.84),(.206,6.23)]:
        plant(x,z)
    finish('Arcos')


def guest_door(x,z,index):
    sign = 1 if x == 0 else -1
    box('Pinho',x+.091*sign,1.231,z,.105,2.462,1.43)
    for offset in (-.69,.69):
        box('Verde',x+.154*sign,1.243,z+offset,.115,2.486,.11)
    box('Verde',x+.147*sign,2.473,z,.143,.125,1.636)
    for offset in (-.285,.285):
        for y in (.664,1.72):
            box('Sulco',x+.151*sign,y,z+offset,.036,.937,.488)
            box('Verde',x+.171*sign,y,z+offset,.035,.847,.405)
    box('Bronze',x+.184*sign,1.124,z+.49,.055,.22,.102)
    rod('Ouro',(x+.196*sign,1.14,z+.49),(x+.263*sign,1.14,z+.49),.053)
    box('Bronze',x+.211*sign,1.826,z,.048,.224,.456)
    box('Ouro',x+.236*sign,1.826,z,.021,.184,.411)
    for i in range(index):
        box('Noz',x+.251*sign,1.826,z+.053*(i-(index-1)/2),.015,.104,.018)


def corridor():
    # A parede do quarto contém o vão real. As demais portas são fechadas.
    box('Cal',4.085,2,-26.5,.17,4,19)
    box('Cal',2,2,-36.091,4.26,4,.182)
    box('Noz',2,4.087,-26.5,4.31,.233,19.31)
    box('Noz',2,-.171,-26.5,4.31,.256,19)
    for i in range(16):
        box('Cedro' if i%3 else 'Couro',.125+i*.25,-.034,-26.5,.244,.068,19)
    for z in range(-36,-16,2):
        box('Cedro',2,3.866,z,4.163,.212,.135)
    for x in (0,4):
        for y,mat,h in [(3.63,'Cedro',.193),(3.48,'Corda',.058)]:
            box(mat,x,y,-26.5,.286,h,19)
        doors = (-27.8,-22.2,-18.4) if x==0 else (-32.86,-29.12,-24.6,-20.8)
        for i,z in enumerate(doors):
            guest_door(x,z,i+1)
        start = -22.92 if x==0 else -36
        for z in doors:
            if z-.747 > start+.24:
                tiles(x+(.047 if x==0 else -.009),start,z-.747,1 if x==0 else -1)
            if z+.747>start:
                start = z+.747
        tiles(x+(.047 if x==0 else -.009),start,-17,1 if x==0 else -1)
        for z in ((-31,-23) if x==0 else (-34,-27,-19)):
            sconce(x,2.1,z)
    finish('Corredor')
    scene.objects['Corredor'].location.z = 4


def carpet(y,z,d):
    box('Tapete',2,y+.004,z,2.32,.008,d)
    for side in (-1,1):
        for offset,w in [(.974,.015),(1.028,.046),(1.096,.014)]:
            box('Ouro',2+side*offset,y+.009,z,w,.003,d)


def stairs():
    box('Cal',-.085,4,-13.16,.17,8,7.68)
    box('Noz',2,8.01,-10.05,4.31,.264,13.9)
    for i in range(24):
        y = 4-(i+1)/6
        z = -17+(i+.5)*.32
        box('Noz',2,y-.134,z,4,.227,.32)
        box('Cedro',2,y-.032,z,4,.064,.318)
        box('Ouro',2,y-.034,z+.16,3.8,.021,.022)
        for x in (.25,3.75):
            lathe('Cedro',x,z,[(y,.06),(y+.105,.06),(y+.19,.034),(y+.283,.056),
                               (y+.337,.033),(y+.68,.026),(y+.77,.048),(y+.947,.045)])
            lathe('Ouro',x,z,[(y+.255,.055),(y+.283,.057)])
    for x in (.25,3.75):
        for a,z in [(4,-17),(0,-9.32)]:
            box('Noz',x,a+.54,z,.212,1.08,.212)
            for h in (.115,.842,1.031):
                box('Couro',x,a+h,z,.246,.084,.246)
            lathe('Ouro',x,z,[(a+1.083,.064),(a+1.171,.124),(a+1.249,.048)])
        rod('Noz',(x,4.91,-17),(x,.91,-9.32),.083,8)
        rod('Ouro',(x,4.99,-17),(x,.99,-9.32),.022)
    sconce(0,5.05,-15)
    sconce(4,3.05,-11)
    finish('Escada')
    carpet(4,-26.5,19)
    for i in range(18):
        z = -35.65+i*1.03
        for x in (1.147,2.853):
            poly('Ouro',[(x,4.011,z-.127),(x+.072,4.011,z),(x,4.011,z+.127),(x-.072,4.011,z)])
    for i in range(24):
        y = 4-(i+1)/6
        z = -17+(i+.5)*.32
        carpet(y,z,.32)
        box('Tapete',2,y+.0833,z-.156,2.32,.168,.016)
        for x in (.972,3.028):
            box('Ouro',x,y+.0833,z-.144,.046,.168,.008)
    finish('Tapete')


def front_desk():
    # Balcão em L virado para a escada.
    box('Cedro',-2.323,.514,-5.72,4.13,1.028,.622)
    box('Noz',-2.323,1.07,-5.72,4.324,.097,.84)
    box('Cedro',-.57,.514,-4.68,.624,1.028,1.472)
    box('Noz',-.57,1.07,-4.57,.838,.097,1.451)
    for h in (.124,.942,1.033):
        box('Couro',-2.32,h,-6.065,4.189,.057,.081)
        box('Couro',-.237,h,-4.984,.071,.057,2.182)
    for i in range(6):
        x = -4.04+.69*i
        box('Noz',x,.513,-6.055,.546,.684,.062)
        box('Cedro',x,.513,-6.087,.469,.586,.032)
    # Livro aberto e sineta.
    for side in (-1,1):
        box('Bronze',-1.91+side*.143,1.146,-5.79,.286,.053,.41)
        box('Marfim',-1.91+side*.143,1.182,-5.79,.268,.033,.388)
        for i in range(5):
            box('Sombra',-1.91+side*.143,1.201,-5.92+.056*i,.187,.005,.011)
    lathe('Noz',-1.21,-5.92,[(1.12,.147),(1.17,.137)])
    lathe('Ouro',-1.21,-5.92,[(1.17,.128),(1.228,.119),(1.283,.058),
                              (1.289,.017),(1.331,.017),(1.344,.039)],12)
    lamp(-.54,1.37,-5.82,.87)
    # Chaveiro do hotel, chaves penduradas e relógio na divisória.
    box('Pinho',-2.384,1.832,-2.592,3.756,3.664,.177)
    box('Noz',-2.359,1.974,-2.715,2.816,1.485,.148)
    for i in range(6):
        for j in range(3):
            x, y = -3.445+i*.428, 1.541+j*.439
            box('Cedro',x,y,-2.826,.388,.403,.093)
            box('Ouro',x,y+.102,-2.879,.169,.066,.026)
            if (i+2*j)%4:
                rod('Bronze',(x,y+.015,-2.87),(x,y+.015,-2.978),.034)
                box('Ouro',x,y-.062,-2.935,.026,.163,.03)
                box('Ouro',x+.024,y-.121,-2.935,.06,.029,.03)
    for mat,z,r in [('Noz',-2.75,.438),('Ouro',-2.907,.397),('Marfim',-3.02,.366)]:
        rod(mat,(-2.38,3.2,z+.125),(-2.38,3.2,z),r,24)
    for i in range(12):
        a = i*pi/6
        rod('Noz',(-2.38+.277*sin(a),3.2+.277*cos(a),-3.026),
            (-2.38+.323*sin(a),3.2+.323*cos(a),-3.026),.018)
    for x,y in [(-2.61,3.301),(-2.49,2.962)]:
        rod('Noz',(-2.38,3.2,-3.044),(x,y,-3.044),.023)
    finish('Balcao')


def reception():
    box('Cal',4.085,4,-8.875,.17,8,16.25)
    box('Cal',-4.434,4,-5.035,.176,8,8.57)
    box('Cal',-2.191,4,-9.425,4.399,8,.21)
    box('Cal',-2.191,4,-.749,4.399,8,.172)
    box('Noz',-2.133,8,-6.251,4.371,.24,6.291)
    box('Cal',-.19,5.933,-3.1,8.33,4.134,.19)
    box('Noz',-.19,3.924,-1.889,8.33,.145,2.486)
    box('Junta',-.19,-.108,-8.16,8.33,.144,2.32)
    for i in range(-9,8):
        for j in range(5):
            box('Laje'+str((i+j)%4+1),i*.5+.25,-.044,-9.088+j*.464,.494,.088,.457)
    for x in (.069,3.931):
        box('Pinho',x,1.716,-.75,.316,3.432,.347)
        for h in (.261,3.123):
            box('Couro',x,h,-.75,.401,.207,.396)
        box('Ouro',x,3.277,-.75,.392,.061,.39)
    box('Pinho',2,3.665,-.75,4.2,.556,.346)
    box('Ouro',2,3.444,-.75,4.147,.058,.369)
    tiles(3.991,-9.32,-.75,-1)
    for start,end in [(-.75,3.48),(4.92,6.8)]:
        tiles(.027,start,end,1)
    guest_door(0,4.2,3)
    sconce(4,2.1,-3.15)
    # Janelões voltados ao mar.
    for z in (-13,-8.51,-5.35,-1.93):
        y = 4.92 if z == -13 else 2.298
        box('Pinho',3.91,y,z,.182,2.225,1.603)
        box('Vidraca',3.811,y,z,.036,2.03,1.384)
        box('Verde',3.779,y,z,.048,2.072,.089)
        for h in (-.303,.481):
            box('Verde',3.779,y+h,z,.048,.087,1.492)
        box('Cedro',3.836,y-1.125,z,.359,.136,1.764)
    # Lustre de latão no pé-direito duplo.
    finish('Recepcao')
    rod('Bronze',(1.9,7.976,-7.3),(1.9,4.31,-7.3),.039)
    for i in range(6):
        a = tau*i/6
        x,z = 1.9+.748*cos(a),-7.3+.748*sin(a)
        rod('Bronze',(1.9,4.32,-7.3),(x,4.126,z),.054)
        rod('Ouro',(1.9,5.351,-7.3),(x,4.126,z),.021)
        lamp(x,4.391,z,.904)
    finish('Balanca_Lustre',(1.9,7.976,-7.3))
    for x,y,z,w,h,d,m in [(-2.34,0,-6.605,1.15,.445,.569,'Couro'),
                          (-2.299,.445,-6.605,.937,.371,.493,'Pinho'),
                          (-1.225,0,-6.584,.685,.714,.451,'Cedro')]:
        box(m,x,y+h/2,z,w,h,d)
        for sign in (-1,1):
            box('Noz',x+sign*w*.311,y+h/2,z,.062,h+.006,d+.018)
            box('Ouro',x+sign*w*.311,y+h*.585,z-d*.5,.102,.097,.049)
        rod('Bronze',(x-.122,y+h*.788,z-d*.5-.03),(x+.122,y+h*.788,z-d*.5-.03),.032)
    finish('Malas')
    front_desk()


def quay():
    for i in range(72):
        z = 11.125+i*.25
        box('Tabua'+str(rng.randint(1,4)),2,-.076,z,rand(4,4.074),.152,.24)
        for x in (.264,3.736):
            lathe('Ferro',x,z,[(0,.024),(.005,.021)],6)
        for _ in range(4):
            box(pick(['Tabua1','Tabua4','Noz']),rand(.526,3.47),.001,z+rand(-.094,.094),
                rand(.099,.88),.002,rand(.004,.014))
    for x in (.09,3.91):
        box('Noz',x,-.251,20,.255,.254,18)
        for z in range(12,30,2):
            h = -.134 if x>2 and z>22 else rand(.61,.881)
            estacas.append((x,round(h,3),z))
            lathe('Cedro',x,z,[(-2.31,.157),(h,.136)],9)
            if h > 0:
                lathe('Tabua4',x,z,[(h,.124),(h+.006,.123)],9)
                lathe('Corda',x,z,[(.476,.149),(.555,.149)],9)
                if z>12:
                    rod('Corda',(x,.53,z),(x,.403,z-1),.026)
                    rod('Corda',(x,.403,z-1),(x,.53,z-2),.026)
    for x,z in [(.48,12),(.48,19),(.48,26),(3.52,15.5)]:
        u = -.061 if x<2 else 4.061
        box('Cedro',u,.481,z,.172,4.872,.174)
        box('Couro',(u+x)*.5,2.747,z,.821,.099,.12)
        for y in (.569,2.66,2.828):
            box('Bronze',u,y,z,.201,.072,.197)
        rod('Cedro',(u,2.283,z),(x,2.769,z),.065,4)
    finish('Pier')
    # Os lampiões balançam no gancho (HotelEscape.Life). Cada um gira em torno da própria argola.
    for i,(x,z) in enumerate([(.48,12),(.48,19),(.48,26),(3.52,15.5)]):
        lamp(x,2.32,z,1.15)
        finish('Balanca_Pier'+str(i),(x,2.757,z))


def bay():
    # A rua e o quebra-mar prolongam a costa para o interior.
    box('Costa',-24,-2.053,-8,35,4.023,34)
    box('Cantaria',-21,.327,8,31,.721,.781)
    for x in (-9,-15,-21,-27,-33,-39):
        h = rand(4,8)
        box(pick(['Areia','Cal','Sombra']),x,h/2,1.5,5.91,h,9)
        box('Telha',x,h,1.5,6.082,.313,9.63)
        for i in range(3):
            for y in (1.39,3.73,6.23):
                if y<h-.74:
                    u = x+(i-1)*1.693
                    box('Pinho',u,y,6.064,.974,1.577,.152)
                    box(pick(['Sulco','Vidro']),u,y,6.147,.806,1.36,.047)
                    box('Pinho',u,y,6.177,.037,1.415,.039)
    for i in range(35):
        x,z = rand(-40,-8),rand(9.63,11.89)
        r = rand(.39,2.255)
        lathe('Costa',x,z,[(-2,r*.711),(-.643,r),(rand(-.489,1),r*.373)],6)
    for x,z in [(-19,21),(-26,26),(-16,15),(24,35),(31,32)]:
        lathe('Noz',x,z,[(-1.05,2.4),(-.41,3.015),(-.173,3.113)],8,.34)
        box('Cedro',x,2.641,z,.084,5.741,.081)
        box('Noz',x,3.1,z,3.74,.081,.081)
        for sign in (-1,1):
            rod('Ferro',(x,5.424,z),(x+2.707*sign,-.294,z),.018,4)
        box('Vidro',x,.019,z,.182,.311,.153)
    finish('Porto')
    for i in range(45):
        a=i*tau/45
        x,z=cos(a)*93,sin(a)*93
        h=rand(5,17)
        lathe('Monte',x,z,[(-4,27),(h*.61,13),(h,5.1)],7)
    for sign in (-1,1):
        for i in range(15):
            x,z = rand(26,58)*sign,rand(14,66)
            h = rand(2.32,8)
            lathe('Costa',x,z,[(-3,12),(h*.64,8),(h,4)],7)
            morros.append((x,h,z))
            for j in range(4):
                u = x+j*1.603-2
                v = z+rand(-1.4,1.4)
                y = h+rand(.128,1.84)
                box('Nuvem',u,y-1.26,v,1.76,2.52,2.1)
                box('Monte',u,y,v,1.877,.29,2.233)
                if rand(0,1)<.6:
                    box('Vidro',u,y-.488,v-1.063,.265,.337,.131)
                    box('Vidro',u-.898*sign,y-.488,v,.116,.321,.24)
    lathe('Monte',-16,61,[(-4,14),(5,10),(7,6.48)])
    lathe('Nuvem',-16,61,[(7,1.275),(11.4,.886)])
    lathe('Vidro',-16,61,[(11.4,.77),(12.5,.77)])
    lathe('Monte',-16,61,[(12.49,1.1),(13.52,.071)])
    finish('Enseada')


# As duas partes usam os mesmos construtores, materiais e sistema de coordenadas.
for script in ('fachada.py','porto.py','vida.py'):
    path=src/script
    exec(compile(path.read_text(),str(path),'exec'),globals())

door()
bedroom()
bedroom_walls()
for obj in scene.objects:
    obj.location += Vector((0,32,4))
building()
quay()
bay()
corridor()
stairs()
reception()
fachada()
stilts()
stalls()
haven()
vida()
if '--sem-sombra' not in sys.argv:
    occlusion()
dest.mkdir(parents=True,exist_ok=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Hotel.blend'),compress=True)
bpy.ops.export_scene.fbx(filepath=str(dest/'Hotel.fbx'), object_types={'MESH'}, bake_anim=False,
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', colors_type='LINEAR')
print('Estacas', estacas)
print('Hotel', len(scene.objects), 'malhas,', sum(len(o.data.loop_triangles) for o in scene.objects), 'triângulos')
