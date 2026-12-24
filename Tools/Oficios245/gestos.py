"""Gestos de ofício (spec 245). python gestos.py escreve Resources/Oficios/gestos.json.

Cada função é um ciclo com começo, trabalho e pausa. As medidas partem do ponto de trabalho do posto (lista POSTOS):
altura 0 é a superfície onde se trabalha. Conferir com o banco de prova antes de abrir no Unity.
"""
import json
import math
import os

import numpy as np

from base import Gesto, euler, un

GESTOS = {}


def gesto(f):
    g = f()
    GESTOS[g.id] = g
    return f


def escreve(g, de, ate, linhas, R=np.eye(3), o=(0, 0, 0), altura=.0215, rumo=(-.42, -.82, .38), passo=.17):
    """Lápis percorrendo linhas (x0, x1, z) sobre uma folha de giro R e origem o."""
    n = max(2, int((ate - de) / passo))
    for i in range(n + 1):
        u = i / n * len(linhas)
        k = min(int(u), len(linhas) - 1)
        x0, x1, z = linhas[k]
        p = np.array([x0 + (x1 - x0) * min(1, (u - k) * 1.12), altura + (.012 if u - k > .93 else 0), z + (.006 if i % 2 else -.004)])
        g.ponta('Lapis', de + (ate - de) * i / n, np.array(o) + R @ p, R @ un(rumo), R @ np.array([.55, .75, .15]), .55)


# ---------------------------------------------------------------------------------------------------------------- cais
@gesto
def anota_de_pe():
    """Artur: prancheta na mão esquerda, três linhas, e confere a baía."""
    g = Gesto('anota_de_pe', 9)
    R = euler(-28, 6, 0)

    def folha(t, y=0, z=0):
        o = np.array([-.03, y, z])
        g.mao('left', t, o + R @ np.array([-.055, -.008, .045]), (-.62, .10, .78), (.10, -.95, .30), .22)
        return o
    for t in (0, 3.9):
        folha(t)
    folha(5.0, -.05, -.01), folha(6.2, -.05, -.01), folha(7.0)
    g.peca('Prancheta', 'work', [(t, (-.03, y, z), (-28, 6, 0)) for t, y, z in ((0, 0, 0), (3.9, 0, 0), (5.0, -.05, -.01), (6.2, -.05, -.01), (7.0, 0, 0))])
    o = np.array([-.03, 0, 0])
    escreve(g, .3, 3.7, ((-.06, .06, .115), (-.06, .06, .080), (-.06, .02, .045)), R, o, .0105)
    g.mao('right', 5.0, (.17, -.10, -.02), (-.35, .1, .9), (.75, .6, 0), .55).mao('right', 6.2, (.17, -.10, -.02), (-.35, .1, .9), (.75, .6, 0), .55)
    escreve(g, 7.2, 8.6, ((-.06, .05, .010),), R, o, .0105)
    g.usa('Lapis').tronco(0, inclina=5).tronco(3.9, inclina=5).tronco(5.0, inclina=0, torce=10).tronco(6.2, torce=12).tronco(7.2, inclina=5)
    g.olha(0, -.03, 0, .06).olha(3.9, -.03, 0, .06).olha(5.0, 2.2, .35, 4).olha(6.2, 2.4, .35, 4).olha(7.1, -.03, 0, .02)
    return g


@gesto
def pesa_carga():
    """Lídia: põe o saco no prato da balança, lê o peso e anota no caderno."""
    g = Gesto('pesa_carga', 10)
    prato, mesa = (.17, .165, .05), (-.24, .0, .03)
    nuca = np.array([0, .150, -.015])

    def saco(t, p, f=(-.35, -.45, .8), b=(.25, .85, .45)):
        g.mao('right', t, np.array(p) + nuca, f, b, .78)
        return (t, p, (0, 0, 0))
    k = [saco(0, mesa), saco(.5, mesa), saco(1.2, (-.10, .24, -.05)), saco(1.9, (.17, .25, .04)), saco(2.3, prato), saco(2.6, prato)]
    g.mao('right', 3.1, (.10, .16, -.12), (-.3, .1, .9), (.6, .75, 0), .4)
    escreve(g, 3.9, 6.3, ((-.115, -.02, .045), (-.115, -.02, .015), (-.115, -.05, -.015)), o=(0, 0, -.03))
    g.mao('right', 6.9, (.12, .20, -.06), (-.2, 0, .95), (.5, .8, 0), .4)
    k += [saco(7.5, prato), saco(7.8, prato), saco(8.5, (.0, .27, -.03)), saco(9.4, mesa)]
    g.peca('Saco', 'work', k).peca('Balanca', 'work', [(0, (.17, 0, .05), (0, 0, 0))]).peca('Caderno', 'work', [(0, (-.03, 0, -.02), (0, 0, 0))], .8)
    g.usa('Lapis', de=3.4, ate=6.7)
    g.mao('left', 0, (-.20, .012, -.13), (-.25, -.1, 1), (0, 1, 0), .15).mao('left', 3.6, (-.16, .024, -.07), (-.2, -.1, 1), (0, 1, 0), .1)
    g.mao('left', 6.4, (-.16, .024, -.07), (-.2, -.1, 1), (0, 1, 0), .1)
    g.solta(2.3, 'poeira', 3, prato).solta(9.4, 'poeira', 5, mesa)
    g.tronco(0, inclina=16, torce=-14).tronco(1.2, inclina=6).tronco(2.3, inclina=10, torce=12).tronco(3.1, inclina=8).tronco(3.9, inclina=16).tronco(6.3, inclina=16).tronco(7.5, inclina=10, torce=12).tronco(8.5, inclina=6)
    g.olha(0, -.27, .05, 0).olha(1.2, .0, .2, 0).olha(2.3, .17, .1, .05).olha(3.2, .17, .06, -.03).olha(3.9, -.05, 0, 0).olha(6.3, -.05, 0, 0).olha(7.2, .17, .1, 0).olha(8.5, -.1, .1, 0)
    return g


@gesto
def limpa_peixe():
    """André: escama do rabo para a cabeça, corta e enxágua a faca."""
    g = Gesto('limpa_peixe', 7.2)
    g.peca('Peixe', 'work', [(0, (0, 0, 0), (0, -90, 0)), (4.2, (0, 0, 0), (0, -90, 0)), (4.6, (0, .012, 0), (0, -84, 0)), (5.0, (0, 0, 0), (0, -90, 0))], 1.25)
    g.peca('Bacia', 'work', [(0, (.33, 0, .10), (0, 0, 0))], .85)
    g.mao('left', 0, (-.115, .052, -.015), (-.45, -.18, .85), (.1, .97, .15), .5).mao('left', 4.1, (-.115, .052, -.015), (-.45, -.18, .85), (.1, .97, .15), .5)
    g.mao('left', 4.6, (-.115, .066, -.015), (-.45, -.18, .85), (.1, .97, .15), .5).mao('left', 5.0, (-.115, .052, -.015), (-.45, -.18, .85), (.1, .97, .15), .5)
    rumo, d = (-.55, -.18, .8), (.35, .9, 0)
    for i in range(4):
        t = .2 + i * .62
        g.ponta('Faca', t, (.115, .062, .01), rumo, d).ponta('Faca', t + .28, (-.03, .066, .01), rumo, d).ponta('Faca', t + .42, (-.02, .11, 0), rumo, d)
        g.solta(t + .16, 'escama', 7, (.04, .07, 0))
    g.ponta('Faca', 3.0, (-.045, .066, .0), (-.35, -.5, .8), d).ponta('Faca', 3.9, (.10, .050, -.01), (-.35, -.42, .8), d).solta(3.4, 'gota', 5, (.03, .06, 0))
    g.ponta('Faca', 5.3, (.31, .15, .10), (.05, -.45, .9), d).ponta('Faca', 5.6, (.35, .06, .12), (.0, -.6, .8), d).ponta('Faca', 5.85, (.30, .07, .10), (.0, -.6, .8), d).ponta('Faca', 6.1, (.35, .06, .12), (.0, -.6, .8), d)
    g.solta(5.6, 'gota', 9, (.33, .07, .10)).solta(6.1, 'gota', 7, (.33, .07, .10)).ponta('Faca', 6.6, (.20, .16, .02), (-.3, -.2, .9), d)
    g.usa('Faca').tronco(0, inclina=14).tronco(4.4, inclina=16).tronco(5.6, inclina=12, torce=14).tronco(6.6, inclina=10)
    g.olha(0, .02, .03, 0).olha(4.6, .02, .03, 0).olha(5.5, .30, .05, .1).olha(6.3, .30, .05, .1)
    return g


@gesto
def conserta_motor():
    """Raul: aperta com a chave, o motor cospe faísca e fumaça, e ele olha o resultado."""
    g = Gesto('conserta_motor', 8)
    g.mao('left', 0, (-.115, .07, -.03), (.35, .75, .5), (-.35, .45, -.8), .25).mao('left', 5.2, (-.115, .07, -.03), (.35, .75, .5), (-.35, .45, -.8), .25)
    g.mao('left', 6.0, (-.20, .02, -.13), (.2, .5, .8), (-.6, .7, -.2), .2).mao('left', 7.0, (-.20, .02, -.13), (.2, .5, .8), (-.6, .7, -.2), .2)

    def chave(t, a, z=-.02):
        a = math.radians(a)
        g.ponta('Chave', t, (.05, .02, z), (-math.sin(a), math.cos(a), .32), (.35, .25, -1), .8)
    for i in range(4):
        t = .3 + i * 1.1
        chave(t, 62), chave(t + .55, 8), chave(t + .68, 8, -.055), chave(t + .95, 62, -.055)
    g.solta(1.9, 'faisca', 6, (.04, .03, -.03)).solta(4.1, 'faisca', 12, (.04, .03, -.03)).solta(4.5, 'fumaca', 6, (0, .16, 0)).solta(4.8, 'fumaca', 4, (0, .16, 0))
    g.mao('right', 5.4, (.22, -.14, -.22), (-.2, .2, .95), (.9, .4, 0), .8).mao('right', 6.8, (.22, -.12, -.22), (-.2, .2, .95), (.9, .4, 0), .8)
    g.usa('Chave').tronco(0, inclina=8, torce=-4).tronco(4.4, inclina=9, torce=-4).tronco(5.1, z=-.03, inclina=-5).tronco(6.6, z=-.02, inclina=-1, torce=6)
    g.olha(0, .04, 0, 0).olha(4.6, .04, 0, 0).olha(5.4, 0, .12, 0).olha(6.8, .0, .08, 0)
    return g


@gesto
def remenda_rede():
    """Rosa, sentada: passa a agulha pela malha, puxa o fio e aperta o nó."""
    g = Gesto('remenda_rede', 7.5, 'senta')
    g.mao('left', 0, (-.10, .01, -.03), (.45, .25, .85), (-.75, .55, -.2), .6).mao('left', 5.2, (-.10, .01, -.03), (.45, .25, .85), (-.75, .55, -.2), .6)
    g.mao('left', 5.8, (-.13, .02, -.07), (.45, .25, .85), (-.75, .55, -.2), .7).mao('left', 6.4, (-.10, -.05, -.03), (.45, .25, .85), (-.75, .55, -.2), .5)
    for i in range(3):
        t = .2 + i * 1.7
        x = -.02 + .035 * i
        g.ponta('Agulha_Rede', t, (x, .02, -.04), (-.75, .05, .65), (.3, .9, 0), .62).ponta('Agulha_Rede', t + .35, (x - .05, .03, .035), (-.75, .05, .65), (.3, .9, 0), .62)
        g.ponta('Agulha_Rede', t + .75, (x + .06, .05, -.03), (-.7, .25, .65), (.3, .9, 0), .62).ponta('Agulha_Rede', t + 1.15, (x + .19, .16, -.12), (-.6, .45, .6), (.4, .8, 0), .62)
    g.ponta('Agulha_Rede', 5.8, (.20, .12, -.16), (-.6, .4, .6), (.4, .8, 0), .62).ponta('Agulha_Rede', 6.8, (.08, .0, -.08), (-.7, .1, .65), (.3, .9, 0), .62)
    g.usa('Agulha_Rede').tronco(0, inclina=5).tronco(5.2, inclina=5).tronco(5.8, inclina=1).tronco(6.8, inclina=4)
    g.olha(0, -.03, 0, 0).olha(5.4, .02, 0, 0).olha(6.3, -.2, -.1, .1)
    return g


def _caixa_vai_e_volta(g, a, b, t0, volta):
    """Pega em a, gira o corpo e pousa em b. a e b são (x, y, z, giro) no chão do posto."""
    alto_a, alto_b = (a[0] * .62, .80, a[2] * .72, a[3] * .7), (b[0] * .62, .80, b[2] * .72, b[3] * .7)
    return [(t0, *a, 1), (t0 + .35, *a, 1), (t0 + 1.25, *alto_a, 1), (t0 + 2.15, *alto_b, 1), (t0 + 3.1, *b, 1), (t0 + 3.4, *b, 1)]


