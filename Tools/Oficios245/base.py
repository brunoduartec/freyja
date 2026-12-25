"""Vocabulário dos gestos de ofício (spec 245). Eixos do Unity: x direita, y cima, z frente, em metros."""
import math
import os

import numpy as np

import punhos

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


# Ferramenta na mão direita: lugar e giro no quadro da mão (Z dedos, Y dorso, polegar em -X) e onde fica a ponta, a partir
# de onde a mão segura.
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
    'Enxada': ((0, -.022, .006), (0, -90, 0), (0, -.20, 1.16)),
    'Carimbo': ((0, -.022, .030), (0, 0, 0), (0, -.082, 0)),
    'Chave_Fenda': ((-.014, -.018, .020), (12, -40, 0), (0, 0, .15)),
    'Percevejo': ((-.039, -.034, .044), (20, -8, 0), (0, 0, .018)),
}

# As que o polegar e o indicador seguram: em que ponto, ao longo da peça a partir da origem dela, e a grossura ali. O lugar na
# mão vem de punhos.pinca. O terceiro valor deita a peça no vão entre os dois: por onde ela passa, a partir da base do indicador.
PINCA = {'Lapis': (.028, .015, (-.017, -.002, -.008)), 'Agulha': (-.018, .005, None)}
# Quanto a mão segura atrás da origem da peça, ao longo do cabo.
ATRAS = {'Enxada': .22}


