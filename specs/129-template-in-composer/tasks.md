# Tasks: Templates no Composer e reprodução da ação

**Input**: `specs/129-template-in-composer/`. **Status**: planejado; logo depois da 118. Não iniciar sem autorização e sem 117 e 118 integradas.

**Regra de progresso**: marcar cada task `[X]` com evidência curta assim que concluída.

## Phase 1: Setup

- [X] T001 Confirmar 117 e 118 na `main`; reler a conversão de `tool-template-state.js` e `ToolUseTemplatePlayer.cs`; registrar templates de teste ("Pegar balde", "Pescar com vara") em `quickstart.md`. Evidência: 117 (`77f1ec7`…`b672cd0`) e 118 (`c1e9c23`…`1cbdab7`) estão em `main`; `npm test` 171/171; `specs/129-template-in-composer/quickstart.md` criado com os 3 templates do autor (só leitura).

## Phase 2: Foundational

- [X] T002 [P] Testes Node da conversão template→fit (vetores: mão direita/esquerda, escala, pivô) e da regra de loop só na Execução. Evidência: `template-fit.test.mjs` (9 testes: vetores mão direita 100, esquerda, escala não uniforme, pivô intacto, escala inválida, ida e volta, loop, origem, estado); `npm test` 182/182.
- [X] T003 Extrair `template-fit.js` e usá-lo na tela Template (sem mudar comportamento) e na Ação; validação de `source` e loop no `server.mjs`. Parcial: módulo extraído e usado por `templates.js` (tela Template); validação de `source` (v5, segmento e prop) e loop só em `execute` na v5 no `server.mjs` com 2 testes novos (`server.test.mjs`). Falta o uso na Ação, que vem com T005. Importador Unity agora aceita `source` e loop só em `execute` na v5 (commit `0ed0595`). Evidência: `template-fit.js` (conversão, loop, origem, `planTemplateAddition`, `handScaleOf`) usado pela tela Template e pela Ação; medição de escala em `PreviewScene.handScaleAt`; `server.mjs` valida `source` e loop; `npm test` 189/189.
- [X] T004 [P] Teste Edit Mode: mesma conversão em C# com os vetores do T002. Evidência: `ToolUseTemplate.ToBoneLocal` (usado por `AttachProp`) e `ToolUseTemplateFitTests.cs` com os 3 vetores do JS; Edit Mode filtrado 3/3 passam. Asmdef de testes referencia `Freyja.Studio.ToolUse`.

## Phase 3: US1 — Template como passo (P1)

- [X] T005 [US1] "Adicionar template" na aba Ação: seletor de templates, opção "clip e prop" ou "só o prop", inserção na fase escolhida, prop/mão/ajuste e Attach/Detach nas bordas (ou escolhidos no inspetor, no caso "só o prop"); recusa clara para prop diferente (até a 119) e loop fora da Execução. Evidência: `ui-template-in-action.check.mjs` 11/11 em `/avancado` (loop recusado na Entrada, prop diferente recusado com oferta de só o clip, clip e prop adicionados, salvar e reabrir com origem). Ver `index.html` (bloco Template de ferramenta) e `app.js` (`addActionTemplate`). Os 9 checks `ui-*` existentes também passaram.
- [X] T005a [US1] Encaixe somente leitura quando há `source`, com "Editar no Template" (`/?template=<arquivo>`); editor numérico só para ações sem template; teste no navegador. Evidência: encaixe com `#actionProp`, `#actionAnchor` e `#fit*` desabilitados quando há `prop.source`; link `#editTemplateLink` com `/?template=<arquivo>`; verificado no check acima.
- [X] T006 [US1] Aviso de template desatualizado com Atualizar/Manter. Evidência: aviso na abertura e ao mudar revisão (`#templateNotices`), Atualizar reaplica clip/prop/ajuste só das origens do template, Manter registra a revisão; `ui-template-in-action.check.mjs` 15/15 (criou e apagou um template de teste para mudar a revisão).
- [ ] T007 [US1] MCP: adicionar template à ação pelo mesmo caminho; smoke. BLOQUEADA (não iniciada): o MCP é cliente da API e a rota de template precisa da escala da mão, que só a prévia do navegador mede. O catálogo do Unity não traz escala de osso. Decisão pendente: (a) parâmetro `handScale` no MCP, (b) exportar escala do osso no catálogo (muda o Unity) ou (c) outra fonte. `mcp-actions.smoke.mjs` continua 12/12.
- [ ] T008 [US1] Play Mode: prop da ação importada vs `ToolUseTemplatePlayer` ≤ 5 mm/1°. NÃO MEDIDA: não há cena de teste com Ivo e `ToolUseTemplatePlayer` montada, e a ação importada precisa de bridge. A conversão está validada por vetores iguais em JS e C# (T002/T004: `ToolUseTemplateFitTests` 3/3), mas a comparação ≤ 5 mm e ≤ 1° em Play Mode falta.
- [X] T009 [US1] `ui-template-in-action.check.mjs` (compor com 2 templates, salvar, reabrir, desatualizar, atualizar). Evidência: `ui-template-in-action.check.mjs` 15/15: dois templates do autor e um de teste, salvar, reabrir, aviso, atualizar, recusas e limpeza.

