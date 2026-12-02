# Tasks: Re-baseline de ações

**Regra de progresso**: marcar cada task `[X]` com evidência curta.

- [ ] T001 [P] Testes Node do predicado (`action-catalog-compat.test.mjs`): mesma geração; geração diferente com ativos iguais (compatível); clipe ausente/duração diferente/loop diferente/não pronto; prop ausente; rig diferente; deslocamentos; v7 com várias instâncias.
- [ ] T002 Implementar `action-catalog-compat.js` e usar em `server.mjs` (validação, template, captura, exportação, importação, `isActionStale`), com motivos específicos; a ação não é reescrita.
- [ ] T003 [P] Testes Edit Mode `StudioActionCatalogCompatibilityTests.cs` (mesmos casos) e importação de ação de geração anterior (aplicada / recusada com motivo).
- [ ] T004 Implementar o predicado em C# e usá-lo em `StudioProofActionImporter.ValidateCatalog` e no publicador.
- [ ] T005 UI/MCP: mensagens de obsolescência com o motivo; `ui-action-rebaseline.check.mjs` (geração muda via fixture, ação continua válida, mesma revisão).
- [ ] T006 Prova real: salvar uma ação, preparar outro clipe (a geração muda), conferir `stale: false`, abrir, duplicar, capturar, importar no Unity e a revisão igual.
- [ ] T007 README, `report.md` (com "Para o plano de testes manuais"), seção 131 no plano de testes, `git diff --check`, `.meta`, build do Player.
