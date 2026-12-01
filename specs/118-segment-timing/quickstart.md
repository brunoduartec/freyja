# Quickstart · 118 Velocidade, trecho e transição de segmento

## Caso real que motiva a entrega (T001)

Ação `a6d89b19-2376-4715-9bde-2bd8d20c3964` ("Pescar: lançar a vara", v4, publicada e importada). Segmentos:

| Fase | Segmento | Clip (catálogo) | Duração do clip |
|---|---|---|---|
| enter | `536e6908…` | `PickUp_Table` | 0,833 s |
| execute | `92e609ea…` | `Interact` | 2,000 s |
| exit | `55fbd9ac…` | `FishingThrow01` | 1,300 s |

Problema: `Interact` (2 s) roda no ritmo do clip, e a saída `FishingThrow01` traz trecho inicial e final que o autor não quer. A 118 permite acelerar `Interact` e recortar `FishingThrow01`.

A ação real **continua em v4** nesta entrega. Não foi republicada. Os testes usam fixtures v5 (ver abaixo).

## Gates da 114 e da 115 (T001)

- 114 (ciclo de vida, v4): implementada e com relatório (`specs/114-action-lifecycle/report.md`); a autorização de implementar a 118 foi dada pelo usuário em 01/12/2026.
- 115 (ação em rotina, relatório de equivalência): `specs/115-action-in-routine/report.md`. Pela 115, `SampleAnimation` e `AnimationMode` no Editor não movem a mão do rig; a equivalência desta entrega é medida em Play Mode.

## Ferramentas

- `cd Tools/FreyjaStudioProof && npm test`: linha de base 150/150 antes da 118.
- `docker compose --env-file .env.studio up -d --build` sobe `studio` (127.0.0.1:18009) e `mcp` (127.0.0.1:18010).
- Unity: Edit Mode 150/150 e Play Mode 36/36 de linha de base.

## Fixtures v5

Criadas por `POST /api/actions` durante os testes e apagadas ao fim. Lista de IDs preenchida durante a implementação.

## Capacidades

`Freyja/Assets/_Project/Studio/Actions/timing-capabilities.json`: começa com `speed`, `trim` e `crossfade` desabilitados. A API recusa qualquer segmento que use uma capacidade desabilitada com `unsupported_timing_capability`.
