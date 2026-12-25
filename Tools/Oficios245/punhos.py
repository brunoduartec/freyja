"""Punho natural (spec 245).

O gesto diz onde a mão trabalha e para onde ela aponta. Aqui a mão gira em torno do que segura (a ponta do lápis, o cabo,
a mesa) até o punho caber no braço de quem faz o gesto. O menu Freyja/Ofícios/Medir braços e mãos, no Unity, grava o
ombro e o tamanho do braço (bracos.csv) e onde ficam as pontas dos dedos conforme a mão fecha (dedos.csv). Tudo é
calculado como mão direita: na esquerda o x é espelhado.
"""
import csv
import math
import os

import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
# Do punho ao centro da palma, em palmas: igual ao CraftPose.
FRENTE, FUNDO = .8, .28

# Quanto o apoio deixa a mão mudar, em graus: (inclinar o eixo, girar em volta dele).
APOIO = {
    'mesa': (8, 45),         # palma aberta sobre uma superfície; o eixo é o dorso
    'lado': (12, 40),        # palma na lateral de uma caixa ou de um pote
    'pega': (26, 45),        # segura algo pequeno ou de forma livre
    'solta': (45, 45),       # mão no ar
    'cabo': (7, 120),        # fechada em volta de um cabo, que atravessa a palma
}
# Quanto a ferramenta pode mudar no espaço, e quanto a mão pode mudar em volta dela no gesto inteiro.
FERRAMENTA = {
    'Lapis': ((16, 80), (5, 25)), 'Giz': ((20, 80), (10, 25)), 'Agulha': ((25, 80), (10, 30)), 'Agulha_Rede': ((25, 60), (10, 40)),
    'Percevejo': ((10, 90), (8, 30)), 'Chave_Fenda': ((8, 90), (18, 90)), 'Faca': ((12, 14), (18, 60)), 'Chave': ((10, 25), (18, 90)),
    'Concha': ((14, 30), (20, 90)), 'Colher_Pedreiro': ((12, 16), (18, 60)), 'Enxada': ((.7, 1), (12, 90)), 'Plaina': ((.6, .6), (16, 16)),
}
# Cotovelo: graus que ele sobe para fora com facilidade, e de quanto a quanto pode ir.
COTOVELO = (38, -15, 70)
# Cantos da mão que não podem entrar na superfície: lado do mindinho, dedos dobrados, punho e polegar.
CANTOS = np.array([[.040, -.012, .020], [.034, -.030, .055], [.030, -.012, -.055], [-.012, -.034, .060]])
# Do meio da ponta do dedo à pele, e à polpa com que o polegar e o indicador seguram.
DEDO, POLPA = .005, .0085


def _bracos(arquivo):
    fora, quem = {}, {}
    if not os.path.exists(arquivo):
        return fora, quem
    with open(arquivo, encoding='utf-8') as f:
        for r in csv.DictReader(f, delimiter=';'):
            v = [float(r[k]) for k in ('sx', 'sy', 'sz', 'a', 'b', 'palma')]
            fora.setdefault((r['gesto'], r['lado']), {}).setdefault(round(float(r['t']), 3), []).append(v)
            quem.setdefault((r['gesto'], r['lado']), set()).add(r['npc'])
    return fora, quem


def _dedos(arquivo):
    fora = {}
    if not os.path.exists(arquivo):
        return fora
    with open(arquivo, encoding='utf-8') as f:
        for r in list(csv.reader(f, delimiter=';'))[1:]:
            fora.setdefault((r[0], r[1]), []).append((float(r[2]), np.array(r[3:], float).reshape(-1, 3)))
    return {k: (np.array([f for f, _ in v]), np.stack([p for _, p in v])) for k, v in fora.items()}


BRACOS, QUEM = _bracos(os.environ.get('BRACOS', os.path.join(AQUI, 'bracos.csv')))
DEDOS = _dedos(os.path.join(AQUI, 'dedos.csv'))


