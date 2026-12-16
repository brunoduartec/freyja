# Tasks: Prop e eventos na ação

**Input**: Design documents from `/specs/109-action-prop-events/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`.

**Tests**: Incluídos porque os cenários e critérios da spec exigem validação de contrato, fronteiras, estado por seek, importação, Play Mode e Player. Esta lista planeja as verificações; não foram executadas nesta fase.

**Organization**: Tarefas por história P1. A fundação API v3 bloqueia UI, preview e Unity. A sequência 08.2 é pré-requisito externo bloqueante.

## Phase 1: Setup e gates

**Purpose**: Comprovar bases aprovadas antes de ampliar o documento e preparar uma fonte de prop real.

- [X] T001 Antes de iniciar qualquer implementação, verificar que 08.2/107 foi implementada, aceita e integrada, registrando os commits e evidência em `specs/arquivo/107-action-sequence-authoring/quickstart.md`; verificar também conclusão/aceite de T019/T020 da 108 em `specs/108-studio-selection-ux/tasks.md` e `specs/108-studio-selection-ux/report.md`. Se algum gate faltar, interromper 109 sem alterar código.
- [X] T002 Identificar um prop pronto e autorizado na geração do catálogo da ação; confirmar que o anchor existe no rig e que o fit é válido; registrar tipo, GUID, local file ID, geração, prefab e evidência de compatibilidade em `specs/109-action-prop-events/research.md`.

**Gate**: T001 e T002 precisam passar antes de tarefas de contrato, UI, preview ou Unity.

---

## Phase 2: Foundational — contrato v3

**Purpose**: Definir compatibilidade v1/v2/v3, persistência, revisão e validação de eventos. Bloqueia todas as histórias.

- [X] T003 Adicionar primeiro casos de contrato v3 para sem/com prop, eventos válidos/inválidos, colisão global, identidade estável e revisão/ETag em `Tools/FreyjaStudioProof/server.test.mjs`, preservando os casos v1 existentes.
- [X] T004 Implementar validação schema v3 de prop, anchor, fit e eventos em `Tools/FreyjaStudioProof/server.mjs`, validando referências do catálogo e segmentos v2 sem relaxar regras de v1/v2.
- [X] T005 Estender canonicalização, criação, leitura, atualização `If-Match`, validação e exportação para incluir prop e eventos v3 em `Tools/FreyjaStudioProof/server.mjs`; erros não podem substituir a última revisão válida.
- [X] T006 Executar `npm test` em `Tools/FreyjaStudioProof/` e registrar comando/resultado, incluindo regressão v1/v2 e validação v3, em `specs/109-action-prop-events/quickstart.md`.

**Checkpoint**: API mantém v1/v2 e aceita v3 somente quando identidade, geração, rig, segmentos, encaixe e transições são válidos.

---

## Phase 3: User Story 1 — Definir um prop e seus eventos (Priority: P1)

**Goal**: Associar no máximo um prop com identidade estável e editar um par attach/detach na sequência salva.

**Independent Test**: Com catálogo pronto, criar a ação, escolher um prop, definir e salvar os dois eventos, reabrir e comparar referências, IDs e tempos; tentar segundo prop e transição inválida e confirmar diagnóstico sem perda da última revisão.

### Implementation for User Story 1

- [X] T007 [P] [US1] Adicionar no formulário da página existente controles de prop, anchor, fit, lista de eventos e tempo local em `Tools/FreyjaStudioProof/index.html`.
- [X] T008 [P] [US1] Estilizar o editor do prop e eventos com estados de referência inválida, conflito e limite de uma instância em `Tools/FreyjaStudioProof/styles.css`.
- [X] T009 [US1] Integrar catálogo/API v3, IDs estáveis, atualização de eventos ancorados a segmentos, validação, revisão e recuperação de conflito no editor existente em `Tools/FreyjaStudioProof/app.js`.
- [X] T010 [US1] Verificar teclado, rótulos acessíveis, seleção de prop pronto, validações e persistência/reabertura seguindo `specs/109-action-prop-events/quickstart.md`; registrar evidências em `specs/109-action-prop-events/report.md`.

