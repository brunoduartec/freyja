# Implementation Plan: Passo de deslocamento (goto) na ação

**Branch**: `128-action-goto` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

## Summary

Novo tipo de segmento `goto` no documento de ação (**schema v6**). No Studio, ele é editado e visto como bloco "Ir até" na timeline em faixas (117), com duração estimada só para prévia. Ao publicar (115), a ação é **compilada em receita**: cada goto vira `move_to` (com `find_target`/`reserve_slot`/`align_to` quando o destino é de slot, `find_waypoints` + `move_to next` quando é entrega, e `move_to` com `point: <id do ponto>` quando é local nomeado (sem campo novo na receita)), e cada trecho de animação vira `play_animation studio:<id>#<k>`. O runtime toca só o trecho pedido e mantém prop/reserva por execução da atividade (já é assim desde a 115).

## Technical Context

**Language/Version**: Node.js 22 / JS + Three.js (Studio); C# Unity 6000.3.25f1.

**Storage**: documento de ação (nova versão); `recipes.json` gerado pelo publicador; `previews/locations.json` exportado pelo Unity (lista de locais).

**Testing**: `node --test` (contrato, compilação em trechos, estado de tempo com goto); Edit Mode (publicador gera receita esperada; loader aceita `location` e `studio:<id>#k`; importador); Play Mode (fixture "buscar água": prop na mão durante `move_to`, cancelamento no caminho, falha de caminho, legado); navegador (`ui-action-goto.check.mjs`).

**Constraints**: sem navegação nova; legados intactos; regras da 114 preservadas.

## Constitution Check

| Princípio | Decisão |
|---|---|
| Unity como autoridade | Navegação, reserva e waypoints continuam no jogo; o Studio só descreve a intenção. |
| API-first | Mesmo documento para UI e MCP; a compilação em receita é do publicador. |
| Simplicidade | Reusa `move_to` e a receita; o único acréscimo de runtime é tocar um trecho (`#k`). |

**Gate**: 114, 115 e 117 integradas.

## Architecture Decisions

1. **Segmento `goto`**: `{ id, kind: "goto", phase, destination: { role } | { location }, previewSeconds }`; segmentos de animação ganham `kind: "clip"` implícito (ausente = clip, compatível).
2. **Trechos**: trecho k = segmentos de clip contíguos entre gotos; IDs dos trechos derivados do índice e incluídos na revisão. Eventos continuam ancorados a segmentos de clip; prop pode atravessar goto.
3. **Restrições** (validador único em Node e C#): sem gotos adjacentes; nenhum goto dentro de `execute` com `until_stop`/`count`; `pose` exige `approach` anterior; `location` deve ser um ponto de `locations.json` (região é recusada; aviso se a lista estiver indisponível; recusa definitiva no Schedule Editor).
4. **Compilação no publicador**: papel → passos (`target` → `move_to target`; `approach` → `find_target`+`reserve_slot`+`move_to approach`; `pose` → `align_to pose`+`occupy_slot`; `delivery_target` → `find_waypoints delivery_target`+`move_to next`; `location` → `move_to point:<id>`). Libera slot (`release_slot`) no fim quando reservou. O trecho com `until_stop` recebe `until: schedule_end`.
5. **Loader/runtime**: `ActivityRecipeLoader` já aceita qualquer `point` em `move_to` (nada a mudar) e passa a aceitar `studio:<id>#<k>`; `NpcUnityActivityPorts.BeginMove` já resolve ponto pelo `NpcLocationRegistry` (`TryResolvePoint`); `BeginAnimation` com `#k` toca apenas o trecho, sem limpar o prop da execução entre trechos.
6. **Prévia**: `action-lifecycle-state.js` trata goto como intervalo de `previewSeconds`; `preview-scene.js` mantém o último quadro do trecho anterior (ou toca clip de caminhada se existir no catálogo) e o prop continua anexado; timeline desenha bloco tracejado "Ir até · destino".
7. **Locais**: exportador do catálogo do Studio grava `locations.json` com ids e regiões do `NpcLocationRegistry` da `Ilha_Principal`.

8. **Pontos de frente**: ferramenta `Freyja/NPC/Criar pontos de frente das construções` (Editor) lê as 17 construções (`Construções — 12 casas e 5 serviços`), procura a porta (filho "Porta"/"Door" ou frente do prefab), amostra a NavMesh, cria `Ponto - frente <id>` sob a rede de waypoints e registra `front_<id>` no `NpcLocationRegistry`; pontos de praia `beach_west/center/east` por amostragem na linha da costa e `well_water` junto ao poço `StoneWell_CollectWater`. Cena salva uma vez; ajustes manuais preservados (idempotente por id). Validador reaproveitado pelo Schedule Editor.

9. **Moradores andando (US5)**: os 13 humanoides sob `Island023` ganham o mesmo conjunto de componentes usado por `Ivo Batista`/`Helena Batista`/`Luana Batista` (verificar o prefab/objeto de cada um para copiar a configuração: controlador, portas, animator de locomoção, `NavMeshAgent`), id `world_<nome>` e um JSON de agenda por personagem. A rotina de caminhar usa `wander` (região) ou uma ação Studio com goto entre pontos; esperas e pontos variam por personagem. A integração com diálogo e animações próprias é verificada personagem a personagem; os que não puderem ser integrados ficam como exceção documentada. Execução por último, depois do publicador e do runtime.

## Project Structure

```text
Tools/FreyjaStudioProof/
├── server.mjs / server.test.mjs              # contrato goto, validação, locations
├── action-goto.js (+ .test.mjs)              # novo: trechos e regras
├── action-lifecycle-state.js / action-timeline.js / preview-scene.js
├── app.js / index.html / styles.css          # "Ir até", seletor de destino
├── mcp-server.mjs                            # schema aceita goto (sem ferramenta nova)
└── ui-action-goto.check.mjs                  # novo

Freyja/Assets/_Project/
├── Studio/Actions/StudioAction.cs            # segmento goto, trechos
├── Editor/FreyjaStudioProof/StudioProofActionImporter.cs, StudioActionPublisher.cs, StudioProofSourceCatalog.cs (locations)
├── Scripts/NpcScheduling/Execution/ActivityRecipeLoader.cs, ActivityExecution.cs (location)
├── Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs, NpcAnimatorBindings.cs (#k)
├── NpcScheduling/Data/execution/recipes.schema.json
└── testes Edit Mode e Play Mode correspondentes
```

## Complexity Tracking

Compilar a ação em vários passos de receita adiciona um mapeamento (ação → trechos). Alternativa recusada pelo usuário: navegação dentro da ação.
