"""Peças dos ofícios (spec 245). Rodar no Blender: blender -b -P pecas.py  (ou python com bpy).

Gera Resources/Oficios/Pecas.fbx e Pecas.png. Medidas em metros, nos eixos do Unity (x direita, y cima, z frente).
Ferramenta: a origem é onde a mão segura, o cabo corre em Z e a ponta fica em +Z. Peça de mesa: a origem é a base.
"""
import math
import os
import random
import sys

import bpy
import bmesh
import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
SAIDA = os.path.join(AQUI, '../../Freyja/Assets/_Project/Resources/Oficios')
CORES = {
    'madeira': 0xC48A52, 'madeira2': 0xA86F3E, 'escura': 0x74462A, 'metal': 0x98A0A3, 'ferro': 0x50555B, 'vermelho': 0xB5432E,
    'creme': 0xEFE0BF, 'papel': 0xF5EEDA, 'tinta': 0x3C3B47, 'verde': 0x6A9A4C, 'folha': 0x46743B, 'laranja': 0xE0883A,
    'amarelo': 0xE6BC52, 'massa': 0xEBCE9B, 'massa2': 0xDDB984, 'azul': 0x3F6E92, 'claro': 0x93BACB, 'peixe': 0x9DB2BD,
    'barro': 0xB7653F, 'terra': 0x5E412C, 'pedra': 0xA99F90, 'couro': 0x8B5A37, 'branco': 0xF7F4EA, 'latao': 0xC89B42,
    'preto': 0x2D2B30, 'geleia': 0x9C2F35, 'argamassa': 0xBDB3A2, 'juta': 0xC7A874, 'chama': 0xFFD583, 'rosa': 0xD98C86,
}
NOMES, LADO, QUADRO = list(CORES), 6, 32


def textura():
    """Um quadrado de cor por material, com pincelada leve para não ficar chapado."""
    lado = LADO * QUADRO
    rng = np.random.default_rng(245)
    im = np.ones((lado, lado, 4), np.float32)
    for i, nome in enumerate(NOMES):
        cor = np.array([(CORES[nome] >> s & 255) / 255 for s in (16, 8, 0)], np.float32)
        ruido = rng.normal(0, 1, (QUADRO, QUADRO))
        faixa = np.cumsum(rng.normal(0, .35, (QUADRO, 1)), axis=0)
        faixa -= faixa.mean()
        tom = 1 + .018 * ruido + .035 * np.clip(faixa, -1.5, 1.5)
        y, x = divmod(i, LADO)
        im[y * QUADRO:(y + 1) * QUADRO, x * QUADRO:(x + 1) * QUADRO, :3] = np.clip(cor * tom[..., None], 0, 1)
    img = bpy.data.images.new('Pecas', lado, lado)
    img.pixels = im.ravel()
    img.filepath_raw = os.path.join(SAIDA, 'Pecas.png')
    img.file_format = 'PNG'
    img.save()
    return img


