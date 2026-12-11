# Spec 196 — Descartar a ilha antiga e seguir só com a ilha v3

**Branch:** `196-descartar-ilha-antiga` (sobre `195-paleta-casas`, pilha local, sem push nem merge) · **Data:** 11/12/2026 · **Estado:** rascunho, aguardando aprovação do Bruno
**Pedido:** Bruno, 11/12: "descarte a ilha antiga para seguirmos só com a nova".

## Objetivo
Hoje a `Ilha_Principal` tem as duas ilhas: a antiga (`Island023` e objetos soltos em volta da origem) e a v3 (`Ilha v3 — teste`, em x = 400). O jogo começa na antiga, e `IlhaV3Visita` leva o jogador ao cais da v3. Depois desta entrega, a cena tem só a v3, o jogo começa nela sem desvio, e nada da antiga volta a ser lido.

## Mapa do que existe (levantado no Editor em 11/12)

**Só da ilha antiga (raízes da cena):** `Island023` (terreno, construções, cais, pedras e árvores, mar, Spawn023, grama, guias, meio-fio, `Elenco da ilha 045`, `Moradores060`, vegetação 083, `Armazem_Modular_172`, `Casa_Marcal_173`), `Luzes noturnas da vila`, `Vegetação 032`, `Bote dos visitantes` e `Barco do pescador` (os da raiz; a v3 tem cópias próprias), `Gaivotas da enseada`, `Inventário 065 — coletáveis`, `Waypoints da ilha` (rede de caminhos, registro de locais, agendas e relógio das rotinas dos NPCs), os dois bancos `NPC Integration Bench`, `Smart Object - Pier Fishing` e `StoneWell_CollectWater`.

**Compartilhado, fica:** `Coastal Sun` (relógio dia/noite), `PlayerPrototype`, `Cais Gameplay Camera`, `Controls HUD`, `Cais Session` e a v3 inteira. Os prefabs das casas modulares (inclusive o da Marçal Artur), o kit modular, os materiais da paleta 195, os shaders do mar e os modelos de árvores são usados pela v3 e não serão apagados.

**Referências da parte que fica para a antiga (precisam ser religadas ou retiradas):**
- `CaisSessionController.spawnPoint` → `Spawn023` (passa a ser `Spawn174` da v3).
- `CaisPlayerController.stairRamps` e `StairFootPlacement.stairFlights` → rampas e degraus B3/L3 da antiga (trocar pelas escadarias da v3 ou esvaziar).
- `CaisCameraRig.bendView` → enquadramento da curva do cais antigo.
- `IslandDialogue` → Nuno, Luana e Ivo; `IslandInventory` → 3 coletáveis do cais antigo; `PlayerInteractionPrompt.calendar` → relógio das rotinas em `Waypoints da ilha`.
- A grama e o capim da v3 apontam para 16 luzes de `Luzes noturnas da vila` (passam a usar as luzes da própria v3).

**Código que lê a ilha antiga:** o gerador da v3 (`BuildTerrain174` e `.Ambiente175`) copia da antiga o material do mar, as camadas do terreno, as configurações da grama, as luminárias e os anexos das casas. Também leem a antiga os pilotos `CaisModularPilot`, `ArmazemModularPilot`, `CasaMarcalPilot`, `CoastalGrassAuthoring`, `IslandWaypointSetup`, `IslandDialogueSetup`, `WorldBuilder/Editor/Island023.cs`, e os testes de Play Mode das NPCs (091/132/128), que procuram o Ivo Batista na `Ilha_Principal`.

## Proposta
1. Ligar o que fica à v3: spawn no cais da v3, escadas e câmera da v3, grama com as luzes da v3; `IlhaV3Visita` sai, porque o jogo já começa lá.
2. Apagar da cena todas as raízes da lista "só da ilha antiga".
3. Deixar o gerador da v3 independente: o que ele copiava da antiga passa a vir de assets (material do mar, camadas, configuração da grama e luminárias) ou da própria v3, e rodar o gerador de novo dá o mesmo resultado.
4. Apagar do projeto só os assets e scripts exclusivos da antiga: `Art/Environment/Islands/Island023*`, `WorldBuilder/Island023` e o gerador `Island023.cs`, os pilotos que só servem à antiga e o menu "Alternar ilha atual × v3", depois de conferir que nenhuma outra cena, prefab ou script usa cada um.
5. Atualizar `inventario-interiores` (as construções da antiga saem) e registrar aqui o que foi removido.

## Aceite
1. A `Ilha_Principal` só tem a v3 e os sistemas compartilhados, e o Play Mode começa no cais da v3.
2. Console sem erros depois da compilação e no Play Mode; teste a pé cais → largo → igreja → ruína → mirante sem travar.
3. Rodar o gerador da v3 depois da remoção não dá aviso de "ilha atual ausente" e não muda a ilha.
4. Nenhum prefab, material ou script usado pela v3 é apagado.

## Decisões para o Bruno
- **NPCs e rotinas:** todo o elenco (Nuno, Luana, Ivo e os 11 moradores 060), as agendas, os pontos de rotina, os bancos e o poço vivem na antiga e nunca foram levados para a v3. Proposta: tirar as instâncias da cena junto com a ilha e manter os prefabs, modelos e dados de agenda para colocá-los na v3 em outra spec. Diálogo, coletáveis e calendário ficam sem alvo até lá. Os testes de Play Mode que procuram o Ivo na `Ilha_Principal` passam a usar a `NpcAnimation_Demo` ou ficam marcados como ignorados até a v3 ter NPCs.
- **Outras cenas antigas:** `Ilha_Bruta_003`, `Ilha_Relevo_004/005`, `Cais_Caminhada`, `Cais_Iteracao02` e `Grama_Piloto_078` são protótipos anteriores e ficam fora desta spec, a menos que o Bruno queira apagá-las também.

## Fora de escopo
Levar NPCs, rotinas, diálogos e coletáveis para a v3; mudar a v3 de lugar (continua em x = 400); push e merge na `main`.
