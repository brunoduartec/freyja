---
description: "Tarefas da entrega 112 — seletores de pasta para modelos, animações e props"
---

# Tasks: Seletores de pasta para modelos, animações e props no Freyja Studio

**Input**: `specs/112-studio-folder-pickers/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Tests**: incluídos. O projeto mantém `server.test.mjs` e EditMode tests para catálogo e ponte, e a constituição (princípio 5) exige evidência por tarefa.

## Format: `[ID] [P?] [Story] Description`

Caminhos: `E/` = `Freyja/Assets/_Project/Editor/FreyjaStudioProof/`; `S/` = `Tools/FreyjaStudioProof/`.

## Phase 1: Setup

- [x] T001 Rodar a linha de base: `npm test` em `Tools/FreyjaStudioProof/` e EditMode `Freyja.StudioProof.EditModeTests`; registrar o resultado em `specs/112-studio-folder-pickers/report.md` — Evidência: `npm test` 36/36 antes das mudanças (report.md).

## Phase 2: Foundational (bloqueia todas as histórias)

- [x] T002 Adicionar `Folder models` a `Folders` e normalizar o campo ausente em `LoadFolders`, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofSourceCatalog.cs` — Evidência: `Folders.models` + `LoadFolders` normaliza; teste `LoadsLegacySettingsWithoutModelsFolder`.
- [x] T003 Estender `Discover`/`AddFolder` com o tipo `"model"`: aceitar só `GameObject` com `Animator` humanoide e recusar a raiz `Assets` com diagnóstico, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofSourceCatalog.cs` — Evidência: `AddFolder("model")` + `IsCharacterModel`; testes `DiscoversOnlyHumanoidCharacterModelsInModelsFolder`, `RefusesAssetsRootForModels`.
- [x] T004 Aceitar a categoria `"models"` no rótulo, em `GetFolder`/`SetFolder`, e recusar a raiz `Assets`, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofApplicationMonitor.cs` — Evidência: categoria `models` em validação/rótulo/`GetFolder`/`SetFolder`; raiz Assets recusada para modelos e props.
- [x] T005 [P] Aceitar `"models"` em `POST /api/source-folders/select` e o tipo `"model"` em `POST /api/source-preparation`; 422 quando `folders.models.path === "Assets"`, em `Tools/FreyjaStudioProof/server.mjs` — Evidência: `server.mjs` aceita `models`/`model` (também em `readSourceCatalog`); 422 para modelos em Assets.
- [x] T006 [P] Testes EditMode: descoberta de modelos (humanoide entra; prop/sem rig não entra), raiz `Assets` recusada e `LoadFolders` sem `models`, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofSourceCatalogTests.cs` — Evidência: 3 testes novos em `StudioProofSourceCatalogTests.cs`; EditMode 46/46.
- [x] T007 [P] Testes de servidor para a categoria `models` e o tipo `model` (aceite, 400, 422), em `Tools/FreyjaStudioProof/server.test.mjs` — Evidência: teste "pasta de modelos usa a ponte…" e "preparação de modelos e animações…" em `server.test.mjs`.

**Checkpoint**: compilação limpa no Console; `npm test` e EditMode verdes.

## Phase 3: User Story 1 — Escolher a pasta de modelos (P1) 🎯 MVP

**Goal**: escolher uma pasta de modelos, preparar modelos e vê-los em "Perfil disponível" sem animação.
**Independent Test**: quickstart, passos manuais 1 e 2.

- [x] T008 [US1] Implementar `PrepareSourceModel` (calcula `rigSignature`, `bones` das mãos e `heightMeters`; exporta um GLB em pose de bind no destino de animações) e chamá-lo no `PublishSources` para `item.type == "model"`, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs` — Evidência: `PrepareSourceModel` em `StudioProofExporter.cs` (rig, mãos, altura, GLB de bind).
- [x] T009 [US1] Adicionar `heightMeters` ao `Item` e incluir modelos prontos em `PublishPreparedCategoryCatalogs`, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofSourceCatalog.cs` e `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs` — Evidência: `Item.heightMeters`; `PublishCategory("model")` grava `models.json` na saída de animações.
- [x] T010 [US1] Mostrar `DrawFolder("Modelos", sourceFolders.models)` na janela do Editor, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs` — Evidência: `DrawFolder("Modelos", sourceFolders.models)`.
- [x] T011 [P] [US1] Adicionar a linha "Origem dos modelos" com `#sourceModelFolder` e o botão `#chooseModelFolder` ("Escolher pasta de modelos…") antes das animações, em `Tools/FreyjaStudioProof/index.html` — Evidência: linha `data-category="models"` com `#sourceModelFolder`/`#chooseModelFolder` (validada no navegador).
- [x] T012 [US1] Ligar `#chooseModelFolder` a `requestSourceFolder("models")`, incluir o rótulo em `sourceFolderLabel` e renderizar `folders.models` e itens `model` em "Arquivos encontrados", em `Tools/FreyjaStudioProof/app.js` — Evidência: `sourceFolderRows.models`, listener e grupo "Modelos para preparar" (navegador: corpo `type: "model"`).
- [x] T013 [US1] Gerar perfis em `sourceCharacterProfiles` a partir de itens `model` prontos (origem `model`), mantendo animações e amostra como fallback, em `Tools/FreyjaStudioProof/app.js` — Evidência: `deriveCharacterProfiles` usa itens `model` prontos; navegador mostra IvoBatista vindo do modelo.
- [x] T014 [P] [US1] Teste de estado do cliente: perfil de modelo sem animação aparece e não é duplicado quando uma animação o referencia, em `Tools/FreyjaStudioProof/authoring-state.test.mjs` (ou extrair `sourceCharacterProfiles` para `Tools/FreyjaStudioProof/authoring-state.js`) — Desvio: lógica extraída para `Tools/FreyjaStudioProof/source-library-state.js`, testada em `source-library-state.test.mjs` (6 testes) em vez de `authoring-state.test.mjs`.
- [ ] T015 [US1] Validar os passos 1 e 2 do quickstart no Editor e no Studio; registrar capturas e o Console em `specs/112-studio-folder-pickers/report.md` — Parcial: validado no navegador com ponte simulada (report.md); falta checagem no Editor interativo.

