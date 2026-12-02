# Implementation Plan: Biblioteca de ações e timeline visual

**Branch**: `117-action-library-timeline` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

## Summary

Duas rotas novas no serviço (lista paginada e duplicação) e uma timeline na área Ação construída com Pointer Events e teclado sobre o mesmo modelo puro de sequência (`action-sequence-state.js`), estado de ciclo (114) e estado de eventos (109). Sem mudança de schema.

## Technical Context

**Language/Version**: Node.js 22 ESM; JavaScript ES modules na página. Sem Unity nesta entrega (não altera runtime nem importador).

**Storage**: leitura da raiz de ações existente; duplicação grava um documento novo pelo mesmo caminho atômico.

**Testing**: `node --test` (rotas, duplicação com IDs novos e vínculos, operação de reordenação única); `ui-action-timeline.check.mjs` no navegador contra o Docker; checagem de acessibilidade por teclado.

**Constraints**: sem biblioteca de DnD; sem mudança de documento; a 116 consome as mesmas rotas.

## Constitution Check

| Princípio | Decisão |
|---|---|
| API-first | Lista e duplicação são rotas; UI e MCP usam as mesmas. |
| Unity | Não há mudança de runtime; Edit/Play Mode só como regressão rápida. |
| Simplicidade | Reusa funções puras existentes; sem dependência nova. |

**Gate**: 114 aceita.

## Architecture Decisions

0. **Reuso da 116**: `listActions` e `duplicate` já existem em `server.mjs` e no MCP; esta entrega só amplia o resumo, adiciona `DELETE` e usa tudo na UI de `/avancado`. A exclusão verifica publicação lendo `NpcScheduling/Data/execution/recipes.json` montado no container (somente leitura) ou, se não estiver montado, pede confirmação explícita `force=false` e recusa; importação no Unity é detectada pelo arquivo do asset na pasta de ações (`Studio/Actions/*.asset` com o mesmo `actionId`), também por leitura.

1. **Resumo calculado na leitura**: lista lê os JSON da raiz (sem índice persistido), com cache por mtime; paginação por cursor = nome+id.
2. **Duplicação no servidor**: remapeia IDs (ação, segmentos, prop, eventos) com tabela de-para; revalida antes de gravar.
3. **Uma operação de reordenação**: `moveSequenceSegment(segments, id, targetIndex)` generalizada; DnD e teclado chamam a mesma; teste compara revisões.
4. **Timeline em DOM** (não canvas): segmentos como elementos com largura proporcional, `role="listbox"`/`option`, `aria-grabbed` substituído por anúncio `aria-live`; marcadores como `slider` acessíveis.

## Project Structure

```text
Tools/FreyjaStudioProof/
├── server.mjs / server.test.mjs          # GET /api/actions, POST duplicate
├── action-sequence-state.js (+ test)     # reordenação por índice alvo
├── action-timeline.js (+ .test.mjs)      # novo: layout puro (larguras, posições, faixa do prop)
├── app.js / index.html / styles.css      # lista, busca, duplicar, timeline, Parar
└── ui-action-timeline.check.mjs          # novo
```

## Complexity Tracking

Nenhuma.
