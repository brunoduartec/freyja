# Tasks: MCP de ações e aceite ponta a ponta

**Input**: `specs/116-action-mcp-e2e/`. **Status**: planejado; não iniciar sem autorização e sem a 115 aceita.

## Phase 1: Setup e gates

- [X] T001 Confirmar 115 aceita; evidência: `quickstart.md` (gate, v4); registrar versão do contrato de ação vigente (v4 ou posterior) em `specs/116-action-mcp-e2e/quickstart.md`.
- [X] T002 Evidência: 9 ferramentas listadas e 4 leituras ok no smoke de linha de base (`/tmp/freyja-116/baseline-smoke.mjs`, fora do Git). Reconstruir `studio` e `mcp` (`docker compose --env-file .env.studio build`) e rodar o smoke MCP atual (9 ferramentas de encaixe) como linha de base.
- [ ] T003 Parcial: o cliente SDK (MCP real, por HTTP) recebe `image/png` da captura; o cliente do usuário (Codex/Claude Code) fica no plano manual. Confirmar que o cliente do usuário abre `image/png`; se não, registrar bloqueio e alternativa.

## Phase 2: Foundational — rotas do serviço

- [X] T004a Evidência: `mcp-http.test.mjs` 6/6 (health sem credencial; 401 sem/errado Bearer; 403 Host/Origin fora de loopback; initialize+tools/list com as 20 ferramentas; 404 sessão desconhecida; 503 no limite). Testes Node do transporte HTTP (`mcp-http.test.mjs`): sem Bearer → 401; Bearer errado → 401; Host/Origin fora de loopback → 403; `initialize` + `tools/list` OK por HTTP; `GET /health` → 200; sessão desconhecida → 404; limite de sessões → 503.
- [X] T004b Evidência: `mcp-server.mjs` com `MCP_TRANSPORT=http|stdio` (padrão stdio), `createServer()` por sessão, comparação `timingSafeEqual`, loopback em Host/Origin, sessões com limite e expiração; `mcp-server.test.mjs` 10/10 no stdio. `mcp-server.mjs`: transporte Streamable HTTP (`StreamableHTTPServerTransport`) com `MCP_TRANSPORT=http|stdio` (compose usa http; padrão local stdio), rota `/mcp`, `/health`, Bearer com comparação em tempo constante, checagem de Host/Origin de loopback, sessões por `mcp-session-id` com limite e expiração. Porta `MCP_PORT` (8010) e bind `MCP_BIND`. O stdio continua funcionando.
- [X] T004c Evidência: `docker compose --env-file .env.studio up -d --build` sobe studio (healthy) e mcp (healthy) em 127.0.0.1:18009/18010; `/health` 200; `/mcp` sem credencial 401. `compose.yaml`: serviço `mcp` sobe com `docker compose --env-file .env.studio up -d` (studio + mcp); publica `127.0.0.1:${STUDIO_MCP_HOST_PORT:-18010}:8010`; rede `studio-host` para publicar, `studio-private` para falar com `studio:8009`; healthcheck; preserva `read_only`, `tmpfs`, `cap_drop`, `no-new-privileges` e `init`.
- [X] T004d Evidência: README (seção Docker ARM64 · Studio e MCP) com `up -d`, configuração por URL com `FREYJA_STUDIO_TOKEN` (sem chave escrita) e alternativa stdio. Cliente Codex/Claude Code real não testado aqui (manual). `README.md`: subir com `up -d`; configurar Codex e Claude Code pela URL `http://127.0.0.1:18010/mcp` com header `Authorization: Bearer` lido do ambiente (sem escrever a chave); stdio como alternativa.
- [X] T004e Evidência: `mcp-attachments.smoke.mjs` 7/7 por HTTP e 7/7 por stdio (9 ferramentas listadas; leituras, validação e captura de rascunho com image/png). Criar, atualizar e exportar encaixe ficam nos testes de rota. Smoke: as 9 ferramentas de encaixe por HTTP contra o container de pé (`StreamableHTTPClientTransport`) e por stdio.

