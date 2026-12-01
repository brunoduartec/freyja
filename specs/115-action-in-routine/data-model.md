# Modelo de dados: Ação na rotina

## Atividade publicada (`activities.json`)

```json
{ "id": "studio_varrer_patio", "targetKind": "location", "label": "Varrer (Studio)" }
```

- `id`: `^studio_[a-z0-9_]{3,40}$`, único no catálogo.
- `targetKind`: `location` (in_place) ou o mesmo tipo das atividades com slot (at_slot).

## Receita gerada (`recipes.json`)

```json
{
  "activityId": "studio_varrer_patio",
  "source": { "actionId": "UUID", "revision": "sha256", "template": "in_place", "hash": "sha256 da receita sem source" },
  "steps": [
    { "action": "move_to", "point": "target" },
    { "action": "play_animation", "animation": "studio:UUID", "until": "schedule_end" }
  ]
}
```

- `until` só aparece para ação `until_stop`.
- `at_slot` acrescenta `capability` (obrigatória na publicação) e os passos de slot.
- `source` é ignorado pela execução e pelo Schedule Editor; serve para idempotência e detecção de edição manual.

## Regras de publicação

| Situação | Resultado |
|---|---|
| mesma ação, mesma revisão, hash igual | no-op |
| revisão nova, hash igual ao gravado | diff + confirmação → atualiza |
| hash diferente do gravado (edição manual) | bloqueia; opções: manter manual ou sobrescrever |
| `id` usado por atividade sem `source` igual | rejeita |
| loader/Schedule loader recusa | rejeita, nada gravado |

## StudioActionLibrary

- Lista de `StudioAction` sem duplicar `ActionId`; importar registra/atualiza; remover ação exige que nenhuma receita publicada a use.
- Resolução no runtime: lista local do NPC → biblioteca; duplicata → `studio_action_duplicate` (já existente).

## Amostra de equivalência

`{ actionId, revision, npc, time, phase, iteration, handPosition, handRotation, propPosition, propRotation, propScale }` em espaço do personagem; tolerâncias registradas antes da execução.
