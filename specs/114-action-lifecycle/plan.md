# Implementation Plan: Ciclo de vida da ação

**Branch**: `114-action-lifecycle` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification in `specs/114-action-lifecycle/spec.md`.

## Summary

Acrescentar fases (`enter`/`execute`/`exit`) e política de repetição ao documento de ação, como **schema v4** sobre a v3 da 109. Um módulo puro calcula o estado de ciclo (fase, iteração, segmento, tempo local, prop) a partir do tempo e de um instante opcional de pedido de término; preview, testes Node e o runtime Unity seguem a mesma regra. No Unity, o relógio sequencial de `NpcAnimatorBindings` passa a percorrer fases e iterações, e o `ActivityExecution` aprende um único caso novo: um passo `play_animation` de ação Studio marcado `until: "schedule_end"` recebe **pedido de término** em vez de cancelamento quando a agenda expira.

## Technical Context

**Language/Version**: Node.js 22 ESM (serviço), JavaScript ES modules + Three.js 0.181.2 (página), C# Unity 6000.3.25f1.

**Primary Dependencies**: as já instaladas (Node built-ins, Three.js, Newtonsoft.Json, Playables). Nenhuma nova.

**Storage**: JSON de ação em `Freyja/Assets/_Project/Studio/Actions/Definitions/` (raiz montada no Docker); `StudioAction` asset com fases/repetição serializados; estado de ciclo só em memória por execução.

**Testing**: `node --test` (contrato v4, módulo de ciclo); Unity Edit Mode (importador v4, loader de receitas); Play Mode (término pela agenda, cancelamento por fase, iterações, legado); build Player com fixture; verificação no navegador com script `ui-*.check.mjs` contra o Studio Docker.

**Target Platform**: Freyja Studio (Docker, `127.0.0.1:18009`) e Unity Editor/Player, Built-in RP.

**Project Type**: serviço local API-first + página web + integração Unity.

**Performance Goals**: estado de ciclo O(segmentos) por consulta; ≥ 10 iterações sem alocação crescente de props/grafos; término dentro de prazo + duração da saída.

**Constraints**: sem segundo relógio de agenda; `schedule_end` continua a única fonte de término por horário; v1–v3 inalterados; no máximo 6 segmentos em v4 (3 por fase); um prop (herdado da 109).

**Scale/Scope**: uma ação por operação por NPC; janela de preview até 10 iterações.

## Constitution Check

| Princípio | Decisão e verificação |
|---|---|
| Spec verificável; GDD decide o jogo | Fases e término são autoria de ferramenta; nenhum efeito de gameplay novo. Critérios mensuráveis na spec. |
| Unity como ambiente de teste | Término, cancelamento e limpeza provados em Play Mode e Player com fixture fora da `Ilha_Principal`. |
| Autoria humana e por agente, API-first | v4 é contrato único da API; UI só consome. MCP de ações fica na 116. |
| Simplicidade e reuso | Reusa relógio da 107, eventos da 109, `ActivityExecution`; um módulo puro novo e um ramo novo no executor. |
| Evidência retomável | Cada tarefa aponta arquivo/teste; quickstart registra comandos e resultados. |

**Gate**: aprovado condicionado à 109 implementada e aceita (T001).

## Architecture Decisions