@gesto
def move_carga():
    """Nuno: pega a caixa do estrado, gira e pousa na pilha do lado; respira e volta com ela."""
    g = Gesto('move_carga', 13)
    a, b = (-.34, .39, .48, -34), (.34, .39, .48, 34)
    k = _caixa_vai_e_volta(g, a, b, .5, 0)
    k += _caixa_vai_e_volta(g, b, a, 7.0, 0)
    g.carrega(k)
    g.solta(3.6, 'poeira', 14, (.34, .40, .48)).solta(3.65, 'poeira', 8, (.48, .40, .38)).solta(10.1, 'poeira', 7, (-.34, .40, .48))
    # descanso: mão na testa e mão na cintura
    g.mao('right', 4.9, (.10, 1.50, .17), (-.95, .15, -.1), (0, .35, .9), .2).mao('right', 5.5, (-.04, 1.50, .17), (-.95, .15, -.1), (0, .35, .9), .2)
    g.mao('left', 4.9, (-.21, .98, .05), (-.3, -.75, .55), (.85, .1, -.3), .35).mao('left', 5.8, (-.21, .98, .05), (-.3, -.75, .55), (.85, .1, -.3), .35)
    g.maos(11.6, (.26, .86, .16), (-.1, -.8, .5), (.95, 0, .1), .3).maos(12.3, (.26, .86, .16), (-.1, -.8, .5), (.95, 0, .1), .3)
    baixo = dict(y=-.29, z=-.07, inclina=40)
    for t, x in ((.5, -1), (.85, -1), (3.6, 1), (3.9, 1), (7.0, 1), (7.35, 1), (10.1, -1), (10.4, -1)):
        g.tronco(t, x=x * .10, torce=x * 34, **baixo)
    g.tronco(1.75, y=-.03, inclina=4, torce=-20).tronco(2.65, y=-.03, inclina=4, torce=20).tronco(5.2, inclina=-4).tronco(6.0, inclina=-2)
    g.tronco(8.25, y=-.03, inclina=4, torce=20).tronco(9.15, y=-.03, inclina=4, torce=-20).tronco(11.8, inclina=0)
    g.olha(.5, *a[:3]).olha(1.7, -.2, .9, .7).olha(2.7, .3, .5, .7).olha(3.6, *b[:3]).olha(5.2, .6, 1.4, 3).olha(6.2, .5, 1.0, 2).olha(7.0, *b[:3]).olha(8.3, .2, .9, .7).olha(9.4, -.3, .4, .7).olha(10.1, *a[:3]).olha(11.8, -.8, 1.2, 3)
    return g


def _confere_caixa(id, leva='', para=''):
    """Caio: agacha, tira um saco da caixa, sopesa, guarda e ajeita a caixa."""
    g = Gesto(id, 8.6)
    caixa = (0, 0, .49)
    dentro, alto = np.array([.06, .15, .47]), np.array([.05, .60, .32])
    g.peca('Caixa', 'work', [(0, caixa, (0, 0, 0)), (6.3, caixa, (0, 0, 0)), (6.7, (.03, 0, .50), (0, 7, 0)), (7.2, caixa, (0, 0, 0))])
    g.peca('Saco', 'work', [(0, dentro, (0, 0, 0)), (1.3, dentro, (0, 0, 0)), (2.3, alto, (0, 20, 0)), (2.7, alto + [0, -.05, 0], (0, 20, 0)), (3.1, alto + [0, .02, 0], (0, 0, 0)), (3.5, alto + [0, -.03, 0], (0, 0, 0)), (4.7, dentro, (0, 0, 0))], .8)
    nuca = np.array([0, .122, -.012])
    for t, p in ((.9, dentro), (1.3, dentro), (2.3, alto), (2.7, alto + [0, -.05, 0]), (3.1, alto + [0, .02, 0]), (3.5, alto + [0, -.03, 0]), (4.7, dentro), (5.0, dentro)):
        g.mao('right', t, p + nuca, (-.25, -.65, .7), (.2, .72, .65), .8)
    g.mao('left', 1.0, (-.205, .245, .41), (.05, -.55, .85), (.35, .8, .4), .5).mao('left', 1.5, (-.205, .245, .41), (.05, -.55, .85), (.35, .8, .4), .5)
    for t, dy in ((2.3, 0), (2.7, -.05), (3.1, .02), (3.5, -.03)):
        g.mao('left', t, alto + [-.055, .035 + dy, .0], (-.5, -.05, .85), (.55, -.8, .1), .3)
    for t, x, g_ in ((5.7, 0, 0), (6.3, 0, 0), (6.7, .03, 7), (7.2, 0, 0)):
        R = euler(0, g_, 0)
        for lado, k in (('right', 1), ('left', -1)):
            if lado == 'left' or t > 5.6:
                g.m[lado].append((t, [*(np.array([x, .15, .49]) + R @ np.array([k * .222, 0, -.03])), *un(R @ np.array([-.05 * k, -.35, 1])), *un(R @ np.array([k, .1, .1])), .3]))
    g.solta(6.5, 'poeira', 9, (.1, .02, .45)).solta(7.1, 'poeira', 7, (-.1, .02, .45))
    g.maos(8.0, (.25, .54, .20), (-.1, -.8, .5), (.95, 0, .1), .25)
    for t in (.9, 1.3, 4.7, 5.2, 5.8, 7.2):
        g.tronco(t, y=-.36, z=-.08, inclina=44)
    g.tronco(2.4, y=-.04, inclina=6).tronco(3.6, y=-.04, inclina=6).tronco(8.1, y=0, inclina=0)
    g.olha(0, .4, 1.2, 3).olha(.8, .05, .15, .5).olha(1.4, .05, .15, .5).olha(2.4, *(alto + [0, .1, 0])).olha(3.6, *(alto + [0, .1, 0])).olha(4.6, .05, .15, .5).olha(7.2, 0, .1, .5).olha(8.1, .4, 1.2, 3)
    g.leva, g.para = leva, para
    return g


gesto(lambda: _confere_caixa('embarca_caixa', 'leva_caixa', 'vida_entrega'))
gesto(lambda: _confere_caixa('entrega_caixa'))


@gesto
def boia():
    """Vítor: o clipe de pesca fica; a boia dança na água e afunda quando o peixe belisca."""
    g = Gesto('boia', 11, 'clipe')
    k = [(0, 0), (.9, .025), (1.8, -.01), (2.7, .02), (3.6, -.01), (4.5, .02), (5.4, 0), (5.7, -.10), (6.0, .02), (6.3, -.12), (6.7, .03), (7.6, -.01), (8.5, .02), (9.4, -.01), (10.3, .02)]
    g.peca('Boia', 'work', [(t, (.02 * math.sin(t * .9), y, .03 * math.cos(t * .7)), (6 * math.sin(t * 2.1), 0, 7 * math.cos(t * 1.7))) for t, y in k])
    g.solta(5.65, 'respingo', 9, (0, .03, 0)).solta(6.25, 'respingo', 14, (0, .03, 0))
    return g


# ------------------------------------------------------------------------------------------------------------- caminho
def _leva(id, peca, larg, alca, y, z, escala=1):
    g = Gesto(id, 1)
    return g.carrega([(0, 0, y, z, 0, 1)], peca, larg, alca, escala)


gesto(lambda: _leva('leva_caixa', 'Caixa', .222, .10, .02, .36))
gesto(lambda: _leva('leva_cesto', 'Cesto_Pao', .185, .12, .06, .32))


@gesto
def leva_maleta():
    g = Gesto('leva_maleta', 1)
    g.mao('right', 0, (.255, -.115, .04), (.04, -1, .12), (1, .05, 0), .95)
    return g.peca('Maleta', 'work', [(0, (.232, -.385, .04), (0, 90, 0))])


# -------------------------------------------------------------------------------------------- largo, padaria e salão
@gesto
def anota_pedido():
    """Rita: escreve no caderno do balcão, escuta o pai e risca o que já saiu."""
    g = Gesto('anota_pedido', 9)
    g.peca('Caderno', 'work', [(0, (0, 0, 0), (0, 0, 0))])
    g.mao('left', 0, (-.115, .024, -.055), (-.25, -.08, 1), (0, 1, 0), .1).mao('left', 6.6, (-.115, .024, -.055), (-.25, -.08, 1), (0, 1, 0), .1)
    g.mao('left', 7.0, (-.06, .030, .02), (-.25, -.10, 1), (0, 1, 0), .1).mao('left', 7.5, (-.06, .030, -.03), (-.25, -.10, 1), (0, 1, 0), .1)
    escreve(g, .2, 3.4, ((.02, .115, .055), (.02, .115, .028), (.02, .08, .001)))
    g.mao('right', 4.2, (.13, .12, -.10), (-.3, .15, .95), (.7, .7, 0), .55).mao('right', 5.6, (.13, .13, -.10), (-.3, .15, .95), (.7, .7, 0), .55)
    escreve(g, 6.3, 8.4, ((.02, .115, -.026), (.02, .10, -.053)))
    g.usa('Lapis').tronco(0, inclina=12).tronco(3.5, inclina=12).tronco(4.4, inclina=2).tronco(5.6, inclina=3).tronco(6.3, inclina=12)
    g.olha(0, .06, 0, .02).olha(3.5, .06, 0, .02).olha(4.4, -.15, .62, 1.3).olha(5.5, -.15, .60, 1.3).olha(6.3, .04, 0, 0)
    return g


@gesto
def amassa():
    """Joana: três empurrões, dobra a massa, pega farinha no avental, polvilha e recomeça."""
    g = Gesto('amassa', 8)
    E = 1.25
    g.peca('Farinha', 'work', [(0, (0, .002, 0), (0, 0, 0))], 1.25)
    bola = [(0, (0, 0, 0), (0, 0, 0)), (.05, (0, 0, 0), (0, 0, 0)), (4.35, (0, 0, -.02), (0, 0, 0)), (4.9, (0, 0, 0), (0, 0, 0)), (7.9, (0, 0, 0), (0, 0, 0))]
    longa = []
    for i in range(3):
        t = .5 + i * 1.05
        g.maos(t, (.065, .165, -.075), (-.2, .30, 1), (.05, 1, -.3), .3).maos(t + .42, (.070, .118, .075), (-.2, .48, 1), (.05, 1, -.45), .15)
        g.maos(t + .78, (.070, .185, -.04), (-.2, .25, 1), (.05, 1, -.2), .3)
        g.tronco(t, z=.04, y=-.01, inclina=14).tronco(t + .42, z=.08, y=-.02, inclina=22)
        longa += [(t + .02, (0, 0, -.015), (0, 0, 0)), (t + .42, (0, 0, .035), (0, 0, 0))]
        g.solta(t + .40, 'farinha', 2, (0, .05, .08))
    longa += [(3.75, (0, 0, .0), (0, 0, 0)), (4.3, (0, .02, 0), (-24, 0, 0))]
    g.peca('Massa_Bola', 'work', bola, E, 4.28, .86).peca('Massa_Longa', 'work', longa, E, .86, 4.28)
    g.maos(3.75, (.085, .085, .105), (-.35, -.25, .9), (.3, .9, .3), .7).maos(4.3, (.080, .235, .03), (-.35, .1, .95), (.3, .95, -.1), .7).maos(4.72, (.065, .150, -.02), (-.2, .2, 1), (.05, 1, -.2), .3)
    g.tronco(3.75, z=.08, y=-.02, inclina=22).tronco(4.3, z=.05, y=-.01, inclina=14).tronco(4.72, z=.05, y=-.02, inclina=18)
    g.solta(4.68, 'farinha', 5, (0, .08, .06))
    g.mao('left', 5.4, (-.115, .105, -.02), (-.35, -.35, .9), (-.5, .85, 0), .3).mao('left', 7.2, (-.115, .105, -.02), (-.35, -.35, .9), (-.5, .85, 0), .3)
    g.mao('right', 5.4, (.17, -.09, -.27), (-.35, -.80, .25), (.85, -.2, .5), .35).mao('right', 5.75, (.16, -.13, -.28), (-.35, -.85, .2), (.85, -.2, .5), .85)
    for i, x in enumerate((.10, .03, -.03, .05)):
        g.mao('right', 6.2 + i * .22, (x, .21 + .02 * (i % 2), .02), (-.35, -.35, .85), (.1, .9, .35), .75 - .15 * i)
        g.solta(6.24 + i * .22, 'farinha', 4, (x - .01, .17, .05))
    g.tronco(5.6, z=.03, inclina=8, torce=8).tronco(6.4, z=.05, y=-.01, inclina=13, torce=2).tronco(7.3, z=.04, inclina=13)
    g.olha(0, 0, .05, .02).olha(4.7, 0, .05, .02).olha(5.5, .15, .1, -.3).olha(6.3, .02, .05, .02)
    g.leva, g.para = 'leva_cesto', 'vida_pao'
    return g


