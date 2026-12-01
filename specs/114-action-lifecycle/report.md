# Relatório de implementação · 114 Ciclo de vida da ação

Data: 2026-12-01 · Branch: `114-action-lifecycle` (sobre a 109 implementada) · Implementado por subagente (Haiku), verificado pela sessão coordenadora (Sonnet).

**Estado: implementada; aguardando avaliação e testes manuais.** Uma task parcial (T011, conflito 412 pela UI).

## Commits

| Commit | Conteúdo |
|---|---|
| 0bae22c | Contrato v4 com fases e repetição; estado de ciclo puro (`action-lifecycle-state.js`) |
| 85725db | Iteração que começa no fim do término não entra no estado; upgrade direto a v4 |
| 31e544a | Compor fases/repetição e simular término/cancelamento no preview (US1, US2) |
| 16b8ccc | Ciclo v4 no Unity: importador, binding, executor e testes |
| 7bd8133 | Play Mode com receita e claim real, execuções simultâneas, posse por `ExecutionId`; `.meta` e docs |

## Verificação (repetida pela sessão coordenadora em 01/12)

| Suíte | Antes | Depois |
|---|---|---|
| `npm test` | 62/62 | **90/90** |
| Unity Edit Mode (todas) | 98/98 | **113/113** (loader `until`, modelo de ciclo, importador v4) |
| Unity Play Mode (todas) | 21/21 | **27/27** (`StudioActionLifecyclePlaybackTests`: término pela receita, cancelamento por fase, `count`, dois NPCs, posse por execução) |
| `ui-action-lifecycle.check.mjs` (Docker) | — | 16/16 (subagente) |
| Regressão 109 no navegador | 22/22 · 13/13 | 22/22 · 13/13 (subagente) |
| Build Player macOS com fixture v4 | — | Succeeded, 0 erros de compilação (subagente); fixture removida |

## Cobertura FR/SC

- FR-001–FR-004, FR-008: API (Node), importador (Edit Mode), preview (navegador); v1–v3 inalterados.
- FR-005–FR-007: término só por `schedule_end` via `IActivityStopPorts`; cancelamento/falha imediatos (Play Mode).
- FR-009/FR-010: `ui-action-lifecycle.check.mjs`.
- FR-011: loader e schema aceitam `until: "schedule_end"` só em `play_animation studio:`.
- FR-012: este relatório.
- SC-002: zero duplicação provada no modelo (Node/Edit Mode) com ≥ 10 iterações; Play Mode roda 2 iterações.
- SC-003: a receita conclui pela saída sem cancelar; o tempo não foi medido contra prazo + saída.

## Pendências da 109 cobertas aqui

Término pela agenda por receita com claim e prop reais, posse e liberação por `ExecutionId`, duas execuções simultâneas e interrupção com prop anexado. Não cobertos por teste novo: falha e desativação **com prop**. O claim vem de reserva real no `SmartObjectRegistry`, sem o caminho `find_target`/`reserve_slot` com NavMesh.

## Decisões fora do plano (a avaliar)

1. Corte por prazo com prop anexado: desanexo automático no início da saída.
2. Pedido exatamente no fim da entrada conta como execução: a iteração 0 roda completa.
3. Pedido de término só vale em `until_stop`; `once` e `count` ignoram.
4. Upgrade direto v1/v2 → v4 aceito.
5. A v4 aceita mais de um par attach/detach por iteração; a UI edita um par.
6. Cancelamento simulado no preview volta à pose inicial da sequência.
7. `until: "schedule_end"` em ação `count` é aceito; termina pela contagem.
8. Testes Unity usam clips não-loop do `UAL1_Standard.fbx`, porque os `.anim` do catálogo preparado atual não existem mais no projeto.

## Pendências

- T011: conflito 412 pela UI não exercitado.
- Catálogo preparado defasado (aponta para `.anim` ausentes); regenerar e rodar os checks da 107.
- Verificação visual no Game View e no Player (ver plano de testes manuais).
