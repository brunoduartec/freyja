# Implementation Plan: Velocidade, trecho e transição de segmento

**Branch**: `118-segment-timing` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

## Summary

**Nota (01/12/2026):** crossfade (decisões 2 e 5 de Architecture, runtime de mistura e pesos na prévia) fica fora desta entrega e vai para o backlog `specs/backlog/action-composer/backlog-crossfade.md`. A capacidade `crossfade` segue desligada e recusada.


Schema **v5** acrescenta `speed`, `clipIn`, `clipOut` e `transitionIn` ao segmento. A função pura de tempo (107) e o estado de ciclo (114) passam a converter tempo efetivo ↔ tempo de clip; eventos (109) passam a ser armazenados em tempo de clip a partir da v5. No Unity, `NpcAnimatorBindings` aplica `SetSpeed`, `SetTime(clipIn)` e, para crossfade, um `AnimationMixerPlayable` de dois inputs. Um arquivo de capacidades por geração/rig controla o que a API aceita, e cada capacidade só é habilitada após um teste de equivalência registrado.

## Technical Context

**Language/Version**: Node.js 22, JS + Three.js 0.181.2, C# Unity 6000.3.25f1 (Playables).

**Storage**: documento v5; `Freyja/Assets/_Project/Studio/Actions/timing-capabilities.json` (versionado) com `{ generationId, rigSignature, speed, trim, crossfade, evidence }`.

**Testing**: `node --test` (conversões, invariantes, capacidades); Edit Mode (importador v5); Play Mode (fronteiras ≤ 1 quadro, eventos em tempo de clip, crossfade, root motion); comparação preview × Unity reutilizando o relatório da 115.

**Constraints**: ordem de entrega velocidade → trecho → crossfade; cada uma pode parar no gate sem bloquear as anteriores.

## Constitution Check

| Princípio | Decisão |
|---|---|
| Unity como autoridade | Nenhuma capacidade é aceita pela API sem gate Unity registrado. |
| API-first | Capacidades lidas pelo servidor; UI só mostra o que é permitido. |
| Simplicidade | Três campos por segmento; sem curvas. |

**Gate**: 114 aceita (e 115 para reusar o relatório de equivalência).

## Architecture Decisions

1. **Tempo de evento em tempo de clip (v5)**: `clipTimeSeconds` substitui `localTimeSeconds`; conversão v3/v4→v5 só quando o autor salvar como v5 (explícita no editor, com prévia).
2. **Duração efetiva** = `(clipOut − clipIn) / speed`; com crossfade de `d` na entrada do segmento, os dois segmentos se sobrepõem `d` segundos; a duração total desconta as sobreposições. A fronteira lógica (troca de segmento ativo para eventos/indicador) é o meio da janela.
3. **Eventos na janela de crossfade**: proibidos nesta versão (validação), evitando ambiguidade de dono.
4. **Capacidades**: servidor carrega `timing-capabilities.json`; recusa com `unsupported_timing_capability` e mensagem com a evidência pendente.
5. **Runtime**: por execução, `ClipPlayable.SetSpeed`, tempo inicial `clipIn`, fim em `clipOut`; crossfade com mixer de 2 entradas e pesos lineares; root motion escalado pela velocidade (validar).

## Project Structure

```text
Tools/FreyjaStudioProof/
├── action-sequence-state.js / action-lifecycle-state.js / action-event-state.js (+ testes)  # tempo efetivo
├── server.mjs / server.test.mjs      # v5 + capacidades
├── preview-scene.js                  # velocidade, trecho, crossfade (AnimationAction weights)
└── app.js / index.html / styles.css  # controles por segmento

Freyja/Assets/_Project/
├── Studio/Actions/StudioAction.cs, timing-capabilities.json
├── Editor/FreyjaStudioProof/StudioProofActionImporter.cs (+ tests)
├── Scripts/NpcScheduling/Unity/NpcAnimatorBindings.cs
└── NpcAnimation091/Tests/PlayMode/StudioActionTimingTests.cs   # novo
```

## Complexity Tracking

O mixer de crossfade adiciona um nó Playables por execução, apenas quando a capacidade está aprovada.
