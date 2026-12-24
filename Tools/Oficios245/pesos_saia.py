"""Solta das mãos a parte da saia que o rig automático prendeu nelas (spec 245).

python pesos_saia.py arquivo.fbx ... regrava só os pesos (Indexes e Weights de cada Cluster) no próprio arquivo.
Geometria, nomes, ossos, escala e eixos ficam iguais. Rodar de novo não muda nada.
"""
import os
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.join(bpy.utils.resource_path('LOCAL'), 'scripts', 'addons_core'))
from io_scene_fbx import encode_bin, parse_fbx  # noqa: E402

GRAVA = {'Y': 'add_int16', 'C': 'add_char', 'B': 'add_bool', 'I': 'add_int32', 'F': 'add_float32', 'D': 'add_float64', 'L': 'add_int64', 'R': 'add_bytes', 'S': 'add_string',
         'f': 'add_float32_array', 'i': 'add_int32_array', 'd': 'add_float64_array', 'l': 'add_int64_array', 'b': 'add_bool_array', 'c': 'add_byte_array', 'Z': 'add_int8'}
MAO = ('Hand',)
RAIO_CERTO, RAIO_MAO = .045, .085


def copia(e):
    n = encode_bin.FBXElem(e.id)
    for tipo, v in zip(e.props_type.decode(), e.props):
        getattr(n, GRAVA[tipo])(bytes([v]) if tipo == 'C' and not isinstance(v, bytes) else v)
    n.elems = [copia(c) for c in e.elems]
    return n


def acha(e, *nomes):
    for nome in nomes:
        e = next(c for c in e.elems if c.id == nome)
    return e


def segmento(p, a, b):
    u = np.clip((p - a) @ (b - a) / max((b - a) @ (b - a), 1e-9), 0, 1)[:, None]
    return np.linalg.norm(p - (a + u * (b - a)), axis=1)


def corrige(caminho):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=caminho)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    ob = next(o for o in bpy.data.objects if o.type == 'MESH')
    mundo, W = np.array(ob.matrix_world), np.zeros((len(ob.data.vertices), len(ob.vertex_groups)))
    v = np.array([p.co for p in ob.data.vertices]) @ mundo[:3, :3].T + mundo[:3, 3]
    alto = np.ptp(v[:, 2]) / 1.65
    for i, p in enumerate(ob.data.vertices):
        for g in p.groups:
            W[i, g.group] = g.weight
    nome = [g.name for g in ob.vertex_groups]
    osso = {b.name: [np.array(arm.matrix_world @ p) for p in (b.head_local, b.tail_local)] for b in arm.data.bones}
    # vértices no mesmo lugar contam como um só
    _, ix = np.unique(np.round(v / alto * 2e4).astype(int), axis=0, return_inverse=True)
    ix = ix.ravel()
    a = np.array([e.vertices for e in ob.data.edges])
    a = np.unique(np.sort(ix[a], 1), axis=0)
    ruins = np.zeros(len(v), bool)
    for lado in ('Left', 'Right'):
        cols = [i for i, n in enumerate(nome) if lado in n and any(k in n for k in MAO)]
        perto = np.min([segmento(v, *osso[nome[i]]) for i in cols], 0) / alto
        # a mão cresce a partir dos ossos e só passa por vizinhos que ainda cabem nela
        lugar = np.full(ix.max() + 1, 9.)
        np.minimum.at(lugar, ix, perto)
        dentro = lugar < RAIO_CERTO
        while True:
            novo = dentro.copy()
            for p, q in ((0, 1), (1, 0)):
                ok = dentro[a[:, p]] & (lugar[a[:, q]] < RAIO_MAO)
                novo[a[ok, q]] = True
            if (novo == dentro).all():
                break
            dentro = novo
        ruim = (W[:, cols].sum(1) > .02) & ~dentro[ix]
        W[np.ix_(ruim, cols)] = 0
        ruins |= ruim
    if not ruins.any():
        return 0
    # o pano solto herda o peso do pano vizinho que estava certo e depois é alisado
    corpo = [i for i, n in enumerate(nome) if any(k in n for k in ('Hips', 'Spine', 'UpLeg', 'Leg'))]
    certo = np.where(~ruins & (W[:, corpo].sum(1) > .9))[0]
    for i in np.where(ruins)[0]:
        d = np.linalg.norm(v[certo] - v[i], axis=1)
        k = np.argpartition(d, 12)[:12]
        W[i] = (W[certo[k]] / (d[k][:, None] + .01)).sum(0)
    W[ruins] /= np.maximum(W[ruins].sum(1, keepdims=True), 1e-9)
    S = np.zeros((ix.max() + 1, W.shape[1]))
    np.add.at(S, ix, W)
    S /= np.bincount(ix)[:, None]
    solto = np.zeros(len(S), bool)
    solto[ix[ruins]] = True
    grau = np.bincount(a.ravel(), minlength=len(S))
    for _ in range(60):
        m = np.zeros_like(S)
        np.add.at(m, a[:, 0], S[a[:, 1]])
        np.add.at(m, a[:, 1], S[a[:, 0]])
        S[solto] = m[solto] / np.maximum(grau[solto], 1)[:, None]
    W[ruins] = S[ix[ruins]]
    # quatro ossos por vértice, só onde mexeu
    X = W[ruins]
    np.put_along_axis(X, np.argsort(-X, 1)[:, 4:], 0, 1)
    X[X < .004] = 0
    W[ruins] = X / X.sum(1, keepdims=True)

    raiz, versao = parse_fbx.parse(caminho)
    raiz = copia(raiz)
    for d in (e for e in acha(raiz, b'Objects').elems if e.id == b'Deformer'):
        n = next((k for k in nome if k.encode() in bytes(d.props[1])[4:].split(b'\x00')[0:1]), None)
        if n is None:
            continue
        w = W[:, nome.index(n)]
        i = np.nonzero(w)[0]
        for campo, valor in ((b'Indexes', i.astype(np.int32)), (b'Weights', w[i].astype(np.float64))):
            novo = encode_bin.FBXElem(campo)
            (novo.add_int32_array if campo == b'Indexes' else novo.add_float64_array)(valor)
            k = next((k for k, c in enumerate(d.elems) if c.id == campo), None)
            if k is None:
                if len(i):
                    d.elems.append(novo)
            else:
                d.elems[k] = novo
    encode_bin.write(caminho, raiz, versao)
    return int(ruins.sum())


if __name__ == '__main__':
    for c in sys.argv[1:]:
        print('PESOS', os.path.basename(c), corrige(c), 'vértices soltos da mão')