**Checkpoint**: US1 funcional e demonstrável sozinha.

## Phase 4: User Story 2 — Filtrar animações e props pelo modelo (P1)

**Goal**: preparar animações para o modelo escolhido e usar o trio modelo, animação e prop na prévia.
**Independent Test**: quickstart, passos manuais 3 e 4.

- [x] T016 [US2] Aceitar o `characterId` opcional no pedido de preparação. Validar que aponta para um `model` pronto ou para a amostra (404/422), exigi-lo quando houver animação e permitir a repreparação de animação `ready` com outro `character` (409 caso contrário), em `Tools/FreyjaStudioProof/server.mjs` — Evidência: `characterId` validado (400/422), repreparação para outro `character` aceita, 409 caso contrário; testes de servidor.
- [x] T017 [US2] Repassar `characterId` em `StudioPreparationRequest` e resolver o prefab do modelo antes de `PrepareSelectedSources`, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofApplicationMonitor.cs` — Evidência: `StudioPreparationRequest.characterId` + `ResolvePreparationCharacter` antes de `PrepareSelectedSources`.
- [x] T018 [US2] Fazer `PrepareSelectedSources`/`PrepareSourceAnimation` receberem o modelo resolvido (fallback `characterPrefab`), sem renomear a instância para "Ivo" fixo, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs` — Evidência: `preparationCharacter` usado em `PrepareSourceAnimation`; instância nomeada pelo modelo (assinatura do rig independe do nome da raiz).
- [x] T019 [US2] Fazer `readSourceManifest` usar `clip.character`, `clip.characterName` e um id derivado da identidade em vez de `ivo`/`Ivo`, preservando a compatibilidade com documentos existentes, em `Tools/FreyjaStudioProof/server.mjs` — Evidência: `sourceCharacterId` + `characterName`; teste de manifesto verifica nome, id e `sourceAsset`.
- [x] T020 [US2] Filtrar a lista de animações pelo perfil escolhido. Mostrar a contagem de animações prontas para outro modelo, oferecer "Preparar para este modelo" com aviso de substituição e enviar `characterId` em `prepareSources`, em `Tools/FreyjaStudioProof/app.js` — Evidência: `animationsForProfile`, grupo "Prontas para outro modelo", confirmação de substituição, `buildPreparationRequest` (navegador: `characterId` enviado).
- [x] T021 [US2] Exibir a explicação e a próxima ação quando o perfil não tiver animação compatível pronta, em `Tools/FreyjaStudioProof/app.js` — Evidência: `#sourceClipStatus` explica ausência de animação compatível e próxima ação.
- [x] T022 [P] [US2] Testes de servidor: `characterId` válido, inválido ou ausente; repreparação; manifest com o personagem real; encaixe antigo de Ivo ainda abre, em `Tools/FreyjaStudioProof/server.test.mjs` — Evidência: testes de servidor para `characterId` e manifesto (43/43).
- [x] T023 [P] [US2] Teste EditMode: `ResolveRequestedItem` com `characterId` de modelo inexistente falha com diagnóstico, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofApplicationMonitorTests.cs` — Evidência: `PreparationCharacterResolvesSampleAndRejectsUnknownModel` (em `StudioProofPreparationBridgeTests`, no mesmo arquivo).
- [X] T024 [US2] Validar os passos 3 e 4 do quickstart (prévia com o modelo escolhido) no Studio com o Unity aberto; registrar em `specs/112-studio-folder-pickers/report.md` — 01/12: `ui-other-model.check.mjs` 10/10 com Unity real: perfil Bento, aviso de animações de outro modelo, aviso de substituição, preparação no Unity (1/0), `Punch_Jab` pronta para Bento e prévia mostrando Bento (captura). Limitações: balde em escala de Ivo (gigante em Bento), Bento sem textura no preview, perfil de amostra não prepara animação sem preparar `IvoBatista` antes.

**Checkpoint**: US1 + US2 entregam o objetivo de configurar animações com modelo, animação e prop.

## Phase 5: User Story 3 — Botões e estados de pasta claros (P2)

**Goal**: cada linha com estado próprio, cancelamento da espera e preservação da pasta anterior.
**Independent Test**: quickstart, passo manual 5.

- [x] T025 [US3] Adicionar `DELETE /api/source-folders/select/{requestId}`, que grava `cancelled` e remove o pedido (404 se já concluído), em `Tools/FreyjaStudioProof/server.mjs` — Evidência: `DELETE /api/source-folders/select/{id}` (200 cancelled, 404 concluído, 403/400).
- [x] T026 [US3] Descartar no monitor a seleção feita depois que o pedido foi removido ou cancelado, sem alterar `FreyjaStudioFolders.json`, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofApplicationMonitor.cs` — Evidência: `IsFolderRequestStillPending` após `OpenFolderPanel`; teste `FolderSelectionIsDiscardedAfterRequestWasCancelled`.
- [x] T027 [P] [US3] Agrupar origens (modelos, animações, props) e saídas, e adicionar `<output>` de estado por linha e o botão "Cancelar espera", em `Tools/FreyjaStudioProof/index.html` e `Tools/FreyjaStudioProof/styles.css` — Evidência: grupos "Origens"/"Saídas preparadas", `.source-folder-state` por linha e `#cancelFolderSelection` (index.html, styles.css).
- [x] T028 [US3] Reescrever `requestSourceFolder`/`pollSourceFolder` com estado por linha (`unselected`, `waiting`, `selected-empty`, `selected-with-items(n)`, `invalid`, `error`). Indicar "Aguardando o Unity…" no botão ativo, desativar os outros, cancelar via `DELETE` e atualizar "Arquivos encontrados" ao concluir, em `Tools/FreyjaStudioProof/app.js` — Evidência: `renderFolderRows`, `folderRowMessages`, `cancelSourceFolderSelection`; navegador: waiting → cancelled e erro na linha.
- [x] T029 [P] [US3] Testes de servidor: cancelamento, cancelamento de pedido concluído (404) e expiração preservando a pasta anterior, em `Tools/FreyjaStudioProof/server.test.mjs` — Evidência: teste "pasta de modelos usa a ponte e a seleção pendente pode ser cancelada…".
- [x] T030 [P] [US3] Teste EditMode: seleção após o cancelamento não altera as pastas salvas, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioProofApplicationMonitorTests.cs` — Evidência: `FolderSelectionIsDiscardedAfterRequestWasCancelled` (EditMode).
- [ ] T031 [US3] Validar o passo 5 do quickstart (cancelar, fora de `Assets`, raiz ampla, Unity fechado); registrar em `specs/112-studio-folder-pickers/report.md` — Parcial: cancelamento, raiz ampla e falha validados com ponte simulada; Unity fechado real não testado.

## Phase 6: Polish & Cross-Cutting

- [x] T032 [P] Atualizar o fluxo de pastas e preparação em `Tools/FreyjaStudioProof/README.md` e `Freyja/Assets/_Project/Editor/FreyjaStudioProof/README.md` — Evidência: seções atualizadas nos dois README.
- [ ] T033 Regressão SC-004: reabrir e aplicar um encaixe e uma sequência de ação salvos antes da mudança; registrar em `specs/112-studio-folder-pickers/report.md` — Parcial 01/12: encaixes água/pesca aplicados na cena real pelo Studio (após as correções da 108) e ação v2 importada no Editor; porém os documentos foram criados nesta validação — não havia encaixe/sequência salvos antes da 112 na pasta do projeto para reabrir. Cena restaurada pelo Git.
- [x] T034 Rodar `npm test` e EditMode completos e conferir o Console limpo; executar todo o `specs/112-studio-folder-pickers/quickstart.md` e marcar as tarefas com evidência — Evidência: `npm test` 43/43, EditMode 46/46, sem `error CS`; quickstart manual no Editor pendente.

## Phase 7: Ajuste solicitado durante a entrega — acesso à credencial

- [x] T035 Tornar a credencial de autoria visível e fácil: indicador "Autoria" com Conectar/Desconectar no cabeçalho, diálogo próprio (campo de senha com Mostrar, comando para copiar a chave do `.env.studio`, "Lembrar neste navegador"), abertura automática com o motivo quando uma ação recebe 401/403 e retomada da ação após conectar; `GET /api/authoring-status`, em `Tools/FreyjaStudioProof/index.html`, `app.js`, `styles.css`, `server.mjs` — Evidência: teste "status de autoria…" (`npm test` 44/44) e validação no Docker (`127.0.0.1:18009`) em report.md.

- [x] T036 Deixar as origens selecionadas por padrão com as pastas do projeto: modelos `Assets/_Project/Art/Characters/Residents`, animações `Assets/ThirdParty/Quaternius/Universal Animation Library`, props `Assets/_Project/Art/Props/Gameplay`; listar só o prefab quando ele é feito de um FBX da mesma pasta, em `StudioProofSourceCatalog.cs` e `Freyja/ProjectSettings/FreyjaStudioFolders.json` — Evidência: `ListsPrefabInsteadOfItsSourceModel` e `LoadsLegacySettingsWithoutModelsFolder` (EditMode 47/47 no Editor aberto, Console sem erros); catálogo republicado no Editor; Studio no Docker mostra 16 modelos, 86 animações e 9 props.

## Dependencies & Execution Order

- **Setup (T001)** → **Foundational (T002–T007)** → histórias.
- **US1 (T008–T015)** depende só da fundação.
- **US2 (T016–T024)** depende de US1 (precisa de modelos prontos como `characterId`).
- **US3 (T025–T031)** depende só da fundação; pode correr em paralelo a US1/US2.
- **Polish (T032–T034)** depois das histórias escolhidas.

Dentro das histórias: servidor e Unity antes da UI que os consome; testes `[P]` junto com a implementação; validação manual por último.

### Parallel Opportunities

- Fundação: T005, T006 e T007 em paralelo após T002–T004.
- US1: T011 e T014 em paralelo com T008–T010.
- US2: T022 e T023 em paralelo com T019–T021.
- US3: T027, T029 e T030 em paralelo; US3 inteira em paralelo com US1.

## Parallel Example: User Story 1

```text
T008 PrepareSourceModel (StudioProofExporter.cs)
T011 linha "Origem dos modelos" (index.html)
T014 teste de perfis (authoring-state.test.mjs)
```

## Implementation Strategy

1. **MVP**: Setup + Fundação + US1 → validar e demonstrar a pasta de modelos.
2. **Objetivo completo**: + US2 → configurar animações com modelo, animação e prop.
3. **Acabamento de UX**: + US3 → estados por linha e cancelamento.
4. Polish e integração à `main` após a validação.

## Notes

- Preservar os GUIDs e `.meta`; nenhuma mudança em `Packages/` ou `ProjectSettings/` além de `FreyjaStudioFolders.json` (criado em runtime).
- Mudanças em C# exigem compilação e Console limpos; mudanças de interação exigem validação no Editor fora do Play Mode, porque a preparação recusa Play Mode.
