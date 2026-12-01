# Relatório de implementação · 116 MCP de ações e aceite ponta a ponta

Data: 2026-12-01 · Branch: `116-action-mcp-e2e` (a partir da `main` @ c2b89a3) · Implementado por subagente (Haiku), verificado pela sessão coordenadora (Sonnet).

**Estado: implementada; aceite integrado com duas ações em Play Mode (T015) e uso pelo cliente MCP do usuário ficam para o plano manual.**

## Commits

| Commit | Conteúdo |
|---|---|
| a3c2af7 | Rotas de ação para MCP (listar, duplicar, capturar, pedir importação) e ferramentas MCP |
| 7dbfcee | Importação de ação pela ponte no Editor (sem diálogos) |
| cfa063f | Planejamento: MCP como serviço permanente com Streamable HTTP |
| 47a5599 | MCP como serviço permanente com Streamable HTTP |
| b6df3bc | Pipeline MCP no README, smoke da ponte, backlog Interaction Point/Schedule Editor |

## MCP no Docker

`docker compose --env-file .env.studio up -d` sobe `studio` (127.0.0.1:18009) e `mcp` (127.0.0.1:18010, `/mcp`, Streamable HTTP), ambos com healthcheck. Verificado pela coordenação em 01/12 com os dois containers recriados: `/health` 200, sem Bearer 401, Host externo 403, ambos `healthy`. Stdio continua disponível (`docker compose run -T -e MCP_TRANSPORT=stdio mcp`). README traz a configuração de Codex e Claude Code por URL.

Ferramentas: as 9 de encaixe + 11 de ação (`search_action_sources`, `list_actions`, `get_action`, `validate_action`, `create_action`, `update_action`, `duplicate_action`, `export_action`, `capture_action`, `request_action_import`, `get_action_import`).

## Verificação

| Suíte | Antes | Depois |
|---|---|---|
| `npm test` | 109/109 | **133/133** (coordenação) |
| Unity Edit Mode | 144/144 | **150/150** (coordenação; +6 da ponte de importação) |
| Unity Play Mode | 36/36 | 36/36 (subagente; sem mudança de runtime) |
| Smoke MCP de ação (HTTP, serviço de pé) | — | **8/8** (coordenação) |
| Smoke MCP de encaixe | — | **7/7** HTTP (coordenação), 7/7 stdio (subagente) |
| Captura de ação 3 instantes × 2 câmeras, correção, revisão antiga | — | 12/12 (subagente; PNGs inspecionados em `/tmp/freyja-evidence/`) |
| Ponte ao vivo (revisão antiga, já aplicada, ocupada, Play Mode) | — | 4/4 (subagente) |
| Checks `ui-*.check.mjs` em `/avancado` | — | lifecycle 16/16, prop-events 13/13, prop-preview 22/22, save-apply 20/20, shell 17/17, workspaces 32/32; sequence-playback oscila 38–39/39 (subagente) |

`Ilha_Principal` sem alteração. `Definitions/` só com o caso real da 115 (os smokes deixam ações de teste; a coordenação removeu as da sua execução).

## Decisões fora do plano (a avaliar)

1. Captura de ação `until_stop` exige `iterationLimit` (sem janela não há duração).
2. `localTime` relativo ao início da fase (ou da iteração em `execute`); `iteration` começa em 0; tempo absoluto aceito, mas não junto.
3. Prévia aceita até 6 segmentos (`preview-scene.js`), para v4; vale também em `/avancado`.
4. `capture()` de encaixe passou a usar o núcleo comum `_renderView` (encaixe reverificado).
5. Envelope MCP: `status` é o HTTP; status do corpo vai em `resultStatus`.
6. Pedido de importação leva o JSON validado em `documentJson`.
7. Não há ferramenta nem rota de exclusão; smokes deixam ações de teste para remoção manual.
8. Adaptador usa stdio por padrão; o compose define `MCP_TRANSPORT=http`.
9. O serviço `mcp` entra na rede `studio-host` para publicar a porta, logo tem saída de rede.

## Pendências

- **T015**: aceite com duas ações (manual + MCP) publicadas, atribuídas na agenda e executadas em Play Mode — depende do item manual de agenda da 115.
- **T016 (parte)**: recusa da ponte com Unity fechado não testada ao vivo (coberta por teste de expiração).
- **T003**: cliente MCP do usuário (Codex/Claude Code) abrir `image/png`.
- `ui-sequence-playback.check.mjs` instável (38–39/39); origem não investigada.
- Sem exclusão de ações pela API/MCP; considerar na 117.
