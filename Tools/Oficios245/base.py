"""Vocabulário dos gestos de ofício (spec 245). Eixos do Unity: x direita, y cima, z frente, em metros."""
import math

import numpy as np

CIMA, FRENTE = np.array([0., 1, 0]), np.array([0., 0, 1])


def un(v):
    v = np.array(v, float)
    return v / np.linalg.norm(v)


def olhar(frente, cima):
    """Quaternion.LookRotation em matriz: colunas direita, cima, frente."""
    f = un(frente)
    r = un(np.cross(cima, f))
    return np.stack([r, np.cross(f, r), f], 1)


def euler(p, y, r):
    p, y, r = (math.radians(a) for a in (p, y, r))
    X = np.array([[1, 0, 0], [0, math.cos(p), -math.sin(p)], [0, math.sin(p), math.cos(p)]])
    Y = np.array([[math.cos(y), 0, math.sin(y)], [0, 1, 0], [-math.sin(y), 0, math.cos(y)]])
    Z = np.array([[math.cos(r), -math.sin(r), 0], [math.sin(r), math.cos(r), 0], [0, 0, 1]])
    return Y @ X @ Z


def angulos(R):
    p = math.asin(max(-1, min(1, -R[1, 2])))
    return tuple(math.degrees(a) for a in (p, math.atan2(R[0, 2], R[2, 2]), math.atan2(R[1, 0], R[1, 1])))


# Ferramenta na mão direita: lugar e giro no quadro da mão (Z dedos, Y dorso, polegar em -X) e onde fica a ponta.
FERRAMENTA = {
    'Lapis': ((-.030, -.012, .048), (50, -14, 0), (0, 0, .058)),
    'Giz': ((-.030, -.012, .055), (30, -10, 0), (0, 0, .045)),
    'Faca': ((-.012, -.020, .012), (14, -48, 0), (0, -.022, .15)),
    'Agulha_Rede': ((-.030, -.018, .045), (30, -30, 0), (0, 0, .10)),
    'Agulha': ((-.032, -.014, .075), (30, -30, 0), (0, 0, .045)),
    'Chave': ((-.010, -.020, .008), (6, -62, 0), (0, 0, .165)),
    'Plaina': ((0, -.022, .010), (0, 0, 0), (0, -.10, .075)),
    'Concha': ((-.010, -.020, .010), (40, -40, 0), (0, -.02, .235)),
    'Colher_Pedreiro': ((-.010, -.020, .010), (10, -52, 0), (0, -.005, .20)),
    'Enxada': ((0, -.022, .006), (0, -90, 0), (0, -.20, .94)),
    'Carimbo': ((0, -.022, .030), (0, 0, 0), (0, -.082, 0)),
    'Chave_Fenda': ((-.014, -.018, .020), (12, -40, 0), (0, 0, .15)),
    'Percevejo': ((-.018, -.014, .085), (20, -8, 0), (0, 0, .018)),
}


