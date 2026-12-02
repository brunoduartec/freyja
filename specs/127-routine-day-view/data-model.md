# Modelo de dados: Rotina do dia

## Contexto do dia

```json
{ "dayOfWeek": "monday", "weather": "clear", "flags": [] }
```

Valores válidos vêm do próprio resolvedor (dias, climas e flags que templates/overrides referenciam). Contexto inválido → recusa com a lista aceita.

## Ponte (contrato real)

Pedido `schedule-day-request.json` (achatado): `{ "requestId", "createdAtUtc", "dayOfWeek", "weather", "flags": [] }`.
Resposta `schedule-day-response.json`: `{ "requestId", "status": "ok|refused|expired|failed", "diagnostic", "observedAtUtc", "day": { ...retrato... } }`.
O retrato real não traz `name` do NPC nem rótulo da atividade (os dados não têm); `origin` pode ser `fallback` (lacuna, com diagnóstico `gap`).

## Retrato do dia (`schedule-day.json`, v1)

```json
{
  "schemaVersion": 1,
  "context": { "dayOfWeek": "monday", "weather": "clear", "flags": [] },
  "generatedAtUtc": "2026-12-01T12:00:00Z",
  "dataHash": "sha256 de activities/recipes/templates/npcs/overrides",
  "npcs": [
    {
      "npcId": "world_ivo",
      "name": "Ivo Batista",
      "blocks": [
        { "entryId": "fish_morning", "start": 450, "end": 660, "activityId": "studio_pescar_lancar",
          "targetId": "pier", "origin": "npc",
          "studioAction": { "actionId": "a6d89b19-…", "revision": "d48c…", "enterSeconds": 0.833,
            "iterationSeconds": 2.0, "exitSeconds": 0.867, "repeat": "until_stop", "status": "ok" } }
      ],
      "diagnostics": [ { "entryId": "fish_morning", "code": "target_unresolved", "message": "…" } ]
    }
  ],
  "diagnostics": [ { "code": "loader", "message": "…" } ]
}
```

- `start`/`end` em minutos do dia (0–1440).
- `origin`: `template`, `npc` ou `override:<id>`.
- `studioAction.status`: `ok`, `missing_action`, `revision_mismatch`.
- Códigos de diagnóstico mínimos: `overlap`, `gap`, `recipe_missing`, `target_unresolved`, `studio_action_missing`, `studio_action_revision_mismatch`, `not_humanoid`, `loader`.

## Estado ao vivo (`schedule-live.json`)

```json
{ "gameMinute": 562, "dayOfWeek": "monday", "updatedAtUtc": "…",
  "npcs": [ { "npcId": "world_ivo", "entryId": "fish_morning", "activityId": "studio_pescar_lancar", "state": "running" } ] }
```

`state`: `preparing`, `running`, `exiting`, `completed`, `failed`, `cancelled`, `idle`. Arquivo ausente ou `updatedAtUtc` com mais de 5 s → "jogo parado".

## Layout (função pura)

Entrada: retrato + largura; saída por NPC: blocos com `x`, `width`, `kind` (`legacy` | `studio` | `problem`), segmentos da miniatura (`enter`, `iterations[]`, `exit`) proporcionais à forma da ação dentro do bloco, e lista de problemas agregados.
