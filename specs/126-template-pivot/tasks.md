# Tasks: Ajuste de pivot do prop na tela Template

**Input**: `specs/126-template-pivot/`. **Status**: aprovado pelo usuário em 2026-12-01; implementado, aguardando avaliação.

## Phase 1: Studio — formato e estado (subagente Haiku, revisado)

- [x] T001 (subagente Haiku, revisado; 5 testes novos) `tool-template-state.js`: `localPivot` no rascunho, em `draftFromTemplate`, `savePayload` e `isDirty`; conversões repassam o pivot sem alterar; teste unitário.
- [x] T002 (subagente Haiku, revisado; 2 testes novos) `tool-templates.mjs`: `buildTemplate` valida e grava `localPivot` (padrão zero, 422 com campo `localPivot`); `parseTemplate` repassa; testes de round-trip, arquivo sem pivot e pivot inválido.

## Phase 2: Studio — tela (subagente Haiku, revisado)

- [x] T003 `templates.html`: botão **Ajustar pivot** (`data-mode="pivot"`).
- [x] T004 (subagente Haiku, revisado; o arraste foi testado por evento, não com mouse) `templates.js`: aplicar `state.draft.localPivot` na prévia; modo pivot com o arraste portado de `app.js`; sem trava de escala nesse modo.

## Phase 3: Unity (orquestrador)

- [x] T005 `ToolUseTemplate` com `localPivot`; importador lê o campo opcional.
- [x] T006 (`ToolUseTemplate.Create` ganhou o parâmetro opcional `pivot`; `AttachProp` devolve o contêiner) `AttachProp` com contêiner e filho deslocado, espelhando `applyAttachmentTransform`; compilação e Console limpos.

## Phase 4: Validação e entrega

- [x] T007 Origem do prop no osso, em coordenadas locais do osso (pose-independente), com pivô (0,1; 0,05; 0) m: Studio (0,001; 0,0005; 0) e Unity (0,001; 0,0005; 0), idênticos. Sem pivô, zero nos dois. O mesh fica no mesmo lugar nos dois casos. Verificação numérica Studio × Unity (tolerância 5 mm) com um pivot não nulo.
- [x] T008 Navegador: botão Ajustar pivot ativo, arraste altera o pivô (o valor fica em Valores), mesh não se mexe (0 m). Regressão: `node --test` **67/67**, `ui-workspaces` **32/32**, `ui-shell` **17/17**, `ui-sequence-playback` **39/39**. Templates salvos intocados. Navegador: ajustar pivot, salvar, reabrir; regressão `node --test`, `ui-workspaces`, `ui-shell`, `ui-sequence-playback`.
- [x] T009 README; commit na branch. Integração à `main` aguarda a avaliação do usuário. README; `git diff --check`; commit na branch; aguardar avaliação antes da integração à `main`.
