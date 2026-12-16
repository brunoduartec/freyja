# Tasks: Ciclo de vida da ação

**Input**: `specs/114-action-lifecycle/` (spec, plan, data-model).

**Tests**: incluídos — a spec exige contrato, estado de ciclo, Play Mode por fase e Player. Testes vêm antes da implementação em cada fase.

**Status**: planejado; **não iniciar** até o usuário autorizar a implementação e a 109 estar aceita.

## Phase 1: Setup e gates

- [X] T001 Confirmar 109 implementada, aceita e integrada (commits, `specs/109-action-prop-events/report.md`); se faltar, interromper sem alterar código. — Evidência: 109 parcial aceita pelo usuário; registrado em quickstart.md (Gates).
- [X] T002 Registrar em `specs/114-action-lifecycle/quickstart.md` o shape v3 efetivo, o cursor de eventos de `NpcAnimatorBindings.cs` e o comportamento atual de `ActivityExecution.cs` ao expirar durante `play_animation` (teste curto ou leitura com linha). — Evidência: quickstart.md (shape v3, actionEventCursor, ActivityExecution linhas 63–65).
- [X] T003 Escolher e registrar a fixture: clips UAL prontos (entrada/execução/saída), prop balde, NPC de teste fora da `Ilha_Principal`. — Evidência: quickstart.md (PickUp_Table/Interact/FishingThrow01 não-loop; Fishing01_Loop recusado; Punch_Jab ausente).

**Gate**: T001–T003 concluídas.

## Phase 2: Foundational — contrato v4 e estado de ciclo

- [X] T004 [P] Escrever vetores de `data-model.md` em `Tools/FreyjaStudioProof/action-lifecycle-state.test.mjs` (fases, iterações, término com/sem folga, pedido na entrada/saída, count, fronteiras). — Evidência: action-lifecycle-state.test.mjs (22 casos com a regressão de fronteira).
- [X] T005 Implementar `Tools/FreyjaStudioProof/action-lifecycle-state.js` (função pura `resolveLifecycle`) até T004 passar. — Evidência: action-lifecycle-state.js (resolveLifecycle, lifecycleSpan); 22/22.
- [X] T006 [P] Adicionar casos v4 em `Tools/FreyjaStudioProof/server.test.mjs`: válido (3 modos), fases fora de ordem, execução vazia, count inválido, `maxWaitSeconds` fora de (0,30], prop acumulando na iteração, 7 segmentos, regressão v1–v3. — Evidência: server.test.mjs (5 testes v4 + upgrade v2→v4); npm test 90/90.
- [X] T007 Implementar validação/canonicalização/export v4 em `Tools/FreyjaStudioProof/server.mjs` reutilizando a função de invariantes do prop. — Evidência: server.mjs (validateRepeat, validateLifecyclePhases, validateLifecycleEvents; upgrades 1/2/3→4).
- [X] T008 Rodar `npm test` e registrar resultado em `quickstart.md`. — Evidência: npm test 90/90 (linha de base 62/62).

**Checkpoint**: API aceita v4 só quando válido; v1–v3 intactos.

## Phase 3: US1 — Compor fases e repetição (P1)

- [X] T009 [P] [US1] Controles de fase por segmento, modo de repetição, contagem e prazo em `Tools/FreyjaStudioProof/index.html` e `styles.css` (rótulos acessíveis, erros por campo). — Evidência: index.html (fieldset actionLifecycle, phase select por segmento), styles.css.
- [X] T010 [US1] Integrar edição, validação, rascunho e conflito v4 em `Tools/FreyjaStudioProof/app.js`; ação v1–v3 abre sem fases e só vira v4 ao editar fases/repetição. — Evidência: app.js (wantsLifecycle/enableLifecycle, persistActionDefinition v4, abertura v4).
- [X] T011 [US1] Validar no navegador salvar/reabrir/conflito/rejeições; registrar em `quickstart.md`. — Parcial: salvar, reabrir, prazo inválido e revisão preservada no navegador; conflito 412 na UI não exercitado. — Validado em 01/12: conflito 412 pela UI exercitado (`Artifacts/validacao-manual/114-ciclo/23a`, `23b`).

## Phase 4: US2 — Preview de iterações, término e cancelamento (P1)

- [X] T012 [US2] Reprodução por fases/iterações em `Tools/FreyjaStudioProof/preview-scene.js` usando `resolveLifecycle` (janela 1–10, padrão 3), prop único entre iterações. — Evidência: preview-scene.js (setSequenceLifecycle, lifecycleCursor, requestSequenceStop, simulateSequenceCancel).
- [X] T013 [US2] Indicadores de fase/iteração, botão "Pedir término" e "Simular cancelamento" em `app.js`/`index.html`. — Evidência: app.js (sequenceCurrent com fase/iteração, requestStop, simulateCancel, janela 1–10).
- [X] T014 [US2] Criar `Tools/FreyjaStudioProof/ui-action-lifecycle.check.mjs` (seek por fase/iteração, ida/volta com mesma imagem, término com e sem folga, cancelamento, 10 iterações sem duplicar prop) e registrar resultado. — Evidência: ui-action-lifecycle.check.mjs 16/16 (Docker); ui-action-prop-preview 22/22 e ui-action-prop-events 13/13 (regressão).

