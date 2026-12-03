# Quickstart: Interaction Point Editor 09A (inventário e decisões da T001)

**Data**: 2026-12-02 · **Branch**: `132-interaction-point-fundacao` · **Fontes**: `spec.md`, `plan.md`, `tasks.md`

Este documento é o inventário de partida da 09A. Cada referência foi verificada por grep/Read no código atual. Caminhos de linha são de `Freyja/Assets/_Project/...` quando não indicados.

Legenda: **[fato]** = observado no código ou na cena; **[divergência]** = difere da spec/plano; **[hipótese]** = a confirmar em teste.

## 1. Modelo de execução (Smart Objects 085)

Pasta: `SmartObjects085/Runtime/`

| Símbolo | Arquivo:linha | Fato |
|---|---|---|
| `SmartObject` (MonoBehaviour) | `SmartObject.cs:8` | Campos serializados `objectId` (L10), `regionId` (L11), `slots` (L12). |
| `SmartObject.ObjectId` / `RegionId` / `Slots` | `SmartObject.cs:14-16` | Propriedades públicas. |
| `SmartObject.IsAvailable` | `SmartObject.cs:17` | `isActiveAndEnabled && activeInHierarchy`. |
| ID vazio vira GUID | `SmartObject.cs:30` | `objectId` vazio recebe `Guid.NewGuid()` (N). |
| Registro no `OnEnable` | `SmartObject.cs:22` | Chama `SmartObjectRegistry.Register(this)`. |
| `TryGetSlot`, `HasDuplicateSlotIds` | `SmartObject.cs:42`, `:55` | Slot por ID local; duplicidade de `slotId` no objeto. |
| `SetSlotEnabled`, `InvalidateClaims` | `SmartObject.cs:72`, `:87` | Habilitação e invalidação de reserva (internal). |
| `InteractionSlot` (classe) | `InteractionSlot.cs:16` | Campos: `slotId` (L18), `activityIds` (L19), `approach` (L20), `pose` (L21), `enabled` (L22). |
| Propriedades do slot | `InteractionSlot.cs:29-34` | `SlotId`, `ActivityIds`, `Approach`, `Pose`, `IsEnabled`, `State`. |
| `SupportsActivity` / `TryGetFirstCompatibleActivity` | `InteractionSlot.cs:45`, `:53` | Compara por string (trim) com `ActivityIds`. |
| `Claim` / `Release` (dono e token transitórios) | `InteractionSlot.cs:86`, `:102` | Dono/token/ocupação não são persistidos. |
| `SmartObjectRegistry` (static) | `SmartObjectRegistry.cs:35` | Dicionário `ObjectsById` por ObjectId com `HashSet<SmartObject>`. |
| `Register` / `Unregister` | `SmartObjectRegistry.cs:71`, `:85` | Aviso e evento `DuplicateObjectIdDetected` em duplicata (L80-81). |
| `TryGetById` | `SmartObjectRegistry.cs:95` | Só retorna se `group.Count == 1` (L99): ID duplicado é excluído. |
| `FindCandidates(origin, activityId, regionId)` | `SmartObjectRegistry.cs:105` | Delega ao overload de coleção. |
| `FindCandidates(origin, activityIds, regionId)` | `SmartObjectRegistry.cs:111` | Filtro de região em L123 (`RegionId == regionId`); ignora objetos com slot duplicado (L126); casa `activityIds` com `TryGetFirstCompatibleActivity` (L124-129). |
| `TryReserve` | `SmartObjectRegistry.cs:147` | Falhas `DuplicateObjectId` (L157) e `InvalidConfiguration` (L160). |

**Decisão**: reaproveitar integralmente `SmartObject`, `InteractionSlot`, `SmartObjectRegistry`, `ReservationHandle` e `SmartObjectReservationOwner`. Não criar um modelo paralelo.

**[divergência]** A spec (Key Entities e FR-005) e o plano citam `ObjectId` no `InteractionSlot`. No código, `ObjectId` existe só em `SmartObject` (`SmartObject.cs:14`); o slot não tem esse campo. O slot é endereçado por `slotId` dentro do objeto.

## 2. Publicador e `at_slot`

Arquivo: `Editor/FreyjaStudioProof/StudioActionPublisher.cs`

| Ponto | Linha | Fato |
|---|---|---|
| Validação de template | `:52-53` | `template` aceita `in_place` ou `at_slot`; `at_slot` exige `capability`. |
| `targetKind` do publicado | `:90` | `in_place` → `location`; `at_slot` → `object`. |
| `BuildRoutedRecipe` | `:215` | Receita roteada; `find_target` em `:240`. |
| `BuildRecipe` (receita não roteada) | `:271` | `at_slot` gera `find_target(capability, intent_target)` (`:282`), depois `reserve_slot`, `move_to approach`, `align_to pose`, `occupy_slot`, animação, `release_slot`. |
| `approach_requires_at_slot` | `:205` | Goto de aproximação só com `at_slot`. |

