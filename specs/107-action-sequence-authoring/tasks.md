# Tasks: Sequência simples de ações

**Input**: Design documents from `/specs/107-action-sequence-authoring/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/action-api.md`, `quickstart.md`.

**Tests**: Incluídos porque a spec define critérios verificáveis para API, preview, compatibilidade da importação e execução Unity. Esta lista planeja as verificações; elas serão executadas na implementação.

**Organization**: As tarefas acompanham as três histórias P1. Os gates de dados e compatibilidade precedem implementação. Preview e execução dependem da definição/API compartilhada.

## Phase 1: Gates e preparação

**Purpose**: Confirmar fontes de teste e preservar compatibilidade antes de alterar contratos ou runtime.

- [X] T001 Registrar o estado inicial das rotas, schema v1, ETag e geração de catálogo em `specs/107-action-sequence-authoring/research.md`; manter fixtures de v1 existentes sem alteração semântica. Evidência de 2026-11-30: geração `51111dab716e456bab6729c6d3d6035e`, pasta de animações indisponível e zero clips no catálogo ativo.
- [X] T002 [P] Encontrar três clips prontos, não-loop e compatíveis com o mesmo rig; registrar geração, GUID, local file ID, duração e licença em `specs/107-action-sequence-authoring/research.md`. Evidência: geração `940f2594c01d4e5984a5ea4070ad6a1d`, três itens `ready`, `loop=false`, rig signature comum e licença CC0 1.0.
- [X] T003 Confirmar que os três clips podem ser referenciados pela prévia sem duplicar personagem nem alterar o pipeline de exportação; registrar a decisão e evidência em `specs/107-action-sequence-authoring/research.md`. Evidência: três validações Studio `200/valid=true`; `PreviewScene.loadAssets` descarta a fonte anterior e mantém um personagem/mixer ativo.

**Gate**: T002 e T003 precisam passar antes de implementar histórias ou reduzir os critérios de aceite.

---

## Phase 2: Fundacional

**Purpose**: Definir e validar o modelo v2 compartilhado, mantendo v1 intacta. Bloqueia as histórias de autoria, preview e runtime.

- [X] T004 [P] Adicionar fixtures v2 ao `Tools/FreyjaStudioProof/server.test.mjs` e manter os casos v1 existentes como regressão de compatibilidade.
- [X] T005 Implementar validação de schema v2, de um a três segmentos, IDs únicos, rig, geração, referências e duração em `Tools/FreyjaStudioProof/server.mjs`.
- [X] T006 Atualizar canonicalização, revisão SHA-256 e leitura/gravação atômica para a ordem de segmentos v2 em `Tools/FreyjaStudioProof/server.mjs`, sem alterar a semântica v1.
- [X] T007 Estender criação, validação, leitura, atualização com `If-Match` e exportação existentes para v2 em `Tools/FreyjaStudioProof/server.mjs`; manter as rotas e respostas v1 compatíveis.
- [X] T008 Cobrir aceitação/rejeição v1/v2, limite, IDs duplicados, rig/referência inválidos, ordem na revisão, ETag e conflito concorrente em `Tools/FreyjaStudioProof/server.test.mjs`.
- [X] T009 Executar a suíte Node do serviço e confirmar que v1 continua válida e que os casos v2 passam; registrar comando e resultado em `specs/107-action-sequence-authoring/quickstart.md`.

**Checkpoint**: API v2 validada e compatível com v1 antes da interface ou da importação Unity.

---

## Phase 3: User Story 1 — Compor e ordenar clips (Priority: P1)

**Goal**: Criar, editar, ordenar e salvar uma lista de até três segmentos na página atual, preservando IDs e rascunhos em conflitos.

**Independent Test**: Adicionar três clips do mesmo rig, reordenar, remover e adicionar um segmento, salvar, reiniciar serviço e reabrir; comparar ordem, IDs, revisão e referências. Simular conflito e confirmar preservação do rascunho.

### Tests for User Story 1

