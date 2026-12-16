# Spec 203 — Diálogo, coletáveis, calendário, gaivotas e testes na ilha v3 (E6 da migração 196)

**Branch:** `203-interacao-v3` (sobre `202-npcs-v3`, pilha local) · **Data:** 12/12/2026 · **Estado:** aprovada em 15/12/2026 e entregue com as limitações registradas em `tasks.md` · **Depende de:** 202 (revalidada em 15/12, na `main`)

## Situação em 15/12/2026 (o que a migração parcial de 14/12 já fez)
O commit `6ecbdeaa` já religou boa parte da lista. Esta spec passa a cobrir **só o que falta comprovar ou fazer**, sem refazer o que está feito.

| Item | Estado | Evidência / lacuna |
|---|---|---|
| Diálogo (Nuno, Luana, Ivo) | Religado às NPCs da v3 | Smoke abriu e fechou as 3 conversas. **Falta** ver pela câmera real e por input, e a retomada real da rotina. A spec 215 (conversa em coluna) mudou a vista de conversa depois do smoke, então o enquadramento precisa ser reconferido. |
| Coletáveis (3 ids) | Movidos para a v3, ids preservados | Smoke coletou os três. `SamplePosition` achou ponto no NavMesh para os três. **Falta** provar acesso físico a pé e que nenhum fica dentro de lote ou muro. |
| Calendário | Religado | **Falta** conferir em jogo. |
| Gaivotas | Raiz independente, 3 sobrevoos em ≈(366,5–7,−54), sobre a enseada da v3 | **Falta** conferir em jogo. |
| Testes de Play Mode | 4 arquivos ajustados | 41 casos: 37 passam, 0 falham, **4 ignorados** (defeito de limpeza de slot, spec 132). **Falta** decidir o que fazer com os 4 e rodar de novo com a 202 já validada. |
| Varredura de referências | **Não feita** | Nenhuma referência dos 4 sistemas pode apontar para `Island023` ou raízes antigas. |
| Console | **Não comprovado** | Erros recorrentes de metadados do pacote `org.khronos.unitygltf` e um erro de Burst por permissão em `Temp/Burst` ainda a tratar. |

## Problema (original)
Cinco sistemas da `Cais Session` e do HUD ainda apontam para a ilha antiga:
- `IslandDialogue`: `nuno`, `luana`, `ivo` e a lista `routinesPausedInConversation` (Nuno) → NPCs da antiga.
- `IslandInventory.pickups`: 3 coletáveis em `Inventário 065 — coletáveis` (`pier-spool`, `pier-float`, `square-spool`).
- `PlayerInteractionPrompt.calendar` → relógio das rotinas em `Waypoints da ilha/NPC World Integration`.
- `Gaivotas da enseada`: 3 `CoastalGullFlight` sobre a enseada antiga.
- Testes de Play Mode das NPCs (`InteractionTargetPlayModeTests`, `StudioActionGotoPlaybackTests`, `StudioActionMultiPropTests`, `InteractionSlotsConcurrencyTests`, `ToolUseEquivalencePlayModeTests`, `NpcWorldPauseTests`) carregam `Ilha_Principal` e procuram o Ivo e os pontos pelo nome.

## Objetivo
Conversar com os três moradores, coletar os três itens, ver o calendário e as gaivotas, e rodar os testes de Play Mode, tudo na v3 e sem nenhuma referência à antiga.

## Passos
1. **Diálogo:** religar `nuno`, `luana` e `ivo` (e a lista de rotinas pausadas) às NPCs da v3; conferir que o enquadramento da câmera de conversa funciona com as casas e o largo novos.
2. **Coletáveis:** o carretel e a boia do píer vão para o cais de pedra da v3, e o carretel da praça para o largo, em pontos livres do NavMesh e fora de lotes; manter os ids (`pier-spool`, `pier-float`, `square-spool`) para não quebrar progresso e testes.
3. **Calendário:** `PlayerInteractionPrompt.calendar` aponta para o relógio das rotinas da v3.
4. **Gaivotas:** três sobrevoos sobre a enseada da v3, com a mesma configuração.
5. **Testes:** os testes passam a achar o Ivo e os pontos na v3 (o caminho `IslandPath` continua `Ilha_Principal.unity`, que agora só tem a v3) e rodam verdes.

## Decisões que preciso do Bruno
1. **Os 4 testes ignorados** (limpeza de slot, spec 132): aceitar como limitação registrada, ou corrigir o defeito dentro desta entrega? Recomendo registrar e tratar à parte, pois é defeito anterior à migração.
2. **Coletáveis:** confirmar os três pontos atuais — carretel no cais de pedra, boia perto do cais, carretel perto de (403, 7, 6) — ou indicar outros lugares.
3. **Ruído de Console** (gltf sem `.meta`, Burst): tratar aqui ou aceitar "sem erros novos" como critério.

## Aceite
1. Conversa com Nuno, Luana e Ivo abre, mostra o texto certo e devolve a NPC à rotina depois.
2. Os 3 coletáveis são coletados e entram no inventário com os mesmos ids; nenhum fica preso em lote ou muro.
3. Calendário e gaivotas funcionam na v3.
4. Os 6 conjuntos de testes de Play Mode das NPCs passam, e o relatório dos testes fica em `evidencias/testes.xml`.
5. Nenhuma referência de `CaisSessionController`, `IslandDialogue`, `IslandInventory` nem `PlayerInteractionPrompt` aponta para `Island023` ou raízes antigas.
6. Console limpo.

## Fora de escopo
Textos novos de diálogo, novos coletáveis, apagar a ilha antiga (E7).
