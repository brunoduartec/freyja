"""Postos de ofício (spec 245): python3 postos.py

Gera Resources/Oficios/postos.json, lido por WorkplaceCatalog ao começar o jogo. Um posto parte de outro (de=) ou do mundo.
Giro 0 olha para +z (norte); 90, para +x (leste). Medidas em metros. As peças contam a partir da pose de quem trabalha.
"""
import json
import os

import gestos
import roca

SAIDA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Freyja/Assets/_Project/Resources/Oficios/postos.json')
POSTOS, PECAS = [], []


def posto(id, atividade, lugar=(0, 0, 0), giro=0, de='', frente=0, altura=0, chao=False, senta=False, limpa=0, miudo=0, outra=''):
    POSTOS.append(dict(id=id, region='oficios', **{'from': de}, x=lugar[0], y=lugar[1], z=lugar[2], yaw=giro, activities=[a for a in (atividade, outra) if a],
                       edge=frente, edgeHeight=altura, ground=chao, sits=senta, clear=limpa, small=miudo))


def peca(nome, x, y, z, giro=0, inclina=0, escala=1, troca=0, firme=True, contorna=False):
    PECAS.append(dict(post=POSTOS[-1]['id'], name=nome, x=x, y=y, z=z, yaw=giro, pitch=inclina, scale=escala, replaces=troca, solid=firme, carve=contorna))


def campo(x, z):
    """Do meio da roça para o mundo."""
    return 400 + roca.CENTRO[0] + x, roca.ALTURA, roca.CENTRO[1] + z


# ---------- cais ----------
# No galpão já ficam Artur, Raul e André. A balança vai para a beira do cais, onde a carga passa.
posto('vida_pesagem', 'studio_anotar', (389.0, .90, -45.95), 165, chao=True)
peca('Mesa', 0, 0, .50, contorna=True)
peca('Saco', -.95, 0, .45, 30, escala=3.2)
peca('Saco', -1.0, 0, -.12, 110, escala=3.0)
posto('vida_peixe', 'studio_porcoes', de='vida_peixe', frente=.30, altura=.84, limpa=.45)
# A mesa de triagem já tem caixas: a tábua fica sobre a de peixe.
peca('Tabua_Massa', .02, .844, .56, escala=.6, firme=False)
posto('vida_doca', 'studio_separar', (382.0, .90, -45.6), 20, chao=True)
for lado in (-1, 1):
    peca('Estrado', .34 * lado, 0, .52, 34 * lado, escala=.7, contorna=True)
    peca('Caixa', .34 * lado, .11, .48, 34 * lado)
posto('vida_embarque', 'studio_pegar_caixa', (385.7, .90, -45.95), 190, chao=True)
peca('Caixa', 0, 0, .49, 4, contorna=True)
peca('Caixa', .56, 0, .62, -18)
posto('vida_entrega', 'studio_depositar_caixa', (388.4, 7.04, -2.55), 0, chao=True)
peca('Caixa', 0, 0, .49, 4)
posto('vida_varal', 'studio_remendar', (410.2, 1.54, -37.32), 0, chao=True, senta=True)
peca('Banco', 0, 0, -.31)
posto('vida_enseada', 'studio_desenhar', (377.3, .97, -46.3), 215, chao=True, senta=True)
peca('Banco', 0, 0, -.31, escala=.93)

# ---------- largo, venda e padaria ----------
posto('vida_pedidos', 'studio_anotar', de='vida_pedidos', frente=.30, altura=.90, limpa=.32)
posto('vida_pao', 'studio_atender', (393.25, 7.175, .18), 0, frente=.30, altura=.90, limpa=.52)
posto('vida_massa', 'studio_amassar', (.30, 0, 0), de='vida_massa', frente=.17, altura=.96, limpa=.50, miudo=.95)
peca('Tabua_Massa', 0, .95, .50, firme=False)
posto('vida_feira', 'studio_atender', (396.0, 7.04, -2.4), 180, chao=True)
peca('Mesa', 0, 0, .50, contorna=True)
posto('vida_troca', 'studio_atender', (405.2, 7.04, -6.4), 240, chao=True)
peca('Mesa', 0, 0, .48, contorna=True)
posto('vida_parede', 'studio_bola', (407.13, 7.04, -1.6), 90, chao=True, frente=2.48, altura=.3)

# ---------- salão ----------
posto('vida_lousa', 'studio_dar_aula', (415.76, 7.175, -1.15), 90)
posto('vida_estante', 'studio_organizar', (412.89, 7.175, -6.87), 90)
peca('Estante', 0, 0, .64, troca=.12)
# Mais para a esquerda, para o álbum caber na mesa.
posto('vida_arquivo', 'studio_organizar', (-.13, 0, 0), de='vida_arquivo', frente=.32, altura=.75, limpa=.45)

