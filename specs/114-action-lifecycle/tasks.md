# Tasks: Ciclo de vida da ação

**Input**: `specs/114-action-lifecycle/` (spec, plan, data-model).

**Tests**: incluídos — a spec exige contrato, estado de ciclo, Play Mode por fase e Player. Testes vêm antes da implementação em cada fase.

**Status**: planejado; **não iniciar** até o usuário autorizar a implementação e a 109 estar aceita.

## Phase 1: Setup e gates

- [ ] T001 Confirmar 109 implementada, aceita e integrada (commits, `specs/109-action-prop-events/report.md`); se faltar, interromper sem alterar código.
- [ ] T002 Registrar em `specs/114-action-lifecycle/quickstart.md` o shape v3 efetivo, o cursor de eventos de `NpcAnimatorBindings.cs` e o comportamento atual de `ActivityExecution.cs` ao expirar durante `play_animation` (teste curto ou leitura com linha).
- [ ] T003 Escolher e registrar a fixture: clips UAL prontos (entrada/execução/saída), prop balde, NPC de teste fora da `Ilha_Principal`.

**Gate**: T001–T003 concluídas.

## Phase 2: Foundational — contrato v4 e estado de ciclo

- [ ] T004 [P] Escrever vetores de `data-model.md` em `Tools/FreyjaStudioProof/action-lifecycle-state.test.mjs` (fases, iterações, término com/sem folga, pedido na entrada/saída, count, fronteiras).
- [ ] T005 Implementar `Tools/FreyjaStudioProof/action-lifecycle-state.js` (função pura `resolveLifecycle`) até T004 passar.
- [ ] T006 [P] Adicionar casos v4 em `Tools/FreyjaStudioProof/server.test.mjs`: válido (3 modos), fases fora de ordem, execução vazia, count inválido, `maxWaitSeconds` fora de (0,30], prop acumulando na iteração, 7 segmentos, regressão v1–v3.
- [ ] T007 Implementar validação/canonicalização/export v4 em `Tools/FreyjaStudioProof/server.mjs` reutilizando a função de invariantes do prop.
- [ ] T008 Rodar `npm test` e registrar resultado em `quickstart.md`.

**Checkpoint**: API aceita v4 só quando válido; v1–v3 intactos.

## Phase 3: US1 — Compor fases e repetição (P1)

- [ ] T009 [P] [US1] Controles de fase por segmento, modo de repetição, contagem e prazo em `Tools/FreyjaStudioProof/index.html` e `styles.css` (rótulos acessíveis, erros por campo).
- [ ] T010 [US1] Integrar edição, validação, rascunho e conflito v4 em `Tools/FreyjaStudioProof/app.js`; ação v1–v3 abre sem fases e só vira v4 ao editar fases/repetição.
- [ ] T011 [US1] Validar no navegador salvar/reabrir/conflito/rejeições; registrar em `quickstart.md`.

## Phase 4: US2 — Preview de iterações, término e cancelamento (P1)

- [ ] T012 [US2] Reprodução por fases/iterações em `Tools/FreyjaStudioProof/preview-scene.js` usando `resolveLifecycle` (janela 1–10, padrão 3), prop único entre iterações.
- [ ] T013 [US2] Indicadores de fase/iteração, botão "Pedir término" e "Simular cancelamento" em `app.js`/`index.html`.
- [ ] T014 [US2] Criar `Tools/FreyjaStudioProof/ui-action-lifecycle.check.mjs` (seek por fase/iteração, ida/volta com mesma imagem, término com e sem folga, cancelamento, 10 iterações sem duplicar prop) e registrar resultado.

## Phase 5: US3 — Término pela agenda no Unity (P1)

- [ ] T015 [P] [US3] Testes Edit Mode: importação v4, invariantes, rejeições e rollback em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofActionImporterTests.cs`; loader aceita `until` só em `play_animation studio:` (teste de receitas).
- [ ] T016 [P] [US3] Testes Play Mode em `Freyja/Assets/_Project/NpcAnimation091/Tests/PlayMode/StudioActionPlaybackTests.cs`: vetores do data-model, `schedule_end` → saída completa, cancelamento em entrada/iteração/saída, falha de troca, desativação, delta que cruza iterações, 10 iterações sem duplicar prop, legado.
- [ ] T017 [US3] Serializar fases/repetição em `Freyja/Assets/_Project/Studio/Actions/StudioAction.cs` com leitura v1–v3 como `once`.
- [ ] T018 [US3] Importar v4 em `StudioProofActionImporter.cs` com as mesmas regras da API e rollback sem escrita parcial.
- [ ] T019 [US3] Aceitar `until: "schedule_end"` em `play_animation studio:` em `ActivityRecipeLoader.cs` e `NpcScheduling/Data/execution/recipes.schema.json`.
- [ ] T020 [US3] Adicionar `IActivityStopPorts` em `ActivityExecutionModels.cs` e o ramo de pedido de término em `ActivityExecution.cs` (sem afetar outros passos).
- [ ] T021 [US3] Cursor fase/iteração e `RequestStop` em `NpcAnimatorBindings.cs`; encaminhamento em `NpcUnityActivityPorts.cs`.
- [ ] T022 [US3] Rodar Edit Mode e Play Mode completos, inspecionar Console; registrar em `quickstart.md`.
- [ ] T023 [US3] Build Player com fixture v4 (referências diretas, sem `AssetDatabase`); registrar BuildReport e limitações.

## Phase 6: Polish

- [ ] T024 Atualizar `Tools/FreyjaStudioProof/README.md` (fases, repetição, receita com `until`).
- [ ] T025 Conferir FR/SC, `git diff --check`, `.meta` de novos arquivos, cena principal intacta; criar `specs/114-action-lifecycle/report.md`.

## Dependências

- Gate (T001–T003) → Phase 2 → US1, US2 e US3 (US3 pode correr em paralelo a US1/US2 após T007).
- T005 antes de T012; T017 antes de T018 e T021; T020 antes de T021.
