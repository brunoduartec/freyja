"""Planta da roça do leste (spec 245): python3 roca.py

Gera Data/Roca245/roca.json, lido pelo menu Freyja/Roça 245 do Editor. Medidas em metros, a partir do meio do campo
(x para leste, z para norte). As peças são de Resources/Oficios/Pecas.fbx, feitas em pecas.py.
"""
import json
import os
import random

AQUI = os.path.dirname(os.path.abspath(__file__))
SAIDA = os.path.join(AQUI, '../../Freyja/Assets/_Project/Data/Roca245/roca.json')
# Mesmo retângulo de "Roça" em specs/174-terreno-ilha-v3/layout.json.
CENTRO, LARGURA, FUNDO, ALTURA = (48.0, .5), 18.0, 14.0, 7.1
PASSO = 1.05      # de um canteiro ao outro: 70 cm de terra e 35 de passagem
TRECHO = 1.9


def monta():
    rng = random.Random(245)
    itens = []

    def poe(nome, x, z, giro=0, escala=1, solido=False):
        itens.append(dict(name=nome, x=round(x, 3), z=round(z, 3), yaw=round(giro, 1), scale=round(escala, 3), solid=solido))

    def quadra(oeste, norte, culturas):
        for i, nome in enumerate(culturas):
            z = (1.30 + PASSO * i) * (1 if norte else -1)
            for k in range(4):
                x = (-1.0 - TRECHO * (k + .5)) if oeste else (1.0 + TRECHO * (k + .5))
                # O trecho repetido vira e muda de tamanho, para a fileira não parecer carimbo.
                poe(nome, x, z, rng.choice((0, 180)))
    # A câmera olha de sudoeste: o baixo fica na frente e o alto no fundo.
    quadra(True, False, ('Leira_Cenoura', 'Leira_Cenoura', 'Leira_Cenoura', 'Leira_Mudas', 'Leira', 'Leira'))
    quadra(False, False, ('Leira_Couve', 'Leira_Couve', 'Leira_Couve', 'Leira_Abobora', 'Leira_Abobora', 'Leira_Abobora'))
    quadra(True, True, ('Leira_Couve', 'Leira_Couve', 'Leira_Tomate', 'Leira_Tomate', 'Leira_Tomate', 'Leira_Tomate'))
    quadra(False, True, ('Leira_Mudas', 'Leira_Milho', 'Leira_Milho', 'Leira_Milho', 'Leira_Milho', 'Leira_Milho'))
    # Cerca nos quatro lados, com a porteira a oeste, no fim da trilha.
    for k in range(9):
        x = -8 + 2 * k
        poe('Cerca', x, 7.45, rng.uniform(-1, 1), solido=True)
        poe('Cerca', x, -7.45, 180 + rng.uniform(-1, 1), solido=True)
    for k in range(7):
        z = -6.4 + 2.13 * k
        poe('Cerca', 9.45, z, 90 + rng.uniform(-1, 1), solido=True)
        if k != 3:
            poe('Cerca', -9.45, z, -90 + rng.uniform(-1, 1), solido=True)
    poe('Espantalho', .0, 3.4, 205, solido=True)
    poe('Barril_Agua', -.05, -6.6, 0, solido=True)
    poe('Carrinho', -7.6, .32, 68, solido=True)
    poe('Cesto', -2.7, -.62, 20)
    return itens


def main():
    itens = monta()
    os.makedirs(os.path.dirname(SAIDA), exist_ok=True)
    cab = dict(x=CENTRO[0], z=CENTRO[1], width=LARGURA, depth=FUNDO, height=ALTURA)
    with open(SAIDA, 'w', encoding='utf-8') as f:
        f.write(json.dumps(cab)[:-1] + ',\n"items": [\n' + ',\n'.join(json.dumps(i) for i in itens) + '\n]}\n')
    print(len(itens), 'peças')


if __name__ == '__main__':
    main()
