# Implementation Plan: MCP de ações e aceite ponta a ponta

**Branch**: `116-action-mcp-e2e` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

## Summary

Estender o adaptador MCP existente (`Tools/FreyjaStudioProof/mcp-server.mjs`, serviço `mcp` do `compose.yaml`) com ferramentas de ação sobre `/api/actions`; acrescentar ao serviço uma rota de **captura de ação** que reusa `capture-runner.mjs` e a lógica de ciclo da 114; acrescentar um **pedido de importação de ação** pela ponte de arquivos `Library/FreyjaStudioBridge` (mesmo padrão de `attachment-apply-request.json`); e executar o aceite integrado com duas ações.

## Technical Context

**Language/Version**: Node.js 22 ESM (`@modelcontextprotocol/sdk`, `zod` já instalados); C# Unity 6000.3.25f1 (monitor da ponte).

**Storage**: ações em `Studio/Actions/Definitions/`; capturas em `previews/captures/`; ponte em `Freyja/Library/FreyjaStudioBridge/`.

**Testing**: `node --test` (rotas novas, validação de entrada das ferramentas), smoke MCP por stdio contra o Docker (cliente SDK, como `/tmp/freyja-mcp-smoke.mjs` usado em 01/12), Edit Mode (monitor de importação), Play Mode do aceite, cliente MCP real (Codex/Claude Code).

**Constraints**: nenhuma segunda persistência; MCP não publica portas; captura serializada (429 se ocupada); payload limitado; importação só em Edit Mode com cena limpa.

## Constitution Check

| Princípio | Decisão |
|---|---|
| API-first, humano e agente | MCP é adaptador fino da mesma API. |
| Unity como ambiente | Aceite exige Play Mode com duas ações. |
| Simplicidade | Reusa `request`, `tool`, renderizador e ponte existentes; sem WebSocket. |
| Evidência | Relatório final classifica executado/pendente/bloqueado. |

**Gate**: 115 aceita.

## Architecture Decisions

0. **MCP como serviço permanente no Docker**: `mcp-server.mjs` ganha transporte Streamable HTTP (`StreamableHTTPServerTransport` do SDK já instalado) selecionado por `MCP_TRANSPORT=http` (padrão no compose); stdio continua com `MCP_TRANSPORT=stdio`. O serviço `mcp` do `compose.yaml` passa a rodar com `up -d` (não só `run`), escuta `0.0.0.0:8010` dentro do container, publica `127.0.0.1:${STUDIO_MCP_HOST_PORT:-18010}`, entra também na rede `studio-host` para poder publicar a porta, mantém `read_only`, `cap_drop`, `no-new-privileges`, e tem healthcheck (`GET /health`). Cada requisição exige `Authorization: Bearer $STUDIO_AGENT_TOKEN` (comparação em tempo constante) e Host/Origin de loopback (proteção contra DNS rebinding); sessões MCP por `mcp-session-id` com limite e expiração. README mostra a configuração de Codex e Claude Code por URL.

1. **`request` com base explícita**: hoje só chama `/api/authoring/`; passa a aceitar `/api/actions` mantendo a mesma credencial, timeout e `redirect: "error"`.
2. **Ferramentas** (nomes propostos): `search_action_sources` (clips/props prontos por rig, paginado), `list_actions` (filtro por nome, paginado — usa `GET /api/actions` da 117 se já existir; senão rota mínima nesta entrega), `get_action`, `validate_action`, `create_action`, `update_action` (If-Match), `duplicate_action`, `export_action`, `capture_action`, `request_action_import`, `get_action_import`. Somente leitura anotadas `readOnlyHint`.
3. **Captura de ação**: `POST /api/actions/{id}/capture` com `{ revision, time | {phase, iteration, localTime}, cameraPreset, width, height }`; resolve tempo absoluto com `action-lifecycle-state.js`; `capture-preview.js` ganha `renderAction` reutilizando `preview-scene.js` em modo sequência.
4. **Importação pela ponte**: `POST /api/actions/{id}/import` grava `action-import-request.json`; `StudioProofApplicationMonitor` processa com `StudioProofActionImporter.Prepare/Apply` (mesmas recusas: Play Mode, cena suja não se aplica a assets mas checa Edit Mode, revisão atual, destino) e responde `action-import-response.json`; GET consulta. Sem diálogos modais no caminho da ponte.
5. **Documentação e prompts** no `README.md` do Studio e `quickstart.md` desta spec.

## Project Structure

```text
Tools/FreyjaStudioProof/
├── mcp-server.mjs            # ferramentas de ação; transporte HTTP + stdio
├── compose.yaml              # serviço mcp permanente, porta loopback, healthcheck
├── mcp-server.test.mjs       # novo: schemas, mapeamento de erros, sem regra duplicada
├── server.mjs / server.test.mjs  # captura de ação, import via ponte, listagem mínima
├── capture-preview.js / capture-runner.mjs  # renderAction
├── mcp-actions.smoke.mjs     # novo: smoke stdio contra o Docker
└── README.md

Freyja/Assets/_Project/Editor/FreyjaStudioProof/
├── StudioProofApplicationMonitor.cs   # processar action-import-request
└── Tests/EditMode/StudioProofActionImportBridgeTests.cs  # novo
```

## Phase 0 — Research

- Confirmar formato de resposta/erro das ferramentas atuais (`tool()` em `mcp-server.mjs:53-73`) e o limite de payload do servidor.
- Confirmar se a 117 já entregou `GET /api/actions`; senão incluir listagem mínima aqui (sem UI).
- Verificar que o cliente MCP real usado pelo usuário exibe imagens (`image/png`).

## Complexity Tracking

A importação pela ponte adiciona um tipo de requisição ao monitor existente; alternativa (humano importa pelo menu) mantém-se como fallback documentado.
