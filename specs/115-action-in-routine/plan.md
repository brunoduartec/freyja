# Implementation Plan: Ação do Studio na rotina do NPC

**Branch**: `115-action-in-routine` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

## Summary

Fechar Studio → Unity → NPC sem nova classe por ação: (1) um comando de Editor **publica** uma `StudioAction` importada como atividade (`activities.json`) e receita (`recipes.json`) a partir de dois modelos; (2) uma **biblioteca** única `StudioActionLibrary` substitui a lista manual por NPC; (3) a execução reaproveita o caminho `studio:<id>` já existente em `NpcUnityActivityPorts.BeginAnimation` e o término pela agenda da 114; (4) um relatório de equivalência reaproveita a comparação navegador × Unity da R1 (`/api/browser-comparison`, `ShowVisualPreview.cs`).

## Technical Context

**Language/Version**: C# Unity 6000.3.25f1; Node.js 22 (relatório no Studio).

**Primary Dependencies**: Newtonsoft.Json, `ScheduleDataLoader`, `ActivityRecipeLoader`, Schedule Editor existente; nenhuma dependência nova.

**Storage**: `NpcScheduling/Data/activities.json` e `execution/recipes.json` (textos versionados); `StudioActionLibrary.asset` em `Studio/Actions/`; metadados de publicação (ação, revisão, modelo, hash da receita) dentro da própria entrada de receita em campo `source` ignorado pelo runtime.

**Testing**: Edit Mode (publicação, idempotência, rollback, detecção de edição manual, loader); Play Mode em cena de teste com dois NPCs; Player; relatório numérico.

**Target Platform**: Unity Editor/Player; Studio Docker para o lado preview do relatório.

**Constraints**: sem migrar o Schedule Editor; sem nova navegação/reserva; legado `collect_water`/`fish` intocado; `Ilha_Principal` só recebe a referência à biblioteca (mudança única, revisada).

## Constitution Check

| Princípio | Decisão |
|---|---|
| Spec verificável | Critérios com dois NPCs, idempotência e relatório numérico. |
| Unity como ambiente | Play Mode e Player obrigatórios; cena de teste dedicada. |
| API-first | Publicação é comando de Editor sobre o asset importado; a definição continua vindo da API. Exposição por MCP fica na 116. |
| Simplicidade | Dois modelos de receita fixos, uma biblioteca, nenhum executor novo. |
| Evidência | Relatório e quickstart com comandos e resultados. |

**Gate**: 114 implementada e aceita.

## Architecture Decisions

1. **Publicação gera dados, não código**: `StudioActionPublisher` (Editor) monta a receita a partir do modelo, valida com `ActivityRecipeLoader`/`ScheduleDataLoader` em memória, mostra diff e grava os dois JSON por escrita atômica com Undo/rollback de arquivo.
2. **Modelos de receita**:
   - `in_place`: `move_to target` → `play_animation studio:<id>` (`until: schedule_end` se `until_stop`).
   - `at_slot`: `find_target capability` → `reserve_slot` → `move_to approach` → `align_to pose` → `occupy_slot` → `play_animation studio:<id>` → `release_slot`.
   Prop vem dos eventos da ação (109), não de `equip_prop`.
3. **Origem rastreável**: receita gerada guarda `source: { actionId, revision, template, hash }`; o loader ignora `source`; o publicador recalcula o hash para detectar edição manual.
4. **Biblioteca única**: `StudioActionLibrary` (ScriptableObject) com as ações importadas; `NpcUnityActivityPorts` consulta primeiro sua lista local (compatibilidade) e depois a biblioteca. Importar uma ação a registra na biblioteca.
5. **Compatibilidade de NPC**: antes de `TryBeginAction`, exigir `Animator.isHuman` com Avatar válido (`studio_action_not_humanoid` caso contrário). `RigSignature` diferente do de autoria só registra aviso, porque os clips são Humanoid e retargetam (mesma premissa dos templates da 120). Âncora do prop resolvida por `HumanBodyBones`.
6. **Equivalência**: amostrador Editor reaproveita `ShowVisualPreview.cs`/`StudioProofAttachmentApplier` para gravar transformações da mão e do prop por instante; o lado navegador usa a rota de comparação existente estendida para ações; script Node compara e gera `report.md` com capturas.

## Project Structure

```text
specs/115-action-in-routine/{spec,plan,data-model,tasks}.md (+ quickstart.md, report.md na implementação)

Freyja/Assets/_Project/
├── Studio/Actions/StudioActionLibrary.cs (+ .asset)          # novo
├── Editor/FreyjaStudioProof/StudioActionPublisher.cs         # novo: publicar/diff/rollback
├── Editor/FreyjaStudioProof/StudioProofActionImporter.cs     # registrar na biblioteca
├── Editor/FreyjaStudioProof/Tests/EditMode/StudioActionPublisherTests.cs # novo
├── Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs      # biblioteca + rig check
├── Scripts/NpcScheduling/Execution/ActivityRecipeLoader.cs   # ignorar `source`
├── NpcScheduling/Data/{activities.json, execution/recipes.json, execution/recipes.schema.json}
├── NpcAnimation091/Tests/PlayMode/StudioActionRoutineTests.cs # novo: dois NPCs, rotina
└── Scenes/Tests/StudioActionRoutine.unity                    # cena de teste (se necessária)

Tools/FreyjaStudioProof/
├── server.mjs                       # comparação estendida a ações
└── action-equivalence.check.mjs     # novo: compara amostras e gera relatório
```

## Phase 0 — Research

- Ler o caminho `studio:` em `NpcUnityActivityPorts.cs:319-336` e como `studioActions` é preenchido hoje (vazio nas três instâncias da cena).
- Confirmar como o Schedule Editor valida atividades (`NpcScheduleEditorRepository.cs:170-190`) e se aceita atividade nova sem mudança de código.
- Inventariar assets para os casos reais (vassoura, clip de varrer, balde) e NPCs humanoides com Animator e ports na cena.
- Revisar R1 (`specs/098`) e `/api/browser-comparison` para reaproveitar amostragem.

## Phase 1 — Design

Ver [data-model.md](data-model.md).

## Complexity Tracking

A biblioteca única é uma indireção a mais, justificada para não editar cada NPC a cada ação. O campo `source` na receita evita arquivo paralelo de metadados.