class Peca:
    def __init__(self, nome):
        self.nome, self.v, self.f, self.c = nome, [], [], []

    def malha(self, verts, faces, cor, giro=(0, 0, 0), lugar=(0, 0, 0)):
        rx, ry, rz = (math.radians(a) for a in giro)
        X = np.array([[1, 0, 0], [0, math.cos(rx), -math.sin(rx)], [0, math.sin(rx), math.cos(rx)]])
        Y = np.array([[math.cos(ry), 0, math.sin(ry)], [0, 1, 0], [-math.sin(ry), 0, math.cos(ry)]])
        Z = np.array([[math.cos(rz), -math.sin(rz), 0], [math.sin(rz), math.cos(rz), 0], [0, 0, 1]])
        base = len(self.v)
        self.v += (np.array(verts, float) @ (Y @ X @ Z).T + np.array(lugar)).tolist()
        self.f += [[base + i for i in f] for f in faces]
        self.c += [cor] * len(faces)
        return self

    def caixa(self, lugar, tam, cor, giro=(0, 0, 0), afina=1.0, bisel=.12):
        """Bloco com quinas quebradas; afina é o tamanho do topo em relação à base."""
        x, y, z = (t / 2 for t in tam)
        b = min(x, y, z) * bisel * 2
        verts = []
        for sy, k in ((-1, 1), (1, afina)):
            for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                verts.append((sx * (x * k - b), sy * y, sz * (z * k - b)))
                verts.append((sx * (x * k - b), sy * (y - b), sz * z * k))
                verts.append((sx * x * k, sy * (y - b), sz * (z * k - b)))
        bm = bmesh.new()
        for v in verts:
            bm.verts.new(v)
        bmesh.ops.convex_hull(bm, input=bm.verts)
        bmesh.ops.dissolve_limit(bm, angle_limit=.02, verts=bm.verts, edges=bm.edges)
        bm.verts.index_update()
        r = [tuple(v.co) for v in bm.verts], [[v.index for v in f.verts] for f in bm.faces]
        bm.free()
        return self.malha(*r, cor, giro, lugar)

    def tubo(self, perfil, cor, eixo='y', n=9, lugar=(0, 0, 0), giro=(0, 0, 0), oval=1.0):
        """Torno: perfil é uma lista de (altura, raio). Fecha as pontas."""
        verts, faces = [], []
        for h, r in perfil:
            for i in range(n):
                a = 2 * math.pi * i / n
                p = (r * math.cos(a), h, r * math.sin(a) * oval)
                verts.append(p if eixo == 'y' else (p[0], p[2], p[1]) if eixo == 'z' else (p[1], p[0], p[2]))
        for k in range(len(perfil) - 1):
            for i in range(n):
                j = (i + 1) % n
                faces.append([k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i])
        faces += [list(range(n)), list(range((len(perfil) - 1) * n, len(perfil) * n))]
        return self.malha(verts, faces, cor, giro, lugar)

    def bola(self, lugar, raio, cor, achata=(1, 1, 1), n=8, giro=(0, 0, 0), torto=0.0):
        rng = random.Random(self.nome + str(lugar))
        verts, faces, aneis = [(0, raio * achata[1], 0)], [], 5
        for k in range(1, aneis):
            t = math.pi * k / aneis
            for i in range(n):
                a = 2 * math.pi * (i + .5 * (k % 2)) / n
                r = raio * (1 + rng.uniform(-torto, torto))
                verts.append((r * math.sin(t) * math.cos(a) * achata[0], r * math.cos(t) * achata[1], r * math.sin(t) * math.sin(a) * achata[2]))
        verts.append((0, -raio * achata[1], 0))
        for i in range(n):
            j = (i + 1) % n
            faces.append([0, 1 + i, 1 + j])
            for k in range(aneis - 2):
                a, b = 1 + k * n, 1 + (k + 1) * n
                faces.append([a + i, b + i, b + j, a + j])
            faces.append([len(verts) - 1, 1 + (aneis - 2) * n + i, 1 + (aneis - 2) * n + j])
        return self.malha(verts, faces, cor, giro, lugar)

    def placa(self, contorno, espessura, cor, lugar=(0, 0, 0), giro=(0, 0, 0)):
        """Contorno no plano YZ, com espessura em X."""
        n, e = len(contorno), espessura / 2
        verts = [(s * e, y, z) for s in (-1, 1) for y, z in contorno]
        faces = [list(range(n)), list(range(n, 2 * n))] + [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)]
        return self.malha(verts, faces, cor, giro, lugar)

    def tecido(self, larg, prof, altura, cor, nx=6, nz=5):
        """Pano caído, fechado e fino: altura(u, v) com u e v de -1 a 1."""
        n, k = nx + 1, (nx + 1) * (nz + 1)
        verts = [((2 * i / nx - 1) * larg / 2, altura(2 * i / nx - 1, 2 * j / nz - 1) + dy, (2 * j / nz - 1) * prof / 2) for dy in (.003, -.003) for j in range(nz + 1) for i in range(n)]
        cima = [[j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1, j * n + i + 1] for j in range(nz) for i in range(nx)]
        volta = [i for i in range(n)] + [j * n + nx for j in range(1, nz + 1)] + [nz * n + i for i in range(nx - 1, -1, -1)] + [j * n for j in range(nz - 1, 0, -1)]
        lados = [[p, q, q + k, p + k] for p, q in zip(volta, volta[1:] + volta[:1])]
        self.malha(verts, cima + [[i + k for i in f[::-1]] for f in cima] + lados, cor)
        return self

    def objeto(self, material):
        me = bpy.data.meshes.new(self.nome)
        me.from_pydata([(-x, -z, y) for x, y, z in self.v], [], self.f)
        uv = me.uv_layers.new(name='UVMap')
        rng = random.Random(self.nome)
        for p, cor in zip(me.polygons, self.c):
            linha, coluna = divmod(NOMES.index(cor), LADO)
            ax, ay = rng.uniform(.3, .7), rng.uniform(.2, .8)
            for k, laco in enumerate(p.loop_indices):
                a = 2 * math.pi * k / len(p.loop_indices)
                uv.data[laco].uv = ((coluna + ax + .16 * math.cos(a)) / LADO, (linha + ay + .16 * math.sin(a)) / LADO)
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(me)
        bm.free()
        me.materials.append(material)
        o = bpy.data.objects.new(self.nome, me)
        bpy.context.scene.collection.objects.link(o)
        return o


