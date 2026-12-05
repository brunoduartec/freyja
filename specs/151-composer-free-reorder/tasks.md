# Tasks 151
- [X] T001 `phaseAfterMove` + `moveSequenceSegment` (action-sequence-state.js): topo → Entrada, fim → Saída, meio mantém a fase se os vizinhos permitem; loop fora de Execução e único Execução recusados com razão
- [X] T002 6 testes novos em `action-sequence-state.test.mjs` (regiões, subir/descer até as pontas, identidade do objeto, único Execução, loop, v1–v3); `node --test` 504/504 (05/12)
- [X] T003 app.js: `reorderSequenceSegment` com `isLoop` e aviso de fase nova; recusa junto ao segmento (classe `refused` + `role="alert"` no item). Evidência 05/12: `node --check` ok; `ui-action-reorder.check.mjs` 19/19 contra o Studio local
- [X] T004 app.js: indicador de fase/recusa durante o arrasto da timeline (`dropTargetIndex` + `previewClipDrop`, mesmo critério de destino do `finish`). Evidência 05/12: no check de arrasto, "Soltar aqui: vira Entrada." antes de soltar; loop recusado marca `refused`, classe sai ao soltar
- [X] T005 Check de UI: `ui-action-reorder.check.mjs` (novo; 3 clips em Execução, Subir até Entrada, Descer até Saída, loop recusado por Entrada, arrasto) 19/19; `ui-action-timeline.check.mjs` 19/19 com a expectativa de fase atualizada. Idle real no começo/fim de "Sentar no banco" fica para T007 (validação humana)
- [X] T006 `node --test` 504/504; `ui-action-reorder.check.mjs` 19/19 e `ui-action-timeline.check.mjs` 19/19 contra o Docker reconstruído (porta 18009); CSS de recusa em `styles.css`; `report.md` escrito (05/12)
- [ ] T007 Validação humana: SC-001 no Studio (do usuário)

Nota: trabalho feito na árvore atual (branch `150-ual-root-height-audit`, de outra entrega); branch `151-composer-free-reorder` ainda não criada e nada commitado.