def corpos(gesto, lado, t, segundos):
    """Ombro, braço, antebraço e palma de cada morador no instante t, no espaço da mão direita."""
    por_t = BRACOS.get((gesto, lado))
    if not por_t:
        return None
    longe = lambda x: min(abs(x - t), segundos - abs(x - t))
    v = np.array(por_t[min(por_t, key=longe)])
    return v * np.array([-1, 1, 1, 1, 1, 1.]) if lado == 'left' else v


def pinca(gesto, lado, grossura):
    """Quanto a mão fecha para o polegar e o indicador segurarem algo desta grossura, onde fica o meio entre as pontas deles e
    onde fica a base do indicador, vistos da palma. É a média de quem faz o gesto; None sem medida."""
    maos = [DEDOS[quem, lado] for quem in sorted(QUEM.get((gesto, lado), ()))]
    if not maos:
        return None
    fecha = []
    for niveis, pontas in maos:
        vao = np.linalg.norm(pontas[:, 4] - pontas[:, 0], axis=1) - 2 * POLPA
        junto = int(np.argmin(vao))      # daí para trás a mão abre
        fecha.append(np.interp(grossura, vao[junto::-1], niveis[junto::-1]))
    f = float(np.mean(fecha))
    indicador, polegar, base = np.mean([[[np.interp(f, niveis, p[:, d, k]) for k in range(3)] for d in (0, 4, 5)] for niveis, p in maos], 0)
    return f, (indicador + polegar) / 2, base


def cantos(gesto, lado, fecha):
    """O lado do mindinho, o punho e as pontas dos cinco dedos de quem faz o gesto, com a mão fechada assim."""
    pontas = [[np.interp(fecha, niveis, p[:, d, k]) - (DEDO if k == 1 else 0) for k in range(3)]
              for niveis, p in (DEDOS[quem, lado] for quem in sorted(QUEM.get((gesto, lado), ()))) for d in range(5)]
    return np.vstack([CANTOS[[0, 2]]] + pontas) if pontas else CANTOS


def pousa(gesto, lado, R, normal, folga):
    """Quanto a mão fecha para o dedo mais baixo encostar na superfície que está a folga da palma."""
    valores = []
    for quem in sorted(QUEM.get((gesto, lado), ())):
        niveis, pontas = DEDOS[quem, lado]
        alto = (pontas[:, :4] @ (R.T @ normal)).min(1) + folga - DEDO
        ate = int(np.argmin(alto)) + 1      # daí em diante o dedo já volta para a palma
        valores.append(np.interp(0, -alto[:ate], niveis[:ate]))
    return float(np.mean(valores)) if valores else None


def abraca(gesto, lado, meio, raio, eixo):
    """Quanto a mão fecha para o primeiro dedo encostar numa peça redonda. meio é o centro dela visto da palma, e eixo, o do
    cilindro; None para uma bola."""
    valores = []
    for quem in sorted(QUEM.get((gesto, lado), ())):
        niveis, pontas = DEDOS[quem, lado]
        d = pontas[:, :4] - meio
        if eixo is not None:
            d = d - (d @ np.array(eixo, float))[..., None] * np.array(eixo, float)
        folga = np.sqrt((d * d).sum(2)).min(1) - raio - DEDO
        ate = int(np.argmin(folga)) + 1
        valores.append(np.interp(0, -folga[:ate], niveis[:ate]))
    return float(np.mean(valores)) if valores else None


def gira(w):
    """Matriz de rotação do vetor w, em radianos."""
    a = math.sqrt(w[0] * w[0] + w[1] * w[1] + w[2] * w[2])
    if a < 1e-9:
        return np.eye(3)
    x, y, z = w[0] / a, w[1] / a, w[2] / a
    K = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
    return np.eye(3) + math.sin(a) * K + (1 - math.cos(a)) * K @ K


