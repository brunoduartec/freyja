# Implementation Plan: Interaction Point Editor 09A

**Branch**: `132-interaction-point-fundacao` | **Date**: 2026-12-02 | **Spec**: [spec.md](spec.md)

## Summary

Contrato de perfil de interação (`interaction-profile.js`), API no Studio (CRUD com revisão e dependências), exportação do referencial do objeto no catálogo, **correção do contrato de alvo** entre Schedule Editor e `FindTargets` (instância × região), aplicação no Unity com dry-run/diff/rollback e a prova no jogo com o banco da ilha. Reaproveita `SmartObject`, `InteractionSlot`, `StudioActionPublisher` (`at_slot`), o resolvedor de reservas e o Schedule Editor.

## Technical Context

**Language/Version**: Node.js 22 / JS (Studio, API); C# Unity 6000.3.25f1 (importador, projeção, runtime).

**Storage**: `Tools/FreyjaStudioProof` — documentos de perfil em `Studio/InteractionProfiles/<id>.json` (mesma raiz e escrita atômica das ações); projeção no Unity em componente de perfil (`InteractionProfileProjection`) ou nos `InteractionSlot` do prefab, com `source` do perfil e hash de estado.

**Testing**: `node --test` (contrato, CRUD, revisão, dependências, conversão de referencial); Edit Mode (importador/diff/rollback/idempotência, tolerâncias em instâncias, alvo tipado, capability); Play Mode (banco da ilha: dois bancos na mesma região, execução do alvo à liberação, cancelamento, desativação, troca de rotina, regressões `sit/fish/collect_water`); navegador mínimo (API); build do Player.

**Constraints**: Unity é autoridade de NavMesh/execução; sem GLB de preview no runtime; escala uniforme positiva; legados e overrides intactos.

## Architecture Decisions

1. **Perfil = intenção; Unity = projeção**: o Studio grava intenção (slots com pontos locais, ação, atividades); o Unity materializa nos `InteractionSlot` por diff validado, guardando `source.profileId/revision` para idempotência e obsolescência.
2. **Alvo tipado**: `intent.targetId` passa a ser interpretado conforme o tipo da atividade/slot (instância por `ObjectId`, região por `RegionId`), com o Schedule Editor oferecendo ambos e os diagnósticos de `FindTargets` dizendo qual falhou; receitas regionais legadas não mudam.
3. **Capability derivada da receita** da ação publicada; validação contra `ActivityIds` do slot no dry-run.
4. **Referencial**: posição e quaternion locais ao `SmartObject`, +Z frontal; root de gameplay alinhado; escala uniforme positiva obrigatória; hierarquia aninhada com diagnóstico; tolerâncias separadas (conversão, chegada, contato visual).
5. **API única**: o mesmo serviço sustenta UI (09B) e MCP (09C); revisão condicional e dependências (aplicado no Unity = referência).
6. **Prova decisiva**: banco `npc_world_bench_east/west` (região `village_square`, `ObjectId` ≠ `RegionId`) com ação publicada ≠ capability; poço e cais como regressão/segundo caso.

## Project Structure

```text
Tools/FreyjaStudioProof/
├── interaction-profile.js (+ .test.mjs)          # contrato, validação, conversão de referencial
├── interaction-profile-service.mjs (+ .test.mjs) # CRUD, revisão, dependências
├── server.mjs / server.test.mjs                  # rotas /api/interaction-profiles
└── fixtures/interaction/

Freyja/Assets/_Project/
├── Editor/InteractionProfiles/                   # importador, dry-run, diff, rollback, Undo
├── SmartObjects085/Runtime/                      # projeção/identidade do perfil nos slots
├── Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs  # alvo tipado em FindTargets
├── Editor/NpcScheduleEditor/NpcScheduleEditorDestinations.cs # seletor por instância
└── testes Edit Mode e Play Mode correspondentes
```

## Complexity Tracking

A projeção dos pontos nos slots e a correção do alvo tipado tocam o runtime central de NPCs; por isso a regressão dos legados e do Smart Object System é gate de cada tarefa.
