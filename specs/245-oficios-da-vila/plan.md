# 245 · Plano

*Etapa 1. As etapas 2 a 4 são planejadas depois da avaliação da anterior.*

## Transições

- `PoseBlend` guarda a última pose exibida quando o clipe troca, o laço recomeça, a ação começa ou termina. A diferença para a pose nova some aos poucos, com o clipe novo já em movimento. A duração cresce com a distância da mão.
- `NaturalStance` aproxima os pés de quem trabalha em pé. Vale para todos os clipes largos, sem trocar nenhum. Sentar, ajoelhar e andar não mudam.
- Ordem a cada quadro: apoio no chão, postura, transição e, por último, a mão no ponto de contato.

## Chegada e saída do posto

- `IslandWaypointWalker.Step`: o trecho entre a navegação e o posto passa a ser andado, na chegada e na saída. Hoje o morador pula até 1,35 m ao chegar e até 0,75 m ao sair.

## Agendas e postos

- Agendas novas em `NpcScheduling/Data/npcs/world_integration`. Lara e Breno não mudam.
- Seis postos novos em `IslandWorkplaces`: doca (Nuno e Caio), varal (Rosa), troca de livros (Teresa), enseada (Bia) e dois lampiões (Marina). Outros cinco recebem uma atividade a mais.
- Os postos são montados por `Freyja/Rotinas/Montar postos da 245`, com a ilha aberta. A ferramenta procura chão, caminho e espaço livre em volta e avisa o que não coube. Depois disso, os pontos podem ser ajustados à mão, e rodar de novo não os move.
- Caio anda entre a doca e a venda em ciclos de 90 minutos do jogo. A caixa só aparece ao pegar e ao pousar. Levá-la no caminho é da etapa 2.

## Riscos

- Tudo foi escrito sem o Unity. Importação, encaixe dos postos e Play Mode dependem do Mac.
- Sem os postos montados, seis moradores ficam em casa. O teste de agendas acusa e indica o menu.
- `WorldEventTests` e o guia da M01 dependem de Caio e de Lara: manter o desvio de Caio para a horta e o ponto `vida_vizinha`.
