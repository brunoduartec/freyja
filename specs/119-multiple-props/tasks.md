# Tasks: Vários props e transferência entre encaixes

**Input**: `specs/119-multiple-props/`. **Status**: replanejado em 02/12; não iniciar sem autorização e sem a 128 (v6) na `main`.

## Phase 1: Setup e gates

- [ ] T001 Confirmar 109, 114, 129 e 128 na `main`; fixar o schema v7 na tabela de versões do roadmap; registrar o caso real ("Buscar água e pescar": balde e vara, e balde levado ao poço) e os templates em `quickstart.md`.

## Phase 2: Foundational — v7

- [ ] T002 [P] Testes Node: duas instâncias do mesmo prefab, IDs duplicados, 4 instâncias, eventos simultâneos (ordem estável), transfer válido/inválido, regra de iteração por instância, regressão v1–v6.
- [ ] T003 Estado por instância e transfer em `Tools/FreyjaStudioProof/action-event-state.js`.
- [ ] T004 Validação/canonicalização/export v7 em `server.mjs`.

## Phase 3: US1 — Vários props (P1)

- [ ] T005 [US1] Lista de instâncias; adicionar template (129) como nova instância (até 3, uma por mão) com `source` e aviso de origem desatualizada; ajustar a regra "um prop só" de `template-action.js` (`app.js`, `index.html`, `styles.css`).
- [ ] T006 [US1] Mapa de instâncias no `preview-scene.js`; checagem no navegador (`ui-action-multiprop.check.mjs`): ida/volta, repetição sem acúmulo.
- [ ] T007 [P] [US1] Testes Edit Mode (importador v7) e Play Mode `StudioActionMultiPropTests.cs` (dois props, cancelamento em cada intervalo, falha, desativação, dois NPCs).
- [ ] T008 [US1] `StudioAction.cs`, importador e `NpcUnityActivityPorts.cs` com mapa por execução.
- [ ] T009 [US1] Build Player com fixture de dois props.

## Phase 4: US2 — Transfer (P2)

- [ ] T010 [US2] Evento `transfer` no editor, preview e runtime; testes Play Mode antes/depois da transferência.
- [ ] T011 [US2] Gate de equivalência (relatório da 115); habilitar capacidade `transfer` ou registrar recusa.

## Phase 5: Polish

- [ ] T013 Props atravessando "Ir até" (128): teste Play Mode com dois props e deslocamento entre trechos (`#k`); publicador e `report.md` cobrem o caso.

- [ ] T012 Regressão v1–v5, MCP (116) aceita v7 sem ferramenta nova, README, `git diff --check`, `report.md`.
