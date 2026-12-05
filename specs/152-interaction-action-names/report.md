# Relatório: Nome da ação no editor de pontos (spec 152)

**Estado**: implementada e verificada por testes automáticos e pelo endpoint real (05/12/2026); **aguarda a validação visual (T007)**. Sem commit; branch `152-interaction-action-names` não criada.

## Entregue
- `interaction-editor-view.js`: `actionOptionLabel`, `actionOptions`, `unpublishedHelp` (puras).
- `server.mjs`: `enrichInteractionCatalog`, usada só em `GET /api/interaction-catalog` (a validação de perfis lê o catálogo cru): `actions[id].name` e `unpublished: [{id, name}]`; ação ilegível é tolerada e logada.
- `interaction.js`/`interaction.html`: seletor "Nome · capability" (id no tooltip, valor continua o id; "sem alvo — não serve para slot" quando a capability é nula) e linha `#actionHelp`.

## Evidência (05/12/2026)
| Verificação | Resultado |
|---|---|
| `node --test` | 511 passam, 0 falham (reexecutado por mim) |
| `ui-interaction-editor.check.mjs` | 50/50 (subagente; 3 verificações novas) |
| Docker reconstruído, `GET /api/interaction-catalog` real | `864d3158…` = "Sentar no banco" (sit); `00d01a44…` = "Pescar: lançar a vara e pescar" (sem capability); `unpublished` = ["Buscar Água"] (reexecutado por mim) |

## Limitações
- O check de UI usa fixture sem documento da ação (rótulo com id curto); o rótulo com nome só foi visto no endpoint real, não na tela.
- A lista continua sendo só o que o Unity publicou como atividade; publicar e regenerar o catálogo seguem no Unity.

## Para o plano de testes manuais (T007)
1. Abrir `/interacao` com a autoria conectada; escolher um slot.
2. O seletor "Ação publicada" mostra "Sentar no banco · sit" e "Pescar: lançar a vara e pescar · sem alvo — não serve para slot", com o id no tooltip.
3. A linha abaixo cita "Buscar Água" entre as salvas e não publicadas.
4. Escolher "Sentar no banco" e salvar: o perfil grava o id da ação (conferir por reabrir ou exportar).
