# Modelo de dados: goto (schema v6)

## Segmento de deslocamento

```json
{ "id": "uuid", "kind": "goto", "phase": "execute",
  "destination": { "role": "delivery_target" },
  "previewSeconds": 3 }
```

- `kind: "goto"`; segmentos de clip têm `kind` ausente ou `"clip"` (compatível com v1–v5).
- `destination`: exatamente um de `{ "role": "target" | "approach" | "pose" | "delivery_target" }` ou `{ "location": "<pointId>" }` (id de ponto do `NpcLocationRegistry`; região é recusada).
- `previewSeconds`: 0,5–30; só prévia/timeline, nunca usado no jogo. Padrão 3.
- Sem `clip`, `durationSeconds`, `speed`, `trim` nem `transition`. `phase` segue a ordem enter → execute → exit da 114.
- `schemaVersion: 6` só quando há ao menos um goto; ações v1–v5 continuam válidas e não são reescritas.

## Regras (validador único: Node e C#)

1. Dois gotos não podem ser adjacentes.
2. Goto não pode ficar na fase `execute` com `repeat.mode` `until_stop` ou `count`.
3. `pose` exige um goto/segmento `approach` antes na mesma ação.
4. Eventos de prop (attach/detach) continuam ancorados só a segmentos de clip; o prop permanece anexado ao atravessar um goto.
5. Revisão: o goto entra na revisão estável; a ordem e o destino mudam a revisão.

## Trechos (derivados, não gravados)

Trecho k = segmentos de clip contíguos entre gotos, em ordem de aparição (k começa em 0). A receita usa `studio:<actionId>#<k>`. Ação sem goto tem um trecho e continua usando `studio:<actionId>` (sem `#`).

## Compilação em receita (publicador, 115)

| Destino | Passos |
|---|---|
| `target` | `move_to point: target` |
| `approach` | `find_target` + `reserve_slot` + `move_to point: approach` |
| `pose` | `align_to point: pose` + `occupy_slot` (após `approach`) |
| `delivery_target` | `find_waypoints target: delivery_target` + `move_to point: next` |
| `location` | `move_to point: <pointId>` |

Cada trecho vira `play_animation studio:<id>#k`; o trecho final com `until_stop` recebe `until: schedule_end`. `release_slot` ao fim quando houve reserva.

## Locais nomeados (`Tools/FreyjaStudioProof/previews/locations.json`, exportado pelo Unity)

```json
{ "schemaVersion": 1, "exportedAtUtc": "...", "sceneName": "Ilha_Principal",
  "locations": [ { "id": "front_church", "regionId": "service_church", "kind": "front", "label": "Igreja · frente" } ] }
```

`kind`: `front` (frente de construção), `beach`, `well`, `home`, `square`, `pier`, `other`. Rota `GET /api/locations` no Studio serve o arquivo (ou 404 com aviso).

## Pontos criados na `Ilha_Principal` (US4)

`front_<id>` para as 17 construções (casas B1–B4, A1–A4, L1–L4; Venda, Oficina, Salão comunitário, Igreja, Armazém do cais), `beach_west`, `beach_center`, `beach_east`, `well_water`. Todos filhos da rede de waypoints, na NavMesh, registrados no `NpcLocationRegistry`. Existentes que permanecem: `square_largo`, `square_venda`, `beach_east_path`, `beach_east_access`, `world_*_home`, `pier_fishing_point`.
