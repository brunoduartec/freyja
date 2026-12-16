# Tasks: Fundação de ações e prova vertical

**Entrada**: [spec](spec.md), [plano](plan.md), [pesquisa](research.md), [modelo](data-model.md), [contrato](contracts/action-api.md) e [guia](quickstart.md).

**Estado**: implementação autorizada pelo pedido de executar todas as tarefas; em andamento. Toda evidência deve distinguir execução real, resultado histórico e bloqueio.

## Fase 1 · Preparação

- [x] T001 Conferir branch, mudanças locais e pendências 104/105, registrando dependências ou ausência delas em `specs/106-action-foundation/report.md` sem incorporar trabalho alheio.
- [x] T002 Selecionar rig e clip reais compatíveis, registrar identidade, geração, origem, direitos, duração, root motion e destino de teste em `specs/106-action-foundation/report.md`; se não houver amostra válida registrar bloqueio.
- [x] T003 Confirmar conexão Unity e cena conforme `Tools/MCP/README.md` e registrar versão, Console inicial e alternativa de Player em `specs/106-action-foundation/report.md`.

## Fase 2 · Fundação e decisão técnica

- [x] T004 Comparar receita/estado existente e adaptador de clip em `specs/106-action-foundation/research.md`, incluindo clip original, ownership do Animator, cancelamento, root motion, Player e custo; registrar opção e o que permanece por provar.
- [x] T005 Fixar exemplos de documento e erros válidos/inválidos coerentes com `specs/106-action-foundation/data-model.md` e `specs/106-action-foundation/contracts/action-api.md`, sem adicionar suporte a etapas futuras.
- [x] T006 Definir raiz versionável e contenção para ações em `Tools/FreyjaStudioProof/compose.yaml` e `specs/106-action-foundation/quickstart.md`; alterar Compose somente se necessário e preservar configurações existentes.

## Fase 3 · US1: criar e recuperar ação

**Objetivo**: autoria programática e revisão segura. **Teste independente**: criar, atualizar, reiniciar, reabrir e exportar; concorrência e entrada inválida preservam o documento.

- [x] T007 [US1] Acrescentar testes de contrato e fixtures isoladas para criação, leitura, atualização, validação, exportação e IDs estáveis em `Tools/FreyjaStudioProof/server.test.mjs`.
- [x] T008 [US1] Acrescentar testes de revisão obsoleta, duas escritas concorrentes, criação duplicada, alteração externa, falha de escrita, reinício, catálogo/rig e referências inválidas em `Tools/FreyjaStudioProof/server.test.mjs`.
- [x] T009 [US1] Implementar validação estrita de ação/segmento e resolução de catálogo em `Tools/FreyjaStudioProof/server.mjs`, conforme `specs/106-action-foundation/data-model.md`.
- [x] T010 [US1] Implementar persistência por ID, controle de revisão derivada de conteúdo, seção crítica, temporário único e substituição atômica em `Tools/FreyjaStudioProof/server.mjs`.
- [x] T011 [US1] Expor rotas de autoria e exportação autenticadas em `Tools/FreyjaStudioProof/server.mjs`, com códigos e erros de `specs/106-action-foundation/contracts/action-api.md`.
- [x] T012 [US1] Executar suíte Node e verificar reinício, contenção e concorrência em raiz isolada; registrar comandos, resultados e diferenças em `specs/106-action-foundation/report.md`.

## Fase 4 · US2: aplicar e executar no jogo

**Objetivo**: importação segura e execução por NPC. **Teste independente**: usar fixture válida, importar duas vezes, executar/concluir/cancelar em Play Mode e comprovar resolução no Player.

- [x] T013 [P] [US2] Preparar testes de importação para identidade, revisão, referência inválida, destino alterado, idempotência, confirmação e rollback em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofActionImporterTests.cs`.
- [x] T014 [US2] Criar representação serializada da ação e referência de clip utilizável no jogo em `Freyja/Assets/_Project/Studio/Actions/`, preservando `.meta` e estado mutável fora do asset.
- [x] T015 [US2] Implementar importação, resolução GUID/local file ID no Editor, diff, confirmação, reconciliação e Undo/rollback em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofActionImporter.cs`.
- [x] T016 [US2] Implementar a menor integração de execução decidida em T004 nos arquivos pertinentes de `Freyja/Assets/_Project/Scripts/NpcScheduling/`, preservando posse por NPC, controller, root motion e scheduler.
- [x] T017 [US2] Acrescentar testes de início, término, cancelamento repetido, falha e desativação em `Freyja/Assets/_Project/NpcAnimation091/Tests/PlayMode/`, incluindo atividade legada e recursos da execução.
- [x] T018 [US2] Rodar compilação, Console e testes Edit Mode em Unity; registrar evidências e resultado do importador em `specs/106-action-foundation/report.md`.
- [x] T019 [US2] Executar em Play Mode uma ação criada pela API, comprovar clip, conclusão, cancelamento, restauração e regressão legada; registrar resultado e capturas apropriadas em `specs/106-action-foundation/report.md`.
- [x] T020 [US2] Comprovar em build Player que a referência serializada usa o clip original sem `AssetDatabase`: StandaloneOSX `BuildPipeline.BuildPlayer` em batchmode passou com 0 erros; BuildReport incluiu o asset importado e o FBX original. Ver `specs/106-action-foundation/evidence/player-reference-build.json` e a ligação GUID/local ID em `specs/106-action-foundation/evidence/end-to-end-validation.txt`.

## Fase 5 · Encerramento e verificações transversais

- [x] T021 Atualizar exemplos, diagnóstico e procedimento operacional em `Tools/FreyjaStudioProof/README.md` e `specs/106-action-foundation/quickstart.md`, conforme implementação real.
- [x] T022 Consolidar resultados, bloqueios, cobertura, riscos e decisão de continuidade em `specs/106-action-foundation/report.md`; manter gate aberto se Play Mode ou Player não foram comprovados.
- [x] T023 Solicitar revisão independente de diffs e evidências conforme `AGENTS.md`, registrar achados e correções em `specs/106-action-foundation/report.md`.
- [x] T024 Atualizar evidências e caixas concluídas em `specs/106-action-foundation/tasks.md`; verificar `git diff --check`, `.meta`, Console e preservação de alterações alheias.
- [x] T025 Após validação completa e avaliação da entrega, integrar a branch à `main` e verificar resultado, preservando trabalho local alheio; registrar em `specs/106-action-foundation/report.md`.

## Dependências e execução

T001–T003 precedem T004–T006. T005 e T006 precedem US1. T007–T008 precedem T009–T011; T012 comprova US1. T013 pode ser preparado em paralelo a US1 após T005; T014–T016 dependem de T004 e contrato fixado. T017 segue T016; T018–T020 dependem da implementação e utilizam o documento de US1. T021–T024 seguem os fluxos afetados; T025 exige entrega concluída e validada, nunca apenas plano concluído.

Com capacidade e sem conflito de arquivos, T013 pode correr em paralelo a T007–T011. A execução Unity e a revisão independente dependem do ambiente e dos artefatos reais. O MVP da feature completa inclui **ambas** histórias: API isolada é checkpoint, não satisfaz o gate de execução. Se o gate falhar, registrar e interromper expansão.
