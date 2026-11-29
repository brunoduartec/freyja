# Tarefas · Freyja Studio R4 · Catálogo e segundo encaixe

**Branch** `101-studio-catalogo-pesca`\
**Entrada** [Spec](spec.md) · [Plano](plan.md) · [Contrato](contracts/catalogo-r4.md) · [Guia de validação](quickstart.md)\
**Retomada** Iniciar T001 após o usuário trocar o modelo da sessão para Luna e sinalizar a retomada.

## Fase 1 · Preparação

- [x] T001 Confirmar o GLB de `TripoAi/vara/` e registrar hash, escala de referência, materiais e autorização local do `HumanF@Fishing01 - Loop` em `report.md`. Autorização explícita do usuário recebida; cópia Unity preserva o SHA-256 da fonte.
- [x] T002 Registrar prefab, mão, TRS e revisão do balde e o encaixe legado da pesca em `specs/101-studio-catalogo-pesca/report.md`. Referências R2 e cena conferidas. A pesca legada usa mão direita, posição zero, Euler `(90, 0, 0)` e escala `0,01`; o balde preserva a revisão R2 documentada. Nenhuma cena foi modificada.

## Fase 2 · Base comum

- [x] T003 Importar o GLB e preparar `Freyja/Assets/_Project/Art/Props/Fishing/StudioFishingRod.prefab` com pivô de pega, orientação, materiais e texturas. A cópia importada preserva o hash da fonte. O wrapper mantém hierarquia `StudioFishingRod → GripPivot → GLB`. Unity compila e a cena fica limpa.
- [x] T004 Definir a seleção das duas amostras e publicar seus manifestos e GLBs por geração em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs`. Água mantém manifesto e preview existentes. Geração de pesca `823a4022a22b4e91a078cce9ad627808` publicada como disponível; o GLB contém `HumanF@Fishing01 - Loop` e o manifesto passa integridade SHA-256.
- [x] T005 Ler e validar índice, manifesto, GLBs e caminhos por amostra em `Tools/FreyjaStudioProof/server.mjs`. A rota preserva água por padrão, valida catálogo e paths contidos e rejeita amostra indisponível com diagnóstico. Suíte Node 15/15.
- [x] T006 Adaptar resolução de manifesto, prop e clips em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentApplier.cs`. O importador resolve documento, identidade, rig, mão e transformação conforme a amostra. Unity compila e Edit Mode 14/14.

## Fase 3 · US1 · Ajustar a vara e aplicá-la à pesca (P1)

**Aceite independente.** Salvar um ajuste visível com a nova vara, reabri-lo e confirmar a mesma pega no jogo. Aplicar, reaplicar e usar Undo/Redo. A pesca remove a vara e libera a reserva, e a coleta continua com sua revisão do balde.

### Verificações de regressão

- [x] T007 [P] [US1] Cobrir dois documentos, ETags independentes, conflito no mesmo documento, identidade incorreta e captura da revisão selecionada em `Tools/FreyjaStudioProof/server.test.mjs`. Os testes independentes exercitam o conflito concorrente da R3 e o teste R4 grava documentos, confere ETags distintos, reabre ambos e captura a revisão de pesca.
- [x] T008 [P] [US1] Cobrir primeiro uso com fallback, troca explícita de prop, destino incorreto, rollback, Undo/Redo, override sem prefab, idempotência e confirmação isolada em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofAttachmentImporterTests.cs`. Unity Edit Mode passou 14/14.

### Implementação

- [x] T009 [US1] Gravar e ler as duas definições com id e ETag independentes e preservar o caminho legado em `Tools/FreyjaStudioProof/server.mjs`. A suíte Node 15/15 comprova ETags independentes e que a leitura da água preserva seu próprio documento. Validação de captura para pesca permanece pendente em T008/T014.
- [x] T010 [P] [US1] Reaproveitar renderer e controles, encerrar recursos substituídos e descartar carregamentos fora de ordem em `Tools/FreyjaStudioProof/preview-scene.js`. A troca libera geometria, material, texturas e mixer. Resultados de carga já obsoletos são descartados. A vista de contexto ignora o prop anexado ao calcular os limites do personagem, para a vara não deslocar Ivo para fora da câmera.
- [x] T011 [P] [US1] Acrescentar o encaixe dedicado da pesca ao `Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs`. Restringir seu uso ao claim de pesca no componente configurado, manter fallback apenas sem override ativo e reaproveitar a limpeza existente. Evidência: `FishOverrideFallsBackOnlyWhenItIsDisabled` passou no EditMode.
- [x] T012 [US1] Ligar seleção, rascunho, salvar/reabrir, polling e captura à amostra em `Tools/FreyjaStudioProof/app.js` e `Tools/FreyjaStudioProof/index.html`. A troca suja oferece salvar, descartar ou permanecer. Cada rota usa o id selecionado e a amostra indisponível mostra o diagnóstico do catálogo.
- [x] T013 [US1] Mapear atividade e documento em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentState.cs` e `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentImporter.cs`. Mostrar o diff contra o estado efetivo, revalidar após confirmar e aplicar prefab, ativação, mão, TRS, revisão e hash na mesma transação. Evidência: compilação Unity bem-sucedida e suite EditMode `StudioProofAttachmentImporterTests` (14/14).
- [x] T014 [US1] Confirmar aplicação por atividade e documento em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofApplicationMonitor.cs`, `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofApplicationStatus.cs` e `Tools/FreyjaStudioProof/server.mjs`. Heartbeats carregam observações independentes e o endpoint escolhe a atividade pelo seletor. O teste Node confirma a pesca apesar do snapshot legado de topo ser água; Unity compila sem erro.
- [x] T015 [US1] Aplicar o ajuste salvo pelo fluxo de diff em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`. Importação, salvamento e Undo/Redo da revisão foram confirmados. Em Play Mode, um schedule efêmero equipou `StudioFishingRod(Clone)` na `mixamorig:RightHand`; o cancelamento encerrou a atividade, liberou o resíduo e removeu a vara. O schedule foi descartado ao sair do Play Mode. O schedule versionado e a coleta com balde não foram alterados; regressões de água/importador permanecem cobertas por testes automatizados. Ver `report.md`.

