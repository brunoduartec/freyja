# Tasks: Passo de deslocamento (goto) na ação

**Input**: `specs/128-action-goto/`. **Status**: replanejado em 01/12 (114, 115, 117, 118, 127 e 129 na `main`); não iniciar sem autorização.

**Regra de progresso**: marcar cada task `[X]` com evidência curta assim que concluída.

## Phase 1: Setup e gates

- [ ] T001 Confirmar 114, 115 e 117 na `main`; fixar o schema v6 (e mover vários props da 119 para v7) na tabela de versões de `specs/backlog/action-composer/README.md`.
- [ ] T002 Fixar as fixtures: "Ir ao cais e pescar" (ponto `pier_fishing_point`, templates Lançar a vara e Pescar com vara) e "Buscar água" (balde, entrega); registrar em `quickstart.md`.

## Phase 2: Foundational — contrato e trechos

- [X] T003 [P] Testes Node em `action-goto.test.mjs` e `server.test.mjs`: destinos por papel e local, gotos adjacentes, goto em loop, `pose` sem `approach`, local inexistente, prop atravessando goto, trechos derivados, revisão estável, regressão v1–v4. Evidência: `action-goto.test.mjs` (14 testes) e `server.test.mjs` (56 testes, com os 7 novos de goto); `npm test` 243/243 (baseline 224); v1–v5 sem regressão.
- [X] T004 Implementar `Tools/FreyjaStudioProof/action-goto.js` e a validação/canonicalização no `server.mjs`. Evidência: `action-goto.js` (destinos, regras, trechos, locais); `validateActionShape`, `validateActionCatalog` e PUT no `server.mjs` (5→6 só com goto; 6→5 só sem goto; v6 exige goto); revisão de v1–v5 inalterada.
- [X] T005 Exportar `locations.json` pelo Unity + teste Edit Mode da exportação. Parte Unity: `Editor/NpcLocationRules/NpcLocationRules.cs` (`BuildExportJson`, 3 testes de exportação) e `Editor/NpcLocations/NpcLocationPointTool.cs` (`ExportLocations`, chamado ao salvar a cena e pelo menu `Freyja/NPC/Exportar locais para o Studio`); gravou `Tools/FreyjaStudioProof/previews/locations.json` com 24 registros (21 novos + 3 existentes). Exportador fica em `NpcLocationPointTool.cs`, não em `StudioProofSourceCatalog.cs`. Rota `GET /api/locations` no Studio não feita (fora desta parte).

## Phase 2b: US4 — Pontos de frente e praia

- [X] T005a [P] Testes Edit Mode do validador (`NpcLocationRulesTests.cs`, 12 testes passam): 21 ids esperados (17 `front_*`, 3 praia, `well_water`), ponto ausente, fora da NavMesh, fora da rede, sem caminho e deslocado (aviso). A verificação de NavMesh/rede/caminho nos 21 pontos da cena foi feita por script em Edit Mode, não como teste automatizado. Original: toda construção com `front_*` na NavMesh, filho da rede e com caminho desde `square_largo`; ponto fora da NavMesh/da rede/sem caminho é diagnosticado; praia com 3 pontos e poço com `well_water`.
- [X] T005b Implementar a ferramenta de Editor (`Freyja/NPC/Criar pontos de frente das construções`, `NpcLocationPointTool.cs`; rodada 1 criou os 21 pontos, rodada 2 manteve todos, idempotente; objetos "Ponto - <id>" em "Waypoints da ilha/Pontos de locais") — original: que cria/atualiza os pontos `front_<id>` das 17 construções e `beach_west/center/east` e `well_water` (ao lado do poço `StoneWell_CollectWater`), registrando-os no `NpcLocationRegistry` (filhos da rede de waypoints, idempotente, preserva ajustes manuais).
- [X] T005c Rodar a ferramenta na `Ilha_Principal`, revisar os pontos no Editor, salvar a cena (diff: 767 linhas adicionadas, 0 removidas) e listar ids em `quickstart.md`. Play Mode: Ivo chegou a `front_igreja`, `front_venda`, `front_B1` e `well_water` (0,18 a 0,19 m do ponto); capturas em `Artifacts/validacao-manual/128-pontos/`. Original:, revisar os pontos no Editor (captura de cada frente), salvar a cena e anexar a lista de ids em `quickstart.md`; Play Mode: o Ivo anda até a frente da Igreja, da Venda, de uma casa e do poço (fixture "Buscar água": ir até `well_water`, pegar o balde, voltar).

## Phase 3: US1 — Compor (P1)