def linhas(p, larg, comp, y, n=5, cor='tinta', x0=0.0, z0=0.0):
    for i in range(n):
        curta = .75 if i % 3 == 2 else 1
        p.caixa((x0 - larg * (1 - curta) / 2, y, z0 + comp / 2 - comp * (i + .7) / (n + .4)), (larg * curta, .002, .006), cor)


def ferramentas():
    r = []
    p = Peca('Lapis'); r.append(p)
    p.tubo([(-.10, .0075), (.035, .0075)], 'amarelo', 'z', 6).tubo([(-.115, .0078), (-.10, .0078)], 'rosa', 'z', 6)
    p.tubo([(.035, .0075), (.055, .0018)], 'creme', 'z', 6).tubo([(.050, .003), (.058, .001)], 'tinta', 'z', 5)
    p = Peca('Faca'); r.append(p)
    p.caixa((0, 0, -.01), (.022, .03, .12), 'escura').placa([(.012, .05), (.012, .15), (-.004, .215), (-.022, .15), (-.022, .05)], .004, 'metal')
    p = Peca('Agulha_Rede'); r.append(p)
    p.placa([(-.012, -.09), (.012, -.09), (.013, .05), (0, .10), (-.013, .05)], .008, 'madeira').caixa((0, 0, -.02), (.016, .022, .08), 'creme')
    p = Peca('Agulha'); r.append(p)
    p.tubo([(-.03, .0025), (.03, .0025), (.045, .0008)], 'metal', 'z', 5)
    p = Peca('Chave'); r.append(p)
    p.caixa((0, 0, .035), (.012, .024, .19), 'metal').placa([(-.028, .125), (.028, .125), (.034, .165), (.012, .185), (.010, .155), (-.010, .155), (-.012, .185), (-.034, .165)], .016, 'metal')
    p.tubo([(-.075, .018), (-.055, .018)], 'metal', 'z', 8)
    p = Peca('Plaina'); r.append(p)
    p.caixa((0, -.075, .075), (.062, .05, .25), 'madeira2').caixa((0, -.045, .085), (.05, .012, .06), 'ferro', (-35, 0, 0))
    p.caixa((0, -.025, 0), (.024, .075, .035), 'escura', (12, 0, 0)).tubo([(-.055, .014), (-.03, .011), (-.012, .017), (0, .010)], 'escura', 'y', 8, (0, 0, .165))
    p = Peca('Concha'); r.append(p)
    p.tubo([(-.08, .007), (.21, .006)], 'madeira2', 'z', 6).bola((0, -.004, .235), .038, 'madeira', (1, .55, 1))
    p = Peca('Colher_Pedreiro'); r.append(p)
    p.tubo([(-.075, .012), (-.02, .017), (.05, .013)], 'escura', 'z', 8).tubo([(.05, .006), (.10, .006)], 'ferro', 'z', 5)
    p.placa([(-.048, .10), (.048, .10), (.03, .20), (0, .245), (-.03, .20)], .005, 'metal', giro=(0, 0, 90))
    p = Peca('Enxada'); r.append(p)
    p.tubo([(-.38, .014), (.90, .016)], 'madeira2', 'z', 7).tubo([(.86, .022), (.93, .024)], 'ferro', 'z', 7)
    p.caixa((0, -.10, .915), (.17, .20, .012), 'metal', (14, 0, 0), 1)
    p = Peca('Giz'); r.append(p)
    p.tubo([(-.02, .008), (.045, .007)], 'branco', 'z', 6)
    p = Peca('Carimbo'); r.append(p)
    p.tubo([(-.075, .026), (-.055, .026), (-.045, .010), (-.01, .009), (0, .019), (.018, .015)], 'escura', 'y', 8).caixa((0, -.078, 0), (.055, .008, .04), 'geleia')
    p = Peca('Chave_Fenda'); r.append(p)
    p.tubo([(-.055, .013), (.03, .015), (.045, .008)], 'vermelho', 'z', 7).tubo([(.045, .0045), (.15, .0045)], 'metal', 'z', 5)
    p = Peca('Percevejo'); r.append(p)
    p.tubo([(-.008, .010), (0, .012), (.004, .004), (.018, .001)], 'vermelho', 'z', 7)
    p = Peca('Trena'); r.append(p)
    p.caixa((0, 0, 0), (.03, .05, .05), 'latao')
    return r


