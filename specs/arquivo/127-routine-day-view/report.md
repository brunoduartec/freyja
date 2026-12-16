# Relatório: Rotina do dia no Studio (spec 127)

**Branch**: `127-routine-day-view` · **Data**: 2026-12-01 · **Estado**: implementada e verificada; aguarda avaliação e aprovação do merge.

## O que foi entregue

- **Unity**: `StudioScheduleDayExporter` (retrato do dia com `ScheduleDataLoader` + `ScheduleResolver` + receitas, diagnósticos e forma das ações `studio_*`), atendimento de `schedule-day-request.json` em `StudioProofApplicationMonitor`, e `schedule-live.json` escrito a cada 1 s em Play Mode pelo `NpcWorldRuntimeDriver` (só no Editor).
- **Studio**: `routine-day-service.mjs` (pedido pela ponte, cache, estado ao vivo), rotas `/api/routine/day` e `/api/routine/live`, página `/rotina` (`routine.html/js/css`), layout puro `routine-day-state.js`, link "Rotina" no `studio-shell.js`, leitura de `?action=` no Composer, volume `previews/schedule` no `compose.yaml`.
- **Testes**: Node 224/224 (20 novos); Edit Mode 170/170 (9 novos do exportador); Play Mode 42/42 (1 novo do estado ao vivo); `ui-routine-day.check.mjs` 35/35 contra o Docker (30 NPCs renderizam em ~25 ms; 4 problemas de teste marcados com motivo).

## Evidência visual

`Artifacts/validacao-manual/127-rotina/`: `01-dados-reais.png`, `02-problemas-de-teste.png`, `03-play-mode-ao-vivo.png`.

## Decisões fora do plano (para avaliação)

1. **SC-002 reinterpretado**: "dados reais sem problemas" vale para os NPCs do mundo (`world_ivo`, `world_helena`, `world_luana`: 0 problemas). Os 5 NPCs `demo_*` usam atividades sem receita e aparecem com 54 `recipe_missing`; o teste Edit Mode e o check refletem isso.
2. **Contrato da ponte**: pedido achatado (`dayOfWeek`, `weather`, `flags`) e resposta com `status` e `day`; `data-model.md` foi alinhado ao que o Unity implementa.
3. **Retrato sem nome/rótulo**: os dados de agenda não têm nome de NPC nem rótulo de atividade; a tela usa o `npcId` e o `activityId`.
4. **Seletor de clima** só com `clear` e `rain` (o resolvedor não devolve a lista aceita).
5. **`not_humanoid` não é verificado** (exige cena e Avatar); `dayOfWeek` absoluto só cobre a primeira semana.
6. **Ação real apagada e recriada** (pedido do usuário, 01/12): "Pescar: lançar a vara e pescar" (`00d01a44…`, v5, `until_stop`), publicada como `studio_pescar_lancar`; os testes que usavam a ação antiga foram migrados para o novo id.
7. **`pier_fishing_point`** criado na `Ilha_Principal` (filho da rede de waypoints, região `pier`) para o Ivo pescar no cais; a agenda do Ivo não foi alterada.

## Achados durante a validação (já resolvidos ou registrados)

- `studio_*` não executava no jogo por dois erros de uso, não do runtime: destino de `move_to` deve ser id de ponto do `NpcLocationRegistry` (não região) e o JSON da agenda precisa ser reimportado antes do Play Mode. Documentado no `quickstart.md`.
- A vara não aparecia na ação antiga por encaixe neutro (escala 1 em vez de ≈0,0108); ações criadas a partir de template mostram a vara.

## Limitações conhecidas

- Edição da agenda fica para a entrega seguinte (backlog: "Edição da agenda na Rotina").
- Diagnóstico `gap` não traz início/fim; a lacuna é desenhada pelo bloco `fallback`.

## Para o plano de testes manuais

Ver a seção "127 · Rotina do dia" em `specs/backlog/action-composer/plano-de-testes-manuais.md`.
