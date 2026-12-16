# Quickstart e evidências · 114 Ciclo de vida da ação

Registro das verificações da implementação. Cada item tem o comando ou a leitura que o sustenta.

## Gates (Fase 1)

- **T001 (decisão registrada)**: a 109 está parcialmente implementada (`specs/109-action-prop-events/report.md`, estado "parcial"). Por decisão do usuário, a 114 segue sobre a 109 como está. Pendências da 109 (T021/T022) não são fechadas pela 109; são cobertas pelos testes Play Mode da 114 descritos em `tasks.md` (T016), com o caminho real por receita `play_animation studio:<id>` com `until: "schedule_end"`.
- **T002 (shape e comportamento atual)**:
  - Shape v3 efetivo: `StudioAction.cs` serializa `propInstanceId`, `propAnchor*`, `propPrefab`, `propLocal*` e `events` (linhas 58–64); `Tools/FreyjaStudioProof/server.mjs` valida v3 em `validateActionShape` / `validateEventsShape`.
  - Cursor de eventos em `NpcAnimatorBindings.cs`: `actionEventCursor` (linhas 70, 110, 178–185, 216), entregue por `DeliverActionEvents(upTo)` na ordem do tempo global.
  - Comportamento atual de `ActivityExecution.cs` ao expirar durante `play_animation`: `Tick` (linha 63–65) calcula `expired` e `scheduleWait` (só `wait until schedule_end`); se expirou e não é `scheduleWait`, chama `Cancel("schedule_expired")`. Logo, hoje um `play_animation` em execução é cancelado no fim do bloco da agenda, sem saída.
- **T003 (fixture)**: catálogo preparado geração `5ff25ade84c9423eb80485164a934338`, rig Ivo `1c7454b1464f64940a8585f7c956067e:2265145618601765656`.
  - `Fishing01_Loop` (`594d…:7400000`): `loop: true`, recusado para segmentos.
  - Clips escolhidos (não-loop): entrada `PickUp_Table` (0,8333 s), execução `Interact` (2,0 s), saída `FishingThrow01` (1,3 s).
  - Props: `FishingRod` (`a9f6c24c…:2304344848807131956`), `WaterBucket`.
  - `Punch_Jab`, citado no plano, não existe mais no catálogo; não é usado.

## Fase 2 · Contrato v4 e estado de ciclo (T004–T008)

- **T004/T005**: `Tools/FreyjaStudioProof/action-lifecycle-state.test.mjs` (21 casos) e `action-lifecycle-state.js` (`resolveLifecycle`, `lifecycleSpan`). Vetores do data-model (E=0,83; I=2; X=0,87) passam: início, fronteira, meio da iteração 3, pedido com folga (saída em 2,83), sem folga (corte em 1,0), na entrada (saída em 0,83), `count 3` (saída em 6,83).
- **T006/T007**: casos v4 em `Tools/FreyjaStudioProof/server.test.mjs` (5 testes: válido com reabertura e export; once/count sem fases; 24 recusas com revisão preservada; prop mantido entre fases; upgrade v3→v4 e rebaixamento recusado). Implementação em `server.mjs` (`validateRepeat`, `validateLifecyclePhases`, `validateLifecycleEvents`; limite 6 segmentos e 3 por fase só em v4; upgrades `3→4` e `4→4`).
- **T008**: `npm test` em `Tools/FreyjaStudioProof`: 88/88 (linha de base 62/62 + 21 do estado de ciclo + 5 contratos v4). Regressão v1–v3 coberta pelos testes existentes do `server.test.mjs`.