## Phase 5: US3 — Término pela agenda no Unity (P1)

- [X] T015 [P] [US3] Testes Edit Mode: importação v4, invariantes, rejeições e rollback em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofActionImporterTests.cs`; loader aceita `until` só em `play_animation studio:` (teste de receitas). — Evidência: StudioProofLifecycleTests.cs (15 casos Edit Mode novos passam; Edit Mode completo passou na listagem da linha de base).
- [X] T016 [P] [US3] Testes Play Mode em `Freyja/Assets/_Project/NpcAnimation091/Tests/PlayMode/StudioActionPlaybackTests.cs`: vetores do data-model, `schedule_end` → saída completa, cancelamento em entrada/iteração/saída, falha de troca, desativação, delta que cruza iterações, 10 iterações sem duplicar prop, legado. — Evidência: StudioActionLifecyclePlaybackTests.cs, 6 testes passam (ciclo no binding, cancelamento por fase, count, receita com schedule_end, execuções simultâneas em 2 NPCs, claim/prop por ExecutionId). Play Mode completo 27/27.
- [X] T017 [US3] Serializar fases/repetição em `Freyja/Assets/_Project/Studio/Actions/StudioAction.cs` com leitura v1–v3 como `once`. — Evidência: StudioAction.cs (phase, schemaVersion, repeat, localTimeSeconds); v1–v3 sem alteração de hash.
- [X] T018 [US3] Importar v4 em `StudioProofActionImporter.cs` com as mesmas regras da API e rollback sem escrita parcial. — Evidência: StudioProofActionImporter.cs (ValidatePhases, ValidateRepeat, ValidateLifecycleEvents, Apply v4, StateHash v4).
- [X] T019 [US3] Aceitar `until: "schedule_end"` em `play_animation studio:` em `ActivityRecipeLoader.cs` e `NpcScheduling/Data/execution/recipes.schema.json`. — Evidência: ActivityRecipeLoader.cs e recipes.schema.json (until só em play_animation studio: com schedule_end).
- [X] T020 [US3] Adicionar `IActivityStopPorts` em `ActivityExecutionModels.cs` e o ramo de pedido de término em `ActivityExecution.cs` (sem afetar outros passos). — Evidência: ActivityExecutionModels.cs (IActivityStopPorts) e ActivityExecution.cs (pedido único na expiração, sem cancelar).
- [X] T021 [US3] Cursor fase/iteração e `RequestStop` em `NpcAnimatorBindings.cs`; encaminhamento em `NpcUnityActivityPorts.cs`. — Evidência: StudioActionLifecycle.cs (modelo e entrega incremental), NpcAnimatorBindings.cs (RequestActionStop, AdvanceLifecycle), NpcUnityActivityPorts.cs; compila sem erros.
- [X] T022 [US3] Rodar Edit Mode e Play Mode completos, inspecionar Console; registrar em `quickstart.md`. — Evidência: Edit Mode 113 esperados (98 linha de base + 15 novos), listagem sem falhas; Play Mode 27/27; console sem erros.
- [X] T023 [US3] Build Player com fixture v4 (referências diretas, sem `AssetDatabase`); registrar BuildReport e limitações. — Evidência: build macOS Succeeded, 0 erros, 346 avisos de shader de pacote, ~130 MB; fixture v4 (asset + cena temporária) removida; BuildReport em /tmp/freyja-player-114.

## Phase 6: Polish

- [X] T024 Atualizar `Tools/FreyjaStudioProof/README.md` (fases, repetição, receita com `until`). — Evidência: Tools/FreyjaStudioProof/README.md, seção "Ciclo de vida da ação · API v4 (spec 114)".
- [X] T025 Conferir FR/SC, `git diff --check`, `.meta` de novos arquivos, cena principal intacta; criar `specs/114-action-lifecycle/report.md`. — 01/12: `report.md` gravado pela coordenação após reexecutar npm 90/90, Edit Mode 113/113, Play Mode 27/27; diff limpo; `.meta` versionados; cena fora do diff.

## Dependências

- Gate (T001–T003) → Phase 2 → US1, US2 e US3 (US3 pode correr em paralelo a US1/US2 após T007).
- T005 antes de T012; T017 antes de T018 e T021; T020 antes de T021.
