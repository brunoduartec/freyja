"""Flores e capim da ilha: tufos low poly com cor por vértice, um material só e uma versão leve ("_Longe") de cada.

blender -b --factory-startup --python Source/Blender/Flores/flores.py [-- --prova saida.png]
Metros, origem no chão. O alfa da cor guarda quanto o vento move o vértice (0 no pé, 1 na ponta).
"""
import bpy, math, random, sys
from math import cos, sin, tau, pi
from pathlib import Path
from mathutils import Vector as V

REPO = Path(__file__).resolve().parents[3]
DEST = REPO/"Freyja/Assets/_Project/Art/Environment/Vegetation/Flores"
DEST.mkdir(parents=True, exist_ok=True)
rgb = lambda h: tuple(int(h[i:i+2], 16)/255 for i in (0, 2, 4))
mix = lambda a, b, t: tuple(x+(y-x)*t for x, y in zip(a, b))
UP = V((0, 0, 1))

FOLHA, FOLHA2, TALO = (rgb("2F5327"), rgb("6E9440")), (rgb("36602F"), rgb("86A84C")), (rgb("3C5C2A"), rgb("7C9A48"))


class Tufo:
    def __init__(s, seed, longe, flex=.42):
        s.v, s.f, s.c, s.r, s.longe, s.flex = [], [], [], random.Random(seed), longe, flex

    def face(s, pts, cols):
        i = len(s.v); s.v += pts; s.f.append(tuple(range(i, i+len(pts))))
        s.c += [(*c, min(1, max(0, p.z/s.flex))) for p, c in zip(pts, cols)]

    def folha(s, base, ang, comp, larg, sobe, cai, cor, n=3):
        """Lâmina com nervura: duas metades em V, arqueada para fora."""
        d, l = V((cos(ang), sin(ang), 0)), V((-sin(ang), cos(ang), 0)); n = 2 if s.longe else n; prev = None
        for k in range(n+1):
            t = k/n; m = base+d*comp*t+UP*(sobe*sin(t*pi*.62)-cai*t*t); w = larg*(sin(pi*min(1, t*.86+.14))**.8 if k < n else 0)
            q = (m+l*w/2+UP*w*.22, m, m-l*w/2+UP*w*.22); c = mix(*cor, .15+.85*t)
            if prev:
                (a, b, e), pc = prev; cl = mix(c, (1, 1, .8), .08); pl = mix(pc, (1, 1, .8), .08)
                if k < n: s.face([a, b, q[1], q[0]], [pl, pc, c, cl]); s.face([b, e, q[2], q[1]], [pc, pc, c, c])
                else: s.face([a, b, m], [pl, pc, cl]); s.face([b, e, m], [pc, pc, c])
            prev = q, c

    def talo(s, a, b, curva, r=.0055, cor=TALO):
        """Prisma de três lados com curva suave; devolve a direção na ponta."""
        n = 1 if s.longe else 3; lado = V((b.x-a.x, b.y-a.y, 0)); prev = None
        P = lambda t: a.lerp(b, t)-lado*curva*sin(pi*t)
        for k in range(n+1):
            t = k/n; m = P(t); rr = r*(1.25-.5*t)
            q = [m+V((cos(j*tau/3), sin(j*tau/3), 0))*rr for j in range(3)]; c = mix(*cor, t)
            if prev:
                for j in range(3): s.face([prev[0][j], prev[0][(j+1)%3], q[(j+1)%3], q[j]], [prev[1], prev[1], c, c])
            prev = q, c
        return (P(1)-P(.8)).normalized()

    @staticmethod
    def base(n):
        n = n.normalized(); x = n.orthogonal().normalized(); return x, n.cross(x), n

    def corola(s, o, n, petalas, r0, r1, larg, ergue, cai, cor, giro=0, irreg=.1, passos=(.55,)):
        """Pétalas em volta de n. ergue = altura no meio, cai = queda na ponta. cor = (pé, meio, ponta)."""
        x, y, z = s.base(n)
        for i in range(petalas):
            a = giro+i*tau/petalas+s.r.uniform(-irreg, irreg)*.5; k = 1+s.r.uniform(-irreg, irreg)
            d, l = x*cos(a)+y*sin(a), y*cos(a)-x*sin(a); R = r0+(r1-r0)*k; h = s.r.uniform(-.12, .12)*(r1-r0)
            p0 = o+d*r0; pm = o+d*(r0+(R-r0)*passos[0])+z*ergue; pt = o+d*R+z*(ergue-cai+h); w = larg*k/2
            c0, c1, c2 = cor; clar = s.r.uniform(-.05, .05); c1, c2 = (tuple(min(1, max(0, q+clar)) for q in c) for c in (c1, c2))
            if s.longe: s.face([p0, pm-l*w, pt, pm+l*w], [c0, c1, c2, c1]); continue
            e1, e2 = pt-d*(R-r0)*.13-l*w*.62, pt-d*(R-r0)*.13+l*w*.62; sulco = pm-z*larg*.13
            s.face([p0, pm-l*w, sulco], [c0, c1, c1]); s.face([p0, sulco, pm+l*w], [c0, c1, c1])
            s.face([sulco, pm-l*w, e1, pt], [c1, c1, c2, c2]); s.face([sulco, pt, e2, pm+l*w], [c1, c2, c2, c1])

    def miolo(s, o, n, r, h, borda, topo, lados=6):
        x, y, z = s.base(n); lados = 4 if s.longe else lados
        a = [o+(x*cos(i*tau/lados)+y*sin(i*tau/lados))*r for i in range(lados)]; t = o+z*h
        for i in range(lados):
            j = (i+1) % lados
            if s.longe: s.face([a[i], a[j], t], [borda, borda, topo]); continue
            m0, m1 = (a[i]-o)*.62+o+z*h*.8, (a[j]-o)*.62+o+z*h*.8; mm = mix(borda, topo, .6)
            s.face([a[i], a[j], m1, m0], [borda, borda, mm, mm]); s.face([m0, m1, t], [mm, mm, topo])

    def bola(s, o, r, n_lat, n_lon, cor, achata=.85, ruga=.12):
        """Esfera facetada com vértices alternados para dentro, como um pompom."""
        an = []
        for i in range(n_lat+1):
            th = pi*i/n_lat; g = i*.5
            an.append([o+V((sin(th)*cos((j+g)*tau/n_lon), sin(th)*sin((j+g)*tau/n_lon), cos(th)*achata))*r*(1-(ruga if (i+j) % 2 else 0)+s.r.uniform(-.04, .04)) for j in range(n_lon)])
        for i in range(n_lat):
            for j in range(n_lon):
                k = (j+1) % n_lon; p = [an[i][j], an[i+1][j], an[i+1][k], an[i][k]]
                if i == 0: p = [an[0][0], an[1][j], an[1][k]]
                elif i == n_lat-1: p = [an[i][j], an[i+1][0], an[i][k]]
                s.face(p, [mix(*cor, min(1, max(0, .5+.55*(q.z-o.z)/r))) for q in p])

    def malha(s, nome):
        me = bpy.data.meshes.new(nome); me.from_pydata(s.v, [], s.f); me.update()
        at = me.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER'); me.color_attributes.active_color = at
        for d, c in zip(at.data, s.c): d.color_srgb = c
        me.materials.append(mat); ob = bpy.data.objects.new(nome, me); bpy.context.collection.objects.link(ob)
        me.calc_loop_triangles(); return ob, len(me.loop_triangles)