# Mais para a esquerda, onde a placa do mural está livre: em frente ao ponto antigo há um cartaz.
posto('vida_mural', 'studio_afixar_aviso', (-.30, 0, 0), de='vida_mural')

# O ponto dos alunos ficava acima do banco, cada um numa altura.
for id, desce in (('vida_bia', .065), ('vida_aluna', .049), ('vida_aluno', .119)):
    posto(id, 'studio_estudar', (0, -desce, 0), de=id)
# A mesa da professora só tem meio metro de altura: à tarde ela corrige sentada numa carteira vazia.
posto('vida_preparo_aula', 'studio_organizar', de='vida_aluna', senta=True)

# ---------- casas, oficina e consertos ----------
posto('vida_reparo', 'studio_bancada', de='vida_reparo', frente=.36, altura=.84, limpa=.50)
posto('vida_lampiao_largo', 'studio_bancada', (393.05, 5.9, -16.09), 300, chao=True)
peca('Caixote', 0, 0, .47, contorna=True)
peca('Escada', -.45, 0, .70, 0, 11, firme=False)
posto('vida_lampiao_igreja', 'studio_bancada', (388.71, 13.7, 16.87), 53, chao=True)
peca('Caixote', 0, 0, .47, contorna=True)
peca('Escada', -.45, 0, .70, 0, 11, firme=False)
posto('vida_cisterna', 'studio_mureta', (0, 0, .04), de='vida_cisterna', chao=True)
# O registro fica no pé do poço de telhado vermelho que já está na cena.
peca('Registro', .12, 0, .36, firme=False)
posto('vida_cozinha', 'studio_porcoes', de='vida_cozinha', frente=.38, altura=.75, limpa=.42)
posto('vida_conservas', 'studio_porcoes', de='vida_conservas', frente=.27, altura=.88, limpa=.45)
posto('vida_degrau', 'studio_assentar_pedra', de='vida_degrau')
peca('Degrau', 0, 0, .58)
# A cadeira da máquina fica apertada contra o manequim: Helena ganha um banco perto da porta, onde há luz.
posto('vida_costura', 'studio_costurar', (368.1, 15.68, 24.55), 230, senta=True)
peca('Banco', 0, 0, -.02, escala=1.07)
# A bancada de frascos já está cheia de potes: a enfermeira separa os remédios na mesa da casa.
posto('vida_remedios', 'studio_enfermagem', (368.35, 18.425, 35.10), 180, limpa=.42)
posto('vida_visita_helena', 'studio_enfermagem', (366.85, 15.68, 23.55), 54)
peca('Caixote', 0, 0, .48, escala=1.35, firme=False)
# A sala ao norte da mesa grande não tem passagem: a visita é no cômodo ao lado da cozinha.
posto('vida_visita_clara', 'studio_enfermagem', (374.75, 9.92, 2.9), 90)
peca('Caixote', 0, 0, .48, escala=1.35, firme=False)

# ---------- galinheiro, roça e ilhota ----------
posto('vida_ovos', 'studio_recolher_ovos', de='vida_ovos')
peca('Caixa', .05, 0, .45, firme=False)
# Os canteiros da roça são postos na cena por Freyja/Roça 245, a partir de roca.py.
posto('vida_roca_cenouras', 'studio_colher', campo(-3.85, -.85), 180, chao=True)
posto('vida_roca_mudas', 'studio_regar', campo(-5.75, -3.92), 180, chao=True)
posto('vida_roca_leiras', 'studio_colher', campo(-3.2, -4.90), 180, chao=True)
posto('vida_mudas', 'studio_plantar', de='vida_mudas', chao=True, outra='studio_regar')
for i, z in enumerate((.46, 1.51)):
    peca(('Leira_Mudas', 'Leira_Cenoura')[i], 0, 0, z, troca=.30, firme=False)


def main():
    postos = {p['id'] for p in POSTOS}
    assert len(postos) == len(POSTOS), 'posto repetido'
    # Regar usa o clipe que já era bom; o resto dos postos novos precisa de um gesto.
    sem = postos - {p['post'] for p in gestos.POSTOS} - {'vida_roca_mudas'}
    assert not sem, sem
    linhas = ['{', '"posts": [', ',\n'.join(json.dumps(p, ensure_ascii=False) for p in POSTOS), '],', '"pieces": [',
              ',\n'.join(json.dumps(p, ensure_ascii=False) for p in PECAS), ']', '}']
    with open(SAIDA, 'w', encoding='utf-8') as f:
        f.write('\n'.join(linhas) + '\n')
    print(len(POSTOS), 'postos,', len(PECAS), 'peças')


if __name__ == '__main__':
    main()
