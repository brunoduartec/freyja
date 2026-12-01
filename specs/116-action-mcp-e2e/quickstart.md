# Quickstart · MCP de ações e aceite (spec 116)

## Gate (T001)

- 115 integrada na `main` (`c2b89a3` como base da branch `116-action-mcp-e2e`) e aceita pelo usuário; os testes manuais da 115 ficam no plano de testes manuais.
- Versão vigente do contrato de ação: **schemaVersion 4** (spec 114). Ações v1–v3 continuam válidas para leitura e importação.

## Linha de base (T002)

- Imagens `studio` e `mcp` reconstruídas com `docker compose --env-file .env.studio build studio mcp`.
- Smoke MCP de encaixe (9 ferramentas): `search_catalog`, `search_assets`, `inspect_sample` com sucesso; `get_attachment` com UUID inexistente recusado com `not_found`; ID malformado recusado na validação de entrada do cliente.

## Roteiro

Preenchido ao final da fase de aceite (T015).
