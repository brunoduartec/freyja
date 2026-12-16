# Tarefas · Freyja Studio R3

**Branch** `100-studio-revisao-visual`

**Entradas** [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [contrato](contracts/studio-review.md), [quickstart.md](quickstart.md).

## Fase 1 · Preparação

- [x] T001 Ignorar `Tools/FreyjaStudioProof/data/unity-application-status.json` no `.gitignore` da ferramenta e confirmar que os artefatos de captura ficam sob `previews/`.

## Fase 2 · Fundamentos compartilhados

- [x] T002 [P] Extrair a cena Three.js, mixer, renderer e lifecycle de animação de `Tools/FreyjaStudioProof/app.js` para `Tools/FreyjaStudioProof/preview-scene.js`, mantendo os controles existentes da R2 funcionais.

## Fase 3 · US1 · Ajustar a pega no ponto certo (P1)

**Objetivo** Busca, seleção de mãos, player e edição reversível do balde em instante preciso.

**Teste independente** A 1024 × 768, localizar Ivo e um clip, pausar num instante definido, ajustar TRS por teclado e gizmo, desfazer/refazer e reabrir os valores salvos.

- [x] T003 [P] [US1] Criar testes de estado para validação, histórico por gesto, reset e preservação de valores numéricos em `Tools/FreyjaStudioProof/authoring-state.test.mjs` e registrá-los no `package.json`.
- [x] T004 [US1] Implementar `Tools/FreyjaStudioProof/authoring-state.js` para estado validado, snapshot salvo, origem do rascunho e ações transacionais de edição descritas em `data-model.md`.
- [x] T005 [US1] Adicionar busca da amostra exportada, hierarquia de ossos com indicação de mãos disponíveis e mensagens de incompatibilidade em `Tools/FreyjaStudioProof/index.html`, `styles.css` e `app.js`.
- [x] T006 [US1] Implementar seleção de clip sem recarregar personagem/prop, controles de play/pause/loop, navegação temporal clamped até os extremos e rótulo de instante em `Tools/FreyjaStudioProof/preview-scene.js`.
- [x] T007 [US1] Enquadrar a mão ativa e alternar entre vista de detalhe e contexto sem trocar a amostra carregada em `Tools/FreyjaStudioProof/preview-scene.js` e `app.js`.
- [x] T008 [US1] Integrar gizmo, formulário e `authoring-state.js` para preservar precisão do quaternion, consolidar um gesto, desfazer/refazer, restaurar baseline, manter a última transformação válida, apresentar foco acessível e preservar o rascunho ao redimensionar em `Tools/FreyjaStudioProof/app.js`, `index.html` e `styles.css`.
- [x] T009 [US1] Executar e registrar o teste independente da US1 e os testes Node afetados em `specs/100-studio-revisao-visual/report.md`.

## Fase 4 · US2 · Salvar e reconciliar mudanças (P1)

**Objetivo** Mostrar o que foi salvo e o que está aplicado ao binding verificado, reconciliando mudanças concorrentes sem descartar rascunho.

**Teste independente** Aplicar revisão pela R2, verificar selo, desfazer sem salvar, editar manualmente e repetir com uma revisão externa e uma desconexão; confirmar que o rascunho sobrevive e o selo acompanha o destino/revisão observados.

- [x] T010 [P] [US2] Acrescentar testes Edit Mode de Undo/Redo, divergência manual, destino ausente/duplicado, cena fechada, Play Mode e expiração do snapshot em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofAttachmentImporterTests.cs`.
- [x] T011 [US2] Reutilizar em um helper compartilhado a resolução do binding e o cálculo de hash/revisão de `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentImporter.cs`, cobrindo idempotência no importador.
- [x] T012 [US2] Criar `StudioProofApplicationStatus.cs` e `StudioProofApplicationMonitor.cs` com `.meta` em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/`; observar `world_ivo/collect_water` da `Ilha_Principal`, estado serializado em memória, Undo/Redo, validade do documento e heartbeat atômico a cada segundo.
- [x] T013 [US2] Acrescentar `GET /api/unity-application`, leitura condicional de `GET /api/document` e revalidação de manifesto/cache por assinatura, com TTL de 5 s, ETag e `Cache-Control: no-store`, em `Tools/FreyjaStudioProof/server.mjs` e `server.test.mjs`.
- [x] T014 [US2] Implementar polling de 1 s em aba ativa, atualização automática de documento limpo, comparação por campo, retomada de rascunho sobre nova base e estados salvo/aplicado/indisponível em `Tools/FreyjaStudioProof/app.js`, `index.html` e `styles.css`.
- [x] T015 [US2] Executar casos Edit Mode e de concorrência/reconexão da US2 e registrar id/revisão/destino observados em `specs/100-studio-revisao-visual/report.md`.

## Fase 5 · US3 · Compartilhar captura reproduzível (P2)

**Objetivo** Gerar imagens de detalhe e contexto com revisão, pose e dimensões verificáveis.

**Teste independente** Repetir capturas nos mesmos parâmetros e verificar origem, imagem, dimensões, metadados e rejeição de revisão/geração obsoleta.

- [x] T016 [P] [US3] Acrescentar testes de captura para assinatura PNG, dimensão, limite de payload, revisão e geração obsoleta em `Tools/FreyjaStudioProof/server.test.mjs`.
- [x] T017 [US3] Implementar em `Tools/FreyjaStudioProof/preview-scene.js` captura no instante pedido com câmera de detalhe/contexto, dimensões validadas, estado de player/câmera/tamanho restaurado e PNG renderizado pela cena carregada.
- [x] T018 [US3] Implementar `POST /api/captures` em `Tools/FreyjaStudioProof/server.mjs` para validar snapshot salvo/rascunho e gravação de PNG mais sidecar JSON em `previews/captures/`, com limite de 8 MiB e sem aceitar caminho de saída do cliente.
- [x] T019 [US3] Adicionar controles de clip, instante, preset e resolução para captura salva/rascunho e identificação do artefato retornado em `Tools/FreyjaStudioProof/index.html`, `styles.css` e `app.js`.
- [x] T020 [US3] Verificar repetição dos dois enquadramentos, alteração de revisão/geração durante o pedido e falha de preview; registrar saídas em `specs/100-studio-revisao-visual/report.md`.

## Fase 6 · Fechamento

- [x] T021 Revisar `spec.md`, `plan.md`, `data-model.md`, `contracts/studio-review.md` e `quickstart.md` contra a implementação e registrar limitações e evidências em `specs/100-studio-revisao-visual/report.md`.
- [x] T022 Executar `npm test` em `Tools/FreyjaStudioProof`, testes Edit Mode relevantes, recompilação e Console pelo Unity 6000.3.25f1, corrigir falhas e atualizar `report.md`.
- [x] T023 Integrar a branch validada em `main` seguindo o fluxo local do repositório e confirmar que o commit de R3 é ancestral de `main`.

## Dependências

`T001 → T013` para ignorar o estado local gerado antes de escrever o snapshot. `T002` bloqueia `T006`, `T007` e `T017`. `T003` deve falhar antes de T004 e T008. A US1 pode ser aceita após `T009`. A US2 escreve os testes em T010 antes da implementação T011–T014. A US3 escreve os testes em T016 antes de T017–T019. `T021–T023` fecham todas as histórias.

## Oportunidades paralelas

- T002 e T003 podem avançar em paralelo após a estrutura da ferramenta ser conferida.
- T003 pode ser preparado em paralelo com T005. T010 pertence a outro projeto e pode avançar depois de revisar os requisitos do monitor.
- T016 pode ser escrito em paralelo com T014, pois altera apenas testes do serviço. Os testes devem falhar antes de iniciar T017 e T018.
- US1 pode ser validada após T009 sem esperar a confirmação Unity ou a captura.

## Estratégia incremental

Entregar primeiro a bancada interativa da US1. Em seguida, confirmar e reconciliar revisão Unity na US2. Por fim, disponibilizar capturas identificadas na US3. Concluir apenas após verificar as três histórias pelo [roteiro](quickstart.md) e registrar o aceite em `report.md`.