@gesto
def entrega_pao():
    """Joana na venda: tira pães do cesto, mostra e empilha."""
    g = Gesto('entrega_pao', 7)
    g.peca('Cesto_Pao', 'work', [(0, (.0, 0, .04), (0, 0, 0))])
    g.mao('left', 0, (-.180, .15, .02), (-.05, -.35, .9), (.95, .2, .1), .45)
    for t, p, f in ((.4, (.07, .19, .02), .5), (.8, (.06, .175, .03), .7), (1.6, (.06, .34, -.08), .7), (2.6, (.03, .36, -.06), .7), (3.4, (.06, .20, .03), .7), (3.7, (.07, .20, .02), .4), (4.6, (.16, .06, -.13), .2), (6.2, (.16, .06, -.13), .2)):
        g.mao('right', t, p, (-.25, -.35, .9), (.25, .9, .3), f)
    g.solta(1.1, 'vapor', 3, (0, .2, .04)).solta(2.4, 'vapor', 2, (0, .22, .04)).solta(4.2, 'vapor', 2, (0, .2, .04))
    g.tronco(0, inclina=4).tronco(.8, inclina=12).tronco(1.7, inclina=3).tronco(3.5, inclina=11).tronco(4.7, inclina=2)
    g.olha(0, 0, .15, 0).olha(1, 0, .15, 0).olha(1.8, .0, .55, .9).olha(2.8, .0, .55, .9).olha(3.5, 0, .15, 0).olha(4.8, 0, .55, 1).olha(6.2, 0, .5, 1)
    return g


@gesto
def recolhe_ovos():
    """Dalva: agacha junto ao ninho, pega o ovo com cuidado e põe no cesto do braço."""
    g = Gesto('recolhe_ovos', 7.6)
    g.peca('Ninho', 'work', [(0, (.05, .28, .45), (0, 0, 0))])
    cesto = [(0, (-.17, .74, .24)), (.9, (-.23, .56, .33)), (2.2, (-.23, .56, .33)), (3.2, (-.15, .72, .26)), (4.6, (-.15, .72, .26)), (5.4, (-.23, .56, .33)), (6.4, (-.23, .56, .33)), (7.2, (-.17, .74, .24))]
    g.peca('Cesto', 'work', [(t, p, (0, 0, 0)) for t, p in cesto], .85)
    for t, p in cesto:
        g.mao('left', t, np.array(p) + [-.128, .075, .02], (.1, -.35, .93), (.95, .25, 0), .45)
    ninho = np.array([.05, .335, .43])
    for t0, dx in ((1.1, -.03), (5.6, .03)):
        p = ninho + [dx, .035, -.01]
        g.mao('right', t0, p + [0, .06, 0], (-.1, -.7, .7), (.1, .7, .7), .25).mao('right', t0 + .45, p, (-.1, -.7, .7), (.1, .7, .7), .62)
        g.mao('right', t0 + .7, p + [0, .02, 0], (-.1, -.7, .7), (.1, .7, .7), .62)
        g.solta(t0 + .45, 'palha', 6, tuple(ninho))
    olhar = (.06, 1.16, .30)
    g.mao('right', 2.7, olhar, (-.35, .65, .6), (.45, .4, -.8), .5).mao('right', 3.5, olhar, (-.35, .65, .6), (.45, .4, -.8), .5)
    dentro = np.array([-.13, .87, .25])
    g.mao('right', 4.1, dentro, (-.45, -.45, .75), (.2, .85, .4), .6).mao('right', 4.4, dentro, (-.45, -.45, .75), (.2, .85, .4), .2)
    g.mao('right', 6.75, (.02, .72, .32), (-.4, -.3, .85), (.3, .9, .2), .6).mao('right', 7.3, dentro + [0, .02, 0], (-.45, -.45, .75), (.2, .85, .4), .5).mao('right', .1, dentro + [.05, .05, 0], (-.45, -.35, .8), (.2, .85, .4), .2)
    g.peca('Ovo', 'right', [(0, (-.020, -.045, .045), (0, 0, 0))], 1.15, 1.55, 4.25).peca('Ovo', 'right', [(0, (-.020, -.045, .045), (0, 0, 0))], 1.15, 6.05, 7.4)
    g.tronco(.1, inclina=2)
    for t in (1.2, 1.9, 5.7, 6.35):
        g.tronco(t, y=-.27, z=-.04, inclina=44, torce=-12)
    g.tronco(2.8, y=-.01, inclina=3).tronco(4.5, inclina=5, torce=-4).tronco(7.2, y=-.01, inclina=4)
    g.olha(0, -.1, .7, .3).olha(1.1, *ninho).olha(1.9, *ninho).olha(2.8, *olhar).olha(3.6, *olhar).olha(4.2, *dentro).olha(5.5, *ninho).olha(6.3, *ninho).olha(7.2, *dentro)
    return g


@gesto
def arruma_banca():
    """Dalva à tarde: tira a fruta da caixa, lustra no pano e completa a pilha."""
    g = Gesto('arruma_banca', 8)
    caixa, pilha = (-.33, 0, .06), (.20, 0, .06)
    g.peca('Caixa', 'work', [(0, caixa, (0, 0, 0))], .72).peca('Pilha_Frutas', 'work', [(0, pilha, (0, 0, 0))], 1.15).peca('Pilha_Frutas', 'work', [(0, (.42, 0, .10), (0, 40, 0))], 1.05)
    f = (0, (-.012, -.048, .035), (0, 0, 0))
    for t0 in (0, 4):
        dx = .03 if t0 else 0
        g.mao('left', t0 + .5, (-.31 + dx, .175, .02), (-.1, -.7, .7), (.2, .7, .7), .3).mao('left', t0 + .9, (-.31 + dx, .150, .03), (-.1, -.7, .7), (.2, .7, .7), .6)
        g.mao('left', t0 + 1.6, (-.045, .24, -.09), (-.75, .1, .6), (.55, -.75, .2), .45).mao('left', t0 + 2.5, (-.045, .24, -.09), (-.75, .1, .6), (.55, -.75, .2), .45)
        for i in range(4):
            g.mao('right', t0 + 1.55 + i * .24, (.005 + (.022 if i % 2 else -.012), .325, -.085 + (.01 if i % 2 else -.01)), (-.6, -.15, .75), (.2, .95, .1), .45)
        g.mao('right', t0 + 2.75, (.17 + dx, .245, .055), (-.2, -.55, .8), (.1, .85, .5), .55).mao('right', t0 + 3.0, (.17 + dx, .240, .055), (-.2, -.55, .8), (.1, .85, .5), .25)
        g.mao('right', t0 + 3.7, (.18, .13, -.09), (-.3, -.1, .95), (.3, .95, 0), .3).mao('left', t0 + 3.3, (-.20, .14, -.08), (-.3, -.1, .95), (.3, .95, 0), .3)
        g.peca('Fruta', 'left', [(0, (.012, -.100, .035), (0, 0, 180))], 1, t0 + .9, t0 + 2.52).peca('Fruta', 'right', [(0, (-.012, -.100, .035), (0, 0, 0))], 1, t0 + 2.52, t0 + 2.98)
        g.tronco(t0 + .8, inclina=14, torce=-16).tronco(t0 + 1.7, inclina=3).tronco(t0 + 2.9, inclina=12, torce=10).tronco(t0 + 3.6, inclina=5)
        g.olha(t0 + .7, *caixa).olha(t0 + 1.7, -.02, .25, -.09).olha(t0 + 2.4, -.02, .25, -.09).olha(t0 + 2.9, *pilha)
    g.olha(3.7, .5, .6, 2).olha(7.6, -.4, .6, 2)
    return g


@gesto
def chuta_bola():
    """Tomás: chuta contra a parede do salão, a bola volta e ele amortece."""
    g = Gesto('chuta_bola', 3.6)
    raio, parede = .11, 2.45
    b = [(0, (.11, raio, .34), 0), (.62, (.11, raio, .34), 0), (.78, (.10, .20, .95), 160), (1.02, (.06, .42, parede - raio), 330), (1.40, (.04, .26, 1.60), 170), (1.66, (.06, raio, 1.12), 60), (1.86, (.08, .19, .86), 0), (2.10, (.10, raio, .56), -50), (2.40, (.11, raio, .34), -90), (3.5, (.11, raio, .34), -90)]
    g.peca('Bola', 'work', [(t, p, (a, 0, 0)) for t, p, a in b])
    g.chuta(0, .10, 0, .02, 0, 0).chuta(.18, .11, .10, -.28, 40, 1).chuta(.36, .11, .16, -.38, 55, 1).chuta(.62, .11, .055, .16, 18, 1).chuta(.80, .10, .26, .46, -4, 1).chuta(1.12, .10, .08, .12, 0, 1).chuta(1.32, .10, 0, .02, 0, 1)
    g.chuta(1.9, .10, 0, .02, 0, 1).chuta(2.18, .11, .215, .20, -14, 1).chuta(2.42, .11, .205, .30, -6, 1).chuta(2.85, .11, .205, .30, -4, 1).chuta(3.2, .10, .05, .10, 0, 1).chuta(3.45, .10, 0, .02, 0, 0)
    g.solta(.64, 'poeira', 7, (.11, .03, .25)).solta(1.04, 'poeira', 6, (.06, .42, parede - .03)).solta(1.67, 'poeira', 4, (.06, .02, 1.1)).solta(2.12, 'poeira', 3, (.1, .02, .56))
    g.tronco(0, y=-.03, inclina=4).tronco(.34, y=-.05, x=-.03, z=.03, inclina=2, torce=24, pende=4).tronco(.64, y=-.03, x=-.03, z=.06, inclina=10, torce=-12, pende=4).tronco(.95, x=-.02, z=.04, inclina=3, torce=-16)
    g.tronco(1.4, y=-.04, inclina=8).tronco(2.2, y=-.05, x=-.03, inclina=6).tronco(2.85, y=-.03, x=-.03, inclina=3)

    def bracos(t, d, e):
        g.mao('right', t, d, (.35, -.45, .8), (.5, .85, 0), .3).mao('left', t, (-e[0], e[1], e[2]), (.35, -.45, .8), (.5, .85, 0), .3)
    bracos(0, (.25, .62, .08), (.25, .62, .08)), bracos(.34, (.27, .76, -.06), (.22, .80, .15)), bracos(.70, (.22, .80, .15), (.27, .76, -.06)), bracos(1.2, (.27, .64, .05), (.27, .64, .05)), bracos(2.2, (.33, .70, .02), (.33, .70, .02)), bracos(2.9, (.27, .64, .05), (.27, .64, .05))
    g.olha(0, .1, .1, .5).olha(.6, .1, .1, .5).olha(1.0, .06, .42, 2.3).olha(1.6, .06, .1, 1.1).olha(2.3, .1, .1, .4).olha(3, .1, .1, .5)
    return g


@gesto
def desenha():
    """Bia, sentada de frente para os barcos: traça, mede com o lápis no ar e volta ao papel."""
    g = Gesto('desenha', 9, 'senta')
    R = euler(-24, 0, 0)
    g.peca('Bloco', 'work', [(0, (0, 0, 0), (-24, 0, 0))], .92)
    g.mao('left', 0, tuple(R @ np.array([-.115, .006, -.01])), (.05, .35, .95), (.95, .35, .1), .45)

    def risca(t, x, z, y=.0195):
        g.ponta('Lapis', t, R @ np.array([x, y, z]), R @ un((-.42, -.82, .38)), R @ np.array([.55, .75, .15]), .55)
    for t, x, z in ((.2, -.05, .03), (.6, .04, .055), (.95, .07, .05), (1.25, -.03, .02), (1.7, .05, .02), (2.0, .06, .06), (2.2, .055, .02), (2.4, .065, .06), (2.6, .06, .02), (3.0, -.05, -.02), (3.5, .06, -.02)):
        risca(t, x, z)
    med = (.09, .30, .20)
    g.mao('right', 4.3, med, (-.1, .55, .85), (.75, .5, -.35), .6).mao('right', 5.2, (.07, .31, .20), (-.1, .55, .85), (.75, .5, -.35), .6)
    for t, x, z in ((6.0, -.06, .07), (6.4, .0, .085), (6.8, .06, .07), (7.1, .02, .075), (7.4, -.04, .045), (7.8, .02, .04), (8.2, -.02, .05), (8.6, -.05, .035)):
        risca(t, x, z)
    g.usa('Lapis').tronco(0, inclina=9).tronco(3.6, inclina=9).tronco(4.4, inclina=0).tronco(5.2, inclina=0).tronco(6.1, inclina=9)
    g.olha(0, 0, 0, .03).olha(3.6, 0, 0, .03).olha(4.3, .1, .30, 2.4).olha(5.3, .0, .30, 2.4).olha(6.0, 0, 0, .06)
    return g


