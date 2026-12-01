# Implementation Plan: Rotina do dia no Studio

**Branch**: `127-routine-day-view` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

## Summary

O Unity resolve e o Studio desenha. Um **exportador de retrato do dia** no Editor usa `ScheduleDataLoader` + `ScheduleResolver` (e o validador do `NpcScheduleEditorRepository`) para produzir `schedule-day.json` por contexto; o Studio o pede pela ponte de arquivos, guarda em cache e renderiza a tela **Rotina** (nova página, ao lado de Templates e `/avancado`). Em Play Mode, o `NpcWorldRuntimeDriver` publica um `schedule-live.json` leve a cada segundo. Nenhuma regra de agenda é duplicada em JavaScript.

## Technical Context

**Language/Version**: C# Unity 6000.3.25f1 (exportador e estado ao vivo); Node.js 22 ESM (rotas, cache); JS ES modules (página).

**Primary Dependencies**: as existentes. Sem pacote novo.

**Storage**: `Freyja/Library/FreyjaStudioBridge/schedule-day-request.json` / `schedule-day-response.json` (ponte, um pedido por vez); cache do último retrato por contexto em `Tools/FreyjaStudioProof/previews/schedule/` (fora do Git); `schedule-live.json` na ponte durante Play Mode.

**Testing**: Edit Mode (exportador == resolvedor minuto a minuto nos 3 contextos; diagnósticos de dados de teste); `node --test` (rotas, cache, layout puro `routine-day-state.js`); `ui-routine-day.check.mjs` no navegador; Play Mode curto para o estado ao vivo.

**Target Platform**: Studio Docker (`studio` lê a ponte já montada) e Unity Editor.

**Constraints**: somente leitura nos dados de agenda; não montar a árvore Unity no container além do que já é montado; 30 NPCs sem travar.

## Constitution Check

| Princípio | Decisão |
|---|---|
| GDD/spec verificável | Rotina mostra dados do jogo; não decide nada. |
| Unity como autoridade | A resolução vem do resolvedor real; o Studio não recalcula. |
| API-first | Rotas `GET /api/routine/day?context=` e `GET /api/routine/live` servem a página e, depois, o MCP. |
| Simplicidade | Reusa ponte, padrão de cache e estilos do mockup. |

**Gate**: 117 integrada (para o clique abrir a timeline em faixas); se não estiver, o clique abre o Composer por ID (FR-007 já prevê).

## Architecture Decisions

1. **Retrato do dia** (`schedule-day.json`, `schemaVersion: 1`): `{ context, generatedAtUtc, dataHash, npcs: [{ npcId, name, blocks: [{ entryId, start, end, activityId, targetId, origin, recipe, studioAction?: { actionId, revision, enter, iteration, exit, repeat, status } }], diagnostics: [...] }], diagnostics: [...] }`. Blocos obtidos amostrando o resolvedor em cada fronteira de entrada (não minuto a minuto em produção; o teste compara minuto a minuto).
2. **Diagnósticos**: do `ScheduleDataLoader`, do `NpcScheduleEditorRepository.ValidateAll()` (destinos, receitas) e checagens próprias baratas: buraco no dia, ação `studio_*` ausente na `StudioActionLibrary` ou com revisão diferente da publicada, NPC sem Avatar humanoide na cena aberta (quando a cena estiver carregada).
3. **Ponte**: mesmo padrão dos pedidos de preparação/aplicação (arquivo de pedido com `requestId`, resposta, expiração, um pedido por vez, sem diálogos). Contexto validado contra a lista de dias/climas/flags que o resolvedor aceita.
4. **Estado ao vivo**: `NpcWorldRuntimeDriver` (só no Editor, `#if UNITY_EDITOR`) grava `schedule-live.json` atomicamente a cada 1 s em Play Mode: `{ gameMinute, day, npcs: [{ npcId, entryId, activityId, state }] }`; apaga ao sair do Play Mode.
5. **Página Rotina**: `routine.html` + `routine.js` + `routine.css`, servidos pelo `server.mjs` na rota `/rotina`; link na barra das telas existentes (`studio-shell`). Layout puro em `routine-day-state.js` (posições, miniatura de fases, agrupamento de diagnósticos) testado em Node.
6. **Navegação**: clique em `studio_*` → `/avancado?action=<id>#acao` (o Composer já tem "Abrir ação por ID"; adicionar leitura de `?action=` se não existir).

## Project Structure

```text
specs/127-routine-day-view/{spec,plan,data-model,tasks}.md

Freyja/Assets/_Project/Editor/FreyjaStudioProof/
├── StudioScheduleDayExporter.cs                  # novo: retrato + diagnósticos
├── StudioProofApplicationMonitor.cs              # atender schedule-day-request
└── Tests/EditMode/StudioScheduleDayExporterTests.cs
Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/NpcWorldRuntimeDriver.cs  # estado ao vivo (Editor only)

Tools/FreyjaStudioProof/
├── server.mjs / server.test.mjs                  # /api/routine/day, /api/routine/live, /rotina, cache
├── routine-day-state.js (+ .test.mjs)            # layout puro
├── routine.html / routine.js / routine.css       # tela Rotina
├── studio-shell.js                               # link para Rotina
└── ui-routine-day.check.mjs                      # check no navegador
```

## Complexity Tracking

O estado ao vivo adiciona escrita periódica em Play Mode; é restrito ao Editor e desligável por preferência. Alternativa (MCP do Unity consultado pelo Studio) acoplaria o Studio ao Editor ao vivo e foi descartada.