## Phase 4: US2 — Tocar a ação (P1)

- [X] T010 [P] [US2] Testes do estado de transporte em `action-timeline.test.mjs` (tocar, pausar, parar, repetir, seek pela régua, término simulado). Evidência: `action-timeline.js` ganhou transporte puro (`transportPlay/Pause/Stop/AfterFrame/Repeat/Seek`, `rulerSeconds`, `keyboardTransport`); `action-timeline.test.mjs` 17/17 (tocar, pausar, parar, término, repetir, seek, régua, teclado).
- [X] T011 [US2] Prévia carregada ao abrir/alterar a ação; remover "Pré-visualizar sequência". Evidência: botão 'Pré-visualizar sequência' removido do `index.html`; prévia carrega ao abrir e recarrega com debounce (300 ms) ao mudar a ação, preservando a posição; recarga silenciosa não troca a mensagem do autor. Checks que clicavam no botão passaram a esperar a prévia automática.
- [X] T012 [US2] Controles na timeline, régua clicável/arrastável, atalhos (espaço, ←/→, Home/End), cursor único. Evidência: timeline com Reproduzir/Pausar, Parar, Repetir; régua dedicada `#timelineRuler` com Pointer Events (clique e arraste) sobre o mesmo cursor da prévia; teclado (espaço, Home, End; ←/→ só fora de clip focado para não quebrar a 117). `ui-action-timeline` 18/18.
- [X] T013 [US2] `ui-action-playback.check.mjs`: abrir e tocar com 2 cliques; régua e prévia no mesmo instante; repetir; término simulado. Evidência: `ui-action-playback.check.mjs` 17/17: prévia sozinha, tocar e pausar, régua no mesmo instante que `#time`, arraste, teclado, término, repetir, parar; limpa ações e definições de teste.

## Phase 5: Polish

- [ ] T014 Regressão (`npm test`, checks `ui-*` em `/avancado`, smoke MCP, Edit/Play Mode), README, `report.md` com "Para o plano de testes manuais", `git diff --check`. PARCIAL: `npm test` 197/197; Edit Mode 161/161; Play Mode 39/39 (sem mudança na Unity desde a linha de base de Play Mode); `mcp-actions.smoke.mjs` 12/12; `ui-*` (ui-action-timeline 18/18, ui-action-lifecycle 16/16, ui-action-prop-preview 22/22, ui-action-prop-events 13/13, ui-segment-timing 14/14, ui-workspaces 32/32, ui-shell 17/17, ui-sequence-playback 39/39, ui-save-apply 20/20), ui-template-in-action 15/15, ui-action-playback 17/17; `git diff --check main...HEAD` limpo; README atualizado. Falta: T007, T008 e `report.md` (gravação recusada pelo ambiente nesta sessão).
