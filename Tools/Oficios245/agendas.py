"""Agendas de dia dos moradores (spec 245): python3 agendas.py [--confere]

Troca só a parte das 6h até a noite de cada world_*.json: cada um fica no seu ofício e as trocas de posto são desencontradas.
Depois confere as regras da spec com as posições de posicoes.json (medidas no jogo) e de postos.py.
"""
import json
import math
import os
import re
import sys
from collections import defaultdict

import postos

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Freyja/Assets/_Project/NpcScheduling/Data/npcs/world_integration')
D, V = ('studio_pegar_caixa', 'vida_embarque'), ('studio_depositar_caixa', 'vida_entrega')
# morador: (hora de chegada, atividade, posto)... e a hora de ir para casa
# Lara e Breno dizem onde achar Artur, Nuno, Luana, Ivo e Rosa (244): os cinco já estão no posto às 6h.
DIA = {
    'artur': [('05:53', 'studio_anotar', 'vida_registro'), '18:41'],
    'nuno_pires': [('05:57', 'studio_separar', 'vida_doca'), '18:23'],
    'lidia_pires': [('06:13', 'studio_anotar', 'vida_pesagem'), '18:29'],
    'raul_marcal': [('06:19', 'studio_bancada', 'vida_motor'), '18:53'],
    'andre_gomes': [('06:00', 'studio_pescar', 'vida_barcos'), ('09:13', 'studio_porcoes', 'vida_peixe'), '18:11'],
    'vitor_gomes': [('06:00', 'studio_pescar', 'vida_barcos'), '18:47'],
    'rosa_marcal': [('05:51', 'studio_remendar', 'vida_varal'), '18:17'],
    'caio_marcal': [('06:00', *D), ('07:11', *V), ('08:21', *D), ('09:37', *V), ('10:51', *D), ('12:07', *V), ('13:21', *D), ('14:37', *V), ('15:51', *D), ('17:07', *V), '18:19'],
    'rita_nogueira': [('06:41', 'studio_anotar', 'vida_pedidos'), '18:57'],
    'joana_nogueira': [('06:00', 'studio_amassar', 'vida_massa'), ('16:03', 'studio_atender', 'vida_pao'), ('16:47', 'studio_amassar', 'vida_massa'), '18:37'],
    'dalva_seixas': [('06:11', 'studio_recolher_ovos', 'vida_ovos'), ('11:43', 'studio_atender', 'vida_feira'), '19:31'],
    'tomas_faria': [('07:17', 'studio_estudar', 'vida_aluno'), ('10:41', 'studio_bola', 'vida_parede'), '18:09'],
    'bia_pires': [('07:23', 'studio_estudar', 'vida_bia'), ('11:03', 'studio_desenhar', 'vida_enseada'), '18:07'],
    'duda_neves': [('07:29', 'studio_estudar', 'vida_aluna'), ('10:21', 'studio_colher', 'vida_roca_cenouras'), '18:13'],
    'sara_faria': [('06:53', 'studio_dar_aula', 'vida_lousa'), ('11:19', 'studio_organizar', 'vida_preparo_aula'), '18:43'],
    'luana': [('05:47', 'studio_organizar', 'vida_estante'), '18:51'],
    'amelia_faria': [('06:47', 'studio_organizar', 'vida_arquivo'), '18:33'],
    'teresa': [('06:37', 'studio_atender', 'vida_troca'), '18:27'],
    'cecilia_moura': [('06:43', 'studio_afixar_aviso', 'vida_mural'), '18:49'],
    'nina_marcal': [('06:17', 'studio_bancada', 'vida_reparo'), '18:59'],
    'osvaldo_seixas': [('06:27', 'studio_mureta', 'vida_cisterna'), '18:03'],
    'marina_costa': [('06:33', 'studio_bancada', 'vida_lampiao_largo'), ('12:31', 'studio_bancada', 'vida_lampiao_igreja'), '18:21'],
    'clara_faria': [('06:21', 'studio_porcoes', 'vida_cozinha'), '18:39'],
    'elisa_neves': [('06:09', 'studio_porcoes', 'vida_conservas'), '18:31'],
    'mauro_neves': [('06:01', 'studio_colher', 'vida_roca_leiras'), ('12:53', 'studio_regar', 'vida_roca_mudas'), '18:01'],
    'ivo': [('05:41', 'studio_assentar_pedra', 'vida_degrau'), ('17:00', 'studio_conversar', 'vida_familia'), '19:00'],
    'helena': [('06:49', 'studio_costurar', 'vida_costura'), ('17:00', 'studio_conversar', 'vida_familia'), '19:00'],
    'ines_costa': [('06:51', 'studio_enfermagem', 'vida_remedios'), ('09:19', 'studio_enfermagem', 'vida_visita_helena'), ('12:41', 'studio_enfermagem', 'vida_visita_clara'), ('16:11', 'studio_enfermagem', 'vida_remedios'), '18:27'],
    'joaquim_neves': [('06:00', 'studio_plantar', 'vida_mudas'), ('13:11', 'studio_regar', 'vida_mudas'), '19:00'],
}
AULA = {'vida_aluno', 'vida_bia', 'vida_aluna', 'vida_lousa'}
LINHA = '    {"id": "%s", "start": "%s", "end": "%s", "activityId": "%s"%s}'