def pontas(t, n, raio, alto, baixo, abre=1.0):
    """Pés juntos e pontas espalhadas em leque, sem alinhar."""
    for i in range(n):
        a = i*2.39996+t.r.uniform(-.35, .35); q = math.sqrt((i+.5)/n); d = V((cos(a), sin(a), 0))
        h = alto+(baixo-alto)*q+t.r.uniform(-.03, .03)
        yield d*raio*.28*q, d*raio*q*abre+UP*h, d, q


def margarida(t):
    n = 5 if t.longe else 7
    for a, b, d, q in pontas(t, n, .19, .40, .24):
        t.talo(a, b, .22); nrm = (UP*1.0+d*(.25+.45*q)+V((t.r.uniform(-.2, .2), t.r.uniform(-.2, .2), 0)))
        k = t.r.uniform(.88, 1.12); z = nrm.normalized()
        t.corola(b, nrm, 6 if t.longe else 8, .014*k, .080*k, (.062 if t.longe else .045)*k, .009, .012, (rgb("E3DCC0"), rgb("FBF7EA"), rgb("FFFFFF")), t.r.random()*6)
        t.miolo(b+z*.004, nrm, .026*k, .018*k, rgb("D98A1C"), rgb("FFD04A"))
    for i in range(4 if t.longe else 9): t.folha(V((0, 0, 0)), i*tau/9*(2.25 if t.longe else 1)+t.r.uniform(-.2, .2), t.r.uniform(.13, .19), .042, .11, .05, FOLHA)