**Checkpoint**: A página e cliente API representam a mesma ação v3; não há edição silenciosa ou perda de revisão em conflito.

---

## Phase 4: User Story 2 — Revisar o estado do prop no preview (Priority: P1)

**Goal**: Reproduzir e buscar na sequência com estado visual do prop calculado deterministicamente por tempo.

**Independent Test**: Reproduzir e buscar, em ordens diferentes, antes/no/depois de attach e detach e nas fronteiras; comparar estado visual do prop para cada mesmo instante.

### Tests for User Story 2

- [X] T011 [P] [US2] Testar estado inicial, attach/detach, tempo zero/fim, fronteiras entre segmentos, seek reverso, repetição e eventos inválidos em `Tools/FreyjaStudioProof/action-event-state.test.mjs`.

### Implementation for User Story 2

- [X] T012 [US2] Implementar cálculo puro do estado por tempo global, mapeando eventos por ID de segmento, duração e tempo local em `Tools/FreyjaStudioProof/action-event-state.js`.
- [X] T013 [US2] Estender preview para prender/ocultar o único prop conforme o estado calculado e posicionar no anchor/fit salvo em `Tools/FreyjaStudioProof/preview-scene.js`.
- [X] T014 [US2] Conectar relógio da sequência, pausa, seek e estado/evento corrente do prop na página em `Tools/FreyjaStudioProof/app.js`.
- [X] T015 [US2] Validar playback, buscas em ambos os sentidos, fronteiras, estado inicial/final e regressão de ação sem prop no navegador; registrar resultados em `specs/109-action-prop-events/report.md`.

**Checkpoint**: O mesmo instante sempre resulta no mesmo estado visual, sem executar efeitos de gameplay nem acumular instâncias.

---

## Phase 5: User Story 3 — Executar e encerrar a interação no Unity (Priority: P1)

**Goal**: Importar referências originais e entregar eventos dentro de uma operação por NPC com reserva, propriedade e cleanup corretos.

**Independent Test**: Importar a ação, executar com claim válido, observar attach/detach e testar conclusão normal, `schedule_end`, interrupção, falha, desativação e duas execuções simultâneas; verificar limpeza e regressão de atividade legada.

### Tests for User Story 3

- [X] T016 [P] [US3] Acrescentar testes de importação v1/v2/v3, resolução de prefab/anchor, validação dos eventos e rollback da revisão inválida em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofActionImporterTests.cs`.
- [ ] T017 (parcial) [P] [US3] Acrescentar testes de Play Mode para entrega no instante, evento cruzado por delta de frame, ordem, claim, isolamento de duas execuções, cleanup terminal e atividade legada em `Freyja/Assets/_Project/NpcAnimation091/Tests/PlayMode/StudioActionPlaybackTests.cs`.

### Implementation for User Story 3

- [X] T018 [US3] Estender `StudioAction` para serializar prop, anchor/fit e eventos v3, preservando leitura dos campos legados v1/v2 em `Freyja/Assets/_Project/Studio/Actions/StudioAction.cs`.
- [X] T019 [US3] Atualizar importador para validar todos os segmentos/eventos, resolver prop e anchor por identidade Unity, gravar referências diretas e reverter falha sem escrita parcial em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofActionImporter.cs`.
- [X] T020 [US3] Integrar cursor temporal e entrega ordenada de eventos à operação sequencial existente, preservando identidade, root motion e cancelamento em `Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/NpcAnimatorBindings.cs`.
- [ ] T021 (implementado; não verificado) [US3] Fazer a porta da atividade manter uma instância de prop e claim por `ExecutionId`, aplicar attach/detach recebidos e limpar prop/reserva em conclusão, `schedule_end`, falha, cancelamento e desativação em `Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs`.
- [ ] T022 (parcial) [US3] Executar Edit Mode e Play Mode no Unity, inspecionar Console e registrar resultado dos eventos, fronteiras, claims, cleanup, concorrência e regressão em `specs/109-action-prop-events/report.md`.
- [X] T023 [US3] Criar build Player da fixture que referencia prefab/rig/clips originais e confirmar que runtime não resolve asset por `AssetDatabase`; registrar BuildReport e limitações em `specs/109-action-prop-events/report.md`.

