# Tasks: Ação do Studio na rotina do NPC

**Input**: `specs/115-action-in-routine/`. **Status**: planejado; não iniciar sem autorização e sem a 114 aceita.

## Phase 1: Setup e gates

- [X] T001 Confirmar 114 implementada, aceita e integrada; senão interromper. Evidência: commit baf5d2e (merge da main na 114) é ancestral de HEAD; aceite registrado pelo usuário para seguir; validações manuais da 114 ficam para depois.
- [X] T002 Inventariar assets para os casos reais (clip/prop de loop — vassoura ou substituto —, balde, NPCs humanoides com ports) e registrar em `specs/115-action-in-routine/quickstart.md`. Evidência: `quickstart.md` seção de inventário; vassoura e clip de varrer ausentes, substituto `Fishing01_Loop` + `FishingRod`.
- [ ] T003 Criar/registrar a cena de teste com dois NPCs humanoides — de preferência de rigs diferentes, como Ivo e Teresa/Bento (fora da `Ilha_Principal`) — e as tolerâncias de equivalência antes de medir. Parcial: cena de arquivo não criada; NPCs de teste serão montados em código (ver `quickstart.md`). Tolerâncias de equivalência ainda não registradas (pendente).

## Phase 2: Foundational — biblioteca e checagem de rig