class Gesto:
    def __init__(self, id, segundos, corpo='de pé'):
        """corpo: 'de pé', 'senta', 'ajoelha' ou 'clipe', que mantém o clipe da ação e só leva as mãos."""
        self.id, self.s, self.postura = id, segundos, corpo
        self.m = {'left': [], 'right': []}
        self.corpo, self.olho, self.pe, self.pecas, self.deixas = [], [], [], [], []
        self.leva = self.para = ''

    # mãos -------------------------------------------------------------------------------------------------------
    def mao(self, lado, t, p, dedos=(0, 0, 1), dorso=(0, 1, 0), fecha=.25):
        """Palma em p. Os vetores valem para a mão direita; na esquerda o x é espelhado."""
        k = -1 if lado == 'left' else 1
        f, b = un((dedos[0] * k, dedos[1], dedos[2])), un((dorso[0] * k, dorso[1], dorso[2]))
        self.m[lado].append((t % self.s, [*p, *f, *b, fecha]))
        return self

    def maos(self, t, p, dedos=(0, 0, 1), dorso=(0, 1, 0), fecha=.25):
        """As duas mãos espelhadas em torno de x = 0."""
        self.mao('right', t, p, dedos, dorso, fecha)
        return self.mao('left', t, (-p[0], p[1], p[2]), dedos, dorso, fecha)

    def usa(self, peca, lado='right', de=0, ate=0):
        """Prende a ferramenta na mão."""
        o, g, _ = FERRAMENTA[peca]
        k = -1 if lado == 'left' else 1
        return self.peca(peca, lado, [(0, (o[0] * k, o[1], o[2]), (g[0], g[1] * k, g[2] * k))], de=de, ate=ate)

    def ponta(self, peca, t, alvo, rumo, dorso=(0, 1, 0), fecha=.62, lado='right'):
        """Leva a ponta da ferramenta ao alvo, com ela apontada para rumo. O dorso só desempata o giro."""
        o, g, tip = FERRAMENTA[peca]
        k = -1 if lado == 'left' else 1
        Rt, o = euler(g[0], g[1] * k, g[2] * k), np.array([o[0] * k, o[1], o[2]])
        frente = Rt[:, 2]
        cima = CIMA if abs(frente[1]) < .95 else FRENTE

        def base(a, b):
            a = un(a)
            b = un(np.array(b, float) - a * np.dot(a, b))
            return np.stack([a, b, np.cross(a, b)], 1)
        R = base(rumo, dorso) @ base(frente, cima).T
        palma = np.array(alvo, float) - R @ (o + Rt @ np.array(tip, float))
        self.m[lado].append((t % self.s, [*palma, *R[:, 2], *R[:, 1], fecha]))
        return self

    # corpo ------------------------------------------------------------------------------------------------------
    def tronco(self, t, x=0, y=0, z=0, inclina=0, torce=0, pende=0):
        self.corpo.append((t % self.s, [x, y, z, inclina, torce, pende]))
        return self

    def olha(self, t, x, y, z):
        self.olho.append((t % self.s, [x, y, z]))
        return self

    def chuta(self, t, x, y, z, ponta=0, peso=1):
        self.pe.append((t % self.s, [x, y, z, ponta, peso]))
        return self

    # peças e efeitos --------------------------------------------------------------------------------------------
    def peca(self, nome, em='work', chaves=((0, (0, 0, 0), (0, 0, 0)),), escala=1, de=0, ate=0):
        self.pecas.append(dict(name=nome, on=em, path=[self.chave(t, [*p, *g]) for t, p, g in sorted(chaves, key=lambda c: c[0])],
                               scale=escala, **{'from': de, 'to': ate}))
        return self

    def solta(self, t, efeito, n, p=(0, 0, 0), em='work'):
        self.deixas.append(dict(at=round(t % self.s, 3), effect=efeito, on=em, x=round(p[0], 3), y=round(p[1], 3), z=round(p[2], 3), count=n))
        return self

    def carrega(self, chaves, nome='Caixa', larg=.215, alca=.13, escala=1, solta_em=None):
        """Peça nas duas mãos. chaves: (t, x, y, z, giro, presa). Com presa = 0 as mãos ficam livres para outras chaves."""
        for t, x, y, z, giro, presa in chaves:
            if not presa:
                continue
            R = euler(0, giro, 0)
            for lado, k in (('right', 1), ('left', -1)):
                p = np.array([x, y, z]) + R @ np.array([k * larg, alca, -.02])
                f, b = R @ un((-.06 * k, -.30, 1)), R @ un((k, .10, .12))
                self.m[lado].append((t % self.s, [*p, *f, *b, .30]))
        return self.peca(nome, 'work', [(t, (x, y, z), (0, giro, 0)) for t, x, y, z, giro, _ in chaves], escala)

    # saída ------------------------------------------------------------------------------------------------------
    @staticmethod
    def chave(t, v):
        return ' '.join(('%.3f' % n).rstrip('0').rstrip('.') or '0' for n in [t, *v]).replace('-0 ', '0 ')

    def faixa(self, chaves):
        fora = {}
        for t, v in chaves:
            fora[round(t, 3)] = v
        return [self.chave(t, fora[t]) for t in sorted(fora)]

    def dados(self):
        return {'id': self.id, 'seconds': self.s, 'keepsClip': self.postura == 'clipe', 'sits': self.postura == 'senta', 'kneels': self.postura == 'ajoelha', 'left': self.faixa(self.m['left']), 'right': self.faixa(self.m['right']),
                'body': self.faixa(self.corpo), 'look': self.faixa(self.olho), 'foot': self.faixa(self.pe), 'pieces': self.pecas, 'cues': self.deixas,
                'carries': self.leva, 'carriesTo': self.para}
