# Tasks: Interaction Point Editor 09B

**Status**: planejado; não iniciar sem a aceitação da 132. **Regra de progresso**: marcar cada task `[X]` com evidência curta.

## Phase 1: Gate

- [ ] T001 Confirmar a 132 aceita e na `main`; registrar em `quickstart.md` o banco e o segundo caso (poço ou cais), e o Inspector como controle de tempo/passos.

## Phase 2: Fundação do editor

- [ ] T002 [P] Testes Node: `interaction-editor-state` (slots, seleção, rascunho por slot/campo, undo/redo, duplicar com ID novo, renomear sem mudar referência, excluir referenciado bloqueado) e `action-scene-prep` (v5 com trim/velocidade, v6 com goto, v7 com vários props).
- [ ] T003 Extrair a preparação de cena compartilhada (`action-scene-prep.js`) e usá-la no Composer, no editor e na página de captura; teste de paridade por versão (`ui-capture-parity.check.mjs`).

## Phase 3: US1/US2 — Editor e slots

- [ ] T004 [US1] Tela "Pontos de interação": seleção de objeto, personagem e ação; grupo de referência do objeto e anchor do NPC fora do rig; gizmos, campos numéricos, teclado, undo/redo; salvar/reabrir pela API (rascunho preservado em 412).
- [ ] T005 [US1] Reprodução da ação completa no personagem alinhado (props, eventos), seek/play sem deslocar âncoras nem duplicar props; troca de personagem sem mudar o perfil e com alerta visual.
- [ ] T006 [US2] Lista de slots: criar, selecionar, renomear, duplicar, excluir; ações compatíveis; capacidade derivada; validações e avisos de sobreposição.
- [ ] T007 `ui-interaction-editor.check.mjs`: banco com dois slots, teclado, gizmo, undo, seek, troca de personagem, conflito 412, estados rascunho/salvo/aplicado/comprovado.

## Phase 4: US3 — Concorrência no Unity

- [ ] T008 [P] [US3] Testes Play Mode `InteractionSlotsConcurrencyTests`: dois NPCs em slots distintos, terceiro no fallback, disputa pelo mesmo slot exclusivo, retry com limite sem deadlock, interrupções em Enter/Loop/Exit, desativação e troca de rotina sem resíduos.
- [ ] T009 [US3] Corrigir o que os testes revelarem (menor mudança) e provar na ilha com dois NPCs pela agenda; capturas; Player.

## Phase 5: Evidência e polish

- [ ] T010 Dois casos reais com imagens (banco e poço/cais), tempo e passos de autoria vs Inspector, regressões da `main`.
- [ ] T011 README, `report.md` (com "Para o plano de testes manuais"), roadmap, `git diff --check`, `.meta`.

## Dependências

Gate → Phase 2 → Phase 3 e Phase 4 (paralelas) → Phase 5. A 134 só começa depois do aceite da 133.
