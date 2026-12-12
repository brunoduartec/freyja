# Spec 203 — Diálogo, coletáveis, calendário, gaivotas e testes na ilha v3 (E6 da migração 196)

**Branch:** `203-interacao-v3` (sobre `202-npcs-v3`, pilha local) · **Data:** 12/12/2026 · **Estado:** rascunho, aguardando aprovação do Bruno · **Depende de:** 202

## Problema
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

## Aceite
1. Conversa com Nuno, Luana e Ivo abre, mostra o texto certo e devolve a NPC à rotina depois.
2. Os 3 coletáveis são coletados e entram no inventário com os mesmos ids; nenhum fica preso em lote ou muro.
3. Calendário e gaivotas funcionam na v3.
4. Os 6 conjuntos de testes de Play Mode das NPCs passam, e o relatório dos testes fica em `evidencias/testes.xml`.
5. Nenhuma referência de `CaisSessionController`, `IslandDialogue`, `IslandInventory` nem `PlayerInteractionPrompt` aponta para `Island023` ou raízes antigas.
6. Console limpo.

## Fora de escopo
Textos novos de diálogo, novos coletáveis, apagar a ilha antiga (E7).