- [X] T004 Evidência: `server.test.mjs` 37/37 (6 novos: listagem, duplicação, captura, importação, ponte ocupada/expirada); `action-lifecycle-state.test.mjs` 24/24; `mcp-server.test.mjs` 10/10. Testes em `Tools/FreyjaStudioProof/server.test.mjs` para captura de ação (parâmetros, revisão obsoleta, 429, 503) e import via ponte (pedido, recusas, consulta), e listagem mínima se a 117 não existir.
- [X] T005 Evidência: captura real no Chromium do Docker (`/tmp/freyja-evidence/action-exec-0.png` contexto; `action-detail.png` detalhe com a vara anexada à mão). Implementar `POST /api/actions/{id}/capture` e `renderAction` em `server.mjs`, `capture-preview.js`, `capture-runner.mjs`.
- [X] T006 Evidência: POST/GET `/api/actions/{id}/import` com `server.test.mjs` (pedido gravado, ponte ocupada, expirado) e `action-import-request.json` gravado atomicamente. Implementar `POST/GET /api/actions/{id}/import` em `server.mjs` (escrita atômica do pedido, um pedido por vez na ponte).
- [X] T007 Evidência: `StudioProofActionImportBridgeTests.cs` 6/6 Edit Mode (sem pedido, pedido inválido, revisão antiga, destino fora de Assets/_Project, expirado, importação e já aplicada). Testes Edit Mode do processamento do pedido em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofActionImportBridgeTests.cs`.
- [X] T008 Evidência: `StudioProofApplicationMonitor.HandleActionImportRequest` usa `StudioProofActionImporter.Prepare/Apply`, sem diálogos; Edit Mode 150/150. Processar `action-import-request.json` em `StudioProofApplicationMonitor.cs` usando `StudioProofActionImporter` sem diálogos.

## Phase 3: US1 — Ferramentas MCP (P1)

- [X] T009 [P] [US1] Evidência: `mcp-server.test.mjs` 10/10 (schemas, paginação, mapeamento de erros, rota por ferramenta, ETag, imagem PNG). Criar `Tools/FreyjaStudioProof/mcp-server.test.mjs` (schemas, paginação, mapeamento de erros, rota chamada por ferramenta).
- [X] T010 Evidência: 11 ferramentas de ação em `mcp-server.mjs` (`request` com base `/api/actions`); 9 de encaixe inalteradas. [US1] Generalizar `request` e registrar as ferramentas de ação em `mcp-server.mjs`.
- [X] T011 Evidência: `mcp-actions.smoke.mjs` 8/8 por HTTP contra o serviço de pé (criar, ler, atualizar, conflito ETag, inválido com campo, duplicar, exportar, listar); ações de teste removidas em seguida. [US1] Criar `Tools/FreyjaStudioProof/mcp-actions.smoke.mjs` (stdio via `docker compose run -T mcp`): criar, ler, atualizar, conflito, inválido, duplicar, exportar.
- [X] T012 [US1] Evidência: `create_action` pelo HTTP (201) e a ação abriu na área Ação de `/avancado` com o nome carregado (`/tmp/freyja-evidence/t012-studio-action.png`); chave de autoria informada no diálogo; ação de teste removida. Com o cliente do usuário: plano manual.

## Phase 4: US2 — Captura para o agente (P1)

- [X] T013 [US2] Evidência: `mcp-capture.smoke.mjs` 12/12 pelo HTTP: entrada, iteração 2 e saída × contexto e detalhe (PNGs em `/tmp/freyja-evidence/mcp-capture/`), com fase, iteração e tempo na resposta.
- [X] T014 [US2] Evidência: mesmo smoke: attach corrigido com ETag (nova revisão); captura com revisão antiga recusada (`stale_revision_or_generation`); nova captura no mesmo instante com imagem diferente no detalhe (`*-antes.png` / `*-depois.png`). Abertura das imagens pelo cliente do usuário: plano manual.

## Phase 5: US3 — Aceite integrado (P1)

- [ ] T015 [US3] Parcial: validação e importação pela ponte da ação MCP não foram feitas num Unity com publicação; publicação (`StudioActionPublisher`), atribuição numa agenda real e Play Mode com as duas ações dependem de escolher o bloco de agenda (item manual da 115). Ação manual no Studio e ação MCP percorrem validar → importar (menu e ponte) → publicar (115) → atribuir no Schedule Editor → Play Mode; capturas e Console.
- [ ] T016 [US3] Parcial: Play Mode recusado ao vivo (`refused`, "Saia do Play Mode para importar a ação."); revisão antiga recusada ao vivo (`stale_revision_or_generation`); Unity fechado não testado (não fechei o Editor): coberto só pelo teste de expiração do servidor. Recusas da ponte: Unity fechado, Play Mode, revisão antiga.
- [X] T017 [US3] Evidência: concorrência ao vivo com `mcp-bridge.smoke.mjs` (dois pedidos de importação simultâneos → `202, 409`); conflito de ETag entre duas gravações (`server.test.mjs`, teste de concorrência existente) e de agente × humano pela ETag (`mcp-actions.smoke.mjs`, `stale_etag`). Concorrência: duas ações em paralelo e conflito na mesma ação (agente × humano).

## Phase 6: Polish

- [X] T018 Evidência: `Tools/FreyjaStudioProof/README.md`, seção "MCP de ações e aceite · spec 116" (pipeline, ferramentas, captura, ponte, códigos de erro, prompts curtos, diagnóstico, smokes, limitações). Documentar pipeline, prompts curtos e diagnóstico em `Tools/FreyjaStudioProof/README.md`.
- [ ] T019 Parcial: backlog em `specs/backlog/action-composer/backlog-interaction-point-schedule-editor.md` gravado. `report.md` recusado pelo ambiente de escrita de subagente; texto completo devolvido na resposta final. Criar `specs/116-action-mcp-e2e/report.md` (executado/pendente/bloqueado) e backlog do Interaction Point Editor/Schedule Editor em `specs/backlog/`.
- [X] T020 Evidência: `git diff --check` sem erros; `StudioProofActionImportBridgeTests.cs.meta` presente; `Ilha_Principal.unity` sem alteração e não suja; `Studio/Actions` só com a referência e o caso real. `git diff --check`, `.meta`, cena principal intacta.

## Dependências

Gate → Phase 2 → US1 → US2 → US3; T007/T008 podem correr em paralelo a US1.