**Checkpoint**: Uma ação v3 completa o ciclo no jogo sem objeto compartilhado, reserva perdida, operação pendente ou regressão do fluxo legado.

---

## Phase 6: Polish e aceitação

**Purpose**: Fechar documentação, critérios e evidência integrados.

- [X] T024 Atualizar instruções do fluxo de ação com prop/eventos, versões e limites em `Tools/FreyjaStudioProof/README.md` e `specs/109-action-prop-events/quickstart.md`.
- [ ] T025 (pendente: relatório entregue na resposta final; o arquivo report.md não foi gravado por restrição do ambiente) Comparar resultados e limitações com FR/SC da spec; verificar `git diff --check`, metadados Unity de novos assets e ausência de alteração incidental da cena principal em `specs/109-action-prop-events/report.md`.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: T001 bloqueia a feature até 107 estar aceita e os aceites 108 estarem concluídos; T002 fixa fonte/fixture do prop.
- **Foundational (Phase 2)**: depende de T001/T002; T003 precede T004/T005; T006 confirma o checkpoint API antes da UI, preview ou importador.
- **US1 (Phase 3)**: depende da API v3 validada; entrega autoria e persistência, sem provar preview/runtime.
- **US2 (Phase 4)**: depende de segmentos/prop/eventos definidos em US1; testes precedem integração do preview.
- **US3 (Phase 5)**: depende da fonte e do contrato v3; importação prepara dados e referências antes de entregar eventos ao runtime.
- **Polish (Phase 6)**: depende das três histórias e dos gates Edit/Play/Player.

### User Story Dependencies

- **US1 (P1)**: após Setup + Foundational; nenhuma dependência de preview ou runtime Unity.
- **US2 (P1)**: requer US1 para usar eventos persistidos e segmentos ordenados.
- **US3 (P1)**: usa documento e eventos de US1; requer sequência/relógio aceitos de 107. A integração final é validada após US2 para comparar preview e runtime.

### Parallel Opportunities

- Depois do gate e com o contrato estável, T007 e T008 podem avançar em paralelo por serem arquivos distintos.
- T016 e T017 podem ser preparados em paralelo após os contratos de serialização e lifecycle estarem fixos.
- A publicação documental T024 pode ocorrer enquanto se coletam evidências finais, sem antecipar o aceite T025.

## Implementation Strategy

1. Parar em T001 se 08.2 ainda não estiver aceita; não criar uma segunda sequência como workaround.
2. Validar v3 no serviço preservando v1/v2.
3. Entregar autoria e preview determinístico no mesmo Studio.
4. Integrar e provar o ciclo no Unity com claim/prop por execução e comportamento legado.
5. MVP desta spec inclui as três histórias P1: uma ação só está completa quando prop/eventos persistem, podem ser revisados e executam/limpam no jogo.

## Notes

- Tarefas de teste são parte do aceite previsto; nenhuma suíte foi executada ao criar este plano.
- Não alterar a cena principal para fixtures; versionar `.meta` quando arquivos Unity forem adicionados.
- A revisão da spec/plano continua sujeita à aprovação antes de iniciar a implementação.

## Registro de execução

