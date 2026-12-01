# Tasks: Biblioteca de ações e timeline visual

**Input**: `specs/117-action-library-timeline/`. **Status**: planejado; não iniciar sem autorização e sem a 114 aceita.

## Phase 1: Setup

- [X] T001 Confirmar 114 aceita; criar 5 ações de fixture (v1–v4) via API e registrar em `specs/117-action-library-timeline/quickstart.md`. Evidência: gate confirmado pelo usuário (114 aceita e integrada); 5 fixtures criadas com HTTP 201 (v1, v2, v3, v4 contagem, v4 balde até parar), IDs em `quickstart.md`.

## Phase 2: Foundational — rotas

- [X] T002 [P] Testes em `Tools/FreyjaStudioProof/server.test.mjs`: lista paginada/filtrada, ação obsoleta marcada, duplicação com IDs novos e vínculos preservados, duplicação inválida não grava. Evidência: 3 testes novos escritos, vermelhos antes da implementação e verdes depois (server.test.mjs 40/40).
- [X] T003 Ampliar o resumo de `GET /api/actions` (rig, repetição, data, obsoleta) e conferir `POST /api/actions/{id}/duplicate` (já criados na 116) em `server.mjs`. Evidência: resumo com `rig`, `repeatMode`, `updatedAt` (mtime), `stale`; cursor keyset por nome+id; duplicação remapeia IDs de ação, segmentos, prop e eventos e resolve "(cópia 2)"; cópia inválida não grava (server.test.mjs 40/40).
- [X] T003a [P] Testes de exclusão em `server.test.mjs`: sem `If-Match` 428, revisão antiga 412, publicada 409, importada 409, sucesso remove JSON e `.meta`, listar não mostra mais. Evidência: teste "exclusão exige If-Match..." incluindo 503 sem receitas legíveis; verde.
- [X] T003b Implementar `DELETE /api/actions/{id}` em `server.mjs` e ferramenta MCP `delete_action` em `mcp-server.mjs` (+ teste em `mcp-server.test.mjs`); ajustar `compose.yaml` se precisar montar `recipes.json` somente leitura. Evidência: `npm test` 139/139; `mcp-actions.smoke.mjs` ao vivo 12/12 (inclui 409 da ação real a6d89 e limpeza com `delete_action`); compose monta `execution/` e `Studio/Actions/` somente leitura (decisão fora do plano, ver relatório).
- [X] T004 [P] Teste e generalização de `moveSequenceSegment` para índice alvo em `action-sequence-state.js` (+ teste), respeitando contiguidade de fases. Evidência: `action-sequence-state.test.mjs` 12/12 (índice alvo, equivalência de operação, recusa de quebra de fase); botões de app.js usam `reorderSequenceSegment`.

## Phase 3: US1 — Lista, busca, duplicar (P1)

- [X] T005 [US1] Lista, busca, abrir e duplicar na área Ação (`index.html`, `app.js`, `styles.css`), substituindo "Abrir por ID" como caminho principal (mantê-lo como avançado). Evidência: `#actionLibrary` com busca por nome e "Carregar mais"; "Abrir por ID" em `<details id="actionAdvanced">`; checks `ui-action-timeline` (busca → abrir em 2 interações; duplicar) e `ui-action-lifecycle` 16/16 e `ui-action-prop-events` 13/13 após abrir o bloco avançado nos checks.
- [X] T006 [US1] Diálogo de rascunho pendente ao trocar de ação (reusar `leaveDialog`) e botão Excluir com confirmação e mensagem clara quando a ação está publicada/importada. Evidência: `leaveActionDraft` reusa `confirmLeave({title, message})` (continuar, descartar, salvar); `#actionDeleteDialog` confirma; 409 mostra a mensagem do servidor na lista (exclusão da ação publicada coberta por `mcp-actions.smoke.mjs` e pelo teste de servidor). Exclusão de ação na UI exercitada só pela rota; o clique no botão fica para o plano manual.

