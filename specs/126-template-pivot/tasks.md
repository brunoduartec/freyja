# Tasks: Ajuste de pivot do prop na tela Template

**Input**: `specs/126-template-pivot/`. **Status**: aprovado pelo usuário em 2026-12-01; em implementação.

## Phase 1: Studio — formato e estado (subagente Haiku, revisado)

- [ ] T001 `tool-template-state.js`: `localPivot` no rascunho, em `draftFromTemplate`, `savePayload` e `isDirty`; conversões repassam o pivot sem alterar; teste unitário.
- [ ] T002 `tool-templates.mjs`: `buildTemplate` valida e grava `localPivot` (padrão zero, 422 com campo `localPivot`); `parseTemplate` repassa; testes de round-trip, arquivo sem pivot e pivot inválido.

## Phase 2: Studio — tela (subagente Haiku, revisado)

- [ ] T003 `templates.html`: botão **Ajustar pivot** (`data-mode="pivot"`).
- [ ] T004 `templates.js`: aplicar `state.draft.localPivot` na prévia; modo pivot com o arraste portado de `app.js`; sem trava de escala nesse modo.

## Phase 3: Unity (orquestrador)

- [ ] T005 `ToolUseTemplate` com `localPivot`; importador lê o campo opcional.
- [ ] T006 `AttachProp` com contêiner e filho deslocado, espelhando `applyAttachmentTransform`; compilação e Console limpos.

## Phase 4: Validação e entrega

- [ ] T007 Verificação numérica Studio × Unity (tolerância 5 mm) com um pivot não nulo.
- [ ] T008 Navegador: ajustar pivot, salvar, reabrir; regressão `node --test`, `ui-workspaces`, `ui-shell`, `ui-sequence-playback`.
- [ ] T009 README; `git diff --check`; commit na branch; aguardar avaliação antes da integração à `main`.