- [X] T006 [US1] "Ir até" no Composer (`app.js`, `index.html`, `styles.css`): inserir, mover, remover, seletor de papel/local, duração estimada. Evidência: fieldset `actionGotoFieldset` (index.html); `insertGoto`, `applyGotoInsertion`, `editGoto` e confirmação inline de upgrade (app.js); `ui-action-goto.check.mjs` 21/21 no Docker.
- [X] T007 [US1] Prévia e timeline: `action-lifecycle-state.js`, `action-timeline.js`, `preview-scene.js` com bloco tracejado e prop atravessando. Evidência: `holdForGoto` (preview-scene.js) segura o quadro do trecho anterior; bloco `goto` tracejado e focável em action-timeline.js e app.js; prop atravessando goto em `action-goto.test.mjs`. Limitação: quadro segurado não conferido por captura visual.
- [X] T008 [US1] MCP aceita goto em `create_action`/`update_action` (schema) e `capture_action` dentro do bloco; smoke atualizado. Evidência: descrições de `create_action`, `update_action` e `capture_action` (mcp-server.mjs); `mcp-actions.smoke.mjs` 21/21 (goto, recusa com campo, captura no deslocamento, limpeza). Id de referência do smoke trocado de `a6d89b19…` (inexistente no repositório) para `00d01a44…`.
- [X] T009 [US1] `ui-action-goto.check.mjs`: compor "Buscar água", salvar, reabrir, recusas, captura. Evidência: `ui-action-goto.check.mjs` 21/21 no Docker (/avancado): "Ir ao cais e pescar" composta pela UI (cancelar e confirmar upgrade, salvar, reabrir, recusas, edição, teclado, captura) e "Buscar água" aberta. Limitação: template "Lançar a vara" trocado por clip FishingThrow01. Outros checks: timeline 18/18, shell 17/17, routine-day 35/35, segment-timing 14/15 (Unity em Play Mode).

## Phase 4: US2 — Publicar (P1)

- [X] T010 [P] [US2] Testes Edit Mode do publicador: receita esperada para cada papel e para local; trecho `until_stop` com `schedule_end`; no-op; diff. Evidência: `StudioActionPublisherGotoTests.cs` (12 testes: alvo, aproximação, pose, entrega, local, dois trechos com `schedule_end` só no final, no-op, diff, recusas `pose_without_approach` e `approach_requires_at_slot`); Edit Mode completo 195/195 aprovados.
- [X] T011 [US2] `StudioAction.cs` + importador: segmento goto e trechos. Evidência: `StudioAction.cs` (`HasGoto`, `Route()`, `PieceSegmentIndices`, campos goto); `StudioProofActionImporter.cs` aceita schema 6 com goto (destino por papel ou local contra `previews/locations.json`, prévia 0,5–30, sem adjacência, sem goto em repetição, pose exige aproximação, evento de prop só em clip); v1–v5 pelos testes existentes. Limitações: sem teste de importação v6 dedicado; regra extra da Unity (com repetição, a Execução vem após o último deslocamento) a conciliar com o Node.
- [X] T012 [US2] `StudioActionPublisher.cs`: compilação em trechos e passos de receita; `ActivityRecipeLoader.cs` e `recipes.schema.json` aceitam `studio:<id>#k`. Evidência: `BuildRoutedRecipe` e `ValidateRoute` (publicador); `StudioActionPublisherWindow.cs` passa a rota; loader valida sufixo `#k` decimal e relaxa a ordem do primeiro `move_to` só em receitas roteadas; publicação real da fixture (`studio_goto_prova`: play#0 → move_to pier → play#1) feita e revertida.

## Phase 5: US3 — Executar (P1)

- [X] T013 [P] [US3] Testes Play Mode: "buscar água" completa com prop na mão durante `move_to`; cancelamento e desativação no caminho; destino inalcançável; legados `collect_water` e `fish`. Evidência: `StudioActionGotoPlaybackTests.cs`, 4/4 (prop atravessa o `move_to` e sai no fim; cancelamento no caminho solta o prop na hora; destino inexistente falha com limpeza; balde até `well_water`), com NavMesh real no Ivo da `Ilha_Principal`; Play Mode completo 46/46. Limitações: desativação no caminho não tem teste próprio; `collect_water` e `fish` cobertos só pela suíte existente, sem teste novo.
- [X] T014 [US3] `NpcUnityActivityPorts.cs` (`#k` no `BeginAnimation`; `BeginMove` já resolve pontos) e `NpcAnimatorBindings.cs` (tocar só o trecho, prop da execução preservado entre trechos). Evidência: `NpcAnimatorBindings.cs` (`TryBeginActionPiece`, índices e eventos do trecho, ciclo só no último trecho); `NpcUnityActivityPorts.cs` (prop por `ExecutionId/studio/<actionId>`, `KeepsProp` até o último trecho, liberação em falha e cancelamento de `move_to`); Play Mode 46/46.
- [ ] T015 [US3] Build Player com a fixture.

## Phase 5b: US5 — Moradores andando pelo mapa

- [ ] T017 Inventário dos 13 humanoides sob `Island023` (componentes, animator, diálogo, animações próprias) e do que cada um precisa para virar NPC do mundo; decidir os que ficam como exceção; registrar em `quickstart.md`.
- [ ] T018 [P] Testes: Edit Mode (cada agenda carrega, sem sobreposição, só pontos/regiões válidos, ids únicos) e Play Mode (os 13 se movem > 5 m em relógio acelerado; Ivo, Helena e Luana inalterados).
- [ ] T019 Integrar os 13 como NPCs do mundo (componentes, ids `world_<nome>`, registro nos providers de agenda da `Ilha_Principal`) e criar as 13 agendas de caminhada variadas.
- [ ] T020 Diálogo e animações próprias: rotina pausa e retoma sem prender o personagem; capturas e medição de desempenho (16 NPCs); exceções documentadas.

## Phase 6: Polish

- [ ] T016 README, `report.md` (com "Para o plano de testes manuais"), `git diff --check`, `.meta`, cena principal intacta.

## Dependências

Gate → Phase 2 → US1 e US2 (paralelas após T004) → US3 (após T012) → US5 (após T014 e T005c).
