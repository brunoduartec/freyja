# Relatório de implementação · 109 Prop e eventos na ação

Data: 2026-12-01 · Branch: `109-action-prop-events` (a partir de `113-studio-workspaces` @ 254d3b2) · Implementado por subagente (Haiku), verificado pela sessão coordenadora.

**Estado: parcial.** Contrato v3, UI, preview e execução no binding de animação implementados e testados; a porta de atividade (prop e claim por `ExecutionId` com conclusão via `schedule_end`, dois NPCs) foi implementada mas não validada em Play Mode.

## Commits

| Commit | Conteúdo |
|---|---|
| 1ecc74d | Gates T001/T002 (107 integrada; prop FishingRod) |
| b51f266 | Contrato v3 com prop e eventos attach/detach |
| 13b0878 | Prop e eventos no Composer, upgrade explícito v2→v3 (US1) |
| 04dde65 | Estado do prop na prévia derivado do tempo (US2) |
| d8432f7 | Prop e eventos attach/detach no Unity (US3, parcial) |
| 3758f0e | README e T024 |

## Verificação (repetida pela sessão coordenadora em 01/12)

| Suíte | Antes | Depois |
|---|---|---|
| `npm test` (Tools/FreyjaStudioProof) | 48/48 | **62/62** |
| Unity Edit Mode (todas) | 90/90 | **98/98** |
| Unity Play Mode (todas) | 17/17 | **21/21** (inclui `EventsDeliverOnceInOrderAcrossAdvancesAndCompletion`, `OneFrameCrossingSeveralEventsDeliversAllInOrder`, `FailureFromPropEventStopsActionAndReportsReason`, `ActionWithoutPropDeliversNoEvents`) |
| `ui-action-prop-events.check.mjs` (Docker) | — | 13/13 (subagente) |
| `ui-action-prop-preview.check.mjs` (Docker) | — | 22/22 (subagente) |
| Regressão API v1/v2 (`api-actions.check.mjs`, cópia adaptada ao catálogo atual) | 17/17 | 17/17 (subagente) |
| Build Player macOS com fixture temporária | — | Succeeded; ação, `StudioFishingRod.prefab` e `UAL1_Standard.fbx` incluídos por referência direta; fixture removida (subagente) |

O subagente relatou 6 falhas em `WorldBuilder.IntegrationTests`. Causa: árvore de pastas vazias sem `.meta` em `Library/PackageCache/org.khronos.unitygltf@…/Runtime/Plugins/UnityGLTF` (criada em 01/12 06:40, fora do Git), que fazia `AssetDatabase.Refresh` registrar erro no `SetUp`. Removida a árvore vazia (cache regenerável), as 6 passam; não havia relação com a 109.

## Decisões fora do plano (a revisar)

1. Upgrade por PUT só v1→v2 e v2→v3; rebaixamento recusado.
2. Prévia localiza o osso da âncora por sufixo `mixamorig*` (raiz do GLB do clip é `IvoBatista_1`).
3. Pivot no runtime aplicado deslocando o modelo por −pivot sob uma raiz com o fit; equivalente à prévia, sem verificação visual no jogo.
4. A UI edita escala uniforme; documentos com escala não uniforme são regravados uniformes ao salvar pela página.

## Mudanças de ambiente (fora do Git)

- Pastas de origem do Studio alteradas durante a implementação: modelos `Art/Characters/Residents/Moradores060/IvoBatista`, animações `Art/Animations/Tools`, props `Art/Props/Tools`. Catálogo preparado atual: `Fishing01_Loop`, `FishingThrow01`, `Interact`, `PickUp_Table`, `IvoBatista`, `FishingRod`, `WaterBucket` (geração `5ff25ade…`). Os checks `ui-sequence-playback` e `api-actions` da 107 dependem de `Punch_Jab` e do prefixo `Armature|` e precisam de adaptação ou do catálogo anterior.

## Pendências

- **T021/T022**: validar em Play Mode a porta de atividade — instância e claim por `ExecutionId`, conclusão por `schedule_end`, interrupção com prop anexado, falha, desativação, duas execuções simultâneas e atividade legada depois.
- Verificação visual do prop no jogo (pivot/encaixe na câmera real).
- Decidir sobre escala não uniforme na UI.
- 108 T020 (cinco participantes) segue pendente e foi tratada como não bloqueante para esta entrega.