@gesto
def estuda():
    """Alunos: copiam a lição e olham para a lousa."""
    g = Gesto('estuda', 8.4, 'senta')
    g.peca('Caderno', 'work', [(0, (0, 0, .02), (0, 0, 0))], .82)
    g.mao('left', 0, (-.105, .020, .0), (-.35, -.08, .95), (0, 1, 0), .15)
    escreve(g, .2, 4.4, ((.015, .095, .065), (.015, .095, .042), (.015, .095, .019), (.015, .05, -.004)), altura=.0178)
    g.mao('right', 5.1, (.10, .055, -.02), (-.3, .1, .95), (.6, .8, 0), .55).mao('right', 6.4, (.10, .055, -.02), (-.3, .1, .95), (.6, .8, 0), .55)
    escreve(g, 7.0, 8.2, ((.015, .095, -.027),), altura=.0178)
    g.usa('Lapis').tronco(0, inclina=8).tronco(4.5, inclina=8).tronco(5.2, inclina=1).tronco(6.5, inclina=1).tronco(7.1, inclina=8)
    g.olha(0, .04, 0, .05).olha(4.5, .04, 0, .05).olha(5.2, .15, .62, 3).olha(6.5, .1, .62, 3).olha(7.1, .04, 0, .02)
    return g


@gesto
def colhe():
    """Duda, ajoelhada no canteiro: afasta a folha, puxa a cenoura e guarda no cesto."""
    g = Gesto('colhe', 6.8, 'ajoelha')
    pe = np.array([.03, .03, .05])
    cesto = (.24, -.235, -.10)
    g.peca('Cesto', 'work', [(0, cesto, (0, 0, 0))], .8)
    g.mao('left', 0, (-.12, .11, .06), (.35, -.45, .8), (.35, .8, .4), .3).mao('left', 1.0, (-.05, .10, .10), (.35, -.45, .8), (.35, .8, .4), .4).mao('left', 2.6, (-.09, .11, .07), (.35, -.45, .8), (.35, .8, .4), .3)
    d, b = (-.15, -.75, .6), (.15, .65, .75)
    g.mao('right', .9, pe + [0, .07, 0], d, b, .3).mao('right', 1.2, pe + [0, .035, 0], d, b, .8).mao('right', 1.5, pe + [.02, .055, -.01], d, b, .8).mao('right', 1.7, pe + [.01, .035, 0], d, b, .8)
    g.mao('right', 1.95, pe + [.02, .065, -.01], d, b, .8).mao('right', 2.5, pe + [.03, .26, -.06], d, b, .8).mao('right', 3.2, pe + [.03, .25, -.05], d, b, .8).mao('right', 3.4, pe + [.05, .27, -.05], d, b, .8).mao('right', 3.6, pe + [.02, .25, -.05], d, b, .8)
    g.mao('right', 4.5, np.array(cesto) + [-.01, .31, -.02], d, b, .8).mao('right', 4.8, np.array(cesto) + [-.01, .25, -.02], d, b, .3).mao('right', 5.7, (.17, .12, .0), (-.2, -.4, .9), (.2, .9, .3), .3)
    # a cenoura pende da mão pela rama
    g.peca('Cenoura', 'work', [(1.9, tuple(pe + [.02, .035 - .055, .01]), (0, 0, 0)), (2.5, tuple(pe + [.03, .175, -.045]), (0, 20, 0)), (3.6, tuple(pe + [.02, .165, -.035]), (0, 40, 0)), (4.5, (cesto[0] - .01, cesto[1] + .225, cesto[2] - .005), (0, 60, 10)), (4.8, (cesto[0] - .01, cesto[1] + .165, cesto[2] - .005), (0, 60, 10))], 1.15, 1.9, 4.95)
    g.solta(1.5, 'terra', 5, tuple(pe)).solta(2.05, 'terra', 14, tuple(pe)).solta(3.4, 'terra', 5, tuple(pe + [.03, .10, -.04]))
    g.tronco(0, z=-.02, inclina=36, y=-.05).tronco(1.2, z=0, inclina=47, y=-.05).tronco(1.9, z=0, inclina=47, y=-.05).tronco(2.5, z=-.01, inclina=27, y=-.05).tronco(3.5, z=-.01, inclina=23, y=-.05).tronco(4.5, z=-.03, y=-.08, x=.05, inclina=43, torce=28).tronco(4.8, z=-.03, y=-.08, x=.05, inclina=43, torce=28).tronco(5.8, z=-.03, inclina=33, y=-.05)
    g.olha(0, .03, .05, .05).olha(2, .03, .05, .05).olha(2.6, .06, .2, 0).olha(3.6, .05, .2, 0).olha(4.6, *cesto).olha(5.8, -.1, .05, .1)
    return g


@gesto
def da_aula():
    """Sara: escreve na lousa, vira-se para a turma e explica com a mão aberta."""
    g = Gesto('da_aula', 10.5)

    def risca(t, x, y, z=-.004):
        g.ponta('Giz', t, (x, y, z), (-.30, .28, .92), (.55, .55, -.45), .5)
    pts = [(-.02, .06), (.0, .12), (.02, .06), (.05, .06), (.07, .10), (.09, .06), (.12, .06), (.12, .12), (.15, .09), (.12, .06), (.18, .06), (.21, .07)]
    for i, (x, y) in enumerate(pts):
        risca(.3 + i * .26, x, y)
        if i % 3 == 1:
            g.solta(.3 + i * .26, 'giz', 3, (x, y, -.02))
    for i, x in enumerate((-.02, .06, .14, .22)):
        risca(3.6 + i * .22, x, -.04)
    g.solta(4.1, 'giz', 4, (.12, -.04, -.02))
    # vira para a turma, atrás dela à esquerda
    g.mao('right', 5.6, (-.02, -.36, -.12), (-.75, .35, -.1), (.2, -.75, .6), .35).mao('right', 6.4, (-.14, -.30, -.10), (-.85, .3, -.3), (.1, -.8, .5), .3)
    g.mao('right', 7.2, (.0, -.38, -.12), (-.75, .35, -.1), (.2, -.75, .6), .35).mao('right', 8.0, (-.12, -.28, -.10), (-.85, .4, -.3), (.1, -.8, .5), .3).mao('right', 9.2, (.06, -.20, -.14), (-.2, .45, .85), (.7, .5, -.4), .5)
    g.mao('left', 0, (-.20, -.45, -.26), (-.45, .1, .85), (.5, .8, -.1), .35).mao('left', 5.0, (-.20, -.45, -.26), (-.45, .1, .85), (.5, .8, -.1), .35)
    g.mao('left', 5.8, (-.36, -.32, -.22), (.7, .35, .2), (0, -.85, .5), .25).mao('left', 6.6, (-.40, -.26, -.24), (.8, .35, 0), (0, -.85, .5), .2).mao('left', 7.4, (-.35, -.36, -.22), (.7, .35, .2), (0, -.85, .5), .25).mao('left', 8.2, (-.40, -.25, -.24), (.8, .35, 0), (0, -.85, .5), .2)
    g.usa('Giz').tronco(0, inclina=3).tronco(4.4, inclina=3, torce=2).tronco(5.6, inclina=0, torce=-42).tronco(8.4, inclina=0, torce=-46).tronco(9.6, inclina=2)
    g.olha(0, .03, .08, 0).olha(4.5, .15, 0, 0).olha(5.6, -2.0, -.45, -1.3).olha(7, -2.4, -.45, -.6).olha(8.4, -2.0, -.45, -1.5).olha(9.5, .0, .1, 0)
    return g


@gesto
def corrige():
    """Sara à tarde: confere o caderno, marca o certo e passa para a pilha dos corrigidos."""
    g = Gesto('corrige', 9)
    meio, feito = (0, 0, 0), (-.27, 0, .04)
    g.peca('Livro_2', 'work', [(0, (.27, 0, .05), (0, 5, 0))]).peca('Livro_3', 'work', [(0, (.27, .034, .05), (0, -4, 0))]).peca('Livro_2', 'work', [(0, feito, (0, -6, 0))])
    g.peca('Caderno', 'work', [(0, meio, (0, 0, 0)), (6.6, meio, (0, 0, 0)), (7.5, (-.13, .035, .02), (0, -6, 0)), (8.0, (0, .0, 0), (0, 0, 0))], .85, 0, 0)
    g.mao('left', 0, (-.105, .022, -.05), (-.3, -.08, .95), (0, 1, 0), .12).mao('left', 6.0, (-.105, .022, -.05), (-.3, -.08, .95), (0, 1, 0), .12)
    g.mao('left', 6.6, (-.105, .022, -.02), (-.3, -.08, .95), (0, 1, 0), .2).mao('left', 7.5, (-.235, .058, .0), (-.3, -.08, .95), (0, 1, 0), .2).mao('left', 8.0, (-.105, .022, -.03), (-.3, -.08, .95), (0, 1, 0), .15)

    def risca(t, x, z, y=.0185):
        g.ponta('Lapis', t, (x, y, z), (-.42, -.82, .38), (.55, .75, .15), .55)
    for i, (x, z) in enumerate(((.03, .05), (.09, .05), (.03, .025), (.09, .025), (.03, 0), (.08, 0))):
        risca(.3 + i * .45, x, z, .024)
    risca(3.4, .045, -.02), risca(3.6, .055, -.035), risca(3.95, .095, .012), risca(4.3, .10, .03, .04)
    escreve(g, 4.7, 5.9, ((.02, .09, -.05),), altura=.0185)
    g.mao('right', 6.6, (.12, .08, -.09), (-.3, .05, .95), (.6, .8, 0), .55).mao('right', 8.2, (.12, .08, -.09), (-.3, .05, .95), (.6, .8, 0), .55)
    g.usa('Lapis').tronco(0, inclina=13).tronco(6.0, inclina=13).tronco(7.0, inclina=5, torce=-6).tronco(8.0, inclina=7)
    g.olha(0, .05, 0, .02).olha(3, .05, 0, .02).olha(6, .05, 0, -.02).olha(7.3, -.2, 0, .02).olha(8.2, 0, .1, .2)
    return g


@gesto
def guarda_livros():
    """Luana: tira um livro da pilha do braço e o encaixa entre os outros, em cima da estante."""
    g = Gesto('guarda_livros', 7.4)
    pe = (90, 0, 90)      # livro em pé, lombada para a sala
    for i, (x, n) in enumerate(((-.20, 1), (-.155, 3), (-.11, 2), (.115, 2), (.16, 1), (.205, 3))):
        g.peca('Livro_%d' % n, 'work', [(0, (x, .11, .06 + .01 * (i % 2)), (0, 0, 90))], .95)
    # pilha apoiada no antebraço esquerdo
    pilha = np.array([-.13, -.24, -.33])
    g.peca('Livro_2', 'work', [(0, tuple(pilha), (0, 12, 0))], .95).peca('Livro_3', 'work', [(0, tuple(pilha + [0, .033, 0]), (0, 4, 0))], .95)
    g.mao('left', 0, pilha + [.01, -.012, .0], (-.8, .05, .6), (.05, -1, 0), .22)
    topo = pilha + [.02, .066, 0]
    livro = [(0, tuple(topo), (0, 14, 0)), (1.0, tuple(topo), (0, 14, 0)), (1.8, (.02, -.03, -.24), (0, 10, 40)), (2.7, (.0, .15, -.13), (0, 0, 90)), (3.3, (.0, .115, .05), (0, 0, 90)), (5.2, (.0, .115, .06), (0, 0, 90))]
    g.peca('Livro_1', 'work', livro, .95, 0, 5.9)
    g.mao('right', .5, topo + [.095, .03, -.02], (-.75, -.1, .65), (.4, .9, 0), .45).mao('right', 1.0, topo + [.090, .024, -.02], (-.75, -.1, .65), (.4, .9, 0), .62)
    g.mao('right', 1.8, (.085, -.01, -.27), (-.35, .15, .9), (.75, .6, 0), .62).mao('right', 2.7, (.010, .15, -.235), (-.15, .25, .95), (.9, .3, 0), .62).mao('right', 3.3, (.010, .115, -.055), (-.15, .2, .95), (.9, .3, 0), .55)
    g.mao('right', 3.7, (.01, .13, -.09), (0, .55, .8), (.1, .75, -.6), .15).mao('right', 4.0, (.01, .125, -.062), (0, .55, .8), (.1, .75, -.6), .12).mao('right', 4.3, (.12, .15, -.085), (0, .55, .8), (.1, .75, -.6), .12).mao('right', 4.9, (-.10, .15, -.085), (0, .55, .8), (.1, .75, -.6), .12)
    g.mao('right', 5.9, (.16, -.28, -.26), (-.4, .05, .9), (.5, .85, 0), .3).mao('right', 6.8, (.12, -.22, -.29), (-.6, 0, .8), (.45, .9, 0), .4)
    g.solta(3.35, 'poeira', 5, (0, .03, .0)).tronco(0, inclina=3).tronco(1.0, inclina=5, torce=-6).tronco(3.3, inclina=5, y=.01).tronco(5, inclina=4).tronco(6.2, inclina=1)
    g.olha(0, *topo).olha(1.1, *topo).olha(2.4, 0, .12, 0).olha(4.9, 0, .12, 0).olha(6.0, .1, .05, .1)
    return g


