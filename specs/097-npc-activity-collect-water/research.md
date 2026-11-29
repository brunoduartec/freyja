# Pesquisa e decisões — collect_water

## Contratos locais verificados

- Branch de implementação anterior: `096-npc-first-professional-activity`; `report.md` registra `fish` executado por rotina real do `world_ivo`, com reserva do cais, animação, prop em `RightHand`, limpeza e início posterior de `sit`.
- A receita canônica `fish` usa `find_target`, `reserve_slot`, `move_to`, `align_to`, `occupy_slot`, `equip_prop`, `play_animation`, `hold_animation`, `wait schedule_end`, `unequip_prop`, retorno ao ponto de abordagem e `release_slot`.
- Os actions declarados em `recipes.schema.json` já incluem `equip_prop` e `unequip_prop`; o schema atual da etapa de receita não declara destino diferente do alvo de agenda.
- `ActivityStep` expõe `Action`, `Capability`, `Target`, `Point`, `Animation`, `Until` e `DurationSeconds`. `ActivityIntent` atualmente transporta apenas `TargetId` como alvo de atividade. O fluxo de autoria usa uma única célula JSON `targetId`.
- `NpcUnityActivityPorts` já possui operações de attachment, animação e navegação; `NpcScheduleEditorDestinations` enumera destinos simbólicos da cena.
- O `ActivityCoordinator` já registra uma `terminalOccurrence`; confirmar nos testes que esse bloqueio evita repetir uma atividade curta na mesma ocorrência antes de alterar o Scheduler.
- Lacuna confirmada na 10.1: `NpcUnityActivityPorts.Release()` destruía o prop junto com o claim da fonte. Para levar o balde até outro destino, ownership do prop precisa seguir o `executionId`, sobreviver a `release_slot` e terminar em `unequip_prop`/cleanup terminal ou desativação; o comportamento padrão de `fish` deve continuar coberto por regressão.
- `find_waypoints` resolve hoje exclusivamente `intent.TargetId`. O destino secundário será passado como selector explícito `target: "delivery_target"`, sem mudar o destino das rotinas antigas.

## Asset Tripo

- Original: `tripoai/fonte/tripo_convert_441d3dc1-e71b-4585-96a0-45f8903d8e16.glb`.
- Inspeção somente leitura via Blender MCP em subprocesso isolado: um objeto GLB de malha com 199.855 vértices, 335.470 polígonos, um slot de material e bounds aproximados de 1,00 × 0,64 × 0,98 m.
- A malha contém muitas ilhas de conectividade; 357 componentes têm ao menos 20 vértices. Isso não confirma que a ilha visual do balde esteja limpa. A decisão de extração depende de inspeção visual no Blender antes de editar.
- O GLB original ainda não foi modificado. Não houve uso de Tripo AI.

## Decisões de implementação

- Priorizar a composição de operações já registradas e reusar o attachment de prop da atividade `fish`.
- Para fonte e entrega, só estender rotina/intent/editor caso os contratos confirmados realmente exijam um segundo destino simbólico.
- Desacoplar prop equipado da reserva do Smart Object somente na propriedade/cleanup da execução; não manter a reserva da fonte durante transporte.
- Liberar o slot após deixar o ponto de pose com o balde; reservar apenas a fonte e não o destino de entrega.
- Não atribuir água simulada ao balde. O estado transportado é apenas o prop visual.
- Usar clips locais disponíveis; compatibilidade e legibilidade devem ser confirmadas na cena/Avatar reais.
