# Tasks: Biblioteca de ações e timeline visual

**Input**: `specs/117-action-library-timeline/`. **Status**: planejado; não iniciar sem autorização e sem a 114 aceita.

## Phase 1: Setup

- [ ] T001 Confirmar 114 aceita; criar 5 ações de fixture (v1–v4) via API e registrar em `specs/117-action-library-timeline/quickstart.md`.

## Phase 2: Foundational — rotas

- [ ] T002 [P] Testes em `Tools/FreyjaStudioProof/server.test.mjs`: lista paginada/filtrada, ação obsoleta marcada, duplicação com IDs novos e vínculos preservados, duplicação inválida não grava.
- [ ] T003 Implementar `GET /api/actions` e `POST /api/actions/{id}/duplicate` em `server.mjs`.
- [ ] T004 [P] Teste e generalização de `moveSequenceSegment` para índice alvo em `action-sequence-state.js` (+ teste), respeitando contiguidade de fases.

## Phase 3: US1 — Lista, busca, duplicar (P1)

- [ ] T005 [US1] Lista, busca, abrir e duplicar na área Ação (`index.html`, `app.js`, `styles.css`), substituindo "Abrir por ID" como caminho principal (mantê-lo como avançado).
- [ ] T006 [US1] Diálogo de rascunho pendente ao trocar de ação (reusar `leaveDialog`).

## Phase 4: US2 — Timeline (P2)

- [ ] T007 [P] [US2] Criar `Tools/FreyjaStudioProof/action-timeline.js` + `.test.mjs` (larguras, posição do playhead, faixas por fase, presença do prop via estado de eventos/ciclo).
- [ ] T008 [US2] Renderizar timeline com DnD por Pointer Events e teclado (mesma operação), anúncios `aria-live`.
- [ ] T009 [US2] Marcadores de evento arrastáveis/numéricos com recusa fora do segmento; botão Parar.
- [ ] T010 [US2] Criar `Tools/FreyjaStudioProof/ui-action-timeline.check.mjs` (lista ≤3 interações, duplicar, DnD = teclado, marcador, Parar, eventos preservados) e registrar resultado.

## Phase 5: Polish

- [ ] T011 Regressão: `npm test`, checks 107/114 no navegador, Edit Mode rápido; `git diff --check`; README; `report.md`.

## Dependências

T001 → Phase 2 → US1; T004 e T007 antes de T008.