Testes existentes da receita: `Editor/FreyjaStudioProof/Tests/EditMode/StudioActionPublishPlanTests.cs:102-104` (sequência esperada com `find_target` primeiro) e `StudioActionPublisherGotoTests.cs:82-94`.

Interface do publicador (`StudioActionPublisherWindow.cs:13`, `:38`): template `at_slot` com seleção de capability.

**Receita e capability.** A receita grava `find_target` com `capability` (capability derivada hoje da escolha do autor no publicador, não da receita). A spec (FR-006) manda derivá-la da receita e validar contra `ActivityIds`.

## 3. Execução: `FindTargets` e seletor do Schedule Editor

### 3.1 Execução

| Ponto | Arquivo:linha | Fato |
|---|---|---|
| Passo `find_target` | `Scripts/NpcScheduling/Execution/ActivityExecution.cs:105-107` | `target = step.Target == "intent_target" ? intent.TargetId : step.Target`; chama `ports.FindTargets(target, step.Capability, intent.NpcId)`. |
| Falha sem candidato | `ActivityExecution.cs:108` | `reason = "target_unavailable"`: sem diagnóstico de qual alvo falhou. |
| Interface | `Scripts/NpcScheduling/Execution/ActivityExecutionModels.cs:115` | `IList<ActivityCandidate> FindTargets(string targetId, string capability, string npcId)`. |
| Implementação | `Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs:146-164` | **Interpreta `targetId` como região**: L151 chama `SmartObjectRegistry.FindCandidates(actor.position, capability, targetId)`, ou seja, o terceiro parâmetro (`regionId`) recebe o ObjectId. |
| Filtro de caminho | `NpcUnityActivityPorts.cs:166-176` | `HasCompletePath` (NavMesh) antes de adicionar candidato. |
| Candidato | `NpcUnityActivityPorts.cs:161` | `ActivityCandidate(key, item.Object.ObjectId, approach, pose, distância)`. |
| Reserva | `NpcUnityActivityPorts.cs:185-186` | `TryReserve` exige `candidate.TargetId == source.Object.ObjectId`. |
| Alinhamento | `NpcUnityActivityPorts.cs:21`, `:330`, `:336` | `alignmentTolerance = 1.35f`; falha com `pose_alignment_out_of_range` (L330); depois `actor.SetPositionAndRotation` (L336). |
| Regiões de caminhada | `NpcUnityActivityPorts.cs:178-179` | `FindWaypoints(regionId)`, separado de `FindTargets`. |

**[divergência — defeito de contrato confirmado]** Para `targetId = "npc_world_bench_east"`, `FindCandidates` filtra por `RegionId == "npc_world_bench_east"`. Como o banco tem `regionId = village_square`, o resultado é vazio e o NPC falha com `target_unavailable`. Com `targetId = "village_square"`, os dois bancos entram e o NPC escolhe o mais próximo, não o indicado.

### 3.2 Seletor do Schedule Editor

Arquivo: `Editor/NpcScheduleEditor/NpcScheduleEditorDestinations.cs` (216 linhas)

| Ponto | Linha | Fato |
|---|---|---|
| `UsesPoints` | `:40-41` | Atividades `studio_*` ou `stroll_to_point` com `Location` usam a lista de pontos. |
| `Choices(activityId, targetKind)` | `:43` | Lista de opções por `TargetKind`. |
| `CaptureSmartObjects` | `:113-147` | Só cena ativa (`IsInActiveScene`, `:207`). Regiões (`RegionId`) para atividades de slot: `:119-146`. |
| Opções de região (Location) | `:126-137`, `:183-186` | Valor = `RegionId`; status `resolved` ou `unavailable`. |
| `AddObjectsForActivities` | `:149-181` | Filtra slots por `SupportsActivity(activityId)` (ID da atividade, `:155`). |
| Opções de instância (Object) | `:157-170` | `Id = item.ObjectId` (L163); duplicidade marcada (L159, L164). |
| Status por ObjectId | `:172-180` | `ambiguous` quando há mais de um objeto com o ID. |

Enum: `Scripts/NpcScheduling/Core/ScheduleModels.cs:8` `TargetKind { None, Location, Object }`.
Uso no editor: `Editor/NpcScheduleEditor/NpcScheduleEditorWindow.cs:442` (`Choices("wander", TargetKind.Location)`).

**Decisão (T007)**: o seletor já oferece `ObjectId` para `TargetKind.Object` e `RegionId` para `Location`. O trabalho é fazer `FindTargets` interpretar o alvo pelo tipo (instância × região) sem mudar as receitas regionais. Reaproveitar `Choices`, `AddObjectsForActivities` e o status existente.