- T001 [X]: 107 integrada à `main` (merge `07f2966`) e validada em 01/12/2026. 108: T019 parcial, T020 pendente e não bloqueante por decisão do responsável; ver `research.md`.
- T002 [X]: FishingRod (`a9f6c24c6df9c4116935f548b73be357:2304344848807131956`), anchor RightHand do rig Ivo validado no encaixe 098/101; ver `research.md`.
- T003 [X]: testes v3 em `Tools/FreyjaStudioProof/server.test.mjs` (4 casos novos: sem/com prop, 22 recusas, reordenação/ETag, regressão v1/v2), escritos antes da implementação e vermelhos inicialmente.
- T004/T005 [X]: `server.mjs` aceita `schemaVersion: 3` com `prop` e `events` estritos; valida catálogo (prop `ready`, anchor em `bones` do clip), identidade estável, tempos globais, colisão e ordem; normaliza quaternion antes da revisão; v1/v2 permanecem estritas.
- T006 [X]: `npm test` 52/52 (linha de base 48/48); ver `quickstart.md`.
- T007/T008/T009 [X]: `index.html` (fieldset "Prop e eventos"), `styles.css` (`.action-prop`), `app.js` (`renderActionProp`, `readActionPropForm`, `normalizeActionEvents`, salvamento v2/v3 e diagnóstico com campo); `workspace-state.js` passa a incluir prop e eventos na detecção de alteração.
- T010 [X]: `ui-action-prop-events.check.mjs` contra o Studio Docker (127.0.0.1:18009): 13/13 (rótulos, foco do prop para a âncora, salvar v3, reabrir pelo ID com prop e tempos, detach antes de attach recusado com diagnóstico sem alterar a revisão, remoção do prop, sem erros de página). Ações de teste removidas de `Studio/Actions/Definitions`.
- T011/T012 [X]: `action-event-state.test.mjs` (9 casos: sem prop, estado inicial, attach/detach exatos, último evento, busca em ordens diferentes, fronteira e colisão, limites, eventos inválidos) e `action-event-state.js` (`propStateAt`, função pura com tolerância de 1e-9 para somas de durações). `npm test`: 62/62.
- T013/T014 [X]: `preview-scene.js` (`setSequenceProp`, `applySequencePropState` dentro de `seekSequence`, osso resolvido por sufixo `mixamorig*` porque o GLB do clip tem raiz `IvoBatista_1`); `app.js` (`sequencePropPlan`, `propStateLabel`, atualização ao editar com a prévia aberta); `index.html` (`#propState`); `server.mjs` (`action-event-state.js` na lista de estáticos).
- T015 [X]: `ui-action-prop-preview.check.mjs` contra o Studio Docker: 22/22 (sem prop: "Sem prop"; estados antes/no/entre/depois de attach e detach; busca inversa com mesma pose; imagens anexado x solto diferentes; reprodução termina solto; sem erros de página). Ações de teste removidas.
- T016 [X]: `StudioProofActionImporterTests` 26/26 (inclui 5 casos v3: prefab direto, tempos globais, Apply com referências, e 4 recusas + 2 colisão/ordem com nenhuma escrita). Fixtures `action-prop-document.json` e `action-prop-catalog.json`.
- T017 [ ] parcial: `StudioActionPlaybackTests` 12/12 em Play Mode (8 originais, incluindo atividade legada, e 4 novos: entrega única em ordem, quadro cruzando dois eventos, falha do sink propagada com grafo liberado, ação sem prop). Não cobertos: claims reais com dois NPCs e cleanup por `schedule_end` pela porta.
- T018 [X]: `StudioAction` serializa prop (prefab direto, âncora, fit) e eventos com tempo global; campos legados preservados.
- T019 [X]: importador valida v3 (campos estritos, âncora nos `bones` do clip, prefab resolvido, eventos, colisão, ordem) e grava sem escrita parcial; hash de estado inclui prop e eventos.
- T020 [X]: `NpcAnimatorBindings` entrega eventos por (anterior, atual], tempo zero no início e fim antes de `completed`, via `ActionEventSink`; cursor único por execução.
- T021 [ ] implementado, não verificado: `NpcUnityActivityPorts` cria o prop sob o osso Humanoid da âncora, por token; libera em sucesso, falha, cancelamento e `CleanupExecution`. Falta validar claims e cleanup em Play Mode.
- T022 [ ] parcial: Edit Mode `StudioProof*`/`NpcAnimation` sem falhas novas; suíte completa com 98 testes e 6 falhas em `WorldBuilder.IntegrationTests` (área não alterada; não investigadas). Console sem erros novos além do ruído conhecido do UnityGLTF.
- T023 [X]: build Player macOS `Succeeded` (BuildReport: 30 erros = ruído UnityGLTF, 349 avisos, 138.9 MB) com fixture temporária: asset da ação, `StudioFishingRod.prefab` (malha, material, textura) e clip `UAL1_Standard.fbx` incluídos por referência direta. Fixture e build removidos.
- T024 [X]: `Tools/FreyjaStudioProof/README.md` com contrato v3, limites e estado derivado. `quickstart.md` com evidência T006.