def papoula(t):
    n = 4 if t.longe else 5
    for i, (a, b, d, q) in enumerate(pontas(t, n, .18, .46, .29)):
        t.talo(a, b, .3, .005); nrm = UP*1.0+d*(.15+.5*q); z = nrm.normalized(); k = t.r.uniform(.9, 1.15)
        if i == n-1 and not t.longe:      # um botão ainda fechado, pendido
            t.bola(b-UP*.012, .02, 3, 5, (rgb("4E6B32"), rgb("A9553A")), 1.35, .05); continue
        cor = rgb("7E1F1C"), rgb("DE4630"), rgb("FF7A52")
        t.corola(b, nrm, 3 if t.longe else 4, .006, .088*k, (.145 if t.longe else .118)*k, .034*k, -.026*k, cor, t.r.random()*6, .08, (.6,))
        if not t.longe: t.corola(b+z*.004, nrm, 3, .005, .066*k, .092*k, .036*k, -.026*k, cor, t.r.random()*6, .1, (.6,))
        t.miolo(b+z*.008, nrm, .018*k, .022*k, rgb("2A2320"), rgb("9DAE5E"))
    for i in range(4 if t.longe else 10): t.folha(V((0, 0, 0)), i*2.4+t.r.uniform(-.2, .2), t.r.uniform(.14, .22), .036, .15, .05, FOLHA2)


def tremoco(t, pe, meio, ponta):
    n = 4 if t.longe else 6
    for a, b, d, q in pontas(t, n, .17, .30, .19):
        ax = t.talo(a, b, .15, .0065); ax = (ax*.35+UP+d*.12*q).normalized(); x, y, z = t.base(ax)
        H = t.r.uniform(.17, .22)*(1-.25*q); voltas = 4 if t.longe else 7; m = 4 if t.longe else 6
        for k in range(voltas):
            u = k/(voltas-1); o = b+z*H*u; R = .046*(1-u*.76)*(1.0 if k else .85); c = mix(mix(pe, meio, min(1, u*1.8)), ponta, max(0, u*1.7-.7))
            for j in range(m):
                g = (j+k*.5)*tau/m; dd = x*cos(g)+y*sin(g); l = y*cos(g)-x*sin(g); w = R*(.95 if t.longe else .62); hh = H/voltas*(1.7 if t.longe else 1.25)
                p, q1 = o+dd*R*.25-z*hh*.1, o+dd*R*1.05+z*hh*.55; clar = mix(c, (1, 1, 1), .34)
                t.face([p, o+dd*R*.8-l*w/2+z*hh*.12, q1, o+dd*R*.8+l*w/2+z*hh*.12], [mix(c, (0, 0, .1), .22), c, clar, c])
        t.miolo(b+z*H*1.0, ax, .009, .022, meio, mix(ponta, (1, 1, 1), .3), 4)
    for i in range(3 if t.longe else 6):  # folhas em estrela, como as do tremoço
        g = i*tau/6*(2 if t.longe else 1)+.3; o = V((cos(g), sin(g), 0))*.085+UP*t.r.uniform(.08, .13); t.talo(V((0, 0, 0)), o, .1, .004)
        for j in range(4 if t.longe else 5): t.folha(o, g+j*tau/5*(1.25 if t.longe else 1), .078, .03, .022, .012, FOLHA, 2)


def armeria(t):
    n = 5 if t.longe else 9
    for a, b, d, q in pontas(t, n, .17, .27, .16):
        t.talo(a, b, .18, .0042, (rgb("5C6B34"), rgb("9B9A5A"))); r = t.r.uniform(.036, .046)
        t.bola(b+UP*r*.3, r, 3 if t.longe else 4, 5 if t.longe else 8, (rgb("B24C7E"), rgb("FFB3D0")), .8, .2)
    for i in range(8 if t.longe else 22): t.folha(V((0, 0, 0)), i*2.4, t.r.uniform(.08, .16), .015, t.r.uniform(.07, .13), .03, FOLHA2, 2)