def vetor(R):
    """Vetor de rotação da matriz R, em radianos."""
    a = math.acos(max(-1., min(1., (R[0, 0] + R[1, 1] + R[2, 2] - 1) / 2)))
    if a < 1e-6:
        return np.zeros(3)
    if a > math.pi - 1e-3:
        i = int(np.argmax(np.diag(R)))
        return (R[:, i] + np.eye(3)[:, i]) / math.sqrt(2 * (1 + R[i, i])) * a
    return np.array([R[2, 1] - R[1, 2], R[0, 2] - R[2, 0], R[1, 0] - R[0, 1]]) * a / (2 * math.sin(a))


def _vez(a, b):
    return np.array([a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]])


def separa(R, eixo):
    """Inclinação em dois eixos e giro de R em torno de eixo, em graus."""
    novo = R @ eixo
    c = _vez(eixo, novo)
    s, k = math.sqrt(c @ c), float(eixo @ novo)
    inclina = c / s * math.atan2(s, k) if s > 1e-9 else np.zeros(3)
    lado = _vez(eixo, np.array([0, 1., 0]) if abs(eixo[1]) < .9 else np.array([1., 0, 0]))
    lado /= math.sqrt(lado @ lado)
    vira = gira(-inclina) @ (R @ lado)
    giro = math.atan2(float(_vez(lado, vira) @ eixo), float(lado @ vira))
    return math.degrees(inclina @ lado), math.degrees(inclina @ _vez(eixo, lado)), math.degrees(giro)


def angulos(R, palma, C, abre=0.):
    """Flexão, desvio ulnar, pronação e dobra do cotovelo de cada corpo, com a mão em R e a palma no lugar dado.
    abre: quantos graus o cotovelo sobe para fora, em volta da linha do ombro ao punho."""
    S, a, b, larg = C[:, :3], C[:, 3], C[:, 4], C[:, 5]
    d = palma + larg[:, None] * (R[:, 1] * FUNDO - R[:, 2] * FRENTE) - S
    dist = np.sqrt((d * d).sum(1))
    u = d / dist[:, None]
    longe = np.maximum(0, dist - (a + b) * .975)
    dist = np.minimum(np.maximum(dist, np.abs(a - b) + .01), a + b - .005)
    # O mesmo cotovelo de CraftPose.Reach.
    alto = np.minimum(np.maximum((d[:, 1] + .15) / .4, 0), 1)
    polo = np.stack([np.full(len(a), .5), -.8 + .45 * alto, -.35 + .35 * alto], 1)
    ao_longo = (a * a + dist * dist - b * b) / (2 * dist)
    fora = np.sqrt(np.maximum(0, a * a - ao_longo ** 2))
    p = polo - u * (polo * u).sum(1)[:, None]
    p /= np.sqrt((p * p).sum(1))[:, None]
    if abre:
        p = p * math.cos(math.radians(abre)) + (u[:, [1, 2, 0]] * p[:, [2, 0, 1]] - u[:, [2, 0, 1]] * p[:, [1, 2, 0]]) * math.sin(math.radians(abre))
    sobe = -u * ao_longo[:, None] - p * fora[:, None]      # do cotovelo ao ombro
    f = u * dist[:, None] + sobe
    f /= np.sqrt((f * f).sum(1))[:, None]
    r = -R[:, 0]
    frente = f @ R[:, 2]
    flex, ulnar = np.degrees(np.arctan2(f @ R[:, 1], frente)), np.degrees(np.arctan2(f @ r, frente))
    no_f = (sobe * f).sum(1)
    cima = sobe - f * no_f[:, None]
    polegar = r - f * (f @ r)[:, None]
    vez = cima[:, [1, 2, 0]] * polegar[:, [2, 0, 1]] - cima[:, [2, 0, 1]] * polegar[:, [1, 2, 0]]
    pron = np.degrees(np.arctan2((vez * f).sum(1), (cima * polegar).sum(1)))
    return flex, ulnar, pron, np.degrees(np.arccos(np.clip(no_f / a, -1, 1))), longe


