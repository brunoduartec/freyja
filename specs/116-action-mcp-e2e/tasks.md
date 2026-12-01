# Tasks: MCP de ações e aceite ponta a ponta

**Input**: `specs/116-action-mcp-e2e/`. **Status**: planejado; não iniciar sem autorização e sem a 115 aceita.

## Phase 1: Setup e gates

- [ ] T001 Confirmar 115 aceita; registrar versão do contrato de ação vigente (v4 ou posterior) em `specs/116-action-mcp-e2e/quickstart.md`.
- [ ] T002 Reconstruir `studio` e `mcp` (`docker compose --env-file .env.studio build`) e rodar o smoke MCP atual (9 ferramentas de encaixe) como linha de base.
- [ ] T003 Confirmar que o cliente MCP real do usuário abre `image/png`; se não, registrar bloqueio e alternativa.

## Phase 2: Foundational — rotas do serviço

- [ ] T004 [P] Testes em `Tools/FreyjaStudioProof/server.test.mjs` para captura de ação (parâmetros, revisão obsoleta, 429, 503) e import via ponte (pedido, recusas, consulta), e listagem mínima se a 117 não existir.
- [ ] T005 Implementar `POST /api/actions/{id}/capture` e `renderAction` em `server.mjs`, `capture-preview.js`, `capture-runner.mjs`.
- [ ] T006 Implementar `POST/GET /api/actions/{id}/import` em `server.mjs` (escrita atômica do pedido, um pedido por vez na ponte).
- [ ] T007 [P] Testes Edit Mode do processamento do pedido em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofActionImportBridgeTests.cs`.
- [ ] T008 Processar `action-import-request.json` em `StudioProofApplicationMonitor.cs` usando `StudioProofActionImporter` sem diálogos.

## Phase 3: US1 — Ferramentas MCP (P1)

- [ ] T009 [P] [US1] Criar `Tools/FreyjaStudioProof/mcp-server.test.mjs` (schemas, paginação, mapeamento de erros, rota chamada por ferramenta).
- [ ] T010 [US1] Generalizar `request` e registrar as ferramentas de ação em `mcp-server.mjs`.
- [ ] T011 [US1] Criar `Tools/FreyjaStudioProof/mcp-actions.smoke.mjs` (stdio via `docker compose run -T mcp`): criar, ler, atualizar, conflito, inválido, duplicar, exportar.
- [ ] T012 [US1] Com cliente MCP real, criar uma ação e abri-la no Studio; registrar transcript resumido.

## Phase 4: US2 — Captura para o agente (P1)

- [ ] T013 [US2] Ferramenta `capture_action` com fase/iteração; smoke com três instantes × duas câmeras.
- [ ] T014 [US2] Cliente real abre as imagens, corrige um evento e captura de novo; registrar.

## Phase 5: US3 — Aceite integrado (P1)

- [ ] T015 [US3] Ação manual no Studio + ação via MCP percorrem validar → importar (menu e ponte) → publicar (115) → atribuir no Schedule Editor → Play Mode; capturas e Console.
- [ ] T016 [US3] Recusas da ponte: Unity fechado, Play Mode, revisão antiga.
- [ ] T017 [US3] Concorrência: duas ações em paralelo e conflito na mesma ação (agente × humano).

## Phase 6: Polish

- [ ] T018 Documentar pipeline, prompts curtos e diagnóstico em `Tools/FreyjaStudioProof/README.md`.
- [ ] T019 Criar `specs/116-action-mcp-e2e/report.md` (executado/pendente/bloqueado) e backlog do Interaction Point Editor/Schedule Editor em `specs/backlog/`.
- [ ] T020 `git diff --check`, `.meta`, cena principal intacta.

## Dependências

Gate → Phase 2 → US1 → US2 → US3; T007/T008 podem correr em paralelo a US1.
