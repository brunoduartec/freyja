# Tasks: Studio simplificado — Templates e Ação, com configurações num menu

**Input**: `specs/124-studio-simplify/`. **Status**: aprovado pelo usuário em 2026-12-01; implementado, aguardando avaliação.

## Phase 1: Componente compartilhado

- [x] T001 (verificado no navegador: barra, ⚙, painel com as 4 seções, 6 itens prontos, Esc fecha) `studio-shell.js` + `studio-shell.css`: barra Template · Ação, botão ⚙ e painel `<dialog>` com as seções Pastas, Itens, Conexão e Avançado; servidos como arquivos estáticos.
- [x] T002 (não exercitado ao vivo: não havia item pendente) Preparar pendentes no Unity: lotes de 8, `characterId` do Ivo, acompanhamento por até 3 min, evento `studio:catalog-updated`, aviso quando falta a chave.
- [x] T003 Conexão em `/`: status de autoria e campo de chave na mesma chave de armazenamento do `app.js`.

## Phase 2: Páginas

- [x] T004 `/` (templates): barra comum no lugar do link "Studio completo"; recarrega a biblioteca ao receber `studio:catalog-updated`.
- [x] T005 (verificado no navegador: `/avancado` sem hash → Ação, abas antigas ocultas, conexão dentro do painel; `#biblioteca` → Ação com painel aberto; `#encaixe` com a nota) `/avancado`: barra comum no lugar das abas; conexão movida para o painel; Biblioteca sempre oculta; sem hash → Ação; `#biblioteca` → Ação com painel aberto; `#encaixe` com nota e link de volta.

## Phase 3: Testes e validação

- [x] T006 Delegada a um subagente Haiku e revisada:
  - `ui-workspaces.check.mjs` reescrito (32 verificações);
  - `ui-shell.check.mjs` criado no lugar de `ui-library-shortcut.check.mjs`, que foi apagado;
  - `ui-other-model.check.mjs` apagado;
  - `ui-sequence-playback.check.mjs` passou a usar os clips sem loop do catálogo da 120 (`PickUp_Table`, `Interact`, `FishingThrow01`), em vez de `Armature|…` e `Punch_Jab`, que não existem mais.
  - **Bug encontrado pelo subagente:** a barra antiga continuava visível, porque `.workspace-tabs { display: flex }` anulava o `hidden`. Corrigido em `styles.css` com `.workspace-tabs[hidden] { display: none; }`.
  - Na revisão, troquei uma verificação do `ui-shell` que sempre passava (com itens pendentes) por uma que confere o botão oculto e o aviso para conectar a autoria.
- [x] T007 Resultados, reexecutados pelo orquestrador depois do subagente: `node --test` **55/55**; `ui-workspaces` **32/32**; `ui-shell` **17/17**; `ui-sequence-playback` **39/39**; `ui-save-apply` **20/20**, com a cena restaurada e o Git limpo. Capturas `templates.png`, `acao.png` e `painel.png` em `Artifacts/124-studio-simplify/`, inspecionadas.
- [x] T008 README com a seção "Telas e configurações (spec 124)" e a antiga "Áreas do Studio" marcada como histórico; `git diff --check`; commit na branch. Integração à `main` aguarda a avaliação do usuário.
- [x] T009 Aprovado pelo usuário; merge na `main`, conteúdo idêntico ao da branch 124.