def _passa(v, de, ate, peso):
    return (np.maximum(0, v - ate) + np.maximum(0, de - v)) / peso


def desconforto(flex, ulnar, pron, cotovelo, longe):
    solto = np.minimum(np.maximum((170 - cotovelo) / 50, .15), 1)      # com o braço esticado o ombro ajuda a girar
    return np.concatenate([(flex + 12) / 34, _passa(flex, -42, 28, 6), (ulnar - 4) / 17, _passa(ulnar, -10, 20, 4),
                           (pron - 25) / 60 * solto, _passa(pron, -55, 65, 8) * solto, longe * 100 / 3]) / math.sqrt(len(flex))


def _desce(custo, passo_de, X, n=3):
    """Levenberg-Marquardt em n ângulos. passo_de(X, w) aplica o passo w."""
    r = custo(X)
    e, lam = float(r @ r), 1e-2
    for _ in range(40):
        J = np.stack([(custo(passo_de(X, d)) - r) / 1e-4 for d in np.eye(n) * 1e-4], 1)
        H, g = J.T @ J, J.T @ r
        p = -np.linalg.solve(H + lam * np.eye(n) * (np.trace(H) / n + 1e-6), g)
        maior = math.sqrt(p @ p)
        if maior > .35:
            p *= .35 / maior
        Xn = passo_de(X, p)
        rn = custo(Xn)
        en = float(rn @ rn)
        if en < e:
            fim = e - en < 1e-6 * e
            X, r, e, lam = Xn, rn, en, max(lam * .3, 1e-6)
            if fim:
                break
        else:
            lam *= 5
            if lam > 1e6:
                break
    return X, e


def _melhor(custo, passo_de, partidas, quantas, n=3):
    """Desce a partir das melhores partidas e fica com o menor custo."""
    def valor(X):
        r = custo(X)
        return float(r @ r)
    return min((_desce(custo, passo_de, X, n) for X in sorted(partidas, key=valor)[:quantas]), key=lambda x: x[1])[0]


class Pegada:
    """Lugar da ferramenta na mão, o mesmo no gesto inteiro. eixo está no quadro da ferramenta."""

    def __init__(self, lugar, G, ponta, folga, eixo=(0, 0, 1), fecha=None):
        self.lugar, self.G0, self.G, self.ponta, self.folga, self.eixo = np.array(lugar, float), G, G.copy(), np.array(ponta, float), folga, np.array(eixo, float)
        self.fecha = fecha      # quanto a mão fecha, quando é a ferramenta que diz


class Chave:
    """Uma mão num instante. T é o giro do que ela segura, ou da própria mão; contato é o ponto que não sai do lugar."""

    def __init__(self, t, contato, T, fecha, folga, eixo, braco=(0, 0, 0), pegada=None):
        self.t, self.contato, self.T0, self.T, self.fecha = t, np.array(contato, float), T, T.copy(), fecha
        self.folga, self.eixo, self.braco, self.pegada = folga, np.array(eixo, float), np.array(braco, float), pegada
        self.abre = self.prefere = 0.      # cotovelo: graus de agora e os que o gesto pede
        self.plano, self.corpos, self.cantos = None, None, CANTOS
        self.sobre = self.em_volta = None      # (normal, folga) da superfície onde a mão pousa; (meio, raio, eixo) da peça que ela abraça

    def mao(self, T, G=None):
        """Giro da mão e centro da palma."""
        if self.pegada is None:
            return T, self.contato - T @ self.braco
        G = self.pegada.G if G is None else G
        R = T @ G.T
        return R, self.contato - R @ self.pegada.lugar - T @ self.pegada.ponta

    def cabo(self):
        """Direção do cabo da ferramenta e o ponto dele que a mão fecha."""
        R, palma = self.mao(self.T)
        return self.T @ self.pegada.eixo, palma + R @ self.pegada.lugar

    def conforto(self, T, G=None, abre=None):
        R, palma = self.mao(T, G)
        r = desconforto(*angulos(R, palma, self.corpos, self.abre if abre is None else abre))
        if self.plano is None:
            return r
        normal, altura = self.plano
        fundo = altura - (palma @ normal + self.cantos @ (R.T @ normal))
        return np.concatenate([r, np.maximum(0, fundo) * 100 / .8])

    def custo(self, X, vizinhas):
        T, abre = X
        x, y, z = separa(self.T0.T @ T, self.eixo)
        r = [self.conforto(T, None, abre), np.array([x / self.folga[0], y / self.folga[0], z / self.folga[1], (abre - self.prefere) / COTOVELO[0], _passa(abre, *COTOVELO[1:], 8)])]
        for v, sigma in vizinhas:      # a correção muda devagar de uma chave para a outra
            r += [np.degrees(vetor((v.T @ v.T0.T).T @ (T @ self.T0.T))) / sigma, np.array([(abre - v.abre) / (sigma * .8)])]
        return np.concatenate(r)

    def resolve(self, vizinhas, partidas, n):
        def custo(X):
            return self.custo(X, vizinhas)
        self.T, self.abre = _melhor(custo, lambda X, w: (X[0] @ gira(w), X[1] + w[3] * 57.3), partidas, n, 4)


