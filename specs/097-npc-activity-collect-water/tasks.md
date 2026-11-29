# Tasks: Atividade NPC de coleta de água

**Input**: Design documents from `/specs/097-npc-activity-collect-water/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`

## Phase 1: Setup e confirmação de conteúdo

**Purpose**: Preservar o estado existente e selecionar os pontos concretos da demonstração.

- [ ] T001 [US1] Confirmar no Unity MCP a cena principal, o NPC demonstrador, o registry de destinos, o slot da fonte e o estado de Play Mode antes de alterar `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`.
- [ ] T002 [P] [US1] Inspecionar visualmente no Blender MCP o GLB original e decidir extração de balde ou modelagem simples; registrar decisão em `specs/097-npc-activity-collect-water/research.md`, sem alterar `tripoai/fonte/tripo_convert_441d3dc1-e71b-4585-96a0-45f8903d8e16.glb`.
- [ ] T003 [P] [US1] Inspecionar clips já importados e rigs/perfis utilizáveis, priorizando animações locais de alcance/abaixamento; registrar clip candidato e origem em `specs/097-npc-activity-collect-water/research.md`.

---

## Phase 2: User Story 1 — Coletar e entregar água (Priority: P1) 🎯 MVP

**Goal**: Uma ocorrência conduzida por agenda completa fonte → coleta → entrega → próxima atividade, com fonte liberada durante o transporte.

**Independent Test**: Na cena principal em Play Mode, observar a rotina real e o Debug Monitor durante aproximação, coleta, transporte e entrega.

### Implementation for User Story 1

- [ ] T004 [US1] Produzir fonte derivada e balde reutilizável em `Source/Blender/` e `Freyja/Assets/_Project/Art/`, incluindo `.meta`, escala e pivôs coerentes, mantendo o GLB Tripo original intacto.
- [ ] T005 [US1] Adicionar suporte opcional e backward-compatible ao destino de entrega na rotina/intent e ao seletor de destino da receita, com validação no core em `Freyja/Assets/_Project/Scripts/NpcScheduling/Core/ScheduleModels.cs`, `ScheduleDataLoader.cs`, `ScheduleResolver.cs`, `Execution/ActivityExecutionModels.cs`, `Execution/ActivityExecution.cs` e `Execution/ActivityRecipeLoader.cs` somente onde a inspeção comprovar necessário.
- [ ] T006 [US1] Definir `collect_water` no catálogo e receita em `Freyja/Assets/_Project/NpcScheduling/Data/activities.json`, `execution/recipes.json` e `execution/recipes.schema.json`, usando a fonte reservada, equipando o balde antes da caminhada, ação curta, saída segura antes de liberar e um único transporte com o balde.
- [ ] T007 [US1] Configurar na cena `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity` uma fonte com slot estável e pose/approach navegáveis, além de attachment do prefab de balde e binding do clip validado no NPC demonstrador.
- [ ] T008 [US1] Configurar em `Freyja/Assets/_Project/NpcScheduling/Data/npcs/world_integration/` uma agenda demonstradora com atividade conhecida antes/depois e fonte/destino simbólicos; salvar/recarregar pelo fluxo atual do Schedule Editor.
- [ ] T009 [US1] Acrescentar ou ajustar testes do fluxo de execução/destino/ocorrência nos testes existentes de `NpcScheduling` ou `Tools/NpcScheduleSimulator`, incluindo cleanup após conclusão normal e prova de não repetição na mesma ocorrência.

**Checkpoint**: Uma ocorrência completa e a fonte está disponível antes do NPC chegar ao destino.

---

## Phase 3: User Story 2 — Configurar e acompanhar (Priority: P2)

**Goal**: A atividade é selecionável e fonte, destino, etapa e reserva são inspecionáveis nas ferramentas existentes.

**Independent Test**: Configurar no Schedule Editor, salvar JSON e confirmar no Debug Monitor a etapa/destino e a reserva liberada durante transporte.