@gesto
def cuida_fotos():
    """Amélia: pega uma foto da pilha, aproxima dos olhos, sorri para ela e guarda no álbum."""
    g = Gesto('cuida_fotos', 9)
    g.peca('Caderno', 'work', [(0, (.12, 0, .02), (0, 0, 0))], 1.05)
    pilha = np.array([-.17, 0, .02])
    for i in range(4):
        g.peca('Foto', 'work', [(0, tuple(pilha + [0, .004 * i, 0]), (0, (6, -9, 3, -4)[i], 0))])
    g.peca('Foto', 'work', [(0, (.055, .020, .05), (0, 2, 0))], .9).peca('Foto', 'work', [(0, (.19, .020, -.03), (0, -3, 0))], .9)
    ve = np.array([-.01, .34, -.12])
    foto = [(0, tuple(pilha + [0, .016, 0]), (0, -4, 0)), (1.0, tuple(pilha + [0, .016, 0]), (0, -4, 0)), (2.0, tuple(ve), (-62, 0, 0)), (4.4, tuple(ve + [0, .01, .01]), (-62, 0, 0)), (5.6, (.19, .024, .055), (0, 3, 0))]
    g.peca('Foto', 'work', foto, 1, 0, 8.3)
    b = (-.35, -.75, .55)
    g.mao('left', .5, pilha + [-.02, .055, -.05], (.1, -.55, .8), (.1, .8, .55), .3).mao('left', 1.0, pilha + [-.035, .030, -.045], (.1, -.45, .85), (.1, .85, .5), .55)
    for t, dy in ((2.0, 0), (4.4, .01)):
        g.mao('left', t, ve + [-.075, -.02 + dy, -.005], (.25, .75, .6), (.75, -.35, .5), .5).mao('right', t, ve + [.075, -.02 + dy, -.005], (-.25, .75, .6), (.75, -.35, .5), .5)
    g.mao('left', 5.6, (.115, .045, .035), (.2, -.35, .9), (.2, .9, .35), .45).mao('left', 6.4, (.03, .035, -.06), (-.1, -.1, 1), (.05, 1, 0), .15).mao('left', 7.8, (-.12, .035, -.09), (-.1, -.1, 1), (.05, 1, 0), .15)
    g.mao('right', .5, (.22, .030, -.07), (-.2, -.08, 1), (.05, 1, 0), .12).mao('right', 1.0, (.22, .030, -.07), (-.2, -.08, 1), (.05, 1, 0), .12)
    g.mao('right', 5.7, (.22, .032, -.02), (-.2, -.12, 1), (.05, 1, 0), .15).mao('right', 6.3, (.20, .032, .055), (-.2, -.12, 1), (.05, 1, 0), .1).mao('right', 6.8, (.215, .032, .035), (-.2, -.12, 1), (.05, 1, 0), .1).mao('right', 7.8, (.22, .030, -.07), (-.2, -.08, 1), (.05, 1, 0), .12)
    g.tronco(0, inclina=11).tronco(1, inclina=12).tronco(2.1, inclina=3).tronco(4.4, inclina=3).tronco(5.7, inclina=13).tronco(7.8, inclina=11)
    g.olha(0, -.17, 0, 0).olha(1, -.17, 0, 0).olha(2, *ve).olha(4.5, *ve).olha(5.6, .19, 0, .05).olha(7, .19, 0, .05).olha(8, .0, 0, .05)
    return g


@gesto
def carimba_livro():
    """Teresa: abre o livro devolvido, carimba, fecha e empilha."""
    g = Gesto('carimba_livro', 8.6)
    g.peca('Pilha_Livros', 'work', [(0, (.30, 0, .06), (0, 0, 0))]).peca('Livro_2', 'work', [(0, (-.36, 0, .08), (0, 8, 0))]).peca('Livro_3', 'work', [(0, (-.36, .034, .08), (0, -3, 0))])
    centro, fila = np.array([0, 0, .0]), np.array([-.36, .068, .08])
    g.peca('Livro_1', 'work', [(0, tuple(fila), (0, 5, 0)), (.7, tuple(fila), (0, 5, 0)), (1.6, tuple(centro), (0, 0, 0))], 1, 0, 2.15)
    g.peca('Caderno', 'work', [(0, tuple(centro), (0, 0, 0))], 1.05, 2.15, 6.1)
    g.peca('Livro_1', 'work', [(6.1, tuple(centro), (0, 0, 0)), (6.5, tuple(centro), (0, 0, 0)), (7.1, (.15, .20, .02), (0, 0, 0)), (7.8, (.30, .137, .06), (0, -4, 0))], 1, 6.1, 0)
    g.mao('left', .4, fila + [-.02, .055, -.07], (.05, -.3, .95), (.1, .95, .25), .3).mao('left', .7, fila + [-.02, .046, -.07], (.05, -.3, .95), (.1, .95, .25), .35).mao('left', 1.6, centro + [-.04, .046, -.07], (.05, -.3, .95), (.1, .95, .25), .35)
    g.mao('left', 1.95, (-.085, .030, .0), (.2, -.2, .95), (.3, .9, .2), .4).mao('left', 2.15, (-.02, .105, .0), (.2, .1, .95), (.8, .5, 0), .4).mao('left', 2.5, (-.12, .028, -.02), (-.2, -.08, 1), (0, 1, 0), .15)
    g.mao('left', 5.7, (-.12, .028, -.02), (-.2, -.08, 1), (0, 1, 0), .15).mao('left', 6.0, (-.05, .10, .0), (.0, .1, .95), (.9, .3, 0), .4).mao('left', 6.35, (-.03, .050, -.03), (0, -.1, 1), (0, 1, 0), .15).mao('left', 7.4, (-.16, .02, -.10), (-.2, -.1, 1), (0, 1, 0), .15)
    al = np.array([.17, .092, .06])
    g.peca('Carimbo', 'work', [(0, tuple(al), (0, 0, 0)), (3.0, tuple(al), (0, 0, 0)), (3.5, (.10, .25, .03), (0, 0, 0)), (3.75, (.068, .108, .02), (0, 0, 0)), (4.0, (.068, .108, .02), (0, 0, 0)), (4.35, (.08, .22, .02), (0, 0, 0)), (5.0, tuple(al), (0, 0, 0))])
    pega = np.array([0, .022, -.030])
    d, b = (-.2, -.30, .95), (.05, .95, .30)
    g.mao('right', 0, (.19, .02, -.10), (-.2, -.1, 1), (0, 1, 0), .15).mao('right', 2.3, (.17, .02, -.09), (-.2, -.1, 1), (0, 1, 0), .2)
    for t, p, f in ((2.8, al + [0, .02, 0], .3), (3.0, al, .7), (3.5, np.array([.10, .25, .03]), .7), (3.75, np.array([.068, .108, .02]), .7), (4.0, np.array([.068, .108, .02]), .7), (4.35, np.array([.08, .22, .02]), .7), (5.0, al, .7), (5.2, al + [0, .02, 0], .3)):
        g.mao('right', t, p + pega, d, b, f)
    g.mao('right', 6.2, (.10, .030, -.04), (-.35, -.2, .9), (.5, .85, 0), .4).mao('right', 6.5, (.088, .026, -.03), (-.35, -.2, .9), (.5, .85, 0), .5).mao('right', 7.1, (.238, .226, -.01), (-.35, -.2, .9), (.5, .85, 0), .5).mao('right', 7.8, (.355, .168, .0), (-.35, -.2, .9), (.4, .9, 0), .45).mao('right', 8.05, (.355, .20, -.02), (-.35, -.2, .9), (.4, .9, 0), .3)
    g.solta(3.76, 'poeira', 3, (.068, .03, .02)).solta(7.82, 'poeira', 3, (.30, .15, .06))
    g.tronco(0, inclina=10, torce=-8).tronco(1.6, inclina=10).tronco(3.5, inclina=8).tronco(3.76, y=-.01, inclina=15).tronco(4.3, inclina=9).tronco(7.0, inclina=7).tronco(7.8, inclina=9, torce=9)
    g.olha(0, -.3, .05, .05).olha(1.6, 0, 0, 0).olha(5.8, .05, 0, 0).olha(6.6, .05, .05, 0).olha(7.7, .34, .1, .05).olha(8.3, .1, .6, 1.5)
    return g


@gesto
def afixa_aviso():
    """Cecília: segura o aviso, prega o percevejo, alisa o papel e confere de longe."""
    g = Gesto('afixa_aviso', 10)
    pose = (-90, 0, 0)
    peito, mural = np.array([0, -.30, -.24]), np.array([0, 0, -.008])
    g.peca('Aviso', 'work', [(0, tuple(peito), (-58, 0, 0)), (1.2, tuple(peito + [0, .02, 0]), (-58, 0, 0)), (2.0, tuple(mural), pose), (7.4, tuple(mural), pose), (7.9, tuple(mural + [0, .0, -.04]), (-84, 0, 0)), (8.8, tuple(peito), (-58, 0, 0))])
    for t, y in ((0, 0), (1.2, .02)):
        for lado, k in (('left', -1), ('right', 1)):
            g.mao(lado, t, peito + [k * .10, y, -.004], (-.25, .55, .8), (.85, -.35, .3), .5)
    g.mao('left', 2.0, mural + [-.075, -.05, -.012], (.15, .85, .5), (-.05, .45, -.88), .12).mao('left', 4.0, mural + [-.075, -.05, -.012], (.15, .85, .5), (-.05, .45, -.88), .12)
    g.mao('right', 2.0, mural + [.095, -.05, -.02], (-.2, .8, .5), (.4, .3, -.85), .4)
    g.mao('right', 2.6, (.12, -.34, -.24), (-.3, .3, .9), (.7, .7, 0), .5)
    prego = (0, .098, .0)
    g.ponta('Percevejo', 3.2, (0, .098, -.05), (-.15, .1, .98), (.35, .8, -.4), .5).ponta('Percevejo', 3.5, prego, (-.15, .1, .98), (.35, .8, -.4), .5).ponta('Percevejo', 3.9, prego, (-.15, .1, .98), (.35, .8, -.4), .5)
    g.usa('Percevejo', de=2.6, ate=3.95).peca('Percevejo', 'work', [(0, (0, .098, -.016), (0, 0, 0))], 1, 3.9, 7.7)
    for t, x, y in ((4.3, .02, .05), (4.7, .06, -.06), (5.0, -.02, -.06)):
        g.mao('right', t, (x, y, -.03), (-.1, .85, .5), (0, .45, -.88), .1)
    g.mao('left', 4.6, (-.22, -.42, -.26), (-.3, .2, .9), (.6, .75, 0), .35).mao('right', 5.8, (.02, .10, -.36), (-.6, .75, .1), (.6, .2, .7), .5).mao('right', 6.7, (.02, .10, -.36), (-.6, .75, .1), (.6, .2, .7), .5).mao('left', 6.7, (-.22, -.42, -.26), (-.3, .2, .9), (.6, .75, 0), .35)
    for lado, k in (('left', -1), ('right', 1)):
        g.mao(lado, 7.5, mural + [k * .10, -.06, -.014], (-.2, .8, .55), (.4, .2, -.85), .4).mao(lado, 7.9, mural + [k * .10, -.06, -.05], (-.2, .8, .55), (.6, 0, -.6), .5).mao(lado, 8.8, peito + [k * .10, 0, -.004], (-.25, .55, .8), (.85, -.35, .3), .5)
    g.tronco(0, inclina=2).tronco(2.0, inclina=4).tronco(5.0, inclina=4).tronco(5.9, z=-.05, inclina=-5).tronco(6.7, z=-.05, inclina=-5, pende=3).tronco(7.5, inclina=4).tronco(8.8, inclina=2)
    g.olha(0, *peito).olha(1.2, *peito).olha(2.0, 0, .05, 0).olha(6.9, 0, .02, 0).olha(8.6, *peito)
    return g


