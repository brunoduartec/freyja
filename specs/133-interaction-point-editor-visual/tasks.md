# Tasks: Interaction Point Editor 09B

**Status**: spec aprovada em 03/12/2026; implementação sobre a branch da 132 (ainda não integrada à `main`; T011/T012 da 132 aguardam validação humana, por decisão do usuário). **Regra de progresso**: marcar cada task `[X]` com evidência curta.

## Phase 1: Gate

- [X] T001 Confirmar o estado da 132 (branch `132-interaction-point-fundacao`, verificada por testes; aceite humano pendente) e que esta branch contém o código dela; registrar em `quickstart.md` o banco e o segundo caso (poço ou cais), e o Inspector como controle de tempo/passos. Evidência: `quickstart.md` criado (§0 gate, §1-§6 inventário com arquivo:linha, §10 divergências D1-D11); `918d3a34` é ancestral do HEAD; sem alteração de código.

## Phase 2: Fundação do editor

- [X] T002 [P] (action-scene-prep: `action-scene-prep.test.mjs` 10/10 com v5 trim/velocidade, v6 goto, v7 props e paridade playback × captura nas versões 5, 6 e 7; `node --test` 427/427). Testes Node: `interaction-editor-state` (slots, seleção, rascunho por slot/campo, undo/redo, duplicar com ID novo, renomear sem mudar referência, excluir referenciado bloqueado) e `action-scene-prep` (v5 com trim/velocidade, v6 com goto, v7 com vários props). Evidência parcial: `interaction-editor-state.test.mjs` 39/39 passam (`node --test`); suíte completa 414/414; label do slot e 412 com documento no contrato: ok (suíte 417/417 após os testes de label e do 412).
- [X] T003a Unificar a conversão Unity↔Three com a convenção do projeto (`attachment-transform.js`, espelho em X; a 132 usava espelho em Z, que difere por 180° em Y e inverte a frente do NPC): módulo browser-safe `interaction-frame.js` (sem `node:crypto`), `interaction-profile.js` passa a reexportá-lo; testes: frente +Z do Unity continua +Z no Three, round-trip em duas instâncias (5 mm/1°), banco `(0,1,0,0)`. Evidência: `Tools/FreyjaStudioProof/interaction-frame.js` (posição `(-x,y,z)`, quaternion `(x,-y,-z,w)`, sem normalizar); `interaction-profile.js` reexporta; `server.mjs` allowlist; `node --test` 375/375 (366 anteriores + 9 em `interaction-frame.test.mjs`); consistência com `attachment-transform.js` testada. Sem Editor/Unity.
- [ ] T003 **PARCIAL** (falta o editor e a execução completa da paridade). Extrair a preparação de cena compartilhada (`action-scene-prep.js`) e usá-la no Composer, no editor e na página de captura; teste de paridade por versão (`ui-capture-parity.check.mjs`). Evidência: `action-scene-prep.js` usado em `app.js` (playback), `capture-preview.js` (captura v4–v7) e `server.mjs` (payload com `timings` e `propPlansOf`); `ui-sequence-playback.check.mjs` 39/39 e `ui-shell.check.mjs` 17/17 num servidor local; captura v5 pela API 201 com PNG 480×360. Pendências: (1) editor de pontos ainda não usa o módulo (T004); (2) `ui-capture-parity.check.mjs` escrito, não executado: não há ação salva v6/v7 local (BLOQUEIO, exit 2); (3) paridade de pixels Studio × captura não comprovada, só o estado pelos testes Node.

## Phase 3: US1/US2 — Editor e slots

- [ ] T004 **PARCIAL** [US1] Tela "Pontos de interação": seleção de objeto, personagem e ação; grupo de referência do objeto e anchor do NPC fora do rig; gizmos, campos numéricos, teclado, undo/redo; salvar/reabrir pela API (rascunho preservado em 412). Evidência: `interaction.html`/`interaction.js`/`interaction-editor-view.js` (+ `interaction-editor-view.test.mjs`, 16 testes); `node --test` 444/444; `ui-interaction-editor.check.mjs` 11/11 contra servidor local (porta 18123, sem credencial, console limpo); smoke autenticado fora do repositório: criar, salvar (POST, rev. 1), seta, R e Ctrl+Z, 412 com rascunho mantido. Pendências: arrasto do gizmo e reabertura não exercitados no navegador; anchor do NPC é marcador (rig entra com T005); malha do objeto (T005b); "comprovado" sem fonte no servidor.
- [ ] T005 [US1] Reprodução da ação completa no personagem alinhado (props, eventos), seek/play sem deslocar âncoras nem duplicar props; troca de personagem sem mudar o perfil e com alerta visual.
- [ ] T005a [US1] Orientação (SC-001b): seta do `use` e "frente do NPC" no preview, alerta de autoria quando o `use` aponta para dentro do objeto/encosto, teste Node do espelhamento Z contra a geometria do GLB do banco e captura Studio × Unity do NPC sentado nos bancos leste e oeste; girar o `use` em 180° altera o resultado no Unity.
- [ ] T005b [US1] Preview do objeto com malha: o catálogo exporta o GLB de origem do visual do prefab e seu transform local (hoje só `bounds`; sem isso a frente do banco não aparece); o editor desenha a malha dentro do grupo de referência.
- [ ] T006 **PARCIAL** [US2] Lista de slots: criar, selecionar, renomear, duplicar, excluir; ações compatíveis; capacidade derivada; validações e avisos de sobreposição. Evidência: lista de slots na tela (criar, selecionar, renomear, duplicar com ID novo, excluir bloqueado pela última aplicação no Unity); avisos de `validateEditorState` exibidos; testes em `interaction-editor-view.test.mjs`. Pendências: capacidade derivada não exibida; bloqueio de exclusão testado só em Node, não no navegador.
- [ ] T007 `ui-interaction-editor.check.mjs`: banco com dois slots, teclado, gizmo, undo, seek, troca de personagem, conflito 412, estados rascunho/salvo/aplicado/comprovado.

## Phase 4: US3 — Concorrência no Unity

- [ ] T008 [P] [US3] Testes Play Mode `InteractionSlotsConcurrencyTests`: dois NPCs em slots distintos, terceiro no fallback, disputa pelo mesmo slot exclusivo, retry com limite sem deadlock, interrupções em Enter/Loop/Exit, troca de rotina sem resíduos; desativação em Loop/Exit fica `[Ignore]` até o defeito do ticket de animação ser corrigido (card separado).
- [ ] T009 [US3] Corrigir o que os testes revelarem (menor mudança) e provar na ilha com dois NPCs pela agenda; capturas; Player.

## Phase 5: Evidência e polish

- [ ] T010 Dois casos reais com imagens (banco e poço/cais), tempo e passos de autoria vs Inspector, regressões da `main`.
- [ ] T011 README, `report.md` (com "Para o plano de testes manuais"), roadmap, `git diff --check`, `.meta`.

## Dependências

Gate → Phase 2 → Phase 3 e Phase 4 (paralelas) → Phase 5. A 134 só começa depois do aceite da 133.