def ouro(t):
    n = 6 if t.longe else 11
    for a, b, d, q in pontas(t, n, .20, .27, .13):
        t.talo(a, b, .2, .0042); nrm = UP+d*(.2+.4*q); k = t.r.uniform(.85, 1.15)
        t.corola(b, nrm, 4 if t.longe else 5, .006, .050*k, (.058 if t.longe else .046)*k, .014, -.005, (rgb("E08A12"), rgb("FFC21F"), rgb("FFE35E")), t.r.random()*6)
        t.miolo(b+nrm.normalized()*.004, nrm, .014*k, .012, rgb("B8780F"), rgb("E9B52A"), 5)
    for i in range(5 if t.longe else 12): t.folha(V((0, 0, 0)), i*2.4, t.r.uniform(.09, .17), .04, .07, .035, FOLHA, 2)


def hortensia(t, sombra, luz):
    """Arbusto de 80 cm: folhas largas em camadas e cachos redondos feitos de florzinhas."""
    t.flex = 4.0; n = 18 if t.longe else 46
    for i in range(n):
        q = (i+.5)/n; a = i*2.39996; th = q*pi*.56; R = .23*sin(th)+.02; h = .09+.31*cos(th); t.folha(V((cos(a)*R, sin(a)*R, h)), a+t.r.uniform(-.3, .3), t.r.uniform(.21, .27), t.r.uniform(.12, .15)*(1.4 if t.longe else 1), .07, .10, (rgb("27502C"), rgb("6A9A45")), 2)
    t.bola(V((0, 0, .20)), .31, 4, 9, (rgb("1C3A20"), rgb("2F5A2C")), .84, .05)
    m = 9 if t.longe else 13
    for i in range(m):
        q = (i+.35)/m; a = i*2.39996+.4; th = q*pi*.47; R = .37*sin(th); o = V((cos(a)*R, sin(a)*R, .20+.36*cos(th))); r = t.r.uniform(.088, .112); s_, l_ = (tuple(min(1, max(0, c+t.r.uniform(-.03, .03))) for c in k) for k in (sombra, luz))
        t.bola(o, r*.92, 3 if t.longe else 4, 6 if t.longe else 7, (s_, l_), .84, .06)
        if t.longe: continue
        for j in range(20):               # florzinhas de quatro pétalas soltas da superfície
            zc = 1-1.4*(j+.5)/20; rr = math.sqrt(max(0, 1-zc*zc)); g = j*2.39996; d = V((rr*cos(g), rr*sin(g), zc)); p = o+V((d.x, d.y, d.z*.84))*r; x, y, z = t.base(d); gi = t.r.random()*6; w = r*.35
            c = mix(s_, l_, min(1, max(0, .35+.6*zc))); bp = [p+(x*cos(gi+k*tau/4)+y*sin(gi+k*tau/4))*w-d*.004 for k in range(4)]; cc = mix(c, (1, 1, 1), .42)
            t.face([p+d*.008, bp[0], bp[1]], [cc, c, c]); t.face([p+d*.008, bp[2], bp[3]], [cc, c, c]); t.face([p+d*.008, bp[1], bp[2]], [cc, c, c]); t.face([p+d*.008, bp[3], bp[0]], [cc, c, c])


def espiga(t):
    """Capim alto com espigas douradas, para quebrar a altura da grama."""
    c = rgb("46602B"), rgb("A3AE58")
    for i in range(9 if t.longe else 20): t.folha(V((cos(i*2.4), sin(i*2.4), 0))*.03, i*2.4+t.r.uniform(-.3, .3), t.r.uniform(.13, .27), .02, t.r.uniform(.28, .44), .12, c)
    for a, b, d, q in pontas(t, 3 if t.longe else 5, .22, .56, .40):
        ax = (t.talo(a, b, .35, .004, (rgb("6F7A3C"), rgb("C2AE62")))+d*.5).normalized(); x, y, z = t.base(ax); v = 3 if t.longe else 6
        for k in range(v):
            for j in range(3):
                g = (j+k*.5)*tau/3; dd = x*cos(g)+y*sin(g); l = y*cos(g)-x*sin(g); o = b+z*.115*k/v; R = .017*(1-.6*k/v)
                t.face([o, o+dd*R-l*.008+z*.012, o+dd*R*1.1+z*.04, o+dd*R+l*.008+z*.012], [rgb("94743A"), rgb("CDAE5E"), rgb("F0DC97"), rgb("CDAE5E")])


