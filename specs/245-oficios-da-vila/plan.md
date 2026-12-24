# 245 · Plano

## Movimento

- `PoseBlend` guarda a última pose e dissolve a diferença quando o clipe troca, o laço recomeça ou a ação começa e termina. `NaturalStance` aproxima os pés nos clipes largos.
- `IslandWaypointWalker.Step`: o trecho entre a navegação e o posto é andado, na chegada e na saída.

## Ofícios

- **Gestos** em `Resources/Oficios/gestos.json`, gerados por `Tools/Oficios245/gestos.py`: caminhos das mãos, do corpo e do olhar em metros, a partir do ponto de trabalho. `CraftPerformer` move o corpo e encaixa as mãos por cima da pose parada. As peças seguem a mão ou a mesa, e `CraftEffects` solta poucos grãos no momento do gesto, só perto de Nilo.
- **Peças** num só modelo e num só material, `Resources/Oficios/Pecas.fbx`, gerado por `pecas.py` (79 peças).
- **Postos** em `Resources/Oficios/postos.json`, gerados por `postos.py`. `WorkplaceCatalog` acerta cada um ao começar o jogo: para na distância certa do móvel, mede o chão e o tampo, põe a mobília e guarda a louça enquanto alguém trabalha. O prefab `IslandWorkplaces` não muda.
- **Agendas** geradas e conferidas por `agendas.py`. Lara e Breno não mudam. Exceções em `Resources/Agendas` entram sem ligação na cena; a de Mauro vale até o recado da M01.
- Nas cinematics, a mobília de rua dentro do raio some com os moradores.

## Roça do leste

- `Freyja/Roça 245/Montar a roça do leste` alarga o terreno da cena, pinta, planta `Data/Roca245/roca.json` (de `roca.py`), tira o capim e refaz a malha de caminhada. Pode repetir. `BuildTerrain174` usa a mesma conta, então regerar a ilha mantém o campo.

## Riscos

- Tudo foi escrito sem o Unity. Encaixe dos postos, colisões e custo só se confirmam no Mac. Posto que não acha o móvel avisa no Console e fica onde o arquivo diz.
- O mapa do caderno ainda mostra a costa antiga. Refazer com `Freyja/Mapa/Exportar camadas do desenho` e `Source/Mapa/tinta.py`, e só então criar o lugar “Roça” em `InvestigationMap`.
