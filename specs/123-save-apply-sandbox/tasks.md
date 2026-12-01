# Tasks: `ui-save-apply` sem deixar alterações na cena do jogo

**Input**: `specs/123-save-apply-sandbox/`. **Status**: aprovado pelo usuário em 2026-12-01; implementado, aguardando avaliação.

## Phase 1: Unity

- [x] T001 Testes EditMode `StudioProofTestSessionTests.cs` (por reflexão, como os demais testes do Studio): **7/7**. Cobrem begin/restore com os bytes originais, recusa com cena suja, sessão duplicada, restore com cena suja mantendo a cópia, hash divergente, restore sem sessão e remoção só dos documentos criados durante a sessão.
- [x] T002 `StudioProofTestSession.cs`: `Begin`/`Restore` puros, pedidos `test-session-request.json` → `test-session-response.json` no bridge, recarga da cena, recusa em Play Mode, com cena aditiva ou com a cena principal fechada.
- [x] T002b (adicionada na validação) O `begin` guarda a lista de documentos de `Attachments`, e a restauração apaga os que surgiram depois. Sem isso, um teste interrompido deixaria documentos para trás mesmo depois do menu.
- [x] T003 Aviso de sessão abandonada (mais de 15 min ou Editor reaberto) e menus **Restaurar cena do teste** / **Descartar cópia do teste**. Limitação: o aviso e as caixas de diálogo dos menus não foram exercitados ao vivo; a restauração foi validada chamando `RestoreInEditor`, o mesmo código do menu, sem o diálogo final.
- [x] T004 Compilação sem erros; Console só com os erros antigos de `.meta` do pacote UnityGLTF.

## Phase 2: Teste de navegador

- [x] T005 `ui-save-apply.check.mjs`: `begin` antes de abrir o navegador (se recusado, encerra sem salvar nada); registro dos documentos criados e dos novos em `Attachments`; `finally` (e SIGINT/SIGTERM) apaga esses documentos, envia `end` e confere o `git status`.

## Phase 3: Validação

- [x] T006 Duas execuções seguidas: **20/20** cada (as 17 anteriores mais 3 da sessão). A cena voltou ao hash do início `24e9b292…` nas duas, e o `git status` ficou limpo depois de cada uma.
- [x] T007 Execução encerrada com `kill -9` após 6 s, com a cena alterada, um documento criado e a sessão aberta. A restauração devolveu a cena ao hash do início, apagou o documento e fechou a sessão; Git limpo e cena com `dirty=False` no Editor.
- [x] T008 README atualizado (sessão de teste, requisitos e menus no lugar da instrução de reverter à mão); `git diff --check`; commit na branch. Integração à `main` aguarda a avaliação do usuário.
- [x] T009 Aprovado pelo usuário; merge na `main`, conteúdo idêntico ao da branch 123.
