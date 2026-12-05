# Tasks 152
- [X] T001 Funções puras de rótulo/ajuda em `interaction-editor-view.js` (`actionOptionLabel`, `actionOptions`, `unpublishedHelp`) — evidência: `interaction-editor-view.js` (seção final, após `nextStepHint`)
- [X] T002 Testes Node das funções (nome, id curto, sem capability, não publicadas) — evidência: `node --test interaction-editor-view.test.mjs` → 28 pass, 0 fail
- [X] T003 `server.mjs`: `enrichInteractionCatalog` só no GET `/api/interaction-catalog` (name, unpublished; falha de leitura tolerada) — evidência: `server.mjs` (`enrichInteractionCatalog` após `readInteractionCatalog`; rota GET usa `await enrichInteractionCatalog(catalog)`)
- [X] T004 Teste do endpoint em `server.test.mjs` (nome, não publicadas, ação ilegível, validação de perfil intocada) — evidência: `node --test --test-name-pattern="catálogo de interação" server.test.mjs` → 2 pass, 0 fail (teste novo: "catálogo de interação traz nome...")
- [X] T005 `interaction.js`/`interaction.html`: seletor com nome + tooltip + `#actionHelp`; valor continua o id — evidência: `interaction.js` `fillCatalogSelects` usa `actionOptions`/`unpublishedHelp`; `interaction.html` `<p class="hint" id="actionHelp">` sob o select; `node --check` ok
- [X] T006 `ui-interaction-editor.check.mjs` atualizado; `node --test` sem regressão; Docker reconstruído — evidência: `node --test` → 511 pass, 0 fail; `ui-interaction-editor.check.mjs` → 50/50 verificações (3 novas: id curto, tooltip, ajuda); `docker compose up -d --build` ok; `GET /api/interaction-catalog` (localhost:18009) devolve `name` (ex.: "Sentar no banco") e `unpublished` ("Buscar Água")
- [ ] T007 `report.md` com evidência e plano manual; validação humana (SC-001) — do usuário

Nota: trabalho na árvore atual (branch `150-ual-root-height-audit`); branch `152-interaction-action-names` não criada; nada commitado até pedir.
