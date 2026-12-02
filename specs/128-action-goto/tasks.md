# Tasks: Passo de deslocamento (goto) na ação

**Input**: `specs/128-action-goto/`. **Status**: replanejado em 01/12 (114, 115, 117, 118, 127 e 129 na `main`); não iniciar sem autorização.

**Regra de progresso**: marcar cada task `[X]` com evidência curta assim que concluída.

## Phase 1: Setup e gates

- [ ] T001 Confirmar 114, 115 e 117 na `main`; fixar o schema v6 (e mover vários props da 119 para v7) na tabela de versões de `specs/backlog/action-composer/README.md`.
- [ ] T002 Fixar as fixtures: "Ir ao cais e pescar" (ponto `pier_fishing_point`, templates Lançar a vara e Pescar com vara) e "Buscar água" (balde, entrega); registrar em `quickstart.md`.

## Phase 2: Foundational — contrato e trechos

- [ ] T003 [P] Testes Node em `action-goto.test.mjs` e `server.test.mjs`: destinos por papel e local, gotos adjacentes, goto em loop, `pose` sem `approach`, local inexistente, prop atravessando goto, trechos derivados, revisão estável, regressão v1–v4.
- [ ] T004 Implementar `Tools/FreyjaStudioProof/action-goto.js` e a validação/canonicalização no `server.mjs`.
- [ ] T005 Exportar `locations.json` pelo Unity (`StudioProofSourceCatalog.cs`) + rota de leitura no Studio; teste Edit Mode da exportação.

## Phase 2b: US4 — Pontos de frente e praia

- [ ] T005a [P] Testes Edit Mode do validador: toda construção com `front_*` na NavMesh, filho da rede e com caminho desde `square_largo`; ponto fora da NavMesh/da rede/sem caminho é diagnosticado; praia com 3 pontos e poço com `well_water`.
- [ ] T005b Implementar a ferramenta de Editor que cria/atualiza os pontos `front_<id>` das 17 construções e `beach_west/center/east` e `well_water` (ao lado do poço `StoneWell_CollectWater`), registrando-os no `NpcLocationRegistry` (filhos da rede de waypoints, idempotente, preserva ajustes manuais).
- [ ] T005c Rodar a ferramenta na `Ilha_Principal`, revisar os pontos no Editor (captura de cada frente), salvar a cena e anexar a lista de ids em `quickstart.md`; Play Mode: o Ivo anda até a frente da Igreja, da Venda, de uma casa e do poço (fixture "Buscar água": ir até `well_water`, pegar o balde, voltar).

## Phase 3: US1 — Compor (P1)

- [ ] T006 [US1] "Ir até" no Composer (`app.js`, `index.html`, `styles.css`): inserir, mover, remover, seletor de papel/local, duração estimada.
- [ ] T007 [US1] Prévia e timeline: `action-lifecycle-state.js`, `action-timeline.js`, `preview-scene.js` com bloco tracejado e prop atravessando.
- [ ] T008 [US1] MCP aceita goto em `create_action`/`update_action` (schema) e `capture_action` dentro do bloco; smoke atualizado.
- [ ] T009 [US1] `ui-action-goto.check.mjs`: compor "Buscar água", salvar, reabrir, recusas, captura.

## Phase 4: US2 — Publicar (P1)

- [ ] T010 [P] [US2] Testes Edit Mode do publicador: receita esperada para cada papel e para local; trecho `until_stop` com `schedule_end`; no-op; diff.
- [ ] T011 [US2] `StudioAction.cs` + importador: segmento goto e trechos.
- [ ] T012 [US2] `StudioActionPublisher.cs`: compilação em trechos e passos de receita; `ActivityRecipeLoader.cs` e `recipes.schema.json` aceitam `studio:<id>#k`.

## Phase 5: US3 — Executar (P1)

- [ ] T013 [P] [US3] Testes Play Mode: "buscar água" completa com prop na mão durante `move_to`; cancelamento e desativação no caminho; destino inalcançável; legados `collect_water` e `fish`.
- [ ] T014 [US3] `NpcUnityActivityPorts.cs` (`#k` no `BeginAnimation`; `BeginMove` já resolve pontos) e `NpcAnimatorBindings.cs` (tocar só o trecho, prop da execução preservado entre trechos).
- [ ] T015 [US3] Build Player com a fixture.

## Phase 5b: US5 — Moradores andando pelo mapa

- [ ] T017 Inventário dos 13 humanoides sob `Island023` (componentes, animator, diálogo, animações próprias) e do que cada um precisa para virar NPC do mundo; decidir os que ficam como exceção; registrar em `quickstart.md`.
- [ ] T018 [P] Testes: Edit Mode (cada agenda carrega, sem sobreposição, só pontos/regiões válidos, ids únicos) e Play Mode (os 13 se movem > 5 m em relógio acelerado; Ivo, Helena e Luana inalterados).
- [ ] T019 Integrar os 13 como NPCs do mundo (componentes, ids `world_<nome>`, registro nos providers de agenda da `Ilha_Principal`) e criar as 13 agendas de caminhada variadas.
- [ ] T020 Diálogo e animações próprias: rotina pausa e retoma sem prender o personagem; capturas e medição de desempenho (16 NPCs); exceções documentadas.

## Phase 6: Polish

- [ ] T016 README, `report.md` (com "Para o plano de testes manuais"), `git diff --check`, `.meta`, cena principal intacta.

## Dependências

Gate → Phase 2 → US1 e US2 (paralelas após T004) → US3 (após T012) → US5 (após T014 e T005c).
