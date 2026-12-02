@AGENTS.md

## Claude Code (complemento; AGENTS.md é a fonte única)

- RTK: o hook global reescreve comandos Bash; não prefixe `rtk` à mão. Para conteúdo exato (logs, diffs a aplicar) use `rtk proxy <cmd>`. Ignore a menção a `~/.codex/RTK.md` do AGENTS.md: o `~/.claude/RTK.md` já é carregado.
- Prefira Read/Grep/Edit nativos para código que será editado. Nunca varra `Library/`, `Temp/`, `Logs/`, `obj/`, `Builds/`; não faça dump de `.unity`, `.prefab`, `.asset`, `.meta`.
- Ordem de custo: comando local compacto → script reutilizável em lote → MCP seletivo → screenshot/consulta extensa (só com requisito visual).
- Unity MCP (grupos, `.mcp.json`): consulte cena ativa e alvo específico, só os componentes necessários; reutilize IDs até a cena/import mudar; agrupe edições, aguarde compilação e leia o Console desde a última verificação. Detalhes: skill `unity-workflow`.
- Blender MCP: scripts bpy em lote com retorno JSON mínimo (`status/processed/errors`); nunca serialize vértices, UVs ou node trees. Detalhes: skill `blender-workflow`.
- Skills `freyja-unity-edit` e `freyja-blender-export` (vindas de `.agents/skills`) cobrem o fluxo do projeto; subagentes em `.claude/agents/` espelham `.codex/agents/`.
- Contexto do repositório: `docs/ai/project-context.md`. Configuração de tokens e reversão: `docs/ai/token-optimization.md` (não importar).
- Antes de encerrar tarefa longa, registre mudanças/pendências/evidências (≤20 linhas) na spec ativa.
