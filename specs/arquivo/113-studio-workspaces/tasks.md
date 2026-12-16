---
description: "Tarefas da entrega 113 — áreas separadas no Freyja Studio"
---

# Tasks: Áreas separadas para encaixe de prop e composição de ações

**Input**: `specs/113-studio-workspaces/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Tests**: incluídos. Há testes `node:test` para a lógica pura e um script Playwright para SC-001/SC-003.

## Format: `[ID] [P?] [Story] Description`

Todos os caminhos são relativos à raiz do repositório; `S/` = `Tools/FreyjaStudioProof/`.

## Phase 1: Setup

- [x] T001 Registrar a linha de base: `npm test` em `Tools/FreyjaStudioProof/` e uma captura da página atual em `specs/113-studio-workspaces/report.md` — Evidência: 44/44 antes; descrição da página anterior em report.md.

## Phase 2: Foundational (bloqueia todas as histórias)

- [x] T002 [P] Criar `resolveWorkspace`, `isActionDirty`, `canonicalAction` e as constantes de área/hash/título em `Tools/FreyjaStudioProof/workspace-state.js` — Evidência: `workspace-state.js` (áreas, `resolveWorkspace`, `hasReadyResources`, `canonicalAction`, `isActionDirty`, `nextWorkspaceForKey`).
- [x] T003 [P] Testar resolução (hash, valor salvo, padrão por recursos prontos, valor inválido) e `isActionDirty` (sem rascunho, sem snapshot, igual, reordenado, renomeado) em `Tools/FreyjaStudioProof/workspace-state.test.mjs` — Evidência: `workspace-state.test.mjs`, 4 testes; `npm test` 48/48.
- [x] T004 Servir `workspace-state.js` na lista `staticFiles` em `Tools/FreyjaStudioProof/server.mjs` — Evidência: `workspace-state.js` em `staticFiles`.
- [x] T005 Adicionar a barra `.workspace-tabs` (três `role="tab"`, `.unsaved-dot`) abaixo do header, `h1#workspaceTitle`, os painéis `role="tabpanel"` e `data-workspace` em todos os blocos conforme data-model.md; tirar a Biblioteca do `<details>` recolhível, em `Tools/FreyjaStudioProof/index.html` — Evidência: `.workspace-tabs`, `#workspaceTitle`, `#panelLibrary/#panelAttachment/#panelAction` com `role="tabpanel"` e `data-workspace`; Biblioteca fora do `<details>`.
- [x] T006 Criar o CSS da barra de abas, a regra de visibilidade por `main[data-active-workspace]`, o layout sem a barra de manipulação fora do Encaixe e a responsividade ≤ 900 px, em `Tools/FreyjaStudioProof/styles.css` — Evidência: bloco "Áreas do Studio" em `styles.css` (abas, `[hidden]`, `.unsaved-dot`, `.workspace-empty`, ≤ 900 px).
- [x] T007 Implementar `setWorkspace(next)` (atributo no `main`, `aria-selected`/`tabindex`, título, `hash`, `localStorage` com try/catch) e a escuta de `hashchange`, em `Tools/FreyjaStudioProof/app.js` — Evidência: `setWorkspace`, `hashchange`, `localStorage` com try/catch; script: hash, título e recarregar ok.

**Checkpoint**: `npm test` verde; a página abre na área resolvida sem erros de JS.

## Phase 3: User Story 1 — Escolher o que vou fazer (P1) 🎯 MVP

**Goal**: cada área mostra só os seus controles e é lembrada ao recarregar.
**Independent Test**: quickstart, passo manual 1; script, parte SC-001.

- [x] T008 [US1] Resolver a área inicial com `resolveWorkspace` depois do primeiro carregamento do catálogo (`refreshSourceCatalog`), sem piscar a área errada antes, em `Tools/FreyjaStudioProof/app.js` — Evidência: área resolvida por hash/salvo no início; padrão após o primeiro `refreshSourceCatalog`; painéis ocultos até resolver.
- [x] T009 [US1] Navegação por teclado nas abas (←/→, Home/End, Enter/Espaço) e foco no painel ativo, em `Tools/FreyjaStudioProof/app.js` — Evidência: script "teclado →/End/Home" ok, com foco na aba ativa.
- [x] T010 [US1] Revisar os usos de `$("sourcePanel").open` e de textos de orientação que citam outras seções, ajustando-os à área ativa, em `Tools/FreyjaStudioProof/app.js` e `Tools/FreyjaStudioProof/index.html` — Evidência: `$("sourcePanel").open` substituído por `setWorkspace("attachment")`; título do composer "Sequência de clips"; status do composer atualizado após o catálogo.
- [x] T011 [US1] Validar o passo manual 1 no Docker (após rebuild) e registrar capturas das três áreas em `specs/113-studio-workspaces/report.md` — Evidência: SC-001 nas três áreas (script) e capturas descritas em report.md.

**Checkpoint**: US1 demonstrável sozinha.

## Phase 4: User Story 2 — Não perder trabalho ao trocar de área (P1)

**Goal**: rascunhos preservados, marcador de não salvo e prévia coerente.
**Independent Test**: quickstart, passos manuais 2 e 5; script, parte SC-003.