def bancada():
    r = []
    p = Peca('Massa_Bola'); r.append(p)
    p.bola((0, .062, 0), .125, 'massa', (1.05, .52, .92), 10, torto=.05).bola((.03, .10, .01), .07, 'massa2', (1.1, .4, .8), 8, torto=.06)
    p = Peca('Massa_Longa'); r.append(p)
    p.bola((0, .042, .03), .125, 'massa', (.98, .36, 1.45), 10, torto=.05).bola((0, .066, -.09), .06, 'massa2', (1.3, .4, .7), 8, torto=.05)
    p = Peca('Farinha'); r.append(p)
    p.bola((0, .004, 0), .16, 'branco', (1.2, .035, .8), 9, torto=.12)
    p = Peca('Tigela'); r.append(p)
    p.tubo([(0, .045), (.02, .06), (.075, .092), (.072, .082), (.045, .07)], 'azul', 'y', 11).tubo([(.044, .068), (.058, .05), (.064, .01)], 'branco', 'y', 11)
    p = Peca('Caderno'); r.append(p)
    for s in (-1, 1):
        p.caixa((s * .068, .010, 0), (.134, .016, .19), 'papel', (0, 0, -s * 3))
        linhas(p, .095, .14, .0205, 6, x0=s * .068)
    p.caixa((0, .003, 0), (.285, .006, .205), 'couro')
    p = Peca('Prancheta'); r.append(p)
    p.caixa((0, 0, .06), (.19, .008, .26), 'madeira2').caixa((0, .006, .055), (.165, .004, .225), 'papel').caixa((0, .010, .172), (.07, .012, .024), 'ferro')
    linhas(p, .12, .16, .0092, 6, z0=.05)
    p = Peca('Peixe'); r.append(p)
    p.bola((0, .026, 0), .115, 'peixe', (.38, .26, 1), 8).placa([(.026, -.10), (.062, -.165), (.026, -.145), (-.006, -.165)], .010, 'azul', (0, 0, 0), (0, 0, 90))
    p.placa([(.0, .05), (.022, -.01), (0, -.05)], .008, 'azul', (.0, .052, 0)).bola((.022, .036, .085), .007, 'preto').caixa((0, .012, .0), (.05, .012, .15), 'branco')
    p = Peca('Bacia'); r.append(p)
    p.tubo([(0, .10), (.02, .115), (.085, .15), (.088, .158), (.082, .146), (.04, .12)], 'metal', 'y', 12).tubo([(.045, .118), (.055, .125), (.056, .02)], 'claro', 'y', 12)
    p = Peca('Balanca'); r.append(p)
    p.caixa((0, .055, 0), (.20, .11, .16), 'verde', afina=.7).tubo([(.11, .018), (.145, .018)], 'ferro', 'y', 8).tubo([(.145, .07), (.155, .115), (.162, .118), (.152, .06)], 'metal', 'y', 12)
    p.tubo([(0, .052), (.010, .052)], 'papel', 'z', 14, (0, .065, -.084)).caixa((.008, .078, -.089), (.006, .038, .004), 'vermelho', (0, 0, -24))
    p = Peca('Saco'); r.append(p)
    p.bola((0, .062, 0), .085, 'juta', (.95, .78, .8), 8, torto=.07).tubo([(.115, .022), (.135, .016), (.165, .034)], 'juta', 'y', 7).tubo([(.128, .021), (.140, .021)], 'vermelho', 'y', 7)
    p = Peca('Panela'); r.append(p)
    p.tubo([(0, .125), (.015, .138), (.15, .14), (.16, .148), (.152, .13), (.10, .126)], 'ferro', 'y', 14).tubo([(.108, .127), (.116, .127), (.118, .02)], 'laranja', 'y', 14)
    for s in (-1, 1):
        p.caixa((s * .165, .125, 0), (.05, .018, .075), 'escura')
    for a, d, c in ((20, .07, 'verde'), (140, .08, 'creme'), (250, .06, 'vermelho')):
        p.caixa((d * math.cos(math.radians(a)), .121, d * math.sin(math.radians(a))), (.03, .016, .024), c, (0, a, 0))
    p = Peca('Pote'); r.append(p)
    p.tubo([(0, .040), (.008, .046), (.095, .046), (.108, .036), (.122, .036)], 'claro', 'y', 10).tubo([(.010, .0475), (.088, .0475)], 'geleia', 'y', 10).caixa((0, .05, -.047), (.05, .034, .003), 'papel')
    p = Peca('Pote_Vazio'); r.append(p)
    p.tubo([(0, .040), (.008, .046), (.095, .046), (.108, .036), (.122, .036), (.118, .029), (.03, .036)], 'claro', 'y', 10)
    p = Peca('Tampa'); r.append(p)
    p.tubo([(-.004, .040), (.014, .040), (.017, .034)], 'latao', 'y', 10)
    p = Peca('Pano'); r.append(p)
    dobra = lambda u, v: .012 + .010 * math.sin(3.1 * u + 1.4 * v) - .11 * max(0, v - .25) ** 1.6 - .13 * max(0, -v - .55) - .05 * max(0, abs(u) - .7)
    p.tecido(.34, .34, dobra, 'azul', 7, 7)
    p.tecido(.15, .13, lambda u, v: dobra(u * .44 + .12, v * .38 - .04) + .008, 'claro', 3, 3)
    p = Peca('Linha'); r.append(p)
    p.tubo([(0, .017), (.006, .017)], 'madeira', 'y', 8).tubo([(.006, .013), (.036, .013)], 'vermelho', 'y', 8).tubo([(.036, .017), (.042, .017)], 'madeira', 'y', 8)
    for i, (cor, larg) in enumerate((('vermelho', .15), ('azul', .16), ('verde', .145))):
        p = Peca('Livro_%d' % (i + 1)); r.append(p)
        p.caixa((0, .017, 0), (larg, .034, .215), cor, bisel=.06).caixa((.006, .017, 0), (larg - .004, .024, .219), 'papel', bisel=.02)
    p = Peca('Pilha_Livros'); r.append(p)
    for i, (cor, g) in enumerate((('couro', 4), ('azul', -7), ('verde', 9), ('vermelho', -3))):
        p.caixa((0, .017 + .034 * i, 0), (.16, .032, .22), cor, (0, g, 0), bisel=.06).caixa((.007, .017 + .034 * i, 0), (.155, .022, .224), 'papel', (0, g, 0), bisel=.02)
    p = Peca('Foto'); r.append(p)
    p.caixa((0, .003, 0), (.125, .004, .10), 'branco').caixa((0, .0055, .006), (.105, .002, .068), 'claro').caixa((-.02, .007, .000), (.03, .002, .03), 'folha').caixa((.022, .007, .004), (.022, .002, .04), 'barro')
    p = Peca('Aviso'); r.append(p)
    p.caixa((0, .003, 0), (.18, .004, .24), 'papel').caixa((0, .0058, .085), (.12, .002, .022), 'vermelho')
    linhas(p, .13, .13, .0058, 5, z0=-.02)
    p = Peca('Bloco'); r.append(p)
    p.caixa((0, .006, 0), (.24, .012, .30), 'couro').caixa((0, .014, 0), (.225, .006, .285), 'papel')
    p.caixa((-.02, .0178, .02), (.15, .002, .008), 'azul').caixa((.02, .0178, .05), (.03, .002, .06), 'tinta', (0, 8, 0)).caixa((.045, .0178, .045), (.012, .002, .045), 'laranja', (0, 24, 0))
    p = Peca('Tabua'); r.append(p)
    p.caixa((0, .02, 0), (.15, .04, .95), 'madeira', bisel=.05)
    p = Peca('Lampiao'); r.append(p)
    p.tubo([(0, .075), (.02, .08), (.035, .055)], 'ferro', 'y', 8).tubo([(.035, .05), (.10, .062), (.17, .042)], 'chama', 'y', 8).tubo([(.17, .055), (.19, .06), (.225, .025), (.24, .025)], 'ferro', 'y', 8)
    for a in range(4):
        p.caixa((.066 * math.cos(a * math.pi / 2 + .785), .10, .066 * math.sin(a * math.pi / 2 + .785)), (.008, .15, .008), 'ferro')
    p = Peca('Pedra'); r.append(p)
    p.caixa((0, .055, 0), (.27, .11, .18), 'pedra', (0, 3, 0), .94, .22)
    p = Peca('Argamassa'); r.append(p)
    p.caixa((0, .03, 0), (.30, .06, .24), 'escura', afina=1.12, bisel=.05).bola((0, .058, 0), .12, 'argamassa', (1.0, .28, .8), 8, torto=.1)
    p = Peca('Fileira'); r.append(p)
    p.bola((0, .006, 0), .10, 'argamassa', (1.35, .16, .75), 9, torto=.12)
    p = Peca('Maleta'); r.append(p)
    p.caixa((0, .10, 0), (.34, .20, .16), 'couro', afina=.86).caixa((0, .13, 0), (.348, .014, .168), 'escura', afina=.98).caixa((0, .12, -.079), (.06, .06, .008), 'branco')
    p.caixa((0, .12, -.084), (.044, .013, .006), 'vermelho').caixa((0, .12, -.084), (.013, .044, .006), 'vermelho')
    p.caixa((0, .235, 0), (.12, .016, .022), 'escura').caixa((-.055, .215, 0), (.014, .04, .02), 'latao').caixa((.055, .215, 0), (.014, .04, .02), 'latao')
    p = Peca('Frasco'); r.append(p)
    p.tubo([(0, .024), (.055, .024), (.066, .012), (.082, .012)], 'barro', 'y', 8).tubo([(.082, .015), (.098, .013)], 'creme', 'y', 8).caixa((0, .03, -.024), (.03, .026, .003), 'papel')
    p = Peca('Atadura'); r.append(p)
    p.tubo([(-.03, .026), (.03, .026)], 'branco', 'x', 10).tubo([(-.031, .010), (.031, .010)], 'juta', 'x', 7)
    p = Peca('Ovo'); r.append(p)
    p.tubo([(0, .010), (.012, .020), (.028, .0215), (.044, .015), (.053, .006)], 'creme', 'y', 9)
    p = Peca('Ninho'); r.append(p)
    p.tubo([(0, .17), (.03, .19), (.07, .18), (.075, .14), (.035, .10)], 'juta', 'y', 11).tubo([(.030, .11), (.036, .02)], 'amarelo', 'y', 9)
    for a in range(0, 360, 40):
        p.caixa((.165 * math.cos(math.radians(a)), .055, .165 * math.sin(math.radians(a))), (.13, .008, .008), 'amarelo', (12, 90 - a + 25, 8))
    for x, z in ((-.045, .02), (.04, .035), (.0, -.045)):
        p.bola((x, .055, z), .022, 'creme', (1, 1.25, 1), 7)
    p = Peca('Cesto'); r.append(p)
    p.tubo([(0, .11), (.03, .135), (.12, .155), (.14, .16), (.13, .145), (.05, .12)], 'madeira', 'y', 12).tubo([(.055, .118), (.07, .10), (.075, .02)], 'juta', 'y', 12).tubo([(.075, .148), (.092, .150)], 'escura', 'y', 12)
    p = Peca('Cesto_Pao'); r.append(p)
    p.tubo([(0, .13), (.03, .155), (.14, .19), (.16, .195), (.15, .178), (.07, .15)], 'madeira', 'y', 12, oval=.72)
    for x, z, g in ((-.09, 0, 60), (0, .035, 100), (.08, -.02, 75), (.01, -.05, 85)):
        p.bola((x, .135, z), .075, 'barro' if x == 0 else 'laranja', (.55, .5, 1), 7, (0, g, 0)).bola((x, .150, z), .06, 'massa', (.4, .42, .9), 6, (0, g, 0))
    p = Peca('Fruta'); r.append(p)
    p.bola((0, .038, 0), .04, 'laranja', (1, .94, 1), 8).caixa((.004, .08, 0), (.024, .004, .012), 'folha', (0, 30, 20))
    p = Peca('Pilha_Frutas'); r.append(p)
    for i, (x, y, z) in enumerate(((-.085, 0, -.04), (0, 0, -.045), (.085, 0, -.04), (-.045, 0, .04), (.045, 0, .04), (-.04, .062, -.005), (.045, .062, -.01))):
        p.bola((x, .038 + y, z), .04, ('laranja', 'amarelo')[i % 3 == 1], (1, .94, 1), 8)
    p = Peca('Muda'); r.append(p)
    p.bola((0, -.012, 0), .028, 'terra', (1, .9, 1), 7, torto=.15).tubo([(0, .005), (.075, .003)], 'verde', 'y', 5)
    for a, g, c in ((10, 48, 'verde'), (130, 40, 'folha'), (250, 52, 'verde'), (70, 18, 'folha')):
        p.bola((.04 * math.sin(math.radians(a)), .085, .04 * math.cos(math.radians(a))), .045, c, (.45, .14, 1), 6, (-g, a, 0))
    p = Peca('Cenoura'); r.append(p)
    p.tubo([(-.13, .003), (-.05, .016), (0, .020), (.008, .010)], 'laranja', 'y', 7)
    for a in (0, 120, 240):
        p.bola((.018 * math.sin(math.radians(a)), .06, .018 * math.cos(math.radians(a))), .06, 'verde', (.22, .9, .22), 5, (-16, a, 0))
    p = Peca('Monte_Terra'); r.append(p)
    p.bola((0, 0, 0), .09, 'terra', (1.2, .32, 1), 8, torto=.16)
    p = Peca('Boia'); r.append(p)
    p.bola((0, 0, 0), .055, 'vermelho', (1, 1, 1), 9).tubo([(-.01, .057), (.012, .0565)], 'branco', 'y', 9).tubo([(.04, .008), (.13, .005)], 'escura', 'y', 6)
    p = Peca('Bola'); r.append(p)
    p.bola((0, 0, 0), .11, 'couro', n=10).tubo([(-.012, .112), (.012, .112)], 'escura', 'y', 10, giro=(20, 0, 30))
    p = Peca('Caixa'); r.append(p)
    for y in (.045, .125, .205):
        for z in (-.15, .15):
            p.caixa((0, y, z), (.42, .062, .018), ('madeira', 'madeira2')[y == .125], bisel=.05)
        for x in (-.20, .20):
            if y != .205:
                p.caixa((x, y, 0), (.018, .062, .28), 'madeira', bisel=.05)
    for x in (-.20, .20):
        p.caixa((x, .222, 0), (.018, .03, .28), 'madeira2', bisel=.05)
        for z in (-.135, .135):
            p.caixa((x * .93, .12, z), (.03, .235, .03), 'escura', bisel=.05)
    p.caixa((0, .012, 0), (.40, .02, .28), 'escura', bisel=.05)
    for i, (x, z) in enumerate(((-.12, -.06), (0, -.07), (.12, -.05), (-.07, .06), (.06, .06))):
        p.bola((x, .15, z), .068, ('juta', 'creme', 'juta')[i % 3], (1, .85, 1), 7, torto=.08)
    return r