# ------------------------------------------------------------------------------------ oficina, casas, encosta e ilhota
@gesto
def aplaina():
    """Nina: quatro passadas de plaina, sopra os cavacos e confere o fio da tábua com a palma."""
    g = Gesto('aplaina', 8.4)
    a = -38
    R = euler(0, a, 0)
    g.peca('Tabua', 'work', [(0, (0, 0, .06), (0, a, 0))], .92)
    sola = .037

    def plaina(t, s, alto=0.0):
        """s: posição ao longo da tábua."""
        base = np.array([0, sola + alto, .06]) + R @ np.array([0, 0, s])
        g.ponta('Plaina', t, base, R @ np.array([0, 0, 1]), (0, 1, 0), .8)
        frente = base + R @ np.array([-.004, .088, .092])
        g.m['left'].append((t % g.s, [*frente, *un(R @ np.array([.62, -.12, .75])), *un((-.08, 1, -.05)), .55]))
    for i in range(4):
        t = .25 + i * 1.18
        plaina(t, -.27), plaina(t + .62, .17), plaina(t + .74, .15, .035), plaina(t + 1.02, -.25, .035)
        g.tronco(t, z=.0, inclina=16, torce=8).tronco(t + .62, z=.10, y=-.03, x=.03, inclina=30, torce=4)
        g.solta(t + .22, 'cavaco', 4, tuple(R @ np.array([0, .09, .05]))).solta(t + .48, 'cavaco', 6, tuple(R @ np.array([0, .09, .20])))
    plaina(5.0, -.30, .012), plaina(5.3, -.30)
    fim = np.array([0, .058, .06]) + R @ np.array([0, 0, -.30])
    g.ponta('Plaina', 7.6, np.array([0, sola, .06]) + R @ np.array([0, 0, -.30]), R @ np.array([0, 0, 1]), (0, 1, 0), .8)
    for t, s in ((6.0, -.02), (6.6, .17), (7.1, .05)):
        g.m['left'].append((t, [*(np.array([0, sola + .012, .06]) + R @ np.array([-.01, 0, s])), *un(R @ np.array([.35, 0, .9])), 0, 1, 0, .05]))
    g.solta(6.5, 'cavaco', 7, tuple(R @ np.array([0, .06, .2]))).usa('Plaina')
    g.tronco(5.3, inclina=14).tronco(6.6, z=.03, inclina=27, torce=6).tronco(7.5, inclina=14, torce=6)
    g.olha(0, *(R @ np.array([0, .04, .1]))).olha(5.0, *(R @ np.array([0, .04, .1]))).olha(6.6, *(R @ np.array([0, .04, .3]))).olha(7.8, *(R @ np.array([0, .04, 0])))
    return g


@gesto
def conserta_lampiao():
    """Marina, ajoelhada: aperta o bico, solta faísca, a luz pisca, ela recua e tenta de novo."""
    g = Gesto('conserta_lampiao', 8.4, 'ajoelha')
    g.peca('Lampiao', 'work', [(0, (0, 0, .03), (0, 0, 0)), (6.0, (0, 0, .03), (0, 0, 0)), (6.6, (0, 0, .03), (0, 24, 0)), (7.2, (0, 0, .03), (0, 24, 0)), (7.9, (0, 0, .03), (0, 0, 0))], 1.12)
    g.mao('left', 0, (-.088, .11, .015), (.25, -.05, .95), (.95, .2, .1), .4).mao('left', 6.0, (-.088, .11, .015), (.25, -.05, .95), (.95, .2, .1), .4).mao('left', 6.6, (-.092, .11, -.01), (.45, -.05, .9), (.9, .2, .3), .4).mao('left', 7.2, (-.092, .11, -.01), (.45, -.05, .9), (.9, .2, .3), .4)
    bico, rumo = (.045, .055, -.04), un((-.55, -.12, .8))
    for i, t in enumerate((.3, .7, 1.1, 1.5, 1.9)):
        g.ponta('Chave_Fenda', t, bico, rumo, (.5, .8, 0) if i % 2 else (-.1, .95, .25), .75)
    for i, t in enumerate((4.0, 4.4, 4.8, 5.2)):
        g.ponta('Chave_Fenda', t, bico, rumo, (.5, .8, 0) if i % 2 else (-.1, .95, .25), .75)
    g.ponta('Chave_Fenda', 2.35, (.13, .13, -.16), (-.55, .1, .8), (.3, .9, 0), .75).ponta('Chave_Fenda', 3.2, (.12, .10, -.14), (-.55, 0, .8), (.3, .9, 0), .75).ponta('Chave_Fenda', 6.2, (.13, .06, -.12), (-.55, 0, .8), (.3, .9, 0), .75).ponta('Chave_Fenda', 7.6, (.13, .06, -.12), (-.55, 0, .8), (.3, .9, 0), .75)
    g.solta(1.95, 'faisca', 14, (.03, .07, -.03)).solta(1.97, 'clarao', 1, (0, .12, .03)).solta(5.25, 'faisca', 7, (.03, .07, -.03)).solta(5.27, 'clarao', 1, (0, .12, .03)).solta(2.1, 'fumaca', 3, (0, .26, .03))
    g.usa('Chave_Fenda').tronco(0, inclina=17).tronco(1.9, inclina=20).tronco(2.3, z=-.03, inclina=4).tronco(3.1, z=-.02, inclina=9).tronco(4, inclina=19).tronco(6, inclina=17).tronco(7, inclina=13, pende=5)
    g.olha(0, .03, .06, 0).olha(1.9, .03, .06, 0).olha(2.4, 0, .15, 0).olha(5.5, .03, .06, 0).olha(6.8, 0, .12, 0)
    return g


@gesto
def conserta_registro():
    """Osvaldo, ajoelhado: aperta o registro da cisterna com a chave até parar de pingar."""
    g = Gesto('conserta_registro', 8, 'ajoelha')
    g.mao('left', 0, (-.045, -.10, -.005), (.35, -.1, .95), (.9, .25, 0), .7).mao('left', 5.4, (-.045, -.10, -.005), (.35, -.1, .95), (.9, .25, 0), .7).mao('left', 6.1, (-.01, .125, -.03), (.3, -.2, .9), (.2, .95, .1), .5).mao('left', 6.6, (.02, .125, -.04), (.3, -.2, .9), (.0, .95, .1), .5).mao('left', 7.1, (-.02, .125, -.03), (.3, -.2, .9), (.3, .95, .1), .5)

    def chave(t, a, z=0.0):
        a = math.radians(a)
        g.ponta('Chave', t, (0, 0, -.062 + z), (-math.sin(a), math.cos(a) * .55, .45), (.35, .6, -.7), .8)
    for i in range(4):
        t = .3 + i * 1.25
        chave(t, 88), chave(t + .65, 42), chave(t + .8, 42, -.03), chave(t + 1.08, 88, -.03)
    g.mao('right', 6.0, (.20, .0, -.22), (-.3, .1, .95), (.7, .7, 0), .8).mao('right', 7.2, (.20, .0, -.22), (-.3, .1, .95), (.7, .7, 0), .8)
    for t in (.2, .9, 1.6, 2.3, 3.1, 4.0, 5.0):
        g.solta(t, 'gota', 2, (0, -.03, .19))
    g.solta(1.0, 'gota', 9, (0, .02, -.05)).solta(3.5, 'gota', 6, (0, .02, -.05))
    for i in range(4):
        g.tronco(.3 + i * 1.25, inclina=24, torce=-4).tronco(.95 + i * 1.25, z=.02, inclina=29, torce=5)
    g.usa('Chave').tronco(5.3, inclina=24).tronco(6.2, inclina=15).tronco(7.2, inclina=15)
    g.olha(0, 0, 0, 0).olha(5.4, 0, 0, 0).olha(6.3, 0, 0, .18).olha(7.2, 0, 0, .18)
    return g


@gesto
def mexe_panela():
    """Clara: mexe em círculos, prova da concha, põe sal e tampa a conversa com mais uma volta."""
    g = Gesto('mexe_panela', 9)
    g.peca('Panela', 'work', [(0, (0, 0, 0), (0, 0, 0))])
    fundo, desce, dorso = .108, un((-.10, -.92, .30)), (.35, .3, .9)
    for i in range(17):
        t = .15 + i * .25
        a = i / 16 * 4 * 2 * math.pi
        g.ponta('Concha', t, (.052 * math.cos(a), fundo, .046 * math.sin(a)), desce, dorso, .7)
    boca = np.array([-.10, .50, -.40])
    g.ponta('Concha', 4.7, (.02, .30, -.05), (-.25, -.75, .5), dorso, .7).ponta('Concha', 5.5, boca + [.02, -.02, .03], (-.75, -.05, -.35), (.25, .8, .5), .7).ponta('Concha', 6.2, boca + [.02, 0, .02], (-.75, .0, -.35), (.25, .8, .5), .7)
    g.ponta('Concha', 7.2, (.03, .30, -.05), (-.2, -.8, .5), dorso, .7)
    for i in range(5):
        a = i / 4 * 2 * math.pi
        g.ponta('Concha', 7.75 + i * .28, (.052 * math.cos(a), fundo, .046 * math.sin(a)), desce, dorso, .7)
    g.mao('left', 0, (-.178, .135, -.015), (.15, -.45, .85), (.45, .8, .3), .6).mao('left', 4.6, (-.178, .135, -.015), (.15, -.45, .85), (.45, .8, .3), .6)
    concha_mao = boca + [-.0, -.16, .05]
    g.mao('left', 5.4, concha_mao, (-.65, .25, .6), (.1, -.95, .2), .25).mao('left', 6.4, concha_mao, (-.65, .25, .6), (.1, -.95, .2), .25).mao('left', 7.4, (-.178, .135, -.015), (.15, -.45, .85), (.45, .8, .3), .6)
    for t in (.4, 1.3, 2.2, 3.1, 4.0, 5.1, 6.1, 7.1, 8.2):
        g.solta(t, 'vapor', 2, (0, .17, 0))
    g.usa('Concha').tronco(0, inclina=8).tronco(4.4, inclina=8).tronco(5.5, inclina=5).tronco(6.2, inclina=1).tronco(7.5, inclina=8)
    g.olha(0, 0, .1, 0).olha(4.5, 0, .1, 0).olha(5.4, *(boca + [0, 0, .2])).olha(6.3, .25, .55, 1).olha(7.4, 0, .1, 0)
    return g


