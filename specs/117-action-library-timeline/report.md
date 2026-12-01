# Relatório de implementação · 117 Biblioteca de ações e timeline visual

Data: 2026-12-01 · Branch: `117-action-library-timeline` (a partir da `main` @ 2d882ea) · Implementado por subagente (Haiku), verificado pela sessão coordenadora (Sonnet).

**Estado: implementada; aguarda avaliação e testes manuais.**

## Commits

e7db52b (planejamento: reuso da 116 e exclusão) · 8d70d5f (estudo de visualização; US2 em faixas) · 40a55c3 (lista, duplicação com IDs novos, exclusão guardada, reordenação por índice) · 77f1ec7 (biblioteca na área Ação, exclusão na UI, timeline em faixas, marcadores, Parar) · b672cd0 (README) · 39ab18f (timeline na largura da prévia, sem rolagem em 1600 px).

## Verificação

| Suíte | Antes | Depois |
|---|---|---|
| `npm test` | 133/133 | **150/150** (coordenação) |
| `ui-action-timeline.check.mjs` (novo) | — | **18/18** (coordenação) |
| ui-workspaces · ui-shell · ui-action-lifecycle · ui-action-prop-preview | 32 · 17 · 16 · 22 | iguais (subagente, após o ajuste de layout) |
| ui-action-prop-events · ui-save-apply | 13 · 20 | iguais (subagente, antes do ajuste de layout) |
| ui-sequence-playback | 38–39/39 | 38/39 (instável, já registrado na 116) |
| Smoke MCP de ação (HTTP) | 8/8 | 12/12 (inclui 409 da ação real e limpeza com `delete_action`) |
| Unity | — | não executado: nenhum C# alterado |

Captura conferida pela coordenação: ação real `a6d89b19…` com Entrada, Loop (3 iterações, 2 esmaecidas) e Saída inteiras, faixas Fase/Animação/Prop/Eventos e marcadores sem sobreposição (`/tmp/freyja-evidence/117-timeline-full.png`, fora do Git).

## Decisões fora do plano (a avaliar)

1. Compose monta `NpcScheduling/Data/execution/` e `Studio/Actions/` somente leitura (diretório, não arquivo, para sobreviver à regravação pelo Unity).
2. Exclusão falha fechada (503) se receitas ou assets não puderem ser lidos.
3. Cursor da lista por nome+id (keyset), não offset; `updatedAt` = mtime do arquivo.
4. Duplicar remapeia IDs de segmentos, prop e eventos (a 116 mantinha); nomes "(cópia)", "(cópia 2)"…
5. Janela padrão da prévia `until_stop`: 3 iterações no app.
6. Marcadores das iterações esmaecidas sem rótulo; os da 1ª iteração ficam por cima.

## Limitações e pendências

- Seletor de fase na lista lateral aceita troca que quebra a ordem; só o salvamento recusa.
- Checks antigos (lifecycle, prop-preview, prop-events) deixam ações de teste em `Definitions/`.
- Recusa por "importada" testada só no servidor (a ação real cai antes em "publicada").
- `api-actions.check.mjs` (107) não roda com o catálogo atual.