**[divergência]** Há dois casos com a atividade de agenda em `Location`, mesmo com slot de objeto:
- `sit` é `Location` em `NpcScheduling/Data/activities.json:15-16`. O Schedule oferece só regiões para `sit`; o banco nunca aparece como instância nessa atividade.
- `fish` é `Location` em `activities.json:40-41`, mas o slot `fish` do cais é de objeto. O cais funciona só por região.

## 4. Catálogo do Studio (T005) e rota

| Ponto | Arquivo:linha | Fato |
|---|---|---|
| Classe do catálogo | `Editor/FreyjaStudioProof/StudioProofSourceCatalog.cs:12` | Itens de animação, prop, modelo. Nenhuma referência a `SmartObject` ou `InteractionSlot` (grep = 0). |
| `Item` / `Manifest` | `StudioProofSourceCatalog.cs:35`, `:53` | `Manifest` com `schemaVersion`, `generationId`, `items`. |
| Caminho de saída | `StudioProofSourceCatalog.cs:152`, `:215` | `Tools/FreyjaStudioProof/previews/source-catalog.json`. |
| Leitura de animações | `StudioProofSourceCatalog.cs:155`, `:212` | `ReadPublishedAnimationFolders`, `ReadPreparedAnimations`. |

Rota Node: `Tools/FreyjaStudioProof/server.mjs`
- `readSourceCatalog()` `:250-259`: valida `schemaVersion === 1` e `generationId` (32 hex).
- `GET /api/source-catalog` `:2232-2234`: `response(res, 200, await readSourceCatalog(), no-store)`.
- `GET /api/authoring/sources` `:1647`; `GET /api/source-manifest` `:2214`; `GET /api/locations` `:2223`.
- Prefixo `/api/...` novo: `/api/interaction-profiles` (T004). Não existe hoje (grep).

**Decisão (T005)**: acrescentar ao catálogo apenas os objetos interativos (banco, poço, cais), com referencial local e geometria de preview. Reaproveitar `StudioProofSourceCatalog` e `readSourceCatalog`, sem GLB no runtime.

**Decisão (revisão da ação)**: action.revision = token texto publicado (string não vazia, igual ao `source.revision` da receita e ao `actions[id].revision` do catálogo); a revisão do perfil continua inteiro ≥ 1.

## 5. Cena e prefabs (grep pontual, sem dump)

Cena: `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`

| Caso | Onde | Valores |
|---|---|---|
| **Banco Leste (decisivo)** | Override `objectId` em `Ilha_Principal.unity:127945`; `regionId` em `:127949`; nome `"NPC Integration Bench — East"` em `:127925` | `ObjectId = npc_world_bench_east`, `RegionId = village_square` |
| Banco Oeste (par) | `:97127` (objectId), `:97131` (regionId), nome `:97107` | `npc_world_bench_west`, `village_square` |
| Prefab do banco | `Freyja/Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab` (guid `3171e242cb0794fcba01f8d25888fa45`, em `BenchProvisional.prefab.meta`) | Padrão: `objectId: dee7c10537c94b579a6ca56c6884f1a5`, `regionId: Largo` (`.prefab:53-54`). Slots `sit_left`, `sit_right`, ambos com `activityIds: [sit]` (`:56-64`). |
| **Poço (regressão)** | Prefab `Freyja/Assets/_Project/Art/Environment/CollectWater/StoneWell_CollectWater.prefab:165-166`, slot `collect_water` em `:168`. A cena não tem override (grep de `water_source_square` na cena = 0). | `ObjectId = RegionId = water_source_square`. Esconde o defeito. |
| **Cais (regressão)** | Cena `Ilha_Principal.unity:22355` (`objectId: pier_fishing`), `:22356` (`regionId: pier`), GameObject `fileID: 362333984`. Slot `fish` com approach/pose em `:22358-22362`. Ponto de localização `pier_fishing_point` com `regionId: pier` em `:95102-95103`. | `ObjectId ≠ RegionId`, mas a atividade `fish` é `Location` e o alvo é região: funciona hoje por região. |

Agenda que usa o poço: `NpcScheduling/Data/npcs/world_integration/world_ivo.json:7` (`collect_water`, `targetId: water_source_square`).

**Banco decisivo escolhido**: `npc_world_bench_east` (região `village_square`), com o banco oeste como segundo banco na mesma região. Condições:
- `ObjectId ≠ RegionId` (`npc_world_bench_east` ≠ `village_square`).
- Atividade publicada `studio_*` ≠ capability `sit`.
- O slot do banco precisa conter a atividade publicada em `ActivityIds`, além de `sit`. Hoje ele tem só `sit`. Essa inclusão é feita pelo perfil (09A).

