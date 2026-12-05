# Relatório: Interaction Point Editor 09C (spec 134)

**Estado**: código e testes automáticos concluídos (03/12/2026), implementados a pedido do usuário **antes** da aceitação da 133. **Não está concluída** (SC-004): provas reais (T004 em cliente real, T006–T009) aguardam validação humana. A orientação do NPC sentado (SC-001b da 133) continua sem prova e afeta os perfis criados por agente.

## Entregue
- **11 ferramentas MCP de perfil** (`mcp-server.mjs`): `search_interaction_objects`, `get_interaction_catalog`, `list_interaction_profiles`, `get_interaction_profile`, `validate_interaction_profile`, `create_interaction_profile`, `update_interaction_profile`, `export_interaction_profile`, `capture_interaction_profile`, `request_interaction_apply`, `get_interaction_apply`. Só delegam à API; sem exclusão nem importação direta.
- **Captura de perfil**: rota `POST /api/interaction-profiles/:id/capture` e `renderInteraction` (página de captura): objeto (malha e limites), marcadores com a seta do uso e o rig da ação alinhado ao uso do slot, pela mesma preparação do editor (`action-scene-prep.js`, `interaction-playback.js`, novo `interaction-markers.js` compartilhado com a tela). Metadados: `profileRevision`, `catalogGenerationId`, `slotId`, `actionRevision`, `timeSeconds`, `meshShown`, `useFront`, `facesInsideObject`. Arquivos em `previews/captures/interaction-*`.
- `PreviewScene.captureInteraction` (enquadramento injetado); README, quickstart e roadmap.

## Evidência (03/12/2026)
| Verificação | Resultado |
|---|---|
| `node --test` (Tools/FreyjaStudioProof) | 483 passam, 0 falham |
| `mcp-server.test.mjs` + `mcp-http.test.mjs` | 33 ferramentas; 7 casos novos de perfil |
| `mcp-profiles.smoke.mjs` (MCP stdio real, servidor próprio, Chrome) | 13/13 |
| `ui-interaction-editor.check.mjs` | 47/47 |
| Unity Edit/Play Mode | sem C# novo na 134; resultados da 133 (Edit 208 + 21; Play 21 passam, 4 ignorados) seguem valendo, **não reexecutados** |

Captura real (banco, `sit_left`, 3 s, 960×640): malha do banco, marcadores e o Ivo sentado, igual à tela. O Ivo aparece **de costas** e a captura marca `facesInsideObject: true` com `useFront [0,0,-1]` nos dados reais do banco: é exatamente a questão de orientação aberta.

## Limitações
- T004: imagem aberta só no cliente MCP do SDK (stdio); Codex/Claude Code ficam com o usuário.
- A captura exige uma ação com clip pronto na geração atual e `use` completo; slot sem ação recebe 422.
- O MCP não aplica nada sozinho; `request_interaction_apply` só pede pela ponte e não foi exercitado (a ponte é do projeto real).
- Dois fluxos reais (T005/T006), jogo (T007), catálogo real (T008) e medição (T009) pendentes.
- Defeito aberto: desativação com slot ocupado em Loop/Exit (4 testes `[Ignore]`).

## Para o plano de testes manuais
1. **Cliente real**: com o Docker no ar, no Codex/Claude Code, rodar o roteiro do `quickstart.md` e abrir o PNG (T004).
2. **Fluxo A (T005)**: criar um perfil na tela `/interacao`; o agente o lê (`get_interaction_profile`), altera o `use` em 5 cm com a ETag; conferir a revisão nova na tela; salvar na tela com a ETag antiga: 412 com rascunho mantido.
3. **Fluxo B (T006)**: o agente cria o perfil do poço (`collect_water`, com prop) por MCP, captura, você revisa; `request_interaction_apply` com `dryRun: true`, conferir o diff; aplicar com o hash; Schedule Editor atribui a instância; Play Mode do alvo à liberação.
4. **Jogo (T007)**: dois perfis (um manual, um por MCP) em instâncias distintas; disputa pelo mesmo slot, caminho inacessível, cancelamento, troca de rotina; Player.
5. **Catálogo (T008)**: perfis reais do banco e do poço (cais só com leitura de cena); registrar assets ausentes e proporções.
6. **Medição (T009)**: passos e tempo de um perfil simples por MCP, tela e Inspector (use o fluxo da spec 141).
7. **Controles**: `node --test`, Edit/Play Mode de interação, Console, `git status` sem alteração indevida em `Freyja/Assets/`.

## Próximo foco proposto
Fechar a SC-001b (orientação) e distribuir as atividades aos moradores pela agenda atual, observando o ciclo do dia na tela Rotina.