- [ ] T010 [US2] Expor o destino de entrega opcional na UI atual do Schedule Editor, com opções reais do registry e validação, em `Freyja/Assets/_Project/Editor/NpcScheduleEditor/NpcScheduleEditorWindow.cs`, `NpcScheduleEditorSession.cs`, `NpcScheduleEditorRepository.cs` e `NpcScheduleEditorDestinations.cs` conforme necessário.
- [ ] T011 [US2] Verificar os snapshots e histórico atuais do Debug Monitor durante o transporte; adicionar apenas diagnóstico mínimo em `Freyja/Assets/_Project/Editor/NpcDebug/` se destino ou reserva não estiverem visíveis.
- [ ] T012 [US2] Confirmar que Schedule Editor salva/carrega uma entrada de `collect_water` real e que o JSON canônico de `world_integration` usa os dois destinos configurados.

**Checkpoint**: A autoria por configuração e os estados essenciais da execução podem ser verificados sem outro sistema.

---

## Phase 4: User Story 3 — Interrupção e fallback (Priority: P3)

**Goal**: Cancelamentos e falhas limpam o balde e a reserva pertencentes à execução.

**Independent Test**: Interromper execuções distintas na fonte e durante transporte; validar cancelamento de movimento/animação, ausência de prop e ownership correto.

- [ ] T013 [US3] Adicionar testes relevantes para interrupção durante coleta, interrupção durante transporte, destino inalcançável e cleanup de disable/destroy nos testes existentes de `NpcScheduling`/Unity PlayMode.
- [ ] T014 [US3] Executar os cenários de disputa e reuso em segundo NPC com a mesma configuração, registrando resultados reais nos snapshots do Debug Monitor.

---

## Phase 5: Polish, verificação e documentação

**Purpose**: Confirmar regressões e registrar evidências sem sobredeclarar validação.

- [ ] T015 [P] Atualizar `specs/097-npc-activity-collect-water/research.md`, `data-model.md`, `contracts/activity-content-contract.md` e `quickstart.md` com paths/IDs/clip/decisões realmente adotados.
- [ ] T016 Capturar evidências Game View e Debug Monitor de aproximação/coleta, transporte com a fonte disponível e entrega/atividade seguinte em `specs/097-npc-activity-collect-water/evidence/`.
- [ ] T017 Executar compilação/Console, testes Unity pertinentes e `dotnet run --project Tools/NpcScheduleSimulator -- --test`; registrar resultados e limitações em `specs/097-npc-activity-collect-water/report.md` para cada caso CW01–CW12.
- [ ] T018 Atualizar instruções para atribuir `collect_water` a outro NPC em `specs/097-npc-activity-collect-water/report.md`, fazer revisão independente pelo Validador e corrigir os achados antes de concluir.

---

## Dependencies & Execution Order

### Phase Dependencies

- Setup e confirmação de conteúdo bloqueiam a edição da cena e os assets.
- US1 é o MVP e precede a validação de autoria da US2.
- US3 reutiliza a atividade completa e só então exercita interrupções/falhas.
- Polish depende dos três fluxos anteriores.

### Parallel Opportunities

- T002 (Blender/source) e T003 (inspeção de clips) são independentes.
- T015 documentação pode ser atualizada em paralelo à revisão independente após os resultados de implementação estarem disponíveis.
- Não paralelizar edições de cena, JSONs canônicos ou arquivos C# compartilhados.

## Implementation Strategy

1. Confirmar ambiente e identificar o clip candidato e o asset source/balde.
2. Entregar a ocorrência P1 como MVP, incluindo o mínimo de destino secundário necessário.
3. Validar autoria/observabilidade P2 no Editor e em Play Mode.
4. Cobrir interrupções, disputa, reutilização e regressões P3 com status real por cenário.
5. Consolidar evidências, report e revisão independente.