**Caso de regressão**: poço (`water_source_square`, mesmo ID e região, `collect_water`) e cais (`pier_fishing` × `pier`, `fish`, região). Os dois devem passar sem mudança de comportamento.

## 6. Convenção de testes

### 6.1 Unity (Edit Mode / Play Mode)

Não há pasta de testes em `Scripts/NpcScheduling/`. Os testes ficam perto do domínio:

| Área | Edit Mode | Play Mode |
|---|---|---|
| Smart Objects 085 | `SmartObjects085/Tests/EditMode/SmartObjectRegistryTests.cs`, `SmartObjectAuthoringTests.cs` | `SmartObjects085/Tests/PlayMode/SmartObjectLifecycleTests.cs`, `SmartObjectDemoTests.cs` |
| Publicador / receitas (`at_slot`) | `Editor/FreyjaStudioProof/Tests/EditMode/StudioActionPublishPlanTests.cs`, `StudioActionPublisherGotoTests.cs`, `StudioActionPublisherTests.cs`, `StudioProofSourceCatalogTests.cs` | `NpcAnimation091/Tests/PlayMode/StudioActionPlaybackTests.cs`, `StudioActionRoutineTests.cs`, `StudioActionPublishedRoutineTests.cs`, `StudioActionMultiPropTests.cs`, `StudioActionGotoPlaybackTests.cs` |
| Agenda de mundo | `Editor/NpcWorldAgendas/Tests/EditMode/NpcWorldAgendaTests.cs` | `Editor/NpcWorldAgendas/Tests/PlayMode/NpcWorldPauseTests.cs` |
| Regiões | `Editor/NpcLocationRules/Tests/EditMode/NpcLocationRulesTests.cs` | — |
| Schedule ao vivo | — | `Editor/FreyjaStudioProof/Tests/PlayMode/NpcScheduleLiveStatePlayModeTests.cs` |

Asmdefs de teste: `Freyja.SmartObjects.EditModeTests`, `Freyja.SmartObjects.PlayModeTests`, `Freyja.NpcAnimation.EditModeTests`, `Freyja.NpcAnimation.PlayModeTests`, `Freyja.NpcWorldAgendas.EditModeTests`, `Freyja.NpcWorldAgendas.PlayModeTests`, `Freyja.NpcLocations.EditModeTests`.

Rodar: pelo Unity Test Runner ou pela CLI `unity` (verificar com `unity --help`; não executado nesta T001). Usar o MCP do Unity só para consultar a cena ativa, conforme `Tools/MCP/README.md`.

Para a 09A, os filtros esperados são: `SmartObjects` (EditMode e PlayMode), `StudioActionPublish` (EditMode), `StudioActionPlayback`/`StudioActionRoutine` (PlayMode), `NpcWorldAgendas`, `NpcLocations`, mais os novos testes de alvo tipado (T006) e importador (T008).

### 6.2 Node (`Tools/FreyjaStudioProof`)

- `package.json` `scripts.test`: `node --test` (`:7`). Atalho: `test:authoring` = `node --test authoring-state.test.mjs` (`:8`).
- Teste focado: `node --test <arquivo>.test.mjs` a partir de `Tools/FreyjaStudioProof/`.
- Testes existentes que cobrem a API: `server.test.mjs`, `routine-routes.test.mjs`, `mcp-server.test.mjs`, `mcp-http.test.mjs`, `action-catalog-compat.test.mjs`, `animation-folders.test.mjs`.
- Novos (09A): `interaction-profile.test.mjs` (T003), `interaction-profile-service.mjs` com teste (T004).

**[pendência]** Existe um arquivo não rastreado `Tools/FreyjaStudioProof/interaction-profile.test.mjs` (199 linhas), que não estava no `git status` do início da sessão. Não foi criado nem alterado nesta T001. Confirmar antes de T003 se é trabalho de outra sessão.

## 7. Verificações de regressão desta T001

- Specs 128, 130 e 131 aparecem no log da `main` (`git log main`). A 127 e a 129 não foram localizadas por essa busca. A rota `Spec 129` aparece em `server.mjs:749`.
- Nenhum arquivo de código foi alterado. Só este `quickstart.md` e a marcação de T001 em `tasks.md`.

## 8. Pendências para T002 em diante

- T002 deve usar IDs distintos: alvo `npc_world_bench_east`, região `village_square`, atividade publicada `studio_*`, capability `sit`. Falha esperada hoje: `target_unavailable`.
- Confirmar em Play Mode (T010) a hipótese do cancelamento com desativação do objeto em cada fase.
- Confirmar em Edit Mode (T006) se a derivação da capability pela receita substitui o campo `capability` do publicador sem quebrar `StudioActionPublishPlanTests`.
