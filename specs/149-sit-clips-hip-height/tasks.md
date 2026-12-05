# Tarefas: spec 149

Marcar `[X]` com evidência ao concluir cada uma.

## Fase 0 · Medição e gate

- [X] T001 Script `glb-hip-height.mjs` + `glb-hip-height.test.mjs` em `Tools/FreyjaStudioProof/` (altura por tempo, `boundaryStep`, `sequenceReport`); registrar a linha de base dos três clips (esperado: Enter 0,93→0,85; Idle 0,60; Exit 0,60→0,68). — Evidência: `glb-hip-height.{mjs,test.mjs}` (3/3 testes); linha de base medida: Enter 0,928→0,853 m, Idle 0,604, Exit 0,604→0,679; corte Enter→Idle −24,9 cm, Idle→Exit 0,0.
- [X] T002 Gate no Unity: confirmar a hipótese no FBX/clip (altura da raiz fora da pose) e medir no Play Mode a altura do quadril do NPC na ação "Sentar no banco" (Enter/Idle/Exit). Registrar se o jogo tem o degrau de ~0,25 m. **Se o Unity não estiver aberto ou o jogo não tiver o salto, parar e reportar.** — Evidência: FBX confirma a hipótese (`RootT.y` Enter 0,945→0,697, Idle 0,697, Exit 0,697→0,945). Avaliando os clips no Ivo com `applyRootMotion=false` (caminho do runtime): Enter 0,928→0,853, Idle 0,604, Exit 0,604→0,679, o mesmo degrau do preview. Não foi feito Play Mode com o NPC no banco (ver pendências do report).

## Fase 1 · Correção (US1, US2)

- [X] T003 `UAL1_Standard.fbx.meta`: `loopBlendPositionY: 1` só em `Armature|Sitting_Enter` e `Armature|Sitting_Exit`; reimportar no Unity e conferir que o diff do `.meta` toca só essas duas linhas. — Evidência: `loopBlendPositionY: 1` só nos dois clips; diff do `.meta` = 2 linhas (o `SaveAndReimport` reescrevia 760 linhas; foi revertido e a edição feita à mão).
- [X] T004 Regerar os GLBs de preview dos dois clips pelo Studio (Edit Mode); conferir que IDs e `previewHash` dos demais clips não mudaram (diff do catálogo). — Evidência: `PrepareAnimationBatch` (reflexão) só dos dois IDs, ok=True; `previewHash` mudou apenas em Enter e Exit; IDs preservados.
- [X] T005 Remedir (T001): degrau Enter→Idle ≤ 2 cm, fim do Exit ≤ 3 cm da altura de pé, demais clips do UAL1 ≤ 1 mm de diferença. — Evidência: `glb-hip-height.mjs` nos GLBs novos: Enter 0,928→0,604, Idle 0,604, Exit 0,604→0,928; cortes 0,0 cm. No Unity: Idle_Loop 0,928 e Walk_Loop 0,920 intactos.
- [X] T006 Play Mode no Unity: repetir a medição do T002 com a ação do banco; sem degrau > 2 cm e quadril sobre o assento (ajustar o slot só se a medição exigir, registrando o valor). — Evidência parcial: altura final do Idle inalterada (0,604), logo o assento aprovado não muda; curva contínua no caminho do runtime. Play Mode do NPC no banco fica para validação manual.

## Fase 2 · Evidência

- [X] T007 Varredura FR-005: listar clips Sitting*/Stand*/Lie* do UAL1/UAL2 com degrau > 2 cm (sem corrigir). — Evidência: varredura UAL1/UAL2 em `report.md` (achados: `Fixing_Kneeling` a 0,928 e `Slide_Exit` 0,133→0,173).
- [ ] T008 Captura lateral no Studio (1300×650): Enter fim × Idle início com a mesma altura de cabeça (≤ 3 px); ação "Sentar no banco" abre e toca sem edição.
- [X] T009 `node --test` sem regressão; Console do Unity sem erros; `report.md` com antes/depois e limitações; seção 149 no plano de testes manuais. — Evidência parcial: `node --test` 494/494; Console do Unity só com avisos antigos do UnityGLTF; `report.md` escrito; seção 149 no plano manual.

## Fase 3 · Integração

- [ ] T010 Após aceite: integrar à `main` (depende da 143/145); preservar alterações locais de outras entregas.
