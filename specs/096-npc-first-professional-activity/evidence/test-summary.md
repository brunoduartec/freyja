# Resultados de validação — NPC fish

Data: 2026-11-28. Projeto Unity 6000.3.25f1, cena `Assets/_Project/Scenes/Ilha_Principal.unity`.

## Testes automatizados

- Unity EditMode: `Freyja.SmartObjects.Tests.SmartObjectAuthoringTests.ActivityLocationDestinationsUseCompatibleSmartObjectRegions` — **PASS** (0.118 s). Confirma descoberta genérica da região Smart Object compatível como destino.
- `dotnet run --project Tools/NpcScheduleSimulator -- --test` — **PASS**, 174 assertions. Inclui a nova entrada `fish@pier` para `world_ivo` e os casos já existentes do simulador.
- Unity PlayMode fixtures — **PASS**, todos filtrados/executados via Test Runner assíncrono: `CancellingOneRequestReleasesOnlyItsOwnReservation`, `TwoClaimsOccupyDistinctSlotsAndThirdClaimIsRejected`, `UnreachableApproachReleasesItsReservation`, `OwnerDisableAndDestroyReleaseOnlyOwnedClaim` e `NpcGameObjectDisableClearsAdapterStateForReactivation`. São testes dos contratos Smart Object existentes, não do roteiro completo de pesca.
- O ciclo de pesca e os cenários P07/P09 abaixo foram testados manualmente no Editor em Play Mode.

## Play Mode real

- O JSON canônico de `world_ivo` foi salvo pelo `NpcScheduleEditorWindow.Save()` através da Session/Repository do Schedule Editor. A atividade `fish` carregou no Play Mode para a janela 10:30–12:30, destino simbólico `pier`; a atividade posterior é `sit`.
- O Debug Monitor mostrou execução `fish`, destino Smart Object `pier_fishing`, navegação `Succeeded`/`PathComplete`, slot ocupado e clip atual `HumanF@Fishing01 - Loop`.
- O Ivo chegou ao ponto, alinhou, equipou `LowPolyFishingRod` em `RightHand` e permaneceu no loop real. O clip tem 4 s e importação Humanoid em loop; o Animator indicou o clip oficial durante a execução. A captura Game View está em `ivo-fishing-loop-final.png`.
- Após despausar o relógio via `NpcDebugDiagnostics.SetClockPaused(false)`, o fim da janela avançou a receita para `HumanF@Fishing01 - Stop`, removeu o prop e liberou `pier_fishing/fish`. O compromisso posterior começou; o Ivo chegou a `npc_world_bench_east`, entrou em `sit`/`wait` e tocou `Sitting_Idle_Loop`, sem a vara. Capturas: `ivo-fishing-debug-monitor.png`, `ivo-next-sit-final.png`, `ivo-next-sit-debug-monitor.png`.
- Cancelamento P07, via botão/API real `NpcDebugDiagnostics.CancelActivity("world_ivo")`, enquanto o Ivo estava em `fish`/`wait`, Loop e prop equipado: resultado `cancel_forwarded_to_activity_coordinator`, clip Stop, prop ausente e slot Available. JSONs antes/depois: `p07-fish-before-cancel.json`, `p07-fish-after-cancel.json`.
- Desativação P07: desativei o GameObject do Ivo durante `fish`/`wait`; após um frame e limpeza, o root continuou inativo, o prop sumiu e o slot ficou Available. Snapshots: `p07-fish-before-disable.json`, `p07-fish-after-disable-clean.json`; monitor: `p07-fish-disabled-debug-monitor.png`.
- Destroy P07: `Object.Destroy` no GameObject do Ivo durante outro `fish`/`wait` e Loop/prop. Depois da destruição não havia root Ivo na cena, o slot estava Available e o Monitor registrou `ActivityCancelled` com `reservation_invalid` durante o teardown do owner. Snapshots: `p07-fish-before-destroy.json`, `p07-fish-after-destroy.json`.
- Reuso P09: abri Schedule Editor, salvei provisoriamente Helena em `fish -> pier` (Ivo ficou idle para evitar disputa), e durante Play Mode copiei para os campos genéricos runtime da Helena o prefab/mão/offset/escala da vara do Ivo. Helena executou `fish`/`wait`, tocou o mesmo `HumanF@Fishing01 - Loop` e prendeu a vara em `RightHand` com escala mundial 1.0. Evidência: `p09-helena-fish-loop.json` e `p09-helena-debug-monitor.png`.
- Regressões P09 no Play Mode real, com agenda original restaurada: Helena fez `wander` às 10:30 com `HumanM@Walk01_Forward`; o Debug Monitor avançou o relógio para 19:00 e a Helena entrou em `idle` no ponto `world_helena_home` com `HumanM@Idle01`. Evidência: `p09-helena-wander-playmode.json`, `p09-helena-idle-playmode.json`, `p09-helena-idle-debug-monitor.png`. `sit` posterior já havia sido observado no ciclo P06.
- As rotinas temporárias de Ivo e Helena foram restauradas pelo Schedule Editor Session/Save; SHA-256 byte a byte conferidos contra backups: `world_ivo.json` `7e8a21fc09034dc25f9a02fa007fb6d970a809bfdeddadc52615e45a9f60bfdb`, `world_helena.json` `f9c14459f384498f6e91c17718bb9b7ec764587e3e8a612caca3232f7fb66e2d`.
- Play Mode foi encerrado. Unity confirmou `playMode=stopped`, cena principal `isDirty=false`, e o relógio salvo permaneceu `hour=10.5`, `cycleSeconds=96`, `advanceClock=false`.

## Compilação e Console

- Unity informou `compilationFailed=false`, `compiling=false`; nenhuma falha de compilação. O Console final tem um erro de uma consulta `script_eval` minha que acessou `NavMeshAgent.isStopped` com o agente desativado, além de aviso transitório do Unity AI/Account API por indisponibilidade de rede. Esse erro veio da instrumentação de inspeção, não do código/testes do projeto; não limpei o Console para ocultá-lo.

## Limites

- O caminho de pesca completo foi validado no cais com navegação normal. A falha de approach inalcançável e a disputa foram cobertas por fixtures PlayMode Smart Object existentes; não simulei path bloqueado na cena principal.
- No smoke test Helena, os campos genéricos de prop foram copiados em runtime do Ivo e as rotinas foram salvas temporariamente pelo Schedule Editor. Não persisti uma segunda configuração/agenda de NPC no projeto.
- Nenhum teste específico novo de PlayMode para a receita `fish` foi criado; não era necessário para observar os cenários reais e fixtures existentes.
