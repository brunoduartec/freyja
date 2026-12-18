# Plano — 224 Todas as portas visíveis

## Abordagem
Uma ferramenta de Editor aplica cada etapa de forma repetível, a partir de uma tabela de mudanças. A cena é alterada só pela ferramenta, ou à mão onde ela não alcança (muro, detalhes de caminho). Cada etapa termina com auditoria, Play Mode, capturas e avaliação do usuário antes da seguinte.

## Ferramenta: `Editor/DoorVisibility224/DoorVisibility224.cs`
- Menus em `Freyja/Portas visíveis/`: `Simular etapa N` (relatório, sem alterar nada) e `Aplicar etapa N`. Recusa rodar no Play Mode ou fora da Ilha_Principal.
- **Tabela:** para cada construção, o nome, o giro, o deslocamento, ou um novo centro e piso, e as áreas de terreno a aplainar. Os valores vêm da simulação de 18/12.
- **Giro e deslocamento:** a construção inteira gira em torno do centro da planta. Antes de aplicar, a ferramenta confere a rotação atual e, se a etapa já estiver aplicada, não faz nada.
- **Pontos dos moradores:** os pontos de `SmartObject.slots` e de `NpcLocationRegistry` que já são filhos da construção acompanham o giro. Os que não são filhos e estão na planta ou até 3 m da porta antiga recebem a mesma transformação. O relatório lista todos que mudaram.
- **Terreno:** aplaina retângulos com uma transição de 1,5 m, por `TerrainData.SetHeights`, nas áreas da tabela: a frente da Igreja, os lotes da Faria e da Batista e o patamar antigo da Faria. Fora isso, não mexe no terreno.
- **Caminho até a porta:** para cada porta, mesmo das construções que não se movem, procura o trecho de rua mais próximo, só por terreno livre e sem atravessar construções. Pinta nessa rota uma faixa de 1,5 m com a camada `Terra`, ou `Paving` quando a rua de chegada é calçada. Não repinta caminho que já existe.
- **Navegação:** refaz o `NavegacaoV3`. Antes disso, T001 decide entre usar o `IslandWaypointSetup.Generate` inteiro ou só a parte do NavMesh.
- **Desfazer:** Undo para os transforms. Antes de cada etapa, a ferramenta guarda um backup do `TerrainData`.

## Auditoria (`FixedCameraAudit`)
- A entrada principal passa a ser escolhida pelos marcadores `Entrada` e `Rampa da entrada`, antes da porta mais próxima da câmera.
- A visão da porta é medida com 3 raios, como na simulação.
- Nova seção "Caminho até a porta": segue as camadas `Terra` e `Paving` (peso acima de 0,5), da soleira até a rede de ruas, e lista as portas sem ligação.
- A linha de base é gerada de novo antes da etapa 1.

## Riscos
- `IslandWaypointSetup.Generate` lê os lotes do `layout.json` (spec 174) e pode posicionar os waypoints das portas pelo lote antigo. T001 confere isso.
- Objetos sem colisor, como plantas, postes e cercas, podem ficar dentro dos lotes novos. Eles serão conferidos pela câmera e movidos à mão.
- A Faria muda 11 m de lugar. Quintal, horta e objetos soltos ligados a ela precisam ir junto, e o inventário do interior continua o mesmo.
- O terreno é compartilhado. O aplainamento fica limitado aos retângulos da tabela, sem rodar `BuildTerrain174.Build`.

## Verificação por etapa
Compilar e checar o Console. Rodar a auditoria: as portas da etapa com visão 3/3 e caminho até a rua, o chão escondido até 7,8% e os pontos encobertos até 27. No Play Mode, entrar em cada construção alterada e conversar com um morador. Fazer capturas antes e depois na câmera real. Por fim, atualizar `testes-manuais.md`.
