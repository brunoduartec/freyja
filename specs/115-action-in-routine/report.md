# Relatório de implementação · 115 Ação do Studio na rotina do NPC

Data: 2026-12-01 · Branch: `115-action-in-routine` (a partir da `main` @ baf5d2e, com 109 e 114) · Implementado por subagente (Haiku), verificado pela sessão coordenadora (Sonnet).

**Estado: implementada, exceto a equivalência preview × Unity (US3, P2) e a atribuição da atividade numa agenda real de NPC (item manual).**

## Commits

| Commit | Conteúdo |
|---|---|
| 374b245 | Ajuste de planejamento: qualquer NPC humanoide; Composer em `/avancado` |
| 5fab350 | Gate T001, inventário (T002), cena de teste em código (T003 parcial) |
| 8fb7597 | `StudioActionLibrary` e asset; resolução lista local → biblioteca; Avatar humanoide; aviso de rig |
| 1da44ae | `StudioActionPublisher` com janela; `source` na receita e no schema |
| 73b34ae | Rotina pela `ActivityExecution` com biblioteca em dois NPCs; README |
| 2fdfdba | Caso real `pescar-lançar` importado e publicado como `studio_pescar_lancar` |
| 2bd944b | Rotina com a ação publicada: loop com prop, troca, desativação, destruição, legado |
| 9303516 | `.meta` do teste de rotina publicada |
| a2d816d | Biblioteca atribuída às 3 instâncias de `NpcUnityActivityPorts` da `Ilha_Principal` |
| bed9b7a | `tasks.md` com evidências |
| c1546dc | Publicador preserva o formato de `recipes.json`/`activities.json` (diff só da entrada nova) |

## Verificação (repetida pela sessão coordenadora)

| Suíte | Antes | Depois |
|---|---|---|
| `npm test` | 109/109 | **109/109** (sem mudança de servidor) |
| Unity Edit Mode | 120/120 | **144/144** (biblioteca, origem da receita, publicador, preservação de formato) |
| Unity Play Mode | 27/27 | **36/36** (`StudioActionRoutineTests` 4, `StudioActionPublishedRoutineTests` 5) |
| Build Player macOS da `Ilha_Principal` | — | Succeeded, 0 erros (subagente; fora do repositório) |
| Play Mode na ilha (relógio ×8) | — | sem erros novos; captura em `/tmp/freyja-evidence/spec115-ilha-play.png` (subagente; fora do repositório) |

Diff de dados contra a `main`: `activities.json` +5, `recipes.json` +8 (só `studio_pescar_lancar`), `recipes.schema.json` +11 (`source`), `Ilha_Principal.unity` +3 (referência da biblioteca nas três portas).

## Caso real

Ação v4 `a6d89b19-2376-4715-9bde-2bd8d20c3964` (`PescarLancar.asset`): entrada `PickUp_Table`, execução `Interact` `until_stop`, saída `FishingThrow01`, `FishingRod` na mão direita, attach/detach na execução. Publicada no modelo `in_place` como `studio_pescar_lancar` (1ª `create`, 2ª `noop`); `NpcScheduleEditorRepository.ValidateAll()` → válido.

## Decisões fora do plano (a avaliar)

1. Prop em modelo `in_place` sem reserva de objeto passa a ser permitido; pertence ao `ExecutionId` e sai no cleanup. Reserva existente e inválida continua recusada.
2. `OnDisable` das portas libera os props da ação.
3. Cena de teste montada em código (sem `.unity` de teste).
4. Testes de importação desligam o registro na biblioteca (`StudioActionLibrarySandbox`) para não sujar o asset real.
5. Validação da publicação usa `ActivityRecipeLoader` e o catálogo de atividades; o `ScheduleDataLoader` completo só roda na validação do Schedule Editor.
6. Modelos: `in_place` → `targetKind: location`; `at_slot` → `object`.

## Não concluído

- **T013 (parte)**: a atividade não está na agenda de nenhum NPC real; a agenda do Ivo cobre o dia todo e o loader recusa sobreposição. Exige escolher que bloco substituir — item manual.
- **T015–T017 (US3, P2)**: equivalência preview × Unity. `SampleAnimation`/`AnimationMode` no Editor não moveram a mão do rig; amostragem válida exigiria Play Mode e rota de amostra no servidor. Pendente.
- Captura da janela do Schedule Editor não feita.