class Gesto:
    def __init__(self, id, segundos, corpo='de pé', plano=None, cotovelo=0):
        """corpo: 'de pé', 'senta', 'ajoelha' ou 'clipe', que mantém o clipe da ação e só leva as mãos.
        plano: (normal, altura) da superfície em que a mão não pode entrar. cotovelo: graus que ele sobe para fora."""
        self.id, self.s, self.postura, self.plano, self.cotovelo = id, segundos, corpo, plano, cotovelo
        self.m, self.pegadas, self.prontas = {'left': [], 'right': []}, {}, set()
        self.corpo, self.olho, self.pe, self.pecas, self.deixas = [], [], [], [], []
        self.leva = self.para = ''

    # mãos -------------------------------------------------------------------------------------------------------
    def mao(self, lado, t, p, dedos=(0, 0, 1), dorso=(0, 1, 0), fecha=.25, apoio='pega', segura=(0, 0, 0)):
        """Palma em p. Os vetores valem para a mão direita; na esquerda o x é espelhado. punhos.py gira a mão até o punho
        ficar natural: apoio diz quanto ela pode girar (punhos.APOIO) e segura, em volta de que ponto, visto da palma."""
        R = olhar(dedos, dorso)
        centro = self._direita(lado, p) + R @ np.array(segura, float)
        return self._guarda(lado, punhos.Chave(t % self.s, centro, R, fecha, punhos.APOIO[apoio], (1, 0, 0) if apoio == 'cabo' else (0, 1, 0), segura))

    def _guarda(self, lado, chave):
        chave.prefere = self.cotovelo
        self.m[lado].append(chave)
        return self

    def apoia(self, lado, t, p, dedos=(0, 0, 1), normal=(0, 1, 0), folga=.012, cai=0, apoio='mesa'):
        """Mão aberta sobre uma superfície: p é o ponto dela embaixo da palma, e os dedos fecham até pousar. Com folga
        maior a mão fica arqueada, e cai inclina os dedos para a superfície, como em quem pega um papel."""
        n = un(normal)
        d = un(np.array(dedos, float) - n * np.dot(n, dedos))
        c, s = math.cos(math.radians(cai)), math.sin(math.radians(cai))
        self.mao(lado, t, np.array(p, float) + self._direita(lado, n) * folga, d * c - n * s, n * c + d * s, .1, apoio)
        self.m[lado][-1].sobre = (n, folga)
        return self

    def pega(self, lado, t, meio, raio, dedos, dorso, segura=(0, -.052, .008), eixo=(1, 0, 0), apoio='lado', fecha=None):
        """A mão em volta de uma peça redonda. meio é o centro da peça no posto e segura, onde ele fica visto da palma: o punho
        se ajeita em volta dele, e os dedos fecham até encostar, ou quanto fecha disser. eixo é o da peça no quadro da mão;
        None para uma bola."""
        self._guarda(lado, punhos.Chave(t % self.s, self._direita(lado, meio), olhar(dedos, dorso), .3 if fecha is None else fecha, punhos.APOIO[apoio], (0, 1, 0), segura))
        if fecha is None:
            self.m[lado][-1].em_volta = (np.array(segura, float), raio, eixo)
        return self

    def maos(self, t, p, dedos=(0, 0, 1), dorso=(0, 1, 0), fecha=.25, apoio='pega'):
        """As duas mãos espelhadas em torno de x = 0."""
        self.mao('right', t, p, dedos, dorso, fecha, apoio)
        return self.mao('left', t, (-p[0], p[1], p[2]), dedos, dorso, fecha, apoio)

    def poe(self, lado, t, p, dedos, dorso, fecha=.25, apoio='pega', segura=(0, 0, 0)):
        """Como mao, com os vetores no quadro do posto, sem espelhar."""
        return self.mao(lado, t, p, self._direita(lado, dedos), self._direita(lado, dorso), fecha, apoio, segura)

    def belisca(self, lado, t, ponto, cima, dedos, grossura):
        """Segura uma chapa pela borda: o polegar em cima e o indicador embaixo, com ela passando por ponto. O punho só gira em
        volta dali, sem inclinar a chapa. Os vetores ficam no quadro do posto, como em poe."""
        fecha, meio, _ = punhos.pinca(self.id, lado, grossura) or (.38, np.array([-.046, -.069, .066]), None)
        n, f = un(self._direita(lado, cima)), self._direita(lado, dedos)
        dorso = np.cross(n, f)
        return self.mao(lado, t, np.array(ponto, float) - self._direita(lado, olhar(f, dorso) @ meio), f, dorso, fecha, 'cabo', meio)

    def entre(self, lado, *tempos):
        """Chaves a mais no caminho entre duas já escritas, com a mão no ar: o punho acompanha o corpo que vira depressa."""
        prontas = sorted(self.m[lado], key=lambda c: c.t)
        for t in tempos:
            i = next((i for i, c in enumerate(prontas) if c.t > t), 0)
            a, b = prontas[i - 1], prontas[i]
            u = (t - a.t) % self.s / ((b.t - a.t) % self.s)
            u *= u * (3 - 2 * u)
            (Ra, pa), (Rb, pb) = a.mao(a.T0), b.mao(b.T0)
            R = Ra @ punhos.gira(punhos.vetor(Ra.T @ Rb) * u)
            self._guarda(lado, punhos.Chave(t, pa + (pb - pa) * u, R, a.fecha + (b.fecha - a.fecha) * u, punhos.APOIO['solta'], (0, 1, 0)))
        return self

    @staticmethod
    def _direita(lado, v):
        """Passa um vetor do posto para o espaço da mão direita, e de volta."""
        return np.array([-v[0] if lado == 'left' else v[0], v[1], v[2]], float)

    def _pegada(self, peca, lado):
        if (lado, peca) not in self.pegadas:
            lugar, giro, ponta = FERRAMENTA[peca]
            G, fecha = euler(*giro), None
            medida = peca in PINCA and punhos.pinca(self.id, lado, PINCA[peca][1])
            if medida:
                fecha, meio, base = medida
                onde, _, vao = PINCA[peca]
                if vao:
                    G = olhar(meio - base - vao, CIMA)
                lugar = meio - G[:, 2] * onde
            self.pegadas[lado, peca] = punhos.Pegada(lugar, G, ponta, punhos.FERRAMENTA[peca][1], fecha=fecha)
        return self.pegadas[lado, peca]

    def usa(self, peca, lado='right', de=0, ate=0):
        """Prende a ferramenta na mão."""
        self.pecas.append(dict(name=peca, on=lado, path=self._pegada(peca, lado), scale=1, **{'from': de, 'to': ate}))
        return self

    def ponta(self, peca, t, alvo, rumo, dorso=(0, 1, 0), fecha=.62, lado='right', folha=None):
        """Leva a ponta da ferramenta ao alvo, com ela apontada para rumo. O dorso só desempata o giro. fecha não vale para as
        de PINCA: a grossura delas diz quanto a mão fecha. folha: (normal, altura) do papel, em que os dedos não entram."""
        pegada = self._pegada(peca, lado)
        fecha = fecha if pegada.fecha is None else pegada.fecha
        frente = pegada.G0[:, 2]
        cima = CIMA if abs(frente[1]) < .95 else FRENTE

        def base(a, b):
            a = un(a)
            b = un(np.array(b, float) - a * np.dot(a, b))
            return np.stack([a, b, np.cross(a, b)], 1)
        R = base(self._direita(lado, rumo), self._direita(lado, dorso)) @ base(frente, cima).T
        c = punhos.Chave(t % self.s, self._direita(lado, alvo), R @ pegada.G0, fecha, punhos.FERRAMENTA[peca][0], (0, 0, 1), pegada=pegada)
        if folha:
            c.plano, c.cantos = (self._direita(lado, folha[0]), folha[1]), punhos.cantos(self.id, lado, fecha)
        return self._guarda(lado, c)

    def ajeita(self, *lados):
        """Passa os punhos por punhos.py. Chamar antes só quando uma mão depende da outra já ajeitada."""
        for lado in lados or ('right', 'left'):
            if lado in self.prontas:
                continue
            self.prontas.add(lado)
            for p in self.pecas:      # na pausa a mão continua fechada em volta do lápis
                pegada = self.pegadas.get((lado, p['name']))
                if p['on'] == lado and pegada and pegada.fecha is not None:
                    for c in self.m[lado]:
                        if p['from'] == p['to'] or p['from'] <= c.t < p['to']:
                            c.fecha = pegada.fecha
            unicas = {round(c.t, 3): c for c in self.m[lado]}
            self.m[lado] = [unicas[t] for t in sorted(unicas)]
            if os.environ.get('PUNHOS') != '0':
                plano = self.plano and (self._direita(lado, self.plano[0]), self.plano[1])
                punhos.resolve(self.id, lado, self.s, self.m[lado], plano)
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
    def peca(self, nome, em='work', chaves=((0, (0, 0, 0), (0, 0, 0)),), escala=1, de=0, ate=0, fica=False):
        """fica: a peça para na última chave até o fim do ciclo e então volta de uma vez à primeira. Quem só aparece entre de e
        ate já espera parado nas pontas; sem isso ele sairia andando sozinho para a outra ponta do caminho."""
        chaves = sorted(chaves, key=lambda c: c[0])
        fim = ate or self.s - .001
        if fica or (de or ate) and de < fim and all(de <= t <= fim for t, *_ in chaves):
            if chaves[0][0] > de:
                chaves.insert(0, (de, *chaves[0][1:]))
            if chaves[-1][0] < fim:
                chaves.append((fim, *chaves[-1][1:]))
        self.pecas.append(dict(name=nome, on=em, path=[self.chave(t, [*p, *g]) for t, p, g in chaves], scale=escala, **{'from': de, 'to': ate}))
        return self

    def solta(self, t, efeito, n, p=(0, 0, 0), em='work'):
        self.deixas.append(dict(at=round(t % self.s, 3), effect=efeito, on=em, x=round(p[0], 3), y=round(p[1], 3), z=round(p[2], 3), count=n))
        return self

    def carrega(self, chaves, nome='Caixa', larg=.215, alca=.13, escala=1, dedos=-.30):
        """Peça nas duas mãos. chaves: (t, x, y, z, giro, presa). Com presa = 0 as mãos ficam livres para outras chaves.
        dedos: quanto as pontas sobem (+) ou descem (-) a cada metro à frente, para a mão seguir o antebraço."""
        for t, x, y, z, giro, presa in chaves:
            if not presa:
                continue
            R = euler(0, giro, 0)
            for lado, k in (('right', 1), ('left', -1)):
                self.poe(lado, t, np.array([x, y, z]) + R @ np.array([k * larg, alca, -.02]), R @ un((-.06 * k, dedos, 1)), R @ un((k, .10, .12)), .30, 'lado')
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

    def faixa_mao(self, lado):
        """As chaves de uma mão. O jogo leva dedos e dorso em linha reta de uma chave à outra: onde a mão vira muito, um
        passo a cada 50 graus não deixa ela girar de uma vez no meio do caminho."""
        fora, chaves = [], [(c.t, *c.mao(c.T), c.fecha, c.abre) for c in self.m[lado]]
        for (t, R, palma, fecha, abre), (t2, R2, palma2, fecha2, abre2) in zip(chaves, chaves[1:] + chaves[:1]):
            vira = punhos.vetor(R.T @ R2)
            n = max(1, math.ceil(np.linalg.norm(vira) / math.radians(50)))
            for u in np.arange(n) / n:
                G, p = R @ punhos.gira(vira * u), palma + (palma2 - palma) * u
                fora.append(((t + (t2 - t) % self.s * u) % self.s, [*self._direita(lado, p), *self._direita(lado, G[:, 2]), *self._direita(lado, G[:, 1]),
                                                                     fecha + (fecha2 - fecha) * u, round(abre + (abre2 - abre) * u)]))
        return self.faixa(fora)

    def dados(self):
        self.ajeita()
        for p in self.pecas:
            if isinstance(p['path'], punhos.Pegada):
                origem = p['path'].lugar + p['path'].G[:, 2] * ATRAS.get(p['name'], 0)
                p['path'] = [self.chave(0, [*self._direita(p['on'], origem), *(a * k for a, k in zip(angulos(p['path'].G), (1, 1, 1) if p['on'] == 'right' else (1, -1, -1)))])]
        return {'id': self.id, 'seconds': self.s, 'keepsClip': self.postura == 'clipe', 'sits': self.postura == 'senta', 'kneels': self.postura == 'ajoelha', 'left': self.faixa_mao('left'), 'right': self.faixa_mao('right'),
                'body': self.faixa(self.corpo), 'look': self.faixa(self.olho), 'foot': self.faixa(self.pe), 'pieces': self.pecas, 'cues': self.deixas,
                'carries': self.leva, 'carriesTo': self.para}
