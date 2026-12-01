# Relatório de implementação · 118 Velocidade, trecho e transição de segmento

Data: 2026-12-01 · Branch: `118-segment-timing` (a partir da `main` @ 6b867b4) · Implementado por subagente (Haiku), verificado pela sessão coordenadora (Sonnet).

**Estado: parcial.** Schema v5, API, importador, runtime, prévia e controles de interface prontos e testados. As três capacidades continuam **desabilitadas**: `speed` e `trim` não passaram no gate de equivalência (num único clip) e o crossfade não foi implementado.

## Commits

c1e9c23 (capacidades desligadas, módulo de tempo v5) · 4701270 (schema v5 e capacidades na API) · daf184c (runtime e importador v5) · cac7c5a (prévia com trecho/velocidade; testes do importador) · 2cf9579 (controles na UI; gate medido) · 5229bfc (README e pendências).

## Verificação

| Suíte | Antes | Depois |
|---|---|---|
| `npm test` | 150/150 | **171/171** (coordenação) |
| Unity Edit Mode | 150/150 | 158/158 (subagente; +8 importador v5) |
| Unity Play Mode | 36/36 | 39/39 (subagente; +3 timing) |
| `ui-segment-timing.check.mjs` (novo) | — | 10/10 (subagente) |
| ui-action-timeline · lifecycle · prop-preview · prop-events · workspaces · shell | — | 18 · 16 · 22 · 13 · 32 · 17, todos passando (subagente) |
| Smoke MCP (fluxo v4) | 12/12 | 12/12 (subagente) |
| Build Player macOS | — | Succeeded (subagente) |

## Equivalência preview × Unity (mão direita, 5 instantes por caso)

Tolerância fixada antes: mão ≤ 5 mm e ≤ 1°, fronteira ≤ 1 quadro.

| Resultado | Detalhe |
|---|---|
| Passam | `Interact` a 2× e a 1× e fim de trecho de `FishingThrow01`: 0,0 a 0,6 mm; repouso 1,4 mm |
| **Falham** | `FishingThrow01` em 0,367 s do clip: **8,4 mm, 1,4°**, tanto no caso `speed` quanto no `trim` |

O erro aparece no **mesmo instante do clip** com ou sem velocidade/trecho, e a amostragem do Unity foi validada (salto direto = passos, 0,0 mm). Ou seja, a diferença é de fidelidade da prévia (rig/exportação GLB) para esse clip, e não do mapeamento de tempo da 118. Mesmo assim, pela regra definida antes, `speed` e `trim` ficam desligados até decisão.

## Decisões fora do plano

1. Módulo de tempo escrito antes dos seus testes.
2. Eventos v5 em `clipTimeSeconds`; Unity guarda tempo efetivo (ciclo v4 intacto).
3. Conversão v4 → v5 só para ações com fases, por botão explícito com prévia dos eventos.
4. Crossfade restrito: não no 1º segmento de fase, não cruza fases/iterações, sem evento na janela.
5. Ação real `a6d89b19…` continua em v4.
6. Servidor expõe `code` nos erros; MCP repassa.
7. Hook `?probe=118` só com a query, para o gate.
8. Bug achado e corrigido: `action-timing-state.js` fora da allowlist estática derrubava a página.

## Pendências

- Decisão sobre o gate de `speed`/`trim` (critério relativo ao erro-base, ou investigar o `FishingThrow01` no GLB).
- T012/T013: crossfade (runtime e prévia) não implementado.
- Smoke MCP só cobre v4; v5 coberta pelos testes do servidor.