def mobilia():
    r = []
    p = Peca('Estrado'); r.append(p)
    for z in (-.30, -.10, .10, .30):
        p.caixa((0, .095, z), (.95, .024, .16), 'madeira', bisel=.05)
    for x in (-.42, 0, .42):
        p.caixa((x, .042, 0), (.09, .084, .76), 'escura', bisel=.05)
    p = Peca('Banco'); r.append(p)
    p.tubo([(.40, .16), (.415, .175), (.44, .175), (.45, .165)], 'madeira', 'y', 12)
    for a in (45, 165, 285):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        p.tubo([(0, .017), (.41, .021)], 'escura', 'y', 6, (c * .15, 0, s * .15), (-7 * s, 0, 7 * c))
    p.tubo([(.17, .012), (.185, .012)], 'escura', 'y', 6)
    p = Peca('Mesa'); r.append(p)
    p.caixa((0, .765, 0), (1.10, .035, .56), 'madeira', bisel=.1).caixa((0, .71, 0), (.98, .075, .44), 'madeira2', bisel=.05)
    for x in (-.47, .47):
        for z in (-.21, .21):
            p.caixa((x, .36, z), (.055, .72, .055), 'escura', bisel=.1)
    p = Peca('Caixote'); r.append(p)
    p.caixa((0, .24, 0), (.44, .48, .36), 'madeira2', bisel=.04)
    for y in (.08, .24, .40):
        p.caixa((0, y, -.186), (.44, .10, .014), 'madeira', bisel=.05)
    for x in (-.19, .19):
        p.caixa((x, .24, -.196), (.045, .48, .014), 'escura', bisel=.05)
    p = Peca('Escada'); r.append(p)
    for x in (-.19, .19):
        p.caixa((x, 1.05, 0), (.045, 2.1, .06), 'madeira2', bisel=.08)
    for i in range(7):
        p.caixa((0, .22 + i * .28, 0), (.36, .032, .034), 'madeira', bisel=.08)
    p = Peca('Registro'); r.append(p)
    p.tubo([(0, .045), (.03, .045), (.031, .028), (.47, .028)], 'ferro', 'y', 8).tubo([(-.055, .038), (.055, .038)], 'ferro', 'z', 8, (0, .47, 0)).tubo([(.055, .026), (.19, .026), (.191, .036), (.21, .036)], 'ferro', 'z', 8, (0, .47, 0))
    p.tubo([(.50, .010), (.56, .010)], 'latao', 'y', 6).tubo([(.555, .062), (.568, .062)], 'vermelho', 'y', 10).tubo([(-.02, .036), (.0, .036)], 'latao', 'z', 6, (0, .47, -.055))
    p = Peca('Canteiro'); r.append(p)
    for z in (-.21, .21):
        p.caixa((0, .12, z), (.92, .22, .035), 'madeira2', bisel=.06)
    for x in (-.445, .445):
        p.caixa((x, .12, 0), (.035, .22, .42), 'madeira2', bisel=.06)
    p.caixa((0, .095, 0), (.87, .18, .40), 'terra', bisel=.03)
    rng = random.Random(3)
    for i in range(12):
        x, z = -.36 + (i % 6) * .144, -.09 + (i // 6) * .19
        if abs(x) < .11 and z < 0:
            continue
        for k in range(4):
            a = 90 * k + rng.uniform(0, 60)
            p.bola((x + .035 * math.sin(math.radians(a)), .225, z + .035 * math.cos(math.radians(a))), .055, ('verde', 'folha')[k % 2], (.42, .16, 1), 6, (-rng.uniform(30, 60), a, 0))
    return r


def main():
    os.makedirs(SAIDA, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    img = textura()
    m = bpy.data.materials.new('Pecas')
    m.use_nodes = True
    no = m.node_tree.nodes.new('ShaderNodeTexImage')
    no.image = img
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value = 1
    m.node_tree.links.new(no.outputs[0], b.inputs['Base Color'])
    faces = 0
    for p in ferramentas() + bancada() + mobilia():
        o = p.objeto(m)
        o.data.calc_loop_triangles()
        faces += len(o.data.loop_triangles)
    bpy.ops.export_scene.fbx(filepath=os.path.join(SAIDA, 'Pecas.fbx'), object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE', path_mode='STRIP', bake_anim=False)
    print('PEÇAS', len(bpy.data.objects), 'triângulos', faces)


if __name__ == '__main__':
    main()
