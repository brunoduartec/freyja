# Tasks: Clips em loop na aba Ação e salvar sem mudança

**Input**: `specs/122-studio-check-fixes/`. **Status**: aprovado pelo usuário em 2026-12-01; implementado, aguardando avaliação.

## Phase 1: US2 — Salvar sem mudança (servidor)

- [x] T001 Teste Node em `server.test.mjs`: salvar igual mantém revisão e ETag; salvar com mudança gera revisão nova; ETag antigo dá 409. Antes da correção, **falhou** como esperado (revisão `51af50cb…` → `ee4e9034…`).
- [x] T002 Rota `PUT /api/authoring/documents/:id`: devolve o documento atual quando o conteúdo validado é igual ao gravado (comparação `canonical` sem `revision`). Teste T001 passa.

## Phase 2: US1 — Clips em loop na aba Ação

- [x] T003 `fillSelect` com `disabled`; `renderActionComposer` marca clips em loop "· loop · não aceito", desabilitados, e seleciona o primeiro aceito. O `ui-workspaces.check.mjs` passou a ignorar opções desabilitadas ao escolher o clip (ele dependia da ordem do catálogo anterior à 120).

## Phase 3: Validação

- [x] T004 `node --test`: **55/55**.
- [x] T005 Container recriado. `ui-workspaces.check.mjs` **24/24**; `ui-save-apply.check.mjs` **17/17** (2º Salvar mantém a revisão em `collect_water` e `fish`); `ui-library-shortcut.check.mjs` **35/35**.
- [x] T006 Efeitos do `ui-save-apply` revertidos: `Ilha_Principal.unity` por `git checkout` (diff de 8 linhas do encaixe de teste), 2 documentos de teste apagados de `Studio/Attachments/`, cena recarregada no Editor com `dirty=False`.
- [x] T007 `git diff --check` sem problemas; commit na branch. Integração à `main` aguarda a avaliação do usuário.
- [x] T008 Aprovado pelo usuário; merge na `main`, conteúdo idêntico ao da branch 122.