def _acerta_pegada(p, chaves):
    raiz = math.sqrt(len(chaves))

    def custo(G):
        x, y, z = separa((G @ p.G0.T).T, p.G0 @ p.eixo)
        return np.concatenate([c.conforto(c.T, G) / raiz for c in chaves] + [np.array([x / p.folga[0], y / p.folga[0], z / p.folga[1]])])
    eixo = p.G0 @ p.eixo
    partidas = [p.G] + [gira(eixo * math.radians(a)) @ p.G0 for a in (0, -120, -80, -40, 40, 80, 120)]
    p.G = _melhor(custo, lambda G, w: gira(w) @ G, partidas, 3)


def resolve(gesto, lado, segundos, chaves, plano=None):
    """Ajeita as chaves de uma mão, em laço. Sem medida do braço, ficam como foram escritas."""
    if not chaves or corpos(gesto, lado, 0, segundos) is None:
        return
    for c in chaves:
        c.corpos, c.abre = corpos(gesto, lado, c.t, segundos), c.prefere
        if plano and not c.plano and not c.sobre and c.contato @ plano[0] > plano[1] - .012:      # abaixo da mesa a mão está fora dela
            c.plano = plano
    n = len(chaves)
    pegadas = {id(c.pegada): c.pegada for c in chaves if c.pegada}.values()

    def ao_lado(i):
        fora = []
        for j in {(i - 1) % n, (i + 1) % n} - {i}:
            dt = abs(chaves[j].t - chaves[i].t)
            fora.append((chaves[j], 9 + 70 * min(dt, segundos - dt)))
        return fora
    leque = [np.zeros(3)] + [np.radians(a) * v for v in np.eye(3) for a in (-60, -30, 30, 60)]
    for p in pegadas:
        _acerta_pegada(p, [c for c in chaves if c.pegada is p])
    for c in chaves:
        c.resolve([], [(c.T0 @ gira(w), c.prefere) for w in leque], 4)
    for volta in range(6):
        for p in pegadas:
            _acerta_pegada(p, [c for c in chaves if c.pegada is p])
        for i in (range(n) if volta % 2 == 0 else reversed(range(n))):
            viz = ao_lado(i)
            chaves[i].resolve(viz, [(chaves[i].T, chaves[i].abre)] + [((v.T @ v.T0.T) @ chaves[i].T0, v.abre) for v, _ in viz], 1 if volta else 2)
    for c in chaves:
        if c.sobre:
            c.fecha = pousa(gesto, lado, c.T, *c.sobre)
        if c.em_volta:
            c.fecha = abraca(gesto, lado, *c.em_volta)
