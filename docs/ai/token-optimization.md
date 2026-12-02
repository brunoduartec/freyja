# Otimização de tokens — Claude Code no Freyja

Aplicada em 02/12/2026 (Claude Code 2.1.333, RTK 0.44.0, Unity CLI MCP, blender-mcp 1.0.2). Nada de gameplay, Codex ou Spec Kit foi alterado.

## Configuração aplicada

| Arquivo (escopo projeto) | Efeito |
| --- | --- |
| `.mcp.json` | `unity`: `unity mcp --tool-groups --exclude-tool-groups build*,occlusion*,diagnostics*,package*,script_methodreload*,animation_timeline*` (sobrepõe o `unity mcp` completo do escopo usuário). `blender`: `blender-mcp`, igual ao Codex. Requer aprovar os servidores do projeto na próxima sessão. |
| `.claude/settings.json` | `ENABLE_TOOL_SEARCH=true`, `MAX_MCP_OUTPUT_TOKENS=4000`. |
| `CLAUDE.md` | `@AGENTS.md` + 10 linhas específicas do Claude. |
| `.claude/skills/` | `unity-workflow`, `blender-workflow` (novas); `freyja-*` são symlinks para `.agents/skills/` (sem cópia). |
| `.claude/agents/` | `implementer`, `validator`, `game-designer` (derivados de `.codex/agents/*.toml`; model sonnet). |

Global (não alterado nesta tarefa): hook `PreToolUse/Bash → rtk hook claude` já existente, único; `~/.claude/RTK.md`.

## Medições (reais, esta máquina)

Schemas de tools Unity serializados (`tools/list`): completo 187 tools / 149.636 B; agrupado 42 / 59.208 B; agrupado+filtrado (adotado) 26 / 38.000 B (−74,6% vs completo). Blender: 26 tools / 18.911 B. Tamanho de schema ≠ tokens faturados; com Tool Search os schemas já carregam sob demanda.
RTK: `rtk gain` global 38.278 comandos, 2,3% economizado (estimativa do RTK, só Bash; não extrapolar). Hook confirmado: `ls` e `wc` foram reescritos para `rtk ls`/`rtk wc` nesta sessão.
Unity (MCP ativo): `editor_status` e `console_status` OK (editor pronto, projeto e versão corretos, 0 erros no console). Blender: servidor responde `tools/list`; chamadas falham com "Cannot connect to localhost:9876" porque o Blender está fechado.

## Pendente / limitações

- Reiniciar o Claude Code na raiz, aprovar `.mcp.json` e conferir com `/mcp`, `/context`, `/memory` (carregamento único de AGENTS.md) — não verificável nesta sessão.
- Teste do Blender (objeto selecionado, bpy em lote) depende de `./Tools/MCP/open_editors.command`.
- Sem hook PostToolUse de compactação para MCP: não há suporte oficial validado; mantém-se só limite de saída + política das skills. `unity-mcp-efficient` não testado (sem evidência de compatibilidade).
- AGENTS.md ainda cita `~/.codex/RTK.md` (preservado por ser compartilhado com o Codex).
- Grupos excluídos do Unity: usar `unity command` ou editar os args temporariamente.

## Reversão

Apague `.mcp.json`, `.claude/`, `CLAUDE.md`, `docs/ai/` (todos novos; o git os rastreia como untracked). O servidor `unity` global e o Codex continuam intactos. Nenhum backup foi necessário: nenhum arquivo existente foi modificado.