@gesto
def fecha_pote():
    """Elisa: tampa a conserva, vira para ver se veda, guarda à esquerda e puxa o próximo pote."""
    g = Gesto('fecha_pote', 9)
    c, esq, fila, dir_ = np.array([0, 0, 0.]), np.array([-.125, 0, .035]), np.array([-.23, 0, .085]), np.array([.17, 0, .045])
    # os potes andam na fila: quem sai do centro empurra o da esquerda, e o da direita assume
    g.peca('Pote', 'work', [(0, tuple(fila), (0, 10, 0))]).peca('Pote', 'work', [(0, tuple(dir_), (0, -8, 0))])
    g.peca('Tampa', 'work', [(0, tuple(fila + [0, .108, 0]), (0, 0, 0))])
    g.peca('Pote', 'work', [(0, tuple(esq), (0, 6, 0)), (6.9, tuple(esq), (0, 6, 0)), (7.4, tuple(fila), (0, 10, 0))])
    g.peca('Tampa', 'work', [(0, tuple(esq + [0, .108, 0]), (0, 0, 0)), (6.9, tuple(esq + [0, .108, 0]), (0, 0, 0)), (7.4, tuple(fila + [0, .108, 0]), (0, 0, 0))])
    ver = np.array([0, .24, -.07])
    a = [(0, c, (0, 0, 0)), (3.5, c, (0, 0, 0)), (4.3, ver, (0, 0, 0)), (4.8, ver + [.01, .06, 0], (0, 0, 145)), (5.3, ver + [.01, .06, 0], (0, 0, 145)), (5.8, ver, (0, 0, 0)), (6.6, c, (0, 0, 0)), (6.8, c, (0, 0, 0)), (7.4, esq, (0, 6, 0))]
    g.peca('Pote', 'work', [(t, tuple(p), r) for t, p, r in a], 1, 0, 8.0)
    g.peca('Pote', 'work', [(8.0, tuple(esq), (0, 6, 0))], 1, 8.0, 0).peca('Pote', 'work', [(7.6, tuple(dir_), (0, -8, 0)), (7.9, tuple(dir_), (0, -8, 0)), (8.6, tuple(c), (0, 0, 0))], 1, 7.6, 0)
    mesa = np.array([.09, .004, -.075])
    topo = np.array([0, .108, 0])

    def gira(r):
        return (0, 0, r)
    tampa = [(0, mesa, 0), (.8, mesa, 0), (1.5, c + topo + [0, .03, 0], 0), (1.7, c + topo, 0), (3.5, c + topo, 0), (4.3, ver + topo, 0)]
    g.peca('Tampa', 'work', [(t, tuple(p), (0, 0, 0)) for t, p, _ in tampa] + [(5.8, tuple(ver + topo), (0, 0, 0)), (6.6, tuple(c + topo), (0, 0, 0)), (6.8, tuple(c + topo), (0, 0, 0)), (7.4, tuple(esq + topo), (0, 0, 0))], 1, 0, 4.32)
    Rv = euler(0, 0, 145)
    g.peca('Tampa', 'work', [(4.32, tuple(ver + topo), (0, 0, 0)), (4.8, tuple(ver + [.01, .06, 0] + Rv @ topo), (0, 0, 145)), (5.3, tuple(ver + [.01, .06, 0] + Rv @ topo), (0, 0, 145)), (5.8, tuple(ver + topo), (0, 0, 0)), (6.6, tuple(c + topo), (0, 0, 0)), (6.8, tuple(c + topo), (0, 0, 0)), (7.4, tuple(esq + topo), (0, 6, 0))], 1, 4.32, 0)
    g.peca('Tampa', 'work', [(0, tuple(mesa), (0, 0, 0))], 1, 7.9, 0)

    def esquerda(t, p, r=0, f=.5):
        R = euler(0, 0, r)
        g.m['left'].append((t % g.s, [*(p + R @ np.array([-.050, .055, 0])), *un(R @ np.array([.45, -.05, .9])), *un(R @ np.array([-.95, .1, .3])), f]))

    def direita(t, p, r=0, f=.5, g_=0):
        R = euler(0, 0, r) @ euler(0, g_, 0)
        g.m['right'].append((t % g.s, [*(p + R @ (topo + [0, .024, -.018])), *un(R @ np.array([-.25, -.30, .9])), *un(R @ np.array([.05, .95, .3])), f]))
    for t in (0, 3.5):
        esquerda(t, c)
    g.mao('right', .5, mesa + [0, .05, -.01], (-.2, -.45, .85), (.05, .85, .45), .3).mao('right', .8, mesa + [0, .024, -.018], (-.2, -.30, .9), (.05, .95, .3), .5)
    direita(1.5, c + [0, .03, 0]), direita(1.7, c, g_=30)
    for i in range(3):
        direita(2.05 + i * .5, c, g_=-35), direita(2.25 + i * .5, c + [0, .012, 0], f=.3, g_=35) if i < 2 else None
    direita(3.5, c, g_=-20)
    for t, p, r in ((4.3, ver, 0), (4.8, ver + [.01, .06, 0], 145), (5.3, ver + [.01, .06, 0], 145), (5.8, ver, 0), (6.6, c, 0)):
        esquerda(t, p, min(r, 100)), direita(t, p, min(r, 100)) if r == 0 else None
    # de cabeça para baixo, as duas mãos seguram pelos lados
    for t in (4.8, 5.3):
        p = ver + [.01, .06, 0] + Rv @ np.array([0, .055, 0])
        g.m['left'] = [k for k in g.m['left'] if abs(k[0] - t) > .01] + [(t, [*(p + np.array([-.050, 0, 0])), *un((.45, .1, .9)), *un((-.95, .1, .3)), .5])]
        g.m['right'] = [k for k in g.m['right'] if abs(k[0] - t) > .01] + [(t, [*(p + np.array([.050, 0, 0])), *un((-.45, .1, .9)), *un((.95, .1, .3)), .5])]
    esquerda(6.8, c), esquerda(7.4, esq), g.mao('left', 7.9, (-.18, .05, -.06), (-.1, -.2, .95), (.2, .95, .1), .3), esquerda(8.7, c)
    g.mao('right', 7.0, (.14, .10, -.04), (-.2, -.2, .9), (.6, .75, 0), .35)
    for t, p in ((7.6, dir_), (7.9, dir_), (8.6, c)):
        g.mao('right', t, p + [.050, .055, 0], (-.45, -.05, .9), (.95, .1, .3), .5)
    g.solta(4.9, 'gota', 1, tuple(ver)).tronco(0, inclina=11).tronco(3.5, inclina=11).tronco(4.4, inclina=2).tronco(5.7, inclina=2).tronco(6.7, inclina=11).tronco(8, inclina=12)
    g.olha(0, .03, .08, 0).olha(3.5, 0, .08, 0).olha(4.4, *(ver + [0, .08, 0])).olha(5.7, *(ver + [0, .08, 0])).olha(6.8, 0, .08, 0).olha(7.4, -.1, .05, .03).olha(8, .15, .05, .03)
    return g


@gesto
def capina():
    """Mauro: três enxadadas, puxa a terra e descansa apoiado no cabo."""
    g = Gesto('capina', 10)
    P = 'Enxada'

    def enxada(t, ponta, rumo, dorso=(.75, .6, .1), abre=-.27):
        g.ponta(P, t, ponta, rumo, dorso, .85)
        palma, f, b = (np.array(g.m['right'][-1][1][i:i + 3]) for i in (0, 3, 6))
        r = un(np.cross(b, f))
        eixo = -r                                        # o cabo sai pelo polegar
        centro = palma - b * .022 + f * .006
        d = un(np.cross(eixo, (0, 1, 0)))               # dorso da esquerda, para fora
        dorso_e = un(np.array([-.55, -.45, .0]) - eixo * np.dot(np.array([-.55, -.45, 0]), eixo))
        dedos_e = un(np.cross(eixo, dorso_e))
        g.m['left'].append((t % g.s, [*(centro + eixo * abre + dorso_e * .022), *dedos_e, *dorso_e, .85]))
    for i in range(3):
        t = .2 + i * 2.15
        enxada(t, (.10, .10, -.20), (-.10, -.60, .80)), enxada(t + .85, (.05, 1.34, .14), (-.16, .30, .95)), enxada(t + 1.05, (.04, 1.38, .12), (-.16, .33, .95))
        enxada(t + 1.38, (0, -.02, .0), (-.16, -.66, .73)), enxada(t + 1.55, (0, -.03, .0), (-.16, -.66, .73)), enxada(t + 1.98, (.04, .0, -.12), (-.13, -.70, .70))
        g.tronco(t, inclina=20, torce=6).tronco(t + .95, y=.0, z=-.02, inclina=-2, torce=14).tronco(t + 1.4, y=-.09, z=.02, inclina=32, torce=-6).tronco(t + 1.98, y=-.07, z=-.03, inclina=28, torce=0)
        g.solta(t + 1.40, 'terra', 16, (0, .02, 0)).solta(t + 1.42, 'poeira', 5, (0, .02, 0)).solta(t + 1.75, 'terra', 6, (.02, .02, -.1))
        g.olha(t, 0, 0, -.1).olha(t + 1.0, 0, .1, .1).olha(t + 1.5, 0, 0, 0)
    enxada(7.4, (.10, .0, -.42), (-.12, -.93, .34)), enxada(9.3, (.10, .0, -.42), (-.12, -.93, .34))
    g.tronco(7.4, inclina=8).tronco(8.3, inclina=3, torce=10).tronco(9.3, inclina=6).olha(7.4, .3, .6, 1).olha(8.4, 2, 1.1, 4).olha(9.3, .3, .3, .6)
    return g.usa(P)


@gesto
def assenta_pedra():
    """Ivo, ajoelhado no degrau solto: pega argamassa, espalha, bate com o cabo e confere."""
    g = Gesto('assenta_pedra', 9, 'ajoelha')
    g.peca('Argamassa', 'work', [(0, (.35, -.17, -.14), (0, 24, 0))], .85).peca('Fileira', 'work', [(0, (.02, .0, .02), (0, 0, 0))], 1.0)
    balde = np.array([.33, -.07, -.12])
    lado = (.35, .9, .1)
    g.ponta('Colher_Pedreiro', .3, balde + [0, .05, 0], (.05, -.35, .9), lado, .75).ponta('Colher_Pedreiro', .7, balde, (.05, -.55, .8), lado, .75).ponta('Colher_Pedreiro', 1.1, balde + [-.02, .10, 0], (-.05, .05, 1), lado, .75)
    for t, x, z in ((1.8, .10, .02), (2.2, -.08, .03), (2.6, .10, .0), (3.0, -.08, .01), (3.4, .09, .03), (3.8, -.06, .02)):
        g.ponta('Colher_Pedreiro', t, (x, .028, z), (-.55, -.16, .8), (.25, .95, .1), .75)
    g.solta(1.85, 'poeira', 2, (.05, .02, .02))
    for i in range(3):
        t = 4.6 + i * .5
        g.mao('right', t, (.04, .19, -.02), (-.3, .1, .95), (.85, .5, 0), .85).mao('right', t + .2, (.04, .085, .0), (-.3, -.05, .95), (.85, .5, 0), .85)
        g.solta(t + .2, 'poeira', 6, (.03, .02, .02))
    g.mao('right', 6.6, (.20, .14, -.12), (-.3, 0, .95), (.7, .7, 0), .8).mao('right', 8.2, (.22, .17, -.14), (-.2, 0, .95), (.7, .7, 0), .8)
    g.mao('left', 0, (-.17, .028, .0), (.1, -.05, 1), (0, 1, 0), .1).mao('left', 6.2, (-.17, .028, .0), (.1, -.05, 1), (0, 1, 0), .1).mao('left', 7.0, (.02, .030, .02), (.2, -.05, 1), (0, 1, 0), .08).mao('left', 7.7, (-.10, .030, .0), (.2, -.05, 1), (0, 1, 0), .08)
    g.usa('Colher_Pedreiro').tronco(0, y=-.09, z=-.02, x=.04, inclina=44, torce=14).tronco(.8, y=-.10, z=-.02, x=.06, inclina=48, torce=22).tronco(1.8, y=-.08, z=-.02, inclina=46).tronco(6.2, y=-.08, z=-.02, inclina=45).tronco(7.2, y=-.10, z=-.01, inclina=52).tronco(8.2, y=-.06, z=-.02, inclina=40)
    g.olha(0, .3, -.05, -.1).olha(1, .3, -.05, -.1).olha(1.8, 0, 0, 0).olha(6.4, .02, 0, 0).olha(8, -.05, 0, .02)
    return g


@gesto
def costura():
    """Helena, sentada: pontos curtos, puxa a linha alta e olha a costura contra a luz."""
    g = Gesto('costura', 8.2, 'senta')
    pano = [(0, (-.03, 0, 0), (-18, 0, 0)), (5.4, (-.03, 0, 0), (-18, 0, 0)), (6.2, (-.01, .12, -.01), (-38, 0, 0)), (7.2, (-.01, .12, -.01), (-38, 0, 0))]
    g.peca('Pano', 'work', pano, .92)
    def segura(t, p, r):
        R = euler(r, 0, 0)
        g.m['left'].append((t % g.s, [*(np.array(p) + R @ np.array([-.105, .006, .01])), *un(R @ np.array([.55, -.10, .85])), *un(R @ np.array([-.55, .8, .2])), .55]))
    for t, p, r in pano:
        segura(t, p, r[0])
    for i in range(4):
        t = .2 + i * 1.3
        x = -.05 + .028 * i
        g.ponta('Agulha', t, (x + .03, .045, -.03), (-.75, -.45, .45), (.3, .9, .1), .6).ponta('Agulha', t + .3, (x - .015, .026, .0), (-.75, -.45, .45), (.3, .9, .1), .6).ponta('Agulha', t + .55, (x + .03, .06, -.02), (-.6, -.1, .6), (.3, .9, .1), .6)
        g.ponta('Agulha', t + .95, (x + .20, .23, -.05), (-.45, .4, .6), (.5, .8, 0), .6)
    R = euler(-38, 0, 0)
    for t in (6.2, 7.2):
        g.m['right'].append((t, [*(np.array([-.01, .12, -.01]) + R @ np.array([.115, .006, .0])), *un(R @ np.array([-.55, -.10, .85])), *un(R @ np.array([.55, .8, .2])), .5]))
    g.usa('Agulha').tronco(0, inclina=6).tronco(5.4, inclina=6).tronco(6.3, inclina=-1).tronco(7.2, inclina=-1)
    g.olha(0, -.02, 0, 0).olha(5.4, .02, 0, 0).olha(6.3, 0, .15, .02).olha(7.2, 0, .15, .02)
    return g