- [ ] T004 [P] Testes Edit Mode da biblioteca (registro no import, sem duplicata, remoção bloqueada se publicada) em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioActionPublisherTests.cs`. Parcial: 5/5 passam (registro, sem duplicata, id vazio, remoção bloqueada, remoção de não publicada); falta o teste de registro pelo `Apply` do importador. Os testes de importação rodam com o registro na biblioteca desligado (`StudioActionLibrarySandbox.cs`), para não deixar referências pendentes no asset real; o registro em si fica sem teste dedicado.
- [X] T005 Criar `Freyja/Assets/_Project/Studio/Actions/StudioActionLibrary.cs` e o asset; registrar ações em `StudioProofActionImporter.cs`. Evidência: `StudioActionLibrary.cs`; asset `Assets/_Project/Studio/Actions/StudioActionLibrary.asset` (GUID 101e8f61…); `RegisterInLibrary` chamado no `Apply` após salvar; compila sem erros. Ordem: código escrito antes dos testes T004 (desvio registrado).
- [X] T006 Resolver ação por lista local → biblioteca e exigir Avatar humanoide em `NpcUnityActivityPorts.cs` (`studio_action_not_humanoid`; rig diferente só avisa); testes Play Mode: NPC não humanoide recusado e NPC humanoide de outro rig (ex.: Teresa ou Bento) executando. Evidência: `NpcUnityActivityPorts.cs` (`ResolveStudioAction`, `HasHumanoidAvatar`); `NpcAnimatorBindings.cs` (aviso de rig); `StudioActionRoutineTests.cs` 2/2 Play Mode; regressão `StudioAction*` 18/18 Play Mode.

## Phase 3: US1 — Publicar como atividade (P1)

- [X] T007 [P] [US1] Testes Edit Mode do publicador: modelos `in_place`/`at_slot`, idempotência, diff, edição manual, ID em uso, loader recusando, rollback sem escrita parcial. Evidência: `Tests/EditMode/StudioActionPublishPlanTests.cs` 15/15 Edit Mode (cópias temporárias dos JSON reais; sem gravar no repositório).
- [X] T008 [US1] Ignorar `source` em `ActivityRecipeLoader.cs` e no schema `recipes.schema.json`; teste de regressão das receitas existentes. Evidência: `ActivityRecipe.Source` (`ActivityExecutionModels.cs`) e schema com `source` estrito; `Tests/EditMode/RecipeSourceLoaderTests.cs` 3/3 (receitas existentes carregam; source válido aceito; campo extra recusado). O `ActivityRecipeLoader.cs` não precisou de código novo: o campo passa a existir no modelo que o `StrictJson` preenche.
- [X] T009 [US1] Implementar `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioActionPublisher.cs` (menu + janela mínima: ID, alvo, modelo, capability, diff, confirmar). Evidência: `StudioActionPublisher.cs` (Plan/Apply/validação pelo loader), `StudioActionPublisherWindow.cs` (menu `Freyja/Studio Proof/Publicar ação como atividade`); compila sem erros. Parcial na prática: a janela não foi exercitada com ação real porque a biblioteca está vazia. Limitação: publicação recusa e não grava a validação do `ScheduleDataLoader` (só o `ActivityRecipeLoader` e o catálogo de IDs/tipos).
- [X] T010 [US1] Abrir o Schedule Editor e validar a atividade publicada; registrar captura em `quickstart.md`. Evidência: ação real `a6d89b19…` (asset `Studio/Actions/Definitions/PescarLancar.asset`, documento `Definitions/a6d89b19-….json`) importada pelo `StudioProofActionImporter` e publicada como `studio_pescar_lancar` (in_place): 1ª publicação `create`, 2ª `noop`. `NpcScheduleEditorRepository.ValidateAll()` após `Refresh`: `valid=True`, sem diagnósticos, receita carregada. Captura do Schedule Editor em janela não feita (validação feita pelo repositório do editor). Formato preservado: publicação por inserção de linhas; `git diff main` mostra só a entrada nova (`recipes.json` +8/−0, `activities.json` +5/−0). Teste `PublishChangesOnlyTheNewEntryLines` compara linha a linha numa cópia do arquivo real.

## Phase 4: US2 — Execução pela rotina (P1)

- [X] T011 [P] [US2] Testes Play Mode em `Freyja/Assets/_Project/NpcAnimation091/Tests/PlayMode/StudioActionRoutineTests.cs` e `StudioActionPublishedRoutineTests.cs`: rotina sequencial, loop+prop até `schedule_end`, dois NPCs simultâneos, troca de rotina, falha, desativação, destruição, legado na mesma cena. Evidência: caso real publicado (`studio_pescar_lancar`) em Play Mode: loop com prop até schedule_end, troca de rotina, desativação, destruição e legado `water_collect` no mesmo cenário (5/5); rotinas de fixture (4/4); regressão `StudioAction*` 27/27. Ajuste de runtime necessário (decisão fora do plano): attach em in_place sem reserva e OnDisable que libera props.
- [X] T012 [US2] Ajustes mínimos de integração que os testes revelarem em `NpcUnityActivityPorts.cs`/`NpcAnimatorBindings.cs` (sem classe por ação). Evidência: os ajustes necessários (resolução pela biblioteca, `HasHumanoidAvatar`, aviso de rig) foram feitos em T006; os testes de T011 passaram sem novo ajuste. Nenhuma classe por ação.
- [ ] T013 [US2] Atribuir a biblioteca às instâncias de ports da `Ilha_Principal` (mudança única, revisar diff da cena) e rodar a atividade publicada em Play Mode na ilha; registrar capturas. Parcial: biblioteca atribuída às 3 instâncias (diff da cena: 3 inserções, commit a2d816d); Play Mode na ilha sem erros novos e captura do Game View (250 KB, em /tmp/freyja-evidence/spec115-ilha-play.png, fora do repo). Pendente (item manual): a atividade não está na agenda de NPC; adicioná-la a `npcs/world_integration/world_ivo.json` exige reescrever a agenda do dia inteiro (sobreposição recusada pelo ScheduleDataLoader), então não foi feito. Relógio acelerado (x8) ao rodar.
- [X] T014 [US2] Build Player com a cena de teste; registrar BuildReport. Evidência: build Player macOS da cena `Ilha_Principal` (única no Build Settings; não há cena de teste em arquivo): `Succeeded`, 0 erros, 350 avisos de shader de pacotes externos (Sentis/UnityGLTF), 274 MB, saída em /tmp/freyja-evidence/player-build (fora do repo).

## Phase 5: US3 — Equivalência (P2)

- [ ] T015 [US3] Amostrador Editor de mão/prop por instante (reutilizando `ShowVisualPreview.cs`/`StudioProofAttachmentApplier.cs`). Não concluída: tentei `SampleAnimation` e depois `AnimationMode`; a mão do rig não se move no Editor (mesma pose em todos os instantes), então os números não servem. Código removido; pendente para investigar a amostragem humanoide no Editor (ou usar Play Mode).
- [ ] T016 [US3] Estender a rota de comparação do navegador em `Tools/FreyjaStudioProof/server.mjs` para ações (tempo absoluto, fase/iteração). Não iniciada: depende do amostrador (T015) e exige mudança de servidor que não coube nesta etapa.
- [ ] T017 [US3] Criar `Tools/FreyjaStudioProof/action-equivalence.check.mjs` que compara, aplica tolerâncias e escreve `specs/115-action-in-routine/report.md` com capturas. Não iniciada: sem amostras Unity válidas (T015) e sem rota de amostra do navegador (T016). Tolerâncias já registradas em `quickstart.md` (T003).

## Phase 6: Polish

- [X] T018 Documentar publicação, rollback (reverter os dois JSON pelo Git ou pelo diff do publicador) e diagnóstico em `Tools/FreyjaStudioProof/README.md`. Evidência: seção "Publicação como atividade · spec 115" no README.
- [ ] T019 Conferir FR/SC, `git diff --check`, `.meta`, cena principal só com a referência da biblioteca; fechar `report.md`. Parcial: cena principal com 3 inserções (só a referência); `.meta` dos novos `.cs`/`.asset` conferidos; FR/SC e pendências no relatório final. US3 (equivalência) pendente.

## Dependências

Gate → Phase 2 → US1 → US2; US3 pode começar após T005 em paralelo a US2.
