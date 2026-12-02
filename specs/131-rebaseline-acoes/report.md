# Relatório: re-baseline de ações (spec 131)

**Branch**: `131-rebaseline-acoes` · **Data**: 2026-12-02 · **Estado**: implementada e verificada; aguarda avaliação e aprovação do merge.

## O que mudou

A validade de uma ação deixou de exigir `catalog.generationId === action.catalogGenerationId`. Um predicado único (`action-catalog-compat.js` no Node e `StudioActionCatalogCompatibility.cs` no Unity, mesmos casos de teste) considera a ação **compatível** quando a geração é a mesma **ou** quando o rig tem a mesma assinatura, cada clipe usado continua no catálogo atual com a mesma identidade, pronto, com a mesma duração-base (±1e-4, em v5+ o trecho cabe na duração atual) e o mesmo loop aceito, e cada prop usado continua pronto. Caso contrário a ação é obsoleta com o motivo específico (segmento, prop ou rig). O documento salvo **não é reescrito**: a geração armazenada, a revisão e a atividade publicada ficam intactas.

Usos: validação, PUT, duplicar, exportar, importar, captura, aplicação de template, indicador `stale` e o motivo (`staleReason`) na lista, e a prévia do Composer; no Unity, `StudioProofActionImporter.Prepare`.

## Prova real (02/12)

Ação "Pescar: lançar a vara e pescar" (rev `e9e2e0db…`, geração `220c150b`). Preparei outro clipe (Hands Closed 01) e a geração do catálogo passou a `2acb73cd`. Resultado: `stale: false`, GET 200 com a **mesma revisão**, duplicar 201, exportar 200, capturar 201 (`iterationLimit` 2) e importar `already-applied` (mesma revisão). Antes da spec isso dava "Referência obsoleta" e 422/409.

## Verificação

- Node 318/318 (301 + 15 do predicado + 2 de servidor); `ui-action-rebaseline` 9/9; `ui-action-multiprop` 16/16, `ui-action-timeline` 18/18, `ui-shell` 17/17, `ui-animation-catalog` 33/33, `ui-action-goto` 21/21, `ui-action-playback` 17/17, `ui-action-prop-events` 13/13, `ui-action-prop-preview` 22/22, `ui-sequence-playback` 39/39; smoke MCP 21/21.
- Edit Mode 258/258 e Play Mode 57/57 (reexecutados por mim). Build do Player: ver `tasks.md` (T007).

## Correção nos checks

Com o catálogo real de 174 animações o seletor da 130 mostra só uma janela de itens; os checks `ui-action-*` e `ui-sequence-playback` agora **buscam o clipe pelo nome** antes de clicar (antes dependiam de a lista ter só 4 itens).

## Limitações

- A ação v5+ não guarda a duração-base nem o loop do clipe: um clipe que ficou **mais longo** continua compatível (o trecho ainda cabe) e o loop é avaliado pela regra de versão e fase. Mudar isso exigiria alterar o formato (fora da spec).
- As capacidades de tempo da 118 (velocidade, trecho, transfer) continuam presas à geração e ao rig medidos.
- **`ui-action-lifecycle.check.mjs` está em 15/16** ("botão de término habilitado em until_stop"). O mesmo resultado sai com o `app.js` da `main` (sem as mudanças desta spec), então não vem da 131; passou 16/16 no fechamento da 130, e o estado do catálogo real mudou depois (clipes preparados). Fica registrado como pendência a investigar.
- A captura real no Chrome pelo servidor usa o fluxo existente; os testes de servidor usam o runner stub.

## Para o plano de testes manuais

Ver a seção "131 · Re-baseline de ações" em `specs/backlog/action-composer/plano-de-testes-manuais.md`.
