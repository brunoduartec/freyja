# Implementation Plan: Vários props e transferência entre encaixes

**Branch**: `119-multiple-props` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

## Summary

Schema **v7** (a v6 é a do goto, 128) troca `prop` (único) por `props[]` só quando há mais de uma instância e acrescenta o evento `transfer`. As funções puras de eventos/ciclo passam a calcular estado por instância; o preview mantém um mapa instância → objeto; o runtime (`NpcUnityActivityPorts`) troca o prop único por execução por um mapa por ID lógico com limpeza total. O encaixe continua snapshot na ação e vem de templates `.tooluse` (129): `source` guarda o arquivo e a revisão e avisa quando o template mudou. A UI da aba Ação reusa "Template de ferramenta" para adicionar a segunda e a terceira instância; a regra de mão única da 129 vira "uma instância por mão".

## Technical Context

**Language/Version**: Node.js 22, JS + Three.js, C# Unity 6000.3.25f1.

**Storage**: documento v7; templates em `Studio/Templates/*.tooluse` só lidos para cópia/aviso.

**Testing**: `node --test` (estado por instância, ordem estável, transfer válido/ inválido, regressão v1–v6); Edit Mode (importador v6, prefabs/ossos); Play Mode (dois props, transfer, cancelamento em cada intervalo, dois NPCs); Player; checagem no navegador.

**Constraints**: ≤ 3 instâncias; sem eventos na janela de crossfade (118); regra de iteração da 114 por instância.

## Constitution Check

| Princípio | Decisão |
|---|---|
| Unity como autoridade | `transfer` só aceito após equivalência registrada (mesmo mecanismo de capacidades da 118, chave `transfer`). |
| API-first | v7 é contrato único; MCP (116) ganha campos novos sem ferramenta nova. |
| Simplicidade | Snapshot em vez de referência viva a encaixe compartilhado. |

**Gate**: 109 e 114 aceitas.

## Architecture Decisions

1. **Snapshot + `source` informativo**: evita que editar um encaixe compartilhado mude ações em silêncio; o editor compara `source.revision` com a revisão atual e oferece "atualizar a partir da origem".
2. **Ordem de eventos simultâneos**: por tipo (`detach` < `transfer` < `attach`) e depois por `propInstanceId`; documentado e testado igual no Node e no Play Mode.
3. **Transfer**: evento com `toAnchor` e `toFit`; o estado derivado guarda o encaixe atual por instância.
4. **Runtime**: `Dictionary<string, GameObject>` por execução em `NpcUnityActivityPorts`; o claim/reserva existente cobre o conjunto da execução; limpeza itera o mapa e é idempotente.
5. **Capacidade `transfer`** no `timing-capabilities.json` da 118 (renomear para `action-capabilities.json` se a 118 ainda não existir quando esta for implementada).

## Project Structure

```text
Tools/FreyjaStudioProof/
├── action-event-state.js (+ test)     # estado por instância, transfer
├── server.mjs / server.test.mjs       # v7 e regra de mão por instância
├── template-action.js                 # várias instâncias a partir de templates (129)
├── preview-scene.js                   # mapa de instâncias
└── app.js / index.html / styles.css   # lista de props, adicionar template como instância, aviso de origem do template

Freyja/Assets/_Project/
├── Studio/Actions/StudioAction.cs
├── Editor/FreyjaStudioProof/StudioProofActionImporter.cs (+ tests)
├── Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs / NpcAnimatorBindings.cs
└── NpcAnimation091/Tests/PlayMode/StudioActionMultiPropTests.cs   # novo
```

## Complexity Tracking

O mapa de instâncias substitui o campo único da 109; a 109 deve deixar a porta preparada para isso (sem custo extra agora).