- [x] T012 [US2] Guardar `state.actionSavedSnapshot` com `canonicalAction` em `openActionDefinition` e `persistActionDefinition`, e limpar ao criar uma nova ação, em `Tools/FreyjaStudioProof/app.js` — Evidência: `actionSavedSnapshot` ao abrir, salvar e criar uma nova ação.
- [x] T013 [US2] Atualizar os marcadores `.unsaved-dot` das abas Encaixe (`authoring.isDirty || sourceNew`) e Ação (`isActionDirty`) em `refreshDraft`, `renderActionComposer` e após salvar, em `Tools/FreyjaStudioProof/app.js` — Evidência: `updateWorkspaceChrome` em `renderActionComposer` e `updateSaveAvailability`; script SC-003 ok.
- [x] T014 [US2] Ao sair da Ação com `state.sequencePreviewActive`, chamar `restoreAttachmentPreview()` dentro de `setWorkspace`, em `Tools/FreyjaStudioProof/app.js` — Evidência: script "US2-2 prévia volta ao encaixe ao sair da Ação" ok.
- [x] T015 [US2] Garantir que o diálogo de credencial e `confirmLeave` não mudam de área; a ação retomada continua na área onde foi pedida, em `Tools/FreyjaStudioProof/app.js` — Evidência: script "T015 diálogo de credencial mantém a área" ok; alças do prop restritas ao Encaixe.
- [x] T016 [US2] Validar os passos manuais 2 e 5; registrar em `specs/113-studio-workspaces/report.md` — Evidência: script SC-003/US2-2/T015 e captura 800 px com marcadores (report.md).

## Phase 5: User Story 3 — Caminho claro da Biblioteca para a tarefa (P2)

**Goal**: atalhos da Biblioteca para Encaixe e Ação, e avisos nas áreas vazias.
**Independent Test**: quickstart, passo manual 3.

- [x] T017 [P] [US3] Renomear `#useSourcePair` para "Encaixar prop nesta combinação" e adicionar `#composeWithProfile` ("Compor ação com este modelo") e `.workspace-empty` com "Ir para a Biblioteca" no Encaixe e na Ação, em `Tools/FreyjaStudioProof/index.html` — Evidência: `#useSourcePair` renomeado, `#composeWithProfile` e `.workspace-empty` com "Ir para a Biblioteca" nas duas áreas.
- [x] T018 [US3] Depois do carregamento bem-sucedido em `#useSourcePair`, chamar `setWorkspace("attachment")` (no lugar de fechar `#sourcePanel`), em `Tools/FreyjaStudioProof/app.js` — Evidência: script "US3 Encaixar prop nesta combinação abre o Encaixe" ok.
- [x] T019 [US3] Em `#composeWithProfile`, abrir a Ação e filtrar `#actionClip` pelo perfil escolhido; habilitar o botão só com perfil e clip pronto, em `Tools/FreyjaStudioProof/app.js` — Evidência: `state.actionProfileFilter` filtra `#actionClip`; script "US3 Compor ação…" ok (3 clips).
- [x] T020 [US3] Mostrar ou ocultar `.workspace-empty` conforme os recursos prontos (Encaixe: manifesto ou combinação carregada; Ação: algum clip pronto), em `Tools/FreyjaStudioProof/app.js` — Evidência: `updateWorkspaceChrome` controla `#attachmentEmpty` (sem manifesto) e `#actionEmpty` (sem clip pronto).
- [x] T021 [US3] Validar o passo manual 3; registrar em `specs/113-studio-workspaces/report.md` — Evidência: verificações US3 do script (report.md).

## Phase 6: Polish & Cross-Cutting

- [x] T022 [P] Criar `Tools/FreyjaStudioProof/ui-workspaces.check.mjs` (Playwright; URL por argumento; Chrome do sistema ou `STUDIO_CHROME_PATH`) cobrindo SC-001, teclado, hash/reload, marcador de não salvo, restauração da prévia e erros de JS — Evidência: `ui-workspaces.check.mjs`, 24 verificações.
- [x] T023 [P] Documentar as áreas e o script de verificação em `Tools/FreyjaStudioProof/README.md` — Evidência: seção "Áreas do Studio" no README.
- [x] T024 Rebuild do Docker (`docker compose --env-file .env.studio up -d --build studio`), rodar `npm test` e `node ui-workspaces.check.mjs http://127.0.0.1:18009/`, e registrar a saída em `specs/113-studio-workspaces/report.md` — Evidência: Docker recriado; `npm test` 48/48; script 24/24 (report.md).
- [x] T025 Conferir a largura ≤ 900 px (passo manual 4) com uma captura em `specs/113-studio-workspaces/report.md` — Evidência: verificação de 800 px sem rolagem horizontal + captura (report.md).

## Dependencies & Execution Order

- Setup (T001) → Fundação (T002–T007) → histórias.
- US1 (T008–T011) depende só da fundação.
- US2 (T012–T016) depende da fundação, porque usa `setWorkspace` e os marcadores; pode andar em paralelo à US1.
- US3 (T017–T021) depende da fundação; T018 e T019 usam `setWorkspace`.
- Polimento (T022–T025) vem por último; T022 pode começar junto com a US1.

### Parallel Opportunities

- T002 e T003 em paralelo.
- T017 (HTML) em paralelo com T012–T014 (JS de outras áreas).
- T022 e T023 em paralelo.

## Parallel Example: Foundational

```text
T002 workspace-state.js
T003 workspace-state.test.mjs
```

## Implementation Strategy

1. **MVP**: fundação + US1, já resolvendo a mistura de controles.
2. **Segurança**: + US2 (não perder trabalho).
3. **Fluxo guiado**: + US3 (atalhos da Biblioteca).
4. Polimento, rebuild do Docker e report.

## Notes

- Nenhum `id` existente é renomeado; `#useSourcePair` muda só o texto.
- Sem mudanças na API nem no Unity; a 109 adicionará os eventos dentro da área Ação.