1. **Schema v4 explícito**: `segments[].phase` (`enter`|`execute`|`exit`) e objeto `repeat` (`mode`, `count`, `stop`). v1–v3 continuam com semântica `once` sem fases; não são reescritos ao ler.
2. **Fases por rótulo no segmento, não por listas paralelas**: a ordem do array continua sendo a ordem de reprodução; validação exige contiguidade enter* → execute+ → exit*. Evita dois lugares para a mesma informação.
3. **Invariante de prop por iteração**: o estado de prop no início e no fim da execução precisa coincidir; attach dentro da execução exige detach na mesma iteração. Validado na API e no importador.
4. **Módulo puro `action-lifecycle-state.js`**: `resolveLifecycle(doc, time, { stopRequestedAt, iterationWindow })` → `{ phase, iteration, segmentId, localTime, propAttached, finished, cutByDeadline }`. Usado pelo preview e pelos testes; os mesmos vetores de teste são portados para Play Mode.
5. **Regra de término**: ao receber o pedido em `t`, se `fimDaIteracao(t) - t ≤ stop.maxWaitSeconds` termina a iteração; senão corta para o início da saída imediatamente. Pedido durante a entrada: a entrada completa, executa 0 iterações completas adicionais e vai à saída. Pedido durante a saída: ignorado.
6. **Agenda → pedido de término**: novo campo `until: "schedule_end"` permitido em `play_animation` só com animação `studio:`. `ActivityExecution` passa a não cancelar esse passo ao expirar: chama `IActivityStopPorts.RequestStop(operation)` (interface opcional, implementada por `NpcUnityActivityPorts`) uma vez e continua fazendo poll até `Succeeded`. Cancelamento/falha/desativação seguem o caminho atual.
7. **Runtime**: `NpcAnimatorBindings` troca o índice linear de segmento por um cursor (fase, iteração, segmento) e entrega eventos da 109 conforme a fase; o grafo Playables continua um por execução; `RequestStop` só altera o cursor.

## Project Structure

### Documentation (this feature)

```text
specs/114-action-lifecycle/
├── spec.md
├── plan.md
├── data-model.md
├── quickstart.md        # criado na implementação, com evidências
└── tasks.md
```

### Source Code

```text
Tools/FreyjaStudioProof/
├── server.mjs / server.test.mjs            # validação e canonicalização v4
├── action-lifecycle-state.js (+ .test.mjs) # novo: estado de ciclo puro
├── preview-scene.js                        # reprodução por fases/iterações
├── app.js / index.html / styles.css        # editor de fases, repetição, término, cancelamento
└── ui-action-lifecycle.check.mjs           # novo: verificação no navegador

Freyja/Assets/_Project/
├── Studio/Actions/StudioAction.cs                          # fases e repetição serializadas
├── Editor/FreyjaStudioProof/StudioProofActionImporter.cs   # v4 + invariantes
├── Editor/FreyjaStudioProof/Tests/EditMode/StudioProofActionImporterTests.cs
├── Scripts/NpcScheduling/Execution/ActivityExecution.cs    # pedido de término no passo studio
├── Scripts/NpcScheduling/Execution/ActivityExecutionModels.cs # IActivityStopPorts
├── Scripts/NpcScheduling/Execution/ActivityRecipeLoader.cs # aceita until em play_animation studio:
├── NpcScheduling/Data/execution/recipes.schema.json
├── Scripts/NpcScheduling/Unity/NpcAnimatorBindings.cs      # cursor de fase/iteração
├── Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs    # RequestStop
└── NpcAnimation091/Tests/PlayMode/StudioActionPlaybackTests.cs (+ lifecycle)
```

**Structure Decision**: estender os mesmos arquivos da 107/109; um módulo JS puro novo; nenhuma classe por ação.

## Phase 0 — Research (registrar em quickstart.md na implementação)

- Confirmar o shape final da v3 entregue pela 109 e o cursor de eventos em `NpcAnimatorBindings`.
- Medir como `ActivityExecution` reage hoje a `schedule_end` durante `play_animation` (espera-se `Cancel("schedule_expired")`) e registrar antes de mudar.
- Escolher fixture Play Mode com três clips UAL prontos (`PickUp_Table`, `Interact`, `Punch_Jab`) e o balde.

## Phase 1 — Design

Ver [data-model.md](data-model.md) para v4, regras de validação, vetores de teste do estado de ciclo e semântica de término/cancelamento.

## Complexity Tracking

Sem violação. O único acoplamento novo entre executor genérico e ação Studio é a interface opcional `IActivityStopPorts`, necessária para não transformar término de agenda em cancelamento; alternativa (wait separado após a ação) não toca a saída no momento certo e foi descartada.
