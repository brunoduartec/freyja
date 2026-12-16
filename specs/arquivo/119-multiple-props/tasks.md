# Tasks: Vários props e transferência entre encaixes

**Input**: `specs/119-multiple-props/`. **Status**: replanejado em 02/12; não iniciar sem autorização e sem a 128 (v6) na `main`.

## Phase 1: Setup e gates

- [X] T001 Confirmar 109, 114, 129 e 128 na `main`; fixar o schema v7 na tabela de versões do roadmap; registrar o caso real ("Buscar água e pescar": balde e vara, e balde levado ao poço) e os templates em `quickstart.md`. Evidência final: 109, 114, 129 e 128 na `main`; schema v7 e a 119 na tabela do roadmap (README); caso real "Buscar água e pescar" (balde e vara) em `report.md`.

## Phase 2: Foundational — v7

- [X] T002 [P] Testes Node: duas instâncias do mesmo prefab, IDs duplicados, 4 instâncias, eventos simultâneos (ordem estável), transfer válido/inválido, regra de iteração por instância, regressão v1–v6. Evidência: `action-prop-instances.test.mjs` (12), `prop-instances-state.test.mjs`, `server.test.mjs` (v7), `npm test` 273/273 (baseline 245).
- [X] T003 Estado por instância e transfer em `Tools/FreyjaStudioProof/action-event-state.js`. Evidência: `propInstanceStatesAt`, `orderPropEvents` (detach < transfer < attach, depois `propInstanceId`), `checkPropEvents` com regra por instância; testes acima.
- [X] T004 Validação/canonicalização/export v7 em `server.mjs`. Evidência: `props` 2–3, upgrade 5/6→7 só ao adicionar a segunda, volta à v5/v6 ao restar uma, v1–v4 recusam `props`, transfer recusado com motivo enquanto a capacidade está false (testes `server.test.mjs`).

## Phase 3: US1 — Vários props (P1)

- [X] T005 [US1] Lista de instâncias; adicionar template (129) como nova instância (até 3, uma por mão) com `source` e aviso de origem desatualizada; ajustar a regra "um prop só" de `template-action.js` (`app.js`, `index.html`, `styles.css`). Evidência: `planTemplateAddition` (template-fit.js) recusa mesma mão com outro prop e 4ª instância com "só o clip"; `renderPropInstances` com Remover, "Editar no Template" e Atualizar; `ui-action-multiprop.check.mjs` 16/16 (duas instâncias, confirmação v7, salvar, reabrir). Correção: `openActionDefinition` recusava v7 ao reabrir (corrigido em `app.js`).
- [X] T006 [US1] Mapa de instâncias no `preview-scene.js`; checagem no navegador (`ui-action-multiprop.check.mjs`): ida/volta, repetição sem acúmulo. Evidência: `applySequencePropState` por instância (também no ciclo com fases, via tempo da primeira iteração); check 16/16: seek percorre 0/1 de 2 sem "2 de 2", volta ao mesmo estado, repetir não acumula.
- [X] T007 [P] [US1] Testes Edit Mode (importador v7) e Play Mode `StudioActionMultiPropTests.cs` (dois props, cancelamento em cada intervalo, falha, desativação, dois NPCs). Evidência: Edit Mode 221/221 (20 de `StudioProofMultiPropImporterTests`); Play Mode 57/57 na suíte completa (10 de `StudioActionMultiProp*`, incluindo o deslocamento); console sem erro novo.
- [X] T008 [US1] `StudioAction.cs`, importador e `NpcUnityActivityPorts.cs` com mapa por execução. Evidência: `actionProps` por `executionId/studio/<ação>/prop/<instância>`; `ApplyActionEvent` por instância; limpeza idempotente e `CleanupExecution` cancelando pelo token da operação; testes Play Mode verdes.
- [X] T009 [US1] Build Player com fixture de dois props. Evidência final: Build Player macOS da `Ilha_Principal` em 02/12: Succeeded, 0 erros (saída em /tmp apagada); fixture de dois props provada em Play Mode no jogo (`Artifacts/validacao-manual/119-props/`).

## Phase 4: US2 — Transfer (P2)

- [X] T010 [US2] Evento `transfer` no editor, preview e runtime; testes Play Mode antes/depois da transferência. Parte Unity concluída: importador v7 aceita `transfer` (com capacidade aprovada), runtime reparenta com `toFit`, teste Play `TransferMovesLeftPropToRightHandWithDestinationFit` verde. Pendente (não feito aqui): editor e preview. Evidência final: escopo reduzido por decisão: runtime e importador aceitam `transfer` e o teste Play Mode `TransferMovesLeftPropToRightHandWithDestinationFit` passa; sem UI de edição e com a capacidade desabilitada, a API recusa com motivo (report.md). UI e habilitação no backlog.
- [X] T011 [US2] Gate de equivalência (relatório da 115); habilitar capacidade `transfer` ou registrar recusa. Evidência: recusa registrada em `Freyja/Assets/_Project/Studio/Actions/timing-capabilities.json` (`transfer.enabled: false`, nota da T011); API recusa transfer com motivo (teste `server.test.mjs`). Equivalência Unity não medida: habilitar exige o gate.

## Phase 5: Polish

- [X] T013 Props atravessando "Ir até" (128): teste Play Mode com dois props e deslocamento entre trechos (`#k`); publicador e `report.md` cobrem o caso. Parte Play Mode concluída: `StudioActionMultiPropGotoTests.TwoPropsCrossTheGotoAndAreReleasedAtTheEnd` verde. Pendente: publicador e `report.md`. Evidência final: `StudioActionMultiPropGotoTests.TwoPropsCrossTheGotoAndAreReleasedAtTheEnd` (Play Mode) e prova no jogo; publicador cobre a ação v7.

- [X] T012 Regressão v1–v5, MCP (116) aceita v7 sem ferramenta nova, README, `git diff --check`, `report.md`. Evidência final: README e MCP atualizados, regressão v1–v6 coberta (Node 273, Edit 222, Play 57), `git diff --check` limpo, `report.md` escrito.