@gesto
def atende_paciente():
    """Inês: abre a maleta no banco, mede o remédio contra a luz e enrola a atadura."""
    g = Gesto('atende_paciente', 11)
    g.peca('Maleta', 'work', [(0, (0, 0, .02), (0, 0, 0))], .95)
    dentro = np.array([.04, .19, .02])
    alto = np.array([.06, .62, -.16])
    frasco = [(0, tuple(dentro + [0, -.05, 0]), (0, 0, 0)), (1.2, tuple(dentro + [0, -.05, 0]), (0, 0, 0)), (2.2, tuple(alto), (0, 0, 0)), (2.7, tuple(alto + [0, .01, 0]), (0, 0, 28)), (3.2, tuple(alto), (0, 0, -24)), (3.7, tuple(alto), (0, 0, 0)), (4.7, tuple(dentro + [0, -.05, 0]), (0, 0, 0))]
    g.peca('Frasco', 'work', frasco, 1, 1.0, 4.8)
    for t, p, r in frasco[1:]:
        R = euler(*r)
        g.m['right'].append((t, [*(np.array(p) + R @ np.array([.030, .035, -.004])), *un(R @ np.array([-.45, .05, .9])), *un(R @ np.array([.9, .1, .35])), .55]))
    g.mao('right', .7, dentro + [.02, .06, -.02], (-.2, -.65, .7), (.3, .65, .7), .3).mao('right', 5.1, dentro + [.02, .05, -.02], (-.2, -.65, .7), (.3, .65, .7), .3)
    rolo = np.array([.0, .36, -.16])
    for i in range(9):
        t = 6.0 + i * .36
        a = i * math.pi / 2 * 1.0
        g.mao('right', t, rolo + [.075 + .012 * math.cos(a), .035 * math.sin(a), .03 * math.cos(a)], (-.75, -.1, .55), (.45, .75 + .2 * math.sin(a), -.2), .5)
        g.mao('left', t, rolo + [-.045, 0, 0], (.65, -.05, .7), (.7, .55, -.2), .6)
    g.peca('Atadura', 'work', [(5.4, tuple(dentro), (0, 0, 0)), (6.0, tuple(rolo + [.012, -.012, .035]), (0, 0, 0)), (8.9, tuple(rolo + [.012, -.012, .035]), (0, 0, 0)), (9.7, tuple(dentro), (0, 0, 0))], 1.1, 5.3, 9.8)
    g.mao('right', 5.4, dentro + [.02, .05, -.02], (-.2, -.65, .7), (.3, .65, .7), .5).mao('right', 9.7, dentro + [.02, .05, -.02], (-.2, -.65, .7), (.3, .65, .7), .5).mao('right', 10.3, (.17, .19, -.03), (-.35, -.3, .9), (.5, .85, 0), .35)
    g.mao('left', 0, (-.155, .185, -.02), (.0, -.45, .9), (.55, .8, .2), .4).mao('left', 5.2, (-.155, .185, -.02), (.0, -.45, .9), (.55, .8, .2), .4).mao('left', 9.8, (-.155, .185, -.02), (.0, -.45, .9), (.55, .8, .2), .4)
    for t, l in ((0, 10), (1.2, 26), (2.2, 3), (3.8, 3), (4.8, 26), (5.4, 26), (6.2, 4), (8.9, 4), (9.7, 24), (10.4, 10)):
        g.tronco(t, inclina=l, y=-.02 if l > 20 else 0)
    g.olha(0, .6, .5, 1).olha(1.1, *dentro).olha(2.2, *(alto + [0, .03, 0])).olha(3.7, *(alto + [0, .03, 0])).olha(4.8, *dentro).olha(5.4, *dentro).olha(6.2, *rolo).olha(7.4, .6, .55, 1).olha(8.4, *rolo).olha(9.6, *dentro).olha(10.4, .6, .5, 1)
    g.leva, g.para = 'leva_maleta', 'vida_visita_clara'
    return g


@gesto
def separa_remedios():
    """Inês cedo em casa: confere os frascos da prateleira e arruma a maleta."""
    g = Gesto('separa_remedios', 8)
    g.peca('Maleta', 'work', [(0, (-.22, 0, .05), (0, 12, 0))], .85)
    for i, x in enumerate((.02, .09, .30)):
        g.peca('Frasco', 'work', [(0, (x, 0, .10), (0, 20 * i, 0))])
    casa, ve, mala = np.array([.18, 0, .04]), np.array([.06, .30, -.10]), np.array([-.18, .17, .05])
    k = [(0, casa, 0), (.9, casa, 0), (1.8, ve, 0), (2.3, ve, 22), (2.8, ve, -18), (3.3, ve, 0), (4.3, mala, 0), (4.8, mala, 0), (5.6, ve + [0, -.05, 0], 0), (6.6, casa, 0)]
    g.peca('Frasco', 'work', [(t, tuple(p), (0, 0, r)) for t, p, r in k], 1.1)
    for t, p, r in k:
        R = euler(0, 0, r)
        g.m['right'].append((t, [*(p + R @ np.array([.032, .040, -.004])), *un(R @ np.array([-.45, -.1, .9])), *un(R @ np.array([.9, .15, .3])), .55]))
    g.mao('left', 0, (-.30, .19, -.02), (.0, -.4, .9), (.55, .8, .2), .35)
    g.tronco(0, inclina=20, z=.05).tronco(1.8, inclina=8, z=.03).tronco(3.3, inclina=8, z=.03).tronco(4.5, inclina=16, torce=-10, z=.03).tronco(5.6, inclina=9, z=.03).tronco(6.8, inclina=23, z=.05)
    g.olha(0, *casa).olha(1, *casa).olha(1.9, *(ve + [0, .04, 0])).olha(3.3, *(ve + [0, .04, 0])).olha(4.4, *mala).olha(5.8, *ve).olha(6.8, *casa)
    g.leva, g.para = 'leva_maleta', 'vida_visita_helena'
    return g


@gesto
def planta():
    """Joaquim, ajoelhado: abre a cova com a colher, põe a muda e aperta a terra em volta."""
    g = Gesto('planta', 9.6, 'ajoelha')
    g.peca('Monte_Terra', 'work', [(0, (0, -.01, 0), (0, 0, 0))], .85)
    cova, espera = np.array([0, .02, .0]), np.array([-.22, .0, -.04])
    lado = (.35, .9, .1)
    for i in range(3):
        t = .3 + i * .8
        g.ponta('Colher_Pedreiro', t, (.02, .10, .0), (-.25, -.55, .8), lado, .75).ponta('Colher_Pedreiro', t + .25, (.0, .010, .02), (-.2, -.72, .66), lado, .75).ponta('Colher_Pedreiro', t + .52, (.10, .06, -.03), (-.25, -.25, .9), lado, .75)
        g.solta(t + .27, 'terra', 5, (0, .03, 0)).solta(t + .5, 'terra', 8, (.08, .05, -.02))
    g.usa('Colher_Pedreiro', ate=3.3).peca('Colher_Pedreiro', 'work', [(0, (.30, .03, -.16), (4, -20, 0))], 1, 3.3, 9.2).usa('Colher_Pedreiro', de=9.2)
    pega = np.array([-.022, .035, -.02])
    muda = [(0, espera, 0), (3.4, espera, 0), (4.3, np.array([-.02, .20, -.05]), 0), (5.2, cova, 0)]
    g.peca('Muda', 'work', [(t, tuple(p), (0, r, 0)) for t, p, r in muda], 1.15, 0, 9.0)
    g.mao('left', 0, (-.17, .035, .03), (.25, -.2, .95), (.1, .97, .15), .2).mao('left', 2.6, (-.17, .035, .03), (.25, -.2, .95), (.1, .97, .15), .2).mao('left', 3.1, espera + pega + [0, .06, 0], (.4, -.45, .8), (.5, .8, .2), .3).mao('left', 3.4, espera + pega, (.4, -.45, .8), (.5, .8, .2), .65)
    g.mao('left', 4.3, np.array([-.02, .20, -.05]) + pega, (.4, -.35, .85), (.5, .8, .2), .65).mao('left', 5.2, cova + pega, (.4, -.45, .8), (.5, .8, .2), .65).mao('left', 5.5, cova + pega, (.4, -.45, .8), (.5, .8, .2), .4)
    g.mao('right', 3.1, (.26, .06, -.18), (-.2, -.3, .9), (.3, .9, .1), .6).mao('right', 4.2, (.12, .16, -.06), (-.5, .0, .85), (.4, .85, 0), .3).mao('right', 5.2, (.09, .055, .0), (-.45, -.35, .8), (.55, .8, .1), .2)
    for i in range(4):
        t = 5.8 + i * .42
        for lado_, k in (('left', -1), ('right', 1)):
            g.mao(lado_, t, (k * .085, .060, -.005), (-.35, -.35, .85), (.40, .88, .2), .15).mao(lado_, t + .2, (k * .068, .036, .0), (-.35, -.35, .85), (.40, .88, .2), .15)
        g.solta(t + .2, 'terra', 3, (.04 if i % 2 else -.04, .03, 0))
    g.mao('right', 8.1, (.10, .16, -.02), (-.4, .2, .9), (.6, .75, 0), .25).mao('left', 8.1, (-.15, .06, .0), (-.25, -.2, .95), (.1, .97, .15), .2).mao('right', 9.0, (.27, .07, -.18), (-.2, -.3, .9), (.3, .9, .1), .6)
    g.tronco(0, z=-.01, inclina=41, y=-.06).tronco(3.0, z=-.01, inclina=41, torce=-10, y=-.06).tronco(5.2, z=-.03, inclina=42, y=-.06).tronco(7.6, z=-.03, inclina=42, y=-.06).tronco(8.3, z=-.01, inclina=28, y=-.06).tronco(9.2, z=-.03, inclina=36, y=-.06)
    g.olha(0, 0, .02, 0).olha(2.8, 0, .02, 0).olha(3.4, *espera).olha(5.1, *cova).olha(7.6, *cova).olha(8.4, 0, .1, .05)
    return g


# ---------------------------------------------------------------------------------------------------- qual gesto, onde
def posto(post, craft, x, y, z, npc='', activity='', seat=0, seatZ=0):
    return dict(post=post, activity=activity, npc=npc, craft=craft, x=x, y=y, z=z, seat=seat, seatZ=seatZ)


POSTOS = [
    # cais
    posto('vida_registro', 'anota_de_pe', 0, 1.14, .30),
    posto('vida_pesagem', 'pesa_carga', 0, .7825, .50),
    posto('vida_peixe', 'limpa_peixe', .0, .88, .50),
    posto('vida_motor', 'conserta_motor', 0, 1.27, .60),
    posto('vida_varal', 'remenda_rede', 0, .88, .16, seat=.45, seatZ=-.30),
    posto('vida_doca', 'move_carga', 0, 0, 0),
    posto('vida_embarque', 'embarca_caixa', 0, .28, 0),
    posto('vida_entrega', 'entrega_caixa', 0, .28, 0),
    posto('vida_barcos', 'boia', .15, -1.47, 2.9),
    # largo, padaria e salão
    posto('vida_pedidos', 'anota_pedido', .03, .97, .50),
    posto('vida_massa', 'amassa', 0, .95, .50),
    posto('vida_pao', 'entrega_pao', 0, .97, .50),
    posto('vida_ovos', 'recolhe_ovos', 0, 0, 0),
    posto('vida_feira', 'arruma_banca', 0, .7825, .50),
    posto('vida_parede', 'chuta_bola', 0, 0, 0),
    posto('vida_enseada', 'desenha', 0, .63, -.06, seat=.42, seatZ=-.30),
    posto('vida_aluna', 'estuda', .03, .745, .37, seat=.44),
    posto('vida_bia', 'estuda', .03, .745, .37, seat=.44),
    posto('vida_aluno', 'estuda', .03, .745, .37, seat=.44),
    posto('vida_roca_cenouras', 'colhe', 0, .15, .42),
    posto('vida_lousa', 'da_aula', .05, 1.48, .44),
    posto('vida_preparo_aula', 'corrige', .02, .81, .48),
    posto('vida_estante', 'guarda_livros', 0, 1.235, .58),
    posto('vida_arquivo', 'cuida_fotos', .04, .80, .52),
    posto('vida_troca', 'carimba_livro', 0, .7825, .48),
    posto('vida_mural', 'afixa_aviso', .0, 1.30, .50),
    # oficina, casas, encosta e ilhota
    posto('vida_reparo', 'aplaina', 0, .88, .56),
    posto('vida_lampiao_largo', 'conserta_lampiao', 0, .48, .44),
    posto('vida_lampiao_igreja', 'conserta_lampiao', 0, .48, .44),
    posto('vida_cisterna', 'conserta_registro', .12, .47, .36),
    posto('vida_cozinha', 'mexe_panela', .08, .79, .58),
    posto('vida_conservas', 'fecha_pote', -.02, .92, .47),
    posto('vida_roca_leiras', 'capina', -.22, .03, 1.0),
    posto('vida_degrau', 'assenta_pedra', .02, .18, .42),
    posto('vida_costura', 'costura', 0, .84, .25, seat=.48),
    posto('vida_remedios', 'separa_remedios', 0, .80, .48),
    posto('vida_visita_helena', 'atende_paciente', 0, .65, .46),
    posto('vida_visita_clara', 'atende_paciente', 0, .65, .46),
    posto('vida_mudas', 'planta', 0, .15, .43, activity='studio_plantar'),
]


def main():
    for g in GESTOS.values():
        for em, peca in ((p['on'], p) for p in g.pecas):
            assert em in ('work', 'left', 'right'), (g.id, em)
    usados = {p['craft'] for p in POSTOS}
    assert usados <= set(GESTOS), usados - set(GESTOS)
    fora = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Freyja/Assets/_Project/Resources/Oficios/gestos.json')
    dados = {'posts': POSTOS, 'motions': [g.dados() for g in GESTOS.values()]}
    linhas = ['{', '"posts": [', ',\n'.join(json.dumps(p, ensure_ascii=False) for p in POSTOS), '],', '"motions": [',
              ',\n'.join(json.dumps(m, ensure_ascii=False) for m in dados['motions']), ']', '}']
    with open(fora, 'w', encoding='utf-8') as f:
        f.write('\n'.join(linhas) + '\n')
    print(len(GESTOS), 'gestos,', len(POSTOS), 'postos,', os.path.getsize(fora) // 1024, 'KB')


if __name__ == '__main__':
    main()