- [X] T010 [P] [US1] Cobrir criação, reordenação, remoção, limite de três e estabilidade de IDs da lista em `Tools/FreyjaStudioProof/action-sequence-state.test.mjs`.
- [X] T011 [P] [US1] Cobrir carregamento, persistência após reinício, conflito `If-Match` e preservação do rascunho em `Tools/FreyjaStudioProof/server.test.mjs`.

### Implementation for User Story 1

- [X] T012 [US1] Implementar modelo local de lista, operações adicionar/remover/mover e identidade estável em `Tools/FreyjaStudioProof/action-sequence-state.js`.
- [X] T013 [US1] Adicionar à página existente a lista de segmentos e controles de adicionar, remover e mover para cima/baixo em `Tools/FreyjaStudioProof/index.html`.
- [X] T014 [US1] Estilizar controles, seleção e estados de limite sem introduzir dependência de frontend em `Tools/FreyjaStudioProof/styles.css`.
- [X] T015 [US1] Integrar lista com catálogo, API v2, validação, salvamento otimista com revisão e recuperação de conflito em `Tools/FreyjaStudioProof/app.js`.
- [X] T016 [US1] Verificar uso por teclado, rótulos acessíveis, feedback de erro e preservação do rascunho na página existente; registrar passos em `specs/107-action-sequence-authoring/quickstart.md`.

**Checkpoint**: Uma sequência deve poder ser editada e reaberta pela página e pelo cliente API usando o mesmo documento.

---

## Phase 4: User Story 2 — Reproduzir e buscar na sequência (Priority: P1)

**Goal**: Tocar, pausar e buscar por tempo absoluto em clips ordenados, mostrando segmento e tempo local determinísticos nos cortes.

**Independent Test**: Usar três clips para comparar início, meio, cada fronteira exata, instantes adjacentes e fim; buscar repetidamente em ambas as direções e comparar segmento/pose.

### Tests for User Story 2

- [X] T017 [P] [US2] Testar mapeamento absoluto/local, fronteiras exatas, fim, duração acumulada e seeks reversos em `Tools/FreyjaStudioProof/action-sequence-state.test.mjs`.

### Implementation for User Story 2

- [X] T019 [US2] Implementar função pura para mapear tempo absoluto a segmento e tempo local, incluindo regra de fronteira/fim, em `Tools/FreyjaStudioProof/action-sequence-state.js`.
- [X] T020 [US2] Estender a cena de prévia para carregar os clips compatíveis e selecionar deterministicamente segmento/tempo em `Tools/FreyjaStudioProof/preview-scene.js`.
- [X] T021 [US2] Ligar relógio acumulado, slider de busca, pausa e indicador de segmento atual à sequência em `Tools/FreyjaStudioProof/app.js`.
- [X] T022 [US2] Revisar limites, playback e busca com a página no navegador e registrar evidência/limitações em `specs/107-action-sequence-authoring/quickstart.md`. — 01/12: `ui-sequence-playback.check.mjs` 39/39 (ver quickstart).

**Checkpoint**: Playback e seek da sequência devem usar o mesmo mapeamento e respeitar cortes secos reproduzíveis.

---

## Phase 5: User Story 3 — Executar a ação importada no NPC (Priority: P1)

**Goal**: Importar referências diretas dos clips e executar a sequência numa única operação por NPC, limpando corretamente conclusão, cancelamento e falha.

**Independent Test**: Importar uma sequência e uma ação v1, executar no NPC de teste, observar os três segmentos, cancelar em cada posição e executar uma atividade legada; verificar referências e limpeza.

### Tests for User Story 3

