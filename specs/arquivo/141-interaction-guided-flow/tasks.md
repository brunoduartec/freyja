# Tarefas: spec 141

- [X] T001 `suggestProfileIdentity` + testes (acentos, camelCase, colisão, limites 2–64, regex) em `interaction-editor-view.{js,test.mjs}` — testes 22/22 no arquivo da view
- [X] T002 `editTargetOf` + testes (0, 1, ≥ 2 perfis do objeto) — idem
- [X] T003 `nextStepHint` + testes por estado — idem
- [X] T004 Tela: botão "Editar este objeto", Id/nome opcionais com placeholder sugerido, linha de dica (`interaction.html/js/css`) — `interaction.{html,js}`; check de UI cobre o clique único
- [X] T005 Tela: Ctrl+S / Cmd+S salva pelo caminho existente — check de UI salva com Control+S
- [X] T006 Atualizar `ui-interaction-editor.check.mjs` (criar sem digitar; abrir perfil existente; dica; Ctrl+S) e registrar a linha de base de passos — check 47/47 (era 42)
- [X] T007 `node --test`, check de UI, Console; `report.md` com evidência e plano manual curto — `node --test` 476/476; check de UI 47/47