## Fase 4 · US2 · Localizar e reexportar as amostras (P2)

**Aceite independente.** Em cópia de teste, localizar por personagem, clip e prop, renomear mantendo identidade, reexportar, depois invalidar uma referência. A versão salva continua legível, o diagnóstico identifica o item e a outra amostra permanece utilizável.

- [x] T016 [P] [US2] Cobrir índice estável, identidade renomeada, geração anterior e arquivo inválido que afeta somente uma amostra em `Tools/FreyjaStudioProof/server.test.mjs`. Reexportação com GUID/fileID estável migra o documento; arquivo fish inválido deixa a água utilizável.
- [x] T017 [P] [US2] Completar reexportação seletiva, mapa de compatibilidade e relatório de referências faltantes em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs`. `compatibleGenerations` mapeia identidade/rig/mãos; referências faltantes aparecem na janela; publicação do catálogo é atômica e falha remove a geração incompleta.
- [x] T018 [US2] Responder com documento legível e diagnóstico quando a referência ou geração ficar obsoleta em `Tools/FreyjaStudioProof/server.mjs`. Conflito condicional preserva documento concorrente, e edição suja mantém o rebase explícito da R3. Referência da amostra indisponível retorna seu diagnóstico.
- [x] T019 [US2] Completar filtro e indicação de compatibilidade em `Tools/FreyjaStudioProof/app.js`, `Tools/FreyjaStudioProof/index.html` e `Tools/FreyjaStudioProof/styles.css`. Busca filtra rig, clips, props e mãos exportados; amostra de pesca indisponível mostra diagnóstico e bloqueia salvar/aplicar/capturar.
- [x] T020 [US2] Executar renomeação, invalidação, falha de publicação e recuperação em fixture descartável. A suíte confirma que geração incompleta não substitui a publicada, a geração compatível renomeada reabre/migra, e arquivo inválido da pesca não afeta a água.

## Fase 5 · Validação e integração

- [ ] T021 Medir 10 ciclos completos de troca, recursos ativos e memória, e comparar o mesmo ajuste com o fluxo Unity no Mac. Dez ciclos completos de alternância água↔pesca foram executados no Studio; posição (0,0,0), rotação (0,0,0) e escala (1,1,1) coincidem com a revisão aplicada no Unity. A interface de automação não expõe heap nem recursos ativos, então essas medições continuam pendentes. Limite registrado em `report.md`.
- [x] T022 Verificar testes Node, Edit Mode, compilação e Console. Relatório e README registram a implementação e seus limites. Node 16/16, Edit Mode 15/15, recompilação sem erros e Console com zero erros (um warning permanece).
- [x] T023 Conferir mudanças, assets e `.meta`, criar o commit e integrar à `main` após a validação. Commit `abcddf2` conferido e integrado por fast-forward; os detalhes estão em `report.md`.

## Dependências e ordem

- T001 e T002 precedem a base. T003 precede T004, que fornece os manifestos de T005 e T006.
- T007 e T008 podem ser preparados em paralelo. T009, T010 e T011 trabalham em arquivos distintos. T012 precisa do serviço e do viewport. T013 precisa do resolvedor e dos campos da pesca. T014 depende da aplicação e da seleção. T015 fecha a vertical P1.
- Após a base e os testes de documento da US1, T016 e T017 podem avançar em paralelo. T018 e T019 completam a integração. T020 exige a publicação e a leitura compatíveis.
- T021 e T022 exigem os aceites das duas histórias. T023 exige a validação registrada.

## Estratégia

Entregar primeiro a pesca editável e aplicável com a regressão do balde. Em seguida validar a reexportação e os diagnósticos. As medições determinam se o fluxo está pronto para mais peças.