- [X] T023 [P] [US3] Testar importação v1/v2, ordem, referências diretas e rollback de documento inválido em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofActionImporterTests.cs`.
- [X] T024 [P] [US3] Testar cortes, conclusão, cancelamento em cada segmento, falha na troca, cancelamento repetido, desativação do NPC e regressão legada em `Freyja/Assets/_Project/NpcAnimation091/Tests/PlayMode/StudioActionPlaybackTests.cs`.

### Implementation for User Story 3

- [X] T025 [US3] Adicionar serialização de segmentos v2 com fallback de leitura para ações v1 em `Freyja/Assets/_Project/Studio/Actions/StudioAction.cs`.
- [X] T026 [US3] Atualizar importador para validar e serializar todos os clips na ordem, mantendo refs diretas e a leitura v1 em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofActionImporter.cs`.
- [X] T027 [US3] Implementar troca sequencial dentro da identidade e ciclo de vida já existentes, preservando ownership, root motion e limpeza em `Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/NpcAnimatorBindings.cs`.
- [X] T028 [US3] Confirmar que a porta de atividade inicia e cancela apenas uma operação por ação, sem alterar scheduler ou atividades legadas em `Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs`.
- [X] T029 [US3] Executar testes Edit Mode e Play Mode no Unity; verificar Console, fronteiras, cancelamento e atividade legada; registrar evidência e bloqueios em `specs/107-action-sequence-authoring/quickstart.md`.
- [X] T030 [US3] Criar build Player de validação e verificar inclusão dos clips referenciados sem resolução por `AssetDatabase` em runtime; registrar resultado em `specs/107-action-sequence-authoring/quickstart.md`.

**Checkpoint**: Ação v2 executa como uma operação completa por NPC; v1 e atividade legada continuam funcionando.

---

## Phase 6: Polish e aceitação

**Purpose**: Consolidar documentação, compatibilidade e critérios de sucesso antes da revisão da entrega.

- [X] T031 [P] Atualizar guia de autoria, API e evidências de validação em `Tools/FreyjaStudioProof/README.md` e `specs/107-action-sequence-authoring/quickstart.md`.
- [X] T032 Verificar compatibilidade dos documentos v1 e v2, ordem/revisão, edição acessível, busca, importação, execução, cancelamento, build Player e limites conhecidos contra `specs/107-action-sequence-authoring/spec.md`. — 01/12: API 17/17, importação real idempotente, Edit Mode 89/89, Play Mode 17/17; build Player da T030 reaproveitado (ver quickstart).
- [X] T033 Verificar `git diff --check`, arquivos `.meta` necessários e ausência de alteração da cena principal não relacionada; registrar resultado final em `specs/107-action-sequence-authoring/quickstart.md`.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Gates (Phase 1)**: T001–T003; T002 e T003 são entrada obrigatória para as demais fases. Se não houver três fontes compatíveis, parar e registrar o bloqueio.
- **Fundacional (Phase 2)**: depende dos gates; bloqueia as três histórias. T005–T007 precedem integração da UI e importador; T008 valida o contrato e T009 fecha o checkpoint.
- **US1 (Phase 3)**: depende da API v2 validada. Entrega a autoria/lista e pode ser avaliada sem runtime Unity.
- **US2 (Phase 4)**: depende do modelo de segmentos de US1; o mapeamento puro T019 pode ser concluído junto com T012, mas integração visual depende da lista e catálogo.
- **US3 (Phase 5)**: depende de documento v2 e fonte de clips aprovada; importação precede execução. Pode avançar em paralelo com UI após Phase 2, mas integração final usa o mesmo contrato.
- **Polish (Phase 6)**: depende dos checkpoints das três histórias.

### Parallel Opportunities

- Após T002/T003, T004 e a preparação dos testes de contrato podem avançar em paralelo.
- Depois do checkpoint fundacional, trabalhos de UI/estado de US1 e serialização/importação inicial de US3 são separáveis por arquivos; integrar só após contrato estável.
- T010/T011, T017 e T023/T024 são verificações independentes por arquivo quando a implementação correspondente estiver pronta.
- T031 pode ocorrer em paralelo com testes finais; T032/T033 fecham a aceitação.

## Implementation Strategy

1. Resolver o gate de três clips compatíveis e validar API v2 sem quebrar v1.
2. Entregar edição de lista na página existente; confirmar persistência e conflitos.
3. Entregar playback/seek determinísticos no preview.
4. Integrar a mesma definição ao Unity, validar Editor, Play Mode e Player.
5. Encerrar somente com evidências dos critérios de sucesso; não ampliar para timeline, drag-and-drop, trim ou crossfade nesta etapa.