def capim(t, n, alto, abre, larg):
    """Lâminas largas que arqueiam para fora: de cima, a câmera do jogo vê a face, não o fio."""
    for i in range(n):
        a = i*2.39996+t.r.uniform(-.4, .4); d, l = V((cos(a), sin(a), 0)), V((-sin(a), cos(a), 0)); q = math.sqrt((i+.5)/n)
        o = d*.075*q; h = alto*(1-.38*q)*t.r.uniform(.88, 1.08); f = abre*(.35+.75*q); w = larg*t.r.uniform(.85, 1.15)/2; m = o+d*f*.38+UP*h*.62; p = o+d*f+UP*h
        c = [(1, 1, 1)]*4; t.face([o-l*w, o+l*w, m+l*w*.86, m-l*w*.86], c); t.face([m-l*w*.86, m+l*w*.86, p], c[:3])


ESPECIES = [("Margarida", margarida), ("Papoula", papoula),
    ("Tremoco_Lilas", lambda t: tremoco(t, rgb("4B2C86"), rgb("8557CC"), rgb("D9B8F5"))),
    ("Tremoco_Rosa", lambda t: tremoco(t, rgb("9C2F63"), rgb("E46E9C"), rgb("FFD9DC"))),
    ("Armeria", armeria), ("Botao_Ouro", ouro),
    ("Hortensia_Azul", lambda t: hortensia(t, rgb("3E57A8"), rgb("9FC0F2"))),
    ("Hortensia_Rosa", lambda t: hortensia(t, rgb("9A4586"), rgb("F0B0DA"))), ("Espiga", espiga)]

bpy.ops.wm.read_factory_settings(use_empty=True)
mat = bpy.data.materials.new("Flores"); obs = []
for i, (nome, faz) in enumerate(ESPECIES):
    for longe in (False, True):
        t = Tufo(2000+i, longe); faz(t); ob, tri = t.malha(nome+("_Longe" if longe else "")); obs.append(ob)
        print(f"FLOR {ob.name}: {tri} tri, {max(v.z for v in t.v):.2f} m")
def exporta(nome):
    bpy.ops.export_scene.fbx(filepath=str(DEST/nome), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        bake_space_transform=True, mesh_smooth_type='FACE', colors_type='SRGB', use_mesh_modifiers=False, bake_anim=False, path_mode='STRIP')

bpy.ops.object.select_all(action='SELECT'); exporta("Flores.fbx")
bpy.ops.object.select_all(action='DESELECT')
for i, (nome, *k) in enumerate([("Capim_Leque", 8, .27, .17, .030), ("Capim_Alto", 7, .37, .14, .027), ("Capim_Simples", 5, .25, .15, .036)]):
    t = Tufo(3100+i, False); capim(t, *k); ob, tri = t.malha(nome); ob.data.color_attributes.remove(ob.data.color_attributes[0]); ob.select_set(True); print(f"FLOR {nome}: {tri} tri"); ob.location = (-.55, .3-.45*i, 0) if "--prova" in sys.argv else (0, 0, 0)
if "--prova" not in sys.argv: exporta("Capim.fbx")

if "--prova" in sys.argv:
    sc = bpy.context.scene; nt = mat; mat.use_nodes = True; bsdf = mat.node_tree.nodes["Principled BSDF"]; bsdf.inputs["Roughness"].default_value = .9
    at = mat.node_tree.nodes.new("ShaderNodeVertexColor"); at.layer_name = "Col"; mat.node_tree.links.new(at.outputs[0], bsdf.inputs["Base Color"])
    for i, ob in enumerate(obs):
        k, longe = divmod(i, 2); ob.location = ((k % 5)*.72+(.36 if k > 4 else 0), -(k//5)*1.25+(.0 if not longe else .5), 0)
    me = bpy.data.meshes.new("chao"); me.from_pydata([(-9, -9, 0), (9, -9, 0), (9, 9, 0), (-9, 9, 0)], [], [(0, 1, 2, 3)]); g = bpy.data.objects.new("chao", me); gm = bpy.data.materials.new("g"); gm.use_nodes = True
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.12, .19, .06, 1); me.materials.append(gm); sc.collection.objects.link(g)
    sun = bpy.data.objects.new("sol", bpy.data.lights.new("sol", 'SUN')); sun.data.energy = 3.4; sun.data.angle = .05; sun.rotation_euler = (.75, .25, .6); sc.collection.objects.link(sun)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.55, .7, .9, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .7
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); cam.data.lens = 50; alvo = V((1.45, -.45, .18)); cam.location = alvo+V((.35, -3.6, 1.9)); cam.rotation_euler = (alvo-cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(cam); sc.camera = cam
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
    sc.render.resolution_x, sc.render.resolution_y = 1700, 1000; sc.view_settings.view_transform = 'Standard'; sc.render.filepath = sys.argv[-1]; bpy.ops.render.render(write_still=True)