## Phase 4: US2 — Timeline (P2)

- [X] T007 [P] [US2] Criar `Tools/FreyjaStudioProof/action-timeline.js` + `.test.mjs`: layout puro das faixas Fase/Animação/Prop/Eventos (larguras, iterações esmaecidas na janela, intervalos de presença do prop incluindo desanexo sintético no corte, posição do playhead e da linha de término), seguindo `docs/freyja-studio/ACTION_TIMELINE_VISUAL_STUDY.md`. Evidência: `action-timeline.test.mjs` 11/11 (proporções, iterações esmaecidas, selo de repetição, intervalos do prop, desanexo sintético no corte, playhead igual a `resolveLifecycle`, marcadores, recusa de marcador fora do segmento). Desvio: o módulo foi escrito antes do teste, registrado em "decisão fora do plano".
- [X] T008 [US2] Renderizar as faixas em DOM (referência visual: `docs/freyja-studio/action-timeline-mockup.html`), com DnD de clips por Pointer Events e teclado (mesma operação; só a 1ª iteração é editável), inspetor do item selecionado e anúncios `aria-live`. Evidência: faixas Fase/Animação/Prop/Eventos em DOM (`renderActionTimeline`), clips com Pointer Events e setas (`moveClipTo`, `reorderSequenceSegment`), inspetor e status `aria-live`; check `ui-action-timeline` 18/18 (teclado = arrastar na mesma ordem; recusa por fase). Ajuste visual: `#actionTimeline` movida para a coluna da prévia, abaixo da reprodução (`data-workspace="action"`); marcadores de iterações seguintes sem rótulo (losango pequeno). Evidência em 1600 px com a ação real `a6d89…` (`/tmp/freyja-evidence/117-timeline-full.png`): Entrada, Loop e Saída inteiras dentro da faixa, `scrollWidth` = `clientWidth` (sem rolagem horizontal). Checks: timeline 18/18, workspaces 32/32, shell 17/17, lifecycle 16/16, prop-preview 22/22; `npm test` 150/150.
- [X] T009 [US2] Marcadores de evento arrastáveis/numéricos com recusa fora do segmento; botão Parar. Evidência: `moveEventLocalTime` (1 ms, recusa fora do segmento, testado); marcador arrastável e campo numérico no inspetor; `#timelineStop` volta o playhead a 0 e pausa, mantendo o rascunho; check `ui-action-timeline` (recusa digitada, recusa arrastada, gravação, Parar).
- [X] T010 [US2] Criar `Tools/FreyjaStudioProof/ui-action-timeline.check.mjs` (lista ≤3 interações, duplicar, DnD = teclado, marcador, Parar, eventos preservados) e registrar resultado. Evidência: `ui-action-timeline.check.mjs` contra o Docker: 18/18 (cria a ação pela API, busca e abre, duplica, reordena por teclado e arrastar, recusa quebra de fase, marcador digitado e arrastado, Parar, eventos preservados; apaga as duas ações ao final).

## Phase 5: Polish

- [X] T011 Regressão: evidência — `npm test` 150/150; checks em `/avancado`: lifecycle 16/16, prop-events 13/13, prop-preview 22/22, save-apply 20/20, shell 17/17, workspaces 32/32, sequence-playback 38/39 (oscilação prévia), timeline 18/18; `mcp-actions.smoke` 12/12 ao vivo; Unity não executado (sem C#); `git diff --check` limpo; README atualizado; relatório devolvido no texto da resposta (gravação recusada pelo ambiente). Regressão: `npm test`, checks `ui-*.check.mjs` em `/avancado`, smoke MCP (`mcp-actions.smoke.mjs`, agora limpando suas ações com `delete_action`), Edit Mode; `git diff --check`; README; `report.md`.

## Dependências

T001 → Phase 2 → US1; T004 e T007 antes de T008.