def minuto(h):
    return int(h[:2]) * 60 + int(h[3:])


def escreve(nome, dia):
    caminho = os.path.join(RAIZ, 'world_%s.json' % nome)
    texto = open(caminho, encoding='utf-8').read()
    dados = json.loads(texto)
    # A noite continua como era: o primeiro e o último lugar do arquivo.
    noite, volta = dados['entries'][0], dados['entries'][-1]
    alvo = lambda e: ', "targetId": "%s"' % e['targetId'] if 'targetId' in e else ''
    linhas = [LINHA % (noite['id'], '00:00', dia[0][0], noite['activityId'], alvo(noite))]
    vistos = defaultdict(int)
    for i, (hora, atividade, lugar) in enumerate(dia[:-1]):
        fim = dia[i + 1] if isinstance(dia[i + 1], str) else dia[i + 1][0]
        nome_id = '%s_%s' % (lugar, atividade)
        vistos[nome_id] += 1
        if vistos[nome_id] > 1:
            nome_id += '_%d' % vistos[nome_id]
        linhas.append(LINHA % (nome_id, hora, fim, atividade, ', "targetId": "%s"' % lugar))
    linhas.append(LINHA % (volta['id'], dia[-1], '24:00', volta['activityId'], alvo(volta)))
    a, b = texto.index('[') + 1, texto.rindex(']')
    novo = texto[:a] + '\n' + ',\n'.join(linhas) + '\n  ' + texto[b:]
    json.loads(novo)
    if novo != texto:
        open(caminho, 'w', encoding='utf-8').write(novo)


def lugares():
    """Onde cada posto fica no mundo. Quem parte de outro posto herda a posição dele."""
    sitio = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'posicoes.json'), encoding='utf-8'))
    for p in postos.POSTOS:
        base = sitio[p['from']] if p['from'] else [0, 0, 0]
        sitio[p['id']] = [base[0] + (0 if p['from'] else p['x']), base[1] + (0 if p['from'] else p['y']), base[2] + (0 if p['from'] else p['z'])]
    return sitio


def le():
    fora = {}
    for arquivo in sorted(os.listdir(RAIZ)):
        if arquivo.endswith('.json'):
            d = json.load(open(os.path.join(RAIZ, arquivo), encoding='utf-8'))
            fora[d['npcId'][6:]] = [(minuto(e['start']), minuto(e['end']), e['activityId'], e.get('targetId', '')) for e in d['entries']]
    return fora


def confere():
    agendas, sitio, ruins = le(), lugares(), []
    assert len(agendas) == 31, len(agendas)
    trocas = defaultdict(list)
    for nome, dia in agendas.items():
        assert dia[0][0] == 0 and dia[-1][1] == 1440 and all(a[1] == b[0] for a, b in zip(dia, dia[1:])), nome
        for a in dia[1:]:
            trocas[a[0]].append(nome)
        if nome in ('amiga_coral', 'amigo_verde'):
            continue
        usados = {a[3] for a in dia if a[2].startswith('studio_')}
        if len(usados) > (3 if nome == 'ines_costa' else 2):
            ruins.append('%s usa %d postos' % (nome, len(usados)))
        if any(a[2] == 'studio_conversar' for a in dia) and nome not in ('ivo', 'helena'):
            ruins.append(nome + ' conversa em horário de trabalho')
    ruins += ['%02d:%02d trocam %s' % (h // 60, h % 60, ', '.join(n)) for h, n in trocas.items() if 480 <= h <= 1080 and len(n) > 2]
    pior, ocupado = (0,), defaultdict(set)
    for h in range(480, 1081):
        onde = {}
        for nome, dia in agendas.items():
            a = next(a for a in dia if a[0] <= h < a[1])
            if a[2].startswith('studio_'):
                onde[nome] = a[3]
        for lugar in set(onde.values()):
            quem = [n for n, l in onde.items() if l == lugar]
            if len(quem) > 1 and lugar not in ('vida_familia', 'vida_vizinha', 'vida_visitantes', 'vida_barcos'):
                ruins.append('%s com %s às %d' % (lugar, quem, h))
        for nome, lugar in onde.items():
            perto = [n for n, l in onde.items() if math.dist(sitio[l][::2], sitio[lugar][::2]) <= 6 and abs(sitio[l][1] - sitio[lugar][1]) < 3]
            if lugar in AULA or sum(onde[n] in AULA for n in perto) > 1:
                continue
            if len(perto) > pior[0]:
                pior = (len(perto), '%02d:%02d' % (h // 60, h % 60), nome, perto)
            if len(perto) > 4:
                ocupado[tuple(sorted(perto))].add(h)
    ruins += ['juntos %s de %d a %d' % (', '.join(g), min(t), max(t)) for g, t in ocupado.items()]
    print('maior grupo em 6 m fora da aula, das 8h às 18h:', pior)
    print('mais trocas no mesmo minuto:', max(len(n) for h, n in trocas.items() if 480 <= h <= 1080))
    return ruins


if __name__ == '__main__':
    if '--confere' not in sys.argv:
        assert len(DIA) == 29
        for quem, dia in DIA.items():
            escreve(quem, dia)
    falhas = confere()
    print('\n'.join(falhas) or 'sem falhas')
    sys.exit(bool(falhas))
