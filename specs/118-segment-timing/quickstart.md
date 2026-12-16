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

- 114 (ciclo de vida, v4): implementada e com relatório (`specs/arquivo/114-action-lifecycle/report.md`); a autorização de implementar a 118 foi dada pelo usuário em 01/12/2026.
- 115 (ação em rotina, relatório de equivalência): `specs/115-action-in-routine/report.md`. Pela 115, `SampleAnimation` e `AnimationMode` no Editor não movem a mão do rig; a equivalência desta entrega é medida em Play Mode.

## Ferramentas

- `cd Tools/FreyjaStudioProof && npm test`: linha de base 150/150 antes da 118.
- `docker compose --env-file .env.studio up -d --build` sobe `studio` (127.0.0.1:18009) e `mcp` (127.0.0.1:18010).
- Unity: Edit Mode 150/150 e Play Mode 36/36 de linha de base.

## Fixtures v5

Criadas por `POST /api/actions` durante os testes e apagadas ao fim. Lista de IDs preenchida durante a implementação.

## Capacidades

`Freyja/Assets/_Project/Studio/Actions/timing-capabilities.json`:

| Capacidade | Estado | Evidência |
|---|---|---|
| `speed` | habilitada (01/12/2026) | gate relativo, abaixo |
| `trim` | habilitada (01/12/2026) | gate relativo, abaixo |
| `crossfade` | desligada e recusada sempre | adiado para o backlog (`specs/backlog/action-composer/backlog-crossfade.md`) |

A API e o importador Unity recusam com `unsupported_timing_capability` quando a capacidade está desligada, ou quando a geração ou o rig não batem com o arquivo.

## Critério do gate relativo (decisão do usuário, 01/12/2026)

O erro-base de `FishingThrow01` a 0,367 s do clip (8,4 mm / 1,4°) é da prévia (rig e GLB), não da 118. Por isso cada instante com capacidade é comparado com o instante **base** (velocidade 1, sem trecho) do mesmo ponto do clip:

- acréscimo de erro (capacidade − base) ≤ 2 mm e ≤ 0,5° em todo instante;
- fronteira ≤ 1 quadro (1/30 s): tempo total da prévia contra o efetivo esperado;
- erro absoluto ≤ 5 mm e ≤ 1° apenas nos instantes em que o erro-base também está dentro da tolerância.

Medição: `Tools/FreyjaStudioProof/gate-118-equivalence.check.mjs` (preview, `?probe=118`) e `StudioActionEquivalenceSampler` (Unity, Play Mode, `include-explicit`). Resultados em `/tmp/freyja-evidence/118-gate-result.json` (fora do Git).

| Caso | Instantes | Acréscimo máximo (mm / °) | Fronteira | Resultado |
|---|---|---|---|---|
| speed (Interact a 2×) | 5 | 0,000 / 0,000 | 0,033 ms | passa |
| trim (saída com início em 0,2 s) | 5 | 0,000 / 0,001 | 0,033 ms | passa |

Limitação conhecida, registrada na evidência: o preview de `FishingThrow01` desvia 8,4 mm / 1,4° do Unity a 0,367 s do clip, independente de velocidade e trecho.

Observação de método: os instantes base são arredondados a 4 casas (ex.: 0,9667 s), por isso a fronteira fica em 0,033 ms, e não zero.
