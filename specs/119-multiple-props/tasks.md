# Tasks: Vários props e transferência entre encaixes

**Input**: `specs/119-multiple-props/`. **Status**: planejado; não iniciar sem autorização, sem 109/114 aceitas e sem caso real que precise.

## Phase 1: Setup e gates

- [ ] T001 Confirmar 109 e 114 aceitas; registrar o caso real (dois props ou transferência) e os assets em `quickstart.md`.

## Phase 2: Foundational — v6

- [ ] T002 [P] Testes Node: duas instâncias do mesmo prefab, IDs duplicados, 4 instâncias, eventos simultâneos (ordem estável), transfer válido/inválido, regra de iteração por instância, regressão v1–v5.
- [ ] T003 Estado por instância e transfer em `Tools/FreyjaStudioProof/action-event-state.js`.
- [ ] T004 Validação/canonicalização/export v6 em `server.mjs`.

## Phase 3: US1 — Vários props (P1)

- [ ] T005 [US1] Lista de instâncias, copiar encaixe salvo (`Studio/Attachments`) com `source`, aviso de origem desatualizada (`app.js`, `index.html`, `styles.css`).
- [ ] T006 [US1] Mapa de instâncias no `preview-scene.js`; checagem no navegador (`ui-action-multiprop.check.mjs`): ida/volta, repetição sem acúmulo.
- [ ] T007 [P] [US1] Testes Edit Mode (importador v6) e Play Mode `StudioActionMultiPropTests.cs` (dois props, cancelamento em cada intervalo, falha, desativação, dois NPCs).
- [ ] T008 [US1] `StudioAction.cs`, importador e `NpcUnityActivityPorts.cs` com mapa por execução.
- [ ] T009 [US1] Build Player com fixture de dois props.

## Phase 4: US2 — Transfer (P2)

- [ ] T010 [US2] Evento `transfer` no editor, preview e runtime; testes Play Mode antes/depois da transferência.
- [ ] T011 [US2] Gate de equivalência (relatório da 115); habilitar capacidade `transfer` ou registrar recusa.

## Phase 5: Polish

- [ ] T012 Regressão v1–v5, MCP (116) aceita v6 sem ferramenta nova, README, `git diff --check`, `report.md`.
