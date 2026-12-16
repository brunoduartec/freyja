# Modelo de dados: Ciclo de vida da ação (schema v4)

## Compatibilidade

| Versão | Origem | Semântica de ciclo |
|---|---|---|
| 1 | 106 | um segmento, `once`, sem fases |
| 2 | 107 | 1–3 segmentos, `once`, sem fases |
| 3 | 109 | v2 + um prop e attach/detach, `once`, sem fases |
| **4** | 114 | v3 + `phase` por segmento + `repeat` |

Ler v1–v3 nunca os converte; exportar devolve a mesma versão. O importador Unity aceita 1–4.

## ActionDefinition v4 (diferença sobre v3)

```json
{
  "schemaVersion": 4,
  "segments": [
    { "id": "…", "clip": { "guid": "…", "localFileId": "…" }, "durationSeconds": 0.83, "playback": "once", "speed": 1, "phase": "enter" },
    { "id": "…", "clip": { … }, "durationSeconds": 2.0, "playback": "once", "speed": 1, "phase": "execute" },
    { "id": "…", "clip": { … }, "durationSeconds": 0.87, "playback": "once", "speed": 1, "phase": "exit" }
  ],
  "repeat": { "mode": "until_stop", "count": null, "stop": { "maxWaitSeconds": 5, "onDeadline": "cut_to_exit" } },
  "prop": { … },
  "events": [ … ]
}
```

## Regras de validação

- `segments`: 1–6; cada fase ≤ 3; `phase` obrigatório; ordem contígua `enter*`, `execute+`, `exit*`.
- `repeat.mode`: `once` | `count` | `until_stop`.
  - `count`: inteiro 1–100; `stop` = `null`.
  - `until_stop`: `count` = `null`; `stop.maxWaitSeconds` em (0, 30]; `stop.onDeadline` = `cut_to_exit` (único valor nesta versão).
  - `once`: `count` e `stop` = `null`.
- Duração de uma iteração = soma das durações de `execute` > 0.
- Eventos (da 109): o estado do prop no início da primeira iteração deve ser igual ao do fim de cada iteração; um `attach` em `execute` exige `detach` em `execute` posterior dentro da mesma iteração. Ao fim da saída o prop está desanexado (regra da 109).
- Campos desconhecidos rejeitados; tudo entra na revisão canônica.

## Estado de ciclo (função pura)

Entrada: documento v4, tempo `t ≥ 0` desde o início da ação, `stopRequestedAt` opcional, `iterationLimit` (contagem, ou janela do preview).

Linha do tempo: `E` = duração da entrada, `I` = duração de uma iteração, `X` = duração da saída.

- `t < E`: fase `enter`.
- Execução: iteração `k = floor((t − E) / I)` (0-based), tempo dentro da iteração `u = (t − E) mod I`.
  - `once`: k máximo 0; `count n`: k < n.
- Pedido de término em `s` (só considerado em `execute`):
  - `fimIter = E + (kₛ + 1)·I`; se `fimIter − s ≤ maxWait`, saída começa em `fimIter`; senão saída começa em `s` (`cutByDeadline = true`).
  - pedido em `enter`: saída começa em `E` (zero iterações); pedido em `exit`: ignorado.
- Saída: `[inícioSaída, inícioSaída + X]`; depois `finished = true`.
- Fronteiras: no instante exato de fronteira vale o segmento/iteração/fase seguinte (mesma regra da 107); eventos no fim de um trecho são entregues antes dos eventos no zero do seguinte.

### Vetores obrigatórios (Node e Play Mode)

| Caso | E/I/X | Entrada | Esperado |
|---|---|---|---|
| início | 0,83/2/0,87 | t=0 | enter, seg 0 |
| fronteira enter→exec | idem | t=0,83 | execute, k=0, u=0 |
| meio iteração 3 | idem | t=0,83+2·2+1 | execute, k=2, u=1 |
| pedido com folga | idem, max 5 | s=1,5 | saída em 2,83 |
| pedido sem folga | idem, max 0,5 | s=1,0 | saída em 1,0, cut |
| pedido na entrada | idem | s=0,4 | saída em 0,83 |
| pedido na saída | idem | s após saída iniciada | ignorado |
| count 3 | idem, count | t=0,83+6 | exit, seg exit |

## Execução Unity

- `StudioAction` serializa `phase` por segmento e `repeatMode`, `repeatCount`, `stopMaxWaitSeconds`; leitura de assets v1–v3 assume `once`/sem fase.
- Cursor por execução (no `NpcAnimatorBindings`, não no asset): fase, iteração, índice de segmento, tempo local, `stopRequestedAt`.
- `RequestStop(token)`: registra `stopRequestedAt` uma vez; chamadas repetidas são no-op.
- Receita: `{ "action": "play_animation", "animation": "studio:<id>", "until": "schedule_end" }` válido apenas para `studio:` e ação `until_stop`; sem `until`, uma ação `until_stop` é rejeitada na execução (`studio_action_needs_schedule_end`).
- `ActivityExecution`: ao expirar com o passo atual nessa forma, chama `IActivityStopPorts.RequestStop` uma vez, mantém `Running` até o poll retornar `Succeeded`, e só então segue para o próximo passo (com `scheduleEndedNormally = true`).
